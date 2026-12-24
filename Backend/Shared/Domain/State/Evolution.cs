using System;
using System.Collections.Generic;
using Dravio.Domain.Fixtures;

namespace Dravio.Domain.State
{
    /// <summary>One branch a species can take. Bonuses are percent of its own stats.</summary>
    public sealed record EvolutionNode(string Id, string SpeciesId, string Branch, string Locus, int Least, int Hp, int Atk, int Def);

    /// <summary>One evolution waiting for its turn. Its price has already left the balance.</summary>
    public sealed class EvolutionOrder
    {
        public string DragonId, NodeId;
    }

    /// <summary>
    /// The first evolution of a dragon (D08-Detail, S38): one at a time on an island, four hours, no way to hurry it.
    /// Body and hunger stand still meanwhile. Level, experience, skills and size stay; a new form adds to the stats and
    /// to the level cap. Cancelling returns half and costs no attempt. Others can wait in line, paid in full, and start by themselves (§7). The speed bonus is left out: battles do not use speed yet.
    /// </summary>
    public sealed partial class Evolution
    {
        public const string StartEndpoint = "UI_evolve_confirm", CancelEndpoint = "UI_evolve_cancel", ClaimEndpoint = "UI_evolve_claim",
            QueueEndpoint = "evolve.queue", UnqueueEndpoint = "evolve.unqueue", QueueStat = "evolution_queue_slots";
        public const int BaseQueue = 1, QueueLimit = 3;
        /// <summary>Lifetime count, for the achievements that wait for it.</summary>
        const string Succeeded = "evolve_success";

        /// <summary>Whether a new evolution can start. One that runs always ends.</summary>
        public bool Enabled { get; internal set; }
        /// <summary>The dragon that is evolving, or null.</summary>
        public string DragonId;
        public string NodeId;
        public long EndAt;
        /// <summary>First come, first served. A dragon that waits lives as usual.</summary>
        public readonly List<EvolutionOrder> Orders = new List<EvolutionOrder>();
        /// <summary>Done but not yet claimed, node by dragon id: these made room for the next in line.</summary>
        public readonly Dictionary<string, string> Ready = new Dictionary<string, string>();

        /// <summary>Every form this island ever had (D20-Detail §6): releasing a dragon does not close its page of the book.</summary>
        public readonly HashSet<string> Reached = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Whether the book knows more than the living dragons can tell.</summary>
        internal bool HasMemories(IslandState s)
        {
            if (Reached.Count == 0) return false;
            var forms = Forms(s);
            foreach (string id in Reached) if (!forms.ContainsValue(id)) return true;
            return false;
        }

        public static int Capacity(IslandState s) => Math.Min(QueueLimit, BaseQueue + s.Research.Total(QueueStat));
        internal bool HasQueue => Orders.Count != 0 || Ready.Count != 0;

        internal static bool Handles(string endpoint) =>
            endpoint is StartEndpoint or CancelEndpoint or ClaimEndpoint or QueueEndpoint or UnqueueEndpoint;
        internal static EvolutionNode Of(string id) => id == null ? null : Array.Find(Nodes, n => n.Id == id);

        internal bool IsDefault(IslandState s) =>
            DragonId == null && !HasQueue && !s.Dragons.Exists(d => d.Form != null) && !s.Preserved.Exists(d => d.Form != null);

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now)
        {
            if (!s.Account.TutorialDone || endpoint is StartEndpoint or QueueEndpoint && !Enabled) return "FEATURE_LOCKED";
            var d = string.IsNullOrEmpty(target) ? null : s.Dragon(target);
            if (d == null) return "NOT_OWNED";
            string error = null;
            switch (endpoint)
            {
                case StartEndpoint:
                    error = Pay(s, d, payload, out var first);
                    if (error == null) Begin(d, first.Id, now);
                    return error;
                case QueueEndpoint:
                    if (Orders.Count >= Capacity(s)) return "QUEUE_FULL";
                    error = Pay(s, d, payload, out var next, true);
                    if (error != null) return error;
                    Orders.Add(new EvolutionOrder { DragonId = d.Id, NodeId = next.Id });
                    Advance(s, now);
                    return null;
                case UnqueueEndpoint:
                    int place = Orders.FindIndex(o => o.DragonId == d.Id);
                    if (place < 0) return "TARGET_INVALID";
                    Drop(s, place);
                    return null;
                case ClaimEndpoint:
                    if (Ready.Remove(d.Id, out string reached))
                    {
                        Give(s, d, reached);
                        return null;
                    }
                    if (DragonId != d.Id) return "TARGET_INVALID";
                    if (EndAt > now) return "NOT_READY";
                    Give(s, d, NodeId);
                    break;
                default:
                    if (Ready.ContainsKey(d.Id)) return "JOB_FINISHED";
                    if (DragonId != d.Id) return "TARGET_INVALID";
                    if (EndAt <= now) return "JOB_FINISHED";
                    s.Balances["food"] = s.Balance("food") + Food / 2;
                    s.Balances["gold"] = s.Balance("gold") + Gold / 2;
                    d.Evolving = false;
                    break;
            }
            Clear();
            Advance(s, now);
            return null;
        }

        static void Give(IslandState s, DragonState d, string node)
        {
            d.Form = node;
            s.Evolution.Reached.Add(node);
            d.Evolving = false;
            d.NextXp = DemoBattleXp.Plan(d, 0).next; // a dragon at its cap can learn again
            s.Quests.Lifetime.TryGetValue(Succeeded, out long before);
            s.Quests.Lifetime[Succeeded] = before + 1;
        }

        void Clear()
        {
            DragonId = NodeId = null;
            EndAt = 0;
        }

        void Begin(DragonState d, string node, long now)
        {
            d.Evolving = true;
            (DragonId, NodeId, EndAt) = (d.Id, node, now + Seconds);
        }

        /// <summary>Checks everything and takes the price. A dragon that is only put in line may be busy now.</summary>
        string Pay(IslandState s, DragonState d, string payload, out EvolutionNode node, bool line = false)
        {
            node = payload != null && payload.StartsWith("node=", StringComparison.Ordinal) ? Of(payload.Substring(5)) : null;
            if (node == null || node.SpeciesId != d.SpeciesId || d.Form != null) return "TARGET_INVALID";
            if (s.Account.HqLevel < Hq) return "HQ_LOCKED";
            if (!Fits(d, node)) return "NOT_READY";
            if (!line && (DragonId != null || Orders.Count != 0) || Orders.Exists(o => o.DragonId == d.Id)) return "BUSY";
            if (!line && d.Task != null || d.Evolving) return "DRAGON_BUSY";
            if (s.Balance("food") < Food || s.Balance("gold") < Gold) return "INSUFFICIENT";
            s.Balances["food"] = s.Balance("food") - Food;
            s.Balances["gold"] = s.Balance("gold") - Gold;
            return null;
        }

        static bool Fits(DragonState d, EvolutionNode node) =>
            d.Level >= Level && d.Age != AgeStage.Baby && d.Growth != null && Genome.Of(d, node.Locus) >= node.Least;

        void Drop(IslandState s, int place)
        {
            s.Balances["food"] = s.Balance("food") + Food;
            s.Balances["gold"] = s.Balance("gold") + Gold;
            Orders.RemoveAt(place);
        }

        /// <summary>When the running one makes room for the next, or 0 when nobody waits.</summary>
        internal long NextEnd() => Orders.Count == 0 ? 0 : EndAt;

        /// <summary>
        /// Starts the first in line that is free at <paramref name="at"/>. A busy dragon keeps its place and lets the
        /// next one pass (D08.37); one that has left the island gives its price back. Returns whether anything changed.
        /// </summary>
        internal bool Advance(IslandState s, long at)
        {
            if (Orders.Count == 0 || EndAt > at) return false;
            bool changed = false;
            if (DragonId != null)
            {
                Ready[DragonId] = NodeId;
                Clear();
                changed = true;
            }
            for (int i = 0; i < Orders.Count;)
            {
                var o = Orders[i];
                var d = s.Dragon(o.DragonId);
                if (d == null || d.Form != null || !Fits(d, Of(o.NodeId)))
                {
                    Drop(s, i);
                    changed = true;
                }
                else if (d.Task != null || d.Evolving) i++;
                else
                {
                    Orders.RemoveAt(i);
                    Begin(d, o.NodeId, at);
                    return true;
                }
            }
            return changed;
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
                Reached.Add(form);
            }
            var busy = DragonId == null ? null : s.Dragon(DragonId);
            IslandSnapshotCodec.Check(DragonId == null ? NodeId == null && EndAt == 0
                : busy != null && busy.Evolving && busy.Form == null && EndAt > 0 && Of(NodeId)?.SpeciesId == busy.SpeciesId);
        }

        internal void CheckQueue(IslandState s)
        {
            IslandSnapshotCodec.Check(Orders.Count <= QueueLimit);
            foreach (var o in Orders)
                IslandSnapshotCodec.Check(o.DragonId != null && Of(o.NodeId) != null && Orders.FindAll(x => x.DragonId == o.DragonId).Count == 1);
            foreach (var (id, node) in Ready)
            {
                var d = s.Dragon(id);
                IslandSnapshotCodec.Check(d != null && d.Evolving && d.Form == null && id != DragonId && Of(node)?.SpeciesId == d.SpeciesId);
            }
        }
    }
}
