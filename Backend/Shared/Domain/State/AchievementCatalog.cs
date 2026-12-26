// Các dòng c.Add sinh bởi Backend/Shared/tools/generate-achievements.mjs, bảng EXP từ leader_xp_levels.json. Không sửa tay.
// Gói bản địa hóa chưa có chữ thành tựu/danh hiệu: chỉ có tiếng Việt (bản en dùng chung).
using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    public sealed class AchievementDef
    {
        public string Id;
        /// <summary>Danh hiệu nhận được (title, chỉ trang trí, combat_buff 0).</summary>
        public string Title;
        public string Name, Description;
        public string Event;
        public long Threshold;
        public string Previous;
        public QuestReward[] Rewards;
    }

    /// <summary>Thành tựu → danh hiệu (D01-Account-Detail §9) và bảng EXP thủ lĩnh (trần 50).</summary>
    public sealed class AchievementCatalog
    {
        public const int LeaderLevelMax = 50;
        /// <summary>leader_xp_levels.next_xp theo cấp (chỉ số = cấp − 1); 0 ở cấp tối đa.</summary>
        public static readonly long[] LeaderNextXp = { 200, 475, 789, 1131, 1495, 1878, 2277, 2690, 3117, 3556, 4006, 4466, 4936, 5416, 5903, 6400, 6903, 7415, 7933, 8458, 8990, 9529, 10073, 10624, 11180, 11742, 12309, 12881, 13459, 14042, 14629, 15221, 15818, 16420, 17026, 17636, 18250, 18869, 19492, 20118, 20749, 21384, 22022, 22664, 23310, 23959, 24612, 25268, 25928, 0 };

        public readonly List<AchievementDef> All = new List<AchievementDef>();
        readonly Dictionary<string, AchievementDef> _byId = new Dictionary<string, AchievementDef>(StringComparer.Ordinal);

        public static readonly AchievementCatalog P1 = Create();

        public AchievementDef Get(string id) => id != null && _byId.TryGetValue(id, out var d) ? d : null;

        void Add(string id, string title, string name, string desc, string ev, long threshold, string prev, long leaderXp, string item)
        {
            var d = new AchievementDef { Id = id, Title = title, Name = name, Description = desc, Event = ev, Threshold = threshold, Previous = prev };
            var rewards = new List<QuestReward>();
            if (leaderXp > 0) rewards.Add(new QuestReward { Type = QuestReward.Kind.Resource, Id = "leader_xp", Qty = leaderXp });
            if (item != null) rewards.Add(new QuestReward { Type = QuestReward.Kind.Item, Id = item, Qty = 1 });
            d.Rewards = rewards.ToArray();
            All.Add(d);
            _byId[id] = d;
        }

        static AchievementCatalog Create()
        {
            var c = new AchievementCatalog();
            c.Add("ACH_001", "Nhà sưu tầm 1", "Nhà sưu tầm — Khởi đầu", "Đạt 3 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 3, null, 100, "ITM_006");
            c.Add("ACH_002", "Nhà sưu tầm 2", "Nhà sưu tầm — Làm quen", "Đạt 6 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 6, "ACH_001", 200, "ITM_006");
            c.Add("ACH_003", "Nhà sưu tầm 3", "Nhà sưu tầm — Vững bước", "Đạt 9 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 9, "ACH_002", 300, "ITM_006");
            c.Add("ACH_004", "Nhà sưu tầm 4", "Nhà sưu tầm — Gom góp", "Đạt 12 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 12, "ACH_003", 400, "ITM_006");
            c.Add("ACH_005", "Nhà sưu tầm 5", "Nhà sưu tầm — Mở rộng", "Đạt 15 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 15, "ACH_004", 500, "ITM_006");
            c.Add("ACH_006", "Nhà sưu tầm 6", "Nhà sưu tầm — Chăm chỉ", "Đạt 18 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 18, "ACH_005", 600, "ITM_006");
            c.Add("ACH_007", "Nhà sưu tầm 7", "Nhà sưu tầm — Thành thạo", "Đạt 21 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 21, "ACH_006", 700, "ITM_006");
            c.Add("ACH_008", "Nhà sưu tầm 8", "Nhà sưu tầm — Bền bỉ", "Đạt 24 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 24, "ACH_007", 800, "ITM_006");
            c.Add("ACH_009", "Nhà sưu tầm 9", "Nhà sưu tầm — Chuyên nghiệp", "Đạt 27 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 27, "ACH_008", 900, "ITM_006");
            c.Add("ACH_010", "Nhà sưu tầm 10", "Nhà sưu tầm — Bậc thầy", "Đạt 30 loài đã khám phá trên toàn tài khoản.", "owned_species_discovered", 30, "ACH_009", 1000, "ITM_009");
            c.Add("ACH_011", "Nhà gây giống 1", "Nhà gây giống — Khởi đầu", "Đạt 5 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 5, null, 100, "ITM_006");
            c.Add("ACH_012", "Nhà gây giống 2", "Nhà gây giống — Làm quen", "Đạt 10 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 10, "ACH_011", 200, "ITM_006");
            c.Add("ACH_013", "Nhà gây giống 3", "Nhà gây giống — Vững bước", "Đạt 15 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 15, "ACH_012", 300, "ITM_006");
            c.Add("ACH_014", "Nhà gây giống 4", "Nhà gây giống — Gom góp", "Đạt 20 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 20, "ACH_013", 400, "ITM_006");
            c.Add("ACH_015", "Nhà gây giống 5", "Nhà gây giống — Mở rộng", "Đạt 25 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 25, "ACH_014", 500, "ITM_006");
            c.Add("ACH_016", "Nhà gây giống 6", "Nhà gây giống — Chăm chỉ", "Đạt 30 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 30, "ACH_015", 600, "ITM_006");
            c.Add("ACH_017", "Nhà gây giống 7", "Nhà gây giống — Thành thạo", "Đạt 35 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 35, "ACH_016", 700, "ITM_006");
            c.Add("ACH_018", "Nhà gây giống 8", "Nhà gây giống — Bền bỉ", "Đạt 40 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 40, "ACH_017", 800, "ITM_006");
            c.Add("ACH_019", "Nhà gây giống 9", "Nhà gây giống — Chuyên nghiệp", "Đạt 45 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 45, "ACH_018", 900, "ITM_006");
            c.Add("ACH_020", "Nhà gây giống 10", "Nhà gây giống — Bậc thầy", "Đạt 50 trứng lai đã nhận trên toàn tài khoản.", "breed_eggs", 50, "ACH_019", 1000, "ITM_009");
            c.Add("ACH_021", "Nhà tiến hóa 1", "Nhà tiến hóa — Khởi đầu", "Đạt 5 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 5, null, 100, "ITM_006");
            c.Add("ACH_022", "Nhà tiến hóa 2", "Nhà tiến hóa — Làm quen", "Đạt 10 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 10, "ACH_021", 200, "ITM_006");
            c.Add("ACH_023", "Nhà tiến hóa 3", "Nhà tiến hóa — Vững bước", "Đạt 15 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 15, "ACH_022", 300, "ITM_006");
            c.Add("ACH_024", "Nhà tiến hóa 4", "Nhà tiến hóa — Gom góp", "Đạt 20 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 20, "ACH_023", 400, "ITM_006");
            c.Add("ACH_025", "Nhà tiến hóa 5", "Nhà tiến hóa — Mở rộng", "Đạt 25 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 25, "ACH_024", 500, "ITM_006");
            c.Add("ACH_026", "Nhà tiến hóa 6", "Nhà tiến hóa — Chăm chỉ", "Đạt 30 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 30, "ACH_025", 600, "ITM_006");
            c.Add("ACH_027", "Nhà tiến hóa 7", "Nhà tiến hóa — Thành thạo", "Đạt 35 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 35, "ACH_026", 700, "ITM_006");
            c.Add("ACH_028", "Nhà tiến hóa 8", "Nhà tiến hóa — Bền bỉ", "Đạt 40 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 40, "ACH_027", 800, "ITM_006");
            c.Add("ACH_029", "Nhà tiến hóa 9", "Nhà tiến hóa — Chuyên nghiệp", "Đạt 45 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 45, "ACH_028", 900, "ITM_006");
            c.Add("ACH_030", "Nhà tiến hóa 10", "Nhà tiến hóa — Bậc thầy", "Đạt 50 lần tiến hóa thành công trên toàn tài khoản.", "evolve_success", 50, "ACH_029", 1000, "ITM_009");
            c.Add("ACH_031", "Kiến trúc sư 1", "Kiến trúc sư — Khởi đầu", "Đạt 5 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 5, null, 100, "ITM_006");
            c.Add("ACH_032", "Kiến trúc sư 2", "Kiến trúc sư — Làm quen", "Đạt 10 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 10, "ACH_031", 200, "ITM_006");
            c.Add("ACH_033", "Kiến trúc sư 3", "Kiến trúc sư — Vững bước", "Đạt 15 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 15, "ACH_032", 300, "ITM_006");
            c.Add("ACH_034", "Kiến trúc sư 4", "Kiến trúc sư — Gom góp", "Đạt 20 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 20, "ACH_033", 400, "ITM_006");
            c.Add("ACH_035", "Kiến trúc sư 5", "Kiến trúc sư — Mở rộng", "Đạt 25 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 25, "ACH_034", 500, "ITM_006");
            c.Add("ACH_036", "Kiến trúc sư 6", "Kiến trúc sư — Chăm chỉ", "Đạt 30 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 30, "ACH_035", 600, "ITM_006");
            c.Add("ACH_037", "Kiến trúc sư 7", "Kiến trúc sư — Thành thạo", "Đạt 35 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 35, "ACH_036", 700, "ITM_006");
            c.Add("ACH_038", "Kiến trúc sư 8", "Kiến trúc sư — Bền bỉ", "Đạt 40 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 40, "ACH_037", 800, "ITM_006");
            c.Add("ACH_039", "Kiến trúc sư 9", "Kiến trúc sư — Chuyên nghiệp", "Đạt 45 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 45, "ACH_038", 900, "ITM_006");
            c.Add("ACH_040", "Kiến trúc sư 10", "Kiến trúc sư — Bậc thầy", "Đạt 50 cấp công trình đã hoàn tất trên toàn tài khoản.", "build_steps", 50, "ACH_039", 1000, "ITM_009");
            c.Add("ACH_041", "Người bảo vệ đảo 1", "Người bảo vệ đảo — Khởi đầu", "Đạt 2 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 2, null, 100, "ITM_006");
            c.Add("ACH_042", "Người bảo vệ đảo 2", "Người bảo vệ đảo — Làm quen", "Đạt 4 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 4, "ACH_041", 200, "ITM_006");
            c.Add("ACH_043", "Người bảo vệ đảo 3", "Người bảo vệ đảo — Vững bước", "Đạt 6 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 6, "ACH_042", 300, "ITM_006");
            c.Add("ACH_044", "Người bảo vệ đảo 4", "Người bảo vệ đảo — Gom góp", "Đạt 8 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 8, "ACH_043", 400, "ITM_006");
            c.Add("ACH_045", "Người bảo vệ đảo 5", "Người bảo vệ đảo — Mở rộng", "Đạt 10 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 10, "ACH_044", 500, "ITM_006");
            c.Add("ACH_046", "Người bảo vệ đảo 6", "Người bảo vệ đảo — Chăm chỉ", "Đạt 12 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 12, "ACH_045", 600, "ITM_006");
            c.Add("ACH_047", "Người bảo vệ đảo 7", "Người bảo vệ đảo — Thành thạo", "Đạt 14 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 14, "ACH_046", 700, "ITM_006");
            c.Add("ACH_048", "Người bảo vệ đảo 8", "Người bảo vệ đảo — Bền bỉ", "Đạt 16 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 16, "ACH_047", 800, "ITM_006");
            c.Add("ACH_049", "Người bảo vệ đảo 9", "Người bảo vệ đảo — Chuyên nghiệp", "Đạt 18 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 18, "ACH_048", 900, "ITM_006");
            c.Add("ACH_050", "Người bảo vệ đảo 10", "Người bảo vệ đảo — Bậc thầy", "Đạt 20 màn PvE thắng lần đầu trên toàn tài khoản.", "pve_first_wins", 20, "ACH_049", 1000, "ITM_009");
            c.Add("ACH_051", "Dấu ấn đầu tiên", "Dấu ấn đầu tiên", "Khám phá một đột biến biểu hiện ở con rồng do mình lai.", "bred_mutation_discovered", 1, null, 0, null);
            c.Add("ACH_052", "Toàn đội trở về", "Toàn đội trở về", "Thắng trận boss mà không rồng nào trong đội xuất phát bị hạ.", "boss_flawless_win", 1, null, 0, null);
            c.Add("ACH_053", "Trọn một họ rồng", "Trọn một họ rồng", "Khám phá đủ mọi loài mục tiêu của một họ trong Codex.", "family_collection_complete", 1, null, 0, null);
            return c;
        }
    }
}
