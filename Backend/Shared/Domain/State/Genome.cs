using System;
using System.Collections.Generic;
using Catalog = WingsToLight.Domain.State.DemoInheritanceCatalog;

namespace WingsToLight.Domain.State
{
    public sealed class GeneStudy
    {
        public string Gene;
        public long EndAt;
    }

    /// <summary>
    /// The eight potentials of a dragon, 0 to 10 each (D07-Detail §2, §3.2), and what the player knows of its genes (§7).
    /// A bred egg draws its own; every other dragon has those of its species. A grown dragon shows its four combat
    /// potentials, and before that a range for each. The rest, and the hidden allele of a look, take a study: food and time, nothing changes in the dragon.
    /// </summary>
    public sealed class Genome
    {
        public const string StudyEndpoint = "dragon.analyze_gene", Stat = "gene_analysis_level", AllStat = "potential_analysis",
            ForecastStat = "advanced_gene_prediction", FullStat = "complete_genome_analysis", HiddenMark = ":2", RangeMark = "~";
        internal const string Calm = "calm_calm", Mixed = "calm_active", Active = "active_active";
        /// <summary>D07-Detail §7, for the first and the second level of the research.</summary>
        internal const int Food = 200, Seconds = 600;
        const int CombatGenes = 4;
        /// <summary>How wide the hint at hatching is ("4–8", D07-Detail §7).</summary>
        internal const int RangeWidth = 4;

        /// <summary>Whether new eggs draw potentials and studies can start.</summary>
        public bool Enabled { get; internal set; }
        /// <summary>Running studies by dragon id, one each.</summary>
        public readonly Dictionary<string, GeneStudy> Studies = new Dictionary<string, GeneStudy>();

        internal static int[] Of(DragonState d) => d.Inheritance?.Potential ?? Catalog.Baseline[d.SpeciesId];
        internal static int Of(DragonState d, string gene) => Of(d)[Array.IndexOf(Catalog.Potentials, gene)];

        /// <summary>1 to 5 (D07-Detail §2).</summary>
        internal static int Stars(DragonState d, string gene)
        {
            int value = Of(d, gene), stars = 1;
            while (value > Catalog.StarSteps[stars - 1]) stars++;
            return stars;
        }

        internal bool IsDefault(IslandState s)
        {
            if (Studies.Count != 0) return false;
            foreach (var d in s.Dragons) if (d.Inheritance?.Potential != null) return false;
            foreach (var d in s.Preserved) if (d.Inheritance?.Potential != null) return false;
            foreach (var e in s.Eggs) if (e.Inheritance?.Potential != null) return false;
            foreach (var j in s.Jobs) if (j.Inheritance?.Potential != null) return false;
            return true;
        }

        public static long Price(int level, int hq) =>
            (long)Math.Round(Food * level * BreedCatalog.CostEra[ResearchState.Era(hq) - 1]);

        internal string Study(IslandState s, string target, string payload, long now)
        {
            if (!Enabled || !s.Account.TutorialDone) return "FEATURE_LOCKED";
            var d = s.Dragon(target);
            if (d == null) return "NOT_OWNED";
            if (payload == null || !payload.StartsWith("gene=", StringComparison.Ordinal)) return "TARGET_INVALID";
            string gene = payload.Substring(5);
            int level = Level(d, gene);
            if (level == 0) return "TARGET_INVALID";
            if (s.Research.Total(Stat) < level) return "FEATURE_LOCKED";
            if (Studies.ContainsKey(d.Id)) return "BUSY";
            long food = Price(level, s.Account.HqLevel);
            if (s.Balance("food") < food) return "INSUFFICIENT";
            s.Balances["food"] = s.Balance("food") - food;
            Studies[d.Id] = new GeneStudy { Gene = gene, EndAt = now + Seconds * level };
            return null;
        }

        /// <summary>1 for a gene the player does not know, 2 for the hidden allele of a known dominant look, 0 when there is nothing to find.</summary>
        static int Level(DragonState d, string gene)
        {
            if (gene.EndsWith(HiddenMark, StringComparison.Ordinal))
            {
                int look = Array.FindIndex(Catalog.Appearance, a => a.id + HiddenMark == gene);
                return look >= 0 && !Catalog.Appearance[look].codominant && !d.KnownGenes.ContainsKey(gene) &&
                    d.KnownGenes.TryGetValue(Catalog.Appearance[look].id, out string seen) && seen == Catalog.Appearance[look].first ? 2 : 0;
            }
            return !d.KnownGenes.ContainsKey(gene) && (Array.IndexOf(Catalog.Potentials, gene) >= 0 ||
                Array.Exists(Catalog.Appearance, a => a.id == gene)) ? 1 : 0;
        }

        internal bool Advance(IslandState s, long now)
        {
            bool changed = false;
            foreach (string id in new List<string>(Studies.Keys))
            {
                var d = s.AnyDragon(id);
                if (d != null && Studies[id].EndAt > now) continue;
                if (d != null) Reveal(d, Studies[id].Gene);
                Studies.Remove(id);
                changed = true;
            }
            if (!Enabled) return changed;
            bool all = s.Research.Total(AllStat) > 0, full = s.Research.Total(FullStat) > 0; // D12: a grown dragon hides no potential, then nothing at all
            foreach (var herd in new[] { s.Dragons, s.Preserved })
                foreach (var d in herd)
                {
                    changed |= Hint(d);
                    changed |= Temper(s, d);
                    if (d.Age != AgeStage.Adult) continue;
                    // Without potentials of its own nothing about it is a secret.
                    int open = d.Inheritance?.Potential == null || all ? Catalog.Potentials.Length : CombatGenes;
                    for (int i = 0; i < open; i++)
                        if (!d.KnownGenes.ContainsKey(Catalog.Potentials[i]))
                        {
                            Reveal(d, Catalog.Potentials[i]);
                            changed = true;
                        }
                    if (!full) continue;
                    foreach (var look in Catalog.Appearance)
                        foreach (string gene in new[] { look.id, look.id + HiddenMark }) // the look first: it tells whether another allele can hide
                            if (Level(d, gene) != 0)
                            {
                                Reveal(d, gene);
                                changed = true;
                            }
                }
            return changed;
        }

        /// <summary>A range around every potential of its own the player does not know yet. Drawn once, so watching it tells nothing more.</summary>
        static bool Hint(DragonState d)
        {
            if (d.Inheritance?.Potential == null) return false;
            bool changed = false;
            for (int i = 0; i < Catalog.Potentials.Length; i++)
            {
                string gene = Catalog.Potentials[i];
                if (d.KnownGenes.ContainsKey(gene) || d.KnownGenes.ContainsKey(gene + RangeMark)) continue;
                int low = Math.Clamp(Of(d)[i] - Fixtures.DemoBattle.Draw(RangeWidth + 1), 0, 10 - RangeWidth);
                d.KnownGenes[gene + RangeMark] = FormattableString.Invariant($"{low}-{low + RangeWidth}");
                changed = true;
            }
            return changed;
        }

        /// <summary>
        /// Personality (D07.18): one allele from each parent, both show, so the pair is its own record and nothing is hidden.
        /// Seen from birth and only for looks: no number anywhere depends on it.
        /// </summary>
        static bool Temper(IslandState s, DragonState d)
        {
            bool changed = false;
            foreach (string gene in Catalog.Tempers)
            {
                if (d.KnownGenes.ContainsKey(gene)) continue;
                int active = 0;
                for (int i = 0; i < 2; i++)
                {
                    // A founder, or a parent released before the egg hatched, gives what founders carry.
                    var parent = d.ParentIds?.Length == 2 && !string.IsNullOrEmpty(d.ParentIds[i]) ? s.AnyDragon(d.ParentIds[i]) : null;
                    if (parent != null) Temper(s, parent);
                    int chance = parent == null ? Catalog.ActiveBp : parent.KnownGenes[gene] switch
                    {
                        Calm => 0,
                        Active => 10000,
                        _ => Catalog.AlleleBp,
                    };
                    if (Fixtures.DemoBattle.Draw(10000) < chance) active++;
                }
                d.KnownGenes[gene] = active == 0 ? Calm : active == 1 ? Mixed : Active;
                changed = true;
            }
            return changed;
        }

        static void Reveal(DragonState d, string gene)
        {
            int at = Array.IndexOf(Catalog.Potentials, gene);
            d.KnownGenes.Remove(gene + RangeMark);
            d.KnownGenes[gene] = at >= 0 ? Of(d)[at].ToString(System.Globalization.CultureInfo.InvariantCulture)
                : gene.EndsWith(HiddenMark, StringComparison.Ordinal) ? DemoInheritance.Hidden(d, gene.Substring(0, gene.Length - HiddenMark.Length))
                : DemoInheritance.Look(d, gene);
        }

        internal void Check(IslandState s)
        {
            foreach (var (id, study) in Studies)
                IslandSnapshotCodec.Check(study != null && study.EndAt > 0 && s.AnyDragon(id) != null && !string.IsNullOrEmpty(study.Gene));
        }
    }
}
