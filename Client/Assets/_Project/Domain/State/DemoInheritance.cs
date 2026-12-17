using System;
using System.Collections.Generic;
using Catalog = Dravio.Domain.State.DemoInheritanceCatalog;

namespace Dravio.Domain.State
{
    /// <summary>
    /// Kết quả khóa ở máy chủ giả lúc bắt đầu lai (D07 §3). Không gắn vào wire hoặc ViewModel.
    /// Mỗi bit tương ứng một locus ngoại hình trong catalog. Hai bộ alen không rời bản giả.
    /// </summary>
    internal sealed partial class DemoInheritance
    {
        internal readonly string SpeciesId, Rarity;
        readonly string primary;
        readonly string[] secondary;
        readonly string[] grandparents;
        readonly int fromA, fromB;

        internal DemoInheritance(string requestId, DragonState a, DragonState b, BreedCatalog breed)
        {
            var rng = new Random(Seed("breed:" + requestId));
            int roll = rng.Next(10000);
            foreach (var (id, bp) in breed.Outcomes(a.SpeciesId, b.SpeciesId))
                if ((roll -= bp) < 0) { SpeciesId = id; break; }

            int[] weights = RarityWeights(a, b);
            roll = rng.Next(10000);
            for (int i = 0; i < weights.Length; i++)
                if ((roll -= weights[i]) < 0) { Rarity = SpeciesCatalog.Rarities[i]; break; }
            if (SpeciesId == null || Rarity == null) throw new InvalidOperationException("Invalid Demo breeding weights");

            primary = rng.Next(10000) < Catalog.PrimaryBp ? a.ElementPrimary : b.ElementPrimary;
            secondary = SecondaryElements(rng, a, b, primary);
            fromA = DrawAlleles(rng, a);
            fromB = DrawAlleles(rng, b);
            var ids = new List<string>();
            if (a.ParentIds != null) ids.AddRange(a.ParentIds);
            if (b.ParentIds != null) ids.AddRange(b.ParentIds);
            grandparents = ids.ToArray();
        }

        internal void AddGrandparents(HashSet<string> ancestors)
        {
            foreach (var id in grandparents) if (!string.IsNullOrEmpty(id)) ancestors.Add(id);
        }

        // Bảng này cũng cấp dữ liệu dự báo, không cần tra alen chưa biết.
        internal static int[] RarityWeights(DragonState a, DragonState b)
        {
            int tier = (SpeciesCatalog.RarityIndex(a.Rarity) + SpeciesCatalog.RarityIndex(b.Rarity)) / 2;
            var weights = new int[SpeciesCatalog.Rarities.Length];
            foreach (var (delta, bp) in Catalog.Rarity)
                weights[Math.Max(0, Math.Min(tier + delta, Catalog.RarityCap))] += bp;
            return weights;
        }

        // Không dùng GetHashCode(): seed phải lặp lại được giữa các lần chạy bản giả.
        static int Seed(string value)
        {
            uint h = 2166136261;
            foreach (char c in value) h = unchecked((h ^ c) * 16777619);
            return (int)(h & int.MaxValue);
        }

        static string[] SecondaryElements(Random rng, DragonState a, DragonState b, string primary)
        {
            var affinity = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var d in new[] { a, b })
                foreach (string id in d.ElementSecondary ?? Array.Empty<string>())
                {
                    if (string.IsNullOrEmpty(id) || id == primary) continue;
                    int score = d.ElementStats.Find(x => x.Element == id)?.Affinity ?? 0;
                    if (!affinity.TryGetValue(id, out int old) || score > old) affinity[id] = score;
                }
            var ids = new List<string>(affinity.Keys);
            ids.Sort((x, y) => affinity[x] != affinity[y]
                ? affinity[y].CompareTo(affinity[x]) : string.CompareOrdinal(x, y));
            var result = new List<string>();
            foreach (string id in ids)
                if (rng.Next(10000) < Catalog.SecondaryBp && result.Count < Catalog.MaxSecondary) result.Add(id);
            return result.ToArray();
        }

        // Rồng gốc của fixture chỉ có kiểu hình. Lấy mẫu một cặp cố định theo trọng số gốc,
        // có điều kiện theo biểu hiện đã biết (standard có thể mang alen variant).
        static (bool left, bool right) Founder(DragonState parent, int i)
        {
            var locus = Catalog.Appearance[i];
            var rng = new Random(Seed(parent.Id + ":" + locus.id));
            if (parent.KnownGenes.TryGetValue(locus.id, out string known))
            {
                if (known == locus.second) return (true, true);
                if (locus.codominant && known == locus.first) return (false, false);
                if (locus.codominant && known == locus.first + "+" + locus.second) return (false, true);
            }
            bool left, right;
            do
            {
                left = rng.Next(10000) < locus.secondBp;
                right = rng.Next(10000) < locus.secondBp;
            } while (left && right && known == locus.first);
            return (left, right);
        }

        static int DrawAlleles(Random rng, DragonState parent)
        {
            int alleles = 0;
            for (int i = 0; i < Catalog.Appearance.Length; i++)
            {
                int bit = 1 << i;
                bool first = rng.Next(10000) < Catalog.AlleleBp;
                var birth = parent.Inheritance;
                if (birth != null)
                    alleles |= (first ? birth.fromA : birth.fromB) & bit;
                else
                {
                    var pair = Founder(parent, i);
                    if (first ? pair.left : pair.right) alleles |= bit;
                }
            }
            return alleles;
        }

        internal void Reveal(DragonState baby)
        {
            baby.Inheritance = this;
            baby.ElementPrimary = primary;
            baby.ElementSecondary = (string[])secondary.Clone();
            for (int i = 0; i < Catalog.Appearance.Length; i++)
            {
                var locus = Catalog.Appearance[i];
                int bit = 1 << i;
                bool both = (fromA & fromB & bit) != 0;
                bool mixed = ((fromA ^ fromB) & bit) != 0;
                baby.KnownGenes[locus.id] = both ? locus.second
                    : mixed && locus.codominant ? locus.first + "+" + locus.second : locus.first;
            }
            if (Catalog.Innate.TryGetValue(SpeciesId, out string skill))
                baby.Skills.Add(new DragonSkill { Id = skill, Innate = true, Slot = 1 });
        }
    }
}
