using System;
using WingsToLight.Domain.State;

namespace WingsToLight.Domain.Fixtures
{
    // Demo dragons have no potential adjustment. An evolution raises the cap.
    // Return the actual XP earned up to the cap, including all crossed levels.
    internal static class DemoBattleXp
    {
        public static (int level, long exp, long? next, int credit) Plan(DragonState dragon, int award)
        {
            int level = Math.Max(1, dragon.Level);
            int cap = DemoCombatCatalog.Caps[SpeciesCatalog.RarityIndex(dragon.Rarity)] + Evolution.CapBonus * Evolution.Steps(dragon);
            long exp = dragon.Exp;
            int left = award;
            while (level < cap)
            {
                long next = (long)Math.Floor(100 * Math.Pow(level, 1.35));
                long take = Math.Max(0, Math.Min(next - exp, left));
                exp += take;
                left -= (int)take;
                if (exp < next) return (level, exp, next, award - left);
                exp -= next;
                level++;
            }
            return (level, 0, null, award - left);
        }
    }
}
