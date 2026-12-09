using System;
using System.Collections.Generic;

namespace Dravio.Domain.State
{
    /// <summary>Một cấp công trình theo building_levels_release (nhà chính theo hq_levels_release).</summary>
    public sealed class BuildingLevelDef
    {
        public int Level;
        public int MinHq;
        public int Steps;
        /// <summary>Giá mỗi bậc để lên cấp này.</summary>
        public IReadOnlyList<(string res, long amount)> CostEachStep;
        public long SecondsEachStep;
        public double RatePerHour;
        public long Capacity;
        public long Protection;
    }

    public sealed class BuildingDef
    {
        public readonly string TypeId;
        public readonly Text2 Name;
        /// <summary>Tài nguyên sản xuất, null nếu không sản xuất.</summary>
        public readonly string Produces;
        public readonly int MaxLevel;
        /// <summary>buildings.footprint (vuông, số ô mỗi cạnh).</summary>
        public readonly int Footprint;
        /// <summary>Nhóm tab danh mục xây: production · dragon · storage · hq (không bán).</summary>
        public string Category;
        public int UnlockHq = 1;
        public int MaxInstances = 1;
        /// <summary>Có sẵn từ đầu (không xây mới, chỉ di chuyển).</summary>
        public bool Prebuilt;
        public bool FirstBuildFree;
        /// <summary>buildings.second_instance: cái thứ hai mở ở Nhà chính này với giá riêng; 0 khi không có.</summary>
        public int SecondInstanceHq;
        public IReadOnlyList<(string res, long amount)> SecondInstanceCost = Array.Empty<(string, long)>();
        readonly BuildingLevelDef[] _levels;

        public BuildingDef(string typeId, Text2 name, string produces, int maxLevel, int footprint, BuildingLevelDef[] levels)
        {
            Footprint = footprint;
            TypeId = typeId;
            Name = name;
            Produces = produces;
            MaxLevel = maxLevel;
            _levels = levels;
        }

        /// <summary>Định nghĩa cấp, null khi ngoài bảng (cấp tối đa hoặc chưa chép vào bản giả).</summary>
        public BuildingLevelDef Level(int level) => level >= 1 && level <= _levels.Length ? _levels[level - 1] : null;
    }

    /// <summary>
    /// Catalog công trình P1 cho khung UI: 9 loại, cấp 1–12, số chép nguyên từ GameData/GCD-1.0
    /// (buildings, building_levels_release, hq_levels_release) bằng script, chưa đọc theo config_version.
    /// Khi có CatalogCache thì thay lớp này bằng resolver, giữ nguyên presenter.
    /// </summary>
    public sealed class BuildingCatalog
    {
        public const string Hq = "BLD_001";
        public const string Warehouse = "BLD_008";

        /// <summary>Cạnh lưới đảo và vùng đã mở ở Nhà chính 1–4 (hq_levels.max_unlock_grid = 32), đặt giữa đảo.</summary>
        public const int IslandSize = 64;
        public const int UnlockedGrid = 32;

        readonly Dictionary<string, BuildingDef> _byType = new Dictionary<string, BuildingDef>(StringComparer.Ordinal);

        public BuildingDef Get(string typeId) => _byType.TryGetValue(typeId, out var d) ? d : null;

        public IEnumerable<BuildingDef> All => _byType.Values;

        /// <summary>Số tối đa được xây ở cấp Nhà chính này (max_instances, cái thứ hai theo second_instance.hq).</summary>
        public static int MaxAt(BuildingDef d, int hq) =>
            d.SecondInstanceHq > 0 ? (hq >= d.SecondInstanceHq ? d.MaxInstances : 1) : d.MaxInstances;

        void Add(BuildingDef d) => _byType[d.TypeId] = d;

        static (string, long)[] C(params (string, long)[] items) => items;

        static BuildingLevelDef L(int level, int minHq, int steps, (string, long)[] cost, long seconds, double rate, long cap, long prot) =>
            new BuildingLevelDef
            {
                Level = level, MinHq = minHq, Steps = steps, CostEachStep = cost, SecondsEachStep = seconds,
                RatePerHour = rate, Capacity = cap, Protection = prot,
            };

        public static readonly BuildingCatalog P1 = Create();

        static BuildingCatalog Create()
        {
            var c = new BuildingCatalog();
            c.Fill();
            return c;
        }

        void Fill()
        {
            Add(new BuildingDef("BLD_001", new Text2("Nhà chính", "Main Hall"), null, 25, 5, new[]
            {
                L(1, 1, 1, C(), 0, 0, 0, 0),
                L(2, 1, 1, C(("gold", 400), ("wood", 320)), 300, 0, 0, 0),
                L(3, 2, 1, C(("gold", 528), ("wood", 422), ("stone", 317)), 600, 0, 0, 0),
                L(4, 3, 1, C(("gold", 697), ("wood", 558), ("stone", 418)), 900, 0, 0, 0),
                L(5, 4, 1, C(("gold", 920), ("wood", 736), ("stone", 552)), 1800, 0, 0, 0),
                L(6, 5, 1, C(("gold", 1210), ("wood", 972), ("stone", 729)), 3600, 0, 0, 0),
                L(7, 6, 1, C(("gold", 1600), ("wood", 1280), ("stone", 962)), 7200, 0, 0, 0),
                L(8, 7, 1, C(("gold", 2120), ("wood", 1690), ("stone", 1270)), 14400, 0, 0, 0),
                L(9, 8, 1, C(("gold", 2790), ("wood", 2230), ("stone", 1680)), 21600, 0, 0, 0),
                L(10, 9, 1, C(("gold", 3690), ("wood", 2950), ("stone", 2210)), 28800, 0, 0, 0),
                L(11, 10, 1, C(("gold", 4870), ("wood", 3890), ("stone", 2920), ("crystal", 97)), 86400, 0, 0, 0),
                L(12, 11, 1, C(("gold", 6420), ("wood", 5140), ("stone", 3850), ("crystal", 128)), 172800, 0, 0, 0),
            })
            {
                Category = "hq", UnlockHq = 1, MaxInstances = 1, Prebuilt = true,
                FirstBuildFree = false, SecondInstanceHq = 0, SecondInstanceCost = C(),
            });
            Add(new BuildingDef("BLD_003", new Text2("Tổ rồng", "Dragon Nest"), null, 25, 3, new[]
            {
                L(1, 1, 1, C(("gold", 150), ("food", 150)), 120, 0, 0, 0),
                L(2, 2, 1, C(("gold", 198), ("food", 198)), 150, 0, 0, 0),
                L(3, 3, 1, C(("gold", 261), ("food", 261)), 188, 0, 0, 0),
                L(4, 4, 1, C(("gold", 345), ("food", 345)), 235, 0, 0, 0),
                L(5, 5, 1, C(("gold", 455), ("food", 455)), 293, 0, 0, 0),
                L(6, 6, 1, C(("gold", 601), ("food", 601)), 367, 0, 0, 0),
                L(7, 7, 1, C(("gold", 793), ("food", 793)), 458, 0, 0, 0),
                L(8, 8, 1, C(("gold", 1050), ("food", 1050)), 573, 0, 0, 0),
                L(9, 9, 1, C(("gold", 1380), ("food", 1380)), 716, 0, 0, 0),
                L(10, 10, 1, C(("gold", 1820), ("food", 1820)), 895, 0, 0, 0),
                L(11, 11, 1, C(("gold", 2410), ("food", 2410)), 1118, 0, 0, 0),
                L(12, 12, 1, C(("gold", 3180), ("food", 3180)), 1397, 0, 0, 0),
            })
            {
                Category = "dragon", UnlockHq = 1, MaxInstances = 1, Prebuilt = true,
                FirstBuildFree = false, SecondInstanceHq = 0, SecondInstanceCost = C(),
            });
            Add(new BuildingDef("BLD_004", new Text2("Nông trại", "Farm"), "food", 25, 3, new[]
            {
                L(1, 1, 1, C(("gold", 200)), 120, 180, 1440, 0),
                L(2, 2, 1, C(("gold", 264)), 150, 212, 1780, 0),
                L(3, 3, 1, C(("gold", 348)), 188, 250, 2200, 0),
                L(4, 4, 1, C(("gold", 460)), 235, 295, 2714, 0),
                L(5, 5, 1, C(("gold", 607)), 293, 348, 3340, 0),
                L(6, 6, 1, C(("gold", 801)), 367, 411, 4110, 0),
                L(7, 7, 1, C(("gold", 1060)), 458, 485, 5044, 0),
                L(8, 8, 1, C(("gold", 1400)), 573, 573, 6188, 0),
                L(9, 9, 1, C(("gold", 1840)), 716, 676, 7571, 0),
                L(10, 10, 1, C(("gold", 2430)), 895, 798, 9256, 0),
                L(11, 11, 1, C(("gold", 3210)), 1118, 942, 11304, 0),
                L(12, 12, 1, C(("gold", 4240)), 1397, 1111, 13776, 0),
            })
            {
                Category = "production", UnlockHq = 1, MaxInstances = 2, Prebuilt = false,
                FirstBuildFree = true, SecondInstanceHq = 10, SecondInstanceCost = C(("gold", 900)),
            });
            Add(new BuildingDef("BLD_005", new Text2("Xưởng gỗ", "Lumber Mill"), "wood", 25, 3, new[]
            {
                L(1, 1, 1, C(("gold", 150)), 120, 100, 800, 0),
                L(2, 2, 1, C(("gold", 198)), 150, 118, 991, 0),
                L(3, 3, 1, C(("gold", 261)), 188, 139, 1223, 0),
                L(4, 4, 1, C(("gold", 345)), 235, 164, 1508, 0),
                L(5, 5, 1, C(("gold", 455)), 293, 193, 1852, 0),
                L(6, 6, 1, C(("gold", 601)), 367, 228, 2280, 0),
                L(7, 7, 1, C(("gold", 793)), 458, 269, 2797, 0),
                L(8, 8, 1, C(("gold", 1050)), 573, 318, 3434, 0),
                L(9, 9, 1, C(("gold", 1380)), 716, 375, 4200, 0),
                L(10, 10, 1, C(("gold", 1820)), 895, 443, 5138, 0),
                L(11, 11, 1, C(("gold", 2410)), 1118, 523, 6276, 0),
                L(12, 12, 1, C(("gold", 3180)), 1397, 617, 7650, 0),
            })
            {
                Category = "production", UnlockHq = 1, MaxInstances = 1, Prebuilt = false,
                FirstBuildFree = false, SecondInstanceHq = 0, SecondInstanceCost = C(),
            });
            Add(new BuildingDef("BLD_006", new Text2("Mỏ đá", "Stone Quarry"), "stone", 25, 3, new[]
            {
                L(1, 1, 1, C(("gold", 180), ("wood", 50)), 120, 80, 640, 0),
                L(2, 2, 1, C(("gold", 238), ("wood", 66)), 150, 94, 789, 0),
                L(3, 3, 1, C(("gold", 314), ("wood", 87)), 188, 111, 976, 0),
                L(4, 4, 1, C(("gold", 414), ("wood", 115)), 235, 131, 1205, 0),
                L(5, 5, 1, C(("gold", 546), ("wood", 152)), 293, 155, 1488, 0),
                L(6, 6, 1, C(("gold", 721), ("wood", 200)), 367, 183, 1830, 0),
                L(7, 7, 1, C(("gold", 952), ("wood", 264)), 458, 215, 2236, 0),
                L(8, 8, 1, C(("gold", 1260), ("wood", 349)), 573, 254, 2743, 0),
                L(9, 9, 1, C(("gold", 1660), ("wood", 461)), 716, 300, 3360, 0),
                L(10, 10, 1, C(("gold", 2190), ("wood", 608)), 895, 354, 4106, 0),
                L(11, 11, 1, C(("gold", 2890), ("wood", 803)), 1118, 418, 5016, 0),
                L(12, 12, 1, C(("gold", 3820), ("wood", 1060)), 1397, 494, 6125, 0),
            })
            {
                Category = "production", UnlockHq = 1, MaxInstances = 1, Prebuilt = false,
                FirstBuildFree = false, SecondInstanceHq = 0, SecondInstanceCost = C(),
            });
            Add(new BuildingDef("BLD_007", new Text2("Mỏ vàng", "Gold Mine"), "gold", 25, 3, new[]
            {
                L(1, 1, 1, C(("wood", 100), ("stone", 100)), 120, 120, 960, 0),
                L(2, 2, 1, C(("wood", 132), ("stone", 132)), 150, 141, 1184, 0),
                L(3, 3, 1, C(("wood", 174), ("stone", 174)), 188, 167, 1469, 0),
                L(4, 4, 1, C(("wood", 230), ("stone", 230)), 235, 197, 1812, 0),
                L(5, 5, 1, C(("wood", 304), ("stone", 304)), 293, 232, 2227, 0),
                L(6, 6, 1, C(("wood", 401), ("stone", 401)), 367, 274, 2740, 0),
                L(7, 7, 1, C(("wood", 529), ("stone", 529)), 458, 323, 3359, 0),
                L(8, 8, 1, C(("wood", 698), ("stone", 698)), 573, 382, 4125, 0),
                L(9, 9, 1, C(("wood", 922), ("stone", 922)), 716, 451, 5051, 0),
                L(10, 10, 1, C(("wood", 1220), ("stone", 1220)), 895, 532, 6171, 0),
                L(11, 11, 1, C(("wood", 1610), ("stone", 1610)), 1118, 628, 7536, 0),
                L(12, 12, 1, C(("wood", 2120), ("stone", 2120)), 1397, 741, 9188, 0),
            })
            {
                Category = "production", UnlockHq = 1, MaxInstances = 2, Prebuilt = false,
                FirstBuildFree = false, SecondInstanceHq = 18, SecondInstanceCost = C(("wood", 1700), ("stone", 1700)),
            });
            Add(new BuildingDef("BLD_008", new Text2("Kho cơ bản", "Warehouse"), null, 25, 3, new[]
            {
                L(1, 1, 1, C(("wood", 200), ("stone", 150)), 180, 0, 0, 1000),
                L(2, 2, 1, C(("wood", 264), ("stone", 198)), 225, 0, 0, 1350),
                L(3, 3, 1, C(("wood", 348), ("stone", 261)), 282, 0, 0, 1822),
                L(4, 4, 1, C(("wood", 460), ("stone", 345)), 352, 0, 0, 2460),
                L(5, 5, 1, C(("wood", 607), ("stone", 455)), 440, 0, 0, 3321),
                L(6, 6, 1, C(("wood", 801), ("stone", 601)), 550, 0, 0, 4484),
                L(7, 7, 1, C(("wood", 1060), ("stone", 793)), 687, 0, 0, 6053),
                L(8, 8, 1, C(("wood", 1400), ("stone", 1050)), 859, 0, 0, 8172),
                L(9, 9, 1, C(("wood", 1840), ("stone", 1380)), 1073, 0, 0, 11032),
                L(10, 10, 1, C(("wood", 2430), ("stone", 1820)), 1342, 0, 0, 14893),
                L(11, 11, 1, C(("wood", 3210), ("stone", 2410)), 1677, 0, 0, 20106),
                L(12, 12, 1, C(("wood", 4240), ("stone", 3180)), 2096, 0, 0, 27143),
            })
            {
                Category = "storage", UnlockHq = 1, MaxInstances = 1, Prebuilt = false,
                FirstBuildFree = false, SecondInstanceHq = 0, SecondInstanceCost = C(),
            });
            Add(new BuildingDef("BLD_010", new Text2("Mỏ tinh thể", "Crystal Mine"), "crystal", 25, 3, new[]
            {
                L(1, 10, 1, C(("gold", 1500), ("stone", 1500)), 300, 5, 40, 0),
                L(2, 10, 1, C(("gold", 1980), ("stone", 1980), ("crystal", 40)), 375, 5, 42, 0),
                L(3, 10, 1, C(("gold", 2610), ("stone", 2610), ("crystal", 52)), 469, 6, 52, 0),
                L(4, 10, 1, C(("gold", 3450), ("stone", 3450), ("crystal", 69)), 586, 8, 73, 0),
                L(5, 10, 1, C(("gold", 4550), ("stone", 4550), ("crystal", 91)), 733, 9, 86, 0),
                L(6, 10, 1, C(("gold", 6010), ("stone", 6010), ("crystal", 120)), 916, 11, 110, 0),
                L(7, 10, 1, C(("gold", 7930), ("stone", 7930), ("crystal", 159)), 1145, 13, 135, 0),
                L(8, 10, 1, C(("gold", 10500), ("stone", 10500), ("crystal", 210)), 1431, 15, 162, 0),
                L(9, 10, 1, C(("gold", 13800), ("stone", 13800), ("crystal", 276)), 1789, 18, 201, 0),
                L(10, 10, 1, C(("gold", 18200), ("stone", 18200), ("crystal", 364)), 2236, 22, 255, 0),
                L(11, 11, 1, C(("gold", 24100), ("stone", 24100), ("crystal", 482)), 2794, 26, 312, 0),
                L(12, 12, 1, C(("gold", 31800), ("stone", 31800), ("crystal", 636)), 3493, 30, 372, 0),
            })
            {
                Category = "production", UnlockHq = 10, MaxInstances = 1, Prebuilt = false,
                FirstBuildFree = false, SecondInstanceHq = 0, SecondInstanceCost = C(),
            });
            Add(new BuildingDef("BLD_011", new Text2("Kho tinh thể", "Crystal Vault"), null, 25, 2, new[]
            {
                L(1, 10, 1, C(("gold", 1000), ("stone", 1000)), 300, 0, 0, 100),
                L(2, 10, 1, C(("gold", 1320), ("stone", 1320), ("crystal", 26)), 375, 0, 0, 135),
                L(3, 10, 1, C(("gold", 1740), ("stone", 1740), ("crystal", 35)), 469, 0, 0, 182),
                L(4, 10, 1, C(("gold", 2300), ("stone", 2300), ("crystal", 46)), 586, 0, 0, 246),
                L(5, 10, 1, C(("gold", 3040), ("stone", 3040), ("crystal", 61)), 733, 0, 0, 332),
                L(6, 10, 1, C(("gold", 4010), ("stone", 4010), ("crystal", 80)), 916, 0, 0, 448),
                L(7, 10, 1, C(("gold", 5290), ("stone", 5290), ("crystal", 106)), 1145, 0, 0, 605),
                L(8, 10, 1, C(("gold", 6980), ("stone", 6980), ("crystal", 140)), 1431, 0, 0, 817),
                L(9, 10, 1, C(("gold", 9220), ("stone", 9220), ("crystal", 184)), 1789, 0, 0, 1103),
                L(10, 10, 1, C(("gold", 12200), ("stone", 12200), ("crystal", 244)), 2236, 0, 0, 1489),
                L(11, 11, 1, C(("gold", 16100), ("stone", 16100), ("crystal", 322)), 2794, 0, 0, 2010),
                L(12, 12, 1, C(("gold", 21200), ("stone", 21200), ("crystal", 424)), 3493, 0, 0, 2714),
            })
            {
                Category = "storage", UnlockHq = 10, MaxInstances = 1, Prebuilt = false,
                FirstBuildFree = false, SecondInstanceHq = 0, SecondInstanceCost = C(),
            });
        }
    }
}
