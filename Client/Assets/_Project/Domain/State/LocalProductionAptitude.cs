namespace Dravio.Domain.State
{
    // Config v1 species baseline for the Editor preview. The server owns any
    // actual assignment, individual modifiers, biology changes and production.
    // Client/tools/tests/p1-data-projections.test.mjs verifies both tables.
    public static class LocalProductionAptitude
    {
        public static bool TryGet(string speciesId, string age, out int stars, out int bonusPermille)
        {
            stars = bonusPermille = 0;
            int count = ProductionStars(speciesId);
            int perStar = BonusPerStar(age);
            if (count == 0 || perStar == 0) return false;
            stars = count;
            bonusPermille = count * perStar;
            return true;
        }

        // D05.14–17 / D11.19–24 give +10% per star. Apply the production
        // age multiplier in permille so juvenile values such as 22.5% are exact.
        static int BonusPerStar(string age) => age switch
        {
            "baby" => 50,
            "juvenile" => 75,
            "adult" => 100,
            _ => 0,
        };

        static int ProductionStars(string speciesId) => speciesId switch
        {
            "DRG_001" => 3,
            "DRG_002" => 2,
            "DRG_003" => 4,
            "DRG_004" => 2,
            "DRG_005" => 2,
            "DRG_006" => 2,
            "DRG_007" => 4,
            "DRG_008" => 2,
            "DRG_009" => 2,
            "DRG_010" => 3,
            "DRG_011" => 4,
            "DRG_012" => 2,
            "DRG_013" => 2,
            "DRG_014" => 3,
            "DRG_015" => 2,
            "DRG_016" => 2,
            "DRG_017" => 2,
            "DRG_018" => 3,
            "DRG_019" => 2,
            "DRG_020" => 4,
            "DRG_021" => 2,
            "DRG_022" => 3,
            "DRG_023" => 2,
            "DRG_024" => 4,
            "DRG_025" => 2,
            "DRG_026" => 3,
            "DRG_027" => 2,
            "DRG_028" => 4,
            "DRG_029" => 2,
            "DRG_030" => 2,
            _ => 0,
        };
    }
}
