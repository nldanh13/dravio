#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.Core.Navigation;
using Dravio.Domain.Fixtures;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    // Contract-shaped mock at the validated checkpoint boundary. Not an HTTP
    // or backend test, and not registered by the production bootstrap.
    public sealed class AuthoritativeStartupSmokeTests
    {
        class Mock : ITutorialCommandTransport, IApprovedBattleCommandTransport
        {
            const string Uid = "00000000-0000-4000-8000-000000000041";
            readonly string[] _endpoints = { "region.profile_confirm", "intro.complete_or_skip", "leader.create",
                "tutorial.find_egg", "tutorial.place_egg", "tutorial.hatch_complete", "tutorial.dragon_seen",
                "tutorial.build_farm", "building.collect", "tutorial.feed", "tutorial.complete" };
            int _step;
            bool _connected;
            bool _feeding, _fed;
            TaskCompletionSource<LocalTransportFrame> _feedReply;
            public LocalP1Command FeedSent { get; private set; }
            public bool Disposed, FailConnect;
            public readonly List<string> Calls = new List<string>();
            public TaskCompletionSource<LocalTransportFrame> BootstrapReply = new TaskCompletionSource<LocalTransportFrame>();
            public BattlePhase Phase { get; private set; }
            public string BattleId => BattlePending ? "mock-battle" : null;
            public string Outcome { get; private set; }
            public string ErrorCode => null;
            public bool BattlePending { get; private set; }
            public bool CanStartBattle => _connected && _step == 11 && !BattlePending;
            public long RetryRemainingMs => 0;
            LocalTransportFrame Frame(bool ready = true)
            {
                bool dragon = _step >= 6;
                bool farm = _step >= 8;
                return new LocalTransportFrame
                {
                    HasSnapshot = true, CanStart = ready && !BattlePending && !_feeding, Pending = BattlePending || _feeding, Status = "mock checkpoint",
                    Snapshot = new SliceSnapshot
                    {
                        Uid = Uid, Epoch = 1, ConfigVersion = 1, Revision = _step + 1 + (_fed ? 1 : 0),
                        AsOfMilliseconds = 1800000000000L + _step + (_fed ? 600000 : 0),
                        ServerReady = ready, HqLevel = 1,
                        CompletedSteps = Enumerable.Range(1, _step).Select(i => "TUT_" + i.ToString("D3")).ToArray(),
                        Wallet = new[] { "gold", "food", "wood", "stone", "crystal", "diamond" }
                            .Select(id => new SliceSnapshot.WalletRow { Id = id, Amount = id == "food" ? (_fed ? 983 : 1000) : 0 }).ToArray(),
                        Buildings = new[] { new SliceSnapshot.BuildingRow { Id = "server-hq", DefinitionId = "BLD_001", Level = 1 },
                            new SliceSnapshot.BuildingRow { Id = "server-nest", DefinitionId = "BLD_003", Level = 1 },
                            farm ? new SliceSnapshot.BuildingRow { Id = "server-farm", DefinitionId = "BLD_004", Level = 1, X = 6 } : null }
                            .Where(b => b != null).ToArray(),
                        ActiveDragons = dragon ? new[] { new SliceSnapshot.DragonRow { Id = "server-dragon", SpeciesId = "DRG_001",
                            Age = "baby", Activity = "idle", Level = 2, HealthMilli = 100000,
                            SatietyMilli = _fed ? 99000 : 100000, EnergyMilli = 100000, EquippedSkillIds = Array.Empty<string>() } } : Array.Empty<SliceSnapshot.DragonRow>(),
                        OwnedCount = dragon ? 1 : 0, PreservedCount = 0,
                        Eggs = _step >= 4 && _step < 6 ? new[] { new SliceSnapshot.EggRow { Id = "server-egg", SpeciesId = "DRG_001" } } : Array.Empty<SliceSnapshot.EggRow>(),
                        Jobs = _step == 5 ? new[] { new SliceSnapshot.JobRow { Id = "server-job", Kind = "hatch", State = "started", TargetId = "server-egg",
                            HasEndAt = true, EndAtMilliseconds = 1800000007000L } } : Array.Empty<SliceSnapshot.JobRow>(),
                        Quests = Array.Empty<SliceSnapshot.QuestRow>(),
                        TutorialState = new SliceSnapshot.TutorialRow { HasLeader = _step >= 3, LeaderName = _step >= 3 ? "Test leader" : null,
                            LeaderTemplate = _step >= 3 ? "m" : null, StarterFarmId = farm ? "server-farm" : null,
                            StarterDragonId = dragon ? "server-dragon" : null, StarterEggId = _step >= 4 ? "server-egg" : null,
                            StarterHatchJobId = _step >= 5 ? "server-job" : null }
                    }
                };
            }
            public void CompleteBootstrap()
            {
                if (FailConnect) BootstrapReply.SetException(new InvalidOperationException("Mock offline"));
                else { _connected = true; BootstrapReply.SetResult(Frame()); }
            }
            public Task<LocalTransportFrame> Operate(LocalOperation op)
            {
                if (op == LocalOperation.Connect) { Calls.Add("session.bootstrap"); return BootstrapReply.Task; }
                if (op == LocalOperation.Refresh) { Calls.Add("session.delta"); return Task.FromResult(Frame()); }
                if (op == LocalOperation.LoseFeedReceipt)
                {
                    Assert.AreEqual(11, _step);
                    Calls.Add("probe.arm"); return Task.FromResult(Frame());
                }
                throw new InvalidOperationException("Unexpected operation");
            }
            public Task<LocalTransportFrame> Submit(string endpoint)
            {
                Assert.IsTrue(_connected);
                Assert.Less(_step, _endpoints.Length);
                Assert.AreEqual(_endpoints[_step], endpoint);
                Calls.Add(endpoint); _step++;
                return Task.FromResult(Frame());
            }
            public Task<LocalTransportFrame> SubmitBattle(BattleSelection selection)
            {
                // Tutorial founder is baby. The screen can open, but no fight
                // becomes eligible by faking growth.
                selection.BuildPayload(Frame().Snapshot);
                throw new InvalidOperationException("No eligible dragon in tutorial checkpoint");
            }
            public Task<LocalTransportFrame> SubmitLocalP1(LocalP1Command command)
            {
                Assert.IsTrue(_connected);
                Assert.AreEqual(LocalP1Action.FeedDragon, command.Action);
                Assert.AreEqual(LocalP1Block.None, command.Check(Frame().Snapshot, !_feeding && !BattlePending));
                FeedSent = command.Copy();
                Calls.Add(command.Endpoint); _feeding = true;
                _feedReply = new TaskCompletionSource<LocalTransportFrame>();
                return _feedReply.Task;
            }
            public void CompleteFeed()
            {
                Assert.IsTrue(_feeding);
                Assert.AreEqual(17, FeedSent.FoodQuantity);
                _feeding = false; _fed = true;
                // Independently scripted checkpoint and event. The event is
                // full satiety; this later read has aged. No receipt arithmetic.
                var frame = Frame();
                frame.ActionReceipt = new LocalActionReceipt { Uid = Uid, Epoch = 1, ConfigVersion = 1,
                    Revision = frame.Snapshot.Revision, RequestId = "50000000-0000-4000-8000-000000000041",
                    Endpoint = "dragon.feed", Committed = true,
                    Feed = new LocalFeedResult { DragonId = "server-dragon", ConsumedFood = 17, XpGranted = 17,
                        SatietyBeforeMilli = 100000, SatietyAfterMilli = 100000 } };
                _feedReply.SetResult(frame);
            }
            public Task<LocalTransportFrame> RetryBattle() => throw new InvalidOperationException("No battle admitted");
            public void Suspend() { _connected = false; }
            public void Dispose() { Disposed = true; }
        }
        // The local-only capability must not turn the ordinary approved battle
        // mock into an Editor transport or change the existing startup tests.
        sealed class LocalMock : Mock, ILocalP1CommandTransport { }

        GameObject _host;
        Mock _mock;
        GameContext _ctx;
        [SetUp]
        public void Setup() => CreateContext(new Mock());
        void CreateContext(Mock mock)
        {
            _host = new GameObject("AuthoritativeSmoke");
            _mock = mock;
            _ctx = new GameContext { GameState = new GameState(), Bus = _host.AddComponent<CommandBus>() };
            _ctx.Bus.Init(_ctx, _mock);
            _ctx.Startup = new AuthoritativeStartup(_ctx);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UnityEngine.Object.Destroy(_host);
            yield return null;
            Assert.IsTrue(_mock.Disposed);
        }
        IEnumerator Idle()
        {
            for (int i = 0; i < 120 && _ctx.Bus.LocalBusy; i++) yield return null;
            Assert.IsFalse(_ctx.Bus.LocalBusy, "Mock operation did not finish");
        }

        [UnityTest]
        public IEnumerator Boot_bootstrap_tutorial_11_steps_then_pve_without_demo()
        {
            Assert.AreEqual(StartupScreen.Boot, _ctx.Startup.Screen);
            Assert.IsTrue(_ctx.Startup.Begin());
            Assert.AreEqual(StartupScreen.Connecting, _ctx.Startup.Screen);
            Assert.IsFalse(_ctx.Startup.NextTutorial());
            Assert.IsFalse(_ctx.GameState.CanWrite);
            CollectionAssert.AreEqual(new[] { "session.bootstrap" }, _mock.Calls);
            _mock.CompleteBootstrap(); yield return Idle();
            Assert.AreEqual(StartupScreen.Tutorial, _ctx.Startup.Screen);
            for (int i = 0; i < 11; i++)
            {
                Assert.IsTrue(_ctx.Startup.NextTutorial(), "Tutorial step " + (i + 1));
                yield return Idle();
                Assert.AreEqual(i + 1, _ctx.GameState.StepCount);
            }
            Assert.AreEqual(StartupScreen.Pve, _ctx.Startup.Screen);
            Assert.AreEqual(12, _mock.Calls.Count);
            Assert.IsFalse(BattleSelection.Eligible(_ctx.GameState.Snapshot.ActiveDragons.Single()));
            Assert.IsFalse(_ctx.Startup.NextTutorial());
            Assert.IsFalse(_ctx.Bus.Send("battle.resolve", null, "battle"));
            Assert.IsNull(_ctx.State);
            Assert.IsNull(_ctx.Root);
        }

        [UnityTest]
        public IEnumerator Manual_feed_waits_for_server_read_rejects_duplicate_and_retires_the_old_confirmation()
        {
            UnityEngine.Object.Destroy(_host); yield return null;
            Assert.IsTrue(_mock.Disposed);
            CreateContext(new LocalMock());
            Assert.IsTrue(_ctx.Startup.Begin());
            _mock.CompleteBootstrap(); yield return Idle();
            Assert.IsFalse(_ctx.Bus.LocalAction(LocalOperation.LoseFeedReceipt), "Manual probe requires tutorial completion.");
            for (int i = 0; i < 11; i++)
            {
                Assert.IsTrue(_ctx.Startup.NextTutorial()); yield return Idle();
            }
            Assert.IsTrue(_ctx.Bus.LocalAction(LocalOperation.LoseFeedReceipt)); yield return Idle();
            Assert.AreEqual("probe.arm", _mock.Calls.Last());
            Assert.AreEqual(0, _mock.Calls.Count(x => x == "dragon.feed"), "Arming must not choose a target or send food.");
            var shown = _ctx.GameState.Snapshot;
            Assert.AreEqual(LocalP1Block.None, Dravio.Domain.Presenters.LocalDragonCarePresentation.Draft(
                shown, "server-dragon", "17", out var confirmation));
            var stale = confirmation.Copy();
            Assert.IsTrue(_ctx.Bus.SendLocalP1(confirmation));
            Assert.IsTrue(_ctx.Bus.LocalBusy);
            Assert.IsFalse(_ctx.Bus.SendLocalP1(confirmation));
            confirmation.FoodQuantity = 999; confirmation.TargetId = "different-dragon";
            Assert.AreEqual(17, _mock.FeedSent.FoodQuantity);
            Assert.AreEqual("server-dragon", _mock.FeedSent.TargetId);
            Assert.AreEqual(1, _mock.Calls.Count(x => x == "dragon.feed"));
            Assert.AreEqual(1000, _ctx.GameState.Snapshot.Wallet.Single(w => w.Id == "food").Amount);
            Assert.AreEqual(100000, _ctx.GameState.Snapshot.ActiveDragons.Single().SatietyMilli);
            Assert.IsNull(_ctx.GameState.LastAction);
            _mock.CompleteFeed(); yield return Idle();
            Assert.IsTrue(_ctx.GameState.CanWrite);
            Assert.AreEqual(983, _ctx.GameState.Snapshot.Wallet.Single(w => w.Id == "food").Amount);
            Assert.AreEqual(99000, _ctx.GameState.Snapshot.ActiveDragons.Single().SatietyMilli);
            Assert.AreEqual(2, _ctx.GameState.Snapshot.ActiveDragons.Single().Level);
            Assert.AreEqual(100000, _ctx.GameState.LastAction.Feed.SatietyAfterMilli);
            Assert.AreEqual(17, _ctx.GameState.LastAction.Feed.XpGranted);
            Assert.AreEqual(LocalP1Block.StaleCheckpoint, _ctx.Bus.LocalP1Block(stale));
            Assert.IsFalse(_ctx.Bus.SendLocalP1(stale));
            Assert.AreEqual(1, _mock.Calls.Count(x => x == "dragon.feed"));
            Assert.IsNull(_ctx.State); Assert.IsNull(_ctx.Root);
        }

        [UnityTest]
        public IEnumerator Authoritative_world_reuses_models_at_exact_display_anchors_without_demo_actors()
        {
            Dravio.UI.Theme.Skin.Init();
            var world = Dravio.UI.World.IslandWorld.Create(authoritative: true);
            var surface = world.transform.Find("OrganicSurface");
            var foam = world.transform.Find("ShoreWaves");
            var surfaceMesh = surface.GetComponent<MeshFilter>().sharedMesh;
            var foamMesh = foam.GetComponent<MeshFilter>().sharedMesh;
            var surfaceMat = surface.GetComponent<Renderer>().sharedMaterial;
            var foamMat = foam.GetComponent<Renderer>().sharedMaterial;
            try
            {
                var snapshot = new SliceSnapshot { ConfigVersion = 1 };
                var known = new SliceSnapshot.BuildingRow { Id = "server-hq", DefinitionId = "BLD_001", X = -6, Y = 0, Rotation = 90, Level = 1 };
                var missing = new SliceSnapshot.BuildingRow { Id = "server-unknown", DefinitionId = "BLD_002", Level = 1 };
                Assert.IsTrue(Dravio.Domain.Presenters.AuthoritativeIslandProjection.TryBuilding(snapshot, known, Dravio.Core.Text.Lang.En, out var vm));
                Assert.IsFalse(Dravio.Domain.Presenters.AuthoritativeIslandProjection.TryBuilding(snapshot, missing, Dravio.Core.Text.Lang.En, out _));
                var rows = new List<Dravio.Domain.ViewModels.SceneBuildingVM> { vm };
                world.Sync(rows, known.Id);
                yield return null;
                Assert.AreEqual(new Vector3(28.5f, 0, 34.5f), world.CenterOf(known.Id).Value);
                Assert.IsNull(world.CenterOf(missing.Id));
                Assert.IsNull(world.Leader);
                Assert.IsEmpty(world.GetComponentsInChildren<Dravio.UI.World.WorldDragon>());
                Assert.IsNull(world.transform.Find("Grid"));
                Assert.IsNull(world.transform.Find("Nature"));
                Assert.IsNull(world.transform.Find("NatureContactShadows"));
                Assert.IsNotNull(world.transform.Find("GroundDetails"));
                Assert.IsNotNull(world.transform.Find("IslandWater"));
                Assert.AreEqual(0f, world.DayNight.Level);
                Assert.IsNotNull(world.transform.Find("OrganicSurface"));
                Assert.IsNotNull(world.transform.Find("ShoreWaves"));
                world.SetGridEmphasis(true);
                Assert.IsNull(world.transform.Find("Grid"), "no invented unlocked-area contract");
                Assert.AreEqual(1, world.GetComponentsInChildren<Dravio.UI.World.WorldBuilding>().Length);
                known.X = 3; known.Y = -4; known.Rotation = 180;
                Assert.IsTrue(Dravio.Domain.Presenters.AuthoritativeIslandProjection.TryBuilding(snapshot, known, Dravio.Core.Text.Lang.En, out vm));
                rows[0] = vm;
                world.Sync(rows, null);
                yield return null;
                var model = world.GetComponentsInChildren<Dravio.UI.World.WorldBuilding>().Single();
                Assert.AreEqual(new Vector3(37.5f, 0, 30.5f), model.Center);
                Assert.Less(Quaternion.Angle(Quaternion.Euler(0, 180, 0), model.transform.localRotation), 0.1f);
                rows.Clear(); world.Sync(rows, null);
                yield return null;
                Assert.IsNull(world.CenterOf(known.Id));
                Assert.IsEmpty(world.GetComponentsInChildren<Dravio.UI.World.WorldBuilding>());
                Assert.IsNull(_ctx.State);
            }
            finally { UnityEngine.Object.Destroy(world.gameObject); }
            yield return null;
            Assert.IsTrue(surfaceMesh == null && foamMesh == null, "owned meshes destroyed with world");
            Assert.IsTrue(surfaceMat == null && foamMat == null, "owned materials destroyed with world");
        }

        [UnityTest]
        public IEnumerator Island_action_refuses_retired_checkpoint_and_wrong_nest_before_transport()
        {
            Assert.IsTrue(_ctx.Startup.Begin());
            _mock.CompleteBootstrap(); yield return Idle();
            var displayed = _ctx.GameState.Snapshot;
            Assert.IsTrue(_ctx.Startup.NextIslandTutorial(displayed, null, null));
            yield return Idle();
            Assert.IsFalse(_ctx.Startup.NextIslandTutorial(displayed, null, null));
            for (int i = 1; i < 4; i++)
            {
                Assert.IsTrue(_ctx.Startup.NextTutorial()); yield return Idle();
            }
            displayed = _ctx.GameState.Snapshot;
            int calls = _mock.Calls.Count;
            Assert.IsFalse(_ctx.Startup.NextIslandTutorial(displayed, "building", "server-hq"));
            Assert.AreEqual(calls, _mock.Calls.Count);
            Assert.IsTrue(_ctx.Startup.NextIslandTutorial(displayed, "building", "server-nest"));
            yield return Idle();
            Assert.AreEqual(5, _ctx.GameState.StepCount);
            Assert.AreEqual("tutorial.place_egg", _mock.Calls.Last());
            Assert.IsNull(_ctx.State);
        }

        [UnityTest]
        public IEnumerator Ready_scene_preserves_boot_reward_focus_and_takeover_priority()
        {
            Assert.IsTrue(_ctx.Startup.Begin());
            _mock.CompleteBootstrap(); yield return Idle();
            var experience = new AuthoritativeExperience(_ctx);
            experience.Observe();
            Assert.AreEqual(AuthoritativeSurface.Boot, experience.Surface(false, true),
                "A ready snapshot and built scene cannot bypass boot presentation");
            _ctx.Startup.ObserveBoot(); _ctx.Startup.MarkPresented();
            // No welcome-back is expected for a first visit in this test.
            if (experience.ModalOpen) experience.Back(false, false, null);
            Assert.AreEqual(AuthoritativeSurface.Island, experience.Surface(false, true));
            bool diagnostics = true;
            experience.ReturnHome = () => diagnostics = false;
            Assert.IsTrue(experience.OpenIsland(DeepLink.IslandFocus("building", "server-hq")));
            experience.Home();
            Assert.IsFalse(diagnostics, "Home must leave diagnostics, while Back can return to its parent");
            Assert.AreEqual(AuthoritativeSurface.Island, experience.Surface(diagnostics, true));
            Assert.IsTrue(experience.OpenIsland(DeepLink.IslandFocus("building", "server-hq")));
            var snapshot = _ctx.GameState.Snapshot;
            var frame = new LocalTransportFrame { HasSnapshot = true, Snapshot = snapshot, CanStart = true,
                Rewards = new RewardReceipt { RequestId = "30000000-0000-4000-8000-000000000041",
                    Revision = snapshot.Revision, Endpoint = "building.collect",
                    Entries = new[] { new RewardReceipt.Entry { Kind = "resource", Id = "food", Amount = 7 } } } };
            Assert.IsTrue(_ctx.GameState.Apply(frame));
            experience.Observe();
            Assert.AreEqual(AuthoritativeSurface.Modal, experience.Surface(false, true),
                "A collection receipt remains visible on the default 3D surface");
            Assert.AreEqual(1000, _ctx.GameState.Snapshot.Wallet.Single(w => w.Id == "food").Amount);
            experience.Back(false, true, () => Assert.Fail("Back must close the dialog first"));
            Assert.AreEqual(AuthoritativeSurface.Focus, experience.Surface(false, true));
            experience.Back(false, true, () => Assert.Fail("Back must close exact focus before another panel"));
            Assert.AreEqual(AuthoritativeSurface.Island, experience.Surface(false, true));
            Assert.IsTrue(_ctx.GameState.Apply(frame)); experience.Observe();
            Assert.IsFalse(experience.ModalOpen, "An exact receipt replay must not reopen rewards");
            Assert.IsTrue(_ctx.GameState.Apply(new LocalTransportFrame { TakeoverRequired = true }));
            experience.Observe();
            Assert.AreEqual(AuthoritativeSurface.SessionChallenge, experience.Surface(false, true));
            Assert.IsFalse(_ctx.GameState.CanWrite);
            CollectionAssert.AreEqual(new[] { "session.bootstrap" }, _mock.Calls);
        }

        [UnityTest]
        public IEnumerator Failed_bootstrap_remains_blocked_and_cannot_start_tutorial_or_pve()
        {
            _mock.FailConnect = true;
            Assert.IsTrue(_ctx.Startup.Begin());
            _mock.CompleteBootstrap(); yield return Idle();
            Assert.AreEqual(StartupScreen.Blocked, _ctx.Startup.Screen);
            Assert.IsFalse(_ctx.Startup.NextTutorial());
            Assert.IsFalse(_ctx.Startup.Battle(new BattleSelection { StageId = "PVE_001" }));
            Assert.IsFalse(_ctx.GameState.CanWrite);
            Assert.IsNull(_ctx.State);
            CollectionAssert.AreEqual(new[] { "session.bootstrap" }, _mock.Calls);
        }

        [Test]
        public void Safe_area_clamps_fold_resize_and_rejects_transient_invalid_geometry()
        {
            Assert.IsTrue(IntegrationSafeArea.TryAnchors(new Rect(-30, 20, 1800, 1600), 1600, 1200, out var min, out var max));
            Assert.AreEqual(0f, min.x);
            Assert.AreEqual(20f / 1200, min.y, .0001f);
            Assert.AreEqual(Vector2.one, max);
            Assert.IsFalse(IntegrationSafeArea.TryAnchors(Rect.zero, 1600, 1200, out _, out _));
            Assert.IsFalse(IntegrationSafeArea.TryAnchors(new Rect(0, 0, 10, 10), 0, 1200, out _, out _));
            Assert.IsFalse(IntegrationSafeArea.TryAnchors(new Rect(float.NaN, 0, 1, 1), 1600, 1200, out _, out _));
        }

        [Test]
        public void Safe_area_flips_y_and_keeps_asymmetric_cutouts()
        {
            var r = IntegrationSafeArea.ToGui(new Rect(80, 20, 1800, 1000), 2000, 1080, 16);
            Assert.AreEqual(new Rect(96, 76, 1768, 968), r);
            Assert.AreEqual(0, IntegrationSafeArea.ToGui(new Rect(0, 0, 20, 10), 20, 10, 16).height);
        }
    }
}
#endif
