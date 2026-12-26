using System;
using System.Globalization;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Trang bị của một rồng (S35, H04 §6, D05-Detail §9). Ba ô mở theo cấp; một món chỉ ở một rồng; 3 bộ mỗi rồng.
    /// Cường hóa +0 → +10, trượt không mất cấp, bảo hộ tuyến tính tới 100%. Khảm ngọc và nâng độ hiếm (P2) nằm ở <see cref="Forge"/>; phân rã
    /// (thiếu <c>UI_gear_salvage</c>) không hiện.
    /// </summary>
    public static class GearPresenter
    {
        public const string EquipEndpoint = "UI_gear_view_equip";
        public const string UnequipEndpoint = "UI_gear_view_unequip";
        public const string EnhancePreviewEndpoint = "UI_gear_view_enhance_preview";
        public const string EnhanceEndpoint = "UI_gear_view_enhance";
        public const string PresetEndpoint = "UI_gear_view_preset_apply";
        /// <summary>Xem trước cường hóa đang tính ở client (chưa gọi enhance_preview): máy chủ giả nhận mã này.</summary>
        public const string LocalPreviewId = "local";

        static string Num(double v, Lang lang)
        {
            string t = v.ToString("0.##", CultureInfo.InvariantCulture);
            return lang == Lang.Vi ? t.Replace('.', ',') : t;
        }

        public static string StatName(string stat, Lang lang) => stat switch
        {
            "atk" => Loc.Get("ui.stat.atk", lang),
            "def" => Loc.Get("ui.stat.def", lang),
            "hp" => Loc.Get("ui.stat.hp", lang),
            "speed" => Loc.Get("ui.stat.spd", lang),
            _ => Loc.Get("ui.gear.stat." + stat, lang),
        };

        public static string StatText(GearDef d, int level, Lang lang) =>
            StatName(d.Stat, lang) + " +" + Num(GearCatalog.Value(d, level), lang) + (d.Percent ? "%" : "");

        public static GearState Worn(IslandState s, string dragonId, string slot, GearCatalog cat) =>
            s.Gear.Find(g => g.DragonId == dragonId && cat.Get(g.DefId)?.Slot == slot);

        static string FamilyOf(DragonState d) => SpeciesCatalog.P1.Get(d.SpeciesId)?.FamilyId;

        /// <summary>Lý do không mặc được (khóa ô kể trước), null khi được.</summary>
        public static string EquipBlock(DragonState d, GearDef def, Lang lang)
        {
            int si = GearCatalog.SlotIndex(def.Slot);
            if (d.Level < GearCatalog.SlotUnlockLevel[si])
                return Loc.Format("ui.gear.slot_locked", lang, ("n", GearCatalog.SlotUnlockLevel[si].ToString()));
            if (d.Level < def.MinLevel) return Loc.Format("ui.gear.need_level", lang, ("n", def.MinLevel.ToString()));
            if (Array.IndexOf(def.Families, FamilyOf(d)) < 0) return Loc.Get("error.GEAR_INCOMPATIBLE", lang);
            return null;
        }

        public static long GoldCost(int target) => (long)Math.Round(GearCatalog.GoldBase[target - 1] * GearCatalog.EraMultiplier[0]);

        /// <summary>Danh sách gear_ids của bộ để gửi preset_apply: ô khóa, món mất, món ở rồng khác → rỗng (không lỗi).</summary>
        public static string[] PresetIds(IslandState s, DragonState d, int index)
        {
            var ids = new string[GearCatalog.Slots.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                var g = s.GearById(d.GearPresets[index][i]);
                if (g == null || d.Level < GearCatalog.SlotUnlockLevel[i]) continue;
                if (g.DragonId != null && g.DragonId != d.Id) continue;
                ids[i] = g.Id;
            }
            return ids;
        }

        static long StatOf(CombatStats st, string stat) => stat switch
        {
            "atk" => st.Atk, "def" => st.Def, "hp" => st.Hp, "speed" => st.Spd, _ => -1,
        };

        public static GearScreenVM Screen(IslandState s, string dragonId, int slotIndex, string selectedGearId, Lang lang, P1Rules rules)
        {
            var d = s.Dragon(dragonId);
            if (d == null) return null;
            var cat = rules.Gear;
            string pending = "gear:" + d.Id;
            var vm = new GearScreenVM
            {
                TitleText = Loc.Format("ui.gear.title", lang, ("name", DragonPresenter.DisplayName(d, lang))),
                ActivePreset = d.ActivePreset,
            };

            for (int i = 0; i < GearCatalog.PresetsPerDragon; i++)
            {
                var a = DragonPresenter.WriteAction(s, lang, "gear.preset." + (i + 1), PresetEndpoint,
                    Loc.Format("ui.gear.preset", lang, ("n", (i + 1).ToString())), pending, null);
                a.TargetId = d.Id;
                a.Payload = "dragon_id=" + d.Id + "&preset_index=" + i + "&gear_ids=" + string.Join(",", Array.ConvertAll(PresetIds(s, d, i), x => x ?? ""));
                vm.Presets.Add(a);
            }

            // Ô đang chọn: mặc định ô mở đầu tiên.
            if (slotIndex < 0 || slotIndex >= GearCatalog.Slots.Length) slotIndex = 0;
            vm.SelectedSlot = slotIndex;
            string slot = GearCatalog.Slots[slotIndex];
            for (int i = 0; i < GearCatalog.Slots.Length; i++)
            {
                var x = new GearSlotVM
                {
                    Index = i, Slot = GearCatalog.Slots[i], LabelText = Loc.Get("ui.gear.slot." + GearCatalog.Slots[i], lang),
                    Locked = d.Level < GearCatalog.SlotUnlockLevel[i], Selected = i == slotIndex,
                };
                if (x.Locked) x.LockText = Loc.Format("ui.gear.slot_locked", lang, ("n", GearCatalog.SlotUnlockLevel[i].ToString()));
                var g = Worn(s, d.Id, x.Slot, cat);
                var def = cat.Get(g?.DefId);
                if (def != null)
                {
                    x.GearId = g.Id;
                    x.NameText = def.Name.Get(lang);
                    x.RarityId = def.Rarity;
                    x.LevelText = "+" + g.Enhance;
                    x.StatText = StatText(def, g.Enhance, lang);
                }
                else if (!x.Locked) x.NameText = Loc.Get("ui.gear.empty_slot", lang);
                vm.Slots.Add(x);
            }

            vm.ListTitleText = Loc.Format("ui.gear.list_title", lang, ("slot", vm.Slots[slotIndex].LabelText));
            var worn = Worn(s, d.Id, slot, cat);
            foreach (var g in s.Gear)
            {
                var def = cat.Get(g.DefId);
                if (def == null || def.Slot != slot) continue;
                var other = g.DragonId != null && g.DragonId != d.Id ? s.Dragon(g.DragonId) : null;
                vm.Items.Add(new GearItemVM
                {
                    GearId = g.Id, NameText = def.Name.Get(lang), RarityId = def.Rarity, RarityText = Loc.Get("rarity." + def.Rarity, lang),
                    LevelText = "+" + g.Enhance, StatText = StatText(def, g.Enhance, lang), OnThis = g.DragonId == d.Id,
                    WornText = g.DragonId == d.Id ? Loc.Get("ui.gear.worn_here", lang)
                        : other != null ? Loc.Format("ui.gear.worn_by", lang, ("name", DragonPresenter.DisplayName(other, lang))) : null,
                });
            }
            // L: sắp theo chỉ số giảm dần, món đang mặc lên đầu.
            vm.Items.Sort((a, b) =>
            {
                if (a.OnThis != b.OnThis) return a.OnThis ? -1 : 1;
                var ga = s.GearById(a.GearId); var gb = s.GearById(b.GearId);
                int c = GearCatalog.Value(cat.Get(gb.DefId), gb.Enhance).CompareTo(GearCatalog.Value(cat.Get(ga.DefId), ga.Enhance));
                return c != 0 ? c : string.CompareOrdinal(a.GearId, b.GearId);
            });
            vm.Empty = s.Gear.Count == 0;
            if (vm.Empty)
            {
                vm.ListEmptyText = Loc.Get("ui.gear.empty", lang);
                vm.GoPve = new ActionVM { UxId = "gear.go_pve", LabelText = Loc.Get("ui.gear.go_pve", lang), Target = "pve" };
            }
            else if (vm.Items.Count == 0) vm.ListEmptyText = Loc.Get("ui.gear.empty_list", lang);

            var selected = s.GearById(selectedGearId);
            if (selected == null || cat.Get(selected.DefId)?.Slot != slot) selected = worn ?? (vm.Items.Count > 0 ? s.GearById(vm.Items[0].GearId) : null);
            vm.SelectedGearId = selected?.Id;
            foreach (var x in vm.Items) x.Selected = x.GearId == vm.SelectedGearId;

            // Thẻ so sánh: đang mặc vs món chọn + dòng thay đổi lên rồng.
            var wornDef = cat.Get(worn?.DefId);
            vm.Current = Column(Loc.Get("ui.gear.col.worn", lang), worn, wornDef, lang);
            var selDef = cat.Get(selected?.DefId);
            if (selected != null)
            {
                vm.Chosen = Column(Loc.Get("ui.gear.col.chosen", lang), selected, selDef, lang);
                double before = wornDef != null ? GearCatalog.Value(wornDef, worn.Enhance) : 0;
                double after = GearCatalog.Value(selDef, selected.Enhance);
                if (selected == worn) after = before;
                vm.DeltaSign = after > before ? 1 : after < before ? -1 : 0;
                string arrow = vm.DeltaSign > 0 ? " ▲" : vm.DeltaSign < 0 ? " ▼" : "";
                long baseStat = d.Stats != null ? StatOf(d.Stats, selDef.Stat) : -1;
                vm.DeltaText = baseStat >= 0
                    ? Loc.Format("ui.gear.delta", lang, ("stat", StatName(selDef.Stat, lang)),
                        ("a", Fmt.Number(baseStat, NumberStyle.Full, lang)),
                        ("b", Fmt.Number(baseStat + (long)Math.Floor(after) - (long)Math.Floor(before), NumberStyle.Full, lang))) + arrow
                    : Loc.Format("ui.gear.delta", lang, ("stat", StatName(selDef.Stat, lang)),
                        ("a", "+" + Num(before, lang) + (selDef.Percent ? "%" : "")),
                        ("b", "+" + Num(after, lang) + (selDef.Percent ? "%" : ""))) + arrow;
            }

            // Nút chính Mặc/Tháo.
            bool slotLocked = vm.Slots[slotIndex].Locked;
            if (selected != null && selected == worn)
            {
                vm.Primary = DragonPresenter.WriteAction(s, lang, "gear.unequip", UnequipEndpoint, Loc.Get("ui.gear.unequip", lang), pending, null);
                vm.Primary.TargetId = d.Id;
                vm.Primary.Payload = "dragon_id=" + d.Id + "&slot=" + slot;
            }
            else
            {
                string block = slotLocked ? vm.Slots[slotIndex].LockText
                    : selected == null ? Loc.Get("ui.gear.pick", lang)
                    : d.Evolving ? Loc.Get("error.BUSY", lang)
                    : EquipBlock(d, selDef, lang);
                vm.Primary = DragonPresenter.WriteAction(s, lang, "gear.equip", EquipEndpoint, Loc.Get("ui.gear.equip", lang), pending, null);
                if (block != null && vm.Primary.Enabled)
                {
                    vm.Primary.Enabled = false;
                    vm.Primary.DisabledReasonText = block;
                }
                vm.Primary.TargetId = d.Id;
                if (selected != null)
                {
                    vm.Primary.Payload = "dragon_id=" + d.Id + "&gear_id=" + selected.Id + "&slot=" + slot;
                    var other = selected.DragonId != null && selected.DragonId != d.Id ? s.Dragon(selected.DragonId) : null;
                    if (other != null)
                        vm.MoveConfirmText = Loc.Format("ui.gear.move_confirm", lang, ("from", DragonPresenter.DisplayName(other, lang)),
                            ("to", DragonPresenter.DisplayName(d, lang)));
                }
            }

            // Cường hóa: mở hộp W32.
            if (selected != null)
            {
                bool max = selected.Enhance >= GearCatalog.MaxEnhance;
                vm.Enhance = new ActionVM
                {
                    UxId = "gear.enhance", LabelText = Loc.Get(max ? "ui.gear.enh_max" : "ui.gear.enhance", lang), Enabled = !max,
                    DisabledReasonText = max ? Loc.Get("ui.gear.enh_max", lang) : null,
                };
                if (!max) vm.EnhanceDialog = EnhanceDialog(s, selected, selDef, lang);
            }
            return vm;
        }

        static GearColumnVM Column(string head, GearState g, GearDef def, Lang lang)
        {
            var c = new GearColumnVM { HeadText = head };
            if (g == null || def == null)
            {
                c.EmptyText = Loc.Get("ui.gear.empty_slot", lang);
                return c;
            }
            c.NameText = def.Name.Get(lang) + " +" + g.Enhance;
            c.RarityText = Loc.Get("rarity." + def.Rarity, lang);
            c.StatText = StatText(def, g.Enhance, lang);
            return c;
        }

        /// <summary>Hộp cường hóa (S35 §5): cấp → cấp kế, giá, số dư sau, tỷ lệ, bảo hộ.</summary>
        public static GearEnhanceVM EnhanceDialog(IslandState s, GearState g, GearDef def, Lang lang)
        {
            int target = g.Enhance + 1;
            long gold = GoldCost(target);
            int stones = GearCatalog.Stones[target - 1];
            long haveStones = s.Inventory.TryGetValue(GearCatalog.StoneItem, out var n) ? n : 0;
            int chance = GearCatalog.Chance(target, g.Fails);
            var vm = new GearEnhanceVM
            {
                TitleText = Loc.Format("ui.gear.enh_title", lang, ("name", def.Name.Get(lang)), ("a", g.Enhance.ToString()), ("b", target.ToString())),
                BeforeText = StatText(def, g.Enhance, lang),
                AfterText = StatText(def, target, lang),
                GoldText = Fmt.Number(gold, NumberStyle.Full, lang) + " " + Loc.Get("res.gold", lang),
                StoneText = stones + " " + Loc.Get("ui.gear.stone", lang),
                BalanceText = Loc.Format("ui.gear.enh_after", lang,
                    ("gold", Fmt.Number(Math.Max(0, s.Balance("gold") - gold), NumberStyle.Full, lang)),
                    ("stones", Math.Max(0, haveStones - stones).ToString())),
                ChanceText = Loc.Format("ui.gear.enh_chance", lang, ("p", chance.ToString())),
            };
            int m = GearCatalog.PityFailMax[target - 1];
            if (chance < 100)
                vm.PityText = Loc.Format("ui.gear.enh_pity", lang, ("k", g.Fails.ToString()), ("m", (m - g.Fails).ToString()));
            string block = s.Balance("gold") < gold ? "error.INSUFFICIENT" : haveStones < stones ? "error.ITEM_MISSING" : null;
            vm.Confirm = DragonPresenter.WriteAction(s, lang, "gear.enh.confirm", EnhanceEndpoint, Loc.Get("ui.gear.enhance", lang), "gear_enh:" + g.Id, block);
            vm.Confirm.TargetId = g.Id;
            vm.Confirm.Payload = "gear_id=" + g.Id + "&target_level=" + target + "&preview_id=" + LocalPreviewId;
            return vm;
        }
    }
}
