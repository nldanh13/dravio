using System;
using System.Collections.Generic;
using System.Globalization;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    public enum CorePhase { Dormant, Awakening, Calm, Tending, Warning, Storm, Recovery }

    // A player starts a single episode. No loop, upkeep, missed income or
    // cumulative damage can be introduced by a long absence.
    public sealed class IslandCoreState
    {
        public const int TendSeconds = 15, LeaderSeconds = 30, WarningSeconds = 15,
            StormSeconds = 120, RecoverySeconds = 60;
        public bool Enabled { get; internal set; }
        public int Tended, Defended, Sheltered, Missed;
        public long TendEndsAt, StormAt, EndsAt, NextAt, LastAt;
        public string TenderId, StageId, LastId, LastResult;
        public BattleOutcome LastBattle;
        internal bool StormLive;
        internal bool HasData => Tended != 0 || TendEndsAt != 0;

        // The client can render transitions between pushes. Only Advance and
        // Execute on the server can settle a timer or accept a defense.
        public CorePhase Phase(IslandState s, long now)
        {
            if (!Enabled) return CorePhase.Dormant;
            if (!s.Account.TutorialDone && !s.Account.TutorialFlags.Contains("first_feed"))
                return s.Account.TutorialFlags.Contains("egg_hatched") ? CorePhase.Awakening : CorePhase.Dormant;
            if (now < TendEndsAt) return CorePhase.Tending;
            if (now < StormAt) return CorePhase.Warning;
            if (now < EndsAt) return CorePhase.Storm;
            if (now < NextAt || EndsAt > 0 && now - EndsAt < RecoverySeconds) return CorePhase.Recovery;
            return CorePhase.Calm;
        }

        public static bool CanTend(DragonState d, long now) =>
            d != null && d.Task == null && d.Energy > 0 && d.Satiety > 0 && PvePresenter.Ineligible(d, now) == null;

        internal string Execute(IslandState s, IslandRequest q, long now)
        {
            if (!Enabled || !s.Account.TutorialDone) return "FEATURE_LOCKED";
            if (q.Endpoint == "core.tend") return Tend(s, now, q.Payload);
            if (q.Endpoint != "core.shelter" && q.Endpoint != "core.defend") return "FEATURE_LOCKED";
            if (!StormLive || now < StormAt || now >= EndsAt) return "PREVIEW_EXPIRED";

            // Bind this order to the storm the player actually saw.
            string token = "storm_at=" + StormAt.ToString(CultureInfo.InvariantCulture);
            if (q.Endpoint == "core.shelter")
            {
                if (q.Payload != token) return "PREVIEW_EXPIRED";
                Sheltered++;
                Resolve("sheltered", now);
                return null;
            }
            string prefix = token + "&dragon_ids=";
            if (q.Payload == null || !q.Payload.StartsWith(prefix, StringComparison.Ordinal))
                return "PREVIEW_EXPIRED";
            string[] ids = q.Payload.Substring(prefix.Length).Split(',');
            if (ids.Length > PveCatalog.TeamMax || new HashSet<string>(ids, StringComparer.Ordinal).Count != ids.Length)
                return "TARGET_INVALID";
            foreach (string id in ids)
            {
                var d = s.Dragon(id);
                if (string.IsNullOrEmpty(id) || d == null) return "TARGET_INVALID";
                if (PvePresenter.Ineligible(d, now) != null) return "DRAGON_INELIGIBLE";
            }

            // Keep the simulation and its replay separate from campaign wins,
            // inventory, rewards, daily caps and the campaign lineup.
            string match = Guid.NewGuid().ToString("N");
            var battle = new BattleOutcome { StageId = StageId };
            battle.Team.AddRange(ids);
            var slots = new string[PveCatalog.TeamMax];
            ids.CopyTo(slots, 0);
            var rules = P1Rules.Default;
            if (!new DemoBattle(battle, rules, DemoBattle.NewSeed()).Run(s, rules.Pve.Get(StageId), slots, PvePresenter.Tactics[0]))
                return "TARGET_INVALID";
            LastBattle = battle;
            LastId = match;
            LastAt = now;
            s.Mastery.Learn(s, battle);
            if (battle.Win) Defended++;
            Resolve(battle.Win ? "won" : "lost", now);
            return null;
        }

        string Tend(IslandState s, long now, string payload)
        {
            const string prefix = "dragon_id=";
            if (payload == null || !payload.StartsWith(prefix, StringComparison.Ordinal)) return "TARGET_INVALID";
            var hq = s.Buildings.Find(b => b.TypeId == BuildingCatalog.Hq);
            if (hq == null) return "TARGET_INVALID";
            if (StormAt != 0 || NextAt != 0 || s.BuildJobOn(hq.Id) != null) return "BUSY";
            string id = payload.Substring(prefix.Length);
            if (id.Length != 0)
            {
                var d = s.Dragon(id);
                if (d == null) return "TARGET_INVALID";
                if (!CanTend(d, now)) return "DRAGON_INELIGIBLE";
                TenderId = d.Id;
                d.Task = new DragonTask
                {
                    Kind = "core", BuildingId = hq.Id, EndAt = now + TendSeconds,
                    BuildingName = new Text2("Lõi Đảo", "Island Core")
                };
            }
            TendEndsAt = now + (TenderId == null ? LeaderSeconds : TendSeconds);
            StormAt = TendEndsAt + WarningSeconds;
            EndsAt = StormAt + StormSeconds;
            var stages = P1Rules.Default.Pve.Stages;
            StageId = stages[Math.Min(Defended, stages.Count - 1)].Id;
            return null;
        }

        void Resolve(string result, long at)
        {
            LastResult = result;
            StageId = null;
            StormLive = false;
            StormAt = EndsAt = 0;
            NextAt = at + RecoverySeconds;
        }

        // Apply every crossed boundary in one pass, even after the server
        // feature flag is switched off. Never leave a dragon reserved.
        internal bool Advance(IslandState s, long now)
        {
            bool changed = false;
            if (TendEndsAt > 0 && now >= TendEndsAt)
            {
                if (TenderId != null)
                {
                    var d = s.Dragon(TenderId);
                    if (d?.Task?.Kind == "core" && d.Task.EndAt == TendEndsAt) d.Task = null;
                }
                TenderId = null;
                TendEndsAt = 0;
                Tended++;
                changed = true;
            }
            if (StormAt > 0 && now >= StormAt && !StormLive)
            {
                StormLive = true;
                changed = true;
            }
            if (EndsAt > 0 && now >= EndsAt)
            {
                Missed++;
                Resolve("missed", EndsAt);
                changed = true;
            }
            if (NextAt > 0 && now >= NextAt)
            {
                NextAt = 0;
                changed = true;
            }
            return changed;
        }
    }
}
