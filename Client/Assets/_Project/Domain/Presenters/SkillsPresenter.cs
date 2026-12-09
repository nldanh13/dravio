using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    /// <summary>
    /// Kỹ năng của một rồng (S34, H04 §5, D10-Detail). Học tức thời 100% và không tự trang bị; đổi ô miễn phí, gửi cả danh sách ô mới;
    /// nâng cấp tốn sách cố định. Không gợi ý, không tự trang bị, không preset (D10.29–30).
    /// </summary>
    public static class SkillsPresenter
    {
        public const string LearnEndpoint = "UI_skills_learn";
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

        static bool IsWork(SkillDef d) => d.Effect == "build_bonus_pct" || d.Effect == "production_bonus_pct";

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

        public static SkillsScreenVM Screen(IslandState s, string dragonId, string selectedSkillId, Lang lang, P1Rules rules)
        {
            var d = s.Dragon(dragonId);
            if (d == null) return null;
            var cat = rules.Skills;
            int open = SkillCatalog.SlotsAt(d.Level);
            long books = Books(s);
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
                    DescText = def.Description.Get(lang),
                };
                opt.Learn = DragonPresenter.WriteAction(s, lang, "skills.learn.confirm", LearnEndpoint,
                    known ? Loc.Get("ui.skills.already", lang) : Loc.Get("ui.skills.learn", lang), "skill:" + d.Id,
                    known ? "error.ALREADY_LEARNED" : d.Skills.Count >= SkillCatalog.LearnedMax ? "error.SKILL_CAP" : null);
                opt.Learn.TargetId = d.Id;
                opt.Learn.Payload = "dragon_id=" + d.Id + "&skill_id=" + def.Id + "&scroll_id=" + kv.Key;
                vm.LearnOptions.Add(opt);
            }
            vm.LearnOptions.Sort((a, b) => string.CompareOrdinal(a.ItemId, b.ItemId));
            bool anyLearnable = vm.LearnOptions.Exists(o => o.Learn.Enabled);
            vm.LearnSlot = new ActionVM
            {
                UxId = "skills.learn_slot", LabelText = Loc.Get("ui.skills.learn", lang),
                Enabled = d.Skills.Count < SkillCatalog.LearnedMax && anyLearnable,
                DisabledReasonText = d.Skills.Count >= SkillCatalog.LearnedMax ? Loc.Get("ui.skills.learn_full", lang)
                    : anyLearnable ? null : Loc.Get("ui.skills.no_scroll", lang),
            };

            if (selected == null) return vm;
            var sd = cat.Get(selected.Id);
            vm.Detail = Detail(selected, sd, books, lang);

            // Trang bị/Tháo: gửi cả danh sách ô mới (S34 §5).
            var ids = SlotIds(d);
            bool equipped = selected.Slot > 0 && selected.Slot <= ids.Length;
            if (equipped) ids[selected.Slot - 1] = null;
            else
            {
                int free = Array.IndexOf(ids, null);
                if (free >= 0) ids[free] = selected.Id;
            }
            bool full = !equipped && Array.IndexOf(SlotIds(d), null) < 0;
            vm.Equip = DragonPresenter.WriteAction(s, lang, "skills.equip", EquipEndpoint,
                Loc.Get(equipped ? "ui.skills.unequip" : "ui.skills.equip", lang), "skill:" + d.Id, full ? "ui.skills.slots_full" : null);
            vm.Equip.TargetId = d.Id;
            vm.Equip.Payload = EquipPayload(d, ids);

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
                    "skill:" + d.Id, null);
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
            vm.DescText = d.Description.Get(lang);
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
