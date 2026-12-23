#if UNITY_EDITOR
using System.Linq;
using System.Collections;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    /// <summary>
    /// Ca UI tối thiểu theo H08 §10 trên kho giả: phần tử UX08 tồn tại, khóa có lý do, mất mạng khóa nút ghi,
    /// ngăn xếp tối đa 2 lớp. Tìm node theo UxId, không theo tên GameObject.
    /// </summary>
    public class UiShellTests
    {
        GameObject _services;
        GameObject _eventSystem;
        UiRoot _root;
        GameContext _ctx;
        System.Action<string> _previousDisabledReason;
        bool _capturedDisabledReason;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Loc.SetLang(Lang.Vi);
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            _services = new GameObject("Services");
            long now = 1_800_000_000;
            var state = FakeIsland.Create(now);
            _ctx = new GameContext
            {
                State = state,
                Clock = new FixedClock(now),
                Rules = P1Rules.Default,
                Uid = "test-uid",
            };
            _ctx.Bus = _services.AddComponent<CommandBus>();
            _ctx.Bus.FakeLatencySeconds = 0.05f;
            _ctx.Bus.Init(_ctx, new FakeServer(state, P1Rules.Default, () => now));
            _ctx.Portraits = _services.AddComponent<PortraitService>();
            _ctx.Portraits.Init(new PngCodec(), System.IO.Path.Combine(Application.temporaryCachePath, "portraits-test"));
            _previousDisabledReason = UiButton.ShowDisabledReason;
            _capturedDisabledReason = true;
            _root = UiRoot.Create(_ctx);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // Create assigns ctx.Root before building the scene. If it throws,
            // _root has not been assigned, but that partial root still owns a world.
            var root = _root;
            if (root == null && _ctx != null) root = _ctx.Root;
            if (root != null) Object.Destroy(root.gameObject);
            if (_ctx != null) _ctx.Root = null;
            if (_capturedDisabledReason)
            {
                UiButton.ShowDisabledReason = _previousDisabledReason;
                _previousDisabledReason = null;
                _capturedDisabledReason = false;
            }
            if (_services != null) Object.Destroy(_services);
            if (_eventSystem != null) Object.Destroy(_eventSystem);
            _root = null;
            _services = null;
            _eventSystem = null;
            _ctx = null;
            yield return null;
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Island_dragon_badges_keep_visibility_and_components_through_refresh()
        {
            var scene = _root.LayerRoot(UiRoot.Layer.Scene).GetComponentInChildren<Dravio.UI.Screens.IslandScene>();
            var badges = UxId.All(scene.transform, true).Where(u => u.Value == "island.scene.dragon_icon").ToArray();
            Assert.AreEqual(_ctx.State.Dragons.Count, badges.Length);
            foreach (var badge in badges)
            {
                Assert.AreEqual(1, badge.GetComponents<CanvasGroup>().Length, "even an inactive badge owns its group at creation");
                Assert.IsFalse(badge.GetComponent<CanvasGroup>().interactable);
                Assert.IsFalse(badge.GetComponent<CanvasGroup>().blocksRaycasts);
                Assert.IsTrue(badge.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).All(g => !g.raycastTarget));
            }
            var hungry = badges.Single(u => u.name == "Drg_DRG_A2");
            var group = hungry.GetComponent<CanvasGroup>();
            Assert.IsTrue(hungry.gameObject.activeSelf);
            // This tests badge coverage, not the saved Game view framing or
            // mouse edge-panning on the Editor host. Keep the actual dragon in view.
            var camera = _root.World.Camera;
            camera.InputEnabled = false;
            var top = _root.World.DragonTop("DRG_A2");
            Assert.IsTrue(top.HasValue);
            camera.MoveTo(new Vector3(top.Value.x, 0, top.Value.z),
                Dravio.UI.World.IslandCamera.MidDistance, instant: true);
            _root.LayerRoot(UiRoot.Layer.Hud).gameObject.SetActive(false);
            Canvas.ForceUpdateCanvases();
            scene.Refresh();
            var screen = camera.Cam.WorldToScreenPoint(top.Value);
            Assert.Greater(screen.z, 0f, "the badge must be in front of the camera: " + screen);
            Assert.IsTrue(camera.Cam.pixelRect.Contains(screen),
                "the badge must be inside the camera viewport: " + screen + "; viewport: " + camera.Cam.pixelRect);
            Assert.IsFalse(_root.CoversScene(screen), "the badge starts without a HUD or panel covering it");
            Assert.AreEqual(1f, group.alpha, "an uncovered badge is visible");

            var cover = Ui.Image(_root.LayerRoot(UiRoot.Layer.Panel), "BadgeCover", Color.black, raycast: true);
            Ui.Stretch(cover.rectTransform);
            Canvas.ForceUpdateCanvases();
            // GraphicRaycaster ignores graphics whose depth is still -1. Allow
            // this newly created panel a frame before testing its actual raycast.
            yield return null;
            Canvas.ForceUpdateCanvases();
            top = _root.World.DragonTop("DRG_A2");
            Assert.IsTrue(top.HasValue);
            screen = camera.Cam.WorldToScreenPoint(top.Value);
            Assert.IsTrue(cover.gameObject.activeInHierarchy);
            Assert.GreaterOrEqual(cover.depth, 0, "the test panel must be registered with its canvas");
            Assert.IsFalse(cover.canvasRenderer.cull, "the test panel must be drawable");
            Assert.Greater(screen.z, 0f);
            Assert.IsTrue(camera.Cam.pixelRect.Contains(screen), "the badge must remain in the viewport");
            Assert.IsTrue(RectTransformUtility.RectangleContainsScreenPoint(cover.rectTransform, screen, null),
                "the panel rectangle must contain the projected badge: " + screen);
            Assert.IsTrue(_root.CoversScene(screen), "the test panel must cover the projected badge");
            for (int refresh = 0; refresh < 3; refresh++) scene.Refresh();
            Assert.AreEqual(0f, group.alpha, "HUD/panel coverage hides the badge without deleting it");
            Assert.AreSame(group, hungry.GetComponent<CanvasGroup>());
            Assert.AreEqual(1, hungry.GetComponents<CanvasGroup>().Length);
            cover.gameObject.SetActive(false);
            scene.Refresh();
            Assert.AreEqual(1f, group.alpha);

            var dragon = _ctx.State.Dragon("DRG_A2");
            dragon.Satiety = 100;
            scene.Refresh();
            Assert.IsFalse(hungry.gameObject.activeSelf, "no status means no badge");
            dragon.Satiety = 18;
            scene.Refresh();
            Assert.IsTrue(hungry.gameObject.activeSelf);
            Assert.AreSame(group, hungry.GetComponent<CanvasGroup>(), "status changes reuse the existing group");

            _root.RebuildAll();
            yield return null;
            Assert.IsTrue(group == null, "rebuild destroys the old group with its badge");
            badges = UxId.All(scene.transform, true).Where(u => u.Value == "island.scene.dragon_icon").ToArray();
            Assert.AreEqual(_ctx.State.Dragons.Count, badges.Length);
            Assert.IsTrue(badges.All(u => u.GetComponents<CanvasGroup>().Length == 1));
            hungry = badges.Single(u => u.name == "Drg_DRG_A2");
            group = hungry.GetComponent<CanvasGroup>();
            scene.Refresh();
            Assert.AreSame(group, hungry.GetComponent<CanvasGroup>());

            _ctx.State.Dragons.Remove(dragon);
            _ctx.State.Preserved.Add(dragon);
            scene.Refresh();
            yield return null;
            Assert.IsTrue(hungry == null && group == null, "a preserved dragon leaves no island badge or group");
            Assert.AreEqual(_ctx.State.Dragons.Count,
                UxId.All(scene.transform, true).Count(u => u.Value == "island.scene.dragon_icon"));
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Ui_teardown_recovers_context_root_before_create_returns()
        {
            var root = _ctx.Root;
            var world = root.World;
            var services = _services;
            var context = _ctx;
            var previousDisabledReason = _previousDisabledReason;
            // The ownership state left when Create throws before assignment.
            _root = null;
            yield return TearDown();
            yield return null; // Root.OnDestroy also destroys its separately created world.
            Assert.IsTrue(root == null);
            Assert.IsTrue(world == null);
            Assert.IsTrue(services == null);
            Assert.IsNull(context.Root);
            Assert.AreSame(previousDisabledReason, UiButton.ShowDisabledReason);
        }

        // Real Unity layout probe; select category LQA to run the complete
        // matrix. This is a demo-screen layout test, not live backend evidence.
        [UnityTest, Category("LQA")]
        public IEnumerator P1_text_overflow_matrix_vi_en_100_to_200()
        {
            var originalLanguage = Loc.Current;
            float originalScale = Dravio.UI.Theme.DisplaySettings.TextScale;
            bool originalWorld = WorldCatalog.PreviewEnabled;
            var failures = new System.Collections.Generic.List<string>();
            string[] links = {
                "island", "todo", "building?id=B_HQ", "building?id=B_FARM", "build_catalog",
                "placement?type=BLD_005", "dragon_panel?id=DRG_A2", "dragon_list",
                "dragon_list?tab=preserved", "dragon_profile?id=DRG_A2", "dragon_profile?id=DRG_A5&tab=genes",
                "genetics_view?id=DRG_A5", "quest", "mail", "bag", "settings", "pve",
                "pve_prep?stage=PVE_004", "hatch", "breed?a=DRG_A4&b=DRG_A6", "skills?id=DRG_A1",
                "gear?id=DRG_A4", "craft?recipe=REC_002", "leader_profile", "account_view",
                "leader_create", "codex", "progress", "story", "resource_ledger", "battle_replay", "system?kind=maintenance&end=1800000000", "system?kind=takeover_required", "system?kind=offline_full",
                "system?kind=reconnecting", "system?kind=session_in_use", "legal?doc=terms", "legal?doc=privacy", "account_delete", "boot"
            };
            try
            {
                WorldCatalog.PreviewEnabled = false;
                foreach (var lang in new[] { Lang.Vi, Lang.En })
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f })
                {
                    Loc.SetLang(lang);
                    Dravio.UI.Theme.DisplaySettings.TextScale = scale;
                    _root.RebuildAll();
                    TestContext.WriteLine("LQA environment: language=" + lang + "; textScale=" + scale
                        + "; screenPx=" + Screen.width + "x" + Screen.height + "; safeAreaPx=" + Screen.safeArea
                        + "; rootCanvasScale=" + _root.GetComponent<Canvas>().scaleFactor
                        + "; uiScale=" + Dravio.UI.Theme.DisplaySettings.UiScale);
                    foreach (string link in links)
                    {
                        _root.CloseAllScreens(); _root.ClosePanel();
                        while (_root.CurrentDialog != null) _root.CloseDialog();
                        _root.HideSystem();
                        _root.Open(link);
                        yield return null; yield return null;
                        Canvas.ForceUpdateCanvases();
                        var issues = Dravio.UI.Dev.TextOverflowProbe.Run(_root.ContentRoot);
                        string prefix = lang + " " + (int)(scale * 100) + "% " + link;
                        TestContext.WriteLine("LQA scenario: " + prefix + "; contentDp=" + ((RectTransform)_root.ContentRoot).rect.size);
                        foreach (var issue in issues)
                            failures.Add(prefix + " " + issue.UxId + ": " + issue.Problem);
                        // Boot is last in each pass; wait for normal completion before rebuilding.
                        if (link == "boot")
                        {
                            float deadline = Time.realtimeSinceStartup + 15f;
                            while (_root.Booting && Time.realtimeSinceStartup < deadline) yield return null;
                            Assert.IsFalse(_root.Booting, "Demo boot did not finish");
                        }
                    }
                }
            }
            finally
            {
                WorldCatalog.PreviewEnabled = originalWorld;
                Dravio.UI.Theme.DisplaySettings.TextScale = originalScale;
                Loc.SetLang(originalLanguage);
                _root.RebuildAll();
            }
            foreach (var group in failures.Distinct()) TestContext.WriteLine(group);
            Assert.IsEmpty(failures, "LQA layout/touch findings: " + failures.Count
                + "; distinct reports: " + failures.Distinct().Count() + "; see test output");
        }

        bool Exists(string id) => UxId.Find(_root.transform, id) != null && UxId.Find(_root.transform, id).gameObject.activeInHierarchy;

        [UnityTest]
        public IEnumerator Navigation_layers_have_independent_canvases_and_topmost_raycast()
        {
            var rootCanvas = _root.GetComponent<Canvas>();
            for (int i = 0; i < 6; i++)
            {
                var layer = _root.LayerRoot((UiRoot.Layer)i);
                var canvas = layer.GetComponent<Canvas>();
                Assert.IsNotNull(canvas);
                Assert.AreNotSame(rootCanvas, canvas);
                Assert.IsTrue(canvas.overrideSorting);
                Assert.AreEqual(10 + i, canvas.sortingOrder);
                Assert.IsNotNull(layer.GetComponent<UnityEngine.UI.GraphicRaycaster>());
            }

            // Hai lớp cùng vùng chạm: lớp hệ thống phải thắng hộp thoại.
            var dialog = Ui.Image(_root.LayerRoot(UiRoot.Layer.Dialog), "TestDialogHit", Color.white, raycast: true);
            var system = Ui.Image(_root.LayerRoot(UiRoot.Layer.System), "TestSystemHit", Color.white, raycast: true);
            Ui.Stretch(dialog.rectTransform);
            Ui.Stretch(system.rectTransform);
            Canvas.ForceUpdateCanvases();
            yield return null;
            var e = new PointerEventData(EventSystem.current)
            {
                position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
            };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            Assert.IsNotEmpty(hits);
            Assert.AreSame(system.gameObject, hits[0].gameObject);
            system.gameObject.SetActive(false);
            hits.Clear();
            EventSystem.current.RaycastAll(e, hits);
            Assert.IsNotEmpty(hits);
            Assert.AreSame(dialog.gameObject, hits[0].gameObject);
        }

        [UnityTest]
        public IEnumerator Organic_surface_has_bounded_mesh_and_unchanged_ground_collider()
        {
            var world = _root.World;
            var surface = world.transform.Find("OrganicSurface");
            Assert.IsNotNull(surface);
            var mesh = surface.GetComponent<MeshFilter>().sharedMesh;
            Assert.Less(mesh.triangles.Length / 3, 10000);
            Assert.AreEqual(1, mesh.subMeshCount);
            Assert.AreEqual(mesh.vertexCount, mesh.colors32.Length);
            Assert.Greater(mesh.colors32.Distinct().Count(), 20);
            Assert.IsTrue(mesh.vertices.Any(v => v.x < 0 && v.y == 0));
            Assert.IsTrue(mesh.vertices.Any(v => v.x > 64 && v.y == 0));
            Assert.IsNull(surface.GetComponent<Collider>());
            Assert.AreEqual("Dravio/OrganicSurface", surface.GetComponent<Renderer>().sharedMaterial.shader.name);
            var ground = world.transform.Find("Ground").GetComponent<BoxCollider>();
            Assert.AreEqual(new Vector3(64, .5f, 64), ground.size);
            Assert.AreEqual(0f, ground.bounds.max.y, .001f);
            Assert.IsNull(ground.GetComponent<Renderer>());
            var foam = world.transform.Find("ShoreWaves");
            Assert.IsNull(foam.GetComponent<Collider>());
            Assert.AreEqual(1, foam.GetComponentsInChildren<Renderer>().Length);
            var foamMesh = foam.GetComponent<MeshFilter>().sharedMesh;
            var foamMat = foam.GetComponent<Renderer>().sharedMaterial;
            Assert.AreEqual(256, foamMesh.triangles.Length / 3);
            bool reduced = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                yield return null;
                Assert.AreEqual(.2f, foamMat.GetFloat("_Phase"), .001f);
                yield return null;
                Assert.AreSame(foamMesh, foam.GetComponent<MeshFilter>().sharedMesh);
                Assert.AreEqual(.2f, foamMat.GetFloat("_Phase"), .001f);
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = reduced; }
        }

        [UnityTest]
        public IEnumerator Meadow_and_tutorial_bush_are_visual_only()
        {
            var texture = Dravio.UI.World.WorldKit.MeadowTexture();
            Assert.AreSame(texture, Dravio.UI.World.WorldKit.MeadowTexture());
            Assert.AreEqual(256, texture.width);
            Assert.Greater(texture.mipmapCount, 1);
            Assert.IsTrue(texture.GetPixels32().All(c => c.a == 255));
            Assert.Greater(texture.GetPixel(128, 128).grayscale, texture.GetPixel(0, 128).grayscale);
            var world = _root.World;
            world.SetBush((24, 24));
            var bush = world.transform.Find("TutorialBush");
            var mesh = bush.Find("Leaves").GetComponent<MeshFilter>().sharedMesh;
            Assert.GreaterOrEqual(mesh.subMeshCount, 4);
            Assert.Less(mesh.triangles.Length / 3, 600);
            Assert.AreEqual(new Vector3(24.5f, 0, 24.5f), bush.localPosition);
            Assert.IsTrue(bush.GetComponentsInChildren<Collider>().All(c => !c.enabled));
            world.SetBush((24, 24));
            Assert.AreSame(bush, world.transform.Find("TutorialBush"));
            world.SetBush(null);
            Assert.IsFalse(bush.gameObject.activeSelf);
            yield return null;
            Assert.IsTrue(bush == null);
        }

        [UnityTest]
        public IEnumerator Hud_shows_ux08_elements_for_hq4()
        {
            // Hộp thư và Codex nằm trong ngăn kéo "≡" (tầng 2): đóng thì ẩn, mở thì hiện dưới nút.
            Assert.IsTrue(Exists("island.side.more"));
            Assert.IsFalse(Exists("island.side.mail"));
            UxId.Find(_root.transform, "island.side.more").GetComponent<UiButton>().SimulateClick();
            yield return null;
            foreach (var id in new[]
            {
                "island.hud.avatar", "island.hud.res.gold", "island.hud.res.food", "island.hud.res.wood",
                "island.hud.res.stone", "island.hud.res.diamond", "island.side.quest", "island.side.mail",
                "island.side.bag", "island.side.codex", "island.side.settings", "island.builder.slot[1]",
                "island.builder.slot[2]", "island.builder.slot[3]", "island.side.quest", "island.main.dragons",
                "island.main.pve", "island.main.build",
            })
                Assert.IsTrue(Exists(id), id);
            Assert.IsFalse(Exists("island.hud.res.crystal"), "Tinh thể ẩn tới Nhà chính 10");
            yield break;
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Hud_uses_semantic_icons_and_preserves_navigation()
        {
            var huds = _root.GetComponentsInChildren<SharedIslandHud>(false);
            Assert.AreEqual(1, huds.Length, "Demo must render the same shared HUD component used by the local server route");
            var shared = huds[0];
            foreach (var id in new[] { "island.side.quest", "island.side.mail", "island.side.bag",
                "island.side.codex", "island.side.settings", "island.side.quest", "island.main.dragons",
                "island.main.pve", "island.main.build" })
            {
                var button = UxId.Find(_root.transform, id).GetComponent<UiButton>();
                Assert.IsNotNull(button.IconArt, id);
                Assert.IsNotNull(button.IconArt.sprite, id);
                Assert.IsFalse(button.IconArt.raycastTarget, id);
                Assert.IsEmpty(button.Label.text, id);
                Assert.IsTrue(button.transform.IsChildOf(shared.transform), id);
            }
            foreach (string resource in new[] { "gold", "food", "wood", "stone", "diamond" })
            {
                var chip = UxId.Find(_root.transform, "island.hud.res." + resource);
                Assert.IsNotNull(chip, resource);
                Assert.IsTrue(chip.gameObject.activeInHierarchy, resource);
                Assert.IsTrue(chip.transform.IsChildOf(shared.transform));
                var amount = chip.transform.Find("Amount").GetComponent<UnityEngine.UI.Text>();
                Assert.IsNotEmpty(amount.text, resource);
            }
            Assert.IsFalse(Exists("island.hud.res.crystal"), "The shared Demo resource policy still hides crystal below HQ10");
            yield return null;
            Canvas.ForceUpdateCanvases();
            var dragons = UxId.Find(_root.transform, "island.main.dragons").GetComponent<UiButton>();
            var rect = (RectTransform)dragons.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, "The actual shared Dragons control must be reachable");
            Assert.IsTrue(hits[0].gameObject.transform == dragons.transform || hits[0].gameObject.transform.IsChildOf(dragons.transform),
                "Another graphic covers the shared Dragons control: " + hits[0].gameObject.name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.AreEqual("dragon_list", _root.Stack[0].ScreenId);
            yield return null;
            Assert.IsFalse(Exists("island.main.dragons"), "The full-screen destination must suspend the island HUD");
            _root.Back();
            yield return null;
            Assert.IsTrue(Exists("island.main.dragons"));
            Assert.AreSame(shared, _root.GetComponentsInChildren<SharedIslandHud>(false).Single(),
                "Returning to the Demo island must retain its shared HUD renderer");
        }

        [UnityTest]
        public IEnumerator Dragon_collection_pages_local_cards_and_keeps_profile_order()
        {
            var model = _ctx.State.Dragons[0];
            for (int i = 0; i < 26; i++)
                _ctx.State.Preserved.Add(new DragonState
                {
                    Id = "PAGE_" + i, SpeciesId = model.SpeciesId, SpeciesName = model.SpeciesName,
                    ElementPrimary = model.ElementPrimary, Rarity = model.Rarity, Level = 1,
                    Satiety = 100, Energy = 100, Health = 100,
                });
            _root.Open("dragon_list?tab=preserved");
            yield return null;
            int count = 0;
            foreach (var id in UxId.All(_root.transform)) if (id.Value == "dlist.card") count++;
            Assert.AreEqual(24, count);
            var order = Dravio.UI.Screens.DragonListScreen.SessionOrder;
            Assert.AreEqual(_ctx.State.Preserved.Count, order.Count);
            UxId.Find(_root.transform, "dlist.page.next").GetComponent<UiButton>().SimulateClick();
            yield return null;
            count = 0;
            foreach (var id in UxId.All(_root.transform)) if (id.Value == "dlist.card") count++;
            Assert.AreEqual(_ctx.State.Preserved.Count - 24, count);
            Assert.IsFalse(Exists("dlist.page.next"));
            Assert.IsTrue(Exists("dlist.page.prev"));
            UxId.Find(_root.transform, "dlist.tab.active").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("dlist.card.representative"));
            Assert.IsFalse(Exists("dlist.page.prev"));
        }

        [UnityTest]
        public IEnumerator Portrait_rebind_does_not_apply_an_older_queued_image()
        {
            var go = new GameObject("PortraitRebind", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var image = go.GetComponent<UnityEngine.UI.Image>();
            var a = new PortraitRecipe { SpeciesId = "TEST_A", Element = "fire", Rarity = "Common", SizePx = 32 };
            var b = new PortraitRecipe { SpeciesId = "TEST_B", Element = "water", Rarity = "Common", SizePx = 32 };
            _ctx.Portraits.Request(a, image);
            _ctx.Portraits.Request(b, image, urgent: true);
            yield return null;
            yield return null;
            yield return null;
            Assert.IsNotNull(image.sprite);
            Assert.AreEqual("portrait_" + b.Key, image.sprite.name);
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Stack_keeps_at_most_two_screens()
        {
            _root.Open("dragon_list");
            _root.Open("dragon_profile?id=DRG_A2");
            Assert.AreEqual(2, _root.StackDepth);
            _root.Open("dragon_profile?id=DRG_A3");
            Assert.AreEqual(2, _root.StackDepth, "mở lại cùng màn thì pop về, không đẩy bản sao");
            _root.Back();
            Assert.AreEqual(1, _root.StackDepth);
            _root.Back();
            Assert.AreEqual(0, _root.StackDepth);
            yield return null;
            Assert.IsTrue(Exists("island.side.quest"), "về đảo thì HUD hiện lại");
        }

        [UnityTest]
        public IEnumerator Repeated_destination_preserves_view_and_replaced_view_stops_receiving_input()
        {
            _root.Open("dragon_profile?id=DRG_A2");
            var layer = _root.LayerRoot(UiRoot.Layer.Screen);
            var original = layer.GetChild(0).gameObject;
            _root.Open("dragon_profile?id=DRG_A2");
            Assert.AreEqual(1, layer.childCount, "same destination must not recreate view");
            Assert.AreSame(original, layer.GetChild(0).gameObject);
            _root.Open("dragon_profile?id=DRG_A3");
            Assert.IsFalse(original.activeSelf, "outgoing view must stop receiving input immediately");
            Assert.AreEqual("DRG_A3", _root.Stack[0].Arg("id"));
            yield return null;
            Assert.AreEqual(1, layer.childCount);
        }

        [UnityTest]
        public IEnumerator Reduced_motion_shortens_entrance_fade_and_skips_button_scale()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                _root.Open("dragon_profile?id=DRG_A2");
                var host = _root.LayerRoot(UiRoot.Layer.Screen).GetChild(0);
                var group = host.GetComponent<CanvasGroup>();
                Assert.IsNotNull(group);
                Assert.AreEqual(0.75f, group.alpha, 0.001f);
                var button = UxId.Find(_root.transform, "dprof.ov.feed").GetComponent<UiButton>();
                button.OnPointerDown(null);
                Assert.AreEqual(Vector3.one, button.transform.localScale);
                button.OnPointerUp(null);
                Assert.AreEqual(Vector3.one, button.transform.localScale);
                yield return new WaitForSecondsRealtime(0.15f);
                Assert.AreEqual(1f, group.alpha, 0.001f);
            }
            finally
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Screen_motion_restarts_when_back_reveals_previous_screen()
        {
            bool old = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                _root.Open("dragon_list");
                var first = _root.LayerRoot(UiRoot.Layer.Screen).Find("Screen_dragon_list");
                var group = first.GetComponent<CanvasGroup>();
                Assert.AreEqual(0.75f, group.alpha, 0.001f);
                _root.Open("dragon_profile?id=DRG_A2");
                Assert.IsFalse(first.gameObject.activeSelf);
                _root.Back();
                Assert.IsTrue(first.gameObject.activeSelf);
                Assert.AreEqual(0.75f, group.alpha, 0.001f);
                yield return new WaitForSecondsRealtime(0.35f);
                Assert.AreEqual(1f, group.alpha, 0.001f);
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = old; }
        }

        [UnityTest]
        public IEnumerator Feed_waits_for_receipt_and_offline_locks_write()
        {
            _root.Open("dragon_profile?id=DRG_A2");
            yield return null;
            var feed = UxId.Find(_root.transform, "dprof.ov.feed").GetComponent<UiButton>();
            long food = _ctx.State.Balance("food");
            feed.SimulateClick();
            Assert.AreEqual(food, _ctx.State.Balance("food"), "chưa có biên nhận thì số dư chưa đổi");
            Assert.IsFalse(feed.Interactable, "đang chờ thì khóa chạm đôi");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.Less(_ctx.State.Balance("food"), food);
            Assert.AreEqual(100, _ctx.State.Dragon("DRG_A2").Satiety);

            _ctx.State.Online = false;
            _ctx.State.NotifyChanged();
            yield return null;
            Assert.AreEqual("Chờ mạng", feed.Label.text);
        }

        [UnityTest]
        public IEnumerator Unknown_result_retries_same_request_after_sync()
        {
            _ctx.Bus.FakeSyncSeconds = 0.1f;
            _root.Open("dragon_profile?id=DRG_A2");
            yield return null;
            var feed = UxId.Find(_root.transform, "dprof.ov.feed").GetComponent<UiButton>();
            long food = _ctx.State.Balance("food");
            feed.SimulateClick();
            _ctx.State.Online = false; // mất mạng trước khi có phản hồi
            _ctx.State.NotifyChanged();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(food, _ctx.State.Balance("food"), "chưa rõ kết quả: không đoán số dư");
            Assert.IsTrue(_ctx.State.Pending.Contains("feed:DRG_A2"), "vẫn chờ, không coi là bị từ chối");
            _ctx.State.Online = true;
            _ctx.State.NotifyChanged();
            yield return null;
            Assert.IsTrue(_ctx.State.Syncing);
            Assert.AreEqual("Đang đồng bộ", feed.Label.text);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(_ctx.State.Syncing);
            Assert.IsFalse(_ctx.State.Pending.Contains("feed:DRG_A2"));
            Assert.Less(_ctx.State.Balance("food"), food);
        }

        [UnityTest]
        public IEnumerator Context_panel_hides_lower_hud_and_restores_it_after_close()
        {
            Assert.IsTrue(Exists("island.builder.slot[1]"));
            Assert.IsTrue(Exists("island.main.build"));
            _root.Open("dragon_panel?id=DRG_A2");
            yield return null;
            Assert.AreEqual("dragon_panel", _root.OpenPanelId);
            Assert.IsTrue(Exists("island.hud.res.food"));
            Assert.IsTrue(Exists("island.hud.avatar"));
            Assert.IsTrue(Exists("dpanel.feed"));
            foreach (var id in new[] { "island.builder.slot[1]", "island.builder.slot[2]", "island.builder.slot[3]",
                "island.main.build", "island.main.dragons", "island.side.quest", "island.main.pve" })
                Assert.IsFalse(Exists(id), id);
            _ctx.State.NotifyChanged();
            yield return null;
            Assert.IsFalse(Exists("island.main.build"), "refresh must not restore covered actions");
            _root.ClosePanel();
            Assert.IsTrue(Exists("island.builder.slot[1]"));
            Assert.IsTrue(Exists("island.main.build"));
            _root.Open("building?id=B_FARM");
            yield return null;
            Assert.IsFalse(Exists("island.side.quest"));
            Assert.IsTrue(Exists("island.hud.res.food"));
            _root.Back();
            Assert.IsTrue(Exists("island.side.quest"));
            _root.Open("todo");
            yield return null;
            Assert.IsFalse(Exists("island.main.build"), "the centred todo card must not leave half-covered actions");
            _root.ClosePanel();
            Assert.IsTrue(Exists("island.main.build"));
        }

        [UnityTest]
        public IEnumerator Todo_panel_closes_when_full_screen_opens()
        {
            _root.Open("todo");
            yield return null;
            Assert.AreEqual("todo", _root.OpenPanelId);
            Assert.IsTrue(Exists("todo.row.feed"));
            _root.Open("dragon_list");
            Assert.IsNull(_root.OpenPanelId);
        }

        [UnityTest]
        public IEnumerator Building_panel_collects_and_upgrade_shows_lock_reason()
        {
            Assert.IsTrue(Exists("island.scene.building"));
            Assert.IsTrue(Exists("island.scene.bubble"), "nông trại đầy đệm có bong bóng");
            _root.Open("building?id=B_FARM");
            yield return null;
            Assert.AreEqual("building", _root.OpenPanelId);
            var collect = UxId.Find(_root.transform, "bld.info.collect").GetComponent<UiButton>();
            long food = _ctx.State.Balance("food");
            collect.SimulateClick();
            Assert.AreEqual(food, _ctx.State.Balance("food"), "chưa có biên nhận thì số dư chưa đổi");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(food + 3340, _ctx.State.Balance("food"));
            Assert.IsFalse(Exists("bld.info.collect"), "đệm rỗng thì ẩn nút thu hoạch");

            var primary = UxId.Find(_root.transform, "bld.info.primary").GetComponent<UiButton>();
            Assert.IsFalse(primary.Interactable);
            Assert.AreEqual("Cần Nhà chính 6", primary.DisabledReason);

            _root.Open("dragon_list");
            Assert.IsNull(_root.OpenPanelId, "mở màn L3 thì đóng panel công trình");
        }

        [UnityTest]
        public IEnumerator Harvest_motion_waits_for_receipt_and_finishes_at_exact_balance()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                _root.Open("building?id=B_FARM");
                yield return null;
                var amount = UxId.Find(_root.transform, "island.hud.res.food").transform.Find("Amount").GetComponent<UnityEngine.UI.Text>();
                long before = _ctx.State.Balance("food");
                string initial = Fmt.Number(before, NumberStyle.Hud, Loc.Current);
                Assert.AreEqual(initial, amount.text);
                var collect = UxId.Find(_root.transform, "bld.info.collect").GetComponent<UiButton>();
                collect.SimulateClick();
                Assert.AreEqual(before, _ctx.State.Balance("food"));
                Assert.AreEqual(initial, amount.text);
                Assert.IsFalse(Exists("island.fx.harvest"));
                yield return new WaitForSecondsRealtime(0.65f);
                Assert.AreEqual(before + 3340, _ctx.State.Balance("food"));
                Assert.AreEqual(Fmt.Number(before + 3340, NumberStyle.Hud, Loc.Current), amount.text);
                Assert.IsFalse(Exists("island.fx.harvest"), "Flight must clean up after motion");
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }

        [UnityTest]
        public IEnumerator Harvest_feedback_is_readable_noninteractive_and_cancels_on_reduced_motion()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                yield return null;
                var hud = _root.GetComponentInChildren<Dravio.UI.Screens.IslandHud>();
                Assert.IsNotNull(hud);
                hud.PlayHarvest(new Vector2(Screen.width / 2f, Screen.height / 2f), "food", 3340);
                var flight = hud.transform.Find("HarvestFlight");
                Assert.IsNotNull(flight);
                Assert.IsNotNull(flight.Find("GainBackground"));
                Assert.IsFalse(flight.GetComponent<CanvasGroup>().blocksRaycasts);
                Assert.IsFalse(flight.GetComponent<CanvasGroup>().interactable);
                Assert.AreEqual("+" + Fmt.Number(3340, NumberStyle.Full, Loc.Current),
                    flight.Find("Gain").GetComponent<UnityEngine.UI.Text>().text);
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                yield return null;
                yield return null;
                Assert.IsNull(hud.transform.Find("HarvestFlight"));
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }

        [UnityTest]
        public IEnumerator Reduced_motion_harvest_updates_balance_without_flight()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                _root.Open("building?id=B_FARM");
                yield return null;
                var amount = UxId.Find(_root.transform, "island.hud.res.food").transform.Find("Amount").GetComponent<UnityEngine.UI.Text>();
                UxId.Find(_root.transform, "bld.info.collect").GetComponent<UiButton>().SimulateClick();
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.AreEqual(Fmt.Number(_ctx.State.Balance("food"), NumberStyle.Hud, Loc.Current), amount.text);
                Assert.IsFalse(Exists("island.fx.harvest"));
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }

        [UnityTest]
        public IEnumerator Island_camera_matches_ux10_and_picks_buildings()
        {
            var cam = Object.FindAnyObjectByType<Dravio.UI.World.IslandCamera>();
            Assert.IsNotNull(cam, "camera đảo 2.5D");
            Assert.AreEqual(20f, cam.Cam.fieldOfView, 0.01f);
            Assert.AreEqual(50f, cam.transform.eulerAngles.x, 0.5f, "nghiêng 50° so với mặt đất");
            Assert.AreEqual(45f, cam.transform.eulerAngles.y, 0.5f, "lưới thoi xoay 45°");
            yield return null;
            var world = Object.FindAnyObjectByType<Dravio.UI.World.IslandWorld>();
            var hq = world.TopOf("B_HQ").Value;
            var screen = cam.Cam.WorldToScreenPoint(hq + Vector3.down * 1.5f);
            Assert.AreEqual("B_HQ", world.Pick(screen));
        }

        [UnityTest]
        public IEnumerator Island_uses_procedural_models()
        {
            yield return null;
            var world = Object.FindAnyObjectByType<Dravio.UI.World.IslandWorld>();
            var hq = world.transform.GetComponentsInChildren<Dravio.UI.World.WorldBuilding>().First(b => b.Id == "B_HQ");
            var model = hq.transform.Find("Model").GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(model.subMeshCount, 3, "nhà chính nhiều vật liệu (tường, mái, cửa…)");
            Assert.IsNotNull(world.Leader, "thủ lĩnh có trên đảo khi có Nhà chính");
            Assert.Greater(world.TopOf("B_HQ").Value.y, 2f, "nhà chính đủ cao để đọc ở zoom xa");
            var dragon = world.transform.GetComponentsInChildren<Dravio.UI.World.WorldDragon>()[0];
            Assert.IsNotNull(dragon.transform.Find("Model/Body").GetComponent<MeshFilter>().sharedMesh);
            Assert.IsNotNull(dragon.transform.Find("Model/Tail"));
            Assert.IsNotNull(world.transform.Find("Nature"), "cây, đá trên phần đảo chưa mở");
        }

        [UnityTest]
        public IEnumerator Contact_shadows_share_material_and_soften_at_night()
        {
            var world = _root.World;
            float? previous = Dravio.UI.World.DayNightLight.Forced;
            try
            {
                Dravio.UI.World.DayNightLight.Forced = 0f;
                yield return null;
                var hq = world.GetComponentsInChildren<Dravio.UI.World.WorldBuilding>().First(b => b.Id == "B_HQ");
                var dragon = world.GetComponentsInChildren<Dravio.UI.World.WorldDragon>()[0];
                var shadows = new[] { hq.transform.Find("Shadow"), dragon.transform.Find("Shadow"), world.Leader.transform.Find("Shadow") };
                var material = shadows[0].GetComponent<Renderer>().sharedMaterial;
                foreach (var shadow in shadows)
                {
                    Assert.AreSame(material, shadow.GetComponent<Renderer>().sharedMaterial);
                    Assert.IsNull(shadow.GetComponent<Collider>());
                    Assert.That(shadow.localPosition.y, Is.InRange(0.0251f, 0.0299f));
                }
                var texture = Dravio.UI.World.WorldKit.ContactShadowTexture();
                Assert.AreSame(texture, material.mainTexture);
                Assert.Greater(texture.GetPixel(32, 32).a, 0.95f);
                Assert.Less(texture.GetPixel(0, 0).a, 0.01f);
                float day = material.color.a;
                Dravio.UI.World.DayNightLight.Forced = 0.5f;
                yield return null;
                float twilight = material.color.a;
                Dravio.UI.World.DayNightLight.Forced = 1f;
                yield return null;
                Assert.Less(twilight, day);
                Assert.Less(material.color.a, twilight);
                Assert.Greater(material.color.a, 0f);
            }
            finally { Dravio.UI.World.DayNightLight.Forced = previous; }
        }

        [UnityTest]
        public IEnumerator Island_lighting_tiers_water_and_decoration_are_isolated()
        {
            var world = _root.World;
            int original = QualitySettings.GetQualityLevel();
            float? night = Dravio.UI.World.DayNightLight.Forced;
            try
            {
                Dravio.UI.World.DayNightLight.Forced = 0f;
                foreach (var name in new[] { "Low", "Medium", "High" })
                {
                    int index = System.Array.IndexOf(QualitySettings.names, name);
                    Assert.GreaterOrEqual(index, 0);
                    QualitySettings.SetQualityLevel(index, true);
                    yield return null;
                    yield return null;
                    var sun = world.Atmosphere.Sun;
                    Assert.AreEqual(name == "Low" ? LightShadows.None : name == "Medium" ? LightShadows.Hard : LightShadows.Soft, sun.shadows);
                    Assert.AreEqual(48f, sun.transform.eulerAngles.x, .1f);
                    Assert.AreEqual(1.15f, sun.intensity, .001f);
                    Assert.AreEqual(UnityEngine.Rendering.AmbientMode.Trilight, RenderSettings.ambientMode);
                }
                var land = world.transform.Find("OrganicSurface").GetComponent<Renderer>();
                var water = world.transform.Find("IslandWater").GetComponent<Renderer>();
                var rocks = world.transform.Find("ShoreRocks").GetComponent<Renderer>();
                var nature = world.transform.Find("Nature").GetComponent<Renderer>();
                Assert.IsTrue(land.receiveShadows);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, land.shadowCastingMode);
                Assert.IsFalse(water.receiveShadows);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, water.shadowCastingMode);
                Assert.AreEqual("Dravio/IslandWater", water.sharedMaterial.shader.name);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, rocks.shadowCastingMode);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, nature.shadowCastingMode);
                Assert.IsNotNull(world.transform.Find("NatureContactShadows"));
                Assert.IsNotNull(world.transform.Find("ShoreRockContacts"));
                var hq = world.GetComponentsInChildren<Dravio.UI.World.WorldBuilding>().First(b => b.Id == "B_HQ");
                Assert.IsTrue(hq.transform.Find("Model").GetComponentsInChildren<Renderer>().Any(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On));
                world.ShowGhost(3, 20, 20, 0, true, 2f, "BLD_004");
                Assert.IsTrue(world.transform.Find("Ghost").GetComponentsInChildren<Renderer>().All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off));
                world.HideGhost();
                var details = world.transform.Find("GroundDetails");
                Assert.IsNull(details.GetComponent<Collider>());
                Assert.Greater(details.GetComponent<Dravio.UI.World.GroundDetails>().VisibleCount, 0);
                var mesh = details.GetComponent<MeshFilter>().sharedMesh;
                Assert.Less(mesh.triangles.Length / 3, 6000);
                yield return null;
                Assert.AreSame(mesh, details.GetComponent<MeshFilter>().sharedMesh);
                world.SetGridEmphasis(true);
                Assert.IsFalse(details.gameObject.activeSelf);
                world.SetGridEmphasis(false);
                Assert.IsTrue(details.gameObject.activeSelf);
                world.Camera.MoveTo(world.Camera.Focus, Dravio.UI.World.IslandCamera.FarDistance, true);
                yield return null;
                yield return null;
                Assert.Greater(RenderSettings.fogStartDistance, world.Camera.Distance);
                Assert.IsTrue(RenderSettings.fog);
                world.SetSceneVisible(false);
                Assert.IsFalse(world.Atmosphere.Sun.enabled);
                Assert.IsFalse(water.gameObject.activeInHierarchy);
                world.SetSceneVisible(true);
                Assert.IsTrue(world.Atmosphere.Sun.enabled);
            }
            finally
            {
                world.SetGridEmphasis(false); world.SetSceneVisible(true);
                QualitySettings.SetQualityLevel(original, true);
                Dravio.UI.World.DayNightLight.Forced = night;
            }
        }

        [UnityTest]
        public IEnumerator Night_dims_island_light_and_shows_panel_border()
        {
            var world = Object.FindAnyObjectByType<Dravio.UI.World.IslandWorld>();
            Dravio.UI.World.DayNightLight.Forced = 0f;
            yield return null;
            var dayAmbient = RenderSettings.ambientSkyColor;
            Dravio.UI.World.DayNightLight.Forced = 1f;
            yield return null;
            try
            {
                Assert.AreEqual(1f, Dravio.UI.Kit.NightBorder.Level, 1e-4f);
                Assert.Less(RenderSettings.ambientSkyColor.grayscale, dayAmbient.grayscale, "đêm tối hơn");
                Assert.Greater(RenderSettings.ambientSkyColor.grayscale, 0.15f, "ART_BIBLE §4: đêm không tối đen");
                Assert.AreEqual(1f, world.DayNight.Level, 1e-4f);
            }
            finally { Dravio.UI.World.DayNightLight.Forced = null; }
        }

        [UnityTest]
        public IEnumerator Tapping_leader_waves_and_opens_profile()
        {
            yield return null;
            var world = Object.FindAnyObjectByType<Dravio.UI.World.IslandWorld>();
            Assert.Greater(world.PointsOfInterest().Count, 0, "có điểm để thủ lĩnh dạo");
            world.Camera.MoveTo(world.Leader.transform.position, Dravio.UI.World.IslandCamera.MidDistance, instant: true);
            yield return null;
            var sp = world.Camera.Cam.WorldToScreenPoint(world.Leader.Middle);
            Assert.IsTrue(world.PickLeader(sp));
            Assert.IsFalse(world.PickLeader((Vector2)sp + new Vector2(Screen.height * 0.3f, 0)));
        }

        [UnityTest]
        public IEnumerator Leader_gestures_and_builder_pose_reset_when_motion_is_disabled()
        {
            var world = _root.World;
            var leader = world.Leader;
            float? night = Dravio.UI.World.DayNightLight.Forced;
            bool reduced = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.World.DayNightLight.Forced = 0f;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                yield return null;
                yield return null;
                leader.Wave();
                Assert.IsTrue(leader.Gesturing);
                yield return new WaitForSeconds(0.2f);
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                yield return null;
                Assert.IsFalse(leader.Gesturing);
                Assert.IsFalse(leader.Petting);
                Assert.IsFalse(leader.Moving);
                Assert.AreEqual(leader.Home, leader.transform.localPosition);
                Assert.AreEqual(Vector3.zero, leader.transform.Find("Body").localPosition);

                var vm = Dravio.Domain.Presenters.BuildingPresenter.Scene(_ctx.State, _ctx.Now, Loc.Current, _ctx.Rules.Buildings)
                    .First(v => v.TypeId == BuildingCatalog.Hq);
                var building = world.GetComponentsInChildren<Dravio.UI.World.WorldBuilding>().First(b => b.Id == vm.BuildingId);
                vm.Busy = true;
                building.Bind(vm, false);
                yield return null;
                var builder = building.transform.Find("Scaffold/Builder");
                Assert.IsTrue(builder.gameObject.activeInHierarchy);
                Assert.AreEqual(0f, builder.localPosition.y, 0.001f);
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                yield return null;
                vm.Busy = false;
                building.Bind(vm, false);
                Assert.IsFalse(builder.gameObject.activeInHierarchy);
                Assert.AreEqual(0f, builder.localPosition.y, 0.001f);
            }
            finally
            {
                Dravio.UI.World.DayNightLight.Forced = night;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = reduced;
            }
        }

        [UnityTest]
        public IEnumerator Dragon_motion_respects_work_sleep_and_reduced_motion()
        {
            var world = _root.World;
            var dragon = world.GetComponentsInChildren<Dravio.UI.World.WorldDragon>().First(d => !d.Working);
            float? night = Dravio.UI.World.DayNightLight.Forced;
            bool reduced = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.World.DayNightLight.Forced = 0f;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                yield return null;
                yield return null;
                var model = dragon.transform.Find("Model");
                float ageScale = model.localScale.x;
                dragon.Petted(dragon.transform.localPosition + Vector3.forward, 0.1f);
                Assert.IsTrue(dragon.Happy);
                yield return new WaitForSeconds(0.2f);
                Assert.IsFalse(dragon.Happy);
                Assert.AreEqual(Vector3.zero, model.localPosition);
                Assert.AreEqual(ageScale, model.localScale.y, 0.001f);
                dragon.Petted(dragon.transform.localPosition + Vector3.forward, 3f);
                Dravio.UI.World.DayNightLight.Forced = 1f;
                yield return null;
                yield return null;
                Assert.IsFalse(dragon.Happy);
                Assert.IsFalse(dragon.Moving);
                Assert.AreEqual(1f, dragon.Sleep, 0.001f);
                Assert.GreaterOrEqual(model.localPosition.y, 0);
                var vm = Dravio.Domain.Presenters.DragonPresenter.Scene(_ctx.State, _ctx.Now, Dravio.Core.Text.Loc.Current, _ctx.Rules)
                    .First(v => "Drg_" + v.DragonId == dragon.name);
                vm.Working = true;
                dragon.Bind(vm, false);
                yield return null;
                Assert.AreEqual(0f, dragon.Sleep);
                Assert.IsFalse(dragon.Moving);
                Assert.AreEqual(ageScale, model.localScale.y, 0.001f);
            }
            finally
            {
                Dravio.UI.World.DayNightLight.Forced = night;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = reduced;
            }
        }

        [UnityTest]
        public IEnumerator Night_puts_idle_dragons_to_sleep_and_waves_roll()
        {
            var world = Object.FindAnyObjectByType<Dravio.UI.World.IslandWorld>();
            Assert.IsNotNull(world.transform.Find("ShoreWaves"), "sóng vỗ bờ");
            Dravio.UI.World.DayNightLight.Forced = 1f;
            try
            {
                yield return new WaitForSeconds(1.6f);
                var dragons = world.transform.GetComponentsInChildren<Dravio.UI.World.WorldDragon>();
                var idle = System.Array.Find(dragons, d => !d.Working);
                Assume.That(idle, Is.Not.Null, "dữ liệu giả có rồng rảnh");
                Assert.Greater(idle.Sleep, 0.9f, "rồng rảnh nằm ngủ ban đêm");
                foreach (var d in dragons) if (d.Working) Assert.AreEqual(0f, d.Sleep, "rồng đang làm việc không ngủ");
            }
            finally { Dravio.UI.World.DayNightLight.Forced = null; }
        }

        [UnityTest]
        public IEnumerator Confetti_budget_and_reduced_motion_cancel_active_bursts()
        {
            var host = _root.World.transform.Find("Buildings");
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                for (int i = 0; i < Dravio.UI.World.Confetti.MaxBursts; i++)
                {
                    var fx = Dravio.UI.World.Confetti.Burst(host, Vector3.zero, 1000);
                    Assert.IsNotNull(fx);
                    Assert.AreEqual(Dravio.UI.World.Confetti.MaxBits, fx.transform.childCount);
                    foreach (var collider in fx.GetComponentsInChildren<Collider>())
                        Assert.IsFalse(collider.enabled);
                }
                Assert.IsNull(Dravio.UI.World.Confetti.Burst(host, Vector3.zero, 28));
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                Assert.IsNull(Dravio.UI.World.Confetti.Burst(host, Vector3.zero, 28));
                yield return null;
                yield return null;
                Assert.IsEmpty(host.GetComponentsInChildren<Dravio.UI.World.Confetti>());
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }

        [UnityTest]
        public IEnumerator Level_up_celebrates_with_confetti()
        {
            yield return null;
            var world = Object.FindAnyObjectByType<Dravio.UI.World.IslandWorld>();
            var vms = Dravio.Domain.Presenters.BuildingPresenter.Scene(_ctx.State, _ctx.Now, Loc.Current, _ctx.Rules.Buildings);
            var hq = vms.First(v => v.TypeId == BuildingCatalog.Hq);
            hq.LevelText = (int.Parse(hq.LevelText) + 1).ToString();
            world.Sync(vms, null);
            yield return null;
            Assert.IsNotNull(world.transform.Find("Buildings/Confetti"), "pháo giấy khi lên cấp");
            yield return new WaitForSeconds(1.8f);
            Assert.IsNull(world.transform.Find("Buildings/Confetti"), "pháo giấy tự dọn");
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Confirmed_feed_floats_hearts_over_the_dragon()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                _ctx.Bus.FakeLatencySeconds = 0.15f;
                // The contextual panel leaves the island visible. A full-screen
                // profile intentionally suppresses island presentation.
                _root.Open("dragon_panel?id=DRG_A2");
                yield return null;
                var world = _root.World;
                var dragon = _ctx.State.Dragon("DRG_A2");
                var feed = UxId.Find(_root.transform, "dpanel.feed").GetComponent<UiButton>();
                long food = _ctx.State.Balance("food");
                int satiety = dragon.Satiety;
                Assert.IsTrue(world.SceneVisible);
                Assert.IsTrue(feed.Interactable);
                Assert.AreEqual(0, _root.PlayFed(new string[] { null, "NO_SUCH_DRAGON" }));
                Assert.IsEmpty(world.GetComponentsInChildren<Dravio.UI.World.Hearts>());

                // Exercise the real UI -> ActionBinder -> CommandBus -> fake
                // receipt path; calling PlayFed directly cannot prove this gate.
                feed.SimulateClick();
                Assert.IsTrue(_ctx.State.Pending.Contains("feed:DRG_A2"));
                Assert.IsFalse(feed.Interactable);
                feed.SimulateClick();
                Assert.AreEqual(food, _ctx.State.Balance("food"));
                Assert.AreEqual(satiety, dragon.Satiety);
                Assert.IsEmpty(world.GetComponentsInChildren<Dravio.UI.World.Hearts>(), "pending cannot celebrate");
                yield return WaitForFeedReceipt("DRG_A2");

                Assert.Less(_ctx.State.Balance("food"), food);
                Assert.AreEqual(100, dragon.Satiety);
                var bursts = world.GetComponentsInChildren<Dravio.UI.World.Hearts>();
                Assert.AreEqual(1, bursts.Length, "one accepted UI request produces one burst");
                var hearts = bursts[0];
                Assert.AreEqual(Dravio.UI.World.Hearts.Count, hearts.transform.childCount);
                Assert.AreSame(world.transform.Find("Dragons"), hearts.transform.parent);
                Assert.IsTrue(world.DragonTop(dragon.Id).HasValue);
                Assert.Less(Vector3.Distance(hearts.transform.position, world.DragonTop(dragon.Id).Value), 0.5f,
                    "feedback belongs to the fed dragon, not an arbitrary island actor");
                yield return null; // Destroy removes the decorative primitive colliders at frame end.
                Assert.IsEmpty(hearts.GetComponentsInChildren<Collider>(), "hearts never intercept island input");
                float deadline = Time.realtimeSinceStartup + 10f;
                while (hearts != null && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.IsTrue(hearts == null, "the burst cleans itself up");
                Assert.IsEmpty(world.GetComponentsInChildren<Dravio.UI.World.Hearts>());
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Rejected_feed_does_not_create_hearts()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                _ctx.Bus.FakeLatencySeconds = 0.15f;
                _root.Open("dragon_panel?id=DRG_A2");
                yield return null;
                var feed = UxId.Find(_root.transform, "dpanel.feed").GetComponent<UiButton>();
                int satiety = _ctx.State.Dragon("DRG_A2").Satiety;
                Assert.IsTrue(feed.Interactable);
                feed.SimulateClick();
                Assert.IsTrue(_ctx.State.Pending.Contains("feed:DRG_A2"));
                // The demo transport shares this fixture state. Exhaust food
                // after admission to force a server rejection of a valid UI tap.
                _ctx.State.Balances["food"] = 0;
                Assert.IsEmpty(_root.World.GetComponentsInChildren<Dravio.UI.World.Hearts>());
                yield return WaitForFeedReceipt("DRG_A2");
                Assert.AreEqual(0, _ctx.State.Balance("food"));
                Assert.AreEqual(satiety, _ctx.State.Dragon("DRG_A2").Satiety);
                Assert.IsEmpty(_root.World.GetComponentsInChildren<Dravio.UI.World.Hearts>(), "a rejected receipt cannot celebrate");
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Reduced_motion_suppresses_and_cancels_feed_hearts()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                _root.Open("dragon_panel?id=DRG_A2");
                yield return null;
                long food = _ctx.State.Balance("food");
                UxId.Find(_root.transform, "dpanel.feed").GetComponent<UiButton>().SimulateClick();
                Assert.AreEqual(food, _ctx.State.Balance("food"));
                yield return WaitForFeedReceipt("DRG_A2");
                Assert.Less(_ctx.State.Balance("food"), food, "reduced motion does not suppress the command");
                Assert.AreEqual(100, _ctx.State.Dragon("DRG_A2").Satiety);
                Assert.IsEmpty(_root.World.GetComponentsInChildren<Dravio.UI.World.Hearts>(), "no new moving feedback");

                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                _root.Open("dragon_panel?id=DRG_A6");
                yield return null;
                UxId.Find(_root.transform, "dpanel.feed").GetComponent<UiButton>().SimulateClick();
                yield return WaitForFeedReceipt("DRG_A6");
                Assert.AreEqual(1, _root.World.GetComponentsInChildren<Dravio.UI.World.Hearts>().Length);
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                yield return null;
                yield return null;
                Assert.IsEmpty(_root.World.GetComponentsInChildren<Dravio.UI.World.Hearts>(), "changing the setting cancels an active burst");
                Assert.AreEqual(100, _ctx.State.Dragon("DRG_A6").Satiety);
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }

        IEnumerator WaitForFeedReceipt(string dragonId)
        {
            string key = "feed:" + dragonId;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (_ctx.State.Pending.Contains(key) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(_ctx.State.Pending.Contains(key), "demo receipt did not complete");
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Dialog_pops_in_without_blocking_input()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                int behindClicks = 0, primaryClicks = 0;
                var behind = Ui.Button(_root.LayerRoot(UiRoot.Layer.Screen), ButtonKind.Secondary, "Behind", "test_pop.behind");
                Ui.Stretch((RectTransform)behind.transform);
                behind.Clicked += () => behindClicks++;
                var first = new Dravio.UI.Screens.DialogSpec
                {
                    Id = "test_pop", Title = "Pop", Body = "Confirm", Closable = false,
                    PrimaryLabel = "Confirm", OnPrimary = () => primaryClicks++,
                };
                var next = new Dravio.UI.Screens.DialogSpec { Id = "test_pop_next", Title = "Next", Body = "Ready", Closable = true };
                _root.ShowDialog(first);
                _root.ShowDialog(next);
                yield return null; // Let the Graphics register; no arbitrary wait for the animation to finish.
                Canvas.ForceUpdateCanvases();
                var primary = UxId.Find(_root.transform, "test_pop.primary").GetComponent<UiButton>();
                var box = UxId.Find(_root.transform, "test_pop").GetComponent<RectTransform>();
                Assert.That(box.localScale.x, Is.InRange(Dravio.UI.Screens.DialogView.PopFrom - 0.0001f, 1.01f));
                var scrim = box.parent.parent.Find("Scrim").gameObject;
                var outside = new Vector2(Screen.width * 0.02f, Screen.height * 0.02f);
                Assert.IsFalse(RectTransformUtility.RectangleContainsScreenPoint(box, outside));
                RaycastClick(outside, scrim);
                Assert.AreEqual(0, behindClicks, "the animated modal fences controls behind it");
                Assert.AreSame(first, _root.CurrentDialog, "nonclosable scrim does not dismiss the dialog");
                RaycastClick(ControlCenter(primary), primary.gameObject);
                Assert.AreEqual(1, primaryClicks, "the first registered frame accepts the action");
                Assert.AreSame(next, _root.CurrentDialog);
                primary.SimulateClick(); // A stale callback must not close the newly queued dialog.
                Assert.AreEqual(1, primaryClicks);
                Assert.AreSame(next, _root.CurrentDialog);

                yield return new WaitForSecondsRealtime(Dravio.UI.Screens.DialogView.PopSeconds + 0.1f);
                Canvas.ForceUpdateCanvases();
                box = UxId.Find(_root.transform, "test_pop_next").GetComponent<RectTransform>();
                Assert.AreEqual(Vector3.one, box.localScale, "pop returns to the exact layout size");
                var close = UxId.Find(_root.transform, "test_pop_next.close").GetComponent<UiButton>();
                RaycastClick(ControlCenter(close), close.gameObject);
                Assert.IsNull(_root.CurrentDialog);
                RaycastClick(outside, behind.gameObject);
                Assert.AreEqual(1, behindClicks, "closing the modal restores underlying input");
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Reduced_motion_dialog_keeps_full_scale_and_interactive_controls()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                int clicks = 0;
                _root.ShowDialog(new Dravio.UI.Screens.DialogSpec
                {
                    Id = "test_reduced_pop", Title = "Confirm", Body = "Ready", Closable = true,
                    PrimaryLabel = "Continue", OnPrimary = () => clicks++,
                });
                var box = UxId.Find(_root.transform, "test_reduced_pop").GetComponent<RectTransform>();
                Assert.AreEqual(Vector3.one, box.localScale);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(Vector3.one, box.localScale, "reduced motion skips the pop");
                var primary = UxId.Find(_root.transform, "test_reduced_pop.primary").GetComponent<UiButton>();
                RaycastClick(ControlCenter(primary), primary.gameObject);
                Assert.AreEqual(1, clicks);
                Assert.IsNull(_root.CurrentDialog);
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }

        static Vector2 ControlCenter(Component control)
        {
            var rect = (RectTransform)control.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        static void RaycastClick(Vector2 position, GameObject expectedHandler)
        {
            Assert.IsNotNull(EventSystem.current);
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = position, pressPosition = position,
                button = PointerEventData.InputButton.Left, clickCount = 1, eligibleForClick = true,
            };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, "actual screen coordinates must hit a registered Graphic");
            var target = hits[0].gameObject;
            Assert.AreSame(expectedHandler, ExecuteEvents.GetEventHandler<IPointerClickHandler>(target), "the topmost hit owns this click");
            pointer.pointerCurrentRaycast = pointer.pointerPressRaycast = hits[0];
            ExecuteEvents.ExecuteHierarchy(target, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(target, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(target, pointer, ExecuteEvents.pointerClickHandler);
        }

        [UnityTest]
        public IEnumerator Island_grid_and_ghost_adapt_to_placement()
        {
            var world = _root.World;
            var cam = world.Camera;
            var grid = world.transform.Find("Grid").GetComponent<Renderer>();
            cam.MoveTo(cam.Focus, Dravio.UI.World.IslandCamera.FarDistance, true);
            yield return null;
            Assert.IsFalse(grid.enabled);
            world.SetGridEmphasis(true);
            Assert.IsFalse(grid.enabled, "no placement center yet");
            world.ShowGhost(3, 20, 20, 0, true, 2f, "BLD_004");
            Assert.IsTrue(grid.enabled);
            Assert.AreEqual(new Vector4(21.5f, 21.5f, 0, 0), grid.sharedMaterial.GetVector("_Center"));
            Assert.AreEqual(7f, grid.sharedMaterial.GetFloat("_Radius"));
            var ghost = world.transform.Find("Ghost");
            var body = ghost.Find("Body").GetComponent<MeshRenderer>();
            var mesh = body.GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(mesh.subMeshCount, 1);
            Assert.IsEmpty(ghost.Find("Body").GetComponentsInChildren<Collider>());
            Assert.IsTrue(body.sharedMaterials.All(m => m == body.sharedMaterial));
            var material = body.sharedMaterial;
            var good = material.color;
            world.ShowGhost(3, 21, 20, 90, false, 2f, "BLD_004");
            Assert.AreSame(ghost, world.transform.Find("Ghost"));
            Assert.AreSame(mesh, body.GetComponent<MeshFilter>().sharedMesh);
            Assert.AreNotEqual(good, material.color);
            Assert.AreEqual(90f, ghost.localEulerAngles.y, 0.1f);
            Assert.AreEqual(new Vector4(22.5f, 21.5f, 0, 0), grid.sharedMaterial.GetVector("_Center"));
            world.SetSceneVisible(false);
            Assert.IsFalse(grid.enabled);
            world.SetSceneVisible(true);
            Assert.IsTrue(grid.enabled);
            Assert.AreEqual(mesh.bounds.max.y + 0.5f, world.GhostTop.Value.y, 0.001f);
            world.HideGhost();
            Assert.IsFalse(ghost.gameObject.activeSelf);
            world.SetGridEmphasis(false);
            cam.MoveTo(cam.Focus, Dravio.UI.World.IslandCamera.MidDistance, true);
            yield return null;
            Assert.IsFalse(grid.enabled, "normal exploration hides grid at every zoom");
        }

        [UnityTest]
        public IEnumerator Build_catalog_opens_placement_and_builds()
        {
            _ctx.State.Buildings.RemoveAll(b => b.TypeId == "BLD_005");
            _root.Open("build_catalog");
            yield return null;
            Assert.IsTrue(Exists("catalog.builders"));
            Assert.IsTrue(Exists("catalog.card.BLD_005"));
            _root.CloseAllScreens();
            _root.Open("placement?type=BLD_005");
            yield return null;
            Assert.AreEqual("placement", _root.OpenPanelId);
            Assert.IsFalse(Exists("island.side.quest"), "chế độ đặt ẩn HUD");
            Assert.IsTrue(Exists("place.reason"));
            var confirm = UxId.Find(_root.transform, "place.confirm").GetComponent<UiButton>();
            Assert.IsTrue(confirm.Interactable, confirm.DisabledReason);
            confirm.SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(1, _ctx.State.Buildings.FindAll(b => b.TypeId == "BLD_005").Count);
            Assert.IsNull(_root.OpenPanelId, "đặt xong thì thoát chế độ đặt");
            Assert.IsTrue(Exists("island.side.quest"));
        }

        [UnityTest]
        public IEnumerator Dragon_on_island_opens_dragon_panel()
        {
            yield return null;
            var world = Object.FindAnyObjectByType<Dravio.UI.World.IslandWorld>();
            Assert.IsTrue(Exists("island.scene.dragon_icon"), "rồng đói/ốm có huy hiệu trên cảnh");
            var screen = world.DragonScreen("DRG_A2");
            Assert.IsTrue(screen.HasValue, "rồng nằm trong khung ở mức vừa");
            Assert.AreEqual("DRG_A2", world.PickDragon(screen.Value));

            _root.Open("dragon_panel?id=DRG_A2");
            yield return null;
            Assert.AreEqual("dragon_panel", _root.OpenPanelId);
            Assert.IsTrue(Exists("dpanel.bio"));
            Assert.IsTrue(Exists("dpanel.task"));
            var assign = UxId.Find(_root.transform, "dpanel.assign").GetComponent<UiButton>();
            Assert.IsFalse(assign.Interactable);
            Assert.AreEqual("Đang đói", assign.DisabledReason);

            int before = _ctx.State.Dragon("DRG_A2").Satiety;
            var feed = UxId.Find(_root.transform, "dpanel.feed").GetComponent<UiButton>();
            Assert.IsTrue(feed.Interactable, feed.DisabledReason);
            feed.SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.Greater(_ctx.State.Dragon("DRG_A2").Satiety, before);

            UxId.Find(_root.transform, "dpanel.profile").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsNull(_root.OpenPanelId, "mở hồ sơ L3 thì đóng panel rồng");
            Assert.AreEqual("dragon_profile", _root.Stack[0].ScreenId);
        }

        [UnityTest]
        public IEnumerator Quest_screen_claims_and_goes_to_target()
        {
            _root.Open("quest");
            yield return null;
            Assert.IsTrue(Exists("quest.tabs"));
            Assert.IsTrue(Exists("quest.claim_all"), "2 nhiệm vụ chính nhận được");
            long gold = _ctx.State.Balance("gold");
            UxId.Find(_root.transform, "quest.row.claim").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(gold + 100, _ctx.State.Balance("gold"), "QST_003: +100 vàng qua biên nhận");
            Assert.IsNull(_root.CurrentDialog, "S62: thưởng thường không bắt xác nhận");
            Assert.IsTrue(Exists("reward.fly.chip"), "thưởng bay vào túi");
            Assert.IsFalse(UxId.Find(_root.transform, "reward.fly").GetComponent<CanvasGroup>().blocksRaycasts);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsFalse(Exists("reward.fly"), "bay xong thì tự dọn");

            UxId.Find(_root.transform, "quest.tab.daily").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("quest.reset"));
            Assert.IsTrue(Exists("quest.points"));
            UxId.Find(_root.transform, "quest.claim_all").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(UxId.Find(_root.transform, "quest.points.chest").GetComponent<UiButton>().Interactable, "đủ 3 việc thì mở rương");

            UxId.Find(_root.transform, "quest.tab.main").GetComponent<UiButton>().SimulateClick();
            yield return null;
            UxId.Find(_root.transform, "quest.row.go").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.AreEqual(0, _root.StackDepth, "Đi tới công trình thì về đảo");
            Assert.AreEqual("building", _root.OpenPanelId);
        }

        [UnityTest]
        public IEnumerator Mail_screen_marks_read_and_claims()
        {
            _root.Open("mail");
            yield return null;
            Assert.IsTrue(Exists("mail.tabs"));
            Assert.IsTrue(Exists("mail.detail"));
            Assert.IsNotNull(_ctx.State.MailById("MAIL_1").ReadAt, "mở thư thì đánh dấu đọc");
            long gold = _ctx.State.Balance("gold");
            UxId.Find(_root.transform, "mail.claim").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(gold + 60, _ctx.State.Balance("gold"));
            Assert.IsNotNull(_ctx.State.MailById("MAIL_1").ClaimedAt);
            Assert.IsTrue(Exists("mail.claim_all"), "còn MAIL_2 an toàn");
        }

        [UnityTest]
        public IEnumerator Dragon_list_reuses_unchanged_cards_when_one_dragon_changes()
        {
            _root.Open("dragon_list?tab=all");
            yield return null;
            var grid = UxId.Find(_root.transform, "dlist.card").transform.parent;
            var first = grid.Find("Card_DRG_A1");
            var second = grid.Find("Card_DRG_A2");
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            _ctx.State.Dragon("DRG_A2").Nickname = "New name";
            _ctx.State.NotifyChanged();
            Assert.IsTrue(first.gameObject.activeSelf);
            Assert.IsFalse(second.gameObject.activeSelf);
            yield return null;
            Assert.AreSame(first, grid.Find("Card_DRG_A1"));
            var updated = grid.Find("Card_DRG_A2");
            Assert.IsNotNull(updated);
            Assert.AreEqual("New name", updated.Find("Name").GetComponent<UnityEngine.UI.Text>().text);
        }

        [UnityTest]
        public IEnumerator World_button_opens_archipelago_preview_in_dev()
        {
            bool before = Dravio.Domain.State.WorldCatalog.PreviewEnabled;
            bool reduced = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            Dravio.Domain.State.WorldCatalog.PreviewEnabled = true;
            Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
            try
            {
                _root.RebuildAll();
                yield return null;
                var world = UxId.Find(_root.transform, "island.main.world");
                Assert.IsTrue(world.gameObject.activeInHierarchy, "bản dev: có nút Quần đảo");
                Assert.IsNotNull(world.GetComponent<UiButton>().IconArt.sprite);
                world.GetComponent<UiButton>().SimulateClick();
                yield return null;
                Assert.IsNotNull(UxId.Find(_root.transform, "world.map"));
                Assert.AreEqual("Bến Khởi Hành", UxId.Find(_root.transform, "world.detail.name").GetComponent<UnityEngine.UI.Text>().text);
                UxId.Find(_root.transform, "world.poi.POI_001").GetComponent<UiButton>().SimulateClick();
                yield return null;
                Assert.AreEqual("Bãi quả Lộc", UxId.Find(_root.transform, "world.detail.name").GetComponent<UnityEngine.UI.Text>().text);
                Assert.IsFalse(UxId.Find(_root.transform, "world.send").GetComponent<UiButton>().Interactable, "chưa gửi đoàn");
                var poi = UxId.Find(_root.transform, "world.poi.POI_001").transform.parent;
                var art = poi.Find("Island").GetComponent<UnityEngine.UI.Image>();
                Assert.AreSame(Dravio.UI.Theme.SpriteFactory.MapIsland("res.food"), art.sprite);
                Assert.IsFalse(art.raycastTarget);
                Assert.AreNotSame(art.sprite, Dravio.UI.Theme.SpriteFactory.MapIsland("res.gold"));
                Assert.IsTrue(UxId.Find(_root.transform, "world.map").transform.parent.GetComponent<UnityEngine.UI.ScrollRect>().vertical);
                var far = UxId.Find(_root.transform, "world.poi.POI_024");
                far.GetComponent<UiButton>().SimulateClick();
                Assert.IsTrue(far.transform.parent.Find("Lock").gameObject.activeSelf);
                var oldHq = _ctx.State.Account.HqLevel;
                try
                {
                    _ctx.State.Account.HqLevel = 22;
                    _ctx.State.NotifyChanged();
                    yield return null;
                    Assert.IsFalse(far.transform.parent.Find("Lock").gameObject.activeSelf);
                    Assert.IsFalse(UxId.Find(_root.transform, "world.send").GetComponent<UiButton>().Interactable);
                }
                finally { _ctx.State.Account.HqLevel = oldHq; }
            }
            finally
            {
                Dravio.Domain.State.WorldCatalog.PreviewEnabled = before;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = reduced;
            }
        }

        [UnityTest]
        public IEnumerator Island_core_keeps_the_warning_team_but_never_reuses_a_held_order()
        {
            UiButton Button(string id) => UxId.Find(_root.transform, id).GetComponent<UiButton>();
            var state = _ctx.State;
            var core = state.Core;
            _ctx.Campaign = true;
            _root.Open("island_core");
            Assert.AreEqual(0, _root.StackDepth);
            typeof(IslandCoreState).GetProperty(nameof(IslandCoreState.Enabled)).SetValue(core, true);
            _root.Open("campaign");
            yield return null;
            Button("campaign.island_core").SimulateClick();
            yield return null;
            Assert.AreEqual(1, _root.StackDepth, "Leave room for a replay");
            Assert.AreEqual("island_core", _root.Stack[0].ScreenId);
            Assert.IsFalse(Button("core.submit").Interactable, "HQ is upgrading");
            state.Jobs.Clear();
            state.NotifyChanged();
            Assert.IsTrue(Button("core.submit").Interactable);
            Assert.IsFalse(Button("core.pick.DRG_A5").Interactable, "Baby");
            Button("core.pick.DRG_A2").SimulateClick();
            StringAssert.Contains("15s", Button("core.submit").Label.text);

            core.StageId = "PVE_001";
            core.StormAt = _ctx.Now + 1;
            core.EndsAt = core.StormAt + IslandCoreState.StormSeconds;
            state.NotifyChanged();
            Button("core.pick.DRG_A2").SimulateClick();
            var warning = Button("core.submit");
            Assert.IsFalse(warning.Interactable);
            ((FixedClock)_ctx.Clock).NowSeconds++;
            state.NotifyPresentationChanged();
            var order = Button("core.submit");
            Assert.AreNotSame(warning, order);
            Assert.IsTrue(order.Interactable);
            StringAssert.Contains("1/5", order.Label.text);
            Button("core.shelter").SimulateClick();
            var confirmation = Button("core.submit");
            Assert.AreNotSame(order, confirmation);
            Assert.IsFalse(order.gameObject.activeSelf);
            _ctx.CampaignBusy = true;
            state.NotifyPresentationChanged();
            Assert.IsFalse(Button("core.submit").Interactable);
            _ctx.CampaignBusy = false;
            state.NotifyPresentationChanged();
            Assert.AreNotSame(confirmation, Button("core.submit"));
            confirmation.SimulateClick();
            Assert.IsEmpty(state.Pending);
            ((FixedClock)_ctx.Clock).NowSeconds = core.EndsAt;
            state.NotifyPresentationChanged();
            Assert.IsNull(UxId.Find(_root.transform, "core.submit"));
            _root.Back();
            Assert.AreEqual(0, _root.StackDepth);
        }

        [UnityTest]
        public IEnumerator Island_core_replay_returns_to_defence_without_touching_live_pve()
        {
            _ctx.Campaign = true;
            var core = _ctx.State.Core;
            typeof(IslandCoreState).GetProperty(nameof(IslandCoreState.Enabled)).SetValue(core, true);
            var live = _ctx.LastBattle = new Dravio.Domain.Presenters.BattleOutcome();
            core.LastId = "example";
            var battle = core.LastBattle = new Dravio.Domain.Presenters.BattleOutcome
            {
                StageId = "PVE_001", Seconds = 20, EnemyHpMax = 100, Win = true
            };
            battle.Team.Add("DRG_A2");
            battle.HpMax.Add("DRG_A2", 100);
            battle.Log.Add(new Dravio.Domain.Presenters.BattleEvent { Tick = 10, Actor = "DRG_A2", Target = "enemy", Amount = 100 });
            battle.Portraits = Dravio.Domain.Presenters.DemoReplay.Capture(_ctx.State, battle);
            _root.Open("island_core");
            yield return null;
            _root.Open("battle_replay?storm=expired");
            _root.Open("battle_replay?storm=example&record=1");
            _root.Open("battle_replay?storm=example&flight=example");
            Assert.AreEqual(1, _root.StackDepth);
            UxId.Find(_root.transform, "core.replay").GetComponent<UiButton>().SimulateClick();
            Assert.AreEqual(2, _root.StackDepth);
            Assert.IsNotNull(UxId.Find(_root.transform, "replay.restart"));
            _root.Back();
            Assert.AreEqual(1, _root.StackDepth);
            Assert.AreEqual("island_core", _root.Stack[0].ScreenId);
            Assert.AreSame(live, _ctx.LastBattle);
            Assert.IsNull(_root.CurrentDialog);
            Assert.IsEmpty(_ctx.State.Pending);
        }

        [UnityTest]
        public IEnumerator Campaign_world_hides_unexplored_islands_and_restores_flights_on_reentry()
        {
            bool reduced = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                _ctx.Campaign = true;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                _root.Open("world_map");
                Assert.AreEqual(0, _root.StackDepth, "A disabled campaign cannot be opened by a direct link");
                var w = _ctx.State.World;
                typeof(WorldState).GetProperty(nameof(WorldState.Enabled)).SetValue(w, true);
                _ctx.State.NotifyChanged();
                UxId.Find(_root.transform, "island.main.world").GetComponent<UiButton>().SimulateClick();
                yield return null;
                var poi = UxId.Find(_root.transform, "world.poi.POI_001");
                Assert.IsTrue(poi.transform.parent.Find("Mist").gameObject.activeSelf);
                Assert.IsFalse(poi.transform.parent.Find("Island").gameObject.activeSelf);
                poi.GetComponent<UiButton>().SimulateClick();
                yield return null;
                var send = UxId.Find(_root.transform, "world.send").GetComponent<UiButton>();
                Assert.IsFalse(send.Interactable);
                UxId.Find(_root.transform, "world.pick.DRG_A2").GetComponent<UiButton>().SimulateClick();
                Assert.IsTrue(send.Interactable);
                Assert.AreEqual("Xem lộ trình", send.Label.text);
                _root.Back();
                var now = _ctx.Now;
                w.Missions.Add(new Expedition
                {
                    Id = "flight", StartAt = now - 120, ArriveAt = now + 120, ReturnAt = now + 120, HomeAt = now + 360,
                    DragonIds = new[] { "DRG_A2" }, PoiId = "POI_001", Path = new[] { "POI_019", "POI_001" },
                });
                _root.Open("world_map");
                yield return null;
                Assert.IsTrue(UxId.Find(_root.transform, "world.flight.flight").gameObject.activeInHierarchy);
                var recall = UxId.Find(_root.transform, "world.send").GetComponent<UiButton>();
                Assert.AreEqual("Gọi về", recall.Label.text);
                recall.SimulateClick();
                var confirm = UxId.Find(_root.transform, "world.send").GetComponent<UiButton>();
                Assert.AreNotSame(recall, confirm, "A press on Recall must never release onto Confirm.");
                Assert.IsFalse(recall.gameObject.activeSelf);
                Assert.AreEqual("Xác nhận gọi về", confirm.Label.text);
                _ctx.State.NotifyChanged();
                Assert.AreSame(confirm, UxId.Find(_root.transform, "world.send").GetComponent<UiButton>());
                _ctx.CampaignBusy = true;
                _ctx.State.NotifyPresentationChanged();
                var blocked = UxId.Find(_root.transform, "world.send").GetComponent<UiButton>();
                Assert.IsFalse(blocked.Interactable);
                _ctx.CampaignBusy = false;
                _ctx.State.NotifyPresentationChanged();
                Assert.AreNotSame(blocked, UxId.Find(_root.transform, "world.send").GetComponent<UiButton>(),
                    "A held press on a disabled confirmation cannot commit after a server response.");
                w.Discovered.Add("POI_001");
                w.Missions.Clear();
                _ctx.State.NotifyChanged();
                yield return null;
                poi = UxId.Find(_root.transform, "world.poi.POI_001");
                Assert.IsFalse(poi.transform.parent.Find("Mist").gameObject.activeSelf);
                Assert.IsTrue(poi.transform.parent.Find("Island").gameObject.activeSelf);
                Assert.IsNull(UxId.Find(_root.transform, "world.flight.flight"));
                _root.Back();
                Assert.IsTrue(_root.World.Camera.InputEnabled);
            }
            finally
            {
                _ctx.Campaign = false;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = reduced;
            }
        }

        [UnityTest]
        public IEnumerator World_zoom_coroutine_restores_camera_when_preview_is_revoked()
        {
            var camera = _root.World.Camera;
            bool preview = WorldCatalog.PreviewEnabled;
            bool reduced = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                WorldCatalog.PreviewEnabled = true;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                camera.MoveTo(camera.Focus, Dravio.UI.World.IslandCamera.MidDistance, true);
                _root.Open("world_map");
                Assert.IsTrue(_root.WorldZooming);
                Assert.IsFalse(camera.InputEnabled);
                WorldCatalog.PreviewEnabled = false;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                for (int i = 0; i < 10 && _root.WorldZooming; i++) yield return null;
                yield return null;
                Assert.IsFalse(_root.WorldZooming);
                Assert.AreEqual(0, _root.StackDepth);
                Assert.IsTrue(camera.InputEnabled);
                Assert.AreEqual(0.70f, camera.Zoom01, 0.001f);
            }
            finally
            {
                WorldCatalog.PreviewEnabled = preview;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = reduced;
            }
        }

        [UnityTest]
        public IEnumerator Island_zoom_is_bounded_and_world_requires_preview_gate()
        {
            var camera = _root.World.Camera;
            bool preview = WorldCatalog.PreviewEnabled;
            bool reduced = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = true;
                WorldCatalog.PreviewEnabled = false;
                camera.MoveTo(new Vector3(-999, 0, 999), Dravio.UI.World.IslandCamera.MidDistance, true);
                Assert.AreEqual(0.70f, camera.Zoom01, 0.001f);
                Assert.That(camera.Focus.x, Is.InRange(0f, (float)BuildingCatalog.IslandSize));
                Assert.That(camera.Focus.z, Is.InRange(0f, (float)BuildingCatalog.IslandSize));
                // At a 16:9 gameplay viewport, opposite pans must remain
                // distinct and the four projected corners stay on the island.
                float previousAspect = camera.Cam.aspect;
                try
                {
                    camera.Cam.aspect = 16f / 9f;
                    camera.MoveTo(new Vector3(-999, 0, -999), Dravio.UI.World.IslandCamera.MidDistance, true);
                    var low = camera.Focus;
                    camera.MoveTo(new Vector3(999, 0, 999), Dravio.UI.World.IslandCamera.MidDistance, true);
                    Assert.Greater((camera.Focus - low).sqrMagnitude, 1f);
                    foreach (var corner in new[] { Vector2.zero, Vector2.one, Vector2.right, Vector2.up })
                    {
                        var ray = camera.Cam.ViewportPointToRay(corner);
                        var hit = ray.origin + ray.direction * (-ray.origin.y / ray.direction.y);
                        Assert.That(hit.x, Is.InRange(-0.01f, BuildingCatalog.IslandSize + 0.01f));
                        Assert.That(hit.z, Is.InRange(-0.01f, BuildingCatalog.IslandSize + 0.01f));
                    }
                }
                finally { camera.Cam.aspect = previousAspect; }
                var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
                camera.ZoomAt(center, 100f);
                Assert.AreEqual(0, _root.StackDepth);
                Assert.AreEqual(Dravio.UI.World.IslandCamera.FarDistance, camera.Distance);
                _root.Open("world_map");
                Assert.AreEqual(0, _root.StackDepth, "direct link cannot bypass preview");
                WorldCatalog.PreviewEnabled = true;
                camera.MoveTo(new Vector3(32, 0, 32), Dravio.UI.World.IslandCamera.MidDistance, true);
                camera.ZoomAt(center, 100f);
                Assert.AreEqual("world_map", _root.Stack[0].ScreenId);
                Assert.IsFalse(camera.InputEnabled);
                _root.Back();
                Assert.AreEqual(0, _root.StackDepth);
                Assert.IsTrue(camera.InputEnabled);
                Assert.AreEqual(0.70f, camera.Zoom01, 0.001f);
                camera.PointerOverride = _ => { };
                camera.ZoomAt(center, 100f);
                Assert.AreEqual(0, _root.StackDepth, "placement cannot switch to world");
                camera.PointerOverride = null;
                yield return null;
            }
            finally
            {
                camera.PointerOverride = null;
                WorldCatalog.PreviewEnabled = preview;
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = reduced;
            }
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Full_screen_suspends_island_without_losing_synced_models()
        {
            var world = _root.World;
            var cam = world.Camera;
            var output = _root.GetComponentInChildren<UiDisplayCamera>(true);
            Assert.IsNotNull(output, "the UI owns its display fallback before opening a full screen");
            var fallback = output.GetComponent<Camera>();
            Assert.IsFalse(fallback.enabled, "the visible island already supplies display output");
            var focus = cam.Focus;
            var distance = cam.Distance;
            var host = world.transform.Find("Buildings");
            var hq = host.GetComponentsInChildren<Dravio.UI.World.WorldBuilding>().First(b => b.Id == "B_HQ");
            var dragon = world.transform.Find("Dragons").GetComponentInChildren<Dravio.UI.World.WorldDragon>();
            Assert.IsTrue(cam.Cam.enabled);
            var vms = Dravio.Domain.Presenters.BuildingPresenter.Scene(_ctx.State, _ctx.Now, Loc.Current, _ctx.Rules.Buildings);
            var vm = vms.First(v => v.BuildingId == hq.Id);
            _root.Open("quest");
            yield return null;
            Assert.IsFalse(world.SceneVisible);
            Assert.IsFalse(cam.Cam.enabled);
            Assert.IsFalse(cam.enabled);
            Assert.IsFalse(cam.InputEnabled);
            Assert.IsTrue(fallback.isActiveAndEnabled, "suspending the island must retain an actual display camera");
            Assert.IsTrue(Camera.allCameras.Contains(fallback));
            Assert.AreEqual(CameraType.Game, fallback.cameraType);
            Assert.IsNull(fallback.targetTexture, "a preview RenderTexture cannot supply Game display output");
            Assert.AreEqual(0, fallback.targetDisplay);
            Assert.AreEqual(new Rect(0, 0, 1, 1), fallback.rect);
            Assert.AreEqual(CameraClearFlags.SolidColor, fallback.clearFlags);
            Assert.AreEqual(0, fallback.cullingMask, "the hidden world must not render through the fallback");
            Assert.IsFalse(fallback.CompareTag("MainCamera"));
            Assert.IsNull(fallback.GetComponent<AudioListener>());
            Assert.IsFalse(host.gameObject.activeInHierarchy);
            Assert.IsFalse(dragon.gameObject.activeInHierarchy);
            Assert.IsFalse(world.Leader.gameObject.activeInHierarchy);
            Assert.IsFalse(world.transform.Find("ShoreWaves").gameObject.activeInHierarchy);
            Assert.IsTrue(world.DayNight.isActiveAndEnabled);
            // A hidden island still binds the latest read model, but no stale celebration.
            vm.LevelText = (int.Parse(vm.LevelText) + 1).ToString();
            world.Sync(vms, null);
            yield return null;
            Assert.AreSame(hq, host.GetComponentsInChildren<Dravio.UI.World.WorldBuilding>(true).First(b => b.Id == hq.Id));
            Assert.IsEmpty(host.GetComponentsInChildren<Dravio.UI.World.Confetti>(true));
            _root.CloseAllScreens();
            yield return null;
            Assert.IsTrue(world.SceneVisible);
            Assert.IsTrue(cam.Cam.enabled && cam.enabled && cam.InputEnabled);
            Assert.IsFalse(fallback.enabled, "the fallback yields as soon as the island owns display output again");
            Assert.IsTrue(dragon.gameObject.activeInHierarchy);
            Assert.IsTrue(world.Leader.gameObject.activeInHierarchy);
            Assert.AreEqual(focus, cam.Focus);
            Assert.AreEqual(distance, cam.Distance);
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Island_nameplates_are_outline_only_and_status_survives_name_lod()
        {
            var world = _root.World;
            var scene = _root.LayerRoot(UiRoot.Layer.Scene);
            var labels = UxId.All(scene, true).Where(u => u.Value == "island.scene.building").ToArray();
            var hq = labels.Single(u => u.name == "Bld_B_HQ").transform;
            var farm = labels.Single(u => u.name == "Bld_B_FARM").transform;
            var name = hq.Find("Pill/Name").GetComponent<UnityEngine.UI.Text>();
            Assert.AreEqual(Color.white, name.color);
            Assert.IsNotNull(name.GetComponent<UnityEngine.UI.Outline>());
            Assert.AreEqual(0f, hq.Find("Pill").GetComponent<UnityEngine.UI.Image>().color.a);
            Assert.IsTrue(hq.Find("Job").gameObject.activeSelf, "Busy HQ has independent status");
            Assert.IsTrue(farm.Find("Bubble").gameObject.activeSelf, "Full farm has harvest status");
            var camera = world.Camera;
            var target = world.TopOf("B_HQ").Value;
            camera.MoveTo(new Vector3(target.x, 0, target.z), Dravio.UI.World.IslandCamera.MidDistance, true);
            yield return null;
            yield return null;
            foreach (var label in labels.Where(u => u.gameObject.activeInHierarchy))
                Assert.IsFalse(label.transform.Find("Pill").gameObject.activeSelf, "Far zoom suppresses names");
            Assert.IsTrue(hq.Find("Job").gameObject.activeSelf);
            Assert.IsTrue(farm.Find("Bubble").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Island_labels_hide_under_hud_and_screens_hide_island()
        {
            yield return null;
            var res = (RectTransform)UxId.Find(_root.transform, "island.hud.res.gold").transform;
            Vector2 onPill = RectTransformUtility.WorldToScreenPoint(null, res.TransformPoint(res.rect.center));
            Assert.IsTrue(_root.CoversScene(onPill), "nhãn cảnh dưới ô tài nguyên bị che");
            Assert.IsFalse(_root.CoversScene(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)), "giữa đảo trống");

            _root.Open("quest");
            yield return null;
            Assert.IsFalse(_root.LayerRoot(UiRoot.Layer.Scene).gameObject.activeSelf, "ngoài đảo: ẩn nhãn cảnh");
            Assert.IsFalse(_root.LayerRoot(UiRoot.Layer.Hud).gameObject.activeSelf);
            var bg = UxId.Find(_root.transform, "quest").GetComponent<UnityEngine.UI.Image>();
            Assert.AreEqual(1f, bg.color.a, 0.001f, "khung cửa sổ đặc, không thấy đảo xuyên qua chữ");
            _root.CloseAllScreens();
            yield return null;
            Assert.IsTrue(_root.LayerRoot(UiRoot.Layer.Scene).gameObject.activeSelf);
            Assert.IsTrue(_root.LayerRoot(UiRoot.Layer.Hud).gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Dragon_list_search_filters_cards_and_offers_clear()
        {
            _root.Open("dragon_list?tab=active");
            yield return null;
            UxId.Find(_root.transform, "dlist.search").GetComponent<UiButton>().SimulateClick();
            yield return null;
            var field = UxId.Find(_root.transform, "dlist.search.field").GetComponent<UnityEngine.UI.InputField>();
            Assert.IsTrue(field.gameObject.activeInHierarchy);
            field.text = "zzz";
            yield return null;
            Assert.IsTrue(UxId.Find(_root.transform, "dlist.empty").gameObject.activeSelf);
            Assert.IsTrue(UxId.Find(_root.transform, "dlist.search.clear").gameObject.activeSelf);
            Assert.IsFalse(UxId.Find(_root.transform, "dlist.empty.hatch").gameObject.activeSelf, "đang tìm thì không mời ấp trứng");
            UxId.Find(_root.transform, "dlist.search.clear").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.AreEqual("", field.text);
            Assert.IsFalse(UxId.Find(_root.transform, "dlist.empty").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Bag_search_filters_grid_and_clears_on_close()
        {
            _root.Open("bag");
            yield return null;
            var bar = UxId.Find(_root.transform, "bag.search.field");
            Assert.IsFalse(bar.gameObject.activeInHierarchy, "ô tìm ẩn tới khi bấm Tìm");
            UxId.Find(_root.transform, "bag.search").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(bar.gameObject.activeInHierarchy);
            var field = bar.GetComponent<UnityEngine.UI.InputField>();
            field.text = "zzzz";
            yield return null;
            Assert.IsNotNull(UxId.Find(_root.transform, "bag.search.clear"), "không khớp thì có nút Xóa tìm kiếm");
            Assert.IsNull(UxId.Find(_root.transform, "bag.cell"));
            UxId.Find(_root.transform, "bag.search.close").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.AreEqual("", field.text);
            Assert.IsNotNull(UxId.Find(_root.transform, "bag.cell"), "đóng ô tìm thì lưới về như cũ");
        }

        [UnityTest]
        public IEnumerator Bag_reuses_cell_and_tab_when_inventory_quantity_changes()
        {
            _root.Open("bag?tab=speedup");
            yield return null;
            var cell = UxId.Find(_root.transform, "bag.cell");
            var grid = cell.transform.parent;
            var item = grid.Find("Cell_ITM_002");
            var tab = UxId.Find(_root.transform, "bag.tab.speedup");
            Assert.IsNotNull(item);
            var qty = item.Find("Qty").GetComponent<UnityEngine.UI.Text>();
            string before = qty.text;
            _ctx.State.Inventory["ITM_002"] += 1;
            _ctx.State.NotifyChanged();
            yield return null;
            Assert.AreSame(item, grid.Find("Cell_ITM_002"));
            Assert.AreSame(tab, UxId.Find(_root.transform, "bag.tab.speedup"));
            Assert.AreNotEqual(before, qty.text);
        }

        [UnityTest]
        public IEnumerator Bag_uses_speedup_on_running_job()
        {
            _root.Open("bag?tab=speedup");
            yield return null;
            Assert.IsTrue(Exists("bag.tabs"));
            Assert.IsTrue(Exists("bag.cell"));
            Assert.IsTrue(Exists("bag.sources"));
            var job = _ctx.State.Jobs.Find(j => j.Id == "JOB_1");
            long end = job.EndAt;
            UxId.Find(_root.transform, "bag.action").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsNotNull(_root.CurrentDialog, "mở hộp Sử dụng");
            Assert.IsTrue(Exists("bag.use.preview"));
            UxId.Find(_root.transform, "bag.use.dialog.primary").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(end - 60, job.EndAt, "1 × tăng tốc 1 phút");
            Assert.AreEqual(4, _ctx.State.Inventory["ITM_002"]);
        }

        [UnityTest]
        public IEnumerator Settings_volume_bar_drags_to_value_and_saves_on_release()
        {
            var saved = SettingsStore.Current;
            SettingsStore.Set(new Dravio.Domain.State.SettingsValues());
            try
            {
                _root.Open("settings");
                yield return null;
                var drag = UxId.Find(_root.transform, "settings.audio.music.drag").GetComponent<SliderDrag>();
                Assert.IsNotNull(drag, "thanh âm lượng kéo được");
                drag.SimulateDrag(0.42f);
                yield return null;
                Assert.AreEqual(40, SettingsStore.Current.Music, "bám bước 5");
                Assert.AreEqual(100, SliderDrag.ValueAt(1.3f));
                Assert.AreEqual(0, SliderDrag.ValueAt(-0.2f));
                Assert.AreEqual(45, SliderDrag.ValueAt(0.44f));
            }
            finally
            {
                SettingsStore.Set(saved ?? new Dravio.Domain.State.SettingsValues());
            }
        }

        [UnityTest]
        public IEnumerator Settings_apply_immediately_and_keep_screen_on_rebuild()
        {
            var saved = SettingsStore.Current;
            _root.Open("settings");
            yield return null;
            Assert.IsTrue(Exists("settings.tabs"));
            Assert.IsTrue(Exists("settings.audio.music"));
            UxId.Find(_root.transform, "settings.audio.mute_all.toggle").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.AreEqual(0f, AudioListener.volume);
            Assert.IsFalse(UxId.Find(_root.transform, "settings.audio.music.plus").GetComponent<UiButton>().Interactable);

            UxId.Find(_root.transform, "settings.tab.access").GetComponent<UiButton>().SimulateClick();
            yield return null;
            UxId.Find(_root.transform, "settings.access.text_scale.150").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.AreEqual(1.5f, Dravio.UI.Theme.DisplaySettings.TextScale, 0.001f);
            Assert.AreEqual("settings", _root.Stack[0].ScreenId, "dựng lại vẫn giữ màn Cài đặt");
            Assert.IsTrue(Exists("settings.access.text_scale"), "và giữ tab đang mở");

            SettingsStore.Set(new Dravio.Domain.State.SettingsValues());
            _root.RebuildAll();
            Assert.AreEqual(1f, Dravio.UI.Theme.DisplaySettings.TextScale, 0.001f);
            if (saved != null) SettingsStore.Set(saved);
        }

        [UnityTest]
        public IEnumerator Rebuild_preserves_building_id_selected_tab_and_dragon_id()
        {
            _root.Open("building?id=B_FARM");
            yield return null;
            UxId.Find(_root.transform, "bld.tabs.up").GetComponent<UiButton>().SimulateClick();
            Loc.SetLang(Lang.En);
            yield return null;
            Assert.AreEqual("building", _root.OpenPanelId);
            Assert.AreEqual("B_FARM", _root.OpenPanelLink.Arg("id"));
            Assert.AreEqual("up", _root.OpenPanelLink.Arg("tab"));
            Assert.IsTrue(Exists("bld.title"));

            _root.Open("dragon_panel?id=DRG_A2");
            yield return null;
            _root.RebuildAll();
            yield return null;
            Assert.AreEqual("dragon_panel", _root.OpenPanelId);
            Assert.AreEqual("DRG_A2", _root.OpenPanelLink.Arg("id"));
            Assert.IsTrue(Exists("dpanel.bio"));
        }

        [UnityTest]
        public IEnumerator Rebuild_placement_retains_type_and_camera_input()
        {
            _ctx.State.Buildings.RemoveAll(b => b.TypeId == "BLD_005");
            _root.Open("placement?type=BLD_005");
            yield return null;
            Assert.IsNotNull(_root.World.Camera.PointerOverride);

            _root.RebuildAll();
            yield return null; // panel cũ đã Destroy: không được xóa callback của panel mới.
            Assert.AreEqual("placement", _root.OpenPanelId);
            Assert.AreEqual("BLD_005", _root.OpenPanelLink.Arg("type"));
            Assert.IsNotNull(_root.World.Camera.PointerOverride);
            Assert.IsTrue(_root.World.GhostTop.HasValue);
            Assert.IsFalse(Exists("island.side.quest"));
            Assert.AreEqual(0, _ctx.State.Buildings.FindAll(b => b.TypeId == "BLD_005").Count);

            _root.ClosePanel();
            Assert.IsNull(_root.World.Camera.PointerOverride);
            Assert.IsFalse(_root.World.GhostTop.HasValue);
            Assert.IsTrue(Exists("island.side.quest"));
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Pve_map_defers_rebuild_while_replay_hides_it_and_shows_latest_result_on_return()
        {
            _ctx.Campaign = true;
            _root.Open("pve?stage=PVE_004");
            var map = UxId.Find(_root.transform, "pve.map").transform;
            var before = map.Find("Node_PVE_004");
            Assert.IsNotNull(before);

            var core = _ctx.State.Core;
            typeof(IslandCoreState).GetProperty(nameof(IslandCoreState.Enabled)).SetValue(core, true);
            core.LastId = "hidden-pve-map-test";
            var replay = core.LastBattle = new Dravio.Domain.Presenters.BattleOutcome
            {
                StageId = "PVE_001", Seconds = 20, EnemyHpMax = 100, Win = true
            };
            replay.Team.Add("DRG_A2");
            replay.HpMax.Add("DRG_A2", 100);
            replay.Log.Add(new Dravio.Domain.Presenters.BattleEvent
                { Tick = 10, Actor = "DRG_A2", Target = "enemy", Amount = 100 });
            replay.Portraits = Dravio.Domain.Presenters.DemoReplay.Capture(_ctx.State, replay);
            _root.Open("battle_replay?storm=hidden-pve-map-test");
            Assert.IsFalse(map.gameObject.activeInHierarchy);
            Assert.IsTrue(Exists("replay.restart"));

            Assert.IsTrue(_ctx.State.Pve.FirstWins.Add("PVE_004"));
            // Same notification as the player's campaign refresh while watching a replay.
            _ctx.State.NotifyPresentationChanged();
            yield return null;
            Assert.AreSame(before, map.Find("Node_PVE_004"), "A hidden map must not recreate nodes");
            LogAssert.NoUnexpectedReceived();

            _root.Back();
            yield return null;
            yield return null;
            Assert.AreEqual("pve", _root.Stack[_root.StackDepth - 1].ScreenId);
            Assert.IsTrue(map.gameObject.activeInHierarchy);
            var after = map.Find("Node_PVE_004");
            Assert.IsNotNull(after);
            Assert.AreNotSame(before, after, "Returning to PvE must render the latest stage state");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Pve_suggestion_previews_then_adds_without_sending_a_battle()
        {
            var saved = _ctx.State.Pve.LastLineup.ToArray();
            var gold = _ctx.State.Balance("gold");
            _root.Open("pve_prep?stage=PVE_004&draft=1");
            yield return null;
            var button = UxId.Find(_root.transform, "prep.suggest.add").GetComponent<UiButton>();
            var preview = UxId.Find(_root.transform, "prep.suggest.preview");
            Assert.IsNotNull(preview);
            Assert.IsTrue(button.Interactable);
            var fight = UxId.Find(_root.transform, "prep.fight").GetComponent<UiButton>();
            Assert.IsFalse(fight.Interactable, "opening preparation must not auto-pick");
            button.SimulateClick();
            yield return null;
            Assert.IsTrue(fight.Interactable);
            Assert.IsFalse(Exists("prep.suggest.add"), "stage 4 recommends one dragon");
            Assert.AreEqual("pve_prep", _root.Stack[_root.StackDepth - 1].ScreenId);
            Assert.IsFalse(_ctx.State.Pve.FirstWins.Contains("PVE_004"));
            CollectionAssert.AreEqual(saved, _ctx.State.Pve.LastLineup);
            Assert.AreEqual(gold, _ctx.State.Balance("gold"));
            Assert.IsEmpty(_ctx.State.Pending);
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Pve_training_returns_to_exact_draft_after_confirmed_skill_upgrade()
        {
            var d = _ctx.State.Dragon("DRG_A6");
            var skill = d.Skills[0];
            int level = skill.Level;
            long books = Dravio.Domain.Presenters.SkillsPresenter.Books(_ctx.State);
            var saved = _ctx.State.Pve.LastLineup.ToArray();
            _root.Open("pve");
            _root.Open("pve_prep?stage=PVE_004&draft=1&tactics=strongest&slot3=DRG_A6");
            yield return null;
            Assert.IsTrue(Exists("prep.training.loadout.3"));
            UxId.Find(_root.transform, "prep.training.open.3").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.AreEqual("skills", _root.Stack[_root.StackDepth - 1].ScreenId);
            Assert.IsTrue(Exists("skills.prep"));
            Assert.AreEqual(2, _root.StackDepth);
            var upgrade = UxId.Find(_root.transform, "skills.upgrade").GetComponent<UiButton>();
            Assert.IsTrue(upgrade.Interactable);
            upgrade.SimulateClick();
            Assert.AreEqual(level, skill.Level);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(level + 1, skill.Level);
            Assert.AreEqual(books - SkillCatalog.BooksForLevel[level + 1],
                Dravio.Domain.Presenters.SkillsPresenter.Books(_ctx.State));
            UxId.Find(_root.transform, "skills.prep").GetComponent<UiButton>().SimulateClick();
            yield return null;
            var restored = _root.Stack[_root.StackDepth - 1];
            Assert.AreEqual("pve_prep", restored.ScreenId);
            Assert.AreEqual("strongest", restored.Arg("tactics"));
            Assert.AreEqual("DRG_A6", restored.Arg("slot3"));
            Assert.IsNull(restored.Arg("slot0"));
            Assert.IsTrue(Exists("prep.training.open.3"));
            CollectionAssert.AreEqual(saved, _ctx.State.Pve.LastLineup);
            Assert.IsFalse(_ctx.State.Pve.FirstWins.Contains("PVE_004"));
            Assert.AreEqual(2, _root.StackDepth);
            // System Back uses the same return route and cannot lose the draft.
            UxId.Find(_root.transform, "prep.training.open.3").GetComponent<UiButton>().SimulateClick();
            yield return null;
            _root.Back();
            yield return null;
            Assert.AreEqual("pve_prep", _root.Stack[_root.StackDepth - 1].ScreenId);
            Assert.AreEqual("DRG_A6", _root.Stack[_root.StackDepth - 1].Arg("slot3"));
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Pve_map_prep_fight_and_result()
        {
            _root.Open("pve");
            yield return null;
            Assert.IsTrue(Exists("pve.map"));
            Assert.IsTrue(Exists("pve.node.PVE_020"));
            Assert.IsTrue(Exists("pve.card.suggest"));
            UxId.Find(_root.transform, "pve.prepare").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.AreEqual("pve_prep", _root.Stack[_root.StackDepth - 1].ScreenId);
            Assert.IsTrue(Exists("prep.slot.0"));
            var fight = UxId.Find(_root.transform, "prep.fight").GetComponent<UiButton>();
            Assert.IsTrue(fight.Interactable, "mặc định điền đội lần trước");
            fight.SimulateClick();
            Assert.IsFalse(_ctx.State.Pve.FirstWins.Contains("PVE_004"), "chưa có biên nhận thì chưa thắng");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual("battle_replay", _root.Stack[_root.StackDepth - 1].ScreenId, "S42: biên nhận về thì phát lại trận");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(Exists("replay.timer"));
            Assert.IsTrue(Exists("replay.card[1]"));
            UxId.Find(_root.transform, "replay.skip").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("pve_result"), "Bỏ qua: 1 chạm tới kết quả");
            Assert.IsTrue(Exists("result.replay"));
            Assert.IsTrue(Exists("result.report"));
            Assert.IsTrue(Exists("result.report.row.0"));
            UxId.Find(_root.transform, "result.next").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsFalse(Exists("pve_result"));
            Assert.AreEqual("PVE_005", _root.Stack[_root.StackDepth - 1].Arg("stage"));
            Assert.LessOrEqual(_root.StackDepth, 2);
        }

        [UnityTest]
        public IEnumerator Hatch_countdown_updates_without_rebuilding_egg_grid()
        {
            var job = _ctx.State.Jobs.Find(j => j.Kind == JobKind.Incubate);
            job.EndAt = _ctx.Now + 120;
            _root.Open("hatch");
            yield return null;
            var slot = UxId.Find(_root.transform, "hatch.slot.1");
            var egg = UxId.Find(_root.transform, "hatch.egg");
            var time = slot.transform.Find("Time").GetComponent<UnityEngine.UI.Text>();
            string before = time.text;
            ((FixedClock)_ctx.Clock).NowSeconds += 10;
            slot.GetComponentInParent<Dravio.UI.Screens.HatchScreen>().Refresh();
            yield return null;
            Assert.AreSame(slot, UxId.Find(_root.transform, "hatch.slot.1"));
            Assert.AreSame(egg, UxId.Find(_root.transform, "hatch.egg"));
            Assert.AreNotEqual(before, time.text);
            Assert.IsFalse(Exists("hatch.claim"));
        }

        [UnityTest]
        public IEnumerator Hatch_claims_dragon_then_starts_egg()
        {
            _root.Open("hatch");
            yield return null;
            Assert.IsTrue(Exists("hatch.caps"));
            Assert.IsTrue(Exists("hatch.slot.1"));
            int dragons = _ctx.State.Dragons.Count;
            UxId.Find(_root.transform, "hatch.claim").GetComponent<UiButton>().SimulateClick();
            Assert.AreEqual(dragons, _ctx.State.Dragons.Count, "chưa có biên nhận thì chưa có rồng");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(dragons + 1, _ctx.State.Dragons.Count);
            Assert.IsTrue(Exists("hatch_reveal"));
            Assert.IsTrue(Exists("reveal.new_codex"));
            Assert.IsTrue(Exists("reveal.portrait"), "ảnh chỉ dựng từ rồng đã nhận");
            UxId.Find(_root.transform, "reveal.home").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.AreEqual(0, _root.StackDepth, "Về đảo đóng mọi màn");

            _root.Open("hatch");
            yield return null;
            var start = UxId.Find(_root.transform, "hatch.start").GetComponent<UiButton>();
            Assert.IsTrue(start.Interactable);
            int eggs = _ctx.State.StoredEggs;
            start.SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(eggs - 1, _ctx.State.StoredEggs);
            Assert.IsFalse(UxId.Find(_root.transform, "hatch.start").GetComponent<UiButton>().Interactable, "ô ấp duy nhất đã có trứng");
        }

        [UnityTest]
        public IEnumerator Breed_balance_changes_update_cost_without_rebuilding_parents()
        {
            _ctx.State.Dragon("DRG_A4").Health = 90;
            _ctx.State.Dragon("DRG_A4").Satiety = 80;
            _ctx.State.Dragon("DRG_A6").Satiety = 80;
            _ctx.State.Dragon("DRG_A6").Energy = 60;
            _root.Open("breed?a=DRG_A4&b=DRG_A6");
            yield return null;
            var parent = UxId.Find(_root.transform, "breed.parent_a");
            var forecast = UxId.Find(_root.transform, "breed.forecast");
            UnityEngine.UI.Text cost = null;
            foreach (var t in forecast.GetComponentsInChildren<UnityEngine.UI.Text>())
                if (t.transform.parent.name == "Cost_gold") cost = t;
            Assert.IsNotNull(cost);
            string before = cost.text;
            _ctx.State.Balances["gold"] += 1000;
            parent.GetComponentInParent<Dravio.UI.Screens.BreedScreen>().Refresh();
            yield return null;
            Assert.AreSame(parent, UxId.Find(_root.transform, "breed.parent_a"));
            Assert.IsTrue(cost != null);
            Assert.AreNotEqual(before, cost.text);
        }

        [UnityTest]
        public IEnumerator Breed_confirms_cost_and_starts_job()
        {
            var a4 = _ctx.State.Dragon("DRG_A4");
            a4.Health = 90;
            a4.Satiety = 80;
            var a6 = _ctx.State.Dragon("DRG_A6");
            a6.Satiety = 80;
            a6.Energy = 60;
            _root.Open("breed?a=DRG_A4&b=DRG_A6");
            yield return null;
            Assert.IsTrue(Exists("breed.parent_a"));
            Assert.IsTrue(Exists("breed.disclaimer"));
            var start = UxId.Find(_root.transform, "breed.confirm").GetComponent<UiButton>();
            Assert.IsTrue(start.Interactable);
            start.SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("breed_confirm"), "có hộp xác nhận giá");
            long gold = _ctx.State.Balance("gold");
            UxId.Find(_root.transform, "breed_confirm.primary").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.Less(_ctx.State.Balance("gold"), gold);
            Assert.IsTrue(_ctx.State.Jobs.Exists(j => j.Kind == Dravio.Domain.State.JobKind.Breed));
        }

        [UnityTest]
        public IEnumerator Skills_upgrade_spends_books_after_receipt()
        {
            _root.Open("skills?id=DRG_A1");
            yield return null;
            Assert.IsTrue(Exists("skills.slot.1"));
            Assert.IsTrue(Exists("skills.detail.title"));
            Assert.IsTrue(Exists("skills.learn_slot"));
            var up = UxId.Find(_root.transform, "skills.upgrade").GetComponent<UiButton>();
            Assert.IsTrue(up.Interactable);
            up.SimulateClick();
            Assert.AreEqual(2, _ctx.State.Dragon("DRG_A1").Skills[0].Level, "chưa có biên nhận thì chưa lên cấp");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(3, _ctx.State.Dragon("DRG_A1").Skills[0].Level);
            Assert.AreEqual(1, _ctx.State.Inventory["ITM_001"]);
        }

        [UnityTest]
        public IEnumerator Codex_shows_progress_and_filters()
        {
            _root.Open("codex");
            yield return null;
            Assert.IsTrue(Exists("codex.progress"));
            Assert.IsTrue(Exists("codex.cell.unknown"));
            Assert.IsTrue(Exists("codex.detail.title"));
            UxId.Find(_root.transform, "codex.filter.family").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("codex.family_header"));
        }
    
        [UnityTest]
        public IEnumerator Gear_unequip_after_receipt()
        {
            _root.Open("gear?id=DRG_A4");
            yield return null;
            Assert.IsTrue(Exists("gear.slot.attack"));
            Assert.IsTrue(Exists("gear.list.card"));
            Assert.IsTrue(Exists("gear.compare.delta"));
            var primary = UxId.Find(_root.transform, "gear.unequip").GetComponent<UiButton>();
            primary.SimulateClick();
            Assert.AreEqual("DRG_A4", _ctx.State.GearById("G_2").DragonId, "chưa có biên nhận thì chưa tháo");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsNull(_ctx.State.GearById("G_2").DragonId);
        }

        [UnityTest]
        public IEnumerator Craft_confirm_spends_after_receipt()
        {
            _root.Open("craft?recipe=REC_002");
            yield return null;
            Assert.IsTrue(Exists("craft.row"));
            Assert.IsTrue(Exists("craft.output.sub"));
            UxId.Find(_root.transform, "craft.confirm").GetComponent<UiButton>().SimulateClick();
            yield return null;
            int gear = _ctx.State.Gear.Count;
            UxId.Find(_root.transform, "craft_confirm.primary").GetComponent<UiButton>().SimulateClick();
            Assert.AreEqual(gear, _ctx.State.Gear.Count, "chưa có biên nhận thì chưa có món mới");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(gear + 1, _ctx.State.Gear.Count);
        }

        [UnityTest]
        public IEnumerator Story_claim_and_skip_bubble()
        {
            _root.Open("quest");
            yield return null;
            UxId.Find(_root.transform, "quest.tab.story").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("story.chapter.done") || Exists("story.chapter.card"));
            Assert.IsTrue(Exists("story.row.locked"));
            var bubble = UxId.Find(_root.transform, "story.bubble");
            Assert.IsTrue(bubble.gameObject.activeInHierarchy);
            for (int i = 0; i < 5 && bubble.gameObject.activeInHierarchy; i++) bubble.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsFalse(bubble.gameObject.activeInHierarchy, "thoại bỏ qua được bằng chạm");
            UxId.Find(_root.transform, "story.row.claim").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsTrue(_ctx.State.Quests.Claimed.ContainsKey("STQ_004"));
        }

        [UnityTest]
        public IEnumerator Story_last_quest_of_chapter_speaks_before_moving_on()
        {
            _ctx.State.Quests.Claimed["STQ_004"] = _ctx.Now;
            _ctx.State.Quests.Lifetime["hatch_eggs"] = 2;
            _root.Open("story");
            yield return null;
            UxId.Find(_root.transform, "story.row.claim").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsTrue(_ctx.State.Quests.Claimed.ContainsKey("STQ_005"));
            var bubble = UxId.Find(_root.transform, "story.bubble");
            var chapter = UxId.Find(_root.transform, "story.chapter").GetComponent<UnityEngine.UI.Text>();
            string first = chapter.text;
            string last = "";
            for (int i = 0; i < 8 && chapter.text == first; i++)
            {
                last = bubble.GetComponentInChildren<UnityEngine.UI.Text>().text;
                bubble.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            }
            StringAssert.StartsWith("Rồng Mộc: ", last);
            Assert.AreNotEqual(first, chapter.text, "đọc hết thoại mới sang chương kế");
        }

        [UnityTest]
        public IEnumerator Leader_profile_tabs_and_public_view()
        {
            _root.Open("leader_profile");
            yield return null;
            Assert.IsTrue(Exists("leader.xp"));
            Assert.IsTrue(Exists("leader.uid"));
            UxId.Find(_root.transform, "leader.view_public").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsFalse(Exists("leader.uid"), "xem như người khác: không lộ mã và số liệu");
            UxId.Find(_root.transform, "leader.tab.titles").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("leader.title.owned"));
            Assert.IsTrue(Exists("leader.title.ready"));
        }

        [UnityTest]
        public IEnumerator Account_link_with_provider_after_receipt()
        {
            _root.Open("account_view");
            yield return null;
            Assert.IsTrue(Exists("acc.status"));
            UxId.Find(_root.transform, "acc.link").GetComponent<UiButton>().SimulateClick();
            yield return null;
            UxId.Find(_root.transform, "link.provider.google").GetComponent<UiButton>().SimulateClick();
            Assert.IsNull(_ctx.State.Account.LinkedProvider, "chưa có biên nhận thì chưa liên kết");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual("google", _ctx.State.Account.LinkedProvider);
            Assert.IsFalse(Exists("acc.link"));
        }

        [UnityTest]
        public IEnumerator Profile_genes_tab_opens_pedigree()
        {
            _root.Open("dragon_profile?id=DRG_A5&tab=genes");
            yield return null;
            Assert.IsTrue(Exists("dprof.gen.known"));
            Assert.IsTrue(Exists("dprof.gen.unknown"), "gen chưa biết hiện \"?\"");
            Assert.IsTrue(Exists("dprof.el.stats"));
            Assert.IsFalse(Exists("dprof.tab.evo"), "hồ sơ phát hành tắt tiến hóa");
            UxId.Find(_root.transform, "dprof.gen.tree").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("gtree.node.released"));
            UxId.Find(_root.transform, "gtree.expand").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsFalse(Exists("gtree.expand"), "đã tải hết đời trước");
        }

        [UnityTest]
        public IEnumerator Boot_keeps_retry_visible_after_long_offline_and_relabels()
        {
            _ctx.State.Online = false;
            _ctx.State.NotifyChanged();
            int completed = 0;
            _root.ShowBoot(() => completed++);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsTrue(_root.Booting);
            Assert.IsTrue(Exists("boot.retry"));
            Assert.AreEqual(0, completed);
            _root.Back();
            Assert.IsNull(_root.CurrentDialog);

            // Tiến đồng hồ server qua ngưỡng S11 mà không phải chờ 30 giây thật.
            ((FixedClock)_ctx.Clock).NowSeconds += 31;
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsNull(_root.SystemShown, "S01 giữ lỗi mạng trên màn boot, không phủ S11");
            Assert.IsTrue(Exists("boot.retry"));

            Loc.SetLang(Lang.En);
            yield return null;
            var retry = UxId.Find(_root.transform, "boot.retry").GetComponent<UiButton>();
            Assert.AreEqual(Loc.Get("ui.btn.retry"), retry.Label.text);
            retry.SimulateClick();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsTrue(_root.Booting, "thử lại khi vẫn mất mạng không được vào đảo");
            Assert.IsTrue(Exists("boot.retry"));
            Assert.AreEqual(0, completed);

            _ctx.State.Online = true;
            _ctx.State.NotifyChanged();
            retry.SimulateClick();
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.IsFalse(_root.Booting);
            Assert.AreEqual(1, completed);
            Assert.IsNull(_root.SystemShown);
        }

        sealed class P1RejectingTransport : ITutorialCommandTransport
        {
            public int Calls;
            public System.Threading.Tasks.Task<Dravio.Core.Network.LocalTransportFrame> Operate(Dravio.Core.Network.LocalOperation operation)
            { Calls++; throw new System.InvalidOperationException("Unexpected operation"); }
            public System.Threading.Tasks.Task<Dravio.Core.Network.LocalTransportFrame> Submit(string endpoint)
            { Calls++; throw new System.InvalidOperationException("Unexpected submit"); }
            public void Dispose() { }
        }

        [UnityTest]
        public IEnumerator Missing_wire_actions_remain_blocked_in_authoritative_bus()
        {
            var transport = new P1RejectingTransport();
            var host = new GameObject("P1RejectingBus");
            try
            {
                var ctx = new GameContext { GameState = new Dravio.Core.Network.GameState() };
                var bus = host.AddComponent<CommandBus>();
                bus.Init(ctx, transport);
                var routes = Dravio.Core.Network.P1ActionRouter.All.Where(r =>
                    r.Feature == "P1" && r.Operation != "local" && !r.HasWireContract).ToArray();
                Assert.IsNotEmpty(routes);
                foreach (var route in routes)
                {
                    var block = bus.P1Block(route.Id);
                    Assert.AreEqual(Dravio.Core.Network.P1ActionBlock.MissingWireContract, block, route.Id);
                    Assert.IsNotEmpty(Dravio.Core.Network.P1ActionRouter.Reason(block), route.Id);
                    Assert.IsFalse(bus.SendP1(route.Id, null), route.Id);
                    Assert.IsFalse(bus.Send(route.Endpoint, null, route.Id), route.Id);
                }
                Assert.AreEqual(0, transport.Calls);
                Assert.IsFalse(bus.LocalBusy);
                Assert.IsNull(ctx.State, "No demo state in authoritative mode");
            }
            finally { Object.Destroy(host); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator System_overlay_blocks_back_and_retries()
        {
            _root.Open("system?kind=maintenance&end=1800000000");
            yield return null;
            Assert.AreEqual(Dravio.Domain.Presenters.SystemKind.Maintenance, _root.SystemShown);
            Assert.IsTrue(Exists("sys.title"));
            _root.Back();
            Assert.IsNull(_root.CurrentDialog, "L5: Back không làm gì, không hỏi thoát");
            Assert.IsNotNull(_root.SystemShown);
            UxId.Find(_root.transform, "sys.primary").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsNull(_root.SystemShown);

            _ctx.State.Online = false;
            _root.ShowSystem(Dravio.Domain.Presenters.SystemKind.OfflineFull);
            _ctx.State.Online = true;
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsNull(_root.SystemShown, "mạng về thì màn mất kết nối tự đóng");
        }

        [UnityTest]
        public IEnumerator Welcome_back_after_5h_harvests_all()
        {
            Assert.IsTrue(_root.ShowWelcomeBack(_ctx.Now - 5 * 3600));
            yield return null;
            Assert.AreEqual("welcome_back", _root.CurrentDialog.Id);
            Assert.IsTrue(Exists("wb.line[1]"));
            UxId.Find(_root.transform, "welcome_back.primary").GetComponent<UiButton>().SimulateClick();
            Assert.IsNull(_root.CurrentDialog);
            Assert.IsTrue(_ctx.State.Pending.Contains("harvest_all"));
            Assert.IsFalse(_root.ShowWelcomeBack(_ctx.Now - 3600), "vắng 1 giờ không hiện");
        }

        [UnityTest]
        public IEnumerator Back_on_island_asks_exit_with_stay_primary()
        {
            _root.Back();
            yield return null;
            Assert.AreEqual("exit_confirm", _root.CurrentDialog.Id);
            var stay = UxId.Find(_root.transform, "exit_confirm.primary").GetComponent<UiButton>();
            Assert.AreEqual(Loc.Get("ui.btn.stay"), stay.Label.text);
            stay.SimulateClick();
            Assert.IsNull(_root.CurrentDialog);
        }

        [UnityTest, Category("Gameplay")]
        public IEnumerator Leader_create_requires_model_and_name()
        {
            _ctx.State.Account.LeaderName = null;
            _ctx.State.Account.LeaderModel = null;
            _root.Open("leader_create");
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            TestContext.WriteLine($"leader_create actual viewport={Screen.width}x{Screen.height}; " +
                $"textScale={Dravio.UI.Theme.DisplaySettings.TextScale}; uiScale={Dravio.UI.Theme.DisplaySettings.UiScale}");
            var fallback = _root.GetComponentInChildren<UiDisplayCamera>(true).GetComponent<Camera>();
            Assert.IsTrue(fallback.isActiveAndEnabled && fallback.targetTexture == null && fallback.targetDisplay == 0,
                "the mandatory leader screen must have real Game display output");
            Assert.IsFalse(_root.World.Camera.Cam.enabled, "the full screen still suspends the island camera");
            Assert.IsFalse(Exists("leader_create.top.back"), "bước bắt buộc: không có ‹");
            Assert.IsFalse(Exists("leader_create.top.close"), "bước bắt buộc: không có ×");
            _root.Back();
            Assert.AreEqual(1, _root.StackDepth, "Back không rời màn");
            var confirm = UxId.Find(_root.transform, "leader.confirm").GetComponent<UiButton>();
            var model = UxId.Find(_root.transform, "leader.model_b").GetComponent<UiButton>();
            var field = UxId.Find(_root.transform, "leader.name").GetComponent<UnityEngine.UI.InputField>();
            var error = UxId.Find(_root.transform, "leader.name.error").GetComponent<UnityEngine.UI.Text>();
            var scroll = field.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            Assert.IsNotNull(scroll);

            void AssertOnDisplay(RectTransform rect)
            {
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var point = RectTransformUtility.WorldToScreenPoint(null, corner);
                    Assert.GreaterOrEqual(point.x, -0.5f, rect.name + " must be inside the actual display");
                    Assert.LessOrEqual(point.x, Screen.width + 0.5f, rect.name + " must be inside the actual display");
                    Assert.GreaterOrEqual(point.y, -0.5f, rect.name + " must be inside the actual display");
                    Assert.LessOrEqual(point.y, Screen.height + 0.5f, rect.name + " must be inside the actual display");
                }
            }

            void AssertInViewport(RectTransform rect)
            {
                AssertOnDisplay(rect);
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var point = scroll.viewport.InverseTransformPoint(corner);
                    Assert.GreaterOrEqual(point.x, scroll.viewport.rect.xMin - 0.5f, rect.name + " clipped at left");
                    Assert.LessOrEqual(point.x, scroll.viewport.rect.xMax + 0.5f, rect.name + " clipped at right");
                    Assert.GreaterOrEqual(point.y, scroll.viewport.rect.yMin - 0.5f, rect.name + " clipped below viewport");
                    Assert.LessOrEqual(point.y, scroll.viewport.rect.yMax + 0.5f, rect.name + " clipped above viewport");
                }
            }

            Assert.IsFalse(confirm.Interactable);
            Assert.IsTrue(new Rect(0, 0, Screen.width, Screen.height).Contains(ControlCenter(model)));
            RaycastClick(ControlCenter(model), model.gameObject);
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsFalse(confirm.Interactable, "selecting a model alone cannot submit an empty name");
            var inputRect = (RectTransform)field.transform;
            Assert.GreaterOrEqual(inputRect.rect.width, Dravio.UI.Theme.Tokens.TouchMin);
            Assert.GreaterOrEqual(inputRect.rect.height, Dravio.UI.Theme.Tokens.TouchMin);
            // No test scrolling: selecting a model must make the next step
            // reachable, including the narrow layout that places it below art.
            AssertInViewport(inputRect);
            RaycastClick(ControlCenter(field), field.gameObject);
            yield return null; yield return null;
            Assert.AreSame(field.gameObject, EventSystem.current.currentSelectedGameObject);
            Assert.IsTrue(field.isFocused, "the real pointer path must focus the name input");
            field.text = "An!";
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsFalse(confirm.Interactable, "a forbidden character must show validation before sending");
            Assert.IsTrue(error.text.StartsWith("! "));
            AssertInViewport(error.rectTransform);
            Assert.IsNull(_ctx.State.Account.LeaderName);
            Assert.IsFalse(_ctx.State.Pending.Contains("leader_create"));
            field.text = "Bảo Ngọc";
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual("Bảo Ngọc", field.text);
            Assert.IsEmpty(error.text);
            Assert.IsTrue(confirm.Interactable);
            AssertOnDisplay((RectTransform)confirm.transform);
            RaycastClick(ControlCenter(confirm), confirm.gameObject);
            Assert.IsTrue(_ctx.State.Pending.Contains("leader_create"));
            float receiptDeadline = Time.realtimeSinceStartup + 3f;
            while (_ctx.State.Pending.Contains("leader_create") && Time.realtimeSinceStartup < receiptDeadline)
                yield return null;
            Assert.IsFalse(_ctx.State.Pending.Contains("leader_create"), "the leader receipt must finish within the bounded wait");
            Assert.AreEqual("Bảo Ngọc", _ctx.State.Account.LeaderName);
            Assert.AreEqual("f", _ctx.State.Account.LeaderModel, "the pointer-selected model reaches the accepted receipt");
            Assert.AreEqual(0, _root.StackDepth);
            Assert.IsTrue(_root.World.Camera.Cam.enabled);
        }

        [UnityTest]
        public IEnumerator Tutorial_hole_sends_step_and_advances()
        {
            var a = _ctx.State.Account;
            a.TutorialDone = false;
            foreach (var f in new[] { "region_ok", "intro_seen", "leader_created", "egg_found", "egg_placed", "egg_hatched" }) a.TutorialFlags.Add(f);
            yield return null;
            yield return null;
            Assert.IsTrue(Exists("tut.bubble"), "bước 6 có câu chào");
            var hole = UxId.Find(_root.transform, "tut.hole");
            // Lỗ sáng chỉ mở khi camera đã đưa rồng vào khung.
            float framed = Time.realtimeSinceStartup + 4f;
            while (!hole.gameObject.activeInHierarchy && Time.realtimeSinceStartup < framed) yield return null;
            Assert.IsTrue(hole.gameObject.activeInHierarchy);
            hole.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsTrue(a.TutorialFlags.Contains("dragon_1_id"));
            yield return null;
            Assert.IsTrue(Exists("tut.scrim"), "bước 7: lỗ sáng ở ô nông trại");

            a.TutorialDone = true;
            yield return null;
            Assert.IsFalse(UxId.Find(_root.transform, "tut.hole").gameObject.activeInHierarchy, "xong hướng dẫn thì gỡ phủ");
        }

        [UnityTest]
        public IEnumerator Journey_card_collapses_to_chip()
        {
            _ctx.State.Account.TutorialFlags.Remove("hq3");
            _ctx.State.NotifyChanged();
            yield return null;
            Assert.IsFalse(Exists("journey.card"), "mặc định chỉ hiện chip gọn");
            Assert.IsTrue(Exists("journey.chip"));
            UxId.Find(_root.transform, "journey.chip").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("journey.card"));
            Assert.IsTrue(Exists("journey.go"));
            UxId.Find(_root.transform, "journey.collapse").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsFalse(Exists("journey.card"));
            Assert.IsTrue(Exists("journey.chip"));
            UxId.Find(_root.transform, "journey.chip").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.IsTrue(Exists("journey.card"));
        }

        [UnityTest]
        public IEnumerator Building_cancel_goes_through_irreversible_confirm()
        {
            _root.Open("building?id=B_HQ");
            yield return null;
            Assert.IsFalse(Exists("bld.info.cancel"), "Hủy nằm trong ⋯");
            UxId.Find(_root.transform, "bld.info.more").GetComponent<UiButton>().SimulateClick();
            yield return null;
            UxId.Find(_root.transform, "bld.info.cancel").GetComponent<UiButton>().SimulateClick();
            yield return null;
            Assert.AreEqual("confirm_irreversible", _root.CurrentDialog.Id);
            Assert.IsTrue(Exists("dlg.warning"));
            Assert.IsTrue(Exists("dlg.cost"));
            UxId.Find(_root.transform, "confirm_irreversible.primary").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsNull(_ctx.State.Jobs.Find(j => j.Id == "JOB_1"));
        }

        [UnityTest]
        public IEnumerator Prep_shows_reaction_link_and_hint_for_team_pair()
        {
            var s = _ctx.State;
            s.Dragon("DRG_A4").Health = 90; // Lôi
            for (int i = 0; i < s.Pve.LastLineup.Length; i++) s.Pve.LastLineup[i] = null;
            s.Pve.LastLineup[0] = "DRG_A4";
            s.Pve.LastLineup[1] = "DRG_A3"; // Thủy
            _root.Open("pve_prep?stage=PVE_004");
            yield return null;
            Assert.IsTrue(Exists("prep.reaction.0"), "thẻ gợi ý Điện giật");
            Assert.IsTrue(Exists("prep.reaction_link.0"), "dải nối hai ô");
            Assert.IsFalse(Exists("prep.reaction.1"));
            Assert.IsTrue(Exists("prep.reaction_unsupported"), "máy chủ giả chưa áp phản ứng: phải ghi rõ");
            Assert.AreEqual(Vector3.one, UxId.Find(_root.transform, "prep.reaction_link.0").transform.localScale,
                "đội mở sẵn khi vào màn: không chạy hiệu ứng");
        }

        [UnityTest]
        public IEnumerator Dragon_cards_get_rarity_flair_unless_reduced_motion()
        {
            bool previous = Dravio.UI.Theme.DisplaySettings.ReducedMotion;
            try
            {
                Dravio.UI.Theme.DisplaySettings.ReducedMotion = false;
                _root.Open("dragon_list");
                yield return null;
                RarityFlairView Flair(string id)
                {
                    foreach (var v in _root.GetComponentsInChildren<RarityFlairView>(true))
                        if (v.name == "Card_" + id) return v;
                    return null;
                }
                Assert.IsNotNull(Flair("DRG_A6"), "Huyền thoại: ánh lướt");
                Assert.IsNotNull(Flair("DRG_A4"), "Sử thi: ánh lướt");
                Assert.IsNull(Flair("DRG_A1"), "Phổ thông: chỉ viền");
            }
            finally { Dravio.UI.Theme.DisplaySettings.ReducedMotion = previous; }
        }
}
}

#endif
