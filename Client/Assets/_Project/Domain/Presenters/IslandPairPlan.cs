using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.State;
using Dragon = Dravio.Core.Network.SliceSnapshot.DragonRow;

namespace Dravio.Domain.Presenters
{
    public enum IslandPairIssue { None, Missing, Unknown, Same, Family, Age, Busy, Hungry, Tired, Health }

    // The local read has no lifetime Codex or list of preserved individuals.
    // Only an active dragon or an identified stored egg discloses a species.
    public sealed class IslandSpeciesCard
    {
        public string SpeciesId { get; }
        public string FamilyId { get; }
        public SpeciesDef Def { get; }
        public bool Known => Def != null;
        public int ActiveCount { get; }
        public int EggCount { get; }
        public string DragonId { get; }
        public string EggId { get; }
        public string StageId { get; }
        public string QuestId { get; }
        public int RequiredHq { get; }
        public bool QuestVisible { get; }
        public bool QuestClaimable { get; }
        public bool QuestClaimed { get; }

        internal IslandSpeciesCard(SpeciesDef species, SliceSnapshot read)
        {
            SpeciesId = species.Id;
            FamilyId = species.FamilyId;
            foreach (var dragon in read.ActiveDragons)
                if (dragon.SpeciesId == SpeciesId) { DragonId ??= dragon.Id; ActiveCount++; }
            foreach (var egg in read.Eggs)
                if (egg.SpeciesId == SpeciesId) { EggId ??= egg.Id; EggCount++; }
            if (ActiveCount > 0 || EggCount > 0) Def = species;

            // These are acquisition routes, never a claim that the previous
            // stage was won, that the player can fight, or that a grant is due.
            var rules = P1Rules.Default;
            bool Awards(QuestReward reward) => reward.Type == QuestReward.Kind.Egg && reward.Id == SpeciesId && reward.Qty > 0;
            if (BattleSelection.IsStage(species.Source))
            {
                var stage = rules.Pve.Get(species.Source);
                if (stage?.FirstWin?.Any(Awards) != true) return;
                StageId = stage.Id;
                RequiredHq = stage.UnlockHq;
                return;
            }
            var quest = rules.Quests.Get(species.Source);
            if (quest?.Tab != QuestTab.Main || quest.Rewards?.Any(Awards) != true) return;
            QuestId = quest.Id;
            if (quest.Event == "hq_level") RequiredHq = (int)quest.Threshold;
            var row = read.Quests.FirstOrDefault(q => q.Id == QuestId && q.PeriodId == "lifetime");
            QuestVisible = row != null;
            QuestClaimed = row?.Claimed == true;
            QuestClaimable = row?.Claimable == true && !QuestClaimed;
        }
    }

    // S37 local planning. Kinship, breeding cooldowns and held egg spaces
    // aren't on the 015 wire. None means only that the visible checks pass.
    // No preview ID, command, timer or authority over inventory lives here.
    public sealed class IslandPairPlan
    {
        string _uid;
        long _epoch;
        IslandSpeciesCard[] _species = Array.Empty<IslandSpeciesCard>();
        public IReadOnlyList<Dragon> Dragons { get; private set; } = Array.Empty<Dragon>();
        public Dragon A { get; private set; }
        public Dragon B { get; private set; }
        public IslandPairIssue Issue => Check(A, B);
        public IReadOnlyList<(string species, int bp)> Outcomes { get; private set; } = Array.Empty<(string, int)>();

        public IEnumerable<IslandSpeciesCard> Species(string familyId = null) =>
            _species.Where(card => familyId == null || card.FamilyId == familyId);

        // Rebind by identity, never by row index or species. The host only
        // passes detached, validated GameState reads after boot.
        public void Reconcile(SliceSnapshot read)
        {
            if (read?.ServerReady != true || read.ConfigVersion != 1 || string.IsNullOrEmpty(read.Uid) ||
                read.Epoch < 1 || read.CompletedSteps?.Length != 11 || read.HqLevel < 1 ||
                read.ActiveDragons == null || read.Eggs == null || read.Quests == null)
            {
                Clear();
                Dragons = Array.Empty<Dragon>();
                _species = Array.Empty<IslandSpeciesCard>();
                _uid = null;
                return;
            }
            if (_uid != read.Uid || _epoch != read.Epoch) Clear();
            _uid = read.Uid;
            _epoch = read.Epoch;
            Dragons = Array.AsReadOnly(read.ActiveDragons);
            _species = P1Rules.Default.Species.All.Select(def => new IslandSpeciesCard(def, read)).ToArray();
            var first = Find(A?.Id);
            var second = Find(B?.Id);
            Set(first ?? second, first != null && Compatible(first, second) ? second : null);
        }

        Dragon Find(string id) => string.IsNullOrWhiteSpace(id) ? null :
            Dragons.FirstOrDefault(d => d.Id == id && Check(d) != IslandPairIssue.Unknown);

        static bool Compatible(Dragon a, Dragon b)
        {
            if (a == null || b == null || a.Id == b.Id) return false;
            var rules = P1Rules.Default;
            var first = rules.Species.Get(a.SpeciesId);
            var second = rules.Species.Get(b.SpeciesId);
            return first != null && second != null && first.FamilyId == second.FamilyId &&
                rules.Breed.Outcomes(first.Id, second.Id) != null;
        }

        public static IslandPairIssue Check(Dragon dragon)
        {
            if (dragon == null) return IslandPairIssue.Missing;
            if (string.IsNullOrWhiteSpace(dragon.Id) || P1Rules.Default.Species.Get(dragon.SpeciesId) == null ||
                string.IsNullOrEmpty(dragon.Activity) ||
                dragon.HealthMilli < 0 || dragon.HealthMilli > 100000 ||
                dragon.EnergyMilli < 0 || dragon.EnergyMilli > 100000 ||
                dragon.SatietyMilli < 0 || dragon.SatietyMilli > 100000) return IslandPairIssue.Unknown;
            if (dragon.Age == "baby" || dragon.Age == "juvenile") return IslandPairIssue.Age;
            if (dragon.Age != "adult") return IslandPairIssue.Unknown;
            if (dragon.Activity != "idle") return IslandPairIssue.Busy;
            if (dragon.SatietyMilli < BreedCatalog.MinSatiety * 1000) return IslandPairIssue.Hungry;
            if (dragon.EnergyMilli < BreedCatalog.MinEnergy * 1000) return IslandPairIssue.Tired;
            if (dragon.HealthMilli < BreedCatalog.MinHealth * 1000) return IslandPairIssue.Health;
            return IslandPairIssue.None;
        }

        public static IslandPairIssue Check(Dragon a, Dragon b)
        {
            if (a == null || b == null) return IslandPairIssue.Missing;
            if (a.Id == b.Id) return IslandPairIssue.Same;
            var first = Check(a);
            var second = Check(b);
            if (first == IslandPairIssue.Unknown || second == IslandPairIssue.Unknown) return IslandPairIssue.Unknown;
            if (!Compatible(a, b)) return IslandPairIssue.Family;
            return first == IslandPairIssue.None ? second : first;
        }

        void Set(Dragon a, Dragon b)
        {
            A = a;
            B = b;
            // A species comparison remains meaningful before adulthood.
            Outcomes = b == null ? Array.Empty<(string, int)>() :
                Array.AsReadOnly(P1Rules.Default.Breed.Outcomes(a.SpeciesId, b.SpeciesId));
        }

        public void Clear() => Set(null, null);

        public bool Pick(string dragonId)
        {
            var dragon = Find(dragonId);
            if (dragon == null) return false;
            if (A == dragon) Set(B, null);
            else if (B == dragon) Set(A, null);
            else if (A == null) Set(dragon, null);
            else if (Compatible(A, dragon)) Set(A, dragon);
            else return false;
            return true;
        }

        // Prefer pairs with fewer visible blockers. Keep an explicit first
        // choice and break ties in server order, independent of rarity or genes.
        public bool Suggest()
        {
            Dragon first = null, second = null;
            int best = -1;
            for (int i = 0; i < Dragons.Count; ++i)
            {
                var a = Dragons[i];
                if (A != null && A != a) continue;
                var left = Check(a);
                if (left == IslandPairIssue.Unknown) continue;
                for (int j = A == null ? i + 1 : 0; j < Dragons.Count; ++j)
                {
                    var b = Dragons[j];
                    if (!Compatible(a, b)) continue;
                    var right = Check(b);
                    if (right == IslandPairIssue.Unknown) continue;
                    int score = (left == IslandPairIssue.None ? 1 : 0) + (right == IslandPairIssue.None ? 1 : 0);
                    if (score <= best) continue;
                    first = a;
                    second = b;
                    best = score;
                    if (best == 2) { Set(first, second); return true; }
                }
            }
            if (first == null) return false;
            Set(first, second);
            return true;
        }
    }
}
