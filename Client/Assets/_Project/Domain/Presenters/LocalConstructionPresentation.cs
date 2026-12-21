using System;
using System.Globalization;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    public enum LocalBuildInput { None, ChooseDefinition, InvalidX, InvalidY, InvalidRotation, Unavailable }
    public enum LocalActionDestination { None, Jobs, Quests, Build }

    public sealed class LocalCostRow
    {
        public string Resource;
        public long Needed, Available;
        public bool Known;
        public bool Enough => Known && Available >= Needed;
    }

    public sealed class LocalActionFeedback
    {
        public string Title, Body, Hint;
        public LocalActionDestination Destination;
    }

    // Input and feedback only. Coordinates stay in signed wire units; there is
    // no occupancy guess, implicit placement, builder count or local completion.
    public static class LocalConstructionPresentation
    {
        public static bool Coordinate(string text, out int value)
        {
            value = 0;
            if (text == null) return false;
            text = text.Trim();
            if (text.StartsWith("−", StringComparison.Ordinal)) text = "-" + text.Substring(1);
            return int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) && value >= -32 && value <= 31;
        }

        public static LocalBuildInput Draft(SliceSnapshot shown, string definition, string xText, string yText,
            int rotation, out LocalP1Command command)
        {
            command = null;
            var input = DraftAnchor(shown, definition, xText, yText, rotation, out int x, out int y);
            if (input != LocalBuildInput.None) return input;
            command = LocalP1Command.At(shown, LocalP1Action.CreateBuilding);
            command.DefinitionId = definition; command.X = x; command.Y = y; command.Rotation = rotation;
            return LocalBuildInput.None;
        }

        // A layout preview validates coordinates without creating a write command.
        public static LocalBuildInput DraftAnchor(SliceSnapshot shown, string definition, string xText, string yText,
            int rotation, out int x, out int y)
        {
            x = y = 0;
            if (shown == null) return LocalBuildInput.Unavailable;
            if (string.IsNullOrWhiteSpace(definition)) return LocalBuildInput.ChooseDefinition;
            if (!Coordinate(xText, out x)) return LocalBuildInput.InvalidX;
            if (!Coordinate(yText, out y)) return LocalBuildInput.InvalidY;
            if (rotation != 0 && rotation != 90 && rotation != 180 && rotation != 270) return LocalBuildInput.InvalidRotation;
            return LocalBuildInput.None;
        }

        public static LocalCostRow[] Costs(SliceSnapshot shown, LocalBuildingQuote quote)
        {
            if (quote == null) return Array.Empty<LocalCostRow>();
            return quote.Cost.Select(cost =>
            {
                var wallet = shown?.Wallet?.FirstOrDefault(w => w.Id == cost.res);
                bool known = wallet != null && wallet.Amount >= 0 && wallet.Reserved >= 0 && wallet.Reserved <= wallet.Amount;
                return new LocalCostRow { Resource = cost.res, Needed = cost.amount,
                    Known = known, Available = known ? wallet.Amount - wallet.Reserved : 0 };
            }).ToArray();
        }

        public static bool CanAfford(SliceSnapshot shown, LocalBuildingQuote quote)
            => shown != null && quote != null && Costs(shown, quote).All(c => c.Known && c.Needed >= 0 && c.Enough);

        // Detail can still collect an empty producer after time has passed.
        // All three routes must agree on what the reviewed building produces.
        public static bool IsProducer(SliceSnapshot s, SliceSnapshot.BuildingRow row)
            => LocalP1Command.HasProductionBuffer(s, row) && (s.ConfigVersion != 1 ||
                (!string.IsNullOrEmpty(row.DefinitionId) && BuildingCatalog.P1.Get(row.DefinitionId)?.Produces == row.BufferResource));

        public static string QuestName(SliceSnapshot s, SliceSnapshot.QuestRow row, Lang lang)
        {
            if (s?.ConfigVersion != 1 || string.IsNullOrEmpty(row?.Id)) return row?.Id;
            var quest = QuestCatalog.P1.Get(row.Id);
            if (quest == null) return row.Id;
            if (quest.Name.HasValue) return quest.Name.Value.Get(lang);
            string key = "ui.quest.trig." + quest.Event;
            return Loc.Has(key) ? Loc.Format(key, lang, ("n", Fmt.Number(quest.Threshold, NumberStyle.Full, lang))) : row.Id;
        }

        // This suggestion only navigates to a building. It never creates a
        // quest, promises a reward or bypasses the ordinary upgrade review.
        public static bool TryHqGoal(SliceSnapshot s, out string buildingId, out long targetLevel)
        {
            buildingId = null;
            targetLevel = 0;
            if (s == null || !s.ServerReady || s.ConfigVersion != 1 || s.CompletedSteps?.Length != 11 ||
                s.Buildings == null || s.Jobs?.Length != 0) return false;
            var hq = s.Buildings.FirstOrDefault(b => b?.DefinitionId == BuildingCatalog.Hq);
            if (hq == null || hq.Level != s.HqLevel || string.IsNullOrEmpty(hq.Id)) return false;
            var command = LocalP1Command.At(s, LocalP1Action.UpgradeBuilding, hq.Id);
            if (!LocalBuildingQuote.TryGet(s, command, out var quote) || !CanAfford(s, quote)) return false;
            buildingId = hq.Id;
            targetLevel = quote.TargetLevel;
            return true;
        }

        public static string QuestState(SliceSnapshot.QuestRow row, Lang lang)
            => Loc.Get(row?.Claimed == true ? "ui.local_p1.claimed" : row?.Claimable == true
                ? "ui.local_p1.quest_claimable" : "ui.local_p1.quest_in_progress", lang);

        public static string QuestPeriod(string period, Lang lang)
            => period == "lifetime" ? Loc.Get("ui.local_p1.quest_lifetime", lang) : period;

        public static LocalActionFeedback Feedback(LocalActionReceipt receipt, Lang lang)
        {
            if (receipt == null) return null;
            if (receipt.Endpoint == "dragon.feed") return LocalDragonCarePresentation.Feedback(receipt, lang);
            string action;
            switch (receipt.Endpoint)
            {
                case "building.create": action = "build"; break;
                case "building.upgrade": action = "upgrade"; break;
                case "building.collect_all": action = "collect_all"; break;
                case "building.collect": action = "collect"; break;
                case "quest.claim": action = "claim"; break;
                default: return null;
            }
            var result = new LocalActionFeedback { Title = Loc.Get("ui.local_p1.action." + action, lang),
                Body = receipt.Committed ? Loc.Get("ui.local_p1.committed", lang) :
                    Loc.Has("error." + receipt.ErrorCode) ? Loc.Get("error." + receipt.ErrorCode, lang) :
                    Loc.Format("ui.local_p1.error_unknown", lang, ("code", receipt.ErrorCode ?? "?")) };
            if (receipt.Committed)
            {
                if (action == "build" || action == "upgrade")
                { result.Destination = LocalActionDestination.Jobs; result.Hint = Loc.Get("ui.local_p1.hint.jobs", lang); }
                else if (action == "claim") result.Destination = LocalActionDestination.Quests;
                return result;
            }
            switch (receipt.ErrorCode)
            {
                case "NO_BUILDER":
                    result.Hint = Loc.Get("ui.local_p1.hint.builders", lang); result.Destination = LocalActionDestination.Jobs; break;
                case "CELL_OCCUPIED":
                    result.Hint = Loc.Get("ui.local_p1.hint.coordinates", lang);
                    if (action == "build") result.Destination = LocalActionDestination.Build;
                    break;
                case "INSUFFICIENT": result.Hint = Loc.Get("ui.local_p1.hint.resources", lang); break;
                case "VERSION_MISMATCH": result.Hint = Loc.Get("ui.local_p1.hint.changed", lang); break;
                case "ALREADY_CLAIMED": result.Destination = LocalActionDestination.Quests; break;
            }
            return result;
        }
    }
}
