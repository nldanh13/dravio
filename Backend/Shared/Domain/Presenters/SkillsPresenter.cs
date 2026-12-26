using System;
using System.Collections.Generic;
using System.Globalization;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Kỹ năng của một rồng (S34, H04 §5, D10-Detail). Học tức thời 100% và không tự trang bị; đổi ô miễn phí, gửi cả danh sách ô mới;
    /// nâng cấp tốn sách cố định. Không gợi ý, không tự trang bị; hai bộ lưu sẵn nằm ở SkillTemplates (D10.29–30).
    /// </summary>
    public static class SkillsPresenter
    {
        public const string LearnEndpoint = "UI_skills_learn";
        public const string TeachEndpoint = "UI_skills_teach";
        public const string EquipEndpoint = "UI_skills_equip";
        public const string UpgradeEndpoint = "UI_skills_upgrade";

        static string Num(float v, Lang lang)
        {
            string t = v.ToString("0.##", CultureInfo.InvariantCulture);
            return lang == Lang.Vi ? t.Replace('.', ',') : t;
        }

        public static string Effect(SkillDef d, int level, Lang lang) =>
            Loc.Format("ui.skills.fx." + d.Effect, lang, ("v", Num(d.Values[Math.Min(level, d.Values.Length) - 1], lang)));

        static string Cooldown(SkillDef d, int level, Lang lang)
        {
            float cd = d.Cooldowns[Math.Min(level, d.Cooldowns.Length) - 1];
            return cd > 0 ? Loc.Format("ui.skills.cooldown", lang, ("v", Num(cd, lang))) : null;
        }

        internal static bool IsWork(SkillDef d) => d.Effect is "build_bonus_pct" or "production_bonus_pct" or "cargo_bonus_pct" or "gather_speed_pct" or "travel_speed_pct";

        /// <summary>
        /// Kỹ năng P1 học được nhưng bản này chưa áp hiệu ứng: làm chậm (trận chưa có di chuyển), chính xác (chưa kẻ địch nào né). Phải nói rõ trước khi người chơi tốn cuộn hay sách.
        /// </summary>
        public static bool NotApplied(SkillDef d) => d.Effect == "slow_duration" || d.Effect == "accuracy_pct";

        /// <summary>Không có tác dụng trong trận: chưa áp dụng, hoặc là kỹ năng công việc.</summary>
        internal static bool NoCombat(SkillDef d) => IsWork(d) || NotApplied(d);

        static string Describe(SkillDef d, Lang lang) => NotApplied(d)
            ? d.Description.Get(lang) + " " + Loc.Get("ui.skills.not_applied", lang)
            : d.Description.Get(lang);

        public static long Books(IslandState s) => s.Inventory.TryGetValue(SkillCatalog.BookItem, out var n) ? n : 0;

        /// <summary>Danh sách ô mới (id hoặc rỗng) theo số ô đã mở, để gửi <c>skill_ids</c>.</summary>
        public static string[] SlotIds(DragonState d)
        {
            var ids = new string[SkillCatalog.SlotsAt(d.Level)];
            foreach (var k in d.Skills) if (k.Slot >= 1 && k.Slot <= ids.Length) ids[k.Slot - 1] = k.Id;
            return ids;
        }

        public static string EquipPayload(DragonState d, string[] ids) =>
            "dragon_id=" + d.Id + "&skill_ids=" + string.Join(",", Array.ConvertAll(ids, x => x ?? ""));

        // D10.27 allows changing equipment during work on the island.
        // Reading a scroll requires the dragon to be idle as well.
        internal static bool Busy(DragonState d, long now, bool learning)
        {
            if (d.Evolving) return true;
            var task = d.Task;
            if (task == null || task.EndAt > 0 && task.EndAt <= now) return false;
            return learning || task.Kind == "battle" || task.Kind == "battle_reserved" ||
                DragonPresenter.Reserved(d) || task.Kind == "away_mission";
        }

        static string Block(IslandState s, DragonState d, long now, bool learning = false)
        {
            if (Busy(d, now, learning)) return "error.BUSY";
            if (s.Pending.Count != 0 && !s.Pending.Contains("skill:" + d.Id)) return "ui.toast.wait_previous";
            return null;
        }

        // A destination is one-based. Moving an equipped skill swaps slots;
        // replacing a skill leaves the displaced one learned, never discarded.
        public static string[] ProposedSlots(DragonState d, string skillId, int destination = 0)
        {
            var skill = d?.Skills.Find(k => k.Id == skillId);
            if (skill == null) return null;
            var ids = SlotIds(d);
            if (destination == 0)
            {
                if (skill.Slot > 0 && skill.Slot <= ids.Length)
                {
                    ids[skill.Slot - 1] = null;
                    return ids;
                }
                destination = Array.IndexOf(ids, null) + 1;
            }
            if (skill.Slot == destination || destination < 1 || destination > ids.Length) return null;
            if (skill.Slot > 0 && skill.Slot <= ids.Length) ids[skill.Slot - 1] = ids[destination - 1];
            ids[destination - 1] = skillId;
            return ids;
        }

        public static ActionVM Move(IslandState s, string dragonId, string skillId, int destination, Lang lang, long now)
        {
            var dragon = s.Dragon(dragonId);
            if (destination <= 0) return null;
            var slots = ProposedSlots(dragon, skillId, destination);
            if (slots == null) return null;
            var move = DragonPresenter.WriteAction(s, lang, "skills.move:" + destination, EquipEndpoint,
                Loc.Format("ui.skills.slot_number", lang, ("n", destination.ToString())),
                "skill:" + dragonId, Block(s, dragon, now));
            move.TargetId = dragonId;
            move.Payload = EquipPayload(dragon, slots);
            return move;
        }

        // Bind a dialog to the displayed dragon, available scrolls, prices and
        // loadout. Unrelated production ticks need not invalidate this review.
        public static bool Current(IslandState s, long epoch, SkillsScreenVM shown, ActionVM action,
            Lang lang, P1Rules rules, long now, int destination = 0)
        {
            if (s.SessionEpoch != epoch || shown == null || action == null || !action.Enabled ||
                action.Pending || SystemPresenter.MutationBlock(s, action.PendingKey) != null) return false;
            var id = action.TargetId;
            var fresh = Screen(s, id, shown.Detail?.SkillId, lang, rules, now);
            if (fresh == null || fresh.TitleText != shown.TitleText || fresh.BooksText != shown.BooksText ||
                fresh.Detail?.SkillId != shown.Detail?.SkillId || fresh.Known.Count != shown.Known.Count) return false;
            for (int i = 0; i < shown.Known.Count; ++i)
                if (fresh.Known[i].SkillId != shown.Known[i].SkillId ||
                    fresh.Known[i].LevelText != shown.Known[i].LevelText) return false;
            for (int i = 0; i < shown.Slots.Count; ++i)
                if (fresh.Slots[i].SkillId != shown.Slots[i].SkillId ||
                    fresh.Slots[i].Locked != shown.Slots[i].Locked) return false;
            ActionVM expected;
            if (action.Endpoint == LearnEndpoint)
            {
                var item = shown.LearnOptions.Find(x => x.Learn == action);
                if (item == null) return false;
                var scroll = fresh.LearnOptions.Find(x => x.ItemId == item.ItemId);
                if (scroll == null || scroll.QtyText != item.QtyText) return false;
                expected = scroll.Learn;
            }
            else if (action.Endpoint == EquipEndpoint)
                expected = destination == 0 ? fresh.Equip : Move(s, id, shown.Detail?.SkillId, destination, lang, now);
            else if (action.Endpoint == UpgradeEndpoint) expected = fresh.Upgrade;
            else return false;
            return expected != null && expected.Enabled && !expected.Pending &&
                expected.Payload == action.Payload && expected.PendingKey == action.PendingKey;
        }

        public static SkillsScreenVM Screen(IslandState s, string dragonId, string selectedSkillId, Lang lang, P1Rules rules, long now = 0)
        {
            var d = s.Dragon(dragonId);
            if (d == null) return null;
            var cat = rules.Skills;
            int open = SkillCatalog.SlotsAt(d.Level);
            long books = Books(s);
            string blocked = Block(s, d, now);
            string learnBlock = Block(s, d, now, true);
            var vm = new SkillsScreenVM
            {
                TitleText = Loc.Format("ui.skills.title", lang, ("name", DragonPresenter.DisplayName(d, lang))),
                BooksText = Loc.Format("ui.skills.books", lang, ("n", books.ToString())),
                KnownText = Loc.Format("ui.skills.known", lang, ("n", d.Skills.Count.ToString())),
            };
            var selected = d.Skills.Find(k => k.Id == selectedSkillId) ?? (d.Skills.Count > 0 ? d.Skills[0] : null);

            for (int i = 1; i <= SkillCatalog.SlotMax; i++)
            {
                var slot = new SkillSlotVM { Index = i, Locked = i > open };
                if (slot.Locked) slot.LockText = Loc.Format("ui.skills.slot_locked", lang, ("n", SkillCatalog.UnlockLevel(i).ToString()));
                var k = d.Skills.Find(x => x.Slot == i);
                if (k != null && !slot.Locked)
                {
                    var def = cat.Get(k.Id);
                    slot.SkillId = k.Id;
                    slot.Work = def != null && IsWork(def);
                    slot.NameText = def?.Name.Get(lang) ?? k.Id;
                    slot.LevelText = Loc.Format("ui.hud.level", lang, ("n", k.Level.ToString()));
                    slot.Selected = k == selected;
                }
                else if (!slot.Locked) slot.NameText = Loc.Get("ui.skills.slot_empty", lang);
                vm.Slots.Add(slot);
            }
            foreach (var k in d.Skills)
            {
                var def = cat.Get(k.Id);
                vm.Known.Add(new SkillCardVM
                {
                    SkillId = k.Id,
                    NameText = def?.Name.Get(lang) ?? k.Id,
                    LevelText = Loc.Format("ui.hud.level", lang, ("n", k.Level.ToString())),
                    KindText = def != null ? Loc.Get("ui.skills.kind." + def.Kind, lang) : null,
                    Equipped = k.Slot > 0,
                    Selected = k == selected,
                });
            }

            // Ô "Học": khóa khi đủ 8 hoặc không có cuộn nào học được.
            foreach (var kv in s.Inventory)
            {
                var def = cat.ByScroll(kv.Key);
                if (def == null || kv.Value <= 0) continue;
                bool known = d.Skills.Exists(x => x.Id == def.Id);
                var opt = new LearnOptionVM
                {
                    ItemId = kv.Key,
                    NameText = def.Name.Get(lang),
                    QtyText = Fmt.Number(kv.Value, NumberStyle.Quantity, lang),
                    DescText = Describe(def, lang),
                };
                opt.Learn = DragonPresenter.WriteAction(s, lang, "skills.learn.confirm:" + kv.Key, LearnEndpoint,
                    known ? Loc.Get("ui.skills.already", lang) : Loc.Get("ui.skills.learn", lang), "skill:" + d.Id,
                    known ? "error.ALREADY_LEARNED" : d.Skills.Count >= SkillCatalog.LearnedMax ? "error.SKILL_CAP" : learnBlock);
                opt.Learn.TargetId = d.Id;
                opt.Learn.Payload = "dragon_id=" + d.Id + "&skill_id=" + def.Id + "&scroll_id=" + kv.Key;
                vm.LearnOptions.Add(opt);
            }
            vm.LearnOptions.Sort((a, b) => string.CompareOrdinal(a.ItemId, b.ItemId));
            string learnReason = d.Skills.Count >= SkillCatalog.LearnedMax ? "ui.skills.learn_full" :
                learnBlock ?? (vm.LearnOptions.Count == 0 ? "ui.skills.no_scroll" :
                vm.LearnOptions.Exists(o => o.Learn.Enabled) ? null : "ui.skills.already");
            vm.LearnSlot = DragonPresenter.WriteAction(s, lang, "skills.learn_slot", null,
                Loc.Get("ui.skills.learn", lang), "skill:" + d.Id, learnReason);

            if (selected == null) return vm;
            var sd = cat.Get(selected.Id);
            vm.Detail = Detail(selected, sd, books, lang);

            // Trang bị/Tháo: gửi cả danh sách ô mới (S34 §5).
            var ids = ProposedSlots(d, selected.Id);
            bool equipped = selected.Slot > 0 && selected.Slot <= open;
            vm.Equip = DragonPresenter.WriteAction(s, lang, "skills.equip", EquipEndpoint,
                Loc.Get(equipped ? "ui.skills.unequip" : "ui.skills.equip", lang), "skill:" + d.Id,
                blocked ?? (ids == null ? "ui.skills.slots_full" : null));
            vm.Equip.TargetId = d.Id;
            if (ids != null) vm.Equip.Payload = EquipPayload(d, ids);

            int max = sd?.MaxLevel ?? 5;
            if (selected.Level >= max)
            {
                vm.Upgrade = DragonPresenter.WriteAction(s, lang, "skills.upgrade", UpgradeEndpoint, Loc.Get("ui.skills.max", lang), "skill:" + d.Id, "ui.skills.max");
            }
            else
            {
                int need = SkillCatalog.BooksForLevel[selected.Level + 1];
                bool short_ = books < need;
                vm.Upgrade = DragonPresenter.WriteAction(s, lang, "skills.upgrade", UpgradeEndpoint,
                    short_ ? Loc.Format("ui.skills.short", lang, ("n", (need - books).ToString()))
                           : Loc.Format("ui.skills.upgrade", lang, ("n", need.ToString())),
                    "skill:" + d.Id, blocked);
                if (short_ && vm.Upgrade.Enabled)
                {
                    vm.Upgrade.Enabled = false;
                    vm.Upgrade.DisabledReasonText = vm.Upgrade.LabelText;
                }
                vm.Upgrade.TargetId = d.Id;
                vm.Upgrade.Payload = "dragon_id=" + d.Id + "&skill_id=" + selected.Id + "&target_level=" + (selected.Level + 1);
            }
            return vm;
        }

        static SkillDetailVM Detail(DragonSkill k, SkillDef d, long books, Lang lang)
        {
            var vm = new SkillDetailVM { SkillId = k.Id, NameText = d?.Name.Get(lang) ?? k.Id };
            if (d == null) return vm;
            vm.LevelText = Loc.Format("ui.skills.level", lang, ("n", k.Level.ToString()), ("max", d.MaxLevel.ToString()));
            vm.KindText = Loc.Get("ui.skills.kind." + d.Kind, lang);
            vm.ContextText = Loc.Get(IsWork(d) ? "ui.skills.ctx.work" : "ui.skills.ctx.combat", lang);
            vm.DescText = Describe(d, lang);
            vm.EffectNow = Effect(d, k.Level, lang);
            vm.CooldownNow = Cooldown(d, k.Level, lang);
            vm.SourceText = Loc.Get(k.Innate ? "ui.skills.src.innate" : "ui.skills.src.scroll", lang);
            if (k.Level < d.MaxLevel)
            {
                vm.NextLabel = Loc.Format("ui.skills.next", lang, ("n", (k.Level + 1).ToString()));
                vm.EffectNext = Effect(d, k.Level + 1, lang);
                vm.CooldownNext = Cooldown(d, k.Level + 1, lang);
                vm.BooksText = Loc.Format("ui.skills.upgrade_info", lang, ("owned", books.ToString()),
                    ("required", SkillCatalog.BooksForLevel[k.Level + 1].ToString()));
            }
            else vm.NextLabel = Loc.Get("ui.skills.max", lang);
            return vm;
        }
    }
}
