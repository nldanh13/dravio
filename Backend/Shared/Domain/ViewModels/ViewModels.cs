using System.Collections.Generic;
using WingsToLight.Domain.State;

namespace WingsToLight.Domain.ViewModels
{
    // View-model phẳng đã định dạng (H02 §5). Thành phần UI chỉ đọc các lớp này.

    public sealed class ActionVM
    {
        public string UxId;
        public string LabelText;
        public bool Enabled = true;
        /// <summary>Bắt buộc khi Enabled = false: nút khóa luôn nói lý do (D21.31).</summary>
        public string DisabledReasonText;
        public bool Pending;
        /// <summary>Đích điều hướng (deeplink) hoặc null nếu là lệnh ghi.</summary>
        public string Target;
        /// <summary>Tên lệnh ghi qua CommandBus, ví dụ "UI_dragon_profile_feed".</summary>
        public string Endpoint;
        /// <summary>Đối tượng của lệnh ghi (ví dụ dragon_id), null nếu lệnh áp cho cả đảo.</summary>
        public string TargetId;
        /// <summary>Khóa mục tiêu đang chờ biên nhận, ví dụ "feed:DRG_A2".</summary>
        public string PendingKey;
        /// <summary>Tham số thêm của lệnh ghi dạng <c>k=v&amp;k2=v2</c> (ví dụ period_id).</summary>
        public string Payload;
    }

    public sealed class ResourceChipVM
    {
        public string UxId;
        public string ResourceId;
        public string AmountText;
        public long AmountExact;
        public long ReservedExact;
        public string ReservedText;
        public string NameText;
    }

    public enum SlotState { Running, Done, Idle, Locked }

    public sealed class JobSlotVM
    {
        public string UxId;
        public string JobId;
        public SlotState State;
        public string TitleText;
        public string DetailText;
        public long RemainingSeconds;
        public float Progress01;
        /// <summary>Chỉ hiện tiến độ khi nguồn cung cấp đủ thời điểm bắt đầu và kết thúc.</summary>
        public bool HasProgress;
        /// <summary>Chạm ô: mở công trình của việc (deeplink), null nếu việc không gắn công trình.</summary>
        public string Target;
    }

    public sealed class HudButtonVM
    {
        public string UxId;
        public string LabelText;
        public string Icon;
        public bool Visible = true;
        public bool Enabled = true;
        public string DisabledReasonText;
        public int BadgeCount;
        public bool Dot;
        public string Target;
    }

    public sealed class IslandHudVM
    {
        public string AvatarUxId = "island.hud.avatar";
        public string LeaderName;
        public string LeaderTemplate;
        public string AvatarTarget;
        public string ResourceTarget;
        /// <summary>Null khi nguồn chưa cung cấp cấp thủ lĩnh; không thay bằng cấp Nhà chính.</summary>
        public string LevelText;
        public bool HasXp;
        public float Xp01;
        public bool LevelMax;
        public readonly List<ResourceChipVM> Resources = new List<ResourceChipVM>();
        public readonly List<HudButtonVM> Side = new List<HudButtonVM>();
        public readonly List<JobSlotVM> Builders = new List<JobSlotVM>();
        public readonly List<HudButtonVM> Main = new List<HudButtonVM>();
        public bool Online;
        /// <summary>Bước tân thủ 1–10 (UX01 §5): chỉ HUD vàng, thức ăn; ẩn avatar, thanh thợ, mọi nút.</summary>
        public bool TutorialMode;
    }

    public sealed class TodoRowVM
    {
        public string UxId;
        public string Text;
        public ActionVM Action;
    }

    public sealed class TodoVM
    {
        public readonly List<TodoRowVM> Rows = new List<TodoRowVM>();
        /// <summary>Câu todo.empty khi không có dòng nào.</summary>
        public string EmptyText;
    }

    public enum DragonBadge { None, Sick, Hungry, Tired, Done, Evolving }

    public sealed class DragonCardVM
    {
        public string DragonId;
        public string NameText;
        public string SpeciesText;
        public string LevelText;
        public string[] ElementIds;
        public string Rarity;
        public string RarityText;
        public string AgeText;
        public DragonBadge Badge;
        public string BadgeText;
        public string TaskText;
        /// <summary>Chip "Bảo tồn" trên thẻ rồng ở Khu bảo tồn (S30 §9); null với rồng hoạt động.</summary>
        public string PreservedText;
    }

    public sealed class BioRowVM
    {
        public string Key; // satiety | energy | health
        public string LabelText;
        public int Value;
        public string ValueText;
        /// <summary>Vạch ngưỡng hiển thị trên thanh (0–100).</summary>
        public int[] Thresholds;
        public bool Warning;
    }

    public sealed class StatVM
    {
        public string LabelText;
        public string ValueText;
    }

    public sealed class DragonProfileVM
    {
        public DragonCardVM Card;
        public string IdentityText;
        /// <summary>Tên rồng; đã đặt tên riêng thì kèm tên loài.</summary>
        public string TitleText;
        public string LevelText;
        public string XpText;
        public float Xp01;
        public readonly List<BioRowVM> Bio = new List<BioRowVM>();
        public string BioStatusText;
        /// <summary>null khi chỉ số chưa về: hiện khung xương C-26.</summary>
        public List<StatVM> Combat;
        public string TaskText;
        public ActionVM Feed;
        /// <summary>Hồ sơ chỉ đọc của rồng bảo tồn: không cho ăn, không tab chỉnh sửa (ROSTER_V1 §2).</summary>
        public bool Preserved;
        public string PreservedNoteText;
        /// <summary>dragon.roster_move: Chuyển vào Khu bảo tồn / Đưa ra đảo. NeedsSwap = đàn đầy, mở bảng chọn rồng đổi chỗ.</summary>
        public ActionVM RosterMove;
        public bool NeedsSwap;
    }

    public sealed class DragonListVM
    {
        public string CountText;
        public readonly List<DragonCardVM> Cards = new List<DragonCardVM>();
        public ActionVM FeedAll;
        public string EmptyText;
        /// <summary>Tab S30: all · active · preserved (Yêu thích chưa có dữ liệu P1).</summary>
        public string Filter;
        public readonly List<(string Id, string Label)> Tabs = new List<(string, string)>();
        /// <summary>Đang lọc theo ô tìm: lưới trống thì hiện "Xóa tìm kiếm" thay vì Ấp trứng.</summary>
        public bool Searching;
    }

    /// <summary>S54 progress (D20.41, H05 §6): mốc Nhà chính kế, điều kiện khách quan ✓/✕, mở khóa ở cấp kế.</summary>
    public sealed class ProgressVM
    {
        public string TitleText;
        public string CurrentText, NextText;
        /// <summary>Null khi đã tối đa.</summary>
        public string MaxText;
        public readonly List<CostLineVM> Cost = new List<CostLineVM>();
        /// <summary>Điều kiện khác: (đạt, chữ).</summary>
        public readonly List<(bool Met, string Text)> Conditions = new List<(bool, string)>();
        public string TimeText;
        public string JobText;
        public string UnlocksHeadText;
        public readonly List<(string Kind, string Text)> Unlocks = new List<(string, string)>();
        public ActionVM GoHq;
    }

    /// <summary>Bảng chọn rồng hoạt động để đổi chỗ khi đàn đầy (atomic swap, ROSTER_V1 §2).</summary>
    public sealed class RosterSwapVM
    {
        public string TitleText, BodyText;
        public readonly List<(DragonCardVM Card, ActionVM Pick)> Options = new List<(DragonCardVM, ActionVM)>();
    }

    /// <summary>Một dòng giá (H02 §5 CostLineVM): cần / có / sau; thiếu thì đỏ + ✕ (C-16).</summary>
    /// <summary>S61 confirm_irreversible: như confirm_cost + cảnh báo "Không thể hoàn tác" + nút nguy hiểm.</summary>
    public sealed class CancelConfirmVM
    {
        public string TitleText, BodyText, WarningText;
        public readonly List<CostLineVM> Refund = new List<CostLineVM>();
        public ActionVM Confirm;
    }

    public sealed class CostLineVM
    {
        public string ResourceId;
        public string NameText;
        public long Need;
        public long Have;
        public string NeedText;
        public string HaveText;
        public bool IsShort;
    }

    public sealed class StorageRowVM
    {
        public string ResourceId;
        public string NameText;
        public string BalanceText;
        public string ProtectedText;
        /// <summary>Số dư đang nằm trọn trong ngưỡng.</summary>
        public bool Safe;
    }

    public sealed class CompareRowVM
    {
        public string LabelText;
        public string CurrentText;
        /// <summary>null ở cấp tối đa.</summary>
        public string NextText;
        public bool Up;
    }

    /// <summary>Công trình trên cảnh đảo (island.scene.building + bubble).</summary>
    public sealed class SceneBuildingVM
    {
        public string BuildingId;
        public string TypeId;
        public string NameText;
        public string LevelText;
        /// <summary>Ô góc và cạnh footprint trên lưới đảo.</summary>
        public int X, Y, Footprint;
        // Snapshot presentation: anchor and rotation are actual wire coordinates translated for display.
        // Legacy demo retains its corner/footprint convention.
        public bool ServerAnchor;
        public int ServerRotation;
        public bool Busy;
        public float Job01;
        /// <summary>Bong bóng thu hoạch: hiện khi đệm ≥ 50% sức chứa (H02 §4.1).</summary>
        public bool Bubble;
        public bool BubbleFull;
        public string BubbleResource;
        public bool BubblePending;
    }

    /// <summary>Panel công trình K2 (H03 §5): tab Thông tin và Nâng cấp.</summary>
    public sealed class BuildingPanelVM
    {
        public string BuildingId;
        public string TypeId;
        public string TitleText;
        public string Initial;

        // Thông tin
        public string EffectText;
        public bool HasBuffer;
        public float Buffer01;
        public string BufferText;
        /// <summary>Việc nâng đang chạy trên công trình, null nếu không có.</summary>
        public JobSlotVM Job;
        /// <summary>"Hủy" trong menu ⋯ của việc đang chạy (mở confirm_irreversible); null khi không hủy được.</summary>
        public ActionVM Cancel;
        /// <summary>"Thu hoạch {n}", null khi đệm &lt; 1 (ẩn nút).</summary>
        public ActionVM Collect;
        /// <summary>Nút "Chế tạo" ở công trình là trạm chế tạo (S28 §1); null khi không phải trạm.</summary>
        public ActionVM Craft;
        public ActionVM Primary;
        /// <summary>Kho cơ bản: bảng Số dư · Ngưỡng bảo vệ (UX09 §1.2); rỗng với công trình khác.</summary>
        public readonly List<StorageRowVM> Storage = new List<StorageRowVM>();
        /// <summary>"Ngưỡng = {gốc} gốc + {kho} từ kho".</summary>
        public string StorageBreakdownText;
        public string StorageNoteText;
        /// <summary>Dòng tình trạng theo loại (S23 §4), ví dụ Tổ rồng: "Đàn hoạt động 7/10", "Kho trứng 4/8".</summary>
        public readonly List<string> InfoLines = new List<string>();
        /// <summary>Tổ rồng: nút "Ấp trứng" → hatch; null với công trình khác.</summary>
        public ActionVM Hatch;

        // Nâng cấp
        public bool MaxLevel;
        public readonly List<CompareRowVM> Compare = new List<CompareRowVM>();
        /// <summary>"Bậc k/n", null khi cấp chỉ có một bậc.</summary>
        public string StepsText;
        public readonly List<CostLineVM> Cost = new List<CostLineVM>();
        public string TimeText;
        public string ReqText;
        public bool ReqMet;
        public ActionVM Upgrade;
    }

    public sealed class TabVM
    {
        public string Id;
        public string LabelText;
        public bool Selected;
        /// <summary>Chấm báo có cái nhận được (quest.tabs).</summary>
        public bool Dot;
        /// <summary>Huy hiệu số (mail.tabs: thư chưa đọc); 0 thì ẩn.</summary>
        public int Count;
    }

    public enum CatalogCardState { Open, Locked, Full, Owned }

    /// <summary>Thẻ danh mục xây (catalog.card, C-08 240 × 300).</summary>
    public sealed class CatalogCardVM
    {
        public string UxId;
        public string TypeId;
        public string NameText;
        public CatalogCardState State;
        public readonly List<CostLineVM> Cost = new List<CostLineVM>();
        /// <summary>"Miễn phí" khi cái đầu không tốn gì, null khi có giá.</summary>
        public string FreeText;
        public string TimeText;
        public string CountText;
        /// <summary>"Nhà chính {n}" / "Đã đủ", null khi mở.</summary>
        public string LockText;
        /// <summary>Lý do chưa xây được ngay (kể cả thiếu thợ/tài nguyên), null khi xây được.</summary>
        public string BlockText;
        public bool CanPlace;
        public string Target;
        public int UnlockHq;
        public int SortRank;
    }

    public sealed class BuildCatalogVM
    {
        public string BuildersText;
        public string Tab;
        public readonly List<TabVM> Tabs = new List<TabVM>();
        public readonly List<CatalogCardVM> Cards = new List<CatalogCardVM>();
    }

    /// <summary>Chế độ đặt công trình (H03 §7, UX08 B7).</summary>
    public sealed class PlacementVM
    {
        public string TypeId;
        public string NameText;
        public int Footprint;
        public int X, Y;
        public readonly List<CostLineVM> Cost = new List<CostLineVM>();
        public string TimeText;
        public string HintText;
        public bool Valid;
        /// <summary>"√ Hợp lệ" hoặc "× Chồng lên {tên}" / "× Ngoài đảo".</summary>
        public string ReasonText;
        public ActionVM Confirm;
    }

    /// <summary>Rồng trên cảnh đảo (island.scene.dragon + dragon_icon C-21).</summary>
    public sealed class SceneDragonVM
    {
        public string DragonId;
        public string ElementId;
        /// <summary>Họ rồng (FAM_001…), chọn dáng mô hình dựng bằng code; null → dáng Lâm long.</summary>
        public string FamilyId;
        public AgeSize Size;
        /// <summary>Vị trí trên mặt đất (m = ô lưới).</summary>
        public float X, Z;
        public DragonBadge Badge;
        public string BadgeText;
        public bool Working;
        /// <summary>Nhịp hoạt động trên đảo theo lần đồng bộ gần nhất. Bản demo và hồ sơ dùng Default.</summary>
        public DragonIdleStyle IdleStyle;
    }

    public enum DragonIdleStyle { Default, Rest, Hungry, Playful }

    public enum AgeSize { Small, Medium, Large }

    /// <summary>Panel rồng K2 (H04 §2, UX08 C2).</summary>
    public sealed class DragonPanelVM
    {
        public string DragonId;
        public DragonCardVM Card;
        public string TitleText;
        public readonly List<BioRowVM> Bio = new List<BioRowVM>();
        public string BioStatusText;
        public string TaskText;
        public ActionVM Assign;
        public ActionVM Profile;
        public ActionVM Feed;
    }

    public enum QuestRowState { Claimable, Active, Locked, Claimed }

    /// <summary>Một biểu tượng thưởng: tài nguyên có icon, vật phẩm/trứng dùng chữ đầu (chưa có art).</summary>
    public sealed class RewardVM
    {
        public string Id;
        public bool IsResource;
        public string AmountText;
        public string NameText;
        public string Initial;
        /// <summary>Nhóm biểu tượng của thưởng không phải tài nguyên: loại vật phẩm trong catalog, "leader_xp" hoặc "egg".</summary>
        public string Category;
    }

    /// <summary>quest.row (H05 §5, S50 §3).</summary>
    public sealed class QuestRowVM
    {
        public string QuestId;
        public QuestRowState State;
        public string NameText;
        public string DescText;
        public string ProgressText;
        public float Progress01;
        public string LockText;
        public readonly List<RewardVM> Rewards = new List<RewardVM>();
        public string MoreRewardsText;
        public ActionVM Claim;
        public ActionVM Go;
        /// <summary>Loại cho biểu tượng trái: collect · build · dragon · pve · other.</summary>
        public string Kind;
    }

    /// <summary>Thanh mốc ngày/tuần (quest.points, C-10).</summary>
    public sealed class QuestPointsVM
    {
        public float Value01;
        public string Text;
        /// <summary>Vị trí mốc 0–1 trên thanh.</summary>
        public float[] Marks;
        /// <summary>Rương mốc ngày (DAILY_COMPLETE_3); null ở tab Tuần.</summary>
        public ActionVM Chest;
        public QuestRowState ChestState;
    }

    public sealed class QuestScreenVM
    {
        public QuestTab Tab;
        public readonly List<TabVM> Tabs = new List<TabVM>();
        public string ResetText;
        public QuestPointsVM Points;
        public ActionVM ClaimAll;
        public readonly List<QuestRowVM> Rows = new List<QuestRowVM>();
        public string EmptyText;
    }

    public enum MailRowState { Unread, Read, Claimed, Waiting }

    /// <summary>mail.row (H06 §6, S51 §3).</summary>
    public sealed class MailRowVM
    {
        public string MailId;
        public MailRowState State;
        public bool Unread;
        public bool HasRewards;
        public string TitleText;
        public string AgeText;
        /// <summary>"Còn {n} ngày"; null khi không hết hạn.</summary>
        public string ExpiresText;
        /// <summary>≤ 3 ngày: màu cảnh báo + đồng hồ.</summary>
        public bool ExpiresSoon;
        public string WaitingText;
        public bool Selected;
    }

    /// <summary>mail.detail + mail.claim.</summary>
    public sealed class MailDetailVM
    {
        public string MailId;
        public string TitleText;
        public string MetaText;
        public string BodyText;
        public readonly List<RewardVM> Rewards = new List<RewardVM>();
        /// <summary>Null khi thư không có thưởng hoặc đã nhận.</summary>
        public ActionVM Claim;
        /// <summary>"Tới Tổ rồng" khi thư chờ chỗ trống.</summary>
        public ActionVM GoFree;
        public string ClaimedText;
    }

    public sealed class MailScreenVM
    {
        public string Tab;
        public readonly List<TabVM> Tabs = new List<TabVM>();
        public readonly List<MailRowVM> Rows = new List<MailRowVM>();
        public MailDetailVM Detail;
        public ActionVM ClaimAll;
        public string EmptyText;
    }

    /// <summary>bag.cell: một chồng vật phẩm hoặc nhóm cuộn kỹ năng (ux_specs.bag_presentation).</summary>
    public sealed class BagCellVM
    {
        public string ItemId;
        /// <summary>Nhóm cuộn: mở nhóm để chọn đúng ID.</summary>
        public bool IsGroup;
        public string NameText;
        public string Initial;
        public string Category;
        public string QtyText;
        public bool New;
        public bool Selected;
    }

    public sealed class BagSourceVM
    {
        public string Text;
        /// <summary>Đích "Đi tới"; null thì chỉ hiện chữ.</summary>
        public string Target;
    }

    /// <summary>bag.detail + bag.sources + bag.action.</summary>
    public sealed class BagDetailVM
    {
        public string ItemId;
        public string NameText;
        public string CategoryText;
        public string DescText;
        public string OwnedText;
        public readonly List<BagSourceVM> Sources = new List<BagSourceVM>();
        public string MoreSourcesText;
        public ActionVM Action;
        /// <summary>Hành động mở hộp Sử dụng (W39) thay vì điều hướng.</summary>
        public bool OpensUseDialog;
    }

    /// <summary>Bản xem trước Quần đảo (S72, chỉ bản dev).</summary>
    public sealed class WorldMapVM
    {
        public string TitleText;
        public string NoteText;
        /// <summary>Khung lưới đang vẽ (ô), gốc là ô trên-trái của khung.</summary>
        public int Columns, Rows, OriginX, OriginY;
        public readonly List<WorldNodeVM> Nodes = new List<WorldNodeVM>();
        public readonly List<WorldRouteVM> Routes = new List<WorldRouteVM>();
        public WorldPoiDetailVM Detail;
    }

    public sealed class WorldNodeVM
    {
        public string Id, UxId, NameText;
        /// <summary>Tọa độ ô trong khung (đã trừ gốc).</summary>
        public int X, Y;
        /// <summary>"res.food"… cho điểm tài nguyên, còn lại là loại điểm (home_anchor, npc…).</summary>
        public string Kind;
        public string Glyph;
        public bool Home, Locked, Selected;
        public string LockText;
    }

    public sealed class WorldRouteVM
    {
        public string Id;
        public int FromX, FromY, ToX, ToY;
        public bool Sea;
    }

    public sealed class WorldPoiDetailVM
    {
        public string Id, NameText, KindText;
        public readonly List<string> Lines = new List<string>();
        public ActionVM Send;
    }

    public sealed class BagScreenVM
    {
        public string Tab;
        public string Group;
        /// <summary>Đang lọc theo ô tìm (không gom nhóm cuộn).</summary>
        public bool Searching;
        public readonly List<TabVM> Tabs = new List<TabVM>();
        public string SortText;
        public readonly List<BagCellVM> Cells = new List<BagCellVM>();
        public BagDetailVM Detail;
        public string EmptyText;
        public ActionVM EmptyGo;
    }

    /// <summary>Hộp Sử dụng tăng tốc (W39, S52 §4).</summary>
    public sealed class BagUseVM
    {
        public string ItemId;
        public string TitleText;
        public int Qty, MaxQty;
        public string QtyText;
        public readonly List<(string jobId, string text, bool selected)> Targets = new List<(string, string, bool)>();
        public string TargetId;
        public string PreviewText;
        /// <summary>"Dư {x} sẽ mất" (chữ vàng) khi dùng quá số cần.</summary>
        public string WasteText;
        /// <summary>Số lượng vừa đủ để xong việc, cho nút "Chỉ dùng đủ".</summary>
        public int EnoughQty;
        public ActionVM Use;
    }

    public enum SettingKind { Slider, Toggle, Choice, Link, Info, Note, Button }

    public sealed class SettingOptionVM
    {
        public string Id;
        public string LabelText;
        public bool Selected;
    }

    /// <summary>Một dòng cài đặt 72 dp: nhãn trái, điều khiển phải, mô tả phụ dưới nhãn (S55 §1).</summary>
    public sealed class SettingRowVM
    {
        /// <summary>Mã UX08 E6: settings.&lt;tab&gt;.&lt;tên&gt;.</summary>
        public string UxId;
        public string Key;
        public SettingKind Kind;
        public string LabelText;
        public string DescText;
        public int Value;
        public string ValueText;
        public bool On;
        /// <summary>Nhãn chữ trạng thái công tắc "Bật ✓ / Tắt".</summary>
        public string StateText;
        public readonly List<SettingOptionVM> Options = new List<SettingOptionVM>();
        public bool Enabled = true;
        public string DisabledReasonText;
        public string WarningText;
        public string Target;
        public string ButtonText;
        /// <summary>Chữ đưa vào bộ nhớ tạm khi khác <see cref="ValueText"/> (mã người chơi hiện rút gọn, chép đủ).</summary>
        public string CopyText;
    }

    public sealed class SettingsScreenVM
    {
        public string Tab;
        public readonly List<TabVM> Tabs = new List<TabVM>();
        public readonly List<SettingRowVM> Rows = new List<SettingRowVM>();
        public string FooterText;
        public string UpdateText;
    }

    public enum PveNodeState { Won, Next, Open, Locked }

    public sealed class PveNodeVM
    {
        public string StageId;
        public string NumberText;
        public PveNodeState State;
        public bool Boss;
        public bool Selected;
        public string LockText;
    }

    public sealed class EnemyChipVM
    {
        public string EnemyId;
        public string NameText;
        public string ElementId;
        public string ElementText;
        public string LevelText;
        public bool Boss;
    }

    /// <summary>pve.card (S40 §2).</summary>
    public sealed class PveCardVM
    {
        public string StageId;
        public string TitleText;
        public string DescText;
        public readonly List<EnemyChipVM> Enemies = new List<EnemyChipVM>();
        public string BossText;
        public string SuggestText;
        public string WinText;
        public readonly List<RewardVM> FirstWin = new List<RewardVM>();
        public bool FirstWinClaimed;
        public readonly List<RewardVM> Repeat = new List<RewardVM>();
        public string RepeatLeftText;
        public string LockText;
        public ActionVM Prepare;
        public ActionVM Quick;
    }

    public sealed class PveMapVM
    {
        public readonly List<PveNodeVM> Nodes = new List<PveNodeVM>();
        public PveCardVM Card;
    }

    /// <summary>Một rồng trong hàng chọn hoặc ô đội (S41 §3–4).</summary>
    public sealed class PrepDragonVM
    {
        public string DragonId;
        public string NameText;
        public string LevelText;
        public string ElementId;
        public string ElementText;
        public string HpText;
        public bool Eligible;
        public string ReasonText;
        public bool InTeam;
        /// <summary>So với kẻ địch chính: "Mạnh hơn ▲" / "Yếu hơn ▼" / "Ngang".</summary>
        public string MatchText;
        public int Match;
    }

    /// <summary>
    /// Một gợi ý phản ứng nguyên tố trong đội (EMOTIONAL_REWARD_V1 §3, GAME_FEEL_SPECS §5): luôn là "có thể",
    /// không bảo đảm kích hoạt, không dự báo thắng.
    /// </summary>
    public sealed class ReactionHintVM
    {
        public string ReactionId;
        /// <summary>Ô gây trạng thái và ô kích hoạt (0–4), để nối dải sáng.</summary>
        public int FromSlot, ToSlot;
        public string FromElementId, ToElementId;
        /// <summary>"Đóng băng (Thủy → Băng)".</summary>
        public string TitleText;
        /// <summary>"Đóng băng kẻ địch 1 giây".</summary>
        public string EffectText;
        /// <summary>"Thủy gây Ướt, rồi Băng đánh trúng".</summary>
        public string ConditionText;
        public string TagText;
    }

    public sealed class PrepScreenVM
    {
        public string StageId;
        public string TitleText;
        /// <summary>5 ô theo vị trí; null = trống.</summary>
        public readonly PrepDragonVM[] Slots = new PrepDragonVM[5];
        public readonly List<PrepDragonVM> Roster = new List<PrepDragonVM>();
        public readonly List<EnemyChipVM> Enemies = new List<EnemyChipVM>();
        public string TacticsText;
        public string TacticsDesc;
        public string FewerText;
        public ActionVM AutoFill;
        public ActionVM Fight;
        /// <summary>Tối đa 2 gợi ý; rỗng khi đội chưa có cặp nào.</summary>
        public readonly List<ReactionHintVM> Reactions = new List<ReactionHintVM>();
        public string ReactionsHeader;
        /// <summary>"+n phản ứng khác" khi đội có hơn 2; null nếu không.</summary>
        public string MoreReactionsText;
        /// <summary>Câu điều kiện chung: không bảo đảm kích hoạt.</summary>
        public string ReactionsNote;
        /// <summary>Engine chưa áp phản ứng thật: ghi rõ, không hiện như hiệu ứng đã chạy. Null khi đã hỗ trợ.</summary>
        public string ReactionsUnsupportedText;
    }

    public sealed class PveContributionVM
    {
        public string Label, MetricsText;
        /// <summary>Tên và nguyên tố lúc vào trận (theo bản ghi); null khi bản ghi cũ không có chân dung.</summary>
        public string NameText, ElementId;
        public long DamageDealt, DamageTaken, HealingDone;
    }

    /// <summary>Kết quả trận (S43): hộp L4.</summary>
    public sealed class PveResultVM
    {
        public bool Win;
        public string TitleText;
        public string TimeText;
        public readonly List<RewardVM> Rewards = new List<RewardVM>();
        public string EggText;
        public readonly List<(string name, string xp)> Xp = new List<(string, string)>();
        public string LeftText;
        public string NoRewardText;
        public string TipText;
        public readonly List<PveContributionVM> Contributions = new List<PveContributionVM>();
        public bool ContributionLogUnavailable;
        public ActionVM Primary;
        public readonly List<ActionVM> Secondary = new List<ActionVM>();
    }

    public enum HatchSlotState { Empty, Running, Ready }

    /// <summary>hatch.slot (H04 §7, JobSlotVM).</summary>
    public sealed class HatchSlotVM
    {
        public string JobId;
        public HatchSlotState State;
        public string EggText;
        public string ElementId;
        public string TimeText;
        public float Progress01;
        public ActionVM Claim;
    }

    /// <summary>hatch.egg (UX09 §2, C-08 biến thể trứng).</summary>
    public sealed class EggCardVM
    {
        public string EggId;
        public string SpeciesText;
        public string ElementId;
        public string RarityId;
        public string RarityText;
        public string TimeText;
        public bool Selected;
    }

    /// <summary>hatch.preview: thẻ trứng đang chọn.</summary>
    public sealed class EggDetailVM
    {
        public string EggId;
        public string TitleText;
        public string RarityId;
        public string RarityText;
        public string ElementId;
        public string ElementText;
        public string SizeText;
        public string FamilyText;
        public string TimeText;
        public string SourceText;
    }

    public sealed class HatchScreenVM
    {
        public string CapsText;
        public readonly List<HatchSlotVM> Slots = new List<HatchSlotVM>();
        public string StorageText;
        public string SortText;
        public readonly List<EggCardVM> Eggs = new List<EggCardVM>();
        public EggDetailVM Detail;
        public string EmptyText;
        public ActionVM EmptyGo;
        /// <summary>Owned đầy: chặn Ấp, trứng vẫn an toàn.</summary>
        public string CapFullText;
        /// <summary>Active đầy: không chặn, chỉ báo rồng mới vào khu bảo tồn.</summary>
        public string ActiveFullText;
        public ActionVM Start;
    }

    /// <summary>hatch_reveal (S39): thẻ kết quả, độ hiếm bằng chữ.</summary>
    public sealed class HatchRevealVM
    {
        public string TitleText;
        public string NameText;
        public string RarityId;
        public string RarityText;
        public string ElementId;
        public string ElementText;
        public string FamilyText;
        public bool NewCodex;
        public string NewCodexText;
        /// <summary>Nơi máy chủ đã xếp rồng: khu bảo tồn (true) hay đàn hoạt động.</summary>
        public bool Preserved;
        public string DestinationText;
        public ActionVM Home;
        public ActionVM Profile;
    }

    /// <summary>breed.parent_a/b (H04 §8).</summary>
    public sealed class BreedParentVM
    {
        public string LabelText;
        public string DragonId;
        public string NameText;
        public string LevelText;
        public string ElementId;
        public string ElementText;
        public string RarityId;
        public string RarityText;
        public string EmptyText;
    }

    public sealed class BreedCandidateVM
    {
        public string DragonId;
        public string NameText;
        public string InfoText;
        public string ElementId;
        public bool Eligible;
        public string ReasonText;
        public bool Selected;
    }

    /// <summary>Một dòng phân bố: loài con, độ hiếm hoặc nguyên tố, với % (H08 §1.3).</summary>
    public sealed class OddsRowVM
    {
        public string Id;
        public string NameText;
        public float Value01;
        public string PercentText;
        public string ElementId;
    }

    public sealed class BreedScreenVM
    {
        public string StorageText;
        public BreedParentVM ParentA, ParentB;
        public string FilterText;
        public readonly List<BreedCandidateVM> Candidates = new List<BreedCandidateVM>();
        /// <summary>Dự báo; rỗng khi chưa đủ cặp.</summary>
        public readonly List<OddsRowVM> Outcomes = new List<OddsRowVM>();
        public readonly List<OddsRowVM> Rarities = new List<OddsRowVM>();
        public readonly List<OddsRowVM> Elements = new List<OddsRowVM>();
        public string DisclaimerText;
        public string SureEggText;
        public readonly List<CostLineVM> Cost = new List<CostLineVM>();
        public string TimeText;
        public string RestText;
        /// <summary>Việc lai đang chạy: "Đang lai · 3g 12p".</summary>
        public readonly List<string> Running = new List<string>();
        public string[] ConfirmLines;
        public ActionVM Start;
    }

    /// <summary>skills.slot[1..5] (H04 §5).</summary>
    public sealed class SkillSlotVM
    {
        public int Index;
        public string SkillId;
        /// <summary>Kỹ năng công việc (xây, sản xuất) chứ không phải chiến đấu: để chọn biểu tượng ô.</summary>
        public bool Work;
        public string NameText;
        public string LevelText;
        public bool Locked;
        public string LockText;
        public bool Selected;
    }

    /// <summary>skills.known[1..8].</summary>
    public sealed class SkillCardVM
    {
        public string SkillId;
        public string NameText;
        public string LevelText;
        public string KindText;
        public bool Equipped;
        public bool Selected;
    }

    /// <summary>skills.detail: hiện tại → cấp kế, không gợi ý nên dùng kỹ năng nào.</summary>
    public sealed class SkillDetailVM
    {
        public string SkillId;
        public string NameText;
        public string LevelText;
        public string KindText;
        public string ContextText;
        public string DescText;
        public string EffectNow;
        public string EffectNext;
        public string CooldownNow;
        public string CooldownNext;
        public string NextLabel;
        public string SourceText;
        public string BooksText;
    }

    public sealed class LearnOptionVM
    {
        public string ItemId;
        public string NameText;
        public string QtyText;
        public string DescText;
        public ActionVM Learn;
    }

    public sealed class SkillsScreenVM
    {
        public string TitleText;
        public string BooksText;
        public string KnownText;
        public readonly List<SkillSlotVM> Slots = new List<SkillSlotVM>();
        public readonly List<SkillCardVM> Known = new List<SkillCardVM>();
        public ActionVM LearnSlot;
        public readonly List<LearnOptionVM> LearnOptions = new List<LearnOptionVM>();
        public SkillDetailVM Detail;
        public ActionVM Equip;
        public ActionVM Upgrade;
    }

    public enum CodexState { Unknown, Seen, OwnedBefore, Owned }

    /// <summary>codex.cell (H05 §8): loài chưa biết không lộ tên hay hình.</summary>
    public sealed class CodexCellVM
    {
        public string SpeciesId;
        public CodexState State;
        public string NameText;
        public string ElementId;
        public string BadgeText;
        public bool Selected;
    }

    public sealed class CodexGroupVM
    {
        public string FamilyId;
        public string HeaderText;
        public readonly List<CodexCellVM> Cells = new List<CodexCellVM>();
    }

    public sealed class CodexDetailVM
    {
        public string SpeciesId;
        public CodexState State;
        public string TitleText;
        public string StateText;
        public string FamilyText;
        public string ElementId;
        public string ElementText;
        public string SizeText;
        public string WhereText;
        public string NicheText;
        public ActionVM ViewDragons;
    }

    public sealed class CodexScreenVM
    {
        public string ProgressText;
        public string FamilyFilterText;
        public string ElementFilterText;
        public readonly List<CodexGroupVM> Groups = new List<CodexGroupVM>();
        public string EmptyText;
        public CodexDetailVM Detail;
    }

    public sealed class GearSlotVM
    {
        public int Index;
        public string Slot;
        public string LabelText;
        public bool Locked;
        public string LockText;
        public string GearId;
        public string NameText;
        public string RarityId;
        public string LevelText;
        public string StatText;
        public bool Selected;
    }

    public sealed class GearItemVM
    {
        public string GearId;
        public string NameText;
        public string RarityId;
        public string RarityText;
        public string LevelText;
        public string StatText;
        /// <summary>"Đang mặc: {rồng}" khi món ở rồng khác; "Đang mặc" khi ở rồng này.</summary>
        public string WornText;
        public bool OnThis;
        public bool Selected;
    }

    public sealed class GearColumnVM
    {
        public string HeadText;
        /// <summary>"Trống" khi ô chưa có món.</summary>
        public string EmptyText;
        public string NameText;
        public string RarityText;
        public string StatText;
    }

    public sealed class GearEnhanceVM
    {
        public string TitleText;
        public string BeforeText, AfterText;
        public string GoldText, StoneText;
        public string BalanceText;
        public string ChanceText;
        /// <summary>null khi tỷ lệ 100%.</summary>
        public string PityText;
        public ActionVM Confirm;
    }

    public sealed class GearScreenVM
    {
        public string TitleText;
        public readonly List<ActionVM> Presets = new List<ActionVM>();
        public int ActivePreset;
        public readonly List<GearSlotVM> Slots = new List<GearSlotVM>();
        public int SelectedSlot;
        public string ListTitleText;
        public readonly List<GearItemVM> Items = new List<GearItemVM>();
        public string ListEmptyText;
        /// <summary>C-25: rồng chưa có món nào và kho trống → "Trang bị kiếm từ PvE" + Tới PvE.</summary>
        public bool Empty;
        public ActionVM GoPve;
        public string SelectedGearId;
        public GearColumnVM Current, Chosen;
        public string DeltaText;
        /// <summary>1 tăng, −1 giảm, 0 không đổi.</summary>
        public int DeltaSign;
        public ActionVM Primary;
        /// <summary>Món đang ở rồng khác: hỏi trước khi gửi.</summary>
        public string MoveConfirmText;
        public ActionVM Enhance;
        public GearEnhanceVM EnhanceDialog;
    }

    public sealed class CraftTabVM
    {
        public string Id;
        public string LabelText;
        public bool Selected;
    }

    public sealed class RecipeRowVM
    {
        public string RecipeId;
        public string NameText;
        public string KindText;
        /// <summary>"Làm được ×n" khi đủ; null khi thiếu.</summary>
        public string CanMakeText;
        /// <summary>"Cần Nhà chính n" khi khóa.</summary>
        public string LockText;
        public string RarityId;
        public bool Selected;
    }

    public sealed class CraftInputVM
    {
        public string ItemId;
        public string Text;
        public bool Short;
        public string ShortText;
        /// <summary>Nguồn kiếm đầu tiên (C-16) khi thiếu.</summary>
        public string SourceTarget;
    }

    public sealed class RecipeDetailVM
    {
        public string RecipeId;
        public string OutputText;
        public string RarityId, RarityText;
        public string StatText;
        public string SubText;
        public readonly List<CraftInputVM> Inputs = new List<CraftInputVM>();
        public int Qty, MaxQty;
        public string QtyText;
        public string PreviewText;
        public ActionVM Confirm;
        /// <summary>Thân hộp confirm_cost: nguyên liệu trừ và đầu ra.</summary>
        public string ConfirmBodyText;
    }

    public sealed class CraftScreenVM
    {
        public string TitleText;
        public readonly List<CraftTabVM> Stations = new List<CraftTabVM>();
        public readonly List<CraftTabVM> Filters = new List<CraftTabVM>();
        public readonly List<RecipeRowVM> Rows = new List<RecipeRowVM>();
        public string EmptyText;
        public RecipeDetailVM Detail;
    }

    public sealed class StoryChapterVM
    {
        public string ChapterId;
        public string NumberText;
        public string NameText;
        public bool Done;
        /// <summary>Nhà chính dưới mức gợi ý: mờ nhưng vẫn mở được.</summary>
        public bool Dim;
        public string SuggestText;
        public bool Selected;
        public bool Dot;
    }

    public sealed class StoryScreenVM
    {
        public string TitleText;
        public string ChapterText;
        public readonly List<StoryChapterVM> Chapters = new List<StoryChapterVM>();
        public string ChapterId;
        public string NpcText, ChapterNameText, SummaryText, SuggestText;
        public readonly List<QuestRowVM> Rows = new List<QuestRowVM>();
        public string SelectedQuestId;
        /// <summary>Bong bóng thoại của nhiệm vụ đang chọn, cắt ≤ 60 ký tự mỗi bong bóng.</summary>
        public readonly List<string> Bubbles = new List<string>();
        public string BubbleSpeaker;
        /// <summary>Lời Rồng Mộc nối sau thoại hoàn thành; rỗng khi nhiệm vụ chưa nhận.</summary>
        public readonly List<string> CompanionBubbles = new List<string>();
        public string CompanionSpeaker;
    }

    public enum TitleState { Owned, Ready, Locked }

    public sealed class LeaderStatVM
    {
        public string LabelText;
        public string ValueText;
    }

    public sealed class TitleCellVM
    {
        public string AchievementId;
        public string TitleText;
        public TitleState State;
        public bool Equipped;
        public string ConditionText;
        public string ProgressText;
    }

    public sealed class LeaderScreenVM
    {
        public string TitleText;
        public string NameText;
        public string EquippedTitleText;
        public string LevelText;
        public string XpText;
        public float Xp01;
        public readonly List<LeaderStatVM> Stats = new List<LeaderStatVM>();
        public string UidShortText, Uid;
        public string NoteText;
        public string TitlesHeadText;
        public readonly List<TitleCellVM> Titles = new List<TitleCellVM>();
        public string HistoryEmptyText;
    }

    public sealed class AccountVM
    {
        public bool Guest;
        public string StatusText;
        public string Uid, UidText;
        public string RegionText, NoteText;
        /// <summary>Khách: mở bước chọn nhà cung cấp; null khi đã liên kết.</summary>
        public ActionVM Link;
        public readonly List<ActionVM> ProviderOptions = new List<ActionVM>();
    }

    public sealed class GeneChipVM
    {
        public string GeneId;
        public string NameText;
        public string ValueText;
        public string DescText;
    }

    public sealed class ParentCardVM
    {
        public string DragonId;
        public string NameText;
        public string SpeciesText;
        public string ElementId;
        /// <summary>Chỉ những đặc điểm ngoại hình đã biết ở cả hai rồng.</summary>
        public string SharedText;
        /// <summary>Đã thả, hoang dã hoặc bảo tồn.</summary>
        public string TagText;
        /// <summary>Mở hồ sơ khi còn trong đàn; null khi đã thả/hoang dã.</summary>
        public string Target;
    }

    public sealed class ElementRowVM
    {
        public string ElementId;
        public string NameText;
        public bool Primary;
        public string AffinityText, MasteryText, ResistText;
    }

    public sealed class DragonGenesVM
    {
        public string KnownHeadText;
        public readonly List<GeneChipVM> Genes = new List<GeneChipVM>();
        /// <summary>Số gen chưa biết, hiện thành các chip "?".</summary>
        public int UnknownCount;
        public readonly List<ParentCardVM> Parents = new List<ParentCardVM>();
        public readonly List<ParentCardVM> Children = new List<ParentCardVM>();
        public int ChildCount, ChildrenPage;
        public ActionVM ParentsPair;
        public ActionVM Tree;
        public readonly List<ElementRowVM> Elements = new List<ElementRowVM>();
        public ActionVM Breed;
    }

    public sealed class DragonSkillsTabVM
    {
        public readonly List<SkillSlotVM> Slots = new List<SkillSlotVM>();
        public string KnownText;
        public ActionVM Manage;
    }

    public sealed class DragonGearTabVM
    {
        public readonly List<CraftTabVM> Presets = new List<CraftTabVM>();
        public readonly List<GearSlotVM> Slots = new List<GearSlotVM>();
        public string TotalText;
        public ActionVM Manage;
    }

    public sealed class PedigreeNodeVM
    {
        public string DragonId;
        public int Generation;
        /// <summary>Vị trí trong đời (0 … 2^gen − 1), để dựng cây ngang.</summary>
        public int Slot;
        /// <summary>Hàng hiển thị, điểm giữa các nhánh bố mẹ đang mở (đếm từ 0).</summary>
        public float Row;
        public string NameText, SpeciesText, ElementId;
        public bool Released, Wild, Owned, Preserved;
        public string Target;
        /// <summary>Có đời trước chưa tải: hiện nút "+".</summary>
        public bool CanExpand;
    }

    public sealed class PedigreeVM
    {
        public string TitleText;
        public int Depth;
        public int RowCount;
        public readonly List<PedigreeNodeVM> Nodes = new List<PedigreeNodeVM>();
        public ActionVM Expand;
        public string LegendText;
    }
}
