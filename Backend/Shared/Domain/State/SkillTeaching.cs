namespace WingsToLight.Domain.State
{
    /// <summary>
    /// One dragon teaching another (D10-Detail §2) and what the work skills add (§4). The numbers are those of
    /// GameData/GCD-1.0/skill_learning_rules.json, compared by tools/tests/p1-data-projections.test.mjs.
    /// </summary>
    public static class SkillTeaching
    {
        public const int TeacherLevel = 3, GoldBase = 300;

        public static long Price(int hq) => (long)(GoldBase * GearCatalog.EraMultiplier[ResearchState.Era(hq) - 1]);

        /// <summary>Hundredths of a percent added by the equipped skills with this effect.</summary>
        internal static int Work(DragonState d, string effect, bool fresh = false, string resource = null)
        {
            int total = 0;
            foreach (var skill in d.Skills)
            {
                if (skill.Slot == 0 || fresh && skill.Id == UpgradesOnly) continue;
                var def = SkillCatalog.P1.Get(skill.Id);
                if (def?.Effect == effect && (def.Only == null || def.Only == resource)) total += (int)System.Math.Round(def.Values[System.Math.Min(skill.Level, def.Values.Length) - 1] * 100);
            }
            return total;
        }

        /// <summary>Skilled Artisan does nothing for a new building.</summary>
        const string UpgradesOnly = "SKL_047";
    }
}
