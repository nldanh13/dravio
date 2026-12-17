using Dravio.Core.Network;

namespace Dravio.Domain.Presenters
{
    // Spendable food excludes reservations. A draft can quote its wallet
    // impact, never XP, satiety, or the outcome of the server's history check.
    public readonly struct LocalFeedBudget
    {
        public long? Available { get; }
        public long? Remaining { get; }
        public long? Shortage { get; }

        public LocalFeedBudget(SliceSnapshot snapshot, long quantity) : this()
        {
            var cost = LocalDragonCarePresentation.Cost(snapshot, quantity);
            if (!cost.Known) return;
            Available = cost.Available;
            if (quantity < 1 || quantity > SessionBarrier.MaxWireInteger) return;
            if (cost.Enough) Remaining = cost.Available - quantity;
            else Shortage = quantity - cost.Available;
        }
    }
}
