using System;
using System.Collections.Generic;
using WingsToLight.Core.Navigation;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Các tab chi tiết của hồ sơ rồng (S32 §2.3–2.5, H04 §3) và phả hệ <c>genetics_view</c> (S32 §3, H04 §4).
    /// Gen chưa khám phá không bao giờ hiện (genome chỉ ở máy chủ): client chỉ biết <c>known_genes</c>.
    /// </summary>
    public static class DragonTabsPresenter
    {
        public const int PedigreeDefaultDepth = 2;
        /// <summary>Giữ tối đa 5 đời (tính cả rồng hiện tại) trong bộ nhớ (S32 §3).</summary>
        public const int PedigreeMaxDepth = 4;
        public const int ChildrenPerPage = 4;

        static readonly HashSet<string> LookGenes = new HashSet<string>
        {
            "base_color", "secondary_color", "eye_color", "pattern_a", "pattern_b", "scale_a", "scale_b", "horn", "tail", "vfx",
        };

        static string GeneValue(string value, Lang lang)
        {
            if (value == "palette_a+palette_b")
                return Loc.Get("ui.allele.palette_a", lang) + " + " + Loc.Get("ui.allele.palette_b", lang);
            return int.TryParse(value, out int n) ? Loc.Format("ui.gene.score", lang, ("n", n.ToString())) : Loc.Get("ui.allele." + value, lang);
        }

        public static bool IsAppearanceGene(string id) => LookGenes.Contains(id);

        static string GeneCategory(string id) =>
            IsAppearanceGene(id) ? "look" : id == "activity" || id == "sociability" ? "trait" : "stat";

        public static List<GeneChipVM> Appearance(DragonState d, Lang lang)
        {
            var result = new List<GeneChipVM>();
            AddChips(result, d, lang, true);
            return result;
        }

        static void AddChips(List<GeneChipVM> result, DragonState d, Lang lang, bool appearanceOnly)
        {
            foreach (var id in d.KnownGenes.Keys)
            {
                if (id.EndsWith(Genome.HiddenMark, System.StringComparison.Ordinal)) continue;
                if (appearanceOnly && !IsAppearanceGene(id)) continue;
                result.Add(new GeneChipVM
                {
                    GeneId = id,
                    NameText = Loc.Get("ui.gene." + id, lang),
                    ValueText = GeneValue(d.KnownGenes[id], lang),
                    DescText = Loc.Get("ui.gene.cat." + GeneCategory(id), lang),
                });
            }
            result.Sort((a, b) => string.CompareOrdinal(a.GeneId, b.GeneId));
        }

        public static DragonGenesVM Genes(IslandState s, DragonState d, long now, Lang lang, P1Rules rules, int childrenPage = 0)
        {
            var vm = new DragonGenesVM
            {
                KnownHeadText = Loc.Format("ui.gene.known", lang, ("a", d.KnownGenes.Count.ToString()), ("b", rules.GeneCount.ToString())),
                UnknownCount = Math.Max(0, rules.GeneCount - d.KnownGenes.Count),
            };
            AddChips(vm.Genes, d, lang, false);
            string first = ParentId(d.ParentIds, 0, d.Id), second = ParentId(d.ParentIds, 1, d.Id);
            vm.Parents.Add(Relative(s, d, first, vm.Genes, lang, rules));
            vm.Parents.Add(Relative(s, d, second, vm.Genes, lang, rules));
            var children = new List<DragonState>();
            void AddChildren(List<DragonState> roster)
            {
                foreach (var child in roster)
                    if (child.Id != d.Id && (ParentId(child.ParentIds, 0, child.Id) == d.Id || ParentId(child.ParentIds, 1, child.Id) == d.Id))
                        children.Add(child);
            }
            AddChildren(s.Dragons);
            AddChildren(s.Preserved);
            children.Sort((a, b) => a.BornAt == b.BornAt ? string.CompareOrdinal(a.Id, b.Id) : b.BornAt.CompareTo(a.BornAt));
            vm.ChildCount = children.Count;
            vm.ChildrenPage = Math.Max(0, Math.Min(childrenPage, (children.Count - 1) / ChildrenPerPage));
            int start = vm.ChildrenPage * ChildrenPerPage;
            for (int i = start; i < Math.Min(start + ChildrenPerPage, children.Count); i++)
                vm.Children.Add(Relative(s, d, children[i].Id, vm.Genes, lang, rules));
            // Chỉ mở dự báo S37. Màn lai tạo kiểm tra điều kiện và hỏi xác nhận riêng.
            if (s.Account.TutorialDone && s.Dragon(d.Id) != null && first != null && second != null &&
                s.Dragon(first) != null && s.Dragon(second) != null)
                vm.ParentsPair = new ActionVM
                {
                    UxId = "dprof.gen.pair", LabelText = Loc.Get("ui.gene.pair", lang),
                    Target = "breed?a=" + Uri.EscapeDataString(first) + "&b=" + Uri.EscapeDataString(second),
                };
            vm.Tree = new ActionVM { UxId = "dprof.gen.tree", LabelText = Loc.Get("ui.gene.tree", lang), Target = DeepLink.Destination("genetics_view", d.Id) };

            // Nguyên tố chủ trước, rồi phụ (≤ 3 tổng); kháng theo element_rules.
            var order = new List<string> { d.ElementPrimary };
            foreach (var e in d.ElementSecondary) if (!order.Contains(e) && order.Count < 3) order.Add(e);
            foreach (var e in order)
            {
                var st = d.ElementStats.Find(x => x.Element == e);
                bool primary = e == d.ElementPrimary;
                vm.Elements.Add(new ElementRowVM
                {
                    ElementId = e,
                    NameText = Loc.Get("element." + e, lang),
                    Primary = primary,
                    AffinityText = st != null ? st.Affinity.ToString() : "—",
                    MasteryText = st != null ? Loc.Format("ui.hud.level", lang, ("n", st.Mastery.ToString())) : "—",
                    ResistText = "+" + (primary ? rules.PrimaryResistPct : rules.SecondaryResistPct) + "%",
                });
            }

            vm.Breed = BreedAction(d, now, lang);
            return vm;
        }

        public static ActionVM BreedAction(DragonState d, long now, Lang lang)
        {
            string reason = BreedPresenter.Reason(d, now, lang);
            return new ActionVM
            {
                UxId = "dprof.gen.breed", LabelText = Loc.Get("ui.dprof.breed", lang), Target = "breed?a=" + Uri.EscapeDataString(d.Id),
                Enabled = reason == null, DisabledReasonText = reason,
            };
        }

        static string ParentId(string[] ids, int slot, string self)
        {
            if (ids == null || slot >= ids.Length) return null;
            string id = ids[slot];
            return string.IsNullOrWhiteSpace(id) || id == self || (slot == 1 && id == ids[0]) ? null : id;
        }

        static string Profile(string id, bool preserved) =>
            DeepLink.Destination("dragon_profile", id) + (preserved ? "" : "&tab=genes");

        static SpeciesDef KnownSpecies(IslandState s, LineageNode node, P1Rules rules) =>
            node?.SpeciesId != null && CodexPresenter.State(s, node.SpeciesId, out _) != CodexState.Unknown
                ? rules.Species.Get(node.SpeciesId) : null;

        static ParentCardVM Relative(IslandState s, DragonState focus, string id, List<GeneChipVM> chips, Lang lang, P1Rules rules)
        {
            if (id == null) return new ParentCardVM { NameText = Loc.Get("ui.gene.wild", lang), TagText = Loc.Get("ui.gene.wild", lang) };
            var owned = s.AnyDragon(id);
            if (owned != null)
            {
                bool preserved = s.IsPreserved(id);
                var matches = new List<string>();
                // So khớp ngoại hình đã biết, không suy đoán gen ẩn hay nguồn alen.
                if (!preserved)
                    foreach (var chip in chips)
                        if (IsAppearanceGene(chip.GeneId) && owned.KnownGenes.TryGetValue(chip.GeneId, out var value) &&
                            !string.IsNullOrEmpty(value) && value == focus.KnownGenes[chip.GeneId])
                            matches.Add(chip.NameText);
                return new ParentCardVM
                {
                    DragonId = id, NameText = DragonPresenter.DisplayName(owned, lang), SpeciesText = owned.SpeciesName.Get(lang),
                    ElementId = owned.ElementPrimary, Target = Profile(id, preserved),
                    TagText = preserved ? Loc.Get("ui.dlist.chip.preserved", lang) : null,
                    SharedText = matches.Count == 0 ? null : Loc.Format("ui.gene.matches", lang, ("traits", string.Join(", ", matches))),
                };
            }
            s.Lineage.TryGetValue(id, out var n);
            var sp = KnownSpecies(s, n, rules);
            string species = sp?.Name.Get(lang) ?? Loc.Get("ui.codex.unknown", lang);
            return new ParentCardVM
            {
                DragonId = id, NameText = sp != null ? n.Name ?? species : species, SpeciesText = species,
                ElementId = sp != null ? n.Element : null,
                TagText = n?.Released == true ? Loc.Get("ui.gene.released", lang) : null,
            };
        }

        public static DragonSkillsTabVM Skills(IslandState s, DragonState d, Lang lang, P1Rules rules)
        {
            var full = SkillsPresenter.Screen(s, d.Id, null, lang, rules);
            var vm = new DragonSkillsTabVM
            {
                KnownText = full.KnownText,
                Manage = new ActionVM { UxId = "dprof.sk.manage", LabelText = Loc.Get("ui.dprof.sk.manage", lang), Target = "skills?id=" + d.Id },
            };
            foreach (var x in full.Slots) { x.Selected = false; vm.Slots.Add(x); }
            return vm;
        }

        public static DragonGearTabVM Gear(IslandState s, DragonState d, Lang lang, P1Rules rules)
        {
            var full = GearPresenter.Screen(s, d.Id, 0, null, lang, rules);
            var vm = new DragonGearTabVM
            {
                Manage = new ActionVM { UxId = "dprof.gear.manage", LabelText = Loc.Get("ui.dprof.gear.manage", lang), Target = "gear?id=" + d.Id },
            };
            for (int i = 0; i < full.Presets.Count; i++)
                vm.Presets.Add(new CraftTabVM { Id = i.ToString(), LabelText = full.Presets[i].LabelText, Selected = i == d.ActivePreset });
            foreach (var x in full.Slots) { x.Selected = false; vm.Slots.Add(x); }

            // Tổng chỉ số từ trang bị đang mặc, gộp theo chỉ số.
            var sums = new Dictionary<string, double>();
            var order = new List<string>();
            foreach (var g in s.Gear)
            {
                if (g.DragonId != d.Id) continue;
                var def = rules.Gear.Get(g.DefId);
                if (def == null) continue;
                if (!sums.ContainsKey(def.Stat)) { sums[def.Stat] = 0; order.Add(def.Stat); }
                sums[def.Stat] += GearCatalog.Value(def, g.Enhance);
            }
            if (order.Count == 0) vm.TotalText = Loc.Get("ui.dprof.gear.none", lang);
            else
            {
                var parts = new List<string>();
                foreach (var st in order)
                {
                    var def = rules.Gear.All.Find(x => x.Stat == st);
                    string v = sums[st].ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                    if (lang == Lang.Vi) v = v.Replace('.', ',');
                    parts.Add(GearPresenter.StatName(st, lang) + " +" + v + (def != null && def.Percent ? "%" : ""));
                }
                vm.TotalText = Loc.Format("ui.dprof.gear.total", lang, ("stats", string.Join(" · ", parts)));
            }
            return vm;
        }

        // ── Phả hệ ───────────────────────────────────────────────────────────

        public static PedigreeVM Pedigree(IslandState s, string dragonId, int depth, Lang lang, P1Rules rules)
        {
            var root = s.Dragon(dragonId);
            if (root == null) return null;
            depth = Math.Max(1, Math.Min(depth, PedigreeMaxDepth));
            var vm = new PedigreeVM
            {
                TitleText = Loc.Format("ui.gtree.title", lang, ("name", DragonPresenter.DisplayName(root, lang))),
                Depth = depth,
                LegendText = Loc.Get("ui.gtree.legend", lang),
            };
            // Chia một hàng cho mỗi nhánh cuối thực sự có dữ liệu. Hai nhánh có thể
            // cùng tổ tiên, chỉ loại chu trình trên chính đường đang xét.
            var path = new HashSet<string>(StringComparer.Ordinal);
            float Visit(string id, int gen, int slot)
            {
                path.Add(id);
                var owned = s.AnyDragon(id);
                bool preserved = owned != null && s.IsPreserved(id);
                s.Lineage.TryGetValue(id, out var history);
                if (owned != null) history = null;
                var sp = KnownSpecies(s, history, rules);
                string species = owned != null ? owned.SpeciesName.Get(lang) : sp?.Name.Get(lang) ?? Loc.Get("ui.codex.unknown", lang);
                var node = new PedigreeNodeVM
                {
                    DragonId = id, Generation = gen, Slot = slot,
                    NameText = owned != null ? DragonPresenter.DisplayName(owned, lang) : sp != null ? history.Name ?? species : species,
                    SpeciesText = species, ElementId = owned != null ? owned.ElementPrimary : sp != null ? history.Element : null,
                    Owned = owned != null, Preserved = preserved, Released = history?.Released == true,
                };
                if (gen > 0 && owned != null) node.Target = Profile(id, preserved);
                else if (node.Released && sp != null) node.Target = "codex?species=" + Uri.EscapeDataString(sp.Id);
                vm.Nodes.Add(node);

                string[] parents = owned?.ParentIds ?? history?.ParentIds;
                float rowSum = 0;
                int count = 0;
                for (int i = 0; i < 2; i++)
                {
                    string pid = ParentId(parents, i, id);
                    if (pid == null || path.Contains(pid)) continue;
                    count++;
                    if (gen < depth) rowSum += Visit(pid, gen + 1, slot * 2 + i);
                }
                path.Remove(id);
                node.Wild = count == 0;
                node.CanExpand = gen == depth && depth < PedigreeMaxDepth && count > 0;
                if (node.CanExpand && vm.Expand == null)
                    vm.Expand = new ActionVM { UxId = "gtree.expand", LabelText = Loc.Get("ui.gtree.expand", lang) };
                node.Row = gen == depth || count == 0 ? vm.RowCount++ : rowSum / count;
                return node.Row;
            }
            Visit(root.Id, 0, 0);
            return vm;
        }
    }
}
