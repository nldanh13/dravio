using System;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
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

        static readonly HashSet<string> LookGenes = new HashSet<string>
        {
            "base_color", "secondary_color", "eye_color", "pattern_a", "pattern_b", "scale_a", "scale_b", "horn", "tail", "vfx",
        };

        static string GeneValue(string value, Lang lang) =>
            int.TryParse(value, out int n) ? Loc.Format("ui.gene.score", lang, ("n", n.ToString())) : Loc.Get("ui.allele." + value, lang);

        static string GeneCategory(string id) =>
            LookGenes.Contains(id) ? "look" : id == "activity" || id == "sociability" ? "trait" : "stat";

        public static DragonGenesVM Genes(IslandState s, DragonState d, long now, Lang lang, P1Rules rules)
        {
            var vm = new DragonGenesVM
            {
                KnownHeadText = Loc.Format("ui.gene.known", lang, ("a", d.KnownGenes.Count.ToString()), ("b", rules.GeneCount.ToString())),
                UnknownCount = Math.Max(0, rules.GeneCount - d.KnownGenes.Count),
            };
            var ids = new List<string>(d.KnownGenes.Keys);
            ids.Sort(string.CompareOrdinal);
            foreach (var id in ids)
                vm.Genes.Add(new GeneChipVM
                {
                    GeneId = id,
                    NameText = Loc.Get("ui.gene." + id, lang),
                    ValueText = GeneValue(d.KnownGenes[id], lang),
                    DescText = Loc.Get("ui.gene.cat." + GeneCategory(id), lang),
                });

            for (int i = 0; i < 2; i++)
            {
                string pid = d.ParentIds != null && i < d.ParentIds.Length ? d.ParentIds[i] : null;
                vm.Parents.Add(Parent(s, pid, lang, rules));
            }
            vm.Tree = new ActionVM { UxId = "dprof.gen.tree", LabelText = Loc.Get("ui.gene.tree", lang), Target = "genetics_view?id=" + d.Id };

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

            string reason = BreedPresenter.Reason(d, now, lang);
            vm.Breed = new ActionVM
            {
                UxId = "dprof.gen.breed", LabelText = Loc.Get("ui.dprof.breed", lang), Target = "breed?a=" + d.Id,
                Enabled = reason == null, DisabledReasonText = reason,
            };
            return vm;
        }

        static ParentCardVM Parent(IslandState s, string id, Lang lang, P1Rules rules)
        {
            if (id == null) return new ParentCardVM { NameText = Loc.Get("ui.gene.wild", lang), TagText = Loc.Get("ui.gene.wild", lang) };
            var owned = s.Dragon(id);
            if (owned != null)
                return new ParentCardVM
                {
                    DragonId = id, NameText = DragonPresenter.DisplayName(owned, lang), SpeciesText = owned.SpeciesName.Get(lang),
                    ElementId = owned.ElementPrimary, Target = "dragon_profile?id=" + id,
                };
            s.Lineage.TryGetValue(id, out var n);
            var sp = rules.Species.Get(n?.SpeciesId);
            string species = sp?.Name.Get(lang) ?? "?";
            return new ParentCardVM
            {
                DragonId = id, NameText = n?.Name ?? species, SpeciesText = species, ElementId = n?.Element,
                TagText = n == null || n.Released ? Loc.Get("ui.gene.released", lang) : null,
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

        static LineageNode NodeOf(IslandState s, string id)
        {
            var d = s.Dragon(id);
            if (d != null) return new LineageNode { Id = d.Id, SpeciesId = d.SpeciesId, Element = d.ElementPrimary, Name = DragonPresenter.DisplayName(d, Lang.Vi), ParentIds = d.ParentIds };
            return s.Lineage.TryGetValue(id, out var n) ? n : null;
        }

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
            var level = new List<(string id, int slot)> { (root.Id, 0) };
            bool more = false;
            for (int gen = 0; gen <= depth && level.Count > 0; gen++)
            {
                var next = new List<(string, int)>();
                foreach (var (id, slot) in level)
                {
                    var n = NodeOf(s, id);
                    var owned = s.Dragon(id);
                    var sp = rules.Species.Get(n?.SpeciesId);
                    string species = sp?.Name.Get(lang) ?? "?";
                    bool hasParents = n?.ParentIds != null && n.ParentIds.Length > 0;
                    var node = new PedigreeNodeVM
                    {
                        DragonId = id, Generation = gen, Slot = slot,
                        NameText = owned != null ? DragonPresenter.DisplayName(owned, lang) : n?.Name ?? species,
                        SpeciesText = species, ElementId = n?.Element,
                        Owned = owned != null, Released = owned == null && (n == null || n.Released),
                        Wild = !hasParents,
                        CanExpand = gen == depth && hasParents,
                    };
                    if (node.CanExpand) more = true;
                    vm.Nodes.Add(node);
                    if (gen < depth && hasParents)
                        for (int i = 0; i < n.ParentIds.Length && i < 2; i++) next.Add((n.ParentIds[i], slot * 2 + i));
                }
                level = next;
            }
            if (more && depth < PedigreeMaxDepth)
                vm.Expand = new ActionVM { UxId = "gtree.expand", LabelText = Loc.Get("ui.gtree.expand", lang) };
            else foreach (var n in vm.Nodes) n.CanExpand = false;
            return vm;
        }
    }
}
