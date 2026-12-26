// Sinh từ GameData/GCD-1.0/equipment.json và equipment_rules.json. Không sửa tay.
// Gói bản địa hóa chưa có tên trang bị: tên en dùng chung name_vi.
using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    public sealed class GearDef
    {
        public string Id;
        public Text2 Name;
        /// <summary>attack · defense · support.</summary>
        public string Slot;
        public string Rarity;
        public int MinLevel;
        /// <summary>atk · def · hp · speed · production_pct · build_pct.</summary>
        public string Stat;
        public int BaseValue;
        public bool Percent;
        public int[] EnhanceStepPct;
        public string[] Families;
        /// <summary>P2: ô khảm, số dòng chỉ số phụ và các chỉ số có thể ra.</summary>
        public int Sockets, Substats;
        public string[] SubstatOptions;
    }

    /// <summary>Trang bị P1 và luật ô/cường hóa (D05-Detail §9, D19, S35 §1).</summary>
    public sealed class GearCatalog
    {
        public static readonly string[] Slots = { "attack", "defense", "support" };
        public static readonly int[] SlotUnlockLevel = { 5, 15, 25 };
        public const int MaxEnhance = 10;
        public const int PresetsPerDragon = 3;
        public const string StoneItem = "ITM_088";
        /// <summary>Chỉ số theo cấp đích − 1 (cấp +1 … +10).</summary>
        public static readonly int[] GoldBase = new[] { 200, 400, 600, 800, 1000, 1500, 2000, 2500, 3000, 4000 };
        public static readonly int[] Stones = new[] { 1, 1, 1, 1, 1, 2, 3, 4, 5, 6 };
        public static readonly int[] SuccessPercent = new[] { 100, 100, 100, 100, 100, 90, 80, 70, 60, 50 };
        public static readonly int[] PityFailMax = new[] { 0, 0, 0, 0, 0, 1, 1, 2, 2, 3 };
        /// <summary>Hệ số giá theo thời đại; P1 ở thời đại 1.</summary>
        public static readonly double[] EraMultiplier = { 1.0, 2.0, 4.5, 17.0, 53.0 };

        public readonly List<GearDef> All = new List<GearDef>();
        readonly Dictionary<string, GearDef> _byId = new Dictionary<string, GearDef>(StringComparer.Ordinal);

        public static readonly GearCatalog P1 = Create();

        /// <summary>Cả trang bị P2: chỉ máy chủ bật Forge mới làm ra. <see cref="All"/> vẫn chỉ có P1.</summary>
        public GearDef Get(string id) => id != null && _byId.TryGetValue(id, out var d) ? d : Forge.Def(id);

        public static int SlotIndex(string slot) => Array.IndexOf(Slots, slot);

        /// <summary>Tỷ lệ thành công khi đã trượt <paramref name="fails"/> lần ở cấp đích này: tuyến tính tới 100% ở lần cuối bảo hộ.</summary>
        public static int Chance(int target, int fails)
        {
            int p = SuccessPercent[target - 1], m = PityFailMax[target - 1];
            if (p >= 100 || m <= 0) return p;
            if (fails >= m) return 100;
            return p + (100 - p) * fails / m;
        }

        /// <summary>base_value × (1 + Σ enhance_step_pct[0:level]/100), làm tròn xuống 2 chữ số.</summary>
        public static double Value(GearDef d, int level)
        {
            int sum = 0;
            for (int i = 0; i < level && i < d.EnhanceStepPct.Length; i++) sum += d.EnhanceStepPct[i];
            return Math.Floor(d.BaseValue * (100.0 + sum)) / 100.0;
        }

        void Add(string id, Text2 name, string slot, string rarity, int minLevel, string stat, int baseValue, bool percent, int[] steps, string[] fams)
        {
            var d = new GearDef { Id = id, Name = name, Slot = slot, Rarity = rarity, MinLevel = minLevel, Stat = stat, BaseValue = baseValue, Percent = percent, EnhanceStepPct = steps, Families = fams };
            All.Add(d);
            _byId[id] = d;
        }

        static GearCatalog Create()
        {
            var c = new GearCatalog();
            c.Fill();
            return c;
        }

        void Fill()
        {
            Add("GEA_001", new Text2("Nanh Gỗ I", "Nanh Gỗ I"), "attack", "Common", 5, "atk", 8, false, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_001", "FAM_002", "FAM_003", "FAM_004", "FAM_005", "FAM_006" });
            Add("GEA_002", new Text2("Giáp Đá I", "Giáp Đá I"), "defense", "Common", 15, "def", 6, false, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_002", "FAM_003", "FAM_004", "FAM_005", "FAM_006" });
            Add("GEA_003", new Text2("Bùa Đồng I", "Bùa Đồng I"), "support", "Common", 25, "speed", 1, false, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_002", "FAM_003", "FAM_004", "FAM_005", "FAM_006" });
            Add("GEA_004", new Text2("Nanh Bạc I", "Nanh Bạc I"), "attack", "Common", 5, "atk", 8, false, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_001", "FAM_003", "FAM_004", "FAM_005", "FAM_006" });
            Add("GEA_005", new Text2("Giáp Tinh thể I", "Giáp Tinh thể I"), "defense", "Common", 15, "hp", 48, false, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_001", "FAM_003", "FAM_004", "FAM_005", "FAM_006" });
            Add("GEA_006", new Text2("Bùa Cổ I", "Bùa Cổ I"), "support", "Common", 25, "production_pct", 3, true, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_001", "FAM_003", "FAM_004", "FAM_005", "FAM_006" });
            Add("GEA_007", new Text2("Nanh Mây I", "Nanh Mây I"), "attack", "Common", 5, "atk", 8, false, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_001", "FAM_002", "FAM_004", "FAM_005", "FAM_006" });
            Add("GEA_008", new Text2("Giáp Sóng I", "Giáp Sóng I"), "defense", "Common", 15, "def", 6, false, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_001", "FAM_002", "FAM_004", "FAM_005", "FAM_006" });
            Add("GEA_009", new Text2("Bùa Lá I", "Bùa Lá I"), "support", "Common", 25, "build_pct", 3, true, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_001", "FAM_002", "FAM_004", "FAM_005", "FAM_006" });
            Add("GEA_010", new Text2("Nanh Sương I", "Nanh Sương I"), "attack", "Common", 5, "atk", 8, false, new[] { 6, 6, 6, 6, 6, 8, 8, 8, 10, 10 }, new[] { "FAM_001", "FAM_002", "FAM_003", "FAM_005", "FAM_006" });
        }
    }
}
