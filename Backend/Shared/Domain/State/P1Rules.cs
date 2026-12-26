namespace WingsToLight.Domain.State
{
    /// <summary>
    /// Ngưỡng hiển thị dùng cho khung UI. Giá trị chép từ GameData/GCD-1.0 (biology_rules, builder_rules,
    /// ui spec H03) để dữ liệu giả hợp lý. Khi có CatalogCache thì đọc qua resolver theo config_version,
    /// không sửa số ở đây.
    /// </summary>
    public sealed class P1Rules
    {
        /// <summary>Thứ tự ô tài nguyên HUD (UX08 B1).</summary>
        public string[] ResourceOrder = { "gold", "food", "wood", "stone", "crystal", "diamond" };
        public int CrystalVisibleFromHq = 10;
        /// <summary>resources.json protection_base: ngưỡng bảo vệ gốc mỗi tài nguyên (kim cương protected_all, không có dòng).</summary>
        public System.Collections.Generic.Dictionary<string, long> ProtectionBase = new System.Collections.Generic.Dictionary<string, long>
        {
            { "gold", 1000 }, { "food", 1000 }, { "wood", 1000 }, { "stone", 1000 }, { "crystal", 100 },
        };
        /// <summary>Tài nguyên mà Kho cơ bản (BLD_008) bảo vệ; tinh thể thuộc Kho tinh thể (BLD_011, ngoài P1).</summary>
        public string[] WarehouseResources = { "gold", "food", "wood", "stone" };
        public int MailBagVisibleFromHq = 2;
        public int CodexVisibleFromHq = 3;
        public int PveVisibleFromHq = 3;
        /// <summary>builder_rules.unlock[i].hq cho 3 ô thợ HUD.</summary>
        public int[] BuilderUnlockHq = { 1, 1, 4 };

        /// <summary>biology_rules.hunger_bands: [min, work_efficiency]. Băng đầu là "không đói".</summary>
        public int HungerNormalMin = 25;
        public int HungerStarvingMax = 9;
        public double HungryEfficiency = 0.5;
        public int EnergyStopBelow = 20;
        /// <summary>D24.18 / H04 §1: sức khỏe dưới mức này là thấp.</summary>
        public int HealthLowBelow = 40;
        /// <summary>biology_rules.food_per_hunger_point theo tuổi.</summary>
        public int FoodPerPointBaby = 1, FoodPerPointJuvenile = 2, FoodPerPointAdult = 3;

        /// <summary>biology_rules.day_night_seconds: ngày 4500, hoàng hôn 600, đêm 1500, bình minh 600 (120 phút, D06.48).</summary>
        public WingsToLight.Core.DayNightCycle DayNight = new WingsToLight.Core.DayNightCycle(4500, 600, 1500, 600);

        public int FoodPerPoint(AgeStage age) =>
            age == AgeStage.Baby ? FoodPerPointBaby : age == AgeStage.Juvenile ? FoodPerPointJuvenile : FoodPerPointAdult;

        /// <summary>Catalog công trình P1 (cấp, giá, sản lượng) cho panel công trình.</summary>
        public BuildingCatalog Buildings = BuildingCatalog.P1;
        /// <summary>Nhiệm vụ chính/ngày/tuần P1.</summary>
        public QuestCatalog Quests = QuestCatalog.P1;
        /// <summary>Vật phẩm P1 cho túi đồ.</summary>
        public ItemCatalog Items = ItemCatalog.P1;
        /// <summary>20 màn PvE P1.</summary>
        public PveCatalog Pve = PveCatalog.P1;
        /// <summary>Loài rồng P1, thời gian ấp, kho trứng.</summary>
        public SpeciesCatalog Species = SpeciesCatalog.P1;
        /// <summary>Luật lai tạo và bảng loài con.</summary>
        public BreedCatalog Breed = BreedCatalog.P1;
        /// <summary>Kỹ năng P1.</summary>
        public SkillCatalog Skills = SkillCatalog.P1;
        /// <summary>Trang bị P1 và luật cường hóa.</summary>
        public GearCatalog Gear = GearCatalog.P1;
        /// <summary>Công thức chế tạo P1.</summary>
        public CraftCatalog Craft = CraftCatalog.P1;
        /// <summary>Hành trình đảo (5 chương).</summary>
        public StoryCatalog Story = StoryCatalog.P1;
        /// <summary>Thành tựu/danh hiệu và bảng EXP thủ lĩnh.</summary>
        public AchievementCatalog Achievements = AchievementCatalog.P1;
        /// <summary>ROSTER_V1 ownership_cap_by_hq (progression_rules.dragon_roster_policy), chỉ số = cấp Nhà chính.</summary>
        public int[] OwnedCapByHq = { 12, 12, 12, 24, 24, 50, 50, 50, 80, 80, 120, 120, 120, 180, 180, 250, 250, 250, 400, 400, 550, 550, 550, 750, 750, 1000 };

        /// <summary>hq_levels_release.dragon_cap = sức chứa đàn hoạt động (ROSTER_V1 §1), chỉ số = cấp Nhà chính.</summary>
        public int[] ActiveCapByHq = { 4, 4, 4, 6, 6, 10, 10, 10, 13, 13, 16, 16, 16, 20, 20, 23, 23, 23, 28, 28, 31, 31, 31, 35, 35, 40 };
        public int ActiveCapAt(int hq) => ActiveCapByHq[System.Math.Max(0, System.Math.Min(hq, ActiveCapByHq.Length - 1))];
        /// <summary>island_expansions: cấp Nhà chính mở khóa → lưới đảo (cạnh ô).</summary>
        public (int hq, int grid)[] Expansions = { (1, 32), (5, 40), (10, 48), (18, 56), (25, 64) };

        public int OwnedCap(int hq) => OwnedCapByHq[System.Math.Max(0, System.Math.Min(hq, OwnedCapByHq.Length - 1))];
        /// <summary>Phiên bản dữ liệu hiện ở chân Cài đặt (gói GameData đã pin).</summary>
        public string DataVersion = "GCD-1.0";

        /// <summary>Hồ sơ release_candidate tắt mọi content_subflags evolution_*: tab/nút Tiến hóa ẩn.</summary>
        public bool EvolutionEnabled = false;
        /// <summary>element_rules: kháng nguyên tố chủ/phụ (%).</summary>
        public int PrimaryResistPct = 15, SecondaryResistPct = 10;
        /// <summary>genetics.json: 23 gen; số gen đã biết so với tổng.</summary>
        public int GeneCount = 23;

        public static readonly P1Rules Default = new P1Rules();
    }
}
