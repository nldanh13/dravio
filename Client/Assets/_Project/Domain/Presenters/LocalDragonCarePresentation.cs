using System;
using System.Globalization;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;

namespace Dravio.Domain.Presenters
{
    // Presentation of a named manual-feed command and one terminal event.
    // Current satiety and level come only from the reconciled server snapshot.
    public static class LocalDragonCarePresentation
    {
        public static bool Quantity(string text, out long quantity)
        {
            quantity = 0;
            if (text == null) return false;
            text = text.Trim();
            if (text.Length == 0 || text.Length > 16 || text.Any(c => c < '0' || c > '9')) return false;
            return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out quantity) &&
                quantity > 0 && quantity <= SessionBarrier.MaxWireInteger;
        }

        public static LocalP1Block Draft(SliceSnapshot shown, string dragonId, string quantityText, out LocalP1Command command)
        {
            command = null;
            if (shown == null) return LocalP1Block.NotReady;
            if (!Quantity(quantityText, out var quantity)) return LocalP1Block.InvalidFoodQuantity;
            command = LocalP1Command.At(shown, LocalP1Action.FeedDragon, dragonId);
            command.FoodQuantity = quantity;
            return command.Check(shown, true);
        }

        public static LocalCostRow Cost(SliceSnapshot shown, long quantity)
        {
            var row = shown?.Wallet?.FirstOrDefault(w => w.Id == "food");
            bool known = row != null && row.Amount >= 0 && row.Amount <= SessionBarrier.MaxWireInteger &&
                row.Reserved >= 0 && row.Reserved <= row.Amount;
            return new LocalCostRow { Resource = "food", Needed = quantity,
                Known = known, Available = known ? row.Amount - row.Reserved : 0 };
        }

        public static LocalActionFeedback Feedback(LocalActionReceipt receipt, Lang lang)
        {
            if (receipt == null || receipt.Endpoint != "dragon.feed") return null;
            var feedback = new LocalActionFeedback { Title = Loc.Get("ui.local_care.result_title", lang) };
            if (receipt.Committed)
            {
                var result = receipt.Feed;
                if (result == null || !result.IsValid()) return null;
                feedback.Body = Loc.Format("ui.local_care.result", lang, ("id", result.DragonId),
                    ("food", Fmt.Number(result.ConsumedFood, NumberStyle.Full, lang)),
                    ("xp", Fmt.Number(result.XpGranted, NumberStyle.Full, lang)),
                    ("before", AuthoritativeIslandPresentation.Stat(result.SatietyBeforeMilli, lang)),
                    ("after", AuthoritativeIslandPresentation.Stat(result.SatietyAfterMilli, lang)));
                feedback.Hint = Loc.Get("ui.local_care.result_hint", lang);
                return feedback;
            }
            feedback.Body = Loc.Has("error." + receipt.ErrorCode) ? Loc.Get("error." + receipt.ErrorCode, lang) :
                Loc.Format("ui.local_p1.error_unknown", lang, ("code", receipt.ErrorCode ?? "?"));
            string hint = receipt.ErrorCode == "FEATURE_LOCKED" ? "hint_scope" :
                receipt.ErrorCode == "INSUFFICIENT_FOOD" ? "hint_food" :
                receipt.ErrorCode == "DRAGON_BUSY" ? "hint_busy" :
                receipt.ErrorCode == "NOT_OWNED" ? "hint_target" : "hint_refresh";
            feedback.Hint = Loc.Get("ui.local_care." + hint, lang);
            return feedback;
        }
    }
}
