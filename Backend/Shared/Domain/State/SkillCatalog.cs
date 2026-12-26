// Sinh từ GameData/GCD-1.0/skills.json, skill_learning_rules.json và localization/core-vi-en-v1.json. Không sửa tay.
using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    public sealed class SkillDef
    {
        public string Id;
        public Text2 Name;
        public Text2 Description;
        /// <summary>active · passive · trigger.</summary>
        public string Kind;
        public string Effect;
        public float[] Values;
        public float[] Cooldowns;
        public int MaxLevel;
        public string ScrollId;
        /// <summary>Chỉ có tác dụng với tài nguyên này; null là mọi loại.</summary>
        public string Only;
    }

    /// <summary>Kỹ năng P1 và luật học/ô/nâng (D10-Detail, S34 §2).</summary>
    public sealed class SkillCatalog
    {
        public const int LearnedMax = 8;
        /// <summary>(cấp rồng, số ô) — skill_learning_rules.slot_unlocks.</summary>
        public static readonly (int level, int slots)[] SlotUnlocks = { (1, 2), (10, 3), (25, 4), (40, 5) };
        public const int SlotMax = 5;
        /// <summary>Sách kỹ năng (items.ITM_001, use_action skill.upgrade).</summary>
        public const string BookItem = "ITM_001";
        /// <summary>Sách cần để lên cấp n (chỉ số = cấp đích): Lv2 1, Lv3 2, Lv4 3, Lv5 5 (S34 §2).</summary>
        public static readonly int[] BooksForLevel = { 0, 0, 1, 2, 3, 5 };

        public readonly List<SkillDef> All = new List<SkillDef>();
        readonly Dictionary<string, SkillDef> _byId = new Dictionary<string, SkillDef>(StringComparer.Ordinal);
        readonly Dictionary<string, SkillDef> _byScroll = new Dictionary<string, SkillDef>(StringComparer.Ordinal);

        public static readonly SkillCatalog P1 = Create();

        /// <summary>Cả kỹ năng thám hiểm P2: chỉ máy chủ bật Scrolls mới phát cuộn. <see cref="All"/> vẫn chỉ có P1.</summary>
        public SkillDef Get(string id) => id != null && _byId.TryGetValue(id, out var d) ? d : Scrolls.Def(id);
        public SkillDef ByScroll(string itemId) => itemId != null && _byScroll.TryGetValue(itemId, out var d) ? d : Scrolls.ByScroll(itemId);

        public static int SlotsAt(int level)
        {
            int n = SlotUnlocks[0].slots;
            foreach (var (lv, slots) in SlotUnlocks) if (level >= lv) n = slots;
            return n;
        }

        /// <summary>Cấp rồng mở ô thứ i (1..5).</summary>
        public static int UnlockLevel(int slot)
        {
            foreach (var (lv, slots) in SlotUnlocks) if (slots >= slot) return lv;
            return int.MaxValue;
        }

        void Add(string id, Text2 name, Text2 desc, string kind, string effect, float[] values, float[] cds, int max, string scroll)
        {
            var d = new SkillDef { Id = id, Name = name, Description = desc, Kind = kind, Effect = effect, Values = values, Cooldowns = cds, MaxLevel = max, ScrollId = scroll };
            All.Add(d);
            _byId[id] = d;
            if (scroll != null) _byScroll[scroll] = d;
        }

        static SkillCatalog Create()
        {
            var c = new SkillCatalog();
            c.Fill();
            return c;
        }

        void Fill()
        {
            Add("SKL_001", new Text2("Hơi thở rực", "Blazing Breath"), new Text2("Gây sát thương hình nón 3 ô, tối đa 3 mục tiêu.", "Deals damage in a 3-tile cone, hitting up to 3 targets."), "active", "attack", new[] { 1.5f, 1.65f, 1.8f, 1.95f, 2.15f }, new[] { 12.0f, 11.5f, 11.0f, 10.5f, 10.0f }, 5, "ITM_021");
            Add("SKL_002", new Text2("Vảy cứng", "Hardened Scales"), new Text2("Tăng DEF bản thân trong trận.", "Increases the caster's DEF during battle."), "passive", "defense_pct", new[] { 6.0f, 7.0f, 8.0f, 9.0f, 10.0f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_022");
            Add("SKL_003", new Text2("Tiếng gầm", "Dread Roar"), new Text2("Giảm tốc 30% trong vùng 2 ô.", "Reduces movement speed by 30% within a 2-tile area."), "active", "slow_duration", new[] { 2.0f, 2.25f, 2.5f, 2.75f, 3.0f }, new[] { 15.0f, 15.0f, 15.0f, 15.0f, 15.0f }, 5, "ITM_023");
            Add("SKL_004", new Text2("Nhựa sống", "Life Sap"), new Text2("Hồi HP cho đồng đội có tỷ lệ HP thấp nhất.", "Restores HP to the ally with the lowest percentage of HP."), "active", "heal_max_hp_pct", new[] { 12.0f, 13.5f, 15.0f, 16.5f, 18.0f }, new[] { 20.0f, 19.0f, 18.0f, 17.0f, 16.0f }, 5, "ITM_024");
            Add("SKL_005", new Text2("Phản đòn", "Retaliation"), new Text2("15% cơ hội phản sát thương, hồi nội bộ 5 giây; không phản dây chuyền.", "15% chance to reflect damage; 5-second internal cooldown. Cannot trigger chain reflections."), "trigger", "reflect_damage_pct", new[] { 20.0f, 22.0f, 24.0f, 27.0f, 30.0f }, new[] { 5.0f, 5.0f, 5.0f, 5.0f, 5.0f }, 5, "ITM_025");
            Add("SKL_006", new Text2("Cần mẫn", "Diligence"), new Text2("Tăng hỗ trợ sản xuất khi được gán công trình.", "Increases production support when assigned to a building."), "passive", "production_bonus_pct", new[] { 5.0f, 6.0f, 7.0f, 8.0f, 10.0f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_026");
            Add("SKL_007", new Text2("Tay thợ", "Master Builder"), new Text2("Tăng hỗ trợ xây khi được gán dự án.", "Increases construction support when assigned to a project."), "passive", "build_bonus_pct", new[] { 5.0f, 6.0f, 7.0f, 8.0f, 10.0f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_027");
            Add("SKL_009", new Text2("Cắn chính xác", "Execution Bite"), new Text2("Kết liễu mục tiêu yếu; nếu không có mục tiêu dưới 45% HP thì đánh thường.", "Finishes off a weakened target; uses a basic attack if no target is below 45% HP."), "active", "attack", new[] { 1.6f, 1.76f, 1.92f, 2.08f, 2.24f }, new[] { 12.0f, 12.0f, 12.0f, 12.0f, 12.0f }, 5, "ITM_029");
            Add("SKL_010", new Text2("Vồ nhanh", "Quick Pounce"), new Text2("Đòn ngắn hồi nhanh, ưu tiên kẻ gần nhất.", "A short-range attack with a fast cooldown; prioritizes the nearest enemy."), "active", "attack", new[] { 1.2f, 1.32f, 1.44f, 1.56f, 1.68f }, new[] { 9.0f, 9.0f, 9.0f, 9.0f, 9.0f }, 5, "ITM_030");
            Add("SKL_011", new Text2("Quật đuôi", "Tail Lash"), new Text2("Đánh kẻ có ATK cao nhất trong tầm.", "Strikes the enemy with the highest ATK in range."), "active", "attack", new[] { 1.8f, 1.98f, 2.16f, 2.34f, 2.52f }, new[] { 13.5f, 13.5f, 13.5f, 13.5f, 13.5f }, 5, "ITM_031");
            Add("SKL_012", new Text2("Móng xé", "Rending Claw"), new Text2("Ưu tiên đối thủ có DEF thấp nhất.", "Prioritizes the enemy with the lowest DEF."), "active", "attack", new[] { 1.6f, 1.76f, 1.92f, 2.08f, 2.24f }, new[] { 12.0f, 12.0f, 12.0f, 12.0f, 12.0f }, 5, "ITM_032");
            Add("SKL_013", new Text2("Đâm sừng", "Horn Thrust"), new Text2("Tấn công mục tiêu phòng thủ cao; không xuyên giáp bổ sung.", "Strikes a high-defense target; grants no additional armor penetration."), "active", "attack", new[] { 2.0f, 2.2f, 2.4f, 2.6f, 2.8f }, new[] { 15.0f, 15.0f, 15.0f, 15.0f, 15.0f }, 5, "ITM_033");
            Add("SKL_014", new Text2("Lao tới", "Lunge"), new Text2("Đánh kẻ xa nhất trong tầm; không dịch chuyển tức thời.", "Strikes the farthest enemy in range; does not teleport."), "active", "attack", new[] { 1.8f, 1.98f, 2.16f, 2.34f, 2.52f }, new[] { 13.5f, 13.5f, 13.5f, 13.5f, 13.5f }, 5, "ITM_034");
            Add("SKL_015", new Text2("Nanh xoáy", "Spiral Fang"), new Text2("Chọn kẻ địch còn tỷ lệ HP cao nhất.", "Targets the enemy with the highest remaining HP percentage."), "active", "attack", new[] { 1.6f, 1.76f, 1.92f, 2.08f, 2.24f }, new[] { 12.0f, 12.0f, 12.0f, 12.0f, 12.0f }, 5, "ITM_035");
            Add("SKL_016", new Text2("Cú bổ", "Crushing Strike"), new Text2("Tập trung mục tiêu có HP tối đa lớn nhất.", "Focuses on the target with the highest maximum HP."), "active", "attack", new[] { 2.0f, 2.2f, 2.4f, 2.6f, 2.8f }, new[] { 15.0f, 15.0f, 15.0f, 15.0f, 15.0f }, 5, "ITM_036");
            Add("SKL_017", new Text2("Sóng xung kích", "Shockwave"), new Text2("Sóng tròn quanh bản thân, tối đa 3 kẻ địch.", "A circular shockwave around the caster that hits up to 3 enemies."), "active", "attack", new[] { 1.0f, 1.1f, 1.2f, 1.3f, 1.4f }, new[] { 8.0f, 8.0f, 8.0f, 8.0f, 8.0f }, 5, "ITM_037");
            Add("SKL_018", new Text2("Đập đất", "Earth Slam"), new Text2("Tầm nhỏ, tối đa 4 kẻ địch đứng sát.", "A short-range slam that hits up to 4 nearby enemies."), "active", "attack", new[] { 1.13f, 1.24f, 1.35f, 1.46f, 1.57f }, new[] { 12.0f, 12.0f, 12.0f, 12.0f, 12.0f }, 5, "ITM_038");
            Add("SKL_019", new Text2("Quét cánh", "Wing Sweep"), new Text2("Quét hình quạt rộng, không yêu cầu rồng có cánh.", "Sweeps a wide arc; wings are not required."), "active", "attack", new[] { 1.5f, 1.65f, 1.8f, 1.95f, 2.1f }, new[] { 12.0f, 12.0f, 12.0f, 12.0f, 12.0f }, 5, "ITM_039");
            Add("SKL_020", new Text2("Vòng xoáy", "Vortex"), new Text2("Vùng tròn tại mục tiêu ở xa.", "Creates a circular area around a distant target."), "active", "attack", new[] { 1.5f, 1.65f, 1.8f, 1.95f, 2.1f }, new[] { 12.0f, 12.0f, 12.0f, 12.0f, 12.0f }, 5, "ITM_040");
            Add("SKL_021", new Text2("Hất đuôi", "Tail Sweep"), new Text2("Quét nửa vòng trước mặt, tối đa hai mục tiêu.", "Sweeps a semicircle in front of the caster, hitting up to 2 targets."), "active", "attack", new[] { 1.5f, 1.65f, 1.8f, 1.95f, 2.1f }, new[] { 8.0f, 8.0f, 8.0f, 8.0f, 8.0f }, 5, "ITM_041");
            Add("SKL_022", new Text2("Vũ điệu móng", "Claw Dance"), new Text2("Đòn nhiều mục tiêu, hệ số mỗi mục tiêu thấp.", "Hits multiple targets with a lower damage coefficient per target."), "active", "attack", new[] { 0.9f, 0.99f, 1.08f, 1.17f, 1.26f }, new[] { 12.0f, 12.0f, 12.0f, 12.0f, 12.0f }, 5, "ITM_042");
            Add("SKL_023", new Text2("Che chắn", "Emergency Ward"), new Text2("Khiên khẩn cấp cho đồng đội yếu.", "Grants an emergency shield to a weakened ally."), "active", "shield_max_hp_pct", new[] { 16.0f, 17.6f, 19.2f, 20.8f, 22.4f }, new[] { 20.0f, 20.0f, 20.0f, 20.0f, 20.0f }, 5, "ITM_043");
            Add("SKL_024", new Text2("Giáp đồng đội", "Group Ward"), new Text2("Khiên nhỏ cho tối đa 3 đồng đội gần.", "Grants small shields to up to 3 nearby allies."), "active", "shield_max_hp_pct", new[] { 8.0f, 8.8f, 9.6f, 10.4f, 11.2f }, new[] { 30.0f, 30.0f, 30.0f, 30.0f, 30.0f }, 5, "ITM_044");
            Add("SKL_025", new Text2("Chắn đường", "Hold the Line"), new Text2("Khiên bản thân khi đang chịu áp lực.", "Shields the caster when under pressure."), "active", "shield_max_hp_pct", new[] { 16.0f, 17.6f, 19.2f, 20.8f, 22.4f }, new[] { 20.0f, 20.0f, 20.0f, 20.0f, 20.0f }, 5, "ITM_045");
            Add("SKL_026", new Text2("Bảo hộ", "Champion's Guard"), new Text2("Bảo vệ rồng sát thương cao nhất.", "Protects the dragon with the highest damage output."), "active", "shield_max_hp_pct", new[] { 16.0f, 17.6f, 19.2f, 20.8f, 22.4f }, new[] { 20.0f, 20.0f, 20.0f, 20.0f, 20.0f }, 5, "ITM_046");
            Add("SKL_027", new Text2("Phòng tuyến", "Bulwark"), new Text2("Chia khiên cho hai đồng đội ở tuyến đầu.", "Divides shielding between two frontline allies."), "active", "shield_max_hp_pct", new[] { 10.0f, 11.0f, 12.0f, 13.0f, 14.0f }, new[] { 25.0f, 25.0f, 25.0f, 25.0f, 25.0f }, 5, "ITM_047");
            Add("SKL_028", new Text2("Vệ sĩ", "Bodyguard"), new Text2("Khiên hồi nhanh cho đồng đội gần nhất, không tự chọn.", "Quickly recharging shield for the nearest ally; no manual targeting."), "active", "shield_max_hp_pct", new[] { 12.0f, 13.2f, 14.4f, 15.6f, 16.8f }, new[] { 15.0f, 15.0f, 15.0f, 15.0f, 15.0f }, 5, "ITM_048");
            Add("SKL_029", new Text2("Chữa lành", "Mend"), new Text2("Hồi phục cứu nguy; không hồi sinh.", "Emergency healing; cannot revive defeated allies."), "active", "heal_max_hp_pct", new[] { 12.0f, 13.2f, 14.4f, 15.6f, 16.8f }, new[] { 20.0f, 20.0f, 20.0f, 20.0f, 20.0f }, 5, "ITM_049");
            Add("SKL_030", new Text2("Hơi thở dịu", "Soothing Breath"), new Text2("Hồi lượng nhỏ cho nhóm đồng đội gần.", "Restores a small amount of HP to nearby allies."), "active", "heal_max_hp_pct", new[] { 6.0f, 6.6f, 7.2f, 7.8f, 8.4f }, new[] { 30.0f, 30.0f, 30.0f, 30.0f, 30.0f }, 5, "ITM_050");
            Add("SKL_031", new Text2("Hồi sức", "Second Wind"), new Text2("Tự hồi khi máu thấp.", "Heals the caster when HP is low."), "active", "heal_max_hp_pct", new[] { 12.0f, 13.2f, 14.4f, 15.6f, 16.8f }, new[] { 20.0f, 20.0f, 20.0f, 20.0f, 20.0f }, 5, "ITM_051");
            Add("SKL_032", new Text2("Chia sẻ sinh lực", "Share Vitality"), new Text2("Hồi nhanh một đồng đội, không tự hồi.", "Quickly heals one ally; cannot heal the caster."), "active", "heal_max_hp_pct", new[] { 9.0f, 9.9f, 10.8f, 11.7f, 12.6f }, new[] { 15.0f, 15.0f, 15.0f, 15.0f, 15.0f }, 5, "ITM_052");
            Add("SKL_033", new Text2("Bàn tay lành", "Healing Touch"), new Text2("Ưu tiên lượng HP đã mất tuyệt đối cao nhất.", "Prioritizes the ally missing the greatest absolute amount of HP."), "active", "heal_max_hp_pct", new[] { 15.0f, 16.5f, 18.0f, 19.5f, 21.0f }, new[] { 25.0f, 25.0f, 25.0f, 25.0f, 25.0f }, 5, "ITM_053");
            Add("SKL_034", new Text2("Tịnh dưỡng", "Restoration"), new Text2("Chia hồi phục cho hai đồng đội tuyến đầu.", "Divides healing between two frontline allies."), "active", "heal_max_hp_pct", new[] { 7.5f, 8.25f, 9.0f, 9.75f, 10.5f }, new[] { 25.0f, 25.0f, 25.0f, 25.0f, 25.0f }, 5, "ITM_054");
            Add("SKL_035", new Text2("Bước vững", "Steady Stance"), new Text2("Tăng DEF khi còn trên 50% HP; tắt dưới ngưỡng.", "Increases DEF above 50% HP; inactive below the threshold."), "passive", "defense_pct", new[] { 8.0f, 8.8f, 9.6f, 10.4f, 11.2f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_055");
            Add("SKL_036", new Text2("Bản năng né", "Evasive Instinct"), new Text2("Thêm xác suất né đòn trực tiếp; không né DoT.", "Adds a chance to evade direct hits; does not evade damage over time."), "passive", "dodge_pct", new[] { 6.0f, 6.6f, 7.2f, 7.8f, 8.4f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_056");
            Add("SKL_037", new Text2("Tập trung", "Focus"), new Text2("Giảm xác suất đánh trượt; không vượt 100% trúng.", "Reduces miss chance; hit chance cannot exceed 100%."), "passive", "accuracy_pct", new[] { 6.0f, 6.6f, 7.2f, 7.8f, 8.4f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_057");
            Add("SKL_038", new Text2("Móng sắc", "Keen Claws"), new Text2("Tăng ATK trong trận, không tăng sản lượng.", "Increases ATK during battle; does not increase production."), "passive", "attack_pct", new[] { 6.0f, 6.6f, 7.2f, 7.8f, 8.4f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_058");
            Add("SKL_039", new Text2("Nhịp nhanh", "Quickened Rhythm"), new Text2("Giảm chu kỳ đòn thường; không giảm hồi chiêu kỹ năng.", "Shortens the basic attack interval; does not reduce skill cooldowns."), "passive", "attack_speed_pct", new[] { 6.0f, 6.6f, 7.2f, 7.8f, 8.4f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_059");
            Add("SKL_040", new Text2("Kiên cường", "Resolve"), new Text2("Tăng HP tối đa tại lúc snapshot trận.", "Increases maximum HP when the battle snapshot is created."), "passive", "hp_pct", new[] { 6.0f, 6.6f, 7.2f, 7.8f, 8.4f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_060");
            Add("SKL_041", new Text2("Hộ thân", "Self Ward"), new Text2("Tăng DEF khi HP còn 50% trở xuống.", "Increases DEF at 50% HP or below."), "passive", "defense_pct", new[] { 8.0f, 8.8f, 9.6f, 10.4f, 11.2f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_061");
            Add("SKL_042", new Text2("Bền bỉ", "Endurance"), new Text2("HP tối đa +4%; bổ trợ hồi HP ngoài trận +10%, không hồi sinh.", "Maximum HP +4%; out-of-battle HP recovery support +10%. Cannot revive."), "passive", "hp_pct", new[] { 4.0f, 4.4f, 4.8f, 5.2f, 5.6f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_062");
            Add("SKL_047", new Text2("Thợ khéo", "Skilled Artisan"), new Text2("Tăng hỗ trợ nâng cấp công trình, không tác dụng khi xây mới.", "Increases building upgrade support; does not apply to new construction."), "passive", "build_bonus_pct", new[] { 8.0f, 8.8f, 9.6f, 10.4f, 11.2f }, new[] { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f }, 5, "ITM_067");
            Add("SKL_051", new Text2("Gầm cảnh cáo", "Warning Roar"), new Text2("Làm chậm hai kẻ trước mặt.", "Slows two enemies in front of the caster."), "active", "slow_duration", new[] { 1.5f, 1.65f, 1.8f, 1.95f, 2.1f }, new[] { 15.0f, 15.0f, 15.0f, 15.0f, 15.0f }, 5, "ITM_071");
            Add("SKL_052", new Text2("Đẩy lui", "Repulse"), new Text2("Cản kẻ sát bên; chỉ giảm tốc, không đẩy vị trí.", "Hinders an adjacent enemy; slows movement without displacement."), "active", "slow_duration", new[] { 2.0f, 2.2f, 2.4f, 2.6f, 2.8f }, new[] { 10.0f, 10.0f, 10.0f, 10.0f, 10.0f }, 5, "ITM_072");
            Add("SKL_053", new Text2("Cản bước", "Hamstring"), new Text2("Ưu tiên kẻ di chuyển nhanh nhất.", "Prioritizes the fastest-moving enemy."), "active", "slow_duration", new[] { 2.4f, 2.64f, 2.88f, 3.0f, 3.0f }, new[] { 12.0f, 12.0f, 12.0f, 12.0f, 12.0f }, 5, "ITM_073");
            Add("SKL_054", new Text2("Gây nhiễu", "Disruption"), new Text2("Giảm tốc di chuyển đối thủ tấn công mạnh nhất.", "Reduces the movement speed of the enemy with the highest ATK."), "active", "slow_duration", new[] { 3.0f, 3.0f, 3.0f, 3.0f, 3.0f }, new[] { 15.0f, 15.0f, 15.0f, 15.0f, 15.0f }, 5, "ITM_074");
            Add("SKL_055", new Text2("Dồn ép", "Pressure Field"), new Text2("Làm chậm vùng tại mục tiêu, không gây stun.", "Slows enemies in an area around the target; does not stun."), "active", "slow_duration", new[] { 1.6f, 1.76f, 1.92f, 2.08f, 2.24f }, new[] { 24.0f, 24.0f, 24.0f, 24.0f, 24.0f }, 5, "ITM_075");
            Add("SKL_056", new Text2("Mất nhịp", "Offbeat"), new Text2("Giảm tốc ngắn, hồi nhanh, ưu tiên kẻ xa.", "A brief slow with a fast cooldown; prioritizes distant enemies."), "active", "slow_duration", new[] { 1.6f, 1.76f, 1.92f, 2.08f, 2.24f }, new[] { 8.0f, 8.0f, 8.0f, 8.0f, 8.0f }, 5, "ITM_076");
            Add("SKL_057", new Text2("Hỗ trợ tiến công", "War Cry"), new Text2("Tăng ATK cho đồng đội gây sát thương chính.", "Increases the ATK of the primary damage-dealing ally."), "active", "atk_buff_pct", new[] { 10.0f, 11.0f, 12.0f, 13.0f, 14.0f }, new[] { 18.0f, 18.0f, 18.0f, 18.0f, 18.0f }, 5, "ITM_077");
            Add("SKL_058", new Text2("Thủ thế tập thể", "Shared Guard"), new Text2("Tăng DEF nhóm gần.", "Increases DEF for nearby allies."), "active", "def_buff_pct", new[] { 6.0f, 6.6f, 7.2f, 7.8f, 8.4f }, new[] { 30.0f, 30.0f, 30.0f, 30.0f, 30.0f }, 5, "ITM_078");
            Add("SKL_059", new Text2("Khích lệ", "Inspire"), new Text2("Tăng ATK hai đồng đội tuyến đầu.", "Increases the ATK of two frontline allies."), "active", "atk_buff_pct", new[] { 7.0f, 7.7f, 8.4f, 9.1f, 9.8f }, new[] { 25.0f, 25.0f, 25.0f, 25.0f, 25.0f }, 5, "ITM_079");
            Add("SKL_060", new Text2("Hợp lực", "United Defense"), new Text2("Tăng DEF khi đồng đội bị đe dọa.", "Increases DEF when allies are threatened."), "active", "def_buff_pct", new[] { 12.0f, 13.2f, 14.4f, 15.6f, 16.8f }, new[] { 22.0f, 22.0f, 22.0f, 22.0f, 22.0f }, 5, "ITM_080");
        }
    }
}
