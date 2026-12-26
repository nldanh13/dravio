using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    public sealed class ItemDef
    {
        public string Id;
        public Text2 Name;
        /// <summary>item_details.ui_category (skill_scroll, speedup, material…).</summary>
        public string Category;
        /// <summary>item_details.use_action (job.speedup, skill.learn, recipe.craft…).</summary>
        public string UseAction;
        /// <summary>Giây rút ngắn của tăng tốc (items.value); 0 với loại khác.</summary>
        public long Seconds;
        public string LearnSkillId;
        /// <summary>item_details.acquisition_refs: nguồn kiếm.</summary>
        public string[] Sources;
    }

    /// <summary>
    /// Vật phẩm P1 sinh từ <c>item_details.json</c> + <c>items.json</c> + localization. Vật phẩm P2 (chế tạo trang bị,
    /// mỹ phẩm, bản vẽ) không vào catalog nên không hiện trong túi.
    /// </summary>
    public sealed class ItemCatalog
    {
        public readonly List<ItemDef> All = new List<ItemDef>();
        readonly Dictionary<string, ItemDef> _byId = new Dictionary<string, ItemDef>();

        public static readonly ItemCatalog P1 = Create();

        /// <summary>Cả nguyên liệu, ngọc và cuộn P2: chỉ máy chủ bật Forge hoặc Scrolls mới phát. <see cref="All"/> vẫn chỉ có P1.</summary>
        public ItemDef Get(string id) => id != null && _byId.TryGetValue(id, out var d) ? d : Forge.Item(id) ?? Scrolls.Item(id);

        static ItemCatalog Create()
        {
            var c = new ItemCatalog();
            c.Fill();
            return c;
        }

        void Add(string id, Text2 name, string category, string useAction, long seconds, string learnSkill, string[] sources)
        {
            var d = new ItemDef { Id = id, Name = name, Category = category, UseAction = useAction, Seconds = seconds, LearnSkillId = learnSkill, Sources = sources };
            All.Add(d);
            _byId[id] = d;
        }

        // Sinh bằng script từ item_details.json, items.json, localization/core-vi-en-v1.json. Không sửa tay.
        void Fill()
        {
            Add("ITM_001", new Text2("Sách kỹ năng", "Skill Book"), "skill_book", "skill.upgrade", 0, null, new string[] { "PVE_001:first_win", "PVE_002:first_win", "PVE_003:first_win", "PVE_004:first_win", "PVE_005:first_win", "PVE_006:first_win", "PVE_007:first_win", "PVE_008:first_win", "PVE_009:first_win", "PVE_010:first_win", "PVE_011:first_win", "PVE_012:first_win", "PVE_013:first_win", "PVE_014:first_win", "PVE_015:first_win", "PVE_016:first_win", "PVE_017:first_win", "PVE_018:first_win", "PVE_019:first_win", "PVE_020:first_win", "DAILY:claim_all", "WEEKLY:WKL_05", "WEEKLY_PVE_BOOKS", "QST_013", "QST_016", "QST_019", "QST_023", "QST_026", "QST_029", "QST_033", "QST_036", "QST_039", "QST_043", "QST_046", "QST_049", "QST_053", "QST_056", "QST_059", "QST_063", "QST_066", "QST_069", "QST_073", "QST_076", "QST_079", "QST_083", "QST_086", "QST_089", "QST_093", "QST_096", "QST_099", "STQ_005", "STQ_010", "STQ_015", "STQ_020", "STQ_025", "EVT_HARVEST:60", "ALB_001:personal_milestones:5000" });
            Add("ITM_002", new Text2("Tăng tốc 1 phút", "1-Minute Speedup"), "speedup", "job.speedup", 60, null, new string[] { "WEEKLY_MATERIALS" });
            Add("ITM_003", new Text2("Tăng tốc 5 phút", "5-Minute Speedup"), "speedup", "job.speedup", 300, null, new string[] { "WEEKLY:WKL_01", "WEEKLY_MATERIALS" });
            Add("ITM_004", new Text2("Tăng tốc 15 phút", "15-Minute Speedup"), "speedup", "job.speedup", 900, null, new string[] { "WEEKLY_MATERIALS" });
            Add("ITM_005", new Text2("Tăng tốc 60 phút", "60-Minute Speedup"), "speedup", "job.speedup", 3600, null, new string[] { "WEEKLY_MATERIALS" });
            Add("ITM_006", new Text2("Mảnh Tinh hoa", "Essence Fragment"), "evolution_fragment", "recipe.craft", 0, null, new string[] { "PVE_010:first_win", "PVE_011:first_win", "PVE_012:first_win", "PVE_013:first_win", "PVE_014:first_win", "PVE_015:first_win", "PVE_016:first_win", "PVE_017:first_win", "PVE_018:first_win", "PVE_019:first_win", "PVE_020:first_win", "WEEKLY:WKL_03", "TOWER", "WEEKLY_MATERIALS", "EVOLUTION_CODEX:E1", "EVOLUTION_CODEX:E2", "EVOLUTION_CODEX:E3", "EVOLUTION_CODEX:EX", "ACH_001", "ACH_002", "ACH_003", "ACH_004", "ACH_005", "ACH_006", "ACH_007", "ACH_008", "ACH_009", "ACH_011", "ACH_012", "ACH_013", "ACH_014", "ACH_015", "ACH_016", "ACH_017", "ACH_018", "ACH_019", "ACH_021", "ACH_022", "ACH_023", "ACH_024", "ACH_025", "ACH_026", "ACH_027", "ACH_028", "ACH_029", "ACH_031", "ACH_032", "ACH_033", "ACH_034", "ACH_035", "ACH_036", "ACH_037", "ACH_038", "ACH_039", "ACH_041", "ACH_042", "ACH_043", "ACH_044", "ACH_045", "ACH_046", "ACH_047", "ACH_048", "ACH_049", "EVT_CARE:50", "ALB_001:personal_milestones:20000", "ALB_001:group_milestones:300000" });
            Add("ITM_007", new Text2("Tinh hoa tiến hóa", "Evolution Essence"), "evolution_essence", "evolution.extend", 0, null, new string[] { "EVOLUTION_MILESTONES", "REC_001" });
            Add("ITM_008", new Text2("Vảy cổ", "Ancient Scale"), "material", "recipe.craft", 0, null, new string[] { "PVE_015:first_win", "PVE_020:first_win", "PVE_DAILY_SCALE" });
            Add("ITM_009", new Text2("Đá hoàn nguyên", "Reversion Stone"), "evolution_reset", "evolution.reset", 0, null, new string[] { "ACH_010", "ACH_020", "ACH_030", "ACH_040", "ACH_050" });
            Add("ITM_010", new Text2("Quặng thô", "Raw Ore"), "material", "recipe.craft", 0, null, new string[] { "PVE_001:repeat_win", "PVE_005:repeat_win", "PVE_009:repeat_win", "PVE_013:repeat_win", "PVE_017:repeat_win" });
            Add("ITM_011", new Text2("Sợi bền", "Strong Fiber"), "material", "recipe.craft", 0, null, new string[] { "PVE_002:repeat_win", "PVE_006:repeat_win", "PVE_010:repeat_win", "PVE_014:repeat_win", "PVE_018:repeat_win" });
            Add("ITM_012", new Text2("Da mềm", "Soft Hide"), "material", "recipe.craft", 0, null, new string[] { "PVE_003:repeat_win", "PVE_007:repeat_win", "PVE_011:repeat_win", "PVE_015:repeat_win", "PVE_019:repeat_win" });
            Add("ITM_013", new Text2("Vảy mỏng", "Thin Scale"), "material", "recipe.craft", 0, null, new string[] { "PVE_004:repeat_win", "PVE_008:repeat_win", "PVE_012:repeat_win", "PVE_016:repeat_win", "PVE_020:repeat_win" });
            Add("ITM_021", new Text2("Cuộn Hơi thở rực", "Blazing Breath Scroll"), "skill_scroll", "skill.learn", 0, "SKL_001", new string[] { "PVE_001:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_022", new Text2("Cuộn Vảy cứng", "Hardened Scales Scroll"), "skill_scroll", "skill.learn", 0, "SKL_002", new string[] { "PVE_002:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_023", new Text2("Cuộn Tiếng gầm", "Dread Roar Scroll"), "skill_scroll", "skill.learn", 0, "SKL_003", new string[] { "PVE_003:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_024", new Text2("Cuộn Nhựa sống", "Life Sap Scroll"), "skill_scroll", "skill.learn", 0, "SKL_004", new string[] { "PVE_004:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_025", new Text2("Cuộn Phản đòn", "Retaliation Scroll"), "skill_scroll", "skill.learn", 0, "SKL_005", new string[] { "PVE_005:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_026", new Text2("Cuộn Cần mẫn", "Diligence Scroll"), "skill_scroll", "skill.learn", 0, "SKL_006", new string[] { "PVE_006:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_027", new Text2("Cuộn Tay thợ", "Master Builder Scroll"), "skill_scroll", "skill.learn", 0, "SKL_007", new string[] { "PVE_007:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_029", new Text2("Cuộn Cắn chính xác", "Execution Bite Scroll"), "skill_scroll", "skill.learn", 0, "SKL_009", new string[] { "PVE_009:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_030", new Text2("Cuộn Vồ nhanh", "Quick Pounce Scroll"), "skill_scroll", "skill.learn", 0, "SKL_010", new string[] { "PVE_010:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_031", new Text2("Cuộn Quật đuôi", "Tail Lash Scroll"), "skill_scroll", "skill.learn", 0, "SKL_011", new string[] { "PVE_011:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_032", new Text2("Cuộn Móng xé", "Rending Claw Scroll"), "skill_scroll", "skill.learn", 0, "SKL_012", new string[] { "PVE_012:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_033", new Text2("Cuộn Đâm sừng", "Horn Thrust Scroll"), "skill_scroll", "skill.learn", 0, "SKL_013", new string[] { "PVE_013:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_034", new Text2("Cuộn Lao tới", "Lunge Scroll"), "skill_scroll", "skill.learn", 0, "SKL_014", new string[] { "PVE_014:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_035", new Text2("Cuộn Nanh xoáy", "Spiral Fang Scroll"), "skill_scroll", "skill.learn", 0, "SKL_015", new string[] { "PVE_015:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_036", new Text2("Cuộn Cú bổ", "Crushing Strike Scroll"), "skill_scroll", "skill.learn", 0, "SKL_016", new string[] { "PVE_016:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_037", new Text2("Cuộn Sóng xung kích", "Shockwave Scroll"), "skill_scroll", "skill.learn", 0, "SKL_017", new string[] { "PVE_017:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_038", new Text2("Cuộn Đập đất", "Earth Slam Scroll"), "skill_scroll", "skill.learn", 0, "SKL_018", new string[] { "PVE_018:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_039", new Text2("Cuộn Quét cánh", "Wing Sweep Scroll"), "skill_scroll", "skill.learn", 0, "SKL_019", new string[] { "PVE_019:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_040", new Text2("Cuộn Vòng xoáy", "Vortex Scroll"), "skill_scroll", "skill.learn", 0, "SKL_020", new string[] { "PVE_020:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_041", new Text2("Cuộn Hất đuôi", "Tail Sweep Scroll"), "skill_scroll", "skill.learn", 0, "SKL_021", new string[] { "PVE_001:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_042", new Text2("Cuộn Vũ điệu móng", "Claw Dance Scroll"), "skill_scroll", "skill.learn", 0, "SKL_022", new string[] { "PVE_002:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_043", new Text2("Cuộn Che chắn", "Emergency Ward Scroll"), "skill_scroll", "skill.learn", 0, "SKL_023", new string[] { "PVE_003:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_044", new Text2("Cuộn Giáp đồng đội", "Group Ward Scroll"), "skill_scroll", "skill.learn", 0, "SKL_024", new string[] { "PVE_004:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_045", new Text2("Cuộn Chắn đường", "Hold the Line Scroll"), "skill_scroll", "skill.learn", 0, "SKL_025", new string[] { "PVE_005:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_046", new Text2("Cuộn Bảo hộ", "Champion's Guard Scroll"), "skill_scroll", "skill.learn", 0, "SKL_026", new string[] { "PVE_006:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_047", new Text2("Cuộn Phòng tuyến", "Bulwark Scroll"), "skill_scroll", "skill.learn", 0, "SKL_027", new string[] { "PVE_007:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_048", new Text2("Cuộn Vệ sĩ", "Bodyguard Scroll"), "skill_scroll", "skill.learn", 0, "SKL_028", new string[] { "PVE_008:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_049", new Text2("Cuộn Chữa lành", "Mend Scroll"), "skill_scroll", "skill.learn", 0, "SKL_029", new string[] { "PVE_009:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_050", new Text2("Cuộn Hơi thở dịu", "Soothing Breath Scroll"), "skill_scroll", "skill.learn", 0, "SKL_030", new string[] { "PVE_010:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_051", new Text2("Cuộn Hồi sức", "Second Wind Scroll"), "skill_scroll", "skill.learn", 0, "SKL_031", new string[] { "PVE_011:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_052", new Text2("Cuộn Chia sẻ sinh lực", "Share Vitality Scroll"), "skill_scroll", "skill.learn", 0, "SKL_032", new string[] { "PVE_012:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_053", new Text2("Cuộn Bàn tay lành", "Healing Touch Scroll"), "skill_scroll", "skill.learn", 0, "SKL_033", new string[] { "PVE_013:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_054", new Text2("Cuộn Tịnh dưỡng", "Restoration Scroll"), "skill_scroll", "skill.learn", 0, "SKL_034", new string[] { "PVE_014:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_055", new Text2("Cuộn Bước vững", "Steady Stance Scroll"), "skill_scroll", "skill.learn", 0, "SKL_035", new string[] { "PVE_015:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_056", new Text2("Cuộn Bản năng né", "Evasive Instinct Scroll"), "skill_scroll", "skill.learn", 0, "SKL_036", new string[] { "PVE_016:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_057", new Text2("Cuộn Tập trung", "Focus Scroll"), "skill_scroll", "skill.learn", 0, "SKL_037", new string[] { "PVE_017:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_058", new Text2("Cuộn Móng sắc", "Keen Claws Scroll"), "skill_scroll", "skill.learn", 0, "SKL_038", new string[] { "PVE_018:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_059", new Text2("Cuộn Nhịp nhanh", "Quickened Rhythm Scroll"), "skill_scroll", "skill.learn", 0, "SKL_039", new string[] { "PVE_019:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_060", new Text2("Cuộn Kiên cường", "Resolve Scroll"), "skill_scroll", "skill.learn", 0, "SKL_040", new string[] { "PVE_020:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_061", new Text2("Cuộn Hộ thân", "Self Ward Scroll"), "skill_scroll", "skill.learn", 0, "SKL_041", new string[] { "PVE_001:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_062", new Text2("Cuộn Bền bỉ", "Endurance Scroll"), "skill_scroll", "skill.learn", 0, "SKL_042", new string[] { "PVE_002:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_067", new Text2("Cuộn Thợ khéo", "Skilled Artisan Scroll"), "skill_scroll", "skill.learn", 0, "SKL_047", new string[] { "PVE_007:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_071", new Text2("Cuộn Gầm cảnh cáo", "Warning Roar Scroll"), "skill_scroll", "skill.learn", 0, "SKL_051", new string[] { "PVE_011:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_072", new Text2("Cuộn Đẩy lui", "Repulse Scroll"), "skill_scroll", "skill.learn", 0, "SKL_052", new string[] { "PVE_012:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_073", new Text2("Cuộn Cản bước", "Hamstring Scroll"), "skill_scroll", "skill.learn", 0, "SKL_053", new string[] { "PVE_013:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_074", new Text2("Cuộn Gây nhiễu", "Disruption Scroll"), "skill_scroll", "skill.learn", 0, "SKL_054", new string[] { "PVE_014:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_075", new Text2("Cuộn Dồn ép", "Pressure Field Scroll"), "skill_scroll", "skill.learn", 0, "SKL_055", new string[] { "PVE_015:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_076", new Text2("Cuộn Mất nhịp", "Offbeat Scroll"), "skill_scroll", "skill.learn", 0, "SKL_056", new string[] { "PVE_016:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_077", new Text2("Cuộn Hỗ trợ tiến công", "War Cry Scroll"), "skill_scroll", "skill.learn", 0, "SKL_057", new string[] { "PVE_017:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_078", new Text2("Cuộn Thủ thế tập thể", "Shared Guard Scroll"), "skill_scroll", "skill.learn", 0, "SKL_058", new string[] { "PVE_018:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_079", new Text2("Cuộn Khích lệ", "Inspire Scroll"), "skill_scroll", "skill.learn", 0, "SKL_059", new string[] { "PVE_019:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_080", new Text2("Cuộn Hợp lực", "United Defense Scroll"), "skill_scroll", "skill.learn", 0, "SKL_060", new string[] { "PVE_020:first_win", "WEEKLY_SCROLL_CHOICE" });
            Add("ITM_081", new Text2("Ấn cổ Lâm long", "Ancient Woodland Seal"), "evolution_branch_material", "evolution.start", 0, null, new string[] { "FAMILY_RELIC_1" });
            Add("ITM_082", new Text2("Ấn cổ Dực long", "Ancient Winged Seal"), "evolution_branch_material", "evolution.start", 0, null, new string[] { "FAMILY_RELIC_2" });
            Add("ITM_083", new Text2("Ấn cổ Thạch long", "Ancient Stone Seal"), "evolution_branch_material", "evolution.start", 0, null, new string[] { "FAMILY_RELIC_3" });
            Add("ITM_084", new Text2("Ấn cổ Xà long", "Ancient Serpent Seal"), "evolution_branch_material", "evolution.start", 0, null, new string[] { "FAMILY_RELIC_4" });
            Add("ITM_085", new Text2("Ấn cổ Vũ long", "Ancient Sky Seal"), "evolution_branch_material", "evolution.start", 0, null, new string[] { "FAMILY_RELIC_5" });
            Add("ITM_086", new Text2("Ấn cổ Hải long", "Ancient Sea Seal"), "evolution_branch_material", "evolution.start", 0, null, new string[] { "FAMILY_RELIC_6" });
            Add("ITM_087", new Text2("Xúc tác tăng trưởng", "Growth Catalyst"), "growth_speedup", "dragon.growth_speedup", 1800, null, new string[] { "WEEKLY_MATERIALS", "EVT_CARE:15" });
            Add("ITM_088", new Text2("Đá cường hóa", "Enhancement Stone"), "enhance_material", "gear.enhance", 0, null, new string[] { "PVE_004:repeat_win", "PVE_008:repeat_win", "PVE_012:repeat_win", "PVE_016:repeat_win", "PVE_020:repeat_win", "WEEKLY_ENHANCE" });
        }
    }
}
