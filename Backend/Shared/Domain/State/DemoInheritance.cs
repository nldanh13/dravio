using System;
using System.Collections.Generic;
using Catalog = WingsToLight.Domain.State.DemoInheritanceCatalog;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// Kết quả khóa ở máy chủ lúc bắt đầu lai (D07 §3). Không gắn vào wire hoặc ViewModel.
    /// Mỗi bit tương ứng một locus ngoại hình trong catalog. Hai bộ alen chỉ lưu trên máy chủ.
    /// </summary>
    internal sealed partial class DemoInheritance
    {
        internal readonly string SpeciesId, Rarity;
        readonly string primary;
        readonly string[] secondary;
        readonly string[] grandparents;
        readonly int fromA, fromB;
        /// <summary>Its eight potentials in catalog order, or null for those of its species.</summary>
        internal readonly int[] Potential;
        /// <summary>1 when a parent had reached the second evolution as the egg was laid, 2 when a grandparent had, else 0. Never changes later.</summary>
        internal readonly int Proof;
        /// <summary>The ancient gene (lineage_rules.json): it gives no strength, it only opens the third evolution.</summary>
        internal readonly bool Ancient;

        // Reproducible, offline test data only.
        internal DemoInheritance(string requestId, DragonState a, DragonState b, BreedCatalog breed, bool potential = false, Func<string, DragonState> find = null)
            : this(new Random(Seed("breed:" + requestId)).Next, a, b, breed, potential, find) { }

        internal DemoInheritance(Func<int, int> draw, DragonState a, DragonState b, BreedCatalog breed, bool potential = false, Func<string, DragonState> find = null)
        {
            int roll = draw(10000);
            foreach (var (id, bp) in breed.Outcomes(a.SpeciesId, b.SpeciesId))
                if ((roll -= bp) < 0) { SpeciesId = id; break; }

            int[] weights = RarityWeights(a, b);
            roll = draw(10000);
            for (int i = 0; i < weights.Length; i++)
                if ((roll -= weights[i]) < 0) { Rarity = SpeciesCatalog.Rarities[i]; break; }
            if (SpeciesId == null || Rarity == null) throw new InvalidOperationException("Invalid Demo breeding weights");

            primary = draw(10000) < Catalog.PrimaryBp ? a.ElementPrimary : b.ElementPrimary;
            secondary = SecondaryElements(draw, a, b, primary);
            fromA = DrawAlleles(draw, a);
            fromB = DrawAlleles(draw, b);
            var ids = new List<string>();
            if (a.ParentIds != null) ids.AddRange(a.ParentIds);
            if (b.ParentIds != null) ids.AddRange(b.ParentIds);
            grandparents = ids.ToArray();
            if (potential) Potential = DrawPotential(draw, Genome.Of(a), Genome.Of(b), Catalog.Budgets[SpeciesCatalog.RarityIndex(Rarity)]);
            static bool Reached(DragonState d) => d != null && Evolution.Steps(d) >= 2;
            // A released grandparent is known by the proof it left in its child.
            Proof = Reached(a) || Reached(b) ? 1
                : a.Inheritance?.Proof == 1 || b.Inheritance?.Proof == 1 || Array.Exists(grandparents, id => !string.IsNullOrEmpty(id) && Reached(find?.Invoke(id))) ? 2 : 0;
            // Drawn last, and only where it can happen, so the other draws of an egg stay the same.
            foreach (var d in new[] { a, b })
                if (d.Inheritance?.Ancient == true && draw(10000) < Evolution.AncientInheritBp) Ancient = true;
            if (Proof == 1 && !Ancient) Ancient = draw(10000) < Evolution.AncientNewBp;
        }

        /// <summary>Around the average of both parents, then within the budget of the rarity (D07-Detail §3.2).</summary>
        static int[] DrawPotential(Func<int, int> draw, int[] a, int[] b, int budget)
        {
            const int Fine = 1000000;
            var child = new int[a.Length];
            int sum = 0;
            for (int i = 0; i < child.Length; i++)
            {
                double normal = Math.Sqrt(-2 * Math.Log((draw(Fine) + 1.0) / Fine)) * Math.Cos(2 * Math.PI * draw(Fine) / Fine);
                int value = (int)Math.Floor((a[i] + b[i]) / 2.0 + normal * Catalog.SigmaTenths / 10 + 0.5);
                sum += child[i] = Math.Max(0, Math.Min(10, value));
            }
            for (; sum > budget; sum--)
            {
                int top = 0;
                for (int i = 1; i < child.Length; i++) if (child[i] > child[top]) top = i;
                child[top]--;
            }
            return child;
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

        static string[] SecondaryElements(Func<int, int> draw, DragonState a, DragonState b, string primary)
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
                if (draw(10000) < Catalog.SecondaryBp && result.Count < Catalog.MaxSecondary) result.Add(id);
            return result.ToArray();
        }

        // A new founder's ID contains a client request ID, so never use it as a
        // seed. Sample both alleles at hatch and persist them across all matings.
        internal static DemoInheritance NewFounder(DragonState dragon, Func<int, int> draw)
        {
            int left = 0, right = 0;
            for (int i = 0; i < Catalog.Appearance.Length; i++)
            {
                var pair = Founder(dragon, i, draw);
                if (pair.left) left |= 1 << i;
                if (pair.right) right |= 1 << i;
            }
            return new DemoInheritance(dragon.SpeciesId, dragon.Rarity, dragon.ElementPrimary,
                dragon.ElementSecondary ?? Array.Empty<string>(), Array.Empty<string>(), left, right);
        }

        // Rồng gốc của fixture và hồ sơ cũ chỉ có kiểu hình. Lấy mẫu một cặp cố định theo trọng số gốc,
        // có điều kiện theo biểu hiện đã biết (standard có thể mang alen variant).
        static (bool left, bool right) Founder(DragonState parent, int i, Func<int, int> draw = null)
        {
            var locus = Catalog.Appearance[i];
            if (draw == null) draw = new Random(Seed(parent.Id + ":" + locus.id)).Next;
            if (parent.KnownGenes.TryGetValue(locus.id, out string known))
            {
                if (known == locus.second) return (true, true);
                if (locus.codominant && known == locus.first) return (false, false);
                if (locus.codominant && known == locus.first + "+" + locus.second) return (false, true);
            }
            bool left, right;
            do
            {
                left = draw(10000) < locus.secondBp;
                right = draw(10000) < locus.secondBp;
            } while (left && right && known == locus.first);
            return (left, right);
        }

        static int DrawAlleles(Func<int, int> draw, DragonState parent)
        {
            int alleles = 0;
            for (int i = 0; i < Catalog.Appearance.Length; i++)
            {
                int bit = 1 << i;
                bool first = draw(10000) < Catalog.AlleleBp;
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

        static string Expressed(int i, bool left, bool right)
        {
            var locus = Catalog.Appearance[i];
            return left && right ? locus.second
                : left != right && locus.codominant ? locus.first + "+" + locus.second : locus.first;
        }

        static (bool left, bool right) Pair(DragonState d, string gene, out int i)
        {
            i = Array.FindIndex(Catalog.Appearance, a => a.id == gene);
            int bit = 1 << i;
            return d.Inheritance is { } birth ? ((birth.fromA & bit) != 0, (birth.fromB & bit) != 0) : Founder(d, i);
        }

        /// <summary>What shows of this look.</summary>
        internal static string Look(DragonState d, string gene)
        {
            var (left, right) = Pair(d, gene, out int i);
            return Expressed(i, left, right);
        }

        /// <summary>The other allele behind a dominant look: the same one, or the recessive one it can pass on.</summary>
        internal static string Hidden(DragonState d, string gene)
        {
            var (left, right) = Pair(d, gene, out int i);
            return left || right ? Catalog.Appearance[i].second : Catalog.Appearance[i].first;
        }

        internal void Reveal(DragonState baby)
        {
            baby.Inheritance = this;
            baby.ElementPrimary = primary;
            baby.ElementSecondary = (string[])secondary.Clone();
            for (int i = 0; i < Catalog.Appearance.Length; i++)
            {
                int bit = 1 << i;
                baby.KnownGenes[Catalog.Appearance[i].id] = Expressed(i, (fromA & bit) != 0, (fromB & bit) != 0);
            }
            if (Catalog.Innate.TryGetValue(SpeciesId, out string skill))
                baby.Skills.Add(new DragonSkill { Id = skill, Innate = true, Slot = 1 });
        }
    }
}
