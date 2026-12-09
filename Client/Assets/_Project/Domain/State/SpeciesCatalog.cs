// Sinh từ GameData/GCD-1.0/dragons.json, families.json và localization/core-vi-en-v1.json. Không sửa tay.
using System;
using System.Collections.Generic;

namespace Dravio.Domain.State
{
    public sealed class SpeciesDef
    {
        public string Id;
        public Text2 Name;
        public string FamilyId;
        public string Element;
        /// <summary>small · medium · large.</summary>
        public string Size;
        public string BaseRarity;
        /// <summary>Thời gian ấp ở độ hiếm Phổ thông (đã gồm hệ số cỡ).</summary>
        public int HatchSecondsCommon;
        public string EggPattern;
        /// <summary>Nguồn trứng: tutorial, PVE_00n, QST_00n.</summary>
        public string Source;
    }

    /// <summary>Loài rồng P1 và luật kho trứng/ô ấp (egg_storage_rules.json, D07-Detail §6, H02 §4.6).</summary>
    public sealed class SpeciesCatalog
    {
        public const int EggSlotsBase = 6, EggSlotsMax = 26, EggSlotsPerTwoNestLevels = 1;
        /// <summary>P1 chỉ có 1 ô ấp; ô 2–3 mở bằng nghiên cứu (P2) nên không vẽ.</summary>
        public const int HatchSlotsP1 = 1;
        public const int HatchMinSeconds = 1800, HatchMaxSeconds = 86400;
        public static readonly string[] Rarities = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Primordial" };
        static readonly int[] RarityFactor = { 1, 2, 4, 8, 16, 24, 32 };

        public readonly List<SpeciesDef> All = new List<SpeciesDef>();
        readonly Dictionary<string, SpeciesDef> _byId = new Dictionary<string, SpeciesDef>(StringComparer.Ordinal);
        /// <summary>Tên họ (chỉ có tiếng Việt trong dữ liệu).</summary>
        public readonly Dictionary<string, string> Families = new Dictionary<string, string>(StringComparer.Ordinal);

        public SpeciesDef Get(string id) => id != null && _byId.TryGetValue(id, out var d) ? d : null;

        public static int RarityIndex(string rarity) => Math.Max(0, Array.IndexOf(Rarities, rarity));

        /// <summary>Kho trứng: 6, +1 mỗi 2 cấp Tổ rồng, tối đa 26.</summary>
        public static int EggCap(int nestLevel) => Math.Min(EggSlotsMax, EggSlotsBase + nestLevel / 2 * EggSlotsPerTwoNestLevels);

        /// <summary>H02 §4.6: 30 phút × hệ số độ hiếm × hệ số cỡ, chặn 30 phút–24 giờ.</summary>
        public int HatchSeconds(string speciesId, string rarity)
        {
            var s = Get(speciesId);
            int baseSec = s?.HatchSecondsCommon ?? HatchMinSeconds;
            long sec = (long)baseSec * RarityFactor[RarityIndex(rarity)];
            return (int)Math.Max(HatchMinSeconds, Math.Min(HatchMaxSeconds, sec));
        }

        void Add(string id, Text2 name, string family, string element, string size, string rarity, int hatch, string egg, string source)
        {
            var d = new SpeciesDef { Id = id, Name = name, FamilyId = family, Element = element, Size = size, BaseRarity = rarity,
                HatchSecondsCommon = hatch, EggPattern = egg, Source = source };
            All.Add(d);
            _byId[id] = d;
        }

        public static readonly SpeciesCatalog P1 = CreateP1();

        public static SpeciesCatalog CreateP1()
        {
            var c = new SpeciesCatalog();
            c.Fill();
            return c;
        }

        void Fill()
        {
            Families["FAM_001"] = "Lâm long";
            Families["FAM_002"] = "Dực long";
            Families["FAM_003"] = "Thạch long";
            Families["FAM_004"] = "Xà long";
            Families["FAM_005"] = "Vũ long";
            Families["FAM_006"] = "Hải long";
            Add("DRG_001", new Text2("Rồng Mộc", "Woodland Dragon"), "FAM_001", "wood", "small", "Common", 1800, "chấm", "tutorial");
            Add("DRG_002", new Text2("Rồng Rêu", "Moss Dragon"), "FAM_001", "wood", "small", "Common", 1800, "vòng", "PVE_001");
            Add("DRG_003", new Text2("Rồng Dương Xỉ", "Fern Dragon"), "FAM_001", "wind", "small", "Common", 1800, "sọc", "PVE_002");
            Add("DRG_004", new Text2("Rồng Nấm", "Spore Dragon"), "FAM_001", "dark", "small", "Common", 1800, "vảy", "PVE_003");
            Add("DRG_005", new Text2("Rồng Cổ Thụ", "Ancient Oak Dragon"), "FAM_001", "wood", "small", "Common", 1800, "trơn", "PVE_004");
            Add("DRG_006", new Text2("Rồng Lửa", "Flame Dragon"), "FAM_002", "fire", "medium", "Common", 2700, "chấm", "PVE_005");
            Add("DRG_007", new Text2("Rồng Mây", "Cloud Dragon"), "FAM_002", "wind", "medium", "Common", 2700, "vòng", "PVE_006");
            Add("DRG_008", new Text2("Rồng Sét", "Thunder Dragon"), "FAM_002", "lightning", "medium", "Common", 2700, "sọc", "PVE_007");
            Add("DRG_009", new Text2("Rồng Bình Minh", "Dawn Dragon"), "FAM_002", "light", "medium", "Common", 2700, "vảy", "PVE_008");
            Add("DRG_010", new Text2("Rồng Hoàng Hôn", "Dusk Dragon"), "FAM_002", "dark", "medium", "Common", 2700, "trơn", "PVE_009");
            Add("DRG_011", new Text2("Rồng Đá", "Stone Dragon"), "FAM_003", "earth", "large", "Common", 3600, "chấm", "PVE_010");
            Add("DRG_012", new Text2("Rồng Quặng", "Ore Dragon"), "FAM_003", "earth", "large", "Common", 3600, "vòng", "PVE_011");
            Add("DRG_013", new Text2("Rồng Núi Lửa", "Volcano Dragon"), "FAM_003", "fire", "large", "Common", 3600, "sọc", "PVE_012");
            Add("DRG_014", new Text2("Rồng Sa Thạch", "Sandstone Dragon"), "FAM_003", "earth", "large", "Common", 3600, "vảy", "PVE_013");
            Add("DRG_015", new Text2("Rồng Băng Sơn", "Glacier Dragon"), "FAM_003", "ice", "large", "Common", 3600, "trơn", "PVE_014");
            Add("DRG_016", new Text2("Rồng Dòng Sông", "River Dragon"), "FAM_004", "water", "medium", "Common", 2700, "chấm", "PVE_015");
            Add("DRG_017", new Text2("Rồng Lốc", "Whirlwind Dragon"), "FAM_004", "wind", "medium", "Common", 2700, "vòng", "PVE_016");
            Add("DRG_018", new Text2("Rồng Tinh Vân", "Nebula Dragon"), "FAM_004", "lightning", "medium", "Common", 2700, "sọc", "PVE_017");
            Add("DRG_019", new Text2("Rồng Nguyệt", "Moon Dragon"), "FAM_004", "light", "medium", "Common", 2700, "vảy", "PVE_018");
            Add("DRG_020", new Text2("Rồng Hắc Xà", "Black Serpent Dragon"), "FAM_004", "dark", "medium", "Common", 2700, "trơn", "PVE_019");
            Add("DRG_021", new Text2("Rồng Gió", "Wind Dragon"), "FAM_005", "wind", "small", "Common", 1800, "chấm", "QST_001");
            Add("DRG_022", new Text2("Rồng Tuyết", "Snow Dragon"), "FAM_005", "ice", "small", "Common", 1800, "vòng", "QST_002");
            Add("DRG_023", new Text2("Rồng Chớp", "Lightning Dragon"), "FAM_005", "lightning", "small", "Common", 1800, "sọc", "QST_003");
            Add("DRG_024", new Text2("Rồng Nắng", "Sunlight Dragon"), "FAM_005", "light", "small", "Common", 1800, "vảy", "QST_004");
            Add("DRG_025", new Text2("Rồng Sương", "Mist Dragon"), "FAM_005", "ice", "small", "Common", 1800, "trơn", "QST_005");
            Add("DRG_026", new Text2("Rồng Nước", "Water Dragon"), "FAM_006", "water", "medium", "Common", 2700, "chấm", "QST_006");
            Add("DRG_027", new Text2("Rồng San Hô", "Coral Dragon"), "FAM_006", "wood", "medium", "Common", 2700, "vòng", "QST_007");
            Add("DRG_028", new Text2("Rồng Sóng", "Wave Dragon"), "FAM_006", "water", "medium", "Common", 2700, "sọc", "QST_008");
            Add("DRG_029", new Text2("Rồng Hàn Hải", "Frostsea Dragon"), "FAM_006", "ice", "medium", "Common", 2700, "vảy", "QST_009");
            Add("DRG_030", new Text2("Rồng Vực Sâu", "Abyss Dragon"), "FAM_006", "dark", "medium", "Common", 2700, "trơn", "QST_010");
        }
    }
}
