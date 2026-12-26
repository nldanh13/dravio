using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Lai tạo (S37, H04 §8, D07-Detail §4). Ứng viên không hợp lệ mờ kèm lý do đầu tiên; đã chọn một bên thì ẩn rồng khác họ.
    /// Dự báo tính tại chỗ từ bảng loài con và luật giá/thời gian (bản giả của <c>breed.preview</c>); không dùng gen chưa mở.
    /// </summary>
    public static class BreedPresenter
    {
        public const string ConfirmEndpoint = "UI_breed_confirm";

        static SpeciesDef Species(DragonState d, P1Rules rules) => rules.Species.Get(d.SpeciesId);

        /// <summary>Lý do đầu tiên không lai được (S37 §6), không xét bạn đôi.</summary>
        public static string Reason(DragonState d, long now, Lang lang)
        {
            if (d.Age != AgeStage.Adult) return Loc.Get("ui.breed.reason.age", lang);
            if (d.Evolving || (d.Task != null && d.Task.EndAt > now)) return Loc.Get("ui.breed.reason.busy", lang);
            if (d.BreedReadyAt > now) return Loc.Format("ui.breed.reason.rest", lang, ("t", Fmt.Countdown(d.BreedReadyAt - now, lang)));
            if (d.Satiety < BreedCatalog.MinSatiety) return Loc.Get("ui.breed.reason.hungry", lang);
            if (d.Energy < BreedCatalog.MinEnergy) return Loc.Get("ui.breed.reason.tired", lang);
            if (d.Health < BreedCatalog.MinHealth) return Loc.Get("ui.breed.reason.health", lang);
            return null;
        }

        /// <summary>
        /// Cận huyết (D07-Detail §4.4): bố mẹ–con, chung bố/mẹ, chung tổ tiên trong 2 đời (ông bà).
        /// </summary>
        public static bool Kin(IslandState s, DragonState a, DragonState b)
        {
            var ancA = Ancestors(s, a);
            var ancB = Ancestors(s, b);
            return ancA.Contains(b.Id) || ancB.Contains(a.Id) || ancA.Overlaps(ancB);
        }

        static HashSet<string> Ancestors(IslandState s, DragonState d)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            d.Inheritance?.AddGrandparents(set);
            if (d.ParentIds == null) return set;
            foreach (var p in d.ParentIds)
            {
                if (string.IsNullOrEmpty(p)) continue;
                set.Add(p);
                var grandparents = s.AnyDragon(p)?.ParentIds;
                if (grandparents == null && s.Lineage.TryGetValue(p, out var node)) grandparents = node.ParentIds;
                if (grandparents != null)
                    foreach (var g in grandparents) if (!string.IsNullOrEmpty(g)) set.Add(g);
            }
            return set;
        }

        static int AvgRarity(DragonState a, DragonState b) =>
            (int)Math.Round((SpeciesCatalog.RarityIndex(a.Rarity) + SpeciesCatalog.RarityIndex(b.Rarity)) / 2.0, MidpointRounding.AwayFromZero);

        static string BiggerSize(SpeciesDef a, SpeciesDef b)
        {
            string[] order = { "small", "medium", "large" };
            return Array.IndexOf(order, a?.Size) >= Array.IndexOf(order, b?.Size) ? a?.Size ?? "small" : b?.Size ?? "small";
        }

        public static (long food, long gold) Cost(DragonState a, DragonState b, int hq)
        {
            float m = BreedCatalog.CostRarity[AvgRarity(a, b)] * BreedCatalog.CostEra[BreedCatalog.EraByHq[Math.Min(hq, BreedCatalog.EraByHq.Length - 1)] - 1];
            return ((long)Math.Round(BreedCatalog.BaseFood * m), (long)Math.Round(BreedCatalog.BaseGold * m));
        }

        public static int Seconds(DragonState a, DragonState b, P1Rules rules)
        {
            string size = BiggerSize(Species(a, rules), Species(b, rules));
            float sec = BreedCatalog.TimeBase * BreedCatalog.TimeRarity[AvgRarity(a, b)] * BreedCatalog.TimeSize[size];
            return (int)Math.Min(BreedCatalog.TimeMax, Math.Max(BreedCatalog.TimeBase, Math.Round(sec)));
        }

        /// <summary>Hồi phục của một bố/mẹ sau khi lai xong.</summary>
        public static int Rest(DragonState d, P1Rules rules)
        {
            string size = Species(d, rules)?.Size ?? "small";
            float sec = BreedCatalog.RestBase * BreedCatalog.RestSize[size] * (1f + 0.25f * SpeciesCatalog.RarityIndex(d.Rarity));
            return (int)Math.Min(BreedCatalog.RestMax, Math.Round(sec));
        }

        /// <summary>D07 §3.3: lấy phần nguyên trung bình, cộng chênh lệch rồi gộp vào hai biên.</summary>
        public static float[] ChildRarity(DragonState a, DragonState b) =>
            Array.ConvertAll(DemoInheritance.RarityWeights(a, b), bp => bp / 10000f);

        public static int EggCap(IslandState s) => SpeciesCatalog.EggCap(s.NestLevel, s.Specs.ValueOf(s, "BLD_003", "egg_storage_add"));

        /// <summary>Trứng trong kho + việc lai đang chạy (mỗi việc giữ 1 ô).</summary>
        public static int EggUsed(IslandState s)
        {
            int used = s.StoredEggs;
            foreach (var j in s.Jobs) if (j.Kind == JobKind.Breed) used++;
            return used;
        }

        public static string PairError(IslandState s, DragonState a, DragonState b, long now, P1Rules rules)
        {
            if (a == null || b == null || a.Id == b.Id || string.IsNullOrEmpty(a.ElementPrimary)
                || string.IsNullOrEmpty(b.ElementPrimary)) return "PAIR_INVALID";
            if (a.Age != AgeStage.Adult || b.Age != AgeStage.Adult) return "AGE_LOCKED";
            if (a.Evolving || b.Evolving || (a.Task != null && a.Task.EndAt > now) || (b.Task != null && b.Task.EndAt > now)
                || a.BreedReadyAt > now || b.BreedReadyAt > now) return "BUSY";
            var sa = Species(a, rules);
            var sb = Species(b, rules);
            if (sa == null || sb == null || !rules.Breed.FamiliesCompatible(sa.FamilyId, sb.FamilyId) || rules.Breed.Outcomes(sa.Id, sb.Id) == null)
                return "PAIR_INVALID";
            if (Kin(s, a, b)) return "KINSHIP_BLOCKED";
            if (Reason(a, now, Lang.Vi) != null || Reason(b, now, Lang.Vi) != null) return "BIOLOGY_LOW";
            if (EggUsed(s) >= EggCap(s)) return "EGG_CAP_FULL";
            return null;
        }

        // Mã xem trước của Demo chỉ dùng dữ liệu công khai, không chứa hạt giống hoặc kết quả con.
        internal static string PreviewId(IslandState s, DragonState a, DragonState b) =>
            $"pv_{s.SessionEpoch}_{s.Account.HqLevel}_{a.Id}_{a.SpeciesId}_{a.Rarity}_{a.ElementPrimary}_{a.BreedReadyAt}"
            + $"_{b.Id}_{b.SpeciesId}_{b.Rarity}_{b.ElementPrimary}_{b.BreedReadyAt}";

        static BreedParentVM Parent(DragonState d, string labelKey, Lang lang)
        {
            var vm = new BreedParentVM { LabelText = Loc.Get(labelKey, lang) };
            if (d == null) { vm.EmptyText = Loc.Get("ui.breed.pick", lang); return vm; }
            vm.DragonId = d.Id;
            vm.NameText = DragonPresenter.DisplayName(d, lang);
            vm.LevelText = Loc.Format("ui.hud.level", lang, ("n", d.Level.ToString()));
            vm.ElementId = d.ElementPrimary;
            vm.ElementText = Loc.Get("element." + d.ElementPrimary, lang);
            vm.RarityId = d.Rarity;
            vm.RarityText = Loc.Get("rarity." + d.Rarity, lang);
            return vm;
        }

        public static BreedScreenVM Screen(IslandState s, string aId, string bId, long now, Lang lang, P1Rules rules)
        {
            var a = s.Dragon(aId);
            var b = s.Dragon(bId);
            var vm = new BreedScreenVM
            {
                StorageText = Loc.Format("ui.breed.storage", lang, ("c", EggUsed(s).ToString()), ("d", EggCap(s).ToString())),
                ParentA = Parent(a, "ui.breed.parent_a", lang),
                ParentB = Parent(b, "ui.breed.parent_b", lang),
            };
            foreach (var j in s.Jobs)
                if (j.Kind == JobKind.Breed)
                    vm.Running.Add(Loc.Format("ui.breed.in_progress", lang, ("t", Fmt.Countdown(Math.Max(0, j.EndAt - now), lang))));

            // Ứng viên: đã chọn một bên thì ẩn rồng khác họ (S37 §1); mờ + một lý do.
            var picked = a ?? b;
            var pickedSp = picked != null ? Species(picked, rules) : null;
            if (pickedSp != null && rules.Species.Families.TryGetValue(pickedSp.FamilyId, out var fam))
                vm.FilterText = Loc.Format("ui.breed.same_family", lang, ("f", fam));
            var list = new List<DragonState>(s.Dragons);
            list.Sort((x, y) => y.Level.CompareTo(x.Level));
            foreach (var d in list)
            {
                var sp = Species(d, rules);
                bool selected = d == a || d == b;
                if (!selected && pickedSp != null && (sp == null || !rules.Breed.FamiliesCompatible(pickedSp.FamilyId, sp.FamilyId))) continue;
                string reason = Reason(d, now, lang);
                if (reason == null && !selected && picked != null && Kin(s, picked, d)) reason = Loc.Get("ui.breed.reason.kin", lang);
                vm.Candidates.Add(new BreedCandidateVM
                {
                    DragonId = d.Id,
                    NameText = DragonPresenter.DisplayName(d, lang),
                    InfoText = Loc.Format("ui.hud.level", lang, ("n", d.Level.ToString())) + " · " + Loc.Get("rarity." + d.Rarity, lang)
                        + (sp != null && rules.Species.Families.TryGetValue(sp.FamilyId, out var f) ? " · " + f : ""),
                    ElementId = d.ElementPrimary,
                    Eligible = reason == null,
                    ReasonText = reason,
                    Selected = selected,
                });
            }

            string blocked = a == null || b == null ? "ui.breed.need_pair" : null;
            if (a != null && b != null)
            {
                string err = PairError(s, a, b, now, rules);
                if (err != null) blocked = err == "EGG_CAP_FULL" ? "ui.breed.egg_full" : PlayerError.Key(err);
                Forecast(vm, s, a, b, now, lang, rules);
                foreach (var c in vm.Cost) if (c.IsShort && blocked == null) blocked = "error.INSUFFICIENT";
            }
            else if (EggUsed(s) >= EggCap(s)) blocked = "ui.breed.egg_full";

            vm.Start = DragonPresenter.WriteAction(s, lang, "breed.confirm", ConfirmEndpoint, Loc.Get("ui.breed.start", lang),
                pendingKey: "breed", blockedReasonKey: blocked);
            if (a != null && b != null)
                vm.Start.Payload = "parent_a_id=" + a.Id + "&parent_b_id=" + b.Id + "&preview_id=" + PreviewId(s, a, b);
            return vm;
        }

        static void Forecast(BreedScreenVM vm, IslandState s, DragonState a, DragonState b, long now, Lang lang, P1Rules rules)
        {
            var outcomes = rules.Breed.Outcomes(a.SpeciesId, b.SpeciesId);
            if (outcomes == null) return;
            var elements = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (var (id, bp) in outcomes)
            {
                var sp = rules.Species.Get(id);
                float v = bp / 10000f;
                // Loài chưa từng có trong Codex ghi "???" kèm %.
                bool known = s.CodexSpecies.Contains(id);
                vm.Outcomes.Add(new OddsRowVM
                {
                    Id = id, NameText = known && sp != null ? sp.Name.Get(lang) : Loc.Get("ui.breed.unknown_species", lang),
                    Value01 = v, PercentText = Fmt.Percent(v * 100, lang), ElementId = known ? sp?.Element : null,
                });
            }
            float chanceA = DemoInheritanceCatalog.PrimaryBp / 10000f;
            if (!string.IsNullOrEmpty(a.ElementPrimary)) elements[a.ElementPrimary] = chanceA;
            if (!string.IsNullOrEmpty(b.ElementPrimary))
                elements[b.ElementPrimary] = (elements.TryGetValue(b.ElementPrimary, out float prior) ? prior : 0) + (1 - chanceA);
            var rar = ChildRarity(a, b);
            for (int i = 0; i < rar.Length; i++)
                if (rar[i] > 0)
                    vm.Rarities.Add(new OddsRowVM
                    {
                        Id = SpeciesCatalog.Rarities[i], NameText = Loc.Get("rarity." + SpeciesCatalog.Rarities[i], lang), Value01 = rar[i], PercentText = Fmt.Percent(rar[i] * 100, lang),
                    });
            foreach (var kv in elements)
                vm.Elements.Add(new OddsRowVM { Id = kv.Key, ElementId = kv.Key, NameText = Loc.Get("element." + kv.Key, lang), Value01 = kv.Value, PercentText = Fmt.Percent(kv.Value * 100, lang) });

            vm.DisclaimerText = Loc.Get("ui.breed.disclaimer", lang);
            vm.SureEggText = Loc.Get("ui.breed.sure_egg", lang);
            var (food, gold) = Cost(a, b, s.Account.HqLevel);
            foreach (var (res, need) in new[] { ("food", food), ("gold", gold) })
            {
                long have = s.Balance(res);
                vm.Cost.Add(new CostLineVM
                {
                    ResourceId = res, NameText = Loc.Get("res." + res, lang), Need = need, Have = have,
                    NeedText = Fmt.Number(need, NumberStyle.Full, lang), HaveText = Fmt.Number(have, NumberStyle.Hud, lang), IsShort = have < need,
                });
            }
            int sec = Seconds(a, b, rules);
            int rest = Math.Max(Rest(a, rules), Rest(b, rules));
            vm.TimeText = Loc.Format("ui.breed.time", lang, ("t", Fmt.Duration(sec, lang)));
            vm.RestText = Loc.Format("ui.breed.rest", lang, ("t", Fmt.Duration(rest, lang)));
            vm.ConfirmLines = new[]
            {
                Loc.Format("ui.breed.confirm_busy", lang, ("t", Fmt.Duration(sec, lang)), ("h", Fmt.Duration(rest, lang))),
                Loc.Get("ui.breed.confirm_slot", lang),
                vm.SureEggText,
            };
        }
    }
}
