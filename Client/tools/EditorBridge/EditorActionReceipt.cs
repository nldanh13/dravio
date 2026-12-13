using System;
using System.Text.Json;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    // Called after transport validation, using its verified read binding and
    // the exact submitted/restored payload. Result numbers are event facts only.
    public static class EditorActionReceipt
    {
        public static LocalActionReceipt Project(TutorialReadView source, string endpoint, JsonElement receipt, byte[]? payload = null,
            long? requestConfigVersion = null)
        {
            if (source == null) throw new InvalidOperationException("Verified receipt binding required");
            string status = receipt.GetProperty("status").GetString()!;
            if (status != "committed" && status != "rejected") throw new FormatException("Not a terminal receipt");
            var action = new LocalActionReceipt { Uid = source.Uid, Epoch = source.Epoch, ConfigVersion = requestConfigVersion ?? source.ConfigVersion,
                RequestId = receipt.GetProperty("request_id").GetString()!, Endpoint = endpoint,
                Revision = receipt.GetProperty("revision").GetInt64(), Committed = status == "committed",
                ErrorCode = status == "committed" ? null! : receipt.GetProperty("error_code").GetString()! };
            if (action.Committed && endpoint == "dragon.feed")
            {
                if (payload == null) throw new FormatException("Feed receipt requires the original selection");
                var selected = SliceCodec.Raw(payload);
                var result = receipt.GetProperty("result");
                action.Feed = new LocalFeedResult { DragonId = result.GetProperty("dragon_id").GetString()!,
                    ConsumedFood = result.GetProperty("consumed_food").GetInt64(),
                    SatietyBeforeMilli = result.GetProperty("satiety_before_milli").GetInt32(),
                    SatietyAfterMilli = result.GetProperty("satiety_after_milli").GetInt32(),
                    XpGranted = result.GetProperty("xp_granted").GetInt64() };
                if (!action.Feed.IsValid() || action.Feed.DragonId != selected.GetProperty("dragon_id").GetString() ||
                    action.Feed.ConsumedFood != selected.GetProperty("food_qty").GetInt64() ||
                    action.Feed.XpGranted != action.Feed.ConsumedFood)
                    throw new FormatException("Feed receipt does not match the submitted selection");
            }
            return action;
        }
    }
}
