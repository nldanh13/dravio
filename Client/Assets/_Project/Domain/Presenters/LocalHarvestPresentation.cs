using System.Linq;
using Dravio.Core.Network;

namespace Dravio.Domain.Presenters
{
    // The island already shows the prior building. Only fly an event that
    // links that exact selection to this read and its single, verified grant.
    public static class LocalHarvestPresentation
    {
        public static bool Matches(LocalP1Command sent, SliceSnapshot shown, SliceSnapshot current,
            LocalActionReceipt action, RewardReceipt reward)
        {
            if (sent?.Action != LocalP1Action.CollectBuilding || sent.ConfigVersion != 1 ||
                string.IsNullOrWhiteSpace(sent.TargetId) || shown?.Buildings == null ||
                sent.Check(shown, true) != LocalP1Block.None ||
                current?.ServerReady != true || current.CompletedSteps?.Length != 11 ||
                current.Uid != sent.Uid || current.Epoch != sent.Epoch || current.ConfigVersion != sent.ConfigVersion ||
                current.Revision <= sent.Revision || current.AsOfMilliseconds < sent.AsOfMilliseconds ||
                action?.Committed != true || action.Endpoint != sent.Endpoint || !action.Matches(current) ||
                action.Epoch != current.Epoch || action.Revision != current.Revision ||
                reward?.Endpoint != action.Endpoint || reward.RequestId != action.RequestId ||
                reward.Revision != action.Revision || reward.Entries?.Length != 1) return false;

            var entry = reward.Entries[0];
            if (entry?.Kind != "resource" || entry.BuildingId != sent.TargetId ||
                entry.Amount <= 0 || entry.Amount > SessionBarrier.MaxWireInteger) return false;

            var prior = shown.Buildings.First(b => b.Id == sent.TargetId);
            var now = current.Buildings?.FirstOrDefault(b => b?.Id == sent.TargetId);
            // A producer may accrue more between tap and commit. Never derive
            // the gain from its old buffer, a wallet delta, or elapsed time.
            return now != null && now.DefinitionId == prior.DefinitionId && now.X == prior.X && now.Y == prior.Y &&
                now.Rotation == prior.Rotation && entry.Id == prior.BufferResource && entry.Id == now.BufferResource &&
                LocalConstructionPresentation.IsProducer(current, now);
        }
    }
}
