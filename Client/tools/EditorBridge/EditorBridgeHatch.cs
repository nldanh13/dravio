using System;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    public sealed partial class EditorBridgeController
    {
        LocalHatchPreview? hatchPreview;

        public Task<string> HatchPreview(string uid, long epoch, long config, long revision, long asOf, string eggId) =>
            Run(() => SubmitP1(Selection(LocalP1Action.HatchPreview, uid, epoch, config, revision, asOf, eggId)));

        public Task<string> HatchStart(string uid, long epoch, long config, long revision, long asOf,
            string eggId, string slotId, string previewId)
        {
            var preview = hatchPreview;
            return Run(() =>
            {
                var selection = Selection(LocalP1Action.HatchStart, uid, epoch, config, revision, asOf, eggId);
                selection.PreviewId = previewId;
                selection.SlotId = slotId;
                return SubmitP1(selection, preview);
            });
        }

        public Task<string> HatchClaim(string uid, long epoch, long config, long revision, long asOf, string jobId) =>
            Run(() => SubmitP1(Selection(LocalP1Action.HatchClaim, uid, epoch, config, revision, asOf, jobId)));

        // The preview is a schema-checked authenticated read. No command ID,
        // persistence, reward projection or implicit start.
        async Task ReadHatchPreview(TutorialReadView view, string eggId, byte[] payload)
        {
            if (boundLogin == null || boundLogin.Uid != view.Uid) throw new InvalidOperationException("No binding");
            var request = JsonSerializer.SerializeToUtf8Bytes(new { session_epoch = view.Epoch,
                config_version = view.ConfigVersion, payload = SliceCodec.Raw(payload) });
            var response = await http.Send("egg.hatch_preview", request, boundLogin.AccessToken, Ct);
            Ct.ThrowIfCancellationRequested();
            if (!HasReadyCheckpoint || session?.View != view) throw new InvalidOperationException("Binding changed");
            if (response.TryGetProperty("error_code", out var error) &&
                (error.GetString() == "SESSION_REPLACED" || error.GetString() == "VERSION_MISMATCH"))
                throw new LocalStatusException(HttpStatusCode.Conflict, error.GetString(), false);
            if (response.GetProperty("revision").GetInt64() > view.Revision)
            {
                // A different command settled. Publish its read first and
                // require a fresh user selection against the new revision.
                await Read(false);
                return;
            }
            hatchPreview = ProjectPreview(view, eggId, response);
            audit = "egg.hatch_preview " + response.GetProperty("status").GetString();
        }

        internal static LocalHatchPreview ProjectPreview(TutorialReadView view, string eggId, JsonElement response)
        {
            var p = new LocalHatchPreview
            {
                Uid = view.Uid, Epoch = view.Epoch, ConfigVersion = view.ConfigVersion, EggId = eggId,
                AsOfMilliseconds = view.AsOf.ToUnixTimeMilliseconds(), Revision = response.GetProperty("revision").GetInt64(),
                ServerTimeMilliseconds = SliceCodec.Time(response.GetProperty("server_time")).ToUnixTimeMilliseconds()
            };
            if (response.GetProperty("status").GetString() == "rejected")
                p.ErrorCode = response.GetProperty("error_code").GetString()!;
            else
            {
                var result = response.GetProperty("result");
                var cost = result.GetProperty("cost");
                // This fixture has no hatch debit. Never offer confirmation
                // for a price the player hasn't seen and approved.
                if (cost.GetProperty("resources").GetArrayLength() != 0 || cost.GetProperty("items").GetArrayLength() != 0)
                    throw new FormatException("Unsupported hatch cost");
                p.PreviewId = result.GetProperty("preview_id").GetString()!;
                p.Eligible = result.GetProperty("eligible").GetBoolean();
                p.ExpiresAtMilliseconds = SliceCodec.Time(result.GetProperty("expires_at")).ToUnixTimeMilliseconds();
                p.DurationSeconds = result.GetProperty("duration_seconds").GetInt64();
                p.SlotIds = result.GetProperty("slot_ids").EnumerateArray().Select(e => e.GetString()!).ToArray();
                p.Requirements = result.GetProperty("requirements").EnumerateArray().Select(e => e.GetString()!).ToArray();
                var counts = result.GetProperty("counts");
                p.Active = counts.GetProperty("active").GetInt64();
                p.ActiveCap = counts.GetProperty("active_cap").GetInt64();
                p.Owned = counts.GetProperty("owned").GetInt64();
                p.OwnedCap = counts.GetProperty("owned_cap").GetInt64();
                p.PendingHatch = counts.GetProperty("pending_hatch").GetInt64();
            }
            if (!p.Matches(EditorSnapshotMapper.Map(view), view.ServerTimeMilliseconds))
                throw new FormatException("Hatch preview does not match checkpoint");
            return p;
        }
    }
}
