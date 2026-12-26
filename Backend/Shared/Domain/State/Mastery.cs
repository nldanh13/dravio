using System;
using System.Collections.Generic;
using WingsToLight.Domain.Presenters;
using Catalog = WingsToLight.Domain.Fixtures.DemoCombatCatalog;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// What dragons learn about their element by fighting (D09-Detail §4) and what a team of one element gains (§7). Both add only to
    /// the elemental share of a hit. A dragon learns when it really struck in the battle, never past the cap of its body, and its
    /// children start from nothing. Without the server flag nothing is learned or added, and what was learned is kept.
    /// </summary>
    public sealed class Mastery
    {
        /// <summary>Dragon id to what it learned about its main element. Dragons that never fought are not here.</summary>
        public readonly Dictionary<string, int> Exp = new Dictionary<string, int>(StringComparer.Ordinal);
        public bool Enabled { get; internal set; }

        /// <summary>CURRENT §3: 6, one more for each evolution that succeeded, 10 at most.</summary>
        public static int Cap(DragonState d) => Math.Min(Catalog.MasteryMax, Catalog.MasteryBase + Evolution.Steps(d));

        public static int Level(int exp)
        {
            int level = 0;
            while (level < Catalog.MasteryExp.Length && exp >= Catalog.MasteryExp[level]) level++;
            return level;
        }

        /// <summary>Percent on the elemental share of this dragon's hits.</summary>
        internal int Bonus(DragonState d) =>
            Enabled && Exp.TryGetValue(d.Id, out int exp) ? Catalog.MasteryBonus[Math.Min(Cap(d), Level(exp))] : 0;

        /// <summary>Percent for each of the <paramref name="count"/> dragons of one team that share their main element.</summary>
        internal int Synergy(int count) => Enabled ? Catalog.Synergy[Math.Min(count, Catalog.Synergy.Length - 1)] : 0;

        /// <summary>After a battle that counts, not a trial run.</summary>
        internal void Learn(IslandState s, BattleOutcome battle)
        {
            if (!Enabled || battle == null) return;
            foreach (string id in battle.Team)
            {
                var d = s.Dragon(id);
                if (d == null || !battle.Log.Exists(e => e.Actor == id && e.EnemyIndex >= 0 && !e.Heal && !e.Cast && e.Amount > 0)) continue;
                Exp.TryGetValue(id, out int exp);
                Exp[id] = Math.Min(Catalog.MasteryExp[Cap(d) - 1], exp + (battle.Win ? Catalog.MasteryWin : Catalog.MasteryLoss));
            }
        }

        internal void Check(IslandState s)
        {
            foreach (var kv in Exp)
                if (s.AnyDragon(kv.Key) == null || kv.Value <= 0 || kv.Value > Catalog.MasteryExp[Catalog.MasteryMax - 1])
                    throw new System.IO.InvalidDataException();
        }
    }
}
