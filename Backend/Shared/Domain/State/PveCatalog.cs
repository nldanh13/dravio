using System.Collections.Generic;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    public sealed class PveStageDef
    {
        public string Id;
        /// <summary>pve_stages.name_vi / description_vi (gói chưa có bản en: dùng chung).</summary>
        public string Name, Description;
        public int UnlockHq;
        public string Previous;
        public (string enemyId, int level)[] Enemies;
        public int RecLevel, RecTeam;
        public string[] RecRoles;
        public QuestReward[] FirstWin, RepeatWin;
        public int FirstXp, RepeatXp;
        public int BossPhases;
        public int Number => int.Parse(Id.Substring(4));
    }

    /// <summary>
    /// element_rules.reactions: đòn mang nguyên tố <see cref="Trigger"/> trúng mục tiêu đang có <see cref="TargetStatus"/>.
    /// Trạng thái do nguyên tố <see cref="Applier"/> gây ra (elements.status_id).
    /// </summary>
    public sealed class ReactionDef
    {
        public string Id, Trigger, TargetStatus, Applier, Effect;
        /// <summary>Hệ số (element_component_multiplier), giây (freeze, extend_status) hoặc số mục tiêu (spread_burn).</summary>
        public float Value;
        public bool Consume;
    }

    public sealed class EnemyDef
    {
        public string Id, Name, Element;
        public bool Boss;
    }

    /// <summary>
    /// PvE P1 sinh từ <c>pve_stages.json</c> (20 màn), <c>enemies.json</c>, <c>elements.json</c> (bảng khắc chế).
    /// Luật chung: thưởng lặp 3 lượt/ngày chung mọi màn, hết giờ 180 giây, thua không mất gì.
    /// </summary>
    public sealed class PveCatalog
    {
        public const int RepeatCapPerDay = 3;
        public const int TimeoutSeconds = 180;
        public const int MinHealth = 40;
        public const int TeamMax = 5;

        public readonly List<PveStageDef> Stages = new List<PveStageDef>();
        public readonly Dictionary<string, EnemyDef> Enemies = new Dictionary<string, EnemyDef>();
        /// <summary>"tấn công&gt;phòng thủ" → điểm cơ bản (10.000 = trung tính).</summary>
        readonly Dictionary<string, int> matchupBp = new Dictionary<string, int>();
        public readonly Dictionary<string, Text2> Species = new Dictionary<string, Text2>();
        /// <summary>elements.status_id: nguyên tố → trạng thái nó gây ra.</summary>
        public readonly Dictionary<string, string> ElementStatus = new Dictionary<string, string>();
        public readonly List<ReactionDef> Reactions = new List<ReactionDef>();
        /// <summary>
        /// Engine trận đã áp phản ứng thật chưa. Máy chủ giả và prototype BATTLE_TX_V1 trả reaction null
        /// (GAME_FEEL_SPECS §5), nên S41 phải ghi "chưa hỗ trợ", không hiện như hiệu ứng đã chạy.
        /// </summary>
        public bool ReactionsSupported;

        public static readonly PveCatalog P1 = Create();

        public PveStageDef Get(string id) => Stages.Find(s => s.Id == id);

        public int FactorBasisPoints(string attacker, string defender) =>
            matchupBp.TryGetValue(attacker + ">" + defender, out var bp) ? bp : 10_000;

        // Keep the existing Realm wire and combat scale; P1 entries are whole percentages.
        public int FactorPercent(string attacker, string defender) => FactorBasisPoints(attacker, defender) / 100;

        public float Factor(string attacker, string defender) => FactorBasisPoints(attacker, defender) / 10_000f;

        static PveCatalog Create()
        {
            var c = new PveCatalog();
            c.Fill();
            return c;
        }

        static QuestReward R(string id, long qty) => new QuestReward { Type = QuestReward.Kind.Resource, Id = id, Qty = qty };
        static QuestReward I(string id, long qty) => new QuestReward { Type = QuestReward.Kind.Item, Id = id, Qty = qty };
        static QuestReward E(string species) => new QuestReward { Type = QuestReward.Kind.Egg, Id = species, Qty = 1 };

        void AddStage(string id, string name, string desc, int hq, string prev, (string, int)[] enemies, int recLevel, int recTeam,
            string[] roles, QuestReward[] first, int firstXp, QuestReward[] repeat, int repeatXp, int bossPhases) =>
            Stages.Add(new PveStageDef
            {
                Id = id, Name = name, Description = desc, UnlockHq = hq, Previous = prev, Enemies = enemies, RecLevel = recLevel,
                RecTeam = recTeam, RecRoles = roles, FirstWin = first, FirstXp = firstXp, RepeatWin = repeat, RepeatXp = repeatXp,
                BossPhases = bossPhases,
            });

        void AddEnemy(string id, string name, string element, bool boss) =>
            Enemies[id] = new EnemyDef { Id = id, Name = name, Element = element, Boss = boss };

        // Sinh bằng script từ pve_stages.json, enemies.json, elements.json, dragons.json. Không sửa tay.
        void Fill()
        {
            AddStage("PVE_001", "Lối mòn lá non", "Học tấn công cơ bản và hồi HP.", 1, null, new[] { ("ENM_001", 1) }, 2, 1, new[] { "any" }, new[] { R("gold", 80), R("food", 100), I("ITM_001", 1), I("ITM_021", 1), I("ITM_041", 1), I("ITM_061", 1), E("DRG_002") }, 30, new[] { R("gold", 20), R("food", 25), I("ITM_010", 1) }, 10, 0);
            AddStage("PVE_002", "Vết chân trong rêu", "Nhận biết kẻ địch ưu tiên mục tiêu yếu.", 1, "PVE_001", new[] { ("ENM_002", 3) }, 3, 1, new[] { "any" }, new[] { R("gold", 94), R("food", 118), I("ITM_001", 1), I("ITM_022", 1), I("ITM_042", 1), I("ITM_062", 1), E("DRG_003") }, 90, new[] { R("gold", 24), R("food", 30), I("ITM_011", 1) }, 30, 0);
            AddStage("PVE_003", "Vách đá đổ", "Thử đội hình chống kẻ nhanh.", 2, "PVE_002", new[] { ("ENM_003", 5) }, 5, 1, new[] { "any" }, new[] { R("gold", 111), R("food", 139), I("ITM_001", 1), I("ITM_023", 1), I("ITM_043", 1), E("DRG_004") }, 150, new[] { R("gold", 28), R("food", 35), I("ITM_012", 1) }, 50, 0);
            AddStage("PVE_004", "Tổ Vua Bọ", "Vượt boss có khiên, không yêu cầu nguyên tố cụ thể.", 2, "PVE_003", new[] { ("ENM_021", 8) }, 8, 1, new[] { "any" }, new[] { R("gold", 131), R("food", 164), I("ITM_001", 1), I("ITM_024", 1), I("ITM_044", 1), E("DRG_005") }, 240, new[] { R("gold", 33), R("food", 41), I("ITM_013", 1), I("ITM_088", 1) }, 80, 1);
            AddStage("PVE_005", "Bãi cát vỏ sò", "Đánh kẻ phòng thủ cao.", 3, "PVE_004", new[] { ("ENM_004", 10) }, 10, 1, new[] { "any" }, new[] { R("gold", 155), R("food", 194), I("ITM_001", 1), I("ITM_025", 1), I("ITM_045", 1), E("DRG_006") }, 300, new[] { R("gold", 39), R("food", 48), I("ITM_010", 1) }, 100, 0);
            AddStage("PVE_006", "Cánh gió trên bờ", "Thử đội hình hai rồng.", 4, "PVE_005", new[] { ("ENM_005", 12), ("ENM_006", 12) }, 12, 2, new[] { "attack", "support_or_defense" }, new[] { R("gold", 183), R("food", 229), I("ITM_001", 1), I("ITM_026", 1), I("ITM_046", 1), E("DRG_007") }, 360, new[] { R("gold", 46), R("food", 57), I("ITM_011", 1) }, 120, 0);
            AddStage("PVE_007", "Mỏ đá bỏ hoang", "Đánh tuyến trước và khống chế.", 5, "PVE_006", new[] { ("ENM_007", 14), ("ENM_008", 14) }, 14, 2, new[] { "attack", "support_or_defense" }, new[] { R("gold", 216), R("food", 270), I("ITM_001", 1), I("ITM_027", 1), I("ITM_047", 1), I("ITM_067", 1), E("DRG_008") }, 420, new[] { R("gold", 54), R("food", 67), I("ITM_012", 1) }, 140, 0);
            AddStage("PVE_008", "Trụ đá thức tỉnh", "Vượt boss phòng thủ, chọn kỹ năng đơn mục tiêu.", 5, "PVE_007", new[] { ("ENM_022", 16), ("ENM_009", 16) }, 16, 2, new[] { "attack", "support_or_defense" }, new[] { R("gold", 255), R("food", 319), I("ITM_001", 1), I("ITM_048", 1), E("DRG_009") }, 480, new[] { R("gold", 64), R("food", 80), I("ITM_013", 1), I("ITM_088", 1) }, 160, 2);
            AddStage("PVE_009", "Lối vào hang lửa", "Tập trung kẻ sát thương cao.", 6, "PVE_008", new[] { ("ENM_009", 19), ("ENM_010", 19) }, 19, 2, new[] { "attack", "support_or_defense" }, new[] { R("gold", 301), R("food", 376), I("ITM_001", 1), I("ITM_029", 1), I("ITM_049", 1), E("DRG_010") }, 570, new[] { R("gold", 75), R("food", 94), I("ITM_010", 1) }, 190, 0);
            AddStage("PVE_010", "Màn sương ẩm", "Đối phó khống chế.", 7, "PVE_009", new[] { ("ENM_010", 21), ("ENM_011", 21) }, 21, 2, new[] { "attack", "support_or_defense" }, new[] { R("gold", 355), R("food", 444), I("ITM_001", 1), I("ITM_006", 1), I("ITM_030", 1), I("ITM_050", 1), E("DRG_011") }, 630, new[] { R("gold", 89), R("food", 111), I("ITM_011", 1) }, 210, 0);
            AddStage("PVE_011", "Đầm lầy trong hang", "Phối hợp tuyến trước và hỗ trợ.", 8, "PVE_010", new[] { ("ENM_011", 23), ("ENM_012", 23), ("ENM_013", 23), ("ENM_011", 23), ("ENM_012", 23) }, 23, 5, new[] { "defense", "attack", "support" }, new[] { R("gold", 419), R("food", 523), I("ITM_001", 1), I("ITM_006", 1), I("ITM_031", 1), I("ITM_051", 1), I("ITM_071", 1), E("DRG_012") }, 690, new[] { R("gold", 105), R("food", 131), I("ITM_012", 1) }, 230, 0);
            AddStage("PVE_012", "Vực nước ngầm", "Vượt boss có tự hồi giới hạn.", 9, "PVE_011", new[] { ("ENM_023", 25), ("ENM_013", 25), ("ENM_014", 25) }, 25, 3, new[] { "defense", "attack", "support" }, new[] { R("gold", 494), R("food", 618), I("ITM_001", 1), I("ITM_006", 1), I("ITM_032", 1), I("ITM_052", 1), I("ITM_072", 1), E("DRG_013") }, 750, new[] { R("gold", 124), R("food", 154), I("ITM_013", 1), I("ITM_088", 1) }, 250, 2);
            AddStage("PVE_013", "Sườn núi hộ vệ", "Phân bổ vai trò tấn công và thủ.", 10, "PVE_012", new[] { ("ENM_013", 27), ("ENM_014", 27), ("ENM_015", 27), ("ENM_013", 27), ("ENM_014", 27) }, 27, 5, new[] { "defense", "attack", "support" }, new[] { R("gold", 583), R("food", 729), I("ITM_001", 1), I("ITM_006", 1), I("ITM_033", 1), I("ITM_053", 1), I("ITM_073", 1), E("DRG_014") }, 810, new[] { R("gold", 146), R("food", 182), I("ITM_010", 1) }, 270, 0);
            AddStage("PVE_014", "Gió lạnh trên dốc", "Đối phó hai nguồn khống chế.", 11, "PVE_013", new[] { ("ENM_014", 30), ("ENM_015", 30), ("ENM_016", 30), ("ENM_014", 30), ("ENM_015", 30) }, 30, 5, new[] { "defense", "attack", "support" }, new[] { R("gold", 688), R("food", 860), I("ITM_001", 1), I("ITM_006", 1), I("ITM_034", 1), I("ITM_054", 1), I("ITM_074", 1), E("DRG_015") }, 900, new[] { R("gold", 172), R("food", 215), I("ITM_011", 1) }, 300, 0);
            AddStage("PVE_015", "Bóng tối trên đỉnh", "Cân bằng đòn vùng và đòn đơn.", 12, "PVE_014", new[] { ("ENM_015", 32), ("ENM_016", 32), ("ENM_017", 32), ("ENM_015", 32), ("ENM_016", 32) }, 32, 5, new[] { "defense", "attack", "support" }, new[] { R("gold", 812), R("food", 1015), I("ITM_001", 1), I("ITM_006", 1), I("ITM_008", 1), I("ITM_035", 1), I("ITM_055", 1), I("ITM_075", 1), E("DRG_016") }, 960, new[] { R("gold", 203), R("food", 254), I("ITM_012", 1) }, 320, 0);
            AddStage("PVE_016", "Đỉnh Bóng Núi", "Boss chuyển pha có tín hiệu.", 14, "PVE_015", new[] { ("ENM_024", 34), ("ENM_017", 34), ("ENM_018", 34), ("ENM_019", 34) }, 34, 4, new[] { "defense", "attack", "support", "attack_or_support" }, new[] { R("gold", 958), R("food", 1197), I("ITM_001", 1), I("ITM_006", 1), I("ITM_036", 1), I("ITM_056", 1), I("ITM_076", 1), E("DRG_017") }, 1020, new[] { R("gold", 239), R("food", 299), I("ITM_013", 1), I("ITM_088", 1) }, 340, 2);
            AddStage("PVE_017", "Cổng ngọc cổ", "Chống đội hình có hồi phục.", 16, "PVE_016", new[] { ("ENM_017", 36), ("ENM_018", 36), ("ENM_019", 36), ("ENM_020", 36), ("ENM_017", 36) }, 36, 5, new[] { "defense", "attack", "support", "attack_or_support" }, new[] { R("gold", 1130), R("food", 1413), I("ITM_001", 1), I("ITM_006", 1), I("ITM_037", 1), I("ITM_057", 1), I("ITM_077", 1), E("DRG_018") }, 1080, new[] { R("gold", 283), R("food", 353), I("ITM_010", 1) }, 360, 0);
            AddStage("PVE_018", "Hành lang tia sét", "Chọn ưu tiên mục tiêu sát thương.", 18, "PVE_017", new[] { ("ENM_018", 38), ("ENM_019", 38), ("ENM_020", 38), ("ENM_017", 38), ("ENM_018", 38) }, 38, 5, new[] { "defense", "attack", "support", "attack_or_support" }, new[] { R("gold", 1334), R("food", 1667), I("ITM_001", 1), I("ITM_006", 1), I("ITM_038", 1), I("ITM_058", 1), I("ITM_078", 1), E("DRG_019") }, 1140, new[] { R("gold", 333), R("food", 417), I("ITM_011", 1) }, 380, 0);
            AddStage("PVE_019", "Sân trong di tích", "Đánh đội hình năm rồng địch.", 21, "PVE_018", new[] { ("ENM_019", 41), ("ENM_020", 41), ("ENM_016", 41), ("ENM_017", 41), ("ENM_019", 41) }, 41, 5, new[] { "defense", "attack", "support", "attack_or_support" }, new[] { R("gold", 1574), R("food", 1967), I("ITM_001", 1), I("ITM_006", 1), I("ITM_039", 1), I("ITM_059", 1), I("ITM_079", 1), E("DRG_020") }, 1230, new[] { R("gold", 393), R("food", 492), I("ITM_012", 1) }, 410, 0);
            AddStage("PVE_020", "Hộ Thần của đảo", "Hoàn thành thử thách lõi của đảo.", 25, "PVE_019", new[] { ("ENM_025", 43), ("ENM_019", 41), ("ENM_018", 41), ("ENM_017", 41) }, 43, 4, new[] { "defense", "attack", "support", "attack_or_support" }, new[] { R("gold", 1857), R("food", 2321), I("ITM_001", 1), I("ITM_006", 1), I("ITM_008", 3), I("ITM_040", 1), I("ITM_060", 1), I("ITM_080", 1) }, 1290, new[] { R("gold", 464), R("food", 580), I("ITM_013", 1), I("ITM_088", 1) }, 430, 3);
            AddEnemy("ENM_001", "Bọ vỏ cứng", "earth", false);
            AddEnemy("ENM_002", "Sói rêu", "wood", false);
            AddEnemy("ENM_003", "Dơi đá", "earth", false);
            AddEnemy("ENM_004", "Cua cát", "earth", false);
            AddEnemy("ENM_005", "Rắn gai", "wood", false);
            AddEnemy("ENM_006", "Diều gió", "wind", false);
            AddEnemy("ENM_007", "Golem nhỏ", "earth", false);
            AddEnemy("ENM_008", "Nhện hang", "dark", false);
            AddEnemy("ENM_009", "Thằn lằn lửa", "fire", false);
            AddEnemy("ENM_010", "Hồn sương", "ice", false);
            AddEnemy("ENM_011", "Cá sấu bùn", "water", false);
            AddEnemy("ENM_012", "Bọ điện", "lightning", false);
            AddEnemy("ENM_013", "Hộ vệ đá", "earth", false);
            AddEnemy("ENM_014", "Cú băng", "ice", false);
            AddEnemy("ENM_015", "Bóng đêm", "dark", false);
            AddEnemy("ENM_016", "Linh thú gió", "wind", false);
            AddEnemy("ENM_017", "Golem ngọc", "light", false);
            AddEnemy("ENM_018", "Kỳ nhông sét", "lightning", false);
            AddEnemy("ENM_019", "Hộ vệ cổ", "earth", false);
            AddEnemy("ENM_020", "Quái thú vực", "dark", false);
            AddEnemy("ENM_021", "Vua Bọ", "earth", true);
            AddEnemy("ENM_022", "Golem Cổ", "earth", true);
            AddEnemy("ENM_023", "Hải Vương", "water", true);
            AddEnemy("ENM_024", "Bóng Núi", "wind", true);
            AddEnemy("ENM_025", "Hộ Thần Đảo", "light", true);
            matchupBp["fire>wood"] = 12_000;
            matchupBp["fire>lightning"] = 12_000;
            matchupBp["fire>water"] = 8_000;
            matchupBp["fire>wind"] = 8_000;
            matchupBp["wood>fire"] = 8_000;
            matchupBp["wood>earth"] = 12_000;
            matchupBp["wood>water"] = 12_000;
            matchupBp["wood>ice"] = 8_000;
            matchupBp["earth>wood"] = 8_000;
            matchupBp["earth>lightning"] = 12_000;
            matchupBp["earth>ice"] = 12_000;
            matchupBp["earth>wind"] = 8_000;
            matchupBp["lightning>fire"] = 8_000;
            matchupBp["lightning>earth"] = 8_000;
            matchupBp["lightning>water"] = 12_000;
            matchupBp["lightning>wind"] = 12_000;
            matchupBp["water>fire"] = 12_000;
            matchupBp["water>wood"] = 8_000;
            matchupBp["water>lightning"] = 8_000;
            matchupBp["water>ice"] = 12_000;
            matchupBp["ice>wood"] = 12_000;
            matchupBp["ice>earth"] = 8_000;
            matchupBp["ice>water"] = 8_000;
            matchupBp["ice>wind"] = 12_000;
            matchupBp["wind>fire"] = 12_000;
            matchupBp["wind>earth"] = 12_000;
            matchupBp["wind>lightning"] = 8_000;
            matchupBp["wind>ice"] = 8_000;
            matchupBp["light>dark"] = 12_000;
            matchupBp["dark>light"] = 12_000;
            FillReactions();
            Species["DRG_002"] = new Text2("Rồng Rêu", "Moss Dragon");
            Species["DRG_003"] = new Text2("Rồng Dương Xỉ", "Fern Dragon");
            Species["DRG_004"] = new Text2("Rồng Nấm", "Spore Dragon");
            Species["DRG_005"] = new Text2("Rồng Cổ Thụ", "Ancient Oak Dragon");
            Species["DRG_006"] = new Text2("Rồng Lửa", "Flame Dragon");
            Species["DRG_007"] = new Text2("Rồng Mây", "Cloud Dragon");
            Species["DRG_008"] = new Text2("Rồng Sét", "Thunder Dragon");
            Species["DRG_009"] = new Text2("Rồng Bình Minh", "Dawn Dragon");
            Species["DRG_010"] = new Text2("Rồng Hoàng Hôn", "Dusk Dragon");
            Species["DRG_011"] = new Text2("Rồng Đá", "Stone Dragon");
            Species["DRG_012"] = new Text2("Rồng Quặng", "Ore Dragon");
            Species["DRG_013"] = new Text2("Rồng Núi Lửa", "Volcano Dragon");
            Species["DRG_014"] = new Text2("Rồng Sa Thạch", "Sandstone Dragon");
            Species["DRG_015"] = new Text2("Rồng Băng Sơn", "Glacier Dragon");
            Species["DRG_016"] = new Text2("Rồng Dòng Sông", "River Dragon");
            Species["DRG_017"] = new Text2("Rồng Lốc", "Whirlwind Dragon");
            Species["DRG_018"] = new Text2("Rồng Tinh Vân", "Nebula Dragon");
            Species["DRG_019"] = new Text2("Rồng Nguyệt", "Moon Dragon");
            Species["DRG_020"] = new Text2("Rồng Hắc Xà", "Black Serpent Dragon");
        }

        void AddReaction(string id, string trigger, string status, string effect, float value, bool consume)
        {
            string applier = null;
            foreach (var kv in ElementStatus) if (kv.Value == status) applier = kv.Key;
            Reactions.Add(new ReactionDef { Id = id, Trigger = trigger, TargetStatus = status, Applier = applier, Effect = effect, Value = value, Consume = consume });
        }

        // Chép từ elements.json (status_id) và element_rules.json (reactions REA_001–REA_006).
        void FillReactions()
        {
            ElementStatus["fire"] = "STS_001";
            ElementStatus["wood"] = "STS_002";
            ElementStatus["earth"] = "STS_003";
            ElementStatus["lightning"] = "STS_004";
            ElementStatus["water"] = "STS_005";
            ElementStatus["ice"] = "STS_006";
            ElementStatus["wind"] = "STS_007";
            ElementStatus["light"] = "STS_008";
            ElementStatus["dark"] = "STS_009";
            AddReaction("REA_001", "lightning", "STS_005", "element_component_multiplier", 1.3f, false);
            AddReaction("REA_002", "ice", "STS_005", "freeze", 1f, true);
            AddReaction("REA_003", "wind", "STS_001", "spread_burn", 1f, false);
            AddReaction("REA_004", "water", "STS_003", "extend_status", 2f, false);
            AddReaction("REA_005", "light", "STS_009", "element_component_multiplier", 1.2f, true);
            AddReaction("REA_006", "dark", "STS_008", "element_component_multiplier", 1.2f, true);
        }
    }

    /// <summary>One settled battle, independent of the live roster. A summary has no log.</summary>
    public sealed class BattleRecord
    {
        public const int Limit = 10;
        public long Sequence, PlayedAt;
        public string Tactics;
        public BattleOutcome Outcome;
    }

    /// <summary>Tiến độ PvE (S:pve_progress): màn đã thắng lần đầu, lượt thưởng lặp hôm nay, đội lần trước.</summary>
    public sealed class PveProgress
    {
        /// <summary>Newest first. Island sequence disambiguates battles completed in the same second.</summary>
        public readonly List<BattleRecord> History = new List<BattleRecord>();
        internal bool HistoryOmitted; // Only a partial client update can omit unchanged history.
        public readonly HashSet<string> FirstWins = new HashSet<string>();
        public int RepeatUsed;
        public long RepeatDay;
        public string LastStage;
        /// <summary>Đội lần trước theo vị trí 0–4 (null = ô trống).</summary>
        public string[] LastLineup = new string[PveCatalog.TeamMax];
        /// <summary>Chiến thuật cả đội: nearest · lowest_hp · strongest · protect_ally.</summary>
        public string Tactics = "nearest";

        public int RepeatLeft(long now) => QuestProgress.Day(now) == RepeatDay ? System.Math.Max(0, PveCatalog.RepeatCapPerDay - RepeatUsed) : PveCatalog.RepeatCapPerDay;
    }
}
