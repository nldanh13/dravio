using System;
using System.Collections.Generic;
using Dravio.Domain.Fixtures;

namespace Dravio.Domain.State
{
    /// <summary>
    /// One form a species can take. <c>From</c> is the form before it, null for the body it hatched with. Bonuses are percent
    /// of its own stats and add up along the branch (D08-Detail §4.1).
    /// </summary>
    public sealed record EvolutionNode(string Id, string SpeciesId, string From, int Tier, string Branch, string Locus, int Least, int Hp, int Atk, int Def);

    /// <summary>What every evolution of a tier asks for. <c>Skill</c> is the level one learned skill must have.</summary>
    public sealed record EvolutionTier(int Hq, int Level, AgeStage Age, int Skill, int Seconds, int Food, int Gold, int Crystal, string Item, int Items);

    /// <summary>One evolution waiting for its turn. Its price has already left the balance.</summary>
    public sealed class EvolutionOrder
    {
        public string DragonId, NodeId;
    }

    /// <summary>
    /// The first three evolutions of a dragon (D08-Detail, S38): one at a time on an island, no way to hurry it.
    /// Body and hunger stand still meanwhile. Level, experience, skills and size stay; a new form adds to the stats and
    /// to the level cap. Cancelling returns half of the resources and the whole item, and costs no attempt. Others can wait in line, paid in full, and start by themselves (§7). The speed bonus is left out: battles do not use speed yet.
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
        /// <summary>Whether the second tier can start as well.</summary>
        public bool SecondEnabled { get; internal set; }
        /// <summary>Whether the third tier can start as well.</summary>
        public bool ThirdEnabled { get; internal set; }
        /// <summary>First-time gifts for the book (D08-Detail §8). A form reached while this was off stays without one.</summary>
        public bool RewardsEnabled { get; internal set; }
        /// <summary>Dragons whose line may take a third form. Only the player's copy fills it; the server asks <see cref="Descends"/>.</summary>
        public readonly HashSet<string> Heirs = new HashSet<string>(StringComparer.Ordinal);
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

        internal static EvolutionTier TierOf(string id) => Tiers[Of(id).Tier - 1];
        /// <summary>How many times a dragon has evolved.</summary>
        internal static int Steps(DragonState d) => Of(d.Form)?.Tier ?? 0;

        /// <summary>Percent a form adds to the body, with the forms before it.</summary>
        internal static (int hp, int atk, int def) Bonus(string form)
        {
            var (hp, atk, def) = (0, 0, 0);
            for (var node = Of(form); node != null; node = Of(node.From))
                (hp, atk, def) = (hp + node.Hp, atk + node.Atk, def + node.Def);
            return (hp, atk, def);
        }

        /// <summary>Moves the price of a form: -2 halves take it, 1 gives half of it back.</summary>
        static void Move(IslandState s, string form, int halves)
        {
            var tier = TierOf(form);
            foreach (var (id, amount) in new[] { ("food", tier.Food), ("gold", tier.Gold), ("crystal", tier.Crystal) })
                if (amount != 0) s.Balances[id] = s.Balance(id) + amount / 2 * halves;
            // An item cannot be halved: it always comes back whole.
            if (tier.Items != 0) s.Inventory[tier.Item] = Held(s, tier.Item) + Math.Sign(halves) * tier.Items;
        }

        static long Held(IslandState s, string item) => s.Inventory.TryGetValue(item, out long n) ? n : 0;

        /// <summary>Whether an ancestor reached the second tier before its egg was laid, or it carries the ancient gene.</summary>
        internal static bool Descends(DragonState d) => d.Inheritance is { } birth && (birth.Proof != 0 || birth.Ancient);

        internal static HashSet<string> HeirsOf(IslandState s)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var herd in new[] { s.Dragons, s.Preserved })
                foreach (var d in herd)
                    if (Descends(d)) ids.Add(d.Id);
            return ids;
        }

        internal bool IsDefault(IslandState s) =>
            DragonId == null && !HasQueue && !s.Dragons.Exists(d => d.Form != null) && !s.Preserved.Exists(d => d.Form != null);

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now, List<QuestReward> prizes, Dictionary<string, long> lessons)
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
                        Give(s, d, reached, now, prizes, lessons);
                        return null;
                    }
                    if (DragonId != d.Id) return "TARGET_INVALID";
                    if (EndAt > now) return "NOT_READY";
                    Give(s, d, NodeId, now, prizes, lessons);
                    break;
                default:
                    if (Ready.ContainsKey(d.Id)) return "JOB_FINISHED";
                    if (DragonId != d.Id) return "TARGET_INVALID";
                    if (EndAt <= now) return "JOB_FINISHED";
                    Move(s, NodeId, 1);
                    var paid = TierOf(NodeId);
                    s.History.Refund(now, EconomyHistory.Evolve, NodeId, 0, new[] { ("food", paid.Food / 2L), ("gold", paid.Gold / 2L), ("crystal", paid.Crystal / 2L) });
                    d.Evolving = false;
                    break;
            }
            Clear();
            Advance(s, now);
            return null;
        }

        static void Give(IslandState s, DragonState d, string node, long now, List<QuestReward> prizes, Dictionary<string, long> lessons)
        {
            var reached = s.Evolution.Reached;
            bool newForm = !reached.Contains(node), newTier = true;
            foreach (string id in reached) newTier &= Of(id).Tier != Of(node).Tier;
            d.Form = node;
            s.Memories.Evolve(d, now);
            reached.Add(node);
            d.Evolving = false;
            d.NextXp = DemoBattleXp.Plan(d, 0).next; // a dragon at its cap can learn again
            s.Quests.Lifetime.TryGetValue(Succeeded, out long before);
            s.Quests.Lifetime[Succeeded] = before + 1;
            if (!s.Evolution.RewardsEnabled) return;
            if (newForm)
            {
                prizes.Add(new QuestReward { Type = QuestReward.Kind.Item, Id = FormItem, Qty = FormItems });
                // Counted after the change: the new form has just raised the level cap.
                int credit = DemoBattleXp.Plan(d, FormXp[Of(node).Tier - 1]).credit;
                if (credit > 0) lessons[d.Id] = credit;
            }
            if (newTier) prizes.Add(new QuestReward { Type = QuestReward.Kind.Item, Id = TierItem, Qty = TierItems });
        }

        void Clear()
        {
            DragonId = NodeId = null;
            EndAt = 0;
        }

        void Begin(DragonState d, string node, long now)
        {
            d.Evolving = true;
            (DragonId, NodeId, EndAt) = (d.Id, node, now + TierOf(node).Seconds);
        }

        /// <summary>Checks everything and takes the price. A dragon that is only put in line may be busy now.</summary>
        string Pay(IslandState s, DragonState d, string payload, out EvolutionNode node, bool line = false)
        {
            node = payload != null && payload.StartsWith("node=", StringComparison.Ordinal) ? Of(payload.Substring(5)) : null;
            if (node == null || node.SpeciesId != d.SpeciesId || d.Form != node.From) return "TARGET_INVALID";
            if (node.Tier > 1 && !SecondEnabled || node.Tier > 2 && !ThirdEnabled) return "FEATURE_LOCKED";
            var tier = TierOf(node.Id);
            if (s.Account.HqLevel < tier.Hq) return "HQ_LOCKED";
            if (!Fits(d, node)) return "NOT_READY";
            if (!line && (DragonId != null || Orders.Count != 0) || Orders.Exists(o => o.DragonId == d.Id)) return "BUSY";
            if (!line && d.Task != null || d.Evolving) return "DRAGON_BUSY";
            if (s.Balance("food") < tier.Food || s.Balance("gold") < tier.Gold || s.Balance("crystal") < tier.Crystal) return "INSUFFICIENT";
            if (Held(s, tier.Item ?? "") < tier.Items) return "ITEM_MISSING";
            Move(s, node.Id, -2);
            return null;
        }

        static bool Fits(DragonState d, EvolutionNode node)
        {
            var tier = TierOf(node.Id);
            return d.Level >= tier.Level && d.Age >= tier.Age && d.Growth != null && (node.Locus == null || Genome.Of(d, node.Locus) >= node.Least) &&
                (tier.Skill == 0 || d.Skills.Exists(k => k.Level >= tier.Skill)) && (node.Tier < 3 || Descends(d));
        }

        void Drop(IslandState s, int place)
        {
            Move(s, Orders[place].NodeId, 2);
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
                if (d == null || d.Form != Of(o.NodeId).From || !Fits(d, Of(o.NodeId)))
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
                : busy != null && busy.Evolving && EndAt > 0 && Follows(NodeId, busy));
        }

        static bool Follows(string id, DragonState d)
        {
            var node = Of(id);
            return node != null && node.SpeciesId == d.SpeciesId && node.From == d.Form;
        }

        internal void CheckQueue(IslandState s)
        {
            IslandSnapshotCodec.Check(Orders.Count <= QueueLimit);
            foreach (var o in Orders)
                IslandSnapshotCodec.Check(o.DragonId != null && Of(o.NodeId) != null && Orders.FindAll(x => x.DragonId == o.DragonId).Count == 1);
            foreach (var (id, node) in Ready)
            {
                var d = s.Dragon(id);
                IslandSnapshotCodec.Check(d != null && d.Evolving && id != DragonId && Follows(node, d));
            }
        }
    }
}
