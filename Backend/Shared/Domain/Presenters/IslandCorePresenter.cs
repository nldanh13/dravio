using System;
using System.Collections.Generic;
using System.Globalization;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>Read-only projection of the server's cycle. Recheck commands against the latest snapshot on release.</summary>
    public static class IslandCorePresenter
    {
        public static string Title(Lang lang) => new Text2("Lõi Đảo", "Island Core").Get(lang);

        public static string PhaseText(CorePhase phase, Lang lang)
        {
            switch (phase)
            {
                case CorePhase.Awakening: return new Text2("Đang thức giấc", "Awakening").Get(lang);
                case CorePhase.Calm: return new Text2("Trời yên", "Calm skies").Get(lang);
                case CorePhase.Tending: return new Text2("Đang chăm lõi", "Tending the core").Get(lang);
                case CorePhase.Warning: return new Text2("Bão sắp đến", "Storm approaching").Get(lang);
                case CorePhase.Storm: return new Text2("Bão băng", "Ice storm").Get(lang);
                case CorePhase.Recovery: return new Text2("Đang hồi phục", "Recovering").Get(lang);
                default: return new Text2("Đang ngủ", "Dormant").Get(lang);
            }
        }

        public static long Remaining(IslandCoreState c, CorePhase phase, long now)
        {
            switch (phase)
            {
                case CorePhase.Tending: return Math.Max(0, c.TendEndsAt - now);
                case CorePhase.Warning: return Math.Max(0, c.StormAt - now);
                case CorePhase.Storm: return Math.Max(0, c.EndsAt - now);
                case CorePhase.Recovery:
                    // Between a clock tick and receipt of the expiry snapshot, NextAt is still unset.
                    long next = c.NextAt > 0 ? c.NextAt : c.EndsAt + IslandCoreState.RecoverySeconds;
                    return Math.Max(0, next - now);
                default: return 0;
            }
        }

        public static string Result(string result, Lang lang)
        {
            switch (result)
            {
                case "won": return new Text2("Đã đẩy lùi bão", "Storm repelled").Get(lang);
                case "lost": return new Text2("Phòng thủ thất bại", "Defence failed").Get(lang);
                case "sheltered": return new Text2("Đã trú bão", "Took shelter").Get(lang);
                case "missed": return new Text2("Đã lỡ đợt bão", "Missed the storm").Get(lang);
                default: return null;
            }
        }

        public static string Unavailable(DragonState d, bool tending, long now, Lang lang)
        {
            if (d == null) return Loc.Get("error.DRAGON_INELIGIBLE", lang);
            string reason = PvePresenter.Ineligible(d, now);
            if (reason != null) return Loc.Get(reason, lang);
            if (!tending || IslandCoreState.CanTend(d, now)) return null;
            if (d.Task != null) return Loc.Get("ui.prep.reason.busy", lang);
            return d.Satiety <= 0 ? new Text2("Cần cho ăn", "Needs food").Get(lang)
                : new Text2("Cần nghỉ ngơi", "Needs rest").Get(lang);
        }

        public static bool HqBusy(IslandState s)
        {
            var hq = s.Buildings.Find(b => b.TypeId == BuildingCatalog.Hq);
            return hq == null || s.BuildJobOn(hq.Id) != null;
        }

        public static string Payload(IslandState s, long now, string endpoint, string tender, IReadOnlyList<string> team)
        {
            if (s?.Core?.Enabled != true || !s.Account.TutorialDone || !s.Online || s.Syncing || s.Pending.Count > 0)
                return null;
            var c = s.Core;
            var phase = c.Phase(s, now);
            if (endpoint == "core.tend")
            {
                if (phase != CorePhase.Calm || HqBusy(s)) return null;
                if (tender == null) return "dragon_id=";
                var dragon = s.Dragon(tender);
                return dragon != null && IslandCoreState.CanTend(dragon, now) ? "dragon_id=" + tender : null;
            }
            if (phase != CorePhase.Storm || c.StormAt <= 0 || now < c.StormAt || now >= c.EndsAt) return null;
            string stamp = "storm_at=" + c.StormAt.ToString(CultureInfo.InvariantCulture);
            if (endpoint == "core.shelter") return stamp;
            if (endpoint != "core.defend" || team == null || team.Count < 1 || team.Count > PveCatalog.TeamMax)
                return null;
            var seen = new HashSet<string>();
            foreach (string id in team)
            {
                var d = s.Dragon(id);
                if (d == null || !seen.Add(id) || PvePresenter.Ineligible(d, now) != null) return null;
            }
            return stamp + "&dragon_ids=" + string.Join(",", team);
        }

        public static BattleOutcome Replay(IslandState s, string id)
        {
            if (s?.Core?.Enabled != true || !s.Account.TutorialDone || string.IsNullOrEmpty(id) || id != s.Core.LastId)
                return null;
            var battle = s.Core.LastBattle;
            return battle?.Log.Count > 0 ? battle : null;
        }
    }
}
