using System;
using System.Linq;
using System.Text.Json;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    // Called after transport validation, using its verified read binding and
    // the exact submitted/restored payload. Result numbers are event facts only.
    public static class EditorActionReceipt
    {
        public static RewardReceipt.Entry[] Collected(JsonElement result) =>
            result.GetProperty("entries").EnumerateArray()
                .Select(e => new RewardReceipt.Entry {
                    Kind = "resource", Id = e.GetProperty("resource_id").GetString()!,
                    BuildingId = e.GetProperty("building_id").GetString()!,
                    Amount = e.GetProperty("collected").GetInt64()
                }).Where(e => e.Amount > 0).ToArray();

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
            if (action.Committed && SessionBarrier.IsHatchMutation(endpoint))
            {
                if (payload == null) throw new FormatException("Hatching requires the original selection");
                var selected = SliceCodec.Raw(payload);
                var result = receipt.GetProperty("result");
                if (endpoint == "egg.hatch_start")
                {
                    var job = result.GetProperty("job");
                    action.Hatch = new LocalHatchResult { EggId = selected.GetProperty("egg_id").GetString()!,
                        JobId = job.GetProperty("job_id").GetString()!,
                        ReadyAtMilliseconds = SliceCodec.Time(job.GetProperty("ready_at")).ToUnixTimeMilliseconds() };
                }
                else
                {
                    var counts = result.GetProperty("counts");
                    action.Hatch = new LocalHatchResult { JobId = selected.GetProperty("job_id").GetString()!,
                        DragonId = result.GetProperty("dragon_id").GetString()!,
                        SpeciesId = result.GetProperty("species_id").GetString()!,
                        Destination = result.GetProperty("destination").GetString()!,
                        Active = counts.GetProperty("active").GetInt64(), Owned = counts.GetProperty("owned").GetInt64(),
                        PendingHatch = counts.GetProperty("pending_hatch").GetInt64() };
                }
            }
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
            if (action.Committed && payload != null && (endpoint == "building.create" || endpoint == "building.upgrade"))
            {
                var selected = SliceCodec.Raw(payload);
                var result = receipt.GetProperty("result");
                var job = result.GetProperty("job");
                var building = result.GetProperty("building_id").GetString()!;
                bool create = endpoint == "building.create";
                // Optional display evidence only. A mismatch must not change the
                // command outcome or bind a bar to some other building.
                if (job.GetProperty("config_version").GetInt64() == action.ConfigVersion &&
                    (create || selected.GetProperty("building_id").GetString() == building) &&
                    receipt.GetProperty("server_time").TryGetDateTimeOffset(out var confirmed) &&
                    job.GetProperty("ready_at").TryGetDateTimeOffset(out var due) && due > confirmed)
                    action.Build = new LocalBuildConfirmation {
                        JobId = job.GetProperty("job_id").GetString()!, BuildingId = building,
                        CreatedDefinition = create ? selected.GetProperty("def_id").GetString()! : "",
                        ConfirmedAt = confirmed.ToUnixTimeMilliseconds(), DueAt = due.ToUnixTimeMilliseconds()
                    };
            }
            return action;
        }
    }
}
