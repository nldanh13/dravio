using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Ấp trứng (S36, H04 §7, UX09 §2) và rồng nở (S39). P1 có đúng 1 ô ấp. Owned + trứng đang ấp đầy thì khóa Ấp;
    /// active đầy không khóa (rồng mới vào khu bảo tồn). Không bán/hủy trứng ở P1.
    /// </summary>
    public static class HatchPresenter
    {
        public const string StartEndpoint = "UI_hatch_start";
        public const string ClaimEndpoint = "UI_hatch_claim";
        public static readonly string[] Sorts = { "newest", "rarity", "time" };

        public static string EggName(string speciesId, Lang lang, SpeciesCatalog cat)
        {
            var sp = cat.Get(speciesId);
            return sp == null ? Loc.Get("ui.hatch.unknown", lang) : Loc.Format("ui.quest.egg", lang, ("species", sp.Name.Get(lang)));
        }

        public static bool OwnedFull(IslandState s, P1Rules rules) =>
            s.OwnedCount + s.IncubatingCount >= rules.OwnedCap(s.Account.HqLevel);

        public static int HatchSeconds(EggState e, P1Rules rules) => e.ProjectedHatchSeconds > 0
            ? e.ProjectedHatchSeconds : rules.Species.HatchSeconds(e.SpeciesId ?? e.Inheritance?.SpeciesId, e.Rarity);

        public static List<EggState> Sorted(IslandState s, string sort, P1Rules rules)
        {
            var list = new List<EggState>(s.Eggs);
            Comparison<EggState> byNew = (a, b) => a.ReceivedAt != b.ReceivedAt
                ? b.ReceivedAt.CompareTo(a.ReceivedAt) : string.CompareOrdinal(a.Id, b.Id);
            if (sort == "rarity")
                list.Sort((a, b) =>
                {
                    int c = SpeciesCatalog.RarityIndex(b.Rarity).CompareTo(SpeciesCatalog.RarityIndex(a.Rarity));
                    return c != 0 ? c : byNew(a, b);
                });
            else if (sort == "time")
                list.Sort((a, b) =>
                {
                    int c = HatchSeconds(a, rules).CompareTo(HatchSeconds(b, rules));
                    return c != 0 ? c : byNew(a, b);
                });
            else list.Sort(byNew);
            return list;
        }

        public static HatchScreenVM Screen(IslandState s, string selectedEggId, string sort, long now, Lang lang, P1Rules rules)
        {
            var cat = rules.Species;
            if (Array.IndexOf(Sorts, sort) < 0) sort = Sorts[0];
            int ownedCap = rules.OwnedCap(s.Account.HqLevel);
            int eggCap = BreedPresenter.EggCap(s);
            int eggUsed = BreedPresenter.EggUsed(s);
            var vm = new HatchScreenVM
            {
                CapsText = Loc.Format("ui.hatch.caps", lang,
                    ("a", s.OwnedCount.ToString()), ("b", ownedCap.ToString()),
                    ("active", s.Dragons.Count.ToString()), ("active_cap", s.ActiveCap.ToString()),
                    ("c", eggUsed.ToString()), ("d", eggCap.ToString())),
                StorageText = Loc.Format("ui.hatch.storage", lang, ("c", eggUsed.ToString()), ("d", eggCap.ToString())),
                SortText = Loc.Format("ui.hatch.sort", lang, ("s", Loc.Get("ui.hatch.sort." + sort, lang))),
            };

            // Ô ấp: việc incubate theo thứ tự bắt đầu, rồi ô trống.
            var jobs = s.Jobs.FindAll(j => j.Kind == JobKind.Incubate);
            jobs.Sort((a, b) => a.StartAt.CompareTo(b.StartAt));
            foreach (var j in jobs)
            {
                bool ready = j.EndAt <= now;
                var slot = new HatchSlotVM
                {
                    JobId = j.Id,
                    State = ready ? HatchSlotState.Ready : HatchSlotState.Running,
                    EggText = EggName(j.SpeciesId, lang, cat),
                    ElementId = cat.Get(j.SpeciesId)?.Element,
                    TimeText = ready ? Loc.Get("ui.hatch.ready", lang) : Fmt.Countdown(j.EndAt - now, lang),
                    Progress01 = j.EndAt <= j.StartAt ? 1f : Math.Min(1f, Math.Max(0f, (float)(now - j.StartAt) / (j.EndAt - j.StartAt))),
                };
                if (ready)
                {
                    // Nhận không bị chặn bởi sức chứa: suất sở hữu đã giữ khi bắt đầu ấp.
                    slot.Claim = DragonPresenter.WriteAction(s, lang, "hatch.claim", ClaimEndpoint, Loc.Get("ui.hatch.claim", lang),
                        pendingKey: "hatch_claim:" + j.Id, blockedReasonKey: null);
                    slot.Claim.TargetId = j.Id;
                    slot.Claim.Payload = "job_id=" + j.Id;
                }
                vm.Slots.Add(slot);
            }
            for (int i = jobs.Count; i < s.HatchSlots; i++)
                vm.Slots.Add(new HatchSlotVM { State = HatchSlotState.Empty, EggText = Loc.Get("ui.hatch.slot_empty", lang) });

            var eggs = Sorted(s, sort, rules);
            EggState selected = s.Egg(selectedEggId) ?? (eggs.Count > 0 ? eggs[0] : null);
            foreach (var e in eggs)
            {
                var sp = cat.Get(e.SpeciesId);
                vm.Eggs.Add(new EggCardVM
                {
                    EggId = e.Id,
                    SpeciesText = sp != null ? sp.Name.Get(lang) : "?",
                    ElementId = sp?.Element,
                    RarityId = e.Rarity,
                    RarityText = e.Rarity == null ? null : Loc.Get("rarity." + e.Rarity, lang),
                    TimeText = Fmt.Duration(HatchSeconds(e, rules), lang),
                    Selected = e == selected,
                });
            }

            if (selected == null)
            {
                vm.EmptyText = Loc.Get("ui.hatch.empty", lang);
                vm.EmptyGo = new ActionVM { UxId = "hatch.empty.pve", LabelText = Loc.Get("ui.hatch.go_pve", lang), Target = "pve" };
            }
            else vm.Detail = Detail(selected, lang, rules);

            bool ownedFull = OwnedFull(s, rules);
            if (ownedFull) vm.CapFullText = Loc.Format("ui.hatch.cap_full", lang, ("a", s.OwnedCount.ToString()), ("b", ownedCap.ToString()));
            else if (s.ActiveCap > 0 && s.Dragons.Count >= s.ActiveCap) vm.ActiveFullText = Loc.Get("ui.hatch.active_full", lang);

            string blocked = selected == null ? "ui.hatch.pick_egg"
                : s.FreeNests == 0 ? "ui.hatch.no_slot"
                : ownedFull ? "error.DRAGON_CAP_FULL" : null;
            vm.Start = DragonPresenter.WriteAction(s, lang, "hatch.start", StartEndpoint, Loc.Get("ui.hatch.start", lang),
                pendingKey: "hatch_start", blockedReasonKey: blocked);
            if (selected != null)
            {
                vm.Start.TargetId = selected.Id;
                // preview_id: bản giả tính xem trước tại chỗ (H02 §4.6); máy chủ thật trả từ egg.hatch_preview.
                vm.Start.Payload = "egg_id=" + selected.Id + "&slot_id=1&preview_id=pv_" + selected.Id;
            }
            return vm;
        }

        public static EggDetailVM Detail(EggState e, Lang lang, P1Rules rules)
        {
            var sp = rules.Species.Get(e.SpeciesId);
            return new EggDetailVM
            {
                EggId = e.Id,
                TitleText = EggName(e.SpeciesId, lang, rules.Species),
                RarityId = e.Rarity,
                RarityText = e.Rarity == null ? null : Loc.Get("rarity." + e.Rarity, lang),
                ElementId = sp?.Element,
                ElementText = sp != null ? Loc.Get("element." + sp.Element, lang) : null,
                SizeText = sp != null ? Loc.Get("ui.hatch.size." + sp.Size, lang) : null,
                FamilyText = sp != null && rules.Species.Families.TryGetValue(sp.FamilyId, out var f) ? Loc.Format("ui.hatch.family", lang, ("f", f)) : null,
                TimeText = Loc.Format("ui.hatch.time", lang, ("t", Fmt.Duration(HatchSeconds(e, rules), lang))),
                SourceText = e.Source != null ? Loc.Get("ui.hatch.source." + e.Source, lang) : null,
            };
        }

        public static HatchRevealVM Reveal(DragonState d, bool preserved, bool newCodex, Lang lang, P1Rules rules)
        {
            var sp = rules.Species.Get(d.SpeciesId);
            return new HatchRevealVM
            {
                TitleText = Loc.Get("ui.reveal.title", lang),
                NameText = d.SpeciesName.Get(lang),
                RarityId = d.Rarity,
                RarityText = Loc.Get("rarity." + d.Rarity, lang),
                ElementId = d.ElementPrimary,
                ElementText = Loc.Get("element." + d.ElementPrimary, lang),
                FamilyText = sp != null && rules.Species.Families.TryGetValue(sp.FamilyId, out var f) ? Loc.Format("ui.hatch.family", lang, ("f", f)) : null,
                NewCodex = newCodex,
                NewCodexText = newCodex ? Loc.Get("ui.reveal.new_codex", lang) : null,
                Preserved = preserved,
                DestinationText = Loc.Get(preserved ? "ui.reveal.preserved" : "ui.reveal.active", lang),
                Profile = new ActionVM { UxId = "reveal.profile", LabelText = Loc.Get("ui.reveal.profile", lang), Target = "dragon_profile?id=" + d.Id },
                Home = new ActionVM { UxId = "reveal.home", LabelText = Loc.Get("ui.result.home", lang), Target = "island" },
            };
        }
    }
}
