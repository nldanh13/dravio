using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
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
    /// P1 release projection via Backend/Shared/tools/project-building-levels.mjs (manifest + resolver).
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

        /// <summary>P1 types only. The academy opens with research (P2) and is reached through Get.</summary>
        public IEnumerable<BuildingDef> All
        {
            get { foreach (var d in _byType.Values) if (d.TypeId != ResearchCatalog.AcademyType) yield return d; }
        }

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
            c.Add(ResearchCatalog.Academy());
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
                L(11, 10, 1, C(("gold", 4870), ("wood", 3890), ("stone", 2920), ("crystal", 48)), 86400, 0, 0, 0),
                L(12, 11, 1, C(("gold", 6420), ("wood", 5140), ("stone", 3850), ("crystal", 128)), 172800, 0, 0, 0),
                L(13, 12, 1, C(("gold", 8480), ("wood", 6780), ("stone", 5090), ("crystal", 170)), 259200, 0, 0, 0),
                L(14, 13, 1, C(("gold", 11200), ("wood", 8950), ("stone", 6720), ("crystal", 224)), 345600, 0, 0, 0),
                L(15, 14, 1, C(("gold", 14800), ("wood", 11800), ("stone", 8860), ("crystal", 295)), 432000, 0, 0, 0),
                L(16, 15, 1, C(("gold", 19500), ("wood", 15600), ("stone", 11700), ("crystal", 390)), 518400, 0, 0, 0),
                L(17, 16, 1, C(("gold", 25700), ("wood", 20600), ("stone", 15400), ("crystal", 515)), 604800, 0, 0, 0),
                L(18, 17, 1, C(("gold", 34000), ("wood", 27200), ("stone", 20400), ("crystal", 680)), 691200, 0, 0, 0),
                L(19, 18, 1, C(("gold", 44900), ("wood", 35900), ("stone", 26900), ("crystal", 897)), 1209600, 0, 0, 0),
                L(20, 19, 1, C(("gold", 59200), ("wood", 47400), ("stone", 35500), ("crystal", 1180)), 1382400, 0, 0, 0),
                L(21, 20, 1, C(("gold", 78200), ("wood", 62500), ("stone", 46900), ("crystal", 1560)), 1555200, 0, 0, 0),
                L(22, 21, 1, C(("gold", 103000), ("wood", 82500), ("stone", 61900), ("crystal", 2060)), 1728000, 0, 0, 0),
                L(23, 22, 1, C(("gold", 136000), ("wood", 109000), ("stone", 81700), ("crystal", 2720)), 1900800, 0, 0, 0),
                L(24, 23, 1, C(("gold", 180000), ("wood", 144000), ("stone", 108000), ("crystal", 3600)), 2073600, 0, 0, 0),
                L(25, 24, 1, C(("gold", 237000), ("wood", 190000), ("stone", 142000), ("crystal", 4750)), 2592000, 0, 0, 0),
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
                L(13, 13, 1, C(("gold", 4200), ("food", 4200)), 1747, 0, 0, 0),
                L(14, 14, 1, C(("gold", 5540), ("food", 5540)), 2183, 0, 0, 0),
                L(15, 15, 1, C(("gold", 7310), ("food", 7310)), 2729, 0, 0, 0),
                L(16, 16, 1, C(("gold", 9650), ("food", 9650)), 3411, 0, 0, 0),
                L(17, 17, 1, C(("gold", 12700), ("food", 12700)), 4264, 0, 0, 0),
                L(18, 18, 1, C(("gold", 16800), ("food", 16800)), 5330, 0, 0, 0),
                L(19, 19, 1, C(("gold", 22200), ("food", 22200)), 6662, 0, 0, 0),
                L(20, 20, 1, C(("gold", 29300), ("food", 29300)), 8327, 0, 0, 0),
                L(21, 21, 1, C(("gold", 38700), ("food", 38700)), 10409, 0, 0, 0),
                L(22, 22, 1, C(("gold", 51100), ("food", 51100)), 13011, 0, 0, 0),
                L(23, 23, 1, C(("gold", 67400), ("food", 67400)), 16264, 0, 0, 0),
                L(24, 24, 1, C(("gold", 89000), ("food", 89000)), 20329, 0, 0, 0),
                L(25, 25, 1, C(("gold", 117000), ("food", 117000)), 25411, 0, 0, 0),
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
                L(13, 13, 1, C(("gold", 5600)), 1747, 1311, 16780, 0),
                L(14, 14, 1, C(("gold", 7390)), 2183, 1547, 20420, 0),
                L(15, 15, 1, C(("gold", 9750)), 2729, 1826, 24833, 0),
                L(16, 16, 1, C(("gold", 12900)), 3411, 2155, 30170, 0),
                L(17, 17, 1, C(("gold", 17000)), 4264, 2543, 36619, 0),
                L(18, 18, 1, C(("gold", 22400)), 5330, 3001, 44414, 0),
                L(19, 19, 1, C(("gold", 29600)), 6662, 3541, 53823, 0),
                L(20, 20, 1, C(("gold", 39100)), 8327, 4178, 65176, 0),
                L(21, 21, 1, C(("gold", 51600)), 10409, 4930, 78880, 0),
                L(22, 22, 1, C(("gold", 68100)), 13011, 5818, 95415, 0),
                L(23, 23, 1, C(("gold", 89900)), 16264, 6865, 115332, 0),
                L(24, 24, 1, C(("gold", 119000)), 20329, 8101, 139337, 0),
                L(25, 25, 1, C(("gold", 157000)), 25411, 9559, 168238, 0),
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
                L(13, 13, 1, C(("gold", 4200)), 1747, 728, 9318, 0),
                L(14, 14, 1, C(("gold", 5540)), 2183, 859, 11338, 0),
                L(15, 15, 1, C(("gold", 7310)), 2729, 1014, 13790, 0),
                L(16, 16, 1, C(("gold", 9650)), 3411, 1197, 16758, 0),
                L(17, 17, 1, C(("gold", 12700)), 4264, 1412, 20332, 0),
                L(18, 18, 1, C(("gold", 16800)), 5330, 1667, 24671, 0),
                L(19, 19, 1, C(("gold", 22200)), 6662, 1967, 29898, 0),
                L(20, 20, 1, C(("gold", 29300)), 8327, 2321, 36207, 0),
                L(21, 21, 1, C(("gold", 38700)), 10409, 2739, 43824, 0),
                L(22, 22, 1, C(("gold", 51100)), 13011, 3232, 53004, 0),
                L(23, 23, 1, C(("gold", 67400)), 16264, 3814, 64075, 0),
                L(24, 24, 1, C(("gold", 89000)), 20329, 4500, 77400, 0),
                L(25, 25, 1, C(("gold", 117000)), 25411, 5310, 93456, 0),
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
                L(13, 13, 1, C(("gold", 5040), ("wood", 1400)), 1747, 583, 7462, 0),
                L(14, 14, 1, C(("gold", 6650), ("wood", 1850)), 2183, 687, 9068, 0),
                L(15, 15, 1, C(("gold", 8780), ("wood", 2440)), 2729, 811, 11029, 0),
                L(16, 16, 1, C(("gold", 11600), ("wood", 3220)), 3411, 957, 13398, 0),
                L(17, 17, 1, C(("gold", 15300), ("wood", 4250)), 4264, 1130, 16272, 0),
                L(18, 18, 1, C(("gold", 20200), ("wood", 5610)), 5330, 1333, 19728, 0),
                L(19, 19, 1, C(("gold", 26600), ("wood", 7400)), 6662, 1573, 23909, 0),
                L(20, 20, 1, C(("gold", 35200), ("wood", 9770)), 8327, 1857, 28969, 0),
                L(21, 21, 1, C(("gold", 46400), ("wood", 12900)), 10409, 2191, 35056, 0),
                L(22, 22, 1, C(("gold", 61300), ("wood", 17000)), 13011, 2585, 42393, 0),
                L(23, 23, 1, C(("gold", 80900), ("wood", 22500)), 16264, 3051, 51256, 0),
                L(24, 24, 1, C(("gold", 107000), ("wood", 29700)), 20329, 3600, 61920, 0),
                L(25, 25, 1, C(("gold", 141000), ("wood", 39200)), 25411, 4248, 74764, 0),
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
                L(13, 13, 1, C(("wood", 2800), ("stone", 2800)), 1747, 874, 11187, 0),
                L(14, 14, 1, C(("wood", 3690), ("stone", 3690)), 2183, 1031, 13609, 0),
                L(15, 15, 1, C(("wood", 4880), ("stone", 4880)), 2729, 1217, 16551, 0),
                L(16, 16, 1, C(("wood", 6440), ("stone", 6440)), 3411, 1436, 20104, 0),
                L(17, 17, 1, C(("wood", 8500), ("stone", 8500)), 4264, 1695, 24408, 0),
                L(18, 18, 1, C(("wood", 11200), ("stone", 11200)), 5330, 1762, 26077, 0),
                L(19, 19, 1, C(("wood", 14800), ("stone", 14800)), 6662, 1833, 27861, 0),
                L(20, 20, 1, C(("wood", 19500), ("stone", 19500)), 8327, 1906, 29733, 0),
                L(21, 21, 1, C(("wood", 25800), ("stone", 25800)), 10409, 1982, 31712, 0),
                L(22, 22, 1, C(("wood", 34000), ("stone", 34000)), 13011, 2062, 33816, 0),
                L(23, 23, 1, C(("wood", 44900), ("stone", 44900)), 16264, 2144, 36019, 0),
                L(24, 24, 1, C(("wood", 59300), ("stone", 59300)), 20329, 2230, 38356, 0),
                L(25, 25, 1, C(("wood", 78300), ("stone", 78300)), 25411, 2319, 40814, 0),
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
                L(13, 13, 1, C(("wood", 5600), ("stone", 4200)), 2620, 0, 0, 36644),
                L(14, 14, 1, C(("wood", 7390), ("stone", 5540)), 3275, 0, 0, 49469),
                L(15, 15, 1, C(("wood", 9750), ("stone", 7310)), 4093, 0, 0, 66784),
                L(16, 16, 1, C(("wood", 12900), ("stone", 9650)), 5116, 0, 0, 90158),
                L(17, 17, 1, C(("wood", 17000), ("stone", 12700)), 6395, 0, 0, 121713),
                L(18, 18, 1, C(("wood", 22400), ("stone", 16800)), 7994, 0, 0, 164313),
                L(19, 19, 1, C(("wood", 29600), ("stone", 22200)), 9993, 0, 0, 221823),
                L(20, 20, 1, C(("wood", 39100), ("stone", 29300)), 12491, 0, 0, 299461),
                L(21, 21, 1, C(("wood", 51600), ("stone", 38700)), 15613, 0, 0, 404273),
                L(22, 22, 1, C(("wood", 68100), ("stone", 51100)), 19516, 0, 0, 545769),
                L(23, 23, 1, C(("wood", 89900), ("stone", 67400)), 24395, 0, 0, 736788),
                L(24, 24, 1, C(("wood", 119000), ("stone", 89000)), 30494, 0, 0, 994664),
                L(25, 25, 1, C(("wood", 157000), ("stone", 117000)), 38117, 0, 0, 1342797),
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
                L(13, 13, 1, C(("gold", 42000), ("stone", 42000), ("crystal", 840)), 4366, 36, 460, 0),
                L(14, 14, 1, C(("gold", 55400), ("stone", 55400), ("crystal", 1110)), 5457, 42, 554, 0),
                L(15, 15, 1, C(("gold", 73100), ("stone", 73100), ("crystal", 1460)), 6822, 50, 680, 0),
                L(16, 16, 1, C(("gold", 96500), ("stone", 96500), ("crystal", 1930)), 8527, 59, 826, 0),
                L(17, 17, 1, C(("gold", 127000), ("stone", 127000), ("crystal", 2540)), 10659, 70, 1008, 0),
                L(18, 18, 1, C(("gold", 168000), ("stone", 168000), ("crystal", 3360)), 13323, 83, 1228, 0),
                L(19, 19, 1, C(("gold", 222000), ("stone", 222000), ("crystal", 4440)), 16654, 98, 1489, 0),
                L(20, 20, 1, C(("gold", 293000), ("stone", 293000), ("crystal", 5860)), 20817, 116, 1809, 0),
                L(21, 21, 1, C(("gold", 387000), ("stone", 387000), ("crystal", 7740)), 26021, 136, 2176, 0),
                L(22, 22, 1, C(("gold", 511000), ("stone", 511000), ("crystal", 10200)), 32527, 161, 2640, 0),
                L(23, 23, 1, C(("gold", 674000), ("stone", 674000), ("crystal", 13500)), 40658, 190, 3192, 0),
                L(24, 24, 1, C(("gold", 890000), ("stone", 890000), ("crystal", 17800)), 50822, 225, 3870, 0),
                L(25, 25, 1, C(("gold", 1170000), ("stone", 1170000), ("crystal", 23400)), 63528, 265, 4664, 0),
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
                L(13, 13, 1, C(("gold", 28000), ("stone", 28000), ("crystal", 560)), 4366, 0, 0, 3664),
                L(14, 14, 1, C(("gold", 36900), ("stone", 36900), ("crystal", 738)), 5457, 0, 0, 4946),
                L(15, 15, 1, C(("gold", 48800), ("stone", 48800), ("crystal", 976)), 6822, 0, 0, 6678),
                L(16, 16, 1, C(("gold", 64400), ("stone", 64400), ("crystal", 1290)), 8527, 0, 0, 9015),
                L(17, 17, 1, C(("gold", 85000), ("stone", 85000), ("crystal", 1700)), 10659, 0, 0, 12171),
                L(18, 18, 1, C(("gold", 112000), ("stone", 112000), ("crystal", 2240)), 13323, 0, 0, 16431),
                L(19, 19, 1, C(("gold", 148000), ("stone", 148000), ("crystal", 2960)), 16654, 0, 0, 22182),
                L(20, 20, 1, C(("gold", 195000), ("stone", 195000), ("crystal", 3900)), 20817, 0, 0, 29946),
                L(21, 21, 1, C(("gold", 258000), ("stone", 258000), ("crystal", 5160)), 26021, 0, 0, 40427),
                L(22, 22, 1, C(("gold", 340000), ("stone", 340000), ("crystal", 6800)), 32527, 0, 0, 54576),
                L(23, 23, 1, C(("gold", 449000), ("stone", 449000), ("crystal", 8980)), 40658, 0, 0, 73678),
                L(24, 24, 1, C(("gold", 593000), ("stone", 593000), ("crystal", 11900)), 50822, 0, 0, 99466),
                L(25, 25, 1, C(("gold", 783000), ("stone", 783000), ("crystal", 15700)), 63528, 0, 0, 134279),
            })
            {
                Category = "storage", UnlockHq = 10, MaxInstances = 1, Prebuilt = false,
                FirstBuildFree = false, SecondInstanceHq = 0, SecondInstanceCost = C(),
            });
        }
    }
}
