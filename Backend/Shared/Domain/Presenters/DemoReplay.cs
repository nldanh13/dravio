using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using WingsToLight.Core.Network;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>Visuals at the instant of a Demo battle, independent of later growth or roster changes.</summary>
    public sealed partial class DemoReplay
    {
        public sealed partial class Portrait
        {
            public readonly string SpeciesId, Element;
            public readonly Text2 Name;
            public readonly AgeStage Age;
            public readonly int Slot;
            public readonly IReadOnlyDictionary<string, string> Traits;

            internal Portrait(DragonState dragon, int slot)
            {
                SpeciesId = dragon.SpeciesId;
                Element = dragon.ElementPrimary;
                Name = new Text2(DragonPresenter.DisplayName(dragon, Lang.Vi), DragonPresenter.DisplayName(dragon, Lang.En));
                Age = dragon.Age;
                Slot = slot;
                var visible = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var pair in dragon.KnownGenes)
                    if (DragonTabsPresenter.IsAppearanceGene(pair.Key)) visible.Add(pair.Key, pair.Value);
                Traits = new ReadOnlyDictionary<string, string>(visible);
            }
        }

        readonly Dictionary<string, Portrait> _portraits = new Dictionary<string, Portrait>(StringComparer.Ordinal);
        public Portrait Get(string id) => id != null && _portraits.TryGetValue(id, out var p) ? p : null;

        public static DemoReplay Capture(IslandState state, BattleOutcome outcome, string[] slots = null)
        {
            var result = new DemoReplay();
            for (int i = 0; i < outcome.Team.Count; ++i)
            {
                string id = outcome.Team[i];
                var dragon = state.AnyDragon(id);
                if (dragon == null) continue;
                int slot = slots == null ? i : Array.IndexOf(slots, id);
                result._portraits[id] = new Portrait(dragon, slot < 0 || slot >= PveCatalog.TeamMax ? i : slot);
            }
            return result;
        }

        // Display coordinates in milli-tiles on the same 12 × 8 board as the
        // island replay. No movement or targeting decisions are inferred here.
        static BattleReplayV1.Entity Place(string id, int hp, bool enemy, int slot, int count)
        {
            bool front = slot < 3;
            int x = front ? 3850 : 1750;
            int y = count == 1 ? 4000 : count == 2 && slot < 2 ? 5450 - slot * 2900 :
                front ? 6600 - slot * 2600 : 5300 - (slot - 3) * 2600;
            return new BattleReplayV1.Entity
            {
                Enemy = enemy, Ref = id, Position = slot, X = enemy ? 12000 - x : x,
                Y = y, MaxHpMilli = 1000L * hp,
            };
        }

        // "SKL_004" → 4, the numbering replay_v1 uses; 0 for a basic attack.
        static int SkillNumber(string id) => id != null && id.StartsWith("SKL_", StringComparison.Ordinal) &&
            int.TryParse(id.AsSpan(4), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out int n) ? n : 0;

        // In-memory projection for the renderer only. Never encode a Demo
        // result as a verified island receipt or resimulate its damage.
        public static BattleReplayPlayback Playback(BattleOutcome o, P1Rules rules)
        {
            if (o == null || rules == null || o.Team.Count == 0 || o.Team.Count > ReplayPresenter.MaxTeam ||
                (o.Log.Count > 0 && o.Log[o.Log.Count - 1] == null) ||
                o.Seconds <= 0 || o.Seconds > PveCatalog.TimeoutSeconds) return null;
            var stage = rules.Pve.Get(o.StageId);
            if (stage == null || o.EnemyHpMax <= 0) return null;
            var replay = new BattleReplayV1 { StageId = o.StageId, Ticks = ReplayPresenter.EndTick(o), Win = o.Win };
            int firstEnemy = o.Team.Count;
            replay.Entities.Capacity = firstEnemy + Math.Max(1, o.EnemyMaxima.Count);
            // Each record has one impact or cast and at most one defeat per unit.
            replay.Events.Capacity = o.Log.Count + replay.Entities.Capacity + 1;
            for (int i = 0; i < firstEnemy; i++)
            {
                string id = o.Team[i];
                if (string.IsNullOrEmpty(id) || o.Team.IndexOf(id) != i || !o.HpMax.TryGetValue(id, out int hp) || hp <= 0)
                    return null;
                replay.Entities.Add(Place(id, hp, false, o.Portraits?.Get(id)?.Slot ?? i, firstEnemy));
            }
            // Earlier Demo logs recorded one representative enemy only.
            int enemies = Math.Max(1, o.EnemyMaxima.Count);
            if (o.EnemyMaxima.Count != 0 && enemies != stage.Enemies.Length) return null;
            long totalMax = 0;
            for (int i = 0; i < enemies; i++)
            {
                string id = o.EnemyMaxima.Count == 0 ? o.EnemyId : stage.Enemies[i].enemyId;
                int hp = o.EnemyMaxima.Count == 0 ? o.EnemyHpMax : o.EnemyMaxima[i];
                if (hp <= 0 || id == null || !rules.Pve.Enemies.ContainsKey(id)) return null;
                replay.Entities.Add(Place(id, hp, true, i, enemies));
                totalMax += hp;
            }
            if (totalMax != o.EnemyHpMax) return null;
            int Index(string id, int enemyIndex) => id != "enemy" ? o.Team.IndexOf(id) :
                enemyIndex >= 0 && enemyIndex < enemies ? firstEnemy + enemyIndex : -1;
            int lastTick = 0;
            foreach (var hit in o.Log)
            {
                if (hit == null || hit.Tick < lastTick || hit.Tick > replay.Ticks || hit.Amount < 0) return null;
                lastTick = hit.Tick;
                int from = Index(hit.Actor, hit.EnemyActorIndex < 0 ? hit.EnemyIndex : hit.EnemyActorIndex);
                int to = Index(hit.Target, hit.EnemyIndex);
                if (from < 0 || to < 0) return null;
                if (hit.Cast)
                    replay.Events.Add(new BattleReplayV1.Event
                    {
                        Kind = BattleReplayV1.Kind.Cast, Tick = hit.Tick, Entity = from, Target = to, Skill = SkillNumber(hit.SkillId),
                    });
                else
                    replay.Events.Add(new BattleReplayV1.Event
                    {
                        Kind = hit.Heal ? BattleReplayV1.Kind.Heal : BattleReplayV1.Kind.Hit,
                        Tick = hit.Tick, Source = from, Entity = to, Amount = hit.Amount,
                        Skill = SkillNumber(hit.SkillId), Counter = hit.Counter && !hit.Heal,
                        Flags = hit.Dodged ? BattleReplayV1.HitMiss :
                            (hit.Reflected ? BattleReplayV1.HitReflect : 0) |
                            (!hit.Heal && hit.Amount == 0 ? BattleReplayV1.HitShielded :
                                hit.Crit ? BattleReplayV1.HitCrit : 0),
                    });
                if (hit.Defeat)
                    replay.Events.Add(new BattleReplayV1.Event
                    {
                        Kind = BattleReplayV1.Kind.Defeat, Tick = hit.Tick, Entity = to,
                    });
            }
            replay.Events.Add(new BattleReplayV1.Event { Kind = BattleReplayV1.Kind.End, Tick = replay.Ticks, Win = o.Win });
            return new BattleReplayPlayback(replay);
        }
    }
}
