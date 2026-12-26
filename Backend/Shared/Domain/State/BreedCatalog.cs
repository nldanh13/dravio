// Sinh từ GameData/GCD-1.0/breeding.json, genetics_rules.json, families.json, progression_rules.json, hq_levels_release.json. Không sửa tay.
using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    /// <summary>Luật lai tạo P1 (D07-Detail §4): điều kiện, giá, thời gian, hồi phục, bảng loài con.</summary>
    public sealed class BreedCatalog
    {
        public const int MinSatiety = 50, MinEnergy = 40, MinHealth = 80;
        public const long BaseFood = 500, BaseGold = 300;
        public static readonly float[] CostRarity = { 1.0f, 1.5f, 2.2f, 3.2f, 4.5f, 6.0f, 8.0f };
        public static readonly float[] CostEra = { 1.0f, 2.0f, 4.5f, 17.0f, 53.0f };
        public const int TimeBase = 1800, TimeMax = 86400;
        public static readonly float[] TimeRarity = { 1.0f, 1.5f, 2.0f, 3.0f, 4.0f, 6.0f, 8.0f };
        public static readonly Dictionary<string, float> TimeSize = new Dictionary<string, float> { { "small", 1.0f }, { "medium", 1.0f }, { "large", 1.5f } };
        /// <summary>D07-Detail §4.3: hồi phục 6 giờ × cỡ (nhỏ 1, vừa 1,5, lớn 2) × (1 + 0,25 × bậc độ hiếm), chặn 24 giờ.</summary>
        public const int RestBase = 21600, RestMax = 86400;
        public static readonly Dictionary<string, float> RestSize = new Dictionary<string, float> { { "small", 1f }, { "medium", 1.5f }, { "large", 2f } };
        /// <summary>progression_rules.breeding_rarity_base_common: phân bố độ hiếm con khi bố mẹ Phổ thông.</summary>
        public static readonly float[] ChildRarityBase = { 0.7f, 0.22f, 0.065f, 0.013f, 0.002f, 0.0f, 0.0f };
        /// <summary>Thời đại theo cấp Nhà chính (chỉ số = cấp).</summary>
        public static readonly int[] EraByHq = { 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4, 4, 4, 5 };

        public readonly Dictionary<string, (string species, int bp)[]> Pairs = new Dictionary<string, (string, int)[]>(StringComparer.Ordinal);
        public readonly Dictionary<string, string[]> Compatible = new Dictionary<string, string[]>(StringComparer.Ordinal);

        public static readonly BreedCatalog P1 = Create();

        static string Key(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? a + "__" + b : b + "__" + a;

        public (string species, int bp)[] Outcomes(string a, string b) => Pairs.TryGetValue(Key(a, b), out var o) ? o : null;

        public bool FamiliesCompatible(string famA, string famB) =>
            famA == famB || (Compatible.TryGetValue(famA, out var list) && Array.IndexOf(list, famB) >= 0);

        void Pair(string a, string b, params (string, int)[] weights) => Pairs[Key(a, b)] = weights;

        static BreedCatalog Create()
        {
            var c = new BreedCatalog();
            c.Compatible["FAM_001"] = new[] { "FAM_001" };
            c.Compatible["FAM_002"] = new[] { "FAM_002" };
            c.Compatible["FAM_003"] = new[] { "FAM_003" };
            c.Compatible["FAM_004"] = new[] { "FAM_004" };
            c.Compatible["FAM_005"] = new[] { "FAM_005" };
            c.Compatible["FAM_006"] = new[] { "FAM_006" };
            c.Pair("DRG_001", "DRG_001", ("DRG_001", 10000));
            c.Pair("DRG_001", "DRG_002", ("DRG_001", 5000), ("DRG_002", 5000));
            c.Pair("DRG_001", "DRG_003", ("DRG_001", 5000), ("DRG_003", 5000));
            c.Pair("DRG_001", "DRG_004", ("DRG_001", 5000), ("DRG_004", 5000));
            c.Pair("DRG_001", "DRG_005", ("DRG_001", 5000), ("DRG_005", 5000));
            c.Pair("DRG_002", "DRG_002", ("DRG_002", 10000));
            c.Pair("DRG_002", "DRG_003", ("DRG_002", 5000), ("DRG_003", 5000));
            c.Pair("DRG_002", "DRG_004", ("DRG_002", 5000), ("DRG_004", 5000));
            c.Pair("DRG_002", "DRG_005", ("DRG_002", 5000), ("DRG_005", 5000));
            c.Pair("DRG_003", "DRG_003", ("DRG_003", 10000));
            c.Pair("DRG_003", "DRG_004", ("DRG_003", 5000), ("DRG_004", 5000));
            c.Pair("DRG_003", "DRG_005", ("DRG_003", 5000), ("DRG_005", 5000));
            c.Pair("DRG_004", "DRG_004", ("DRG_004", 10000));
            c.Pair("DRG_004", "DRG_005", ("DRG_004", 5000), ("DRG_005", 5000));
            c.Pair("DRG_005", "DRG_005", ("DRG_005", 10000));
            c.Pair("DRG_006", "DRG_006", ("DRG_006", 10000));
            c.Pair("DRG_006", "DRG_007", ("DRG_006", 5000), ("DRG_007", 5000));
            c.Pair("DRG_006", "DRG_008", ("DRG_006", 5000), ("DRG_008", 5000));
            c.Pair("DRG_006", "DRG_009", ("DRG_006", 5000), ("DRG_009", 5000));
            c.Pair("DRG_006", "DRG_010", ("DRG_006", 5000), ("DRG_010", 5000));
            c.Pair("DRG_007", "DRG_007", ("DRG_007", 10000));
            c.Pair("DRG_007", "DRG_008", ("DRG_007", 5000), ("DRG_008", 5000));
            c.Pair("DRG_007", "DRG_009", ("DRG_007", 5000), ("DRG_009", 5000));
            c.Pair("DRG_007", "DRG_010", ("DRG_007", 5000), ("DRG_010", 5000));
            c.Pair("DRG_008", "DRG_008", ("DRG_008", 10000));
            c.Pair("DRG_008", "DRG_009", ("DRG_008", 5000), ("DRG_009", 5000));
            c.Pair("DRG_008", "DRG_010", ("DRG_008", 5000), ("DRG_010", 5000));
            c.Pair("DRG_009", "DRG_009", ("DRG_009", 10000));
            c.Pair("DRG_009", "DRG_010", ("DRG_009", 5000), ("DRG_010", 5000));
            c.Pair("DRG_010", "DRG_010", ("DRG_010", 10000));
            c.Pair("DRG_011", "DRG_011", ("DRG_011", 10000));
            c.Pair("DRG_011", "DRG_012", ("DRG_011", 5000), ("DRG_012", 5000));
            c.Pair("DRG_011", "DRG_013", ("DRG_011", 5000), ("DRG_013", 5000));
            c.Pair("DRG_011", "DRG_014", ("DRG_011", 5000), ("DRG_014", 5000));
            c.Pair("DRG_011", "DRG_015", ("DRG_011", 5000), ("DRG_015", 5000));
            c.Pair("DRG_012", "DRG_012", ("DRG_012", 10000));
            c.Pair("DRG_012", "DRG_013", ("DRG_012", 5000), ("DRG_013", 5000));
            c.Pair("DRG_012", "DRG_014", ("DRG_012", 5000), ("DRG_014", 5000));
            c.Pair("DRG_012", "DRG_015", ("DRG_012", 5000), ("DRG_015", 5000));
            c.Pair("DRG_013", "DRG_013", ("DRG_013", 10000));
            c.Pair("DRG_013", "DRG_014", ("DRG_013", 5000), ("DRG_014", 5000));
            c.Pair("DRG_013", "DRG_015", ("DRG_013", 5000), ("DRG_015", 5000));
            c.Pair("DRG_014", "DRG_014", ("DRG_014", 10000));
            c.Pair("DRG_014", "DRG_015", ("DRG_014", 5000), ("DRG_015", 5000));
            c.Pair("DRG_015", "DRG_015", ("DRG_015", 10000));
            c.Pair("DRG_016", "DRG_016", ("DRG_016", 10000));
            c.Pair("DRG_016", "DRG_017", ("DRG_016", 5000), ("DRG_017", 5000));
            c.Pair("DRG_016", "DRG_018", ("DRG_016", 5000), ("DRG_018", 5000));
            c.Pair("DRG_016", "DRG_019", ("DRG_016", 5000), ("DRG_019", 5000));
            c.Pair("DRG_016", "DRG_020", ("DRG_016", 5000), ("DRG_020", 5000));
            c.Pair("DRG_017", "DRG_017", ("DRG_017", 10000));
            c.Pair("DRG_017", "DRG_018", ("DRG_017", 5000), ("DRG_018", 5000));
            c.Pair("DRG_017", "DRG_019", ("DRG_017", 5000), ("DRG_019", 5000));
            c.Pair("DRG_017", "DRG_020", ("DRG_017", 5000), ("DRG_020", 5000));
            c.Pair("DRG_018", "DRG_018", ("DRG_018", 10000));
            c.Pair("DRG_018", "DRG_019", ("DRG_018", 5000), ("DRG_019", 5000));
            c.Pair("DRG_018", "DRG_020", ("DRG_018", 5000), ("DRG_020", 5000));
            c.Pair("DRG_019", "DRG_019", ("DRG_019", 10000));
            c.Pair("DRG_019", "DRG_020", ("DRG_019", 5000), ("DRG_020", 5000));
            c.Pair("DRG_020", "DRG_020", ("DRG_020", 10000));
            c.Pair("DRG_021", "DRG_021", ("DRG_021", 10000));
            c.Pair("DRG_021", "DRG_022", ("DRG_021", 5000), ("DRG_022", 5000));
            c.Pair("DRG_021", "DRG_023", ("DRG_021", 5000), ("DRG_023", 5000));
            c.Pair("DRG_021", "DRG_024", ("DRG_021", 5000), ("DRG_024", 5000));
            c.Pair("DRG_021", "DRG_025", ("DRG_021", 5000), ("DRG_025", 5000));
            c.Pair("DRG_022", "DRG_022", ("DRG_022", 10000));
            c.Pair("DRG_022", "DRG_023", ("DRG_022", 5000), ("DRG_023", 5000));
            c.Pair("DRG_022", "DRG_024", ("DRG_022", 5000), ("DRG_024", 5000));
            c.Pair("DRG_022", "DRG_025", ("DRG_022", 5000), ("DRG_025", 5000));
            c.Pair("DRG_023", "DRG_023", ("DRG_023", 10000));
            c.Pair("DRG_023", "DRG_024", ("DRG_023", 5000), ("DRG_024", 5000));
            c.Pair("DRG_023", "DRG_025", ("DRG_023", 5000), ("DRG_025", 5000));
            c.Pair("DRG_024", "DRG_024", ("DRG_024", 10000));
            c.Pair("DRG_024", "DRG_025", ("DRG_024", 5000), ("DRG_025", 5000));
            c.Pair("DRG_025", "DRG_025", ("DRG_025", 10000));
            c.Pair("DRG_026", "DRG_026", ("DRG_026", 10000));
            c.Pair("DRG_026", "DRG_027", ("DRG_026", 5000), ("DRG_027", 5000));
            c.Pair("DRG_026", "DRG_028", ("DRG_026", 5000), ("DRG_028", 5000));
            c.Pair("DRG_026", "DRG_029", ("DRG_026", 5000), ("DRG_029", 5000));
            c.Pair("DRG_026", "DRG_030", ("DRG_026", 5000), ("DRG_030", 5000));
            c.Pair("DRG_027", "DRG_027", ("DRG_027", 10000));
            c.Pair("DRG_027", "DRG_028", ("DRG_027", 5000), ("DRG_028", 5000));
            c.Pair("DRG_027", "DRG_029", ("DRG_027", 5000), ("DRG_029", 5000));
            c.Pair("DRG_027", "DRG_030", ("DRG_027", 5000), ("DRG_030", 5000));
            c.Pair("DRG_028", "DRG_028", ("DRG_028", 10000));
            c.Pair("DRG_028", "DRG_029", ("DRG_028", 5000), ("DRG_029", 5000));
            c.Pair("DRG_028", "DRG_030", ("DRG_028", 5000), ("DRG_030", 5000));
            c.Pair("DRG_029", "DRG_029", ("DRG_029", 10000));
            c.Pair("DRG_029", "DRG_030", ("DRG_029", 5000), ("DRG_030", 5000));
            c.Pair("DRG_030", "DRG_030", ("DRG_030", 10000));
            return c;
        }
    }
}
