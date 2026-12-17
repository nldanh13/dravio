extern alias editorbridge;
using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dravio.Core.Network;
using NUnit.Framework;
using Bridge = editorbridge::Dravio.LocalEditorBridge;
using Wire = editorbridge::Dravio.Integration.SliceWire;
using BridgeCore = editorbridge::Dravio.Core.Network;

namespace Dravio.Tests
{
    public sealed partial class LocalP1BridgeTests
    {
        const string Preview = "egg.hatch_preview", Start = "egg.hatch_start", Claim = "egg.hatch_claim";
        const string Egg = "egg-reward", Job = "new-job", Due = "2026-12-11T00:01:30.000Z";
        static byte[] HatchRead(int revision, long epoch = 1, bool ready = false, bool preserved = false)
        {
            var read = JsonNode.Parse(Bootstrap(revision, epoch));
            var s = read["snapshot"];
            if (revision == 11)
                s["eggs"].AsArray().Add(new { egg_id = Egg, species_id = "DRG_002" });
            if (revision == 12)
                s["jobs"].AsArray().Add(new { job_id = Job, kind = "hatch", target_id = Egg,
                    state = ready ? "ready" : "started", end_at = Due });
            if (ready || revision == 13) read["server_time"] = Due;
            if (revision == 13)
            {
                s["owned_count"] = 2;
                if (preserved) s["preserved_count"] = 1;
                else
                {
                    var newborn = s["active_dragons"][0].DeepClone();
                    newborn["dragon_id"] = "newborn";
                    newborn["species_id"] = "DRG_002";
                    s["active_dragons"].AsArray().Add(newborn);
                }
            }
            return Raw(read);
        }

        static Wire.TutorialReadView HatchView(Wire.SliceCodec codec, int rev = 11, bool ready = false) =>
            Wire.TutorialReadView.From(Wire.ReadCheckpoint.Accept(codec, Uid, "session.bootstrap", HatchRead(rev, ready: ready), 1, 1));

        static byte[] Offer() => Raw(new { status = "ok", server_time = "2026-12-11T00:00:01.000Z", revision = 11,
            result = new { preview_id = "offer", eligible = true, expires_at = "2026-12-11T00:02:01.000Z",
                cost = new { resources = Array.Empty<object>(), items = Array.Empty<object>() },
                requirements = Array.Empty<string>(), duration_seconds = 88, slot_ids = new[] { "nest-1" },
                counts = new { owned = 1, active = 1, owned_cap = 12, active_cap = 4, pending_hatch = 0 } } });

        static BridgeCore.LocalP1Command SelectEgg(Wire.TutorialReadView view, BridgeCore.LocalP1Action action)
        {
            var selection = BridgeCore.LocalP1Command.At(Bridge.EditorSnapshotMapper.Map(view), action,
                action == BridgeCore.LocalP1Action.HatchClaim ? Job : Egg);
            if (action == BridgeCore.LocalP1Action.HatchStart)
            { selection.PreviewId = "offer"; selection.SlotId = "nest-1"; }
            return selection;
        }

        static void AssertHatchPlan(Wire.SliceCodec codec, BridgeCore.LocalP1Action action)
        {
            bool claim = action == BridgeCore.LocalP1Action.HatchClaim;
            var view = HatchView(codec, claim ? 12 : 11, claim);
            var selection = SelectEgg(view, action);
            var preview = claim ? null : Bridge.EditorBridgeController.ProjectPreview(view, Egg, codec.Response(Preview, Offer()));
            var plan = Bridge.EditorP1Plan.Build(view, selection, preview);
            if (action == BridgeCore.LocalP1Action.HatchPreview)
            {
                Assert.AreEqual((Preview, "UI_hatch_preview"), (plan.Endpoint, selection.ActionId));
                CollectionAssert.AreEqual(Raw(new { egg_id = Egg }), plan.Payload);
                Assert.Throws<FormatException>(() => codec.ValidatePayload(plan.Endpoint, plan.Payload));
                return;
            }
            codec.ValidatePayload(plan.Endpoint, plan.Payload);
            Assert.AreEqual(claim ? (Claim, "UI_hatch_claim") : (Start, "UI_hatch_start"), (plan.Endpoint, selection.ActionId));
            CollectionAssert.AreEqual(claim ? Raw(new { job_id = Job }) :
                Raw(new { egg_id = Egg, slot_id = "nest-1", preview_id = "offer" }), plan.Payload);
        }

        [Test]
        public void Hatch_capability_is_explicit_and_the_preview_cannot_be_sealed()
        {
            var descriptor = JsonNode.Parse(Raw(new { scope = "disposable_editor_only", api_base = "http://127.0.0.1:35000",
                auth_base = "http://127.0.0.1:54321/auth/v1", auth_public_key = "sb_publishable_fixture",
                email = "tutorial-" + Uid + "@example.invalid", password = "fixture-only", approved_name = "Moc Long",
                protocol_version = 1, config_version = 1, pve_engine = "ENGINE_V1", collect_all = true }));
            Assert.IsFalse(Bridge.EditorConnection.Parse(Raw(descriptor)).SupportsHatch);
            descriptor["supports_hatch"] = true;
            Assert.IsTrue(Bridge.EditorConnection.Parse(Raw(descriptor)).SupportsHatch);
            foreach (var value in new[] { "false", "null", "1", "\"true\"" })
            {
                descriptor["supports_hatch"] = JsonNode.Parse(value);
                Assert.Throws<FormatException>(() => Bridge.EditorConnection.Parse(Raw(descriptor)));
            }
            Assert.Throws<ArgumentException>(() => Codec(local: false, hatch: true));
            var codec = Codec(hatch: true);
            var store = new Store(codec);
            var session = new Wire.TutorialClientSession(codec, store);
            session.InstallVerifiedBinding(Uid, 1, 1);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test"), Bootstrap(10, steps: 10)));
            var payload = Raw(new { egg_id = Egg, preview_id = "offer", slot_id = "nest-1" });
            Assert.IsFalse(session.TryStart(Start, payload));
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), HatchRead(11)));
            Assert.IsFalse(session.TryStart(Preview, Raw(new { egg_id = Egg })));
            Assert.IsFalse(session.TryStart(Claim, Raw(new { job_id = Job })));
            Assert.IsFalse(session.TryStart(Start, Raw(new { egg_id = "old-egg", preview_id = "offer", slot_id = "nest-1" })));
            Assert.IsNull(store.Saved);
            Assert.IsTrue(session.TryStart(Start, payload));
            var legacy = new Wire.TutorialClientSession(Codec(bulk: true), store);
            legacy.InstallVerifiedBinding(Uid, 2, 1);
            Assert.IsTrue(legacy.StorageBlocked);
            Assert.IsFalse(legacy.TryDispatch(out _));
            Assert.AreEqual(0, store.Deletes);
        }

        [Test]
        public void Preview_is_bound_to_the_read_and_cost_free_slot_and_tutorial_jobs_are_excluded()
        {
            var codec = Codec(hatch: true);
            var view = HatchView(codec);
            var preview = Bridge.EditorBridgeController.ProjectPreview(view, Egg, codec.Response(Preview, Offer()));
            var selection = SelectEgg(view, BridgeCore.LocalP1Action.HatchStart);
            Assert.Throws<InvalidOperationException>(() => Bridge.EditorP1Plan.Build(view, selection));
            foreach (var corrupt in new Action<BridgeCore.LocalP1Command>[] {
                c => c.PreviewId = "other", c => c.SlotId = "other", c => c.TargetId = "old-egg",
                c => c.Epoch++, c => c.AsOfMilliseconds++, c => c.Revision++ })
            {
                var copy = selection.Copy(); corrupt(copy);
                Assert.Throws<InvalidOperationException>(() => Bridge.EditorP1Plan.Build(view, copy, preview));
            }
            foreach (var corrupt in new Action<JsonNode>[] {
                r => r["revision"] = 10, r => r["result"]["expires_at"] = Time0,
                r => r["result"]["cost"]["items"].AsArray().Add(new { item_id = "item", quantity = 1 }),
                r => r["result"]["counts"]["owned"] = 2, r => r["result"]["slot_ids"].AsArray().Clear() })
            {
                var bad = JsonNode.Parse(Offer()); corrupt(bad);
                Assert.Throws<FormatException>(() => Bridge.EditorBridgeController.ProjectPreview(view, Egg,
                    codec.Response(Preview, Raw(bad))));
            }
            var frame = Frame(view);
            frame.HatchPreview = preview;
            var game = new BridgeCore.GameState();
            Assert.IsTrue(game.Apply(frame));
            Assert.IsTrue(game.CanHatch);
            frame.HatchPreview.SlotIds[0] = "other";
            game.HatchPreview.SlotIds[0] = "changed";
            Assert.AreEqual("nest-1", game.HatchPreview.SlotIds[0]);
            game.BlockWrites("paused");
            Assert.IsFalse(game.CanHatch);
            Assert.IsNull(game.HatchPreview);
            var busy = HatchView(codec, 12);
            var claim = SelectEgg(busy, BridgeCore.LocalP1Action.HatchClaim);
            Assert.Throws<InvalidOperationException>(() => Bridge.EditorP1Plan.Build(busy, claim));
            var s = Bridge.EditorSnapshotMapper.Map(busy);
            var due = s.Jobs.Single().EndAtMilliseconds;
            Assert.AreEqual(BridgeCore.LocalP1Block.NotReady, claim.Check(s, true, null, due - 1));
            Assert.AreEqual(BridgeCore.LocalP1Block.None, claim.Check(s, true, null, due));
            s.TutorialState.StarterHatchJobId = Job;
            Assert.AreEqual(BridgeCore.LocalP1Block.MissingTarget, claim.Check(s, true, null, due));
        }

        static BridgeCore.LocalTransportFrame Frame(Wire.TutorialReadView view) => new BridgeCore.LocalTransportFrame {
            CanStart = true, HasSnapshot = true, SupportsHatch = true, HasServerTime = true, ServerTimeSample = 1,
            ServerTimeMilliseconds = view.ServerTimeMilliseconds, Snapshot = Bridge.EditorSnapshotMapper.Map(view) };

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void Lost_hatch_receipt_replays_exact_selection_and_requires_matching_read(bool claim, bool preserved)
        {
            var codec = Codec(hatch: true);
            var store = new Store(codec);
            var first = new Wire.TutorialClientSession(codec, store);
            first.InstallVerifiedBinding(Uid, 1, 1);
            int rev = claim ? 12 : 11;
            Assert.IsTrue(first.AcceptRead(first.BeginRead("test"), HatchRead(rev, ready: claim)));
            var action = claim ? BridgeCore.LocalP1Action.HatchClaim : BridgeCore.LocalP1Action.HatchStart;
            var preview = claim ? null : Bridge.EditorBridgeController.ProjectPreview(first.View, Egg, codec.Response(Preview, Offer()));
            var plan = Bridge.EditorP1Plan.Build(first.View, SelectEgg(first.View, action), preview);
            Assert.IsTrue(first.TryStart(plan.Endpoint, plan.Payload));
            Assert.IsTrue(first.TryDispatch(out var sent));
            Assert.IsTrue(first.TransportUnknown(sent));
            var session = new Wire.TutorialClientSession(codec, store);
            session.InstallVerifiedBinding(Uid, 2, 1);
            var after = HatchRead(rev + 1, epoch: 2, preserved: preserved);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test"), after));
            Assert.IsTrue(session.TryDispatch(out var retry));
            CollectionAssert.AreEqual(sent.Command.CopyPayload(), retry.Command.CopyPayload());
            Assert.AreEqual(sent.Command.RequestId, retry.Command.RequestId);
            object result = claim ? new { dragon_id = "newborn", species_id = "DRG_002", destination = preserved ? "preserved" : "active",
                counts = new { active = preserved ? 1 : 2, owned = 2, active_cap = preserved ? 1 : 4, owned_cap = 12, pending_hatch = 0 } } :
                new { job = new { job_id = Job, ready_at = Due, config_version = 1 }, reserved_owned_slot = true };
            var receipt = Raw(new { request_id = retry.Command.RequestId, revision = rev + 1, status = "committed",
                server_time = claim ? Due : "2026-12-11T00:00:02.000Z", result, ledger_ids = Array.Empty<string>() });
            var invalid = JsonNode.Parse(receipt);
            if (claim) invalid["result"]["destination"] = "absent";
            else invalid["result"]["reserved_owned_slot"] = false;
            Assert.Throws<FormatException>(() => session.AcceptTerminal(retry, Raw(invalid)));
            Assert.IsTrue(session.HasPending);
            Assert.IsTrue(session.AcceptTerminal(retry, receipt));
            Assert.IsFalse(session.CanStart);
            var projected = Bridge.EditorActionReceipt.Project(session.View, plan.Endpoint,
                codec.Response(plan.Endpoint, receipt), retry.Command.CopyPayload());
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), after));
            Assert.IsTrue(session.CanStart);
            Assert.AreEqual((1, 1), (store.Writes, store.Deletes));
            var frame = Frame(session.View);
            frame.ActionReceipt = projected;
            var game = new GameState();
            var exported = JsonSerializer.Deserialize<LocalTransportFrame>(Bridge.EditorSnapshotMapper.Serialize(frame),
                new JsonSerializerOptions { IncludeFields = true });
            Assert.IsTrue(game.Apply(exported));
            Assert.AreEqual(Job, game.LastAction.Hatch.JobId);
            if (claim) Assert.AreEqual(preserved ? "preserved" : "active", game.LastAction.Hatch.Destination);
            else Assert.AreEqual(Egg, game.LastAction.Hatch.EggId);
            Assert.IsNull(game.TakeReward());
            if (claim) exported.ActionReceipt.Hatch.SpeciesId = "";
            else exported.ActionReceipt.Hatch.EggId = "another-egg";
            Assert.IsTrue(game.Apply(exported));
            Assert.IsNull(game.LastAction);
        }
    }
}
