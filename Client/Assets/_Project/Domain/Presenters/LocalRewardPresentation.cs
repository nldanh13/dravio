using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    // Grant order, quantities and duplicates belong to the committed receipt.
    // Gear and entitlements carry opaque instance IDs rather than catalog IDs.
    public static class LocalRewardPresentation
    {
        public static string Title(string endpoint, Lang lang) => Loc.Get(endpoint switch
        {
            "quest.claim" => "ui.receipt.quest",
            "building.collect" => "ui.receipt.harvest",
            "building.collect_all" => "ui.receipt.island",
            "battle.resolve" => "ui.receipt.battle",
            _ => "ui.reward.title"
        }, lang);

        // Only a verified bulk harvest has one positive line per source.
        // Group it for display in first-seen order. Keep the original sources
        // for the site count and preserve every other receipt as delivered.
        public static RewardReceipt.Entry[] DisplayEntries(RewardReceipt receipt)
        {
            if (receipt.Endpoint != "building.collect_all") return receipt.Entries;
            return receipt.Entries.GroupBy(e => e.Id, System.StringComparer.Ordinal)
                .Select(group => new RewardReceipt.Entry { Id = group.Key, Kind = "resource",
                    Amount = group.Sum(e => e.Amount) }).ToArray();
        }

        public static string Sources(RewardReceipt receipt, Lang lang)
            => receipt.Endpoint == "building.collect_all" ? Loc.Format("ui.receipt.producers", lang,
                ("n", Fmt.Number(receipt.Entries.Length, NumberStyle.Full, lang))) : null;

        public static (string Name, string Amount, string Resource) Cell(RewardReceipt.Entry entry, long configVersion, Lang lang)
        {
            var resource = entry.Kind == "resource" && Loc.Has("res." + entry.Id) ? entry.Id : null;
            string name = entry.Kind switch
            {
                "resource" when resource != null => Loc.Get("res." + resource, lang),
                "item" => (configVersion == 1 ? ItemCatalog.P1.Get(entry.Id)?.Name.Get(lang) : null)
                    ?? Loc.Get("ui.craft.kind.item", lang),
                "gear" => Loc.Get("ui.craft.kind.gear", lang),
                "entitlement" => Loc.Get("ui.receipt.entitlement", lang),
                _ => Loc.Get("ui.receipt.grant", lang)
            };
            return (name, "+" + Fmt.Number(entry.Amount, NumberStyle.Full, lang), resource);
        }
    }
}
