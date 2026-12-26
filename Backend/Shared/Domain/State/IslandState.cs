using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;

namespace WingsToLight.Domain.State
{
    /// <summary>Tên hai ngôn ngữ lấy từ catalog (name_vi) và gói bản địa hóa.</summary>
    public readonly struct Text2
    {
        public readonly string Vi;
        public readonly string En;
        public Text2(string vi, string en) { Vi = vi; En = en ?? vi; }
        public string Get(Lang lang) => lang == Lang.Vi ? Vi : En;
    }

    public enum AgeStage { Baby, Juvenile, Adult }

    public enum JobKind { Build, Upgrade, Incubate, Evolve, Breed }

    public sealed class AccountState
    {
        public string LeaderName;
        /// <summary>Mẫu thủ lĩnh (leader.create template: m | f).</summary>
        public string LeaderModel;
        public int LeaderLevel;
        public long LeaderExp;
        /// <summary>XP cần cho cấp kế; null khi đã tối đa.</summary>
        public long? LeaderNextXp;
        public int HqLevel;
        public bool TutorialDone;
        /// <summary>Cờ hướng dẫn máy chủ ghi trong biên nhận (tutorial_flags): region_ok, intro_seen, leader_created…</summary>
        public readonly HashSet<string> TutorialFlags = new HashSet<string>(StringComparer.Ordinal);
        public int BuildersOwned;
        /// <summary>Mã người chơi (accounts.uid).</summary>
        public string Uid;
        /// <summary>Ngày tạo tài khoản (giây unix) cho "Ngày chơi" [ĐX].</summary>
        public long CreatedAt;
        /// <summary>Thành tựu đã nhận (titles_owned [ĐX]) và danh hiệu đang đeo (equipped_title_id, null = ẩn).</summary>
        public readonly HashSet<string> TitlesOwned = new HashSet<string>(StringComparer.Ordinal);
        public string EquippedTitle;
        /// <summary>accounts.linked: nhà cung cấp đã liên kết (google · email · apple), null = khách; email hiển thị đã che.</summary>
        public string LinkedProvider, LinkedEmail;
        /// <summary>region_profile (chỉ đọc; đổi qua hỗ trợ).</summary>
        public string Region = "vn";
        /// <summary>Rồng đại diện (game.dragons.is_representative, H02 §3): luôn ở đàn hoạt động; null = chưa chọn.</summary>
        public string RepresentativeDragonId;
    }

    public sealed class JobState
    {
        public string Id;
        public JobKind Kind;
        /// <summary>building_id của việc xây/nâng (JobStore target_id), null với việc khác.</summary>
        public string TargetId;
        public Text2 BuildingName;
        public int TargetLevel;
        /// <summary>Việc ấp: trứng đã đặt vào ô (đã rời kho), loài (null = trứng lai chưa rõ) và độ hiếm.</summary>
        public string EggId, SpeciesId, Rarity;
        /// <summary>Chỉ bản giả dùng để giữ kết quả đến lúc nhận rồng.</summary>
        internal DemoInheritance Inheritance;
        /// <summary>Việc lai: hai bố mẹ.</summary>
        public string[] ParentIds;
        public long StartAt;
        public long EndAt;
        /// <summary>Giá đã trừ khi bắt đầu xây/nâng (để hoàn khi hủy); null với dữ liệu cũ thì tính theo catalog.</summary>
        public (string res, long amount)[] Cost;
    }

    /// <summary>Một trứng trong kho (egg_instance_fields; genome chỉ ở máy chủ).</summary>
    public sealed class EggState
    {
        public string Id;
        /// <summary>null = trứng lai chưa xác định loài ("?").</summary>
        public string SpeciesId;
        public string Rarity = "Common";
        /// <summary>pve · quest · mail · breed · tutorial.</summary>
        public string Source;
        public long ReceivedAt;
        // Display quote for a sealed egg. The private species and alleles stay on the server.
        internal int ProjectedHatchSeconds;
        /// <summary>Hai bố mẹ nếu đây là trứng lai.</summary>
        public string[] ParentIds;
        internal DemoInheritance Inheritance;
    }

    public sealed class DragonSkill
    {
        public string Id;
        public int Level = 1;
        public int Slot;
        public bool Innate;
    }

    /// <summary>Một món trang bị (S:gear [ĐX] GearStore): một món chỉ ở một rồng; bảo hộ đếm số lần trượt ở cấp kế.</summary>
    public sealed class GearState
    {
        public string Id;
        public string DefId;
        public int Enhance;
        /// <summary>Số lần trượt liên tiếp khi cường hóa lên cấp kế (enhance_pity).</summary>
        public int Fails;
        /// <summary>equipped_dragon_id; null khi ở túi.</summary>
        public string DragonId;
    }

    /// <summary>Chỉ số nguyên tố do máy chủ trả (dragon.get.element_stats): affinity 0–100, cấp thành thạo 0–10.</summary>
    public sealed class ElementStat
    {
        public string Element;
        public int Affinity;
        public int Mastery;
    }

    /// <summary>Một nút phả hệ (dragon.lineage) cho rồng không còn trong đàn: đã thả, hoặc rồng của đời trước.</summary>
    public sealed class LineageNode
    {
        public string Id, SpeciesId, Element, Name;
        public bool Released;
        /// <summary>null = hoang dã (không có bố mẹ).</summary>
        public string[] ParentIds;
    }

    public sealed class DragonTask
    {
        public string Kind; // "build" | "production"
        /// <summary>Công trình nơi rồng làm việc (S:dragon_tasks.building_id).</summary>
        public string BuildingId;
        public Text2 BuildingName;
        public long EndAt;
    }

    public sealed class CombatStats
    {
        public long Hp, Atk, Def;
        /// <summary>Số đòn thường trong một phút.</summary>
        public long Spd;
        /// <summary>Phần trăm, đã do máy chủ tính.</summary>
        public double Crit, Res;
        /// <summary>Phần của chính con rồng và phần cộng thẳng từ trang bị; phần còn lại là cộng theo phần trăm.</summary>
        public long HpBody, AtkBody, DefBody, HpGear, AtkGear, DefGear;
    }

    public sealed class DragonState
    {
        public string Id;
        public string SpeciesId;
        public Text2 SpeciesName;
        public string Nickname;
        public string Rarity;
        public int Level;
        public long Exp;
        public long? NextXp;
        public AgeStage Age;
        public string ElementPrimary;
        public string[] ElementSecondary = Array.Empty<string>();
        public int Satiety;
        public int Energy;
        public int Health;
        public DragonTask Task;
        public bool Evolving;
        /// <summary>The evolution it has gone through, or null for the form it hatched with.</summary>
        public string Form;
        /// <summary>Tries opened and branches switched, or null for a dragon that did neither.</summary>
        public EvolutionTries Tries;
        /// <summary>Chỉ số chiến đấu do máy chủ trả (dragon.get.stats); null khi chưa tải.</summary>
        public CombatStats Stats;
        public long BornAt;
        // Optional Demo-only timeline. Local mode receives its age from the server.
        internal DemoGrowth Growth;
        /// <summary>Bố mẹ (S:dragons.parent_ids) cho kiểm cận huyết; null với rồng gốc.</summary>
        public string[] ParentIds;
        /// <summary>Hết hồi phục sau lần lai trước (giây unix); 0 = chưa lai.</summary>
        public long BreedReadyAt;
        internal DemoInheritance Inheritance;
        /// <summary>Kỹ năng đã học (tối đa 8, tính cả bẩm sinh); Slot 1–5 khi đang trang bị, 0 khi không.</summary>
        public readonly List<DragonSkill> Skills = new List<DragonSkill>();
        /// <summary>3 bộ trang bị, mỗi bộ 3 ô (tấn công, phòng thủ, hỗ trợ) chứa gear_id hoặc null; bộ đang dùng phản chiếu món đang mặc.</summary>
        /// <summary>Gen đã biết (dragon.get.known_genes): gene_id → alen biểu hiện hoặc điểm 0–10. Gen chưa khám phá không có ở client.</summary>
        public readonly Dictionary<string, string> KnownGenes = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly List<ElementStat> ElementStats = new List<ElementStat>();
        public readonly string[][] GearPresets = { new string[3], new string[3], new string[3] };
        public int ActivePreset;
        /// <summary>last_roster_move_at (ROSTER_V1 §4, giây unix); 0 = chưa chuyển. Chờ 300 s mỗi rồng.</summary>
        public long LastRosterMoveAt;
    }

    /// <summary>
    /// Một công trình trên đảo (BuildingStore + producer_state, H02 §2). Đệm hiện tại là giá trị suy ra
    /// (H02 §4.1), không lưu: <c>carry_milli + rate_milli × (now − last_settled_at) / 3600</c>.
    /// </summary>
    public sealed class BuildingState
    {
        public string Id;
        public string TypeId;
        public int Level;
        /// <summary>Bậc đã xong trong cấp kế (0 khi chưa nâng bậc nào).</summary>
        public int Step;
        /// <summary>Ô góc dưới trái trên lưới đảo (S:buildings.x, y); công trình chiếm footprint × footprint ô.</summary>
        public int X, Y;
        /// <summary>Hướng 0/90/180/270 (S:buildings.rotation).</summary>
        public int Rotation;
        public long RatePerHourMilli;
        public long BufferCap;
        public long LastSettledAt;
        public long CarryMilli;
    }

    /// <summary>
    /// Tiến độ nhiệm vụ (S:quest_progress [ĐX]). Bộ đếm trọn đời cho chuỗi Chính; bộ đếm Ngày/Tuần theo kỳ hiện tại.
    /// Đã nhận lưu theo khóa quyền lợi: <c>QST_x</c> cho nhiệm vụ một lần, <c>DLY_x@ngày</c>, <c>WKL_x@tuần</c> cho kỳ.
    /// </summary>
    public sealed class QuestProgress
    {
        public readonly Dictionary<string, long> Lifetime = new Dictionary<string, long>(StringComparer.Ordinal);
        public readonly Dictionary<string, long> Daily = new Dictionary<string, long>(StringComparer.Ordinal);
        public readonly Dictionary<string, long> Weekly = new Dictionary<string, long>(StringComparer.Ordinal);
        /// <summary>Khóa quyền lợi → thời điểm nhận.</summary>
        public readonly Dictionary<string, long> Claimed = new Dictionary<string, long>(StringComparer.Ordinal);
        /// <summary>Kỳ ngày/tuần mà bộ đếm Daily/Weekly đang thuộc về.</summary>
        public long DayId, WeekId;

        public static long Day(long now) => now / 86400;
        /// <summary>Tuần UTC bắt đầu thứ Hai (1970-01-01 là thứ Năm).</summary>
        public static long Week(long now) => (now / 86400 + 3) / 7;
        public static long NextDayAt(long now) => (Day(now) + 1) * 86400;
        public static long NextWeekAt(long now) => ((Week(now) + 1) * 7 - 3) * 86400;

        /// <summary>Sang kỳ mới thì bộ đếm kỳ về 0 (việc ngày chưa xong hết hạn, D20 §3). Máy chủ gọi qua <see cref="QuestLeftovers"/>.</summary>
        public void Roll(long now)
        {
            if (Day(now) != DayId) { Daily.Clear(); DayId = Day(now); }
            if (Week(now) != WeekId) { Weekly.Clear(); WeekId = Week(now); }
        }
    }

    /// <summary>Một thư (ĐX game.mail, H06 §6). Bản giả giữ sẵn chữ hai ngôn ngữ thay cho title_key/body_key + params.</summary>
    public sealed class MailState
    {
        public string Id;
        /// <summary>reward · report · notice.</summary>
        public string Kind;
        public Text2 Title, Body;
        public long CreatedAt;
        /// <summary>null: không hết hạn (thư chờ chỗ trống, thông báo).</summary>
        public long? ExpiresAt;
        public long? ReadAt, ClaimedAt;
        /// <summary>Lý do chờ chỗ trống, ví dụ "egg_storage_full"; null nếu nhận được ngay.</summary>
        public string WaitingReason;
        /// <summary>Thư có lựa chọn phải mở riêng, không vào Nhận tất cả.</summary>
        public bool NeedsChoice;
        public QuestReward[] Rewards = Array.Empty<QuestReward>();
        public bool HasRewards => Rewards.Length > 0;
    }

    /// <summary>
    /// Kho trạng thái phía client cho khung UI (H02 §2). Bản này là dữ liệu giả; khi có Network thì
    /// snapshot/delta/biên nhận cập nhật kho, còn UI chỉ đọc view-model.
    /// </summary>
    public sealed class IslandState
    {
        public AccountState Account = new AccountState();
        public WorldState World { get; internal set; } = new WorldState();
        public IslandCoreState Core { get; internal set; } = new IslandCoreState();
        public ResearchState Research { get; internal set; } = new ResearchState();
        public Specializations Specs { get; internal set; } = new Specializations();
        public Workforce Work { get; internal set; } = new Workforce();
        public Obstacles Wild { get; internal set; } = new Obstacles();
        public Roads Roads { get; internal set; } = new Roads();
        public Genome Genome { get; internal set; } = new Genome();
        public Evolution Evolution { get; internal set; } = new Evolution();
        /// <summary>P2 gear: random lines, gems and rarity upgrades (D05-Detail §9).</summary>
        public Forge Forge { get; internal set; } = new Forge();
        /// <summary>P2 skill scrolls. Claims live in <see cref="Quests"/> and skills on the dragons, so only the flag is new.</summary>
        public bool ScrollsEnabled { get; internal set; }
        /// <summary>Two more weekly gifts, and forgotten quest rewards by mail (D20-Detail §4). Claims live in <see cref="Quests"/>, so only the flag is new.</summary>
        public bool MoreWeekly { get; internal set; }
        /// <summary>Weekly events and the cosmetics they gave (LIVEOPS_28D_V1).</summary>
        public FestivalBook Festival { get; internal set; } = new FestivalBook();
        /// <summary>The server lets this island claim story quests. Not saved.</summary>
        public bool StoryEnabled { get; internal set; }
        /// <summary>Whether achievements can be claimed and titles worn on this server.</summary>
        public bool AchievementsEnabled { get; internal set; }
        /// <summary>Whether timed events run on this server. Not saved.</summary>
        public bool EventsEnabled { get; internal set; }
        public Decorations Decor { get; internal set; } = new Decorations();
        public Layouts Layouts { get; internal set; } = new Layouts();
        /// <summary>Whether elemental hits leave statuses and set off reactions on this server. Not saved.</summary>
        public bool StatusesEnabled { get; internal set; }
        public Mastery Mastery { get; internal set; } = new Mastery();
        public EconomyHistory History { get; internal set; } = new EconomyHistory();
        public DragonMemories Memories { get; internal set; } = new DragonMemories();
        public SkillTemplates SkillSets { get; internal set; } = new SkillTemplates();
        public Land Land { get; internal set; } = new Land();
        public AutoFeed Feeding { get; internal set; } = new AutoFeed();
        public BuildQueue Builds { get; internal set; } = new BuildQueue();
        public readonly Dictionary<string, long> Balances = new Dictionary<string, long>(StringComparer.Ordinal);
        public readonly List<JobState> Jobs = new List<JobState>();
        public readonly List<DragonState> Dragons = new List<DragonState>();
        public readonly List<BuildingState> Buildings = new List<BuildingState>();
        public int ActiveCap;
        /// <summary>Ô bụi cây có trứng ở bước "Tìm trứng" (chỉ đảo mới); null khi đã nhặt hoặc không có.</summary>
        public (int X, int Y)? TutorialBush;
        internal readonly HashSet<string> AppliedDemoRequests = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>Kho trứng (S:eggs). Trứng không hết hạn.</summary>
        public readonly List<EggState> Eggs = new List<EggState>();
        public int StoredEggs => Eggs.Count;
        /// <summary>Số ô ấp đã mở: P1 chỉ 1 (D05 roster: "chỉ có một hatch slot P1").</summary>
        public int HatchSlots = SpeciesCatalog.HatchSlotsP1;
        public int IncubatingCount => Jobs.FindAll(j => j.Kind == JobKind.Incubate).Count;
        public int FreeNests => Math.Max(0, HatchSlots - IncubatingCount);
        /// <summary>Rồng trong khu bảo tồn (preserved): tính vào sở hữu, không vào hoạt động.</summary>
        /// <summary>Rồng ở Khu bảo tồn (roster_mode = preserved): sinh học đóng băng, không vào cảnh 3D.</summary>
        public readonly List<DragonState> Preserved = new List<DragonState>();
        public int PreservedCount => Preserved.Count;
        public int OwnedCount => Dragons.Count + PreservedCount;
        /// <summary>Loài đã từng sở hữu (Codex) cho chip "Mới trong Codex" khi nở.</summary>
        /// <summary>Dragons the player starred, on the island or in the sanctuary (D05).</summary>
        public readonly HashSet<string> Favorites = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> CodexSpecies = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>Loài đã thấy nhưng chưa sở hữu (trứng biết loài, thưởng đã xem) — codex_entries.state = seen.</summary>
        public readonly HashSet<string> CodexSeen = new HashSet<string>(StringComparer.Ordinal);
        public EggState Egg(string id) => Eggs.Find(e => e.Id == id);
        public int NestLevel => Buildings.Find(b => b.TypeId == "BLD_003")?.Level ?? 0;
        public readonly List<MailState> Mail = new List<MailState>();
        public readonly QuestProgress Quests = new QuestProgress();
        public readonly PveProgress Pve = new PveProgress();
        /// <summary>Túi đồ: item_id → số lượng (S:inventory).</summary>
        public readonly Dictionary<string, long> Inventory = new Dictionary<string, long>(StringComparer.Ordinal);
        public int CodexClaimable;
        /// <summary>Kho trang bị (GearStore [ĐX]): cả món đang mặc lẫn món trong túi.</summary>
        public readonly List<GearState> Gear = new List<GearState>();
        /// <summary>Phả hệ đã tải (dragon.lineage) của rồng không còn trong đàn.</summary>
        public readonly Dictionary<string, LineageNode> Lineage = new Dictionary<string, LineageNode>(StringComparer.Ordinal);
        public GearState GearById(string id) => Gear.Find(g => g.Id == id);
        /// <summary>Vật phẩm đã xem trong túi (L:seen_items, cục bộ) cho chấm "Mới".</summary>
        public readonly HashSet<string> SeenItems = new HashSet<string>(StringComparer.Ordinal);
        public bool RecommendedUpdate;
        public bool Online = true;
        /// <summary>
        /// session.bootstrap/delta trả <c>syncing</c>: đọc được, chưa được ghi cho tới mốc <c>ready</c> (CLIENT_HANDOFF,
        /// MOBILE_RECONNECT_V1 §4). Client không tự áp số từ biên nhận cũ.
        /// </summary>
        public bool Syncing;
        /// <summary>session_epoch của phiên hiện hành; session.takeover tăng 1 (D23.06).</summary>
        public long SessionEpoch = 1;
        /// <summary>Thời điểm việc kế tiếp xong hoặc đệm đầy, cho dòng todo.empty.</summary>
        public long NextEventAt;

        /// <summary>Mục tiêu đang chờ biên nhận, dạng "feed:DRG_x" (H01 quy tắc vàng 2).</summary>
        public readonly HashSet<string> Pending = new HashSet<string>(StringComparer.Ordinal);

        public long Revision { get; internal set; }
        public event Action Changed;

        public long Balance(string id) => Balances.TryGetValue(id, out var v) ? v : 0;

        /// <summary>Rồng đang hoạt động (trên đảo). Rồng bảo tồn chỉ đọc qua <see cref="AnyDragon"/>.</summary>
        public DragonState Dragon(string id) => FindDragon(Dragons, id);

        // These lists are mutable during sync. Scan in order without a captured
        // predicate or a second index that could go stale on a roster transfer.
        static DragonState FindDragon(List<DragonState> roster, string id)
        {
            foreach (var dragon in roster) if (dragon.Id == id) return dragon;
            return null;
        }

        /// <summary>Rồng sở hữu, hoạt động hoặc bảo tồn (hồ sơ chỉ đọc).</summary>
        public DragonState AnyDragon(string id) => Dragon(id) ?? FindDragon(Preserved, id);

        public bool IsPreserved(string id) => FindDragon(Preserved, id) != null;

        public BuildingState Building(string id)
        {
            foreach (var building in Buildings) if (building.Id == id) return building;
            return null;
        }

        public MailState MailById(string id) => Mail.Find(m => m.Id == id);

        /// <summary>Việc xây/nâng đang chạy hoặc chờ máy chủ chốt trên công trình này.</summary>
        public JobState BuildJobOn(string buildingId)
        {
            foreach (var j in Jobs)
                if ((j.Kind == JobKind.Build || j.Kind == JobKind.Upgrade) && j.TargetId == buildingId) return j;
            return null;
        }

        public int BuildJobCount
        {
            get
            {
                int count = 0;
                foreach (var j in Jobs)
                    if (j.Kind == JobKind.Build || j.Kind == JobKind.Upgrade) count++;
                return count;
            }
        }

        /// <summary>Builders at work: one a step, those added to it, and one while the island grows.</summary>
        public int BusyBuilders
        {
            get
            {
                int count = Land.EndAt != 0 ? 1 : 0;
                foreach (var j in Jobs)
                    if (j.Kind == JobKind.Build || j.Kind == JobKind.Upgrade) count += Work.CrewOn(this, j.TargetId);
                return count;
            }
        }

        // Presentation changes are not server revisions. In particular, setting
        // pending must not invalidate the roster quote on its way to the server.
        public void NotifyPresentationChanged() => Changed?.Invoke();

        /// <summary>Báo đổi trạng thái sau khi áp biên nhận hoặc delta.</summary>
        public void NotifyChanged()
        {
            Revision++;
            Changed?.Invoke();
        }
    }
}
