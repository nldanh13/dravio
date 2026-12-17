#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dravio.App;
using Dravio.Core.Navigation;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.UI.Dev;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    // Real Canvas controls over independently scripted, validated read envelopes.
    // This fixture does not execute HTTP, a database, or transport idempotency.
    [Category("Gameplay")]
    public sealed partial class AuthoritativeCanvasTests
    {
        const string Farm = "server-farm", Dragon = "server-dragon", Quest = "QST_021";
        const string QuestPeriod = "once";
        const long InitialTime = 1800000000000L;

        sealed partial class CanvasTransport : ILocalP1CommandTransport
        {
            public readonly List<LocalP1Command> Commands = new List<LocalP1Command>();
            public readonly List<LocalOperation> Operations = new List<LocalOperation>();
            public readonly TaskCompletionSource<LocalTransportFrame> Bootstrap = new TaskCompletionSource<LocalTransportFrame>();
            public readonly TaskCompletionSource<LocalTransportFrame> Recovery = new TaskCompletionSource<LocalTransportFrame>();
            public readonly TaskCompletionSource<LocalTransportFrame> Retry = new TaskCompletionSource<LocalTransportFrame>();
            public readonly TaskCompletionSource<LocalTransportFrame> Takeover = new TaskCompletionSource<LocalTransportFrame>();
            public TaskCompletionSource<LocalTransportFrame> CommandReply;
            public SliceSnapshot Current;
            public bool SupportsHatch;
            public bool Disposed;
            public Task<LocalTransportFrame> Operate(LocalOperation operation)
            {
                Operations.Add(operation);
                switch (operation)
                {
                    case LocalOperation.Connect: return Bootstrap.Task;
                    case LocalOperation.NewSession:
                    case LocalOperation.Reconnect: return Recovery.Task;
                    case LocalOperation.RetryPending: return Retry.Task;
                    case LocalOperation.ConfirmTakeover: return Takeover.Task;
                    case LocalOperation.Refresh:
                        var frame = Ready(Current);
                        frame.SupportsHatch = SupportsHatch;
                        return Task.FromResult(frame);
                    default: throw new InvalidOperationException("Unexpected fixture operation");
                }
            }
            public Task<LocalTransportFrame> Submit(string endpoint)
                => throw new InvalidOperationException("This fixture starts after the tutorial; no tutorial dispatch is expected");
            public Task<LocalTransportFrame> SubmitLocalP1(LocalP1Command command)
            {
                Commands.Add(command.Copy());
                CommandReply = new TaskCompletionSource<LocalTransportFrame>();
                return CommandReply.Task;
            }
            public void Dispose() { Disposed = true; }
        }

        GameObject _host;
        GameContext _ctx;
        LocalTutorialGameView _view;
        CanvasTransport _transport;
        string _uid;
        Lang _oldLanguage;
        float _oldTextScale;
        bool _oldReducedMotion;
        Action<string> _oldDisabledReason;

        [SetUp]
        public void SetUp()
        {
            _uid = Guid.NewGuid().ToString("D");
            _oldLanguage = Loc.Current;
            _oldTextScale = DisplaySettings.TextScale;
            _oldReducedMotion = DisplaySettings.ReducedMotion;
            _oldDisabledReason = UiButton.ShowDisabledReason;
            Loc.SetLang(Lang.En);
            DisplaySettings.TextScale = 1f;
            // Geometry is asserted after layout, independently of decorative motion.
            DisplaySettings.ReducedMotion = true;
            Skin.Init();
            _host = new GameObject("AuthoritativeCanvasFixture");
            _transport = new CanvasTransport { Current = Snapshot() };
            _ctx = new GameContext { GameState = new GameState(), Bus = _host.AddComponent<CommandBus>() };
            _ctx.Bus.Init(_ctx, _transport);
            _ctx.Startup = new AuthoritativeStartup(_ctx);
            _view = _host.AddComponent<LocalTutorialGameView>();
            _view.Init(_ctx);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_host != null) UnityEngine.Object.Destroy(_host);
            yield return null;
            PlayerPrefs.DeleteKey("dravio.authoritative.last_seen." + _uid);
            PlayerPrefs.Save();
            DisplaySettings.TextScale = _oldTextScale;
            DisplaySettings.ReducedMotion = _oldReducedMotion;
            Loc.SetLang(_oldLanguage);
            UiButton.ShowDisabledReason = _oldDisabledReason;
            Assert.IsTrue(_transport.Disposed, "The real command bus must dispose its transport with the view host");
        }

        SliceSnapshot Snapshot() => new SliceSnapshot
        {
            Uid = _uid, Epoch = 7, ConfigVersion = 1, Revision = 41, AsOfMilliseconds = InitialTime,
            ServerReady = true, HqLevel = 10, OwnedCount = 1, PreservedCount = 0,
            CompletedSteps = Enumerable.Range(1, 11).Select(i => "TUT_" + i.ToString("D3")).ToArray(),
            Wallet = new[]
            {
                new SliceSnapshot.WalletRow { Id = "gold", Amount = 10000, Reserved = 125 },
                new SliceSnapshot.WalletRow { Id = "food", Amount = 1000, Reserved = 100 },
                new SliceSnapshot.WalletRow { Id = "wood", Amount = 25000 },
                new SliceSnapshot.WalletRow { Id = "stone", Amount = 25000 },
                new SliceSnapshot.WalletRow { Id = "crystal", Amount = 25000 },
                new SliceSnapshot.WalletRow { Id = "diamond", Amount = 0 }
            },
            Buildings = new[]
            {
                new SliceSnapshot.BuildingRow { Id = "server-hq", DefinitionId = "BLD_001", Level = 10, X = -6, Y = 0 },
                new SliceSnapshot.BuildingRow { Id = "server-nest", DefinitionId = "BLD_003", Level = 1, X = 0, Y = 0 },
                new SliceSnapshot.BuildingRow { Id = Farm, DefinitionId = "BLD_004", Level = 1, X = 6, Y = 0,
                    BufferResource = "food", BufferAmount = 200 }
            },
            ActiveDragons = new[] { new SliceSnapshot.DragonRow { Id = Dragon, SpeciesId = "DRG_001",
                Age = "baby", Activity = "idle", Level = 2, HealthMilli = 100000, SatietyMilli = 100000,
                EnergyMilli = 100000, EquippedSkillIds = Array.Empty<string>() } },
            Eggs = new[] { new SliceSnapshot.EggRow { Id = "server-egg", SpeciesId = "DRG_001" } },
            Jobs = new[] { new SliceSnapshot.JobRow { Id = "server-hatch", Kind = "hatch", State = "started",
                TargetId = "server-egg", HasEndAt = true, EndAtMilliseconds = InitialTime + 90000 } },
            Quests = new[]
            {
                new SliceSnapshot.QuestRow { Id = Quest, PeriodId = QuestPeriod, Progress = 7, Claimable = true },
                new SliceSnapshot.QuestRow { Id = Quest, PeriodId = "previous-period", Progress = 7, Claimed = true }
            },
            TutorialState = new SliceSnapshot.TutorialRow { HasLeader = true, LeaderName = "Canvas fixture",
                LeaderTemplate = "m", StarterFarmId = Farm, StarterDragonId = Dragon,
                StarterEggId = "server-egg", StarterHatchJobId = "server-hatch" }
        };

        static LocalTransportFrame Ready(SliceSnapshot snapshot) => new LocalTransportFrame
        {
            HasSnapshot = true, Snapshot = snapshot, CanStart = true, Status = "Scripted authoritative checkpoint",
            HasServerTime = true, ServerTimeMilliseconds = snapshot.AsOfMilliseconds + 1000,
            ServerTimeSample = snapshot.Revision + 1
        };
        SliceSnapshot NewRead()
        {
            var next = _ctx.GameState.Snapshot;
            next.Revision++; next.AsOfMilliseconds += 60000;
            return next;
        }
        static long Amount(SliceSnapshot s, string id) => s.Wallet.Single(w => w.Id == id).Amount;
        LocalActionReceipt Receipt(string endpoint, SliceSnapshot s) => new LocalActionReceipt
        {
            Uid = _uid, Epoch = s.Epoch, ConfigVersion = s.ConfigVersion, Revision = s.Revision,
            RequestId = Guid.NewGuid().ToString("D"), Endpoint = endpoint, Committed = true
        };
        static RewardReceipt Reward(SliceSnapshot s, string endpoint, string resource, long amount) => new RewardReceipt
        {
            RequestId = Guid.NewGuid().ToString("D"), Revision = s.Revision, Endpoint = endpoint,
            Entries = new[] { new RewardReceipt.Entry { Kind = "resource", Id = resource, Amount = amount } }
        };
        void CompleteCommand(LocalTransportFrame frame)
        {
            _transport.Current = frame.Snapshot;
            Assert.IsNotNull(_transport.CommandReply, "A real UI command must have reached the transport first");
            _transport.CommandReply.SetResult(frame);
        }

        IEnumerator Settle()
        {
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
        }
        IEnumerator Idle()
        {
            for (int i = 0; i < 120 && _ctx.Bus.LocalBusy; i++) yield return null;
            Assert.IsFalse(_ctx.Bus.LocalBusy, "The scripted transport response was not applied");
            yield return Settle();
        }
        IEnumerator StartReady()
        {
            Assert.IsTrue(_ctx.Startup.Begin());
            var initial = Ready(_transport.Current);
            initial.SupportsHatch = _transport.SupportsHatch;
            _transport.Bootstrap.SetResult(initial);
            yield return Idle();
            for (int i = 0; i < 120 && _view.VisibleSurface != AuthoritativeSurface.Island; i++) yield return null;
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface, "A fresh fixture has no welcome-back interval");
            yield return Settle();
            Assert.IsTrue(_ctx.Startup.BootCompleted);
            Assert.IsTrue(_view.SceneInputEnabled);
            Assert.IsNotNull(_view.CanvasRoot);
            Assert.IsNotNull(_view.SystemCanvasRoot);
            Assert.IsNotNull(EventSystem.current);
            Assert.IsNull(_ctx.State, "The actual route must not create a demo IslandState");
            Assert.IsNull(_ctx.Rules, "Local startup has no Demo rules injection; HUD display policy must be self-contained");
            Assert.IsNull(_ctx.Root, "The authoritative route must not create the demo navigation/state container");
            var huds = _host.GetComponentsInChildren<SharedIslandHud>(false);
            Assert.AreEqual(1, huds.Length,
                "The actual local island must render the same shared HUD component used by Demo");
            Assert.IsTrue(Under(huds[0].transform, _view.CanvasRoot),
                "The measured authoritative Canvas must include the actual shared HUD hierarchy");
            // A constructed but empty HUD would otherwise pass all the
            // startup assertions even when the first view binding throws.
            AssertWalletDisplay("gold", Amount(_transport.Current, "gold"));
            AssertWalletDisplay("food", Amount(_transport.Current, "food"));
        }

        UxId Find(string id) => _host.GetComponentsInChildren<UxId>(false).SingleOrDefault(u => u.Value == id);
        UxId Node(string id)
        {
            var node = Find(id);
            Assert.IsNotNull(node, "Missing active control: " + id);
            return node;
        }
        static Vector2 Center(RectTransform rect)
            => RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        static Rect ScreenBounds(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var max = min;
            foreach (var corner in corners)
            {
                var point = RectTransformUtility.WorldToScreenPoint(null, corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        static Vector2 OutsidePanel(RectTransform blocker, RectTransform panel)
        {
            Canvas.ForceUpdateCanvases();
            var bounds = ScreenBounds(blocker);
            float left = Mathf.Max(0, bounds.xMin) + 1, right = Mathf.Min(Screen.width, bounds.xMax) - 1;
            float bottom = Mathf.Max(0, bounds.yMin) + 1, top = Mathf.Min(Screen.height, bounds.yMax) - 1;
            foreach (var point in new[] { new Vector2(left, bottom), new Vector2(right, bottom),
                new Vector2(left, top), new Vector2(right, top) })
                if (RectTransformUtility.RectangleContainsScreenPoint(blocker, point, null) &&
                    !RectTransformUtility.RectangleContainsScreenPoint(panel, point, null)) return point;
            Assert.Fail("The fixture needs an actual scrim point outside the confirmation panel; blocker=" + bounds +
                "; panel=" + ScreenBounds(panel) + "; screen=" + Screen.width + "x" + Screen.height);
            return Vector2.zero;
        }
        static List<RaycastResult> Hits(Vector2 point)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            return hits;
        }
        static bool Under(Transform node, Transform root) => node == root || node.IsChildOf(root);
        void Reveal(RectTransform target)
        {
            Canvas.ForceUpdateCanvases();
            // Bring the actual target through each real viewport, inner first.
            // No mask, CanvasGroup, button state, or layout size is disabled here.
            foreach (var scroll in target.GetComponentsInParent<ScrollRect>(false))
            {
                if (scroll.content == null) continue;
                var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, scroll.content);
                var point = viewport.InverseTransformPoint(target.TransformPoint(target.rect.center));
                float hiddenY = bounds.size.y - viewport.rect.height;
                float hiddenX = bounds.size.x - viewport.rect.width;
                scroll.StopMovement();
                if (scroll.vertical && hiddenY > 0.5f)
                    scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + (point.y - viewport.rect.center.y) / hiddenY);
                if (scroll.horizontal && hiddenX > 0.5f)
                    scroll.horizontalNormalizedPosition = Mathf.Clamp01(scroll.horizontalNormalizedPosition + (point.x - viewport.rect.center.x) / hiddenX);
                Canvas.ForceUpdateCanvases();
            }
        }
        static void DispatchClick(GameObject target, Vector2 point)
            => ExecuteEvents.ExecuteHierarchy(target, new PointerEventData(EventSystem.current)
                { button = PointerEventData.InputButton.Left, position = point }, ExecuteEvents.pointerClickHandler);
        IEnumerator Tap(string id, bool twice = false) => TapControl(id, twice, true);
        IEnumerator TapPlain(string id) => TapControl(id, false, false);
        IEnumerator TapControl(string id, bool twice, bool requireUiButton)
        {
            Reveal((RectTransform)Node(id).transform);
            yield return null;
            var node = Node(id);
            // A preceding state transition may replace the view during that
            // frame. Scroll and measure the current control, not its retired
            // predecessor; keep layout, hit testing and dispatch in one frame.
            var rect = (RectTransform)node.transform;
            Reveal(rect);
            Graphic graphic;
            if (requireUiButton)
            {
                var button = node.GetComponent<UiButton>();
                Assert.IsNotNull(button, "The tagged node must be the real UiButton: " + id);
                Assert.IsTrue(button.Interactable, "Disabled control: " + id + ": " + button.DisabledReason);
                graphic = button.Background;
            }
            else
            {
                // Avatar identity belongs to its holder; the Portrait child is
                // the actual Button. Resource chips keep their Button on the tag.
                var buttons = node.GetComponentsInChildren<Button>(false);
                Assert.AreEqual(1, buttons.Length, "The tagged shared HUD control must own one actual Button: " + id);
                var button = buttons[0];
                Assert.IsTrue(button.IsInteractable(), "Disabled shared HUD control: " + id);
                rect = (RectTransform)button.transform;
                Reveal(rect);
                graphic = button.targetGraphic;
            }
            Assert.IsNotNull(graphic, "The control must have a rendered raycast surface: " + id);
            var point = Center(rect);
            foreach (var scroll in rect.GetComponentsInParent<ScrollRect>(false))
            {
                var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
                Assert.IsTrue(RectTransformUtility.RectangleContainsScreenPoint(viewport, point, null),
                    id + " is outside its actual scroll viewport; control=" + ScreenBounds(rect) +
                    "; viewport=" + ScreenBounds(viewport) + "; content=" + ScreenBounds(scroll.content));
            }
            var hits = Hits(point);
            Assert.IsNotEmpty(hits, "Control is not reachable through its viewport: " + id);
            Assert.IsTrue(Under(hits[0].gameObject.transform, node.transform), "Another graphic covers " + id + ": " +
                hits[0].gameObject.name + "; control=" + ScreenBounds(rect) + "; point=" + point +
                "; graphicDepth=" + graphic.depth + "; culled=" + graphic.canvasRenderer.cull);
            DispatchClick(hits[0].gameObject, point);
            if (twice) DispatchClick(node.gameObject, point);
            yield return Settle();
        }
        IEnumerator Type(string id, string value)
        {
            var node = Node(id);
            Reveal((RectTransform)node.transform);
            var input = node.GetComponent<InputField>();
            Assert.IsNotNull(input, "The tagged node must be the real InputField: " + id);
            Assert.IsTrue(input.interactable, "Input is disabled: " + id);
            EventSystem.current.SetSelectedGameObject(input.gameObject);
            input.ActivateInputField();
            yield return null;
            input.text = value;
            yield return null;
            Assert.AreSame(input, Node(id).GetComponent<InputField>(), "Typing must not destroy the focused field: " + id);
            input.DeactivateInputField();
            yield return Settle();
            Assert.AreEqual(value, Node(id).GetComponent<InputField>().text, "The draft was lost during view refresh");
        }
        void AssertCommand(LocalP1Command command, LocalP1Action action, SliceSnapshot shown)
        {
            Assert.AreEqual(action, command.Action);
            Assert.AreEqual(shown.Uid, command.Uid);
            Assert.AreEqual(shown.Epoch, command.Epoch);
            Assert.AreEqual(shown.ConfigVersion, command.ConfigVersion);
            Assert.AreEqual(shown.Revision, command.Revision);
            Assert.AreEqual(shown.AsOfMilliseconds, command.AsOfMilliseconds);
        }
        Text ResourceAmount(string resource)
        {
            var amount = Node("island.hud.res." + resource).transform.Find("Amount");
            Assert.IsNotNull(amount, "The visible shared resource chip needs its amount label: " + resource);
            var text = amount.GetComponent<Text>();
            Assert.IsNotNull(text);
            Assert.IsTrue(text.gameObject.activeInHierarchy);
            return text;
        }
        void AssertWalletDisplay(string resource, long amount)
            => Assert.AreEqual(Fmt.Number(amount, NumberStyle.Hud, Loc.Current), ResourceAmount(resource).text,
                "The shared HUD must display the accepted server total, without receipt arithmetic or subtracting reservations");

        [UnityTest]
        public IEnumerator Canvas_shared_hud_routes_verified_panels_without_demo_state()
        {
            _transport.Current.HqLevel = 4;
            _transport.Current.Buildings.Single(b => b.Id == "server-hq").Level = 4;
            yield return StartReady();
            var shared = _host.GetComponentsInChildren<SharedIslandHud>(false).Single();
            Assert.IsNull(Find("auth.panel"), "The ready island starts with the shared HUD, without an open overview panel");
            Assert.AreEqual("10K", ResourceAmount("gold").text);
            Assert.AreEqual("1,000", ResourceAmount("food").text,
                "The verified total is 1000 even though 100 is reserved");
            foreach (string resource in new[] { "gold", "food", "wood", "stone", "diamond" })
                Assert.IsTrue(Under(Node("island.hud.res." + resource).transform, shared.transform));
            Assert.IsNull(Find("island.hud.res.crystal"), "The shared resource policy hides crystal below HQ10");
            foreach (string unsupported in new[] { "island.side.mail", "island.side.bag", "island.side.codex", "island.main.world", "island.main.pve" })
                Assert.IsNull(Find(unsupported), "A local capability cannot fall through to a Demo route: " + unsupported);

            var retainedBuild = Node("island.main.build");
            var read = NewRead();
            read.HqLevel = 10;
            read.Buildings.Single(b => b.Id == "server-hq").Level = 10;
            _transport.Current = read;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(read)));
            DispatchClick(retainedBuild.gameObject, Center((RectTransform)retainedBuild.transform));
            yield return Settle();
            Assert.IsNull(Find("auth.panel"), "A shared HUD callback from a retired checkpoint must not open a fresh panel");
            Assert.IsNotNull(Find("island.hud.res.crystal"));
            AssertWalletDisplay("crystal", 25000);

            foreach (var route in new[] {
                (Control: "island.main.build", Destination: "auth.build.definition:BLD_005"),
                (Control: "island.main.todo", Destination: "auth.select.job:server-hatch"),
                (Control: "island.side.quest", Destination: "auth.quest.claim:" + Quest + ":" + QuestPeriod),
                (Control: "island.main.dragons", Destination: "auth.select.dragon:" + Dragon)
            })
            {
                yield return Tap(route.Control);
                Assert.IsNotNull(Find("auth.panel"));
                Assert.IsNotNull(Find(route.Destination), route.Control + " must open its actual local content");
                Assert.IsNull(Find("island.main.build"), "A detail panel owns the lower action area");
                Assert.IsNotNull(Find("island.hud.avatar"));
                AssertWalletDisplay("food", 1000);
                Assert.IsEmpty(_transport.Commands, "Opening a shared HUD destination cannot send a gameplay mutation");
                yield return Tap("auth.panel.close");
                Assert.IsNull(Find("auth.panel"));
                Assert.IsNotNull(Find("island.main.build"));
                Assert.IsTrue(_view.SceneInputEnabled);
            }

            yield return TapPlain("island.hud.avatar");
            Assert.IsNotNull(Find("auth.select.building:" + Farm));
            _view.HandleBack();
            yield return Settle();
            Assert.IsNull(Find("auth.panel"), "Back must close the local panel before offering to exit");
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);
            yield return TapPlain("island.hud.res.gold");
            Assert.IsNotNull(Find("auth.panel"));
            Assert.IsTrue(Node("auth.panel").GetComponentsInChildren<Text>(false)
                .Any(text => text.text.Contains("Reserved: 125")), "The wallet panel must disclose the server reservation");
            yield return Tap("auth.panel.close");

            yield return Tap("island.main.todo");
            yield return Tap("auth.select.job:server-hatch");
            Assert.IsNotNull(Find("auth.job.refresh"), "The actual job selection must be open before it disappears");
            var withoutJob = NewRead();
            withoutJob.Jobs = withoutJob.Jobs.Where(job => job.Id != "server-hatch").ToArray();
            _transport.Current = withoutJob;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(withoutJob)));
            yield return Settle();
            Assert.IsNotNull(Find("auth.panel"));
            Assert.IsTrue(Node("auth.panel").GetComponentsInChildren<Text>(false)
                .Any(text => text.text == Loc.Get("ui.auth_island.job_changed")),
                "An accepted read that removes the selection must show the automatic job-change notice");
            _view.HandleBack();
            yield return Settle();
            Assert.IsNull(Find("auth.panel"), "Back must dismiss an automatic selection notice before offering to exit");
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);
            Assert.IsNotNull(Find("island.main.build"));
            Assert.IsTrue(_view.SceneInputEnabled);
            Assert.IsEmpty(_transport.Commands);
            CollectionAssert.AreEqual(new[] { LocalOperation.Connect }, _transport.Operations,
                "HUD navigation must not reconnect or dispatch diagnostic operations");
            Assert.IsNull(_ctx.State);
            Assert.IsNull(_ctx.Root);
            Assert.AreSame(shared, _host.GetComponentsInChildren<SharedIslandHud>(false).Single(),
                "Opening local panels must keep the shared HUD renderer alive");

            _ctx.Bus.SendMessage("OnApplicationPause", false);
            Assert.AreEqual(1, _transport.Operations.Count);
            _ctx.Bus.SendMessage("OnApplicationPause", true);
            Assert.IsFalse(_ctx.GameState.CanWrite);
            _ctx.Bus.SendMessage("OnApplicationPause", false);
            _ctx.Bus.SendMessage("OnApplicationPause", false);
            Assert.IsFalse(_ctx.GameState.CanWrite);
            CollectionAssert.AreEqual(new[] { LocalOperation.Connect, LocalOperation.Reconnect }, _transport.Operations);
            _transport.Recovery.SetResult(Ready(_ctx.GameState.Snapshot));
            yield return Idle();
            Assert.IsTrue(_ctx.GameState.CanWrite);
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_map_harvest_flies_once_on_commit_and_keeps_reduced_motion_receipts()
        {
            yield return StartReady();
            const string marker = "auth.map.collect:" + Farm;
            const string effect = "island.fx.harvest";
            var world = _host.GetComponentInChildren<IslandWorld>();
            world.Camera.MoveTo(world.CenterOf(Farm).Value, IslandCamera.MidDistance, instant: true);
            DisplaySettings.ReducedMotion = false;
            yield return Settle();
            yield return Tap(marker, twice: true);
            Assert.IsNull(Find(effect), "Sending a command cannot start the flight");
            Assert.AreEqual(1, _transport.Commands.Count);
            var read = NewRead();
            read.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            read.Wallet.Single(w => w.Id == "food").Amount = 1287;
            var frame = Ready(read);
            frame.ActionReceipt = Receipt("building.collect", read);
            frame.Rewards = Reward(read, "building.collect", "food", 203);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            frame.Rewards.Entries[0].BuildingId = Farm;
            CompleteCommand(frame);
            for (int i = 0; i < 120 && Find(effect) == null; i++) yield return null;
            var flight = Node(effect);
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);
            Assert.IsNull(Find("auth.panel"));
            Assert.IsFalse(flight.GetComponent<CanvasGroup>().blocksRaycasts);
            Assert.IsNotNull(flight.transform.Find("Icon_food"));
            Assert.AreEqual("+203", flight.transform.Find("Gain").GetComponent<Text>().text,
                "The gain must come from the receipt, not from the previous buffer or wallet difference");
            yield return new WaitForSecondsRealtime(Tokens.MotionHarvest + Tokens.MotionNumber);
            yield return Settle();
            Assert.IsNull(Find(effect));
            AssertWalletDisplay("food", 1287);
            Assert.IsTrue(_ctx.GameState.Apply(frame));
            yield return Settle();
            Assert.IsNull(Find(effect), "Reconciliation cannot re-present the same request");
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);

            DisplaySettings.ReducedMotion = true;
            var replenished = NewRead();
            replenished.Buildings.Single(b => b.Id == Farm).BufferAmount = 7;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(replenished)));
            yield return Settle();
            yield return Tap(marker);
            var next = NewRead();
            next.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            next.Wallet.Single(w => w.Id == "food").Amount = 1294;
            frame = Ready(next);
            frame.ActionReceipt = Receipt("building.collect", next);
            frame.Rewards = Reward(next, "building.collect", "food", 7);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            frame.Rewards.Entries[0].BuildingId = Farm;
            CompleteCommand(frame);
            yield return Idle();
            Assert.IsNull(Find(effect));
            Assert.AreEqual(AuthoritativeSurface.Modal, _view.VisibleSurface);
            yield return Tap("local.system.reward.dismiss");
            DisplaySettings.ReducedMotion = false;
            yield return Settle();
            Assert.IsNull(Find(effect));
            AssertWalletDisplay("food", 1294);
        }

        [UnityTest]
        public IEnumerator Canvas_collect_waits_for_authoritative_read_and_blocks_duplicate_taps()
        {
            _transport.Current.Buildings.Single(b => b.Id == "server-hq").BufferResource = "";
            yield return StartReady();
            const string markerId = "auth.map.collect:" + Farm;
            var world = _host.GetComponentInChildren<IslandWorld>();
            world.Camera.MoveTo(world.CenterOf(Farm).Value, IslandCamera.MidDistance, instant: true);
            yield return Settle();
            var marker = Node(markerId).GetComponent<UiButton>();
            var rect = (RectTransform)marker.transform;
            Assert.AreEqual("200", marker.Label.text);
            Assert.IsNotNull(rect.Find("Icon_food"));
            var fill = rect.Find("Production/Track/Fill") as RectTransform;
            Assert.IsNotNull(fill);
            Assert.AreEqual(200f / 1440, fill.anchorMax.x, .001f);
            Assert.IsNull(rect.Find("Full"));
            Assert.GreaterOrEqual(rect.rect.height, Tokens.TouchMin);
            Assert.IsTrue(world.Camera.ExternalUi(Center(rect)), "The shortcut must intercept map taps");
            Assert.IsNull(Find("auth.map.collect:server-hq"));
            world.Camera.InputEnabled = false;
            marker.SimulateClick();
            world.Camera.InputEnabled = true;
            Assert.IsEmpty(_transport.Commands, "A fenced map cannot collect");
            Assert.IsTrue(_ctx.GameState.Apply(Ready(NewRead())));
            marker.SimulateClick();
            Assert.IsEmpty(_transport.Commands, "An old rendered marker cannot act on a newer checkpoint");
            yield return Settle();
            yield return TapPlain("island.hud.avatar");
            Assert.IsNull(Find(markerId), "Retire shortcuts while the details panel owns the island");
            yield return Tap("auth.select.building:server-hq");
            Assert.IsNull(Find("auth.building.collect"), "Empty Unity strings cannot turn HQ into a producer");
            yield return Tap("auth.select.building:" + Farm);
            StringAssert.Contains("200 / " + Fmt.Number(1440, NumberStyle.Full, Loc.Current), Node("auth.building.production.amount").GetComponent<Text>().text);
            StringAssert.Contains("180", Node("auth.building.production.rate").GetComponent<Text>().text);
            var before = _ctx.GameState.Snapshot;
            yield return Tap("auth.building.collect", twice: true);
            Assert.AreEqual(1, _transport.Commands.Count);
            AssertCommand(_transport.Commands[0], LocalP1Action.CollectBuilding, before);
            Assert.AreEqual("building.collect", _transport.Commands[0].Endpoint);
            Assert.AreEqual(Farm, _transport.Commands[0].TargetId);
            Assert.IsTrue(_ctx.Bus.LocalBusy);
            Assert.AreEqual(1000, Amount(_ctx.GameState.Snapshot, "food"));
            AssertWalletDisplay("food", 1000);
            Assert.AreEqual(200, _ctx.GameState.Snapshot.Buildings.Single(b => b.Id == Farm).BufferAmount);
            Assert.IsNull(_ctx.GameState.LastAction);

            var read = NewRead();
            // Deliberately differs from old balance + the collection event.
            read.Wallet.Single(w => w.Id == "food").Amount = 1287;
            read.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            var frame = Ready(read);
            frame.ActionReceipt = Receipt("building.collect", read);
            frame.Rewards = Reward(read, "building.collect", "food", 200);
            CompleteCommand(frame); yield return Idle();
            Assert.AreEqual(1287, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.AreEqual(0, _ctx.GameState.Snapshot.Buildings.Single(b => b.Id == Farm).BufferAmount);
            Assert.AreEqual(AuthoritativeSurface.Modal, _view.VisibleSurface);
            yield return Tap("local.system.reward.dismiss");
            Assert.AreEqual(1, _transport.Commands.Count);
            Assert.AreEqual(1287, Amount(_ctx.GameState.Snapshot, "food"));
            AssertWalletDisplay("food", 1287);
            yield return Tap("auth.panel.close");
            yield return Tap("island.main.todo");
            Assert.IsNull(Find("auth.jobs.collect:" + Farm), "Hide empty buffers until a fresh read reports production");
            var replenished = NewRead();
            replenished.Buildings.Single(b => b.Id == Farm).BufferAmount = 17;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(replenished)));
            yield return Settle();
            Assert.IsNull(Find("auth.jobs.collect:server-hq"));
            yield return Tap("auth.jobs.collect:" + Farm, twice: true);
            Assert.AreEqual(2, _transport.Commands.Count);
            AssertCommand(_transport.Commands[1], LocalP1Action.CollectBuilding, replenished);
            Assert.AreEqual(Farm, _transport.Commands[1].TargetId);
            Assert.AreEqual(1287, Amount(_ctx.GameState.Snapshot, "food"));
            var collected = NewRead();
            collected.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            collected.Wallet.Single(w => w.Id == "food").Amount = 1304;
            CompleteCommand(Ready(collected));
            yield return Idle();
            Assert.IsNull(Find("auth.jobs.collect:" + Farm));
            AssertWalletDisplay("food", 1304);
            yield return Tap("auth.panel.close");
            Assert.IsNull(Find(markerId), "Zero production must not create a map shortcut");
            var mismatch = NewRead();
            var farm = mismatch.Buildings.Single(b => b.Id == Farm);
            farm.BufferAmount = 23;
            farm.BufferResource = "gold";
            Assert.IsTrue(_ctx.GameState.Apply(Ready(mismatch)));
            yield return Settle();
            Assert.IsNull(Find(markerId), "A known wallet resource alone cannot turn a farm into a gold producer");
            yield return Tap("island.main.todo");
            Assert.IsNull(Find("auth.jobs.collect:" + Farm));
            yield return Tap("auth.panel.close");
            Assert.IsTrue(_view.OpenSelection("building", Farm));
            yield return Settle();
            Assert.IsNull(Find("auth.building.collect"));
            yield return Tap("auth.panel.close");
            var production = NewRead();
            production.Buildings.Single(b => b.Id == Farm).BufferResource = "food";
            Assert.IsTrue(_ctx.GameState.Apply(Ready(production)));
            yield return Settle();
            Assert.AreEqual("23", Node(markerId).GetComponent<UiButton>().Label.text);
            Assert.AreEqual(2, _transport.Commands.Count, "Fresh production must never auto-collect");
            yield return Tap(markerId, twice: true);
            Assert.AreEqual(3, _transport.Commands.Count);
            AssertCommand(_transport.Commands[2], LocalP1Action.CollectBuilding, production);
            Assert.AreEqual(Farm, _transport.Commands[2].TargetId);
            Assert.IsNull(Find(markerId));
            AssertWalletDisplay("food", 1304);
            var received = NewRead();
            received.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            received.Wallet.Single(w => w.Id == "food").Amount = 1331;
            CompleteCommand(Ready(received));
            yield return Idle();
            AssertWalletDisplay("food", 1331);
            Assert.IsNull(Find(markerId));
        }

        [UnityTest]
        public IEnumerator Canvas_build_requires_review_and_sends_exact_signed_placement()
        {
            yield return StartReady();
            yield return Tap("island.main.build");
            yield return Tap("auth.build.definition:BLD_005");
            var world = _host.GetComponentInChildren<IslandWorld>(true);
            var pointer = world.Camera.PointerOverride;
            Assert.IsNotNull(pointer);
            Assert.IsNotNull(world.transform.Find("LocalPlanningGrid"));
            Assert.IsTrue(world.GhostTop.HasValue);
            Assert.IsTrue(Node("auth.build.review").GetComponent<UiButton>().Interactable);
            var spot = world.Camera.Cam.WorldToScreenPoint(new Vector3(41.5f, 0, 29.5f));
            world.Camera.SendMessage("Begin", (Vector2)spot);
            world.Camera.SendMessage("End");
            Assert.AreEqual("8", Node("auth.build.x").GetComponent<InputField>().text);
            Assert.AreEqual("-4", Node("auth.build.y").GetComponent<InputField>().text);
            Assert.AreEqual(41.5f, world.GhostTop.Value.x);
            Assert.AreEqual(29.5f, world.GhostTop.Value.z);
            yield return Type("auth.build.x", "14");
            var review = Node("auth.build.review").GetComponent<UiButton>();
            Assert.IsFalse(review.Interactable, "A 3x3 building may not cross the east edge");
            StringAssert.Contains("32", Node("auth.build.reason").GetComponent<Text>().text);
            yield return Type("auth.build.x", "-6");
            yield return Type("auth.build.y", "0");
            Assert.IsFalse(review.Interactable, "Cannot build over HQ");
            StringAssert.Contains("Main Hall", Node("auth.build.reason").GetComponent<Text>().text);
            review.SimulateClick();
            Assert.IsNull(Find("auth.confirmation"));
            yield return Tap("auth.build.find");
            Assert.IsTrue(review.Interactable, "The suggested position is geometrically clear");
            Assert.IsNull(Find("auth.confirmation"));
            Assert.IsEmpty(_transport.Commands);
            yield return Tap("auth.build.pan");
            Assert.IsNull(world.Camera.PointerOverride);
            yield return Tap("auth.build.pan");
            Assert.IsNotNull(world.Camera.PointerOverride);
            yield return Type("auth.build.x", "-7");
            yield return Type("auth.build.y", "9");
            yield return Tap("auth.build.rotate:270");
            var before = _ctx.GameState.Snapshot;
            Assert.IsEmpty(_transport.Commands, "Choosing a definition, anchor and rotation cannot admit a job");
            yield return Tap("auth.build.review");
            Assert.IsNotNull(Node("auth.confirmation"));
            Assert.IsNull(world.Camera.PointerOverride);
            Assert.IsNull(world.transform.Find("LocalPlanningGrid"));
            Assert.IsNull(world.GhostTop);
            pointer(spot);
            Assert.IsNull(world.GhostTop, "A retired gesture cannot revive the preview behind the confirmation");
            Assert.IsEmpty(_transport.Commands, "Opening a quote cannot spend resources");
            Assert.IsFalse(_view.SceneInputEnabled);
            yield return Tap("auth.confirm", twice: true);
            Assert.AreEqual(1, _transport.Commands.Count);
            var sent = _transport.Commands.Single();
            AssertCommand(sent, LocalP1Action.CreateBuilding, before);
            Assert.AreEqual("building.create", sent.Endpoint);
            Assert.AreEqual("BLD_005", sent.DefinitionId);
            Assert.AreEqual(-7, sent.X); Assert.AreEqual(9, sent.Y); Assert.AreEqual(270, sent.Rotation);
            Assert.AreEqual(10000, Amount(_ctx.GameState.Snapshot, "gold"));
            Assert.AreEqual(3, _ctx.GameState.Snapshot.Buildings.Length);
            var read = NewRead();
            read.Wallet.Single(w => w.Id == "gold").Amount = 9731;
            read.Jobs = read.Jobs.Concat(new[] { new SliceSnapshot.JobRow { Id = "server-build", Kind = "build",
                State = "started", TargetId = "server-unpublished-building", HasEndAt = true,
                EndAtMilliseconds = read.AsOfMilliseconds + 120000 } }).ToArray();
            var frame = Ready(read); frame.ActionReceipt = Receipt("building.create", read);
            CompleteCommand(frame); yield return Idle();
            Assert.AreEqual(9731, Amount(_ctx.GameState.Snapshot, "gold"));
            AssertWalletDisplay("gold", 9731);
            Assert.AreEqual(3, _ctx.GameState.Snapshot.Buildings.Length, "A build receipt cannot invent a published structure");
            Assert.AreEqual("server-unpublished-building", _ctx.GameState.Snapshot.Jobs.Single(j => j.Id == "server-build").TargetId);
        }

        [UnityTest]
        public IEnumerator Upgrade_marker_shares_the_producer_without_covering_collect_and_loses_the_bar_on_rebind()
        {
            _transport.Current.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            world.Camera.MoveTo(world.CenterOf(Farm).Value, IslandCamera.MidDistance, instant: true);
            var read = NewRead();
            var job = new SliceSnapshot.JobRow { Id = "upgrade", Kind = "build", TargetId = Farm,
                State = "started", HasEndAt = true, EndAtMilliseconds = read.AsOfMilliseconds + 90000 };
            read.Jobs = new[] { job };
            var frame = Ready(read);
            frame.ActionReceipt = Receipt("building.upgrade", read);
            frame.ActionReceipt.Build = new LocalBuildConfirmation { JobId = job.Id, BuildingId = Farm,
                ConfirmedAt = read.AsOfMilliseconds, DueAt = job.EndAtMilliseconds };
            Assert.IsTrue(_ctx.GameState.Apply(frame));
            yield return Settle();
            const string id = "auth.map.upgrade:upgrade";
            Assert.IsNull(Find("auth.panel"));
            var timer = Node(id);
            var harvest = Node("auth.map.collect:" + Farm);
            Assert.IsFalse(ScreenBounds((RectTransform)timer.transform).Overlaps(ScreenBounds((RectTransform)harvest.transform)));
            Assert.IsNotNull(timer.GetComponentInChildren<ProgressBar>());
            var dock = _host.GetComponentInChildren<BuilderSlotView>();
            Assert.IsNotNull(dock.GetComponentInChildren<ProgressBar>());
            yield return Tap(id);
            Assert.IsNotNull(Find("auth.job.building:" + Farm));
            Assert.IsEmpty(_transport.Commands);
            yield return Tap("auth.panel.close");
            var rebound = NewRead();
            rebound.Epoch++;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(rebound)));
            yield return Settle();
            Assert.IsNull(Node(id).GetComponentInChildren<ProgressBar>(), "Fresh session has a deadline only");
            var done = NewRead();
            done.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            done.Buildings.Single(b => b.Id == Farm).Level++;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(done)));
            yield return Settle();
            Assert.IsNull(Find(id));
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_scenery_toggle_and_placement_keep_the_map_interactive()
        {
            const string key = "Dravio.Local.Landscape.v1";
            bool hadPref = PlayerPrefs.HasKey(key);
            int prior = PlayerPrefs.GetInt(key, 1);
            try
            {
                yield return StartReady();
                var world = _host.GetComponentInChildren<IslandWorld>();
                yield return Tap("island.side.settings");
                if (prior == 0) yield return Tap("auth.settings.landscape");
                var garden = world.transform.Find("LocalGarden");
                Assert.IsNotNull(garden);
                Assert.IsTrue(garden.gameObject.activeInHierarchy);
                Assert.Greater(garden.GetComponent<MeshFilter>().sharedMesh.vertexCount, 0);
                Assert.IsNull(garden.GetComponentInChildren<Collider>());
                yield return Tap("auth.settings.landscape");
                Assert.IsFalse(garden.gameObject.activeSelf);
                yield return Tap("auth.settings.landscape");
                Assert.IsTrue(garden.gameObject.activeSelf);
                yield return Tap("auth.panel.close");
                yield return Tap("island.main.build");
                Assert.IsFalse(garden.gameObject.activeSelf);
                yield return Tap("auth.panel.close");
                Assert.IsTrue(garden.gameObject.activeSelf);
                Assert.IsTrue(_view.SceneInputEnabled);
                Assert.IsEmpty(_transport.Commands);
            }
            finally
            {
                if (hadPref) PlayerPrefs.SetInt(key, prior);
                else PlayerPrefs.DeleteKey(key);
            }
        }

        [UnityTest]
        public IEnumerator Canvas_upgrade_prerequisite_navigates_without_submitting()
        {
            _transport.Current.HqLevel = 1;
            _transport.Current.Buildings.Single(b => b.Id == "server-hq").Level = 1;
            yield return StartReady();
            yield return TapPlain("island.hud.avatar");
            yield return Tap("auth.select.building:" + Farm);
            StringAssert.Contains("2", Node("auth.upgrade.gate").GetComponent<Text>().text);
            Assert.IsNull(Find("auth.building.upgrade.review"));
            yield return Tap("auth.upgrade.hq");
            StringAssert.Contains("Main Hall", Node("auth.building.title").GetComponent<Text>().text);
            Assert.IsNotNull(Find("auth.building.upgrade.review"));
            Assert.IsNull(Find("auth.confirmation"));
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_upgrade_cancel_and_stale_confirmation_send_nothing()
        {
            yield return StartReady();
            yield return TapPlain("island.hud.avatar");
            yield return Tap("auth.select.building:" + Farm);
            StringAssert.Contains("212", Node("auth.upgrade.change.0").GetComponent<Text>().text);
            StringAssert.Contains("1,780", Node("auth.upgrade.change.1").GetComponent<Text>().text);
            StringAssert.Contains("2m 30s", Node("auth.upgrade.time").GetComponent<Text>().text);
            var price = Node("auth.upgrade.price.gold").GetComponent<Text>().text;
            StringAssert.Contains("264", price);
            StringAssert.Contains("9,875", price);
            yield return Tap("auth.building.upgrade.review");
            Assert.AreEqual(price, Node("auth.confirm.price.gold").GetComponent<Text>().text);
            yield return Tap("auth.cancel");
            Assert.IsEmpty(_transport.Commands, "Cancel must not enqueue or submit an upgrade");
            Assert.AreEqual(10000, Amount(_ctx.GameState.Snapshot, "gold"));
            yield return Tap("auth.building.upgrade.review");
            var retiredConfirm = Node("auth.confirm");
            var read = NewRead();
            Assert.IsTrue(_ctx.GameState.Apply(Ready(read)));
            // Deliver the old click before the next view update: the command's
            // original checkpoint must still fence a UI-frame race.
            DispatchClick(retiredConfirm.gameObject, Center((RectTransform)retiredConfirm.transform));
            Assert.IsEmpty(_transport.Commands, "A stale displayed quote must never be silently rebound to the new read");
            yield return Settle();
            var stale = Find("auth.confirm");
            if (stale != null)
            {
                Assert.IsFalse(stale.GetComponent<UiButton>().Interactable);
                yield return Tap("auth.cancel");
            }
            Assert.IsTrue(_view.OpenSelection("building", Farm));
            yield return Settle();
            yield return Tap("auth.building.upgrade.review");
            yield return Tap("auth.confirm");
            Assert.AreEqual(1, _transport.Commands.Count);
            AssertCommand(_transport.Commands.Single(), LocalP1Action.UpgradeBuilding, read);
            Assert.AreEqual("building.upgrade", _transport.Commands.Single().Endpoint);
            Assert.AreEqual(Farm, _transport.Commands.Single().TargetId);
            Assert.AreEqual(1, _ctx.GameState.Snapshot.Buildings.Single(b => b.Id == Farm).Level);
            var admitted = NewRead();
            admitted.Wallet.Single(w => w.Id == "gold").Amount = 9123;
            admitted.Jobs = admitted.Jobs.Concat(new[] { new SliceSnapshot.JobRow { Id = "server-upgrade", Kind = "build",
                State = "started", TargetId = Farm, HasEndAt = true, EndAtMilliseconds = admitted.AsOfMilliseconds + 150000 } }).ToArray();
            var frame = Ready(admitted); frame.ActionReceipt = Receipt("building.upgrade", admitted);
            CompleteCommand(frame); yield return Idle();
            Assert.AreEqual(1, _ctx.GameState.Snapshot.Buildings.Single(b => b.Id == Farm).Level,
                "Admission is not completion; only the server's later read may raise the level");
            Assert.AreEqual(Farm, _ctx.GameState.Snapshot.Jobs.Single(j => j.Id == "server-upgrade").TargetId);
            var farm = _host.GetComponentsInChildren<WorldBuilding>().Single(b => b.Id == Farm);
            Assert.IsTrue(farm.Busy);
            AssertWalletDisplay("gold", 9123);
            // Move the verified clock past the deadline. A read returning the
            // same job must not trigger another read per frame.
            var due = NewRead();
            due.AsOfMilliseconds = admitted.AsOfMilliseconds + 151000;
            _transport.Current = due;
            var afterBattle = Ready(due);
            afterBattle.ActionReceipt = Receipt("battle.resolve", due);
            Assert.IsTrue(_ctx.GameState.Apply(afterBattle));
            yield return Settle();
            yield return Idle();
            CollectionAssert.AreEqual(new[] { LocalOperation.Connect, LocalOperation.Refresh }, _transport.Operations);
            Assert.AreEqual(1, _transport.Commands.Count);
            Assert.AreEqual(1, _ctx.GameState.Snapshot.Buildings.Single(b => b.Id == Farm).Level);
            Assert.IsTrue(farm.Busy, "The clock cannot settle a job");
            var settled = NewRead();
            settled.Jobs = settled.Jobs.Where(j => j.Id != "server-upgrade").ToArray();
            settled.Buildings.Single(b => b.Id == Farm).Level = 2;
            _transport.Current = settled;
            Assert.IsTrue(_ctx.Bus.LocalAction(LocalOperation.Refresh));
            yield return Idle();
            Assert.AreEqual(2, _ctx.GameState.Snapshot.Buildings.Single(b => b.Id == Farm).Level);
            Assert.IsFalse(farm.Busy);
            Assert.AreEqual(1, _transport.Commands.Count);
        }

        [UnityTest]
        public IEnumerator Canvas_quest_claim_preserves_period_and_deduplicates_reward()
        {
            _transport.Current.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            _transport.Current.HqLevel = 1;
            _transport.Current.Buildings.Single(b => b.Id == "server-hq").Level = 1;
            yield return StartReady();
            yield return Tap("auth.goal.hq");
            Assert.IsNotNull(Find("auth.building.upgrade.review"));
            Assert.IsNull(Find("auth.confirmation"));
            Assert.IsEmpty(_transport.Commands, "Goal guidance is navigation only");
            yield return Tap("auth.panel.close");
            yield return Tap("island.side.quest");
            var before = _ctx.GameState.Snapshot;
            yield return Tap("auth.quest.claim:" + Quest + ":" + QuestPeriod, twice: true);
            Assert.AreEqual(1, _transport.Commands.Count);
            var sent = _transport.Commands.Single();
            AssertCommand(sent, LocalP1Action.ClaimQuest, before);
            Assert.AreEqual("quest.claim", sent.Endpoint);
            Assert.AreEqual(Quest, sent.TargetId); Assert.AreEqual(QuestPeriod, sent.PeriodId);
            Assert.IsFalse(_ctx.GameState.Snapshot.Quests.Single(q => q.PeriodId == QuestPeriod).Claimed);
            var read = NewRead();
            read.Quests.Single(q => q.PeriodId == QuestPeriod).Claimed = true;
            read.Quests.Single(q => q.PeriodId == QuestPeriod).Claimable = false;
            read.Wallet.Single(w => w.Id == "gold").Amount = 10123;
            var frame = Ready(read); frame.ActionReceipt = Receipt("quest.claim", read);
            frame.Rewards = Reward(read, "quest.claim", "gold", 99);
            CompleteCommand(frame); yield return Idle();
            Assert.AreEqual(AuthoritativeSurface.Modal, _view.VisibleSurface);
            Assert.AreEqual(10123, Amount(_ctx.GameState.Snapshot, "gold"));
            yield return Tap("local.system.reward.dismiss");
            Assert.IsTrue(_ctx.GameState.Apply(frame)); yield return Settle();
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface, "An exact reward receipt replay cannot reopen its dialog");
            Assert.IsNull(Find("local.system.reward.dismiss"));
            Assert.AreEqual(1, _transport.Commands.Count);
            Assert.AreEqual(10123, Amount(_ctx.GameState.Snapshot, "gold"));
            AssertWalletDisplay("gold", 10123);
        }

        IEnumerator CheckRestingSpot(IslandWorld world, WorldDragon actor)
        {
            Vector3 original = actor.Home;
            void Pick(int x, int z)
            {
                world.Camera.MoveTo(new Vector3(32, 0, 32), IslandCamera.MidDistance, instant: true);
                var point = world.Camera.Cam.WorldToScreenPoint(new Vector3(x, 0, z));
                world.Camera.SendMessage("Begin", (Vector2)point);
                world.Camera.SendMessage("End");
            }
            yield return Tap("auth.rest.choose");
            Assert.IsFalse(Node("auth.rest.save").GetComponent<UiButton>().Interactable);
            Pick(40, 33); // inside the published farm
            yield return Settle();
            Assert.IsFalse(Node("auth.rest.save").GetComponent<UiButton>().Interactable);
            Pick(40, 24);
            yield return Settle();
            Assert.IsTrue(Node("auth.rest.save").GetComponent<UiButton>().Interactable);
            Assert.AreEqual(original, actor.Home);
            Assert.IsNotNull(world.transform.Find("RestCandidate"));
            yield return Tap("auth.rest.cancel");
            Assert.AreEqual(original, actor.Home);
            Assert.IsNull(world.transform.Find("RestCandidate"));
            yield return Tap("auth.rest.choose");
            Pick(40, 24);
            yield return Settle();
            var retiredSave = Node("auth.rest.save").GetComponent<UiButton>();
            Assert.IsTrue(_ctx.GameState.Apply(Ready(NewRead())));
            retiredSave.SimulateClick();
            yield return Settle();
            Assert.AreEqual(original, actor.Home, "A stale draft must be discarded");
            Assert.IsFalse(Node("auth.rest.save").GetComponent<UiButton>().Interactable);
            Pick(40, 24);
            yield return Settle();
            yield return Tap("auth.rest.save");
            Assert.AreEqual(new Vector3(40, 0, 24), actor.Home);
            Assert.IsTrue(_ctx.GameState.Apply(Ready(NewRead())));
            yield return Settle();
            Assert.AreEqual(new Vector3(40, 0, 24), actor.Home, "The saved home must survive a fresh read");
            yield return Tap("auth.rest.choose");
            yield return Tap("auth.rest.auto");
            Assert.AreEqual(original, actor.Home);
            Assert.IsEmpty(_transport.Commands, "Resting spots are local visual preferences");
        }

        [UnityTest]
        public IEnumerator Canvas_feed_pending_retry_keeps_original_command_and_server_stats()
        {
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            var actor = world.GetComponentsInChildren<WorldDragon>().Single();
            var screen = world.DragonScreen(Dragon).Value;
            Assert.AreEqual(Dragon, world.PickDragon(screen));
            world.Camera.SendMessage("Begin", screen);
            world.Camera.SendMessage("End");
            yield return Settle();
            Assert.IsNull(Find("auth.dragon.preview"), "An on-island dragon should have a single model");
            Assert.IsEmpty(_transport.Commands);
            Assert.IsFalse(actor.Happy, "Reduced motion disables tap animation");
            yield return CheckRestingSpot(world, actor);
            yield return Type("auth.care.quantity", "17");
            var shown = _ctx.GameState.Snapshot;
            yield return Tap("auth.care.review");
            Assert.IsEmpty(_transport.Commands);
            yield return Tap("auth.confirm", twice: true);
            Assert.AreEqual(1, _transport.Commands.Count);
            var sent = _transport.Commands.Single();
            AssertCommand(sent, LocalP1Action.FeedDragon, shown);
            Assert.AreEqual("dragon.feed", sent.Endpoint);
            Assert.AreEqual(Dragon, sent.TargetId); Assert.AreEqual(17, sent.FoodQuantity);
            Assert.AreEqual(1000, Amount(_ctx.GameState.Snapshot, "food"));
            CompleteCommand(new LocalTransportFrame { HasSnapshot = true, Snapshot = shown, Pending = true,
                CanStart = false, Status = "Scripted lost reply; original request remains pending" });
            yield return Idle();
            Assert.IsTrue(_ctx.GameState.Pending); Assert.IsFalse(_ctx.GameState.CanWrite);
            Assert.AreEqual(100000, _ctx.GameState.Snapshot.ActiveDragons.Single().SatietyMilli);
            Assert.IsNull(_ctx.GameState.LastAction);
            yield return Tap("auth.retry", twice: true);
            Assert.AreEqual(1, _transport.Operations.Count(op => op == LocalOperation.RetryPending));
            Assert.AreEqual(1, _transport.Commands.Count,
                "Retry must delegate recovery to the existing transport, not construct another food command");
            Assert.AreEqual(17, _transport.Commands.Single().FoodQuantity);
            Assert.IsTrue(_ctx.Bus.LocalBusy);
            Assert.AreEqual(1000, Amount(_ctx.GameState.Snapshot, "food"));
            var read = NewRead();
            // Event and current read differ intentionally: other server work and
            // elapsed biology must not be overwritten by receipt arithmetic.
            read.Wallet.Single(w => w.Id == "food").Amount = 963;
            read.ActiveDragons.Single().SatietyMilli = 97000;
            read.ActiveDragons.Single().Level = 3;
            var frame = Ready(read); frame.ActionReceipt = Receipt("dragon.feed", read);
            frame.ActionReceipt.Feed = new LocalFeedResult { DragonId = Dragon, ConsumedFood = 17, XpGranted = 17,
                SatietyBeforeMilli = 100000, SatietyAfterMilli = 100000 };
            _transport.Current = read; _transport.Retry.SetResult(frame); yield return Idle();
            Assert.IsFalse(_ctx.GameState.Pending); Assert.IsTrue(_ctx.GameState.CanWrite);
            Assert.AreEqual(963, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.AreEqual(97000, _ctx.GameState.Snapshot.ActiveDragons.Single().SatietyMilli);
            Assert.AreEqual(3, _ctx.GameState.Snapshot.ActiveDragons.Single().Level);
            Assert.AreEqual(100000, _ctx.GameState.LastAction.Feed.SatietyAfterMilli);
            Assert.AreEqual(17, _ctx.GameState.LastAction.Feed.XpGranted);
            Assert.AreEqual(1, _transport.Commands.Count);
            AssertWalletDisplay("food", 963);
            Assert.IsEmpty(world.GetComponentsInChildren<Hearts>());
            var mature = NewRead();
            mature.ActiveDragons.Single().Age = "juvenile";
            Assert.IsTrue(_ctx.GameState.Apply(Ready(mature)));
            yield return Settle();
            Assert.AreNotSame(actor, world.GetComponentsInChildren<WorldDragon>().Single());
            var away = NewRead();
            away.ActiveDragons.Single().Activity = "away_mission";
            Assert.IsTrue(_ctx.GameState.Apply(Ready(away)));
            yield return Settle();
            Assert.IsNull(world.DragonScreen(Dragon));
            Assert.IsNotNull(Find("auth.dragon.preview"));
            Assert.AreEqual(1, _transport.Commands.Count);
        }

        [UnityTest]
        public IEnumerator Canvas_modal_and_takeover_raycasts_fence_the_island()
        {
            yield return StartReady();
            var retainedHudBuild = Node("island.main.build");
            _view.HandleBack(); // Queue the exit modal while the shared button is still rendered.
            Assert.AreEqual(AuthoritativeSurface.Modal, _view.VisibleSurface);
            DispatchClick(retainedHudBuild.gameObject, Center((RectTransform)retainedHudBuild.transform));
            Assert.IsEmpty(_transport.Commands);
            _view.HandleBack();
            yield return Settle();
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);
            Assert.IsNull(Find("auth.panel"), "A retained shared HUD callback cannot navigate behind a system modal");
            Assert.IsTrue(_view.SceneInputEnabled);
            yield return TapPlain("island.hud.avatar");
            yield return Tap("auth.select.building:" + Farm);
            var retiredCollect = Node("auth.building.collect");
            _view.HandleBack(); // Clear selection, without a view rebuild yet.
            _view.HandleBack(); // Queue exit confirmation immediately.
            Assert.AreEqual(AuthoritativeSurface.Modal, _view.VisibleSurface);
            DispatchClick(retiredCollect.gameObject, Center((RectTransform)retiredCollect.transform));
            Assert.IsEmpty(_transport.Commands,
                "A newly queued system modal must fence retained island callbacks before the next Update");
            _view.HandleBack(); // Dismiss exit without choosing to quit.
            yield return Settle();
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);
            yield return Tap("island.main.dragons");
            yield return Tap("auth.select.dragon:" + Dragon);
            var retainedHudQuest = Node("island.side.quest");
            yield return Tap("auth.care.review");
            DispatchClick(retainedHudQuest.gameObject, Center((RectTransform)retainedHudQuest.transform));
            yield return Settle();
            Assert.IsNotNull(Find("auth.confirmation"));
            Assert.IsNotNull(Find("auth.care.review"), "A retained shared shortcut cannot replace the panel under its food confirmation");
            Assert.IsEmpty(_transport.Commands);
            var retiredCancel = Node("auth.cancel");
            var retainedReview = Node("auth.care.review");
            _view.HandleBack();
            Assert.IsNull(Find("auth.confirmation"));
            DispatchClick(retainedReview.gameObject, Center((RectTransform)retainedReview.transform));
            Assert.IsNotNull(Find("auth.confirmation"), "The next explicit review opens another confirmation");
            DispatchClick(retiredCancel.gameObject, Center((RectTransform)retiredCancel.transform));
            Assert.IsNotNull(Find("auth.confirmation"),
                "A retired Cancel callback must not close the confirmation opened after it");
            Assert.IsEmpty(_transport.Commands);
            yield return Settle();
            Assert.IsFalse(_view.SceneInputEnabled);
            Assert.IsFalse(_view.OpenIslandFocus(DeepLink.IslandFocus("building", Farm)),
                "A deep link must not hide an unsubmitted food confirmation");
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);
            Assert.IsNotNull(Find("auth.confirmation"));
            var blocker = Node("auth.confirmation.blocker");
            var confirmation = Node("auth.confirmation");
            // A fixed screen percentage can land on Confirm at a 4:3 viewport.
            // Verify real panel geometry before dispatching a background click.
            var point = OutsidePanel((RectTransform)blocker.transform, (RectTransform)confirmation.transform);
            Assert.IsFalse(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)confirmation.transform, point, null));
            var hits = Hits(point);
            Assert.IsNotEmpty(hits);
            Assert.AreSame(blocker.gameObject, hits[0].gameObject,
                "The confirmation scrim itself must own raycasts outside the panel");
            DispatchClick(hits[0].gameObject, point);
            Assert.IsEmpty(_transport.Commands);
            var frame = Ready(_ctx.GameState.Snapshot);
            frame.Rewards = Reward(frame.Snapshot, "building.collect", "food", 7);
            Assert.IsTrue(_ctx.GameState.Apply(frame)); yield return Settle();
            Assert.AreEqual(AuthoritativeSurface.Modal, _view.VisibleSurface);
            Assert.IsFalse(_view.SceneInputEnabled);
            hits = Hits(point);
            Assert.IsNotEmpty(hits);
            Assert.IsTrue(Under(hits[0].gameObject.transform, _view.SystemCanvasRoot));
            Assert.IsTrue(_ctx.GameState.Apply(new LocalTransportFrame { TakeoverRequired = true }));
            yield return Settle();
            Assert.AreEqual(AuthoritativeSurface.SessionChallenge, _view.VisibleSurface);
            Assert.IsNull(Find("local.system.reward.dismiss"), "A queued reward cannot supersede the session challenge");
            Assert.IsNull(Find("auth.confirm"));
            Assert.IsFalse(_view.SceneInputEnabled);
            hits = Hits(point);
            Assert.IsNotEmpty(hits);
            Assert.IsTrue(Under(hits[0].gameObject.transform, _view.SystemCanvasRoot));
            yield return Tap("local.system.takeover.begin");
            Assert.AreEqual(0, _transport.Operations.Count(op => op == LocalOperation.ConfirmTakeover));
            var retiredTakeover = Node("local.system.takeover.confirm");
            _view.HandleBack();
            // Back retires the reviewed decision immediately, before deferred
            // Canvas rebuilding can deactivate the old pointer target.
            DispatchClick(retiredTakeover.gameObject, Center((RectTransform)retiredTakeover.transform));
            Assert.AreEqual(0, _transport.Operations.Count(op => op == LocalOperation.ConfirmTakeover));
            Assert.AreEqual(AuthoritativeSurface.SessionChallenge, _view.VisibleSurface);
            yield return Settle();
            yield return Tap("local.system.takeover.begin");
            yield return Tap("local.system.takeover.cancel");
            Assert.AreEqual(0, _transport.Operations.Count(op => op == LocalOperation.ConfirmTakeover));
            yield return Tap("local.system.takeover.begin");
            yield return Tap("local.system.takeover.confirm", twice: true);
            Assert.AreEqual(1, _transport.Operations.Count(op => op == LocalOperation.ConfirmTakeover));
            Assert.IsEmpty(_transport.Commands);
            var recovered = NewRead(); recovered.Epoch++;
            _transport.Current = recovered; _transport.Takeover.SetResult(Ready(recovered)); yield return Idle();
            Assert.AreEqual(AuthoritativeSurface.Modal, _view.VisibleSurface, "The session challenge must preserve the already queued reward");
            yield return Tap("local.system.reward.dismiss");
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);
            Assert.IsNull(Find("auth.confirm"), "A previous epoch's food confirmation must stay retired");
            Assert.IsTrue(_view.SceneInputEnabled);
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_boot_retry_requires_an_explicit_control()
        {
            Assert.IsTrue(_ctx.Startup.Begin());
            yield return Settle();
            Assert.AreEqual(AuthoritativeSurface.Boot, _view.VisibleSurface);
            Assert.IsFalse(_view.SceneInputEnabled);
            var display = _host.GetComponentInChildren<UiDisplayCamera>(true);
            Assert.IsNotNull(display, "Local boot needs display output before an island camera exists");
            Assert.IsNull(_host.GetComponentInChildren<Dravio.UI.World.IslandWorld>(true));
            Assert.IsTrue(Camera.allCameras.Any(c => c.isActiveAndEnabled && c.cameraType == CameraType.Game &&
                c.targetDisplay == 0 && c.targetTexture == null), "Boot Canvas must have an active Game display camera");
            _transport.Bootstrap.SetException(new InvalidOperationException("Scripted unavailable bootstrap"));
            yield return Idle();
            Assert.AreEqual(AuthoritativeSurface.Boot, _view.VisibleSurface);
            Assert.IsFalse(_ctx.GameState.CanWrite);
            Assert.IsTrue(Camera.allCameras.Any(c => c.isActiveAndEnabled && c.cameraType == CameraType.Game &&
                c.targetDisplay == 0 && c.targetTexture == null), "Failed boot must retain display output for Retry");
            CollectionAssert.AreEqual(new[] { LocalOperation.Connect }, _transport.Operations);
            yield return Tap("local.system.boot.retry", twice: true);
            CollectionAssert.AreEqual(new[] { LocalOperation.Connect, LocalOperation.NewSession }, _transport.Operations);
            Assert.IsTrue(_ctx.Bus.LocalBusy);
            Assert.IsFalse(_view.SceneInputEnabled);
            _transport.Recovery.SetResult(Ready(_transport.Current)); yield return Idle();
            for (int i = 0; i < 120 && _view.VisibleSurface != AuthoritativeSurface.Island; i++) yield return null;
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);
            Assert.IsTrue(_ctx.GameState.CanWrite);
            Assert.IsEmpty(_transport.Commands);
            yield return Settle();
            var world = _host.GetComponentInChildren<Dravio.UI.World.IslandWorld>(true);
            Assert.IsNotNull(world);
            Assert.IsTrue(world.SceneVisible && world.Camera.Cam.isActiveAndEnabled);
            Assert.IsFalse(display.GetComponent<Camera>().enabled,
                "The clear-only camera must yield after the actual island starts rendering");
        }

        void Measure(string scenario, List<string> failures)
        {
            Canvas.ForceUpdateCanvases();
            string prefix = Loc.Current + " " + Mathf.RoundToInt(DisplaySettings.TextScale * 100) + "% " + scenario;
            foreach (var root in new[] { _view.CanvasRoot, _view.SystemCanvasRoot })
            {
                if (root == null || !root.gameObject.activeInHierarchy) continue;
                foreach (var issue in TextOverflowProbe.Run(root)) failures.Add(prefix + " " + issue.UxId + ": " + issue.Problem);
                foreach (var text in root.GetComponentsInChildren<Text>(false))
                    if (text.resizeTextForBestFit) failures.Add(prefix + " " + text.name + ": accessibility text is being shrunk");
                foreach (var input in root.GetComponentsInChildren<InputField>(false))
                {
                    var r = ((RectTransform)input.transform).rect;
                    if (r.width < 47.5f || r.height < 47.5f) failures.Add(prefix + " input: touch area is smaller than 48 dp");
                }
            }
        }

        [UnityTest]
        public IEnumerator Canvas_vi_en_text_scale_and_touch_targets_stay_usable()
        {
            yield return StartReady();
            var failures = new List<string>();
            var initialCaption = Node("island.main.build").GetComponent<UiButton>().Caption;
            Assert.IsNotNull(initialCaption, "The shared Round button must display its accessible caption");
            int baseButtonFont = initialCaption.fontSize;
            Assert.Greater(baseButtonFont, 0);
            foreach (var language in new[] { Lang.Vi, Lang.En })
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f })
            {
                if (Find("auth.panel.close") != null) yield return Tap("auth.panel.close");
                Loc.SetLang(language); DisplaySettings.TextScale = scale;
                yield return Settle();
                Assert.AreEqual(Mathf.RoundToInt(baseButtonFont * scale),
                    Node("island.main.build").GetComponent<UiButton>().Caption.fontSize,
                    "The actual Canvas must apply the requested text scale, without shrinking to pass geometry checks");
                TestContext.WriteLine("Authoritative Canvas geometry: language=" + language + "; textScale=" + scale +
                    "; screenPx=" + Screen.width + "x" + Screen.height + "; safeAreaPx=" + Screen.safeArea +
                    "; uiScale=" + DisplaySettings.UiScale);
                Measure("shared island HUD", failures);
                yield return TapPlain("island.hud.avatar"); Measure("overview", failures);
                yield return Tap("auth.select.building:" + Farm); Measure("building", failures);
                yield return Tap("auth.building.upgrade.review"); Measure("upgrade confirmation", failures);
                yield return Tap("auth.cancel");
                yield return Tap("auth.panel.close");
                yield return Tap("island.main.build");
                yield return Tap("auth.build.definition:BLD_005");
                yield return Type("auth.build.x", "-7"); yield return Type("auth.build.y", "9");
                Measure("build", failures);
                yield return Tap("auth.build.review"); Measure("build confirmation", failures);
                yield return Tap("auth.cancel");
                yield return Tap("auth.panel.close");
                yield return Tap("island.main.todo"); Measure("jobs", failures);
                yield return Tap("auth.panel.close");
                yield return Tap("island.side.quest"); Measure("quests", failures);
                yield return Tap("auth.panel.close");
                yield return Tap("island.main.dragons"); Measure("dragons", failures);
                yield return Tap("auth.select.dragon:" + Dragon);
                yield return Type("auth.care.quantity", "17"); Measure("dragon care", failures);
                yield return Tap("auth.care.review"); Measure("feed confirmation", failures);
                yield return Tap("auth.cancel");
                var frame = Ready(_ctx.GameState.Snapshot);
                frame.Rewards = Reward(frame.Snapshot, "quest.claim", "food", 7);
                Assert.IsTrue(_ctx.GameState.Apply(frame)); yield return Settle();
                // A link received under a modal stays queued until that modal
                // closes. The normal unblocked link opens selection directly.
                var rewardButton = Node("local.system.reward.dismiss");
                Reveal((RectTransform)rewardButton.transform);
                var rewardScroll = rewardButton.GetComponentInParent<ScrollRect>();
                Assert.IsNotNull(rewardScroll);
                var rewardPosition = rewardScroll.content.anchoredPosition;
                float rewardNormalizedPosition = rewardScroll.verticalNormalizedPosition;
                Assert.IsTrue(_view.OpenIslandFocus(DeepLink.IslandFocus("building", Farm)));
                Assert.AreEqual(AuthoritativeSurface.Modal, _view.VisibleSurface);
                yield return Settle();
                var retainedReward = Node("local.system.reward.dismiss");
                Assert.AreSame(rewardButton, retainedReward,
                    "Queuing navigation behind a modal must not replace its displayed controls");
                Assert.AreSame(rewardScroll, retainedReward.GetComponentInParent<ScrollRect>(),
                    "A hidden focus change must preserve the modal's current scroll view");
                Assert.LessOrEqual(Vector2.Distance(rewardPosition, rewardScroll.content.anchoredPosition), 0.5f,
                    "Queuing a focus link must not move the reward content");
                Assert.AreEqual(rewardNormalizedPosition, rewardScroll.verticalNormalizedPosition, 0.001f);
                Measure("reward", failures);
                yield return Tap("local.system.reward.dismiss");
                Assert.AreEqual(AuthoritativeSurface.Focus, _view.VisibleSurface);
                Measure("focus", failures);
                yield return Tap("local.system.focus.open");
            }
            Assert.IsEmpty(_transport.Commands, "Layout inspection, selection and cancelling quotes must not send gameplay commands");
            foreach (string failure in failures.Distinct()) TestContext.WriteLine(failure);
            Assert.IsEmpty(failures, "Authoritative Canvas layout findings: " + failures.Count + "; see test output");
        }
    }
}
#endif
