using System;
using System.Collections.Generic;
using Dravio.Domain.Fixtures;

namespace Dravio.Domain.State
{
    /// <summary>One branch a species can take. Bonuses are percent of its own stats.</summary>
    public sealed record EvolutionNode(string Id, string SpeciesId, string Branch, string Locus, int Least, int Hp, int Atk, int Def);

    /// <summary>
    /// The first evolution of a dragon (D08-Detail, S38): one at a time on an island, four hours, no way to hurry it.
    /// Body and hunger stand still meanwhile. Level, experience, skills and size stay; a new form adds to the stats and
    /// to the level cap. Cancelling returns half and costs no attempt. The speed bonus is left out: battles do not use speed yet.
    /// </summary>
    public sealed partial class Evolution
    {
        public const string StartEndpoint = "UI_evolve_confirm", CancelEndpoint = "UI_evolve_cancel", ClaimEndpoint = "UI_evolve_claim";
        /// <summary>Lifetime count, for the achievements that wait for it.</summary>
        const string Succeeded = "evolve_success";

        /// <summary>Whether a new evolution can start. One that runs always ends.</summary>
        public bool Enabled { get; internal set; }
        /// <summary>The dragon that is evolving, or null.</summary>
        public string DragonId;
        public string NodeId;
        public long EndAt;

        internal static bool Handles(string endpoint) => endpoint is StartEndpoint or CancelEndpoint or ClaimEndpoint;
        internal static EvolutionNode Of(string id) => id == null ? null : Array.Find(Nodes, n => n.Id == id);

        internal bool IsDefault(IslandState s) =>
            DragonId == null && !s.Dragons.Exists(d => d.Form != null) && !s.Preserved.Exists(d => d.Form != null);

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now)
        {
            if (!s.Account.TutorialDone || endpoint == StartEndpoint && !Enabled) return "FEATURE_LOCKED";
            var d = string.IsNullOrEmpty(target) ? null : s.Dragon(target);
            if (d == null) return "NOT_OWNED";
            if (endpoint == StartEndpoint) return Start(s, d, payload, now);
            if (DragonId != d.Id) return "TARGET_INVALID";
            if (endpoint == CancelEndpoint)
            {
                if (EndAt <= now) return "JOB_FINISHED";
                s.Balances["food"] = s.Balance("food") + Food / 2;
                s.Balances["gold"] = s.Balance("gold") + Gold / 2;
            }
            else
            {
                if (EndAt > now) return "NOT_READY";
                d.Form = NodeId;
                d.NextXp = DemoBattleXp.Plan(d, 0).next; // a dragon at its cap can learn again
                s.Quests.Lifetime.TryGetValue(Succeeded, out long before);
                s.Quests.Lifetime[Succeeded] = before + 1;
            }
            d.Evolving = false;
            DragonId = NodeId = null;
            EndAt = 0;
            return null;
        }

        string Start(IslandState s, DragonState d, string payload, long now)
        {
            var node = payload != null && payload.StartsWith("node=", StringComparison.Ordinal) ? Of(payload.Substring(5)) : null;
            if (node == null || node.SpeciesId != d.SpeciesId || d.Form != null) return "TARGET_INVALID";
            if (s.Account.HqLevel < Hq) return "HQ_LOCKED";
            if (d.Level < Level || d.Age == AgeStage.Baby || d.Growth == null || Genome.Of(d, node.Locus) < node.Least) return "NOT_READY";
            if (DragonId != null) return "BUSY";
            if (d.Task != null || d.Evolving) return "DRAGON_BUSY";
            if (s.Balance("food") < Food || s.Balance("gold") < Gold) return "INSUFFICIENT";
            s.Balances["food"] = s.Balance("food") - Food;
            s.Balances["gold"] = s.Balance("gold") - Gold;
            d.Evolving = true;
            (DragonId, NodeId, EndAt) = (d.Id, node.Id, now + Seconds);
            return null;
        }

        /// <summary>Forms by dragon id, as they are saved.</summary>
        internal static Dictionary<string, string> Forms(IslandState s)
        {
            var forms = new Dictionary<string, string>();
            foreach (var herd in new[] { s.Dragons, s.Preserved })
                foreach (var d in herd)
                    if (d.Form != null) forms[d.Id] = d.Form;
            return forms;
        }

        internal void Restore(IslandState s, Dictionary<string, string> forms)
        {
            foreach (var (id, form) in forms)
            {
                var d = s.AnyDragon(id);
                IslandSnapshotCodec.Check(d != null && Of(form)?.SpeciesId == d.SpeciesId);
                d.Form = form;
            }
            var busy = DragonId == null ? null : s.Dragon(DragonId);
            IslandSnapshotCodec.Check(DragonId == null ? NodeId == null && EndAt == 0
                : busy != null && busy.Evolving && busy.Form == null && EndAt > 0 && Of(NodeId)?.SpeciesId == busy.SpeciesId);
        }
    }
}
