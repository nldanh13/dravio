using System.Collections.Generic;

namespace Dravio.Domain.ViewModels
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
    }

    public sealed class ResourceChipVM
    {
        public string UxId;
        public string ResourceId;
        public string AmountText;
        public long AmountExact;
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
    }

    public sealed class HudButtonVM
    {
        public string UxId;
        public string LabelText;
        public string Icon;
        public bool Visible = true;
        public int BadgeCount;
        public bool Dot;
        public string Target;
    }

    public sealed class IslandHudVM
    {
        public string AvatarUxId = "island.hud.avatar";
        public string LeaderName;
        public string LevelText;
        public float Xp01;
        public bool LevelMax;
        public readonly List<ResourceChipVM> Resources = new List<ResourceChipVM>();
        public readonly List<HudButtonVM> Side = new List<HudButtonVM>();
        public readonly List<JobSlotVM> Builders = new List<JobSlotVM>();
        public readonly List<HudButtonVM> Main = new List<HudButtonVM>();
        public bool Online;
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
        public string LevelText;
        public string XpText;
        public float Xp01;
        public readonly List<BioRowVM> Bio = new List<BioRowVM>();
        public string BioStatusText;
        /// <summary>null khi chỉ số chưa về: hiện khung xương C-26.</summary>
        public List<StatVM> Combat;
        public string TaskText;
        public ActionVM Feed;
    }

    public sealed class DragonListVM
    {
        public string CountText;
        public readonly List<DragonCardVM> Cards = new List<DragonCardVM>();
        public ActionVM FeedAll;
        public string EmptyText;
    }
}
