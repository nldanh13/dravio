#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.State;
using Dravio.UI.Dev;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed class ResponsiveTextLayoutTests
    {
        static GameObject CanvasRoot()
        {
            var root = new GameObject("ResponsiveLayoutTests", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            return root;
        }

        static float Top(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return corners[1].y;
        }

        static float Bottom(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return corners[0].y;
        }

        static Rect BoundsIn(RectTransform parent, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var minimum = (Vector2)parent.InverseTransformPoint(corners[0]);
            var maximum = minimum;
            foreach (var corner in corners)
            {
                var point = (Vector2)parent.InverseTransformPoint(corner);
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
            }
            return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Leader_create_keeps_name_reachable_across_wide_and_narrow_layouts()
        {
            var previousLanguage = Loc.Current;
            float previousTextScale = DisplaySettings.TextScale;
            float previousUiScale = DisplaySettings.UiScale;
            var canvas = CanvasRoot();
            var routerObject = new GameObject("InactiveLeaderLayoutRouter", typeof(RectTransform));
            var router = routerObject.AddComponent<UiRoot>();
            router.enabled = false;
            GameObject eventObject = null;
            var events = EventSystem.current;
            if (events == null)
            {
                eventObject = new GameObject("LeaderLayoutEvents", typeof(EventSystem));
                events = eventObject.GetComponent<EventSystem>();
            }
            try
            {
                // Logical bounds from the wide screenshot and the earlier
                // 640x480/UI85% run, without changing the Editor's Game view.
                const float wideWidth = 900, wideHeight = 510, narrowWidth = 678, narrowHeight = 508;
                canvas.GetComponent<Canvas>().scaleFactor = Mathf.Min(
                    Screen.width / (wideWidth + 32), Screen.height / (wideHeight + 32));
                DisplaySettings.UiScale = .85f;
                foreach (var language in new[] { Lang.Vi, Lang.En })
                foreach (float scale in new[] { 1f, 2f })
                {
                    Loc.SetLang(language);
                    DisplaySettings.TextScale = scale;
                    var host = Ui.Node("LeaderCreate", canvas.transform);
                    Ui.Place(host, Ui.TopLeft, new Vector2(16, -16), new Vector2(wideWidth, wideHeight));
                    const long now = 1_800_000_000;
                    var state = FakeIsland.Create(now);
                    state.Account.LeaderName = null;
                    var context = new GameContext
                    {
                        State = state, Clock = new FixedClock(now), Rules = P1Rules.Default,
                        Root = router, Uid = "leader-layout"
                    };
                    var view = host.gameObject.AddComponent<LeaderCreateScreen>();
                    view.Init(context, DeepLink.Parse("leader_create"));
                    yield return null; yield return null;
                    Canvas.ForceUpdateCanvases();
                    var scroll = host.GetComponentInChildren<ScrollRect>();
                    var models = (RectTransform)UxId.Find(host, "leader.models").transform;
                    var form = (RectTransform)UxId.Find(host, "leader.name.form").transform;
                    var male = UxId.Find(host, "leader.model_a").GetComponent<UiButton>();
                    var female = UxId.Find(host, "leader.model_b").GetComponent<UiButton>();
                    var input = UxId.Find(host, "leader.name").GetComponent<InputField>();
                    var inputRect = (RectTransform)input.transform;
                    var confirm = UxId.Find(host, "leader.confirm").GetComponent<UiButton>();

                    void Visible(RectTransform target)
                    {
                        var rect = BoundsIn(scroll.viewport, target);
                        var viewport = scroll.viewport.rect;
                        Assert.GreaterOrEqual(rect.xMin, viewport.xMin - .5f, target.name + " left edge");
                        Assert.LessOrEqual(rect.xMax, viewport.xMax + .5f, target.name + " right edge");
                        Assert.GreaterOrEqual(rect.yMin, viewport.yMin - .5f, target.name + " bottom edge");
                        Assert.LessOrEqual(rect.yMax, viewport.yMax + .5f, target.name + " top edge");
                    }

                    PointerEventData Reach(RectTransform target, GameObject expectedHit)
                    {
                        Visible(target);
                        var pointer = new PointerEventData(events)
                        {
                            position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center))
                        };
                        var hits = new List<RaycastResult>();
                        events.RaycastAll(pointer, hits);
                        Assert.IsNotEmpty(hits);
                        Assert.AreSame(expectedHit, hits[0].gameObject, target.name + " must be the topmost real hit");
                        return pointer;
                    }

                    void ChooseFemale()
                    {
                        var pointer = Reach((RectTransform)female.transform, female.Background.gameObject);
                        ExecuteEvents.ExecuteHierarchy(female.Background.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                    }

                    var modelsBounds = BoundsIn(scroll.content, models);
                    var formBounds = BoundsIn(scroll.content, form);
                    Assert.GreaterOrEqual(formBounds.xMin, modelsBounds.xMax + Tokens.Space4 - .5f,
                        "A wide view must expose the name beside the two cards");
                    Visible((RectTransform)male.transform);
                    Visible((RectTransform)female.transform);
                    Visible(form);
                    Reach(inputRect, input.gameObject);
                    Assert.IsEmpty(TextOverflowProbe.Run(host));
                    Assert.IsFalse(confirm.Interactable, "The required template/name validation remains active");
                    events.SetSelectedGameObject(null);
                    ChooseFemale();
                    yield return null;
                    Assert.IsFalse(input.isFocused, "Choosing a model must not open the keyboard or steal focus");
                    input.text = "Bảo Ngọc";
                    yield return null; yield return null;
                    Canvas.ForceUpdateCanvases();
                    Assert.IsTrue(confirm.Interactable);

                    Ui.Place(host, Ui.TopLeft, new Vector2(16, -16), new Vector2(narrowWidth, narrowHeight));
                    yield return null; yield return null;
                    Canvas.ForceUpdateCanvases();
                    view.Refresh();
                    Assert.AreSame(input, UxId.Find(host, "leader.name").GetComponent<InputField>());
                    Assert.AreEqual("Bảo Ngọc", input.text);
                    Assert.IsTrue(confirm.Interactable, "A resize must preserve the chosen template as well as the name");
                    modelsBounds = BoundsIn(scroll.content, models);
                    formBounds = BoundsIn(scroll.content, form);
                    Assert.LessOrEqual(formBounds.yMax, modelsBounds.yMin - Tokens.Space4 + .5f);
                    Reach(inputRect, input.gameObject);
                    Assert.IsEmpty(TextOverflowProbe.Run(host));

                    // The user can still revisit both choices through the real
                    // scroll viewport. Choosing one reveals the field again.
                    scroll.StopMovement();
                    scroll.verticalNormalizedPosition = 1;
                    yield return null; yield return null;
                    Canvas.ForceUpdateCanvases();
                    Visible((RectTransform)male.transform);
                    ChooseFemale();
                    yield return null; yield return null;
                    Canvas.ForceUpdateCanvases();
                    Reach(inputRect, input.gameObject);
                    Assert.IsFalse(input.isFocused);
                    Assert.AreEqual("Bảo Ngọc", input.text);
                    Assert.IsTrue(view.OnBack(), "Leader creation remains a mandatory step");

                    Ui.Place(host, Ui.TopLeft, new Vector2(16, -16), new Vector2(wideWidth, wideHeight));
                    yield return null; yield return null;
                    Canvas.ForceUpdateCanvases();
                    view.Refresh();
                    Visible(form);
                    Visible((RectTransform)female.transform);
                    Assert.AreEqual("Bảo Ngọc", input.text);
                    Assert.IsTrue(confirm.Interactable);
                    Assert.IsEmpty(TextOverflowProbe.Run(host));
                    host.gameObject.SetActive(false);
                    Object.Destroy(host.gameObject);
                    yield return null;
                }
            }
            finally
            {
                DisplaySettings.TextScale = previousTextScale;
                DisplaySettings.UiScale = previousUiScale;
                Loc.SetLang(previousLanguage);
                Object.Destroy(canvas);
                Object.Destroy(routerObject);
                if (eventObject != null) Object.Destroy(eventObject);
            }
            yield return null;
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Dragon_list_tabs_reflow_above_search_and_cards_at_large_text()
        {
            var previousLanguage = Loc.Current;
            float previousTextScale = DisplaySettings.TextScale;
            float previousUiScale = DisplaySettings.UiScale;
            var previousOrder = DragonListScreen.SessionOrder.ToArray();
            // The screen intentionally remembers its tab across instances.
            // Isolate this fixture without adding a product API just for tests.
            var filterField = typeof(DragonListScreen).GetField("_filter",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(filterField);
            var previousFilter = (string)filterField.GetValue(null);
            var canvas = CanvasRoot();
            var routerObject = new GameObject("InactiveDragonListRouter", typeof(RectTransform));
            var router = routerObject.AddComponent<UiRoot>();
            router.enabled = false;
            var portraits = routerObject.AddComponent<PortraitService>();
            string cache = System.IO.Path.Combine(Application.temporaryCachePath,
                "dragon-list-layout-" + System.Guid.NewGuid().ToString("N"));
            portraits.Init(new PngCodec(), cache);
            GameObject eventObject = null;
            var events = EventSystem.current;
            if (events == null)
            {
                eventObject = new GameObject("DragonListLayoutEvents", typeof(EventSystem));
                events = eventObject.GetComponent<EventSystem>();
            }
            try
            {
                Loc.SetLang(Lang.Vi);
                DisplaySettings.TextScale = 2;
                DisplaySettings.UiScale = .85f;
                // Reproduce the uploaded 640x480 / UI 85% content bounds in
                // logical units, independently of the runner's Game view size.
                const float narrowWidth = 640f * 432f / (480f * .85f);
                const float height = 432f / .85f;
                const float wideWidth = 1024;
                float pixelScale = Mathf.Min(Screen.width / (wideWidth + 32), Screen.height / (height + 32));
                canvas.GetComponent<Canvas>().scaleFactor = pixelScale;
                var host = Ui.Node("DragonList", canvas.transform);
                Ui.Place(host, Ui.TopLeft, new Vector2(16, -16), new Vector2(narrowWidth, height));
                const long now = 1_800_000_000;
                var state = FakeIsland.Create(now);
                var context = new GameContext
                {
                    State = state, Clock = new FixedClock(now), Rules = P1Rules.Default,
                    Root = router, Portraits = portraits, Uid = "dragon-list-layout"
                };
                var view = host.gameObject.AddComponent<DragonListScreen>();
                view.Init(context, DeepLink.Parse("dragon_list?tab=preserved"));
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();

                var tabs = (RectTransform)UxId.Find(host, "dlist.tabs").transform;
                var active = UxId.Find(host, "dlist.tab.active").GetComponent<UiButton>();
                var preserved = UxId.Find(host, "dlist.tab.preserved").GetComponent<UiButton>();
                var grid = (RectTransform)host.GetComponentInChildren<ScrollRect>().transform;
                var empty = (RectTransform)UxId.Find(host, "dlist.empty").transform;
                float expandedHeight = tabs.rect.height;
                Assert.AreEqual(32, active.Label.fontSize, "The original 200% font must remain in use");
                Assert.Greater(active.Label.preferredHeight, Tokens.TabHeight,
                    "This fixture must exercise the reported Vietnamese two-line tab");
                Assert.Greater(expandedHeight, Tokens.TabHeight);

                void AssertFlow()
                {
                    foreach (var button in tabs.GetComponentsInChildren<UiButton>())
                    {
                        var rect = (RectTransform)button.transform;
                        Assert.GreaterOrEqual(rect.rect.width, Tokens.TouchMin);
                        Assert.GreaterOrEqual(rect.rect.height, Tokens.TouchMin);
                        Assert.GreaterOrEqual(button.Label.rectTransform.rect.height + 1, button.Label.preferredHeight);
                        Assert.GreaterOrEqual(Bottom(rect) + pixelScale, Bottom(tabs));
                    }
                    Assert.LessOrEqual(Top(grid), Bottom(tabs) - 7 * pixelScale);
                    Assert.LessOrEqual(Top(empty), Bottom(tabs) - 7 * pixelScale);
                    Assert.IsEmpty(TextOverflowProbe.Run(host));
                }

                void Click(UiButton button, bool lowerEdge = false)
                {
                    var rect = (RectTransform)button.transform;
                    var point = lowerEdge ? new Vector3(rect.rect.center.x, rect.rect.yMin + 4, 0) : (Vector3)rect.rect.center;
                    var pointer = new PointerEventData(events)
                    {
                        position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(point))
                    };
                    var hits = new List<RaycastResult>();
                    events.RaycastAll(pointer, hits);
                    Assert.IsNotEmpty(hits);
                    Assert.AreSame(button.Background.gameObject, hits[0].gameObject,
                        "Cards or another row must not cover the tab/search hit target");
                    ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
                }

                AssertFlow();
                CollectionAssert.AreEqual(state.Preserved.Select(d => d.Id).ToArray(), DragonListScreen.SessionOrder);
                // Click the part added below the old 56dp row through the real
                // raycast path, then verify that the actual tab changed data.
                Click(active, lowerEdge: true);
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();
                CollectionAssert.AreEqual(state.Dragons.Select(d => d.Id).ToArray(), DragonListScreen.SessionOrder);
                AssertFlow();
                Click(preserved);
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();
                CollectionAssert.AreEqual(state.Preserved.Select(d => d.Id).ToArray(), DragonListScreen.SessionOrder);

                host.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, wideWidth);
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.Less(tabs.rect.height, expandedHeight - 8, "The row must also shrink when all labels fit on one line");
                AssertFlow();
                host.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, narrowWidth);
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(expandedHeight, tabs.rect.height, 1f);

                Click(UxId.Find(host, "dlist.search").GetComponent<UiButton>());
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();
                var field = UxId.Find(host, "dlist.search.field").GetComponent<InputField>();
                var search = (RectTransform)field.transform.parent;
                Assert.IsTrue(search.gameObject.activeInHierarchy);
                Assert.LessOrEqual(Top(search), Bottom(tabs) - 7 * pixelScale);
                Assert.LessOrEqual(Top(grid), Bottom(search) - 7 * pixelScale);
                Assert.Greater(grid.rect.height, 0, "Opening search must retain a usable scroll viewport");
                AssertFlow();
                field.text = "zzzz";
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.IsTrue(empty.gameObject.activeInHierarchy);
                Assert.LessOrEqual(Top(empty), Bottom(search) - 7 * pixelScale);
                AssertFlow();
                Click(UxId.Find(host, "dlist.search.close").GetComponent<UiButton>());
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.IsFalse(search.gameObject.activeInHierarchy);
                Assert.AreEqual("", field.text);
                CollectionAssert.AreEqual(state.Preserved.Select(d => d.Id).ToArray(), DragonListScreen.SessionOrder);
                AssertFlow();
            }
            finally
            {
                DisplaySettings.TextScale = previousTextScale;
                DisplaySettings.UiScale = previousUiScale;
                Loc.SetLang(previousLanguage);
                filterField.SetValue(null, previousFilter);
                DragonListScreen.SessionOrder.Clear();
                DragonListScreen.SessionOrder.AddRange(previousOrder);
                Object.Destroy(canvas);
                Object.Destroy(routerObject);
                if (eventObject != null) Object.Destroy(eventObject);
            }
            yield return null;
            if (System.IO.Directory.Exists(cache)) System.IO.Directory.Delete(cache, true);
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Touch_probe_requires_the_minimum_on_each_axis()
        {
            var canvas = CanvasRoot();
            try
            {
                var host = Ui.Node("TouchTargets", canvas.transform);
                Ui.Place(host, Ui.TopLeft, Vector2.zero, new Vector2(320, 200));
                var narrow = Ui.Button(host, ButtonKind.Secondary, "", "layout.touch.narrow");
                var shortButton = Ui.Button(host, ButtonKind.Secondary, "", "layout.touch.short");
                var valid = Ui.Button(host, ButtonKind.Secondary, "", "layout.touch.valid");
                // Deliberately bypass Ui.Size and the button constructor's
                // minimum so this tests the probe against actual target bounds.
                Ui.Place((RectTransform)narrow.transform, Ui.TopLeft, Vector2.zero, new Vector2(16, 80));
                Ui.Place((RectTransform)shortButton.transform, Ui.TopLeft, new Vector2(100, 0), new Vector2(80, 16));
                Ui.Place((RectTransform)valid.transform, Ui.TopLeft, new Vector2(220, 0), new Vector2(48, 48));
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(new Vector2(16, 80), ((RectTransform)narrow.transform).rect.size);
                Assert.AreEqual(new Vector2(80, 16), ((RectTransform)shortButton.transform).rect.size);
                var issues = TextOverflowProbe.Run(host);
                CollectionAssert.AreEquivalent(new[] { "layout.touch.narrow", "layout.touch.short" },
                    issues.Select(issue => issue.UxId).ToArray());
                Assert.IsTrue(issues.All(issue => issue.Problem.Contains("vùng chạm")));
            }
            finally { Object.Destroy(canvas); }
            yield return null;
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Text_height_floor_grows_the_row_and_moves_the_next_control()
        {
            float previous = DisplaySettings.TextScale;
            var canvas = CanvasRoot();
            try
            {
                DisplaySettings.TextScale = 2;
                var host = Ui.Node("Column", canvas.transform);
                Ui.Place(host, Ui.TopLeft, Vector2.zero, new Vector2(180, 400));
                Ui.Column(host, 8);
                var text = Ui.Text(host, "Description", "Mô tả nhiệm vụ dài.", Tokens.TypeBody, Color.white, wrap: true);
                Ui.Size(text, null, 16);
                var action = Ui.Button(host, ButtonKind.Secondary, "Nhận tất cả phần thưởng", "layout.confirm");
                Ui.Size(action, 180, 48);
                yield return null;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(host);
                Assert.AreEqual(32, text.fontSize, "text scale must remain effective");
                Assert.Greater(text.rectTransform.rect.height, 16);
                Assert.GreaterOrEqual(text.rectTransform.rect.height + 1, Ui.TextHeight(text, 180));
                Assert.GreaterOrEqual(((RectTransform)action.transform).rect.height + 1, action.preferredHeight);
                Assert.LessOrEqual(Top((RectTransform)action.transform), Bottom(text.rectTransform) - 7);
                Assert.IsEmpty(TextOverflowProbe.Run(host));
            }
            finally { DisplaySettings.TextScale = previous; Object.Destroy(canvas); }
            yield return null;
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Chrome_reflows_actions_below_a_long_title_and_reserves_body_space()
        {
            float previous = DisplaySettings.TextScale;
            var canvas = CanvasRoot();
            var routerObject = new GameObject("InactiveRouter", typeof(RectTransform));
            var router = routerObject.AddComponent<UiRoot>();
            router.enabled = false;
            try
            {
                DisplaySettings.TextScale = 2;
                var host = Ui.Node("Screen", canvas.transform);
                Ui.Place(host, Ui.TopLeft, Vector2.zero, new Vector2(680, 432));
                var chrome = ScreenChrome.Build(host, "layout", router);
                chrome.Title.text = "Phả hệ rồng";
                var center = Ui.Button(chrome.TopRight, ButtonKind.Secondary, "Đưa về giữa", "layout.center");
                var expand = Ui.Button(chrome.TopRight, ButtonKind.Secondary, "Mở thêm một đời", "layout.expand");
                Ui.FitWidth(center, 104); Ui.FitWidth(expand, 160);
                var confirm = Ui.Button(chrome.PrimaryHost, ButtonKind.Primary, "Xác nhận lựa chọn", "layout.confirm");
                Ui.FitWidth(confirm, 176);
                yield return null;
                Canvas.ForceUpdateCanvases();
                chrome.RefreshLayout();
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(2 * Tokens.TypeHeading, chrome.Title.fontSize);
                Assert.Greater(chrome.TopBar.rect.height, Tokens.TopBarHeight);
                Assert.LessOrEqual(Top(chrome.TopRight), Bottom(chrome.Title.rectTransform) - 7);
                Assert.LessOrEqual(Top(chrome.Body), Bottom(chrome.TopBar) - 7);
                Assert.GreaterOrEqual(Bottom(chrome.Body), Top(chrome.PrimaryHost) + 7);
                Assert.Greater(chrome.Body.rect.height, 48, "actions must leave usable scroll content");
                Assert.IsEmpty(TextOverflowProbe.Run(host));
            }
            finally
            {
                DisplaySettings.TextScale = previous;
                Object.Destroy(canvas); Object.Destroy(routerObject);
            }
            yield return null;
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Round_caption_and_badge_keep_the_scaled_text_inside_their_rects()
        {
            float previous = DisplaySettings.TextScale;
            var canvas = CanvasRoot();
            try
            {
                DisplaySettings.TextScale = 2;
                var host = Ui.Node("Controls", canvas.transform);
                Ui.Place(host, Ui.TopLeft, Vector2.zero, new Vector2(240, 240));
                var button = Ui.Button(host, ButtonKind.Round, "Việc cần làm", "island.main.todo", new Vector2(64, 80));
                var rect = (RectTransform)button.transform;
                Ui.Place(rect, Ui.TopLeft, new Vector2(16, -16), new Vector2(112, 80));
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, button.preferredHeight);
                button.RefreshLayout();
                var badge = Ui.Badge(button.transform);
                badge.Set(12, false);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(24, button.Caption.fontSize);
                Assert.Greater(rect.rect.height, 80);
                Assert.GreaterOrEqual(Bottom(button.Caption.rectTransform) + 1, Bottom(rect));
                Assert.GreaterOrEqual(rect.rect.width, 48);
                Assert.GreaterOrEqual(rect.rect.height, 48);
                Assert.IsEmpty(TextOverflowProbe.Run(host));
            }
            finally { DisplaySettings.TextScale = previous; Object.Destroy(canvas); }
            yield return null;
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Wrapping_rows_keep_multiline_controls_inside_and_hit_the_expanded_button()
        {
            float previous = DisplaySettings.TextScale;
            var canvas = CanvasRoot();
            GameObject eventObject = null;
            var events = EventSystem.current;
            if (events == null)
            {
                eventObject = new GameObject("LayoutEventSystem", typeof(EventSystem));
                events = eventObject.GetComponent<EventSystem>();
            }
            try
            {
                DisplaySettings.TextScale = 2;
                var host = Ui.Node("Column", canvas.transform);
                Ui.Place(host, Ui.TopLeft, new Vector2(16, -16), new Vector2(400, 400));
                Ui.Column(host, 8);
                var actions = Ui.Node("WrappingActions", host);
                Ui.WrapRow(actions, 8);
                Ui.Size(actions, null, 48);
                var first = Ui.Button(actions, ButtonKind.Secondary, "Xem tất cả vật phẩm", "layout.first");
                var second = Ui.Button(actions, ButtonKind.Secondary, "Chọn", "layout.second");
                var third = Ui.Button(actions, ButtonKind.Secondary, "Quay lại", "layout.third");
                foreach (var button in new[] { first, second, third }) Ui.Size(button, 180, 48);
                var following = Ui.Button(host, ButtonKind.Secondary, "Tiếp theo", "layout.following");
                Ui.Size(following, 180, 48);
                int clicks = 0;
                first.Clicked += () => clicks++;
                yield return null;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(host);
                Assert.AreEqual(32, first.Label.fontSize);
                var firstRect = (RectTransform)first.transform;
                Assert.Greater(firstRect.rect.height, 48);
                Assert.LessOrEqual(Top((RectTransform)third.transform), Bottom(firstRect) - 7);
                Assert.LessOrEqual(Top((RectTransform)following.transform), Bottom(actions) - 7);
                foreach (var button in new[] { first, second, third })
                {
                    var rect = (RectTransform)button.transform;
                    Assert.GreaterOrEqual(rect.rect.width, 48);
                    Assert.GreaterOrEqual(rect.rect.height, 48);
                    Assert.GreaterOrEqual(Bottom(rect) + 1, Bottom(actions));
                    Assert.LessOrEqual(Top(rect), Top(actions) + 1);
                }
                Assert.IsEmpty(TextOverflowProbe.Run(host));

                // Hit near the expanded lower edge, beyond the original 48dp
                // button height, then use the same event hierarchy as a click.
                var local = new Vector3(firstRect.rect.center.x, firstRect.rect.yMin + 4, 0);
                var pointer = new PointerEventData(events)
                {
                    position = RectTransformUtility.WorldToScreenPoint(null, firstRect.TransformPoint(local))
                };
                var hits = new List<RaycastResult>();
                events.RaycastAll(pointer, hits);
                Assert.IsTrue(hits.Any(hit => hit.gameObject == first.Background.gameObject));
                var target = hits.First(hit => hit.gameObject == first.Background.gameObject).gameObject;
                ExecuteEvents.ExecuteHierarchy(target, pointer, ExecuteEvents.pointerClickHandler);
                Assert.AreEqual(1, clicks);
            }
            finally
            {
                DisplaySettings.TextScale = previous;
                Object.Destroy(canvas);
                if (eventObject != null) Object.Destroy(eventObject);
            }
            yield return null;
        }

        [UnityTest, Category("LQA")]
        public IEnumerator Wrapping_row_remeasures_long_then_short_labels_without_height_ratchet()
        {
            float previous = DisplaySettings.TextScale;
            var canvas = CanvasRoot();
            try
            {
                DisplaySettings.TextScale = 2;
                var host = Ui.Node("Column", canvas.transform);
                Ui.Place(host, Ui.TopLeft, Vector2.zero, new Vector2(260, 400));
                Ui.Column(host, 8);
                var actions = Ui.Node("WrappingActions", host);
                Ui.WrapRow(actions, 8);
                Ui.Size(actions, null, 48);
                var first = Ui.Button(actions, ButtonKind.Secondary, "Nhận", "layout.first");
                var second = Ui.Button(actions, ButtonKind.Secondary, "Hủy", "layout.second");
                Ui.FitWidth(first, 112); Ui.FitWidth(second, 112);
                var following = Ui.Button(host, ButtonKind.Secondary, "Tiếp theo", "layout.following");
                yield return null;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(host);
                float shortHeight = actions.rect.height;
                first.SetLabel("Nhận tất cả phần thưởng của nhiệm vụ");
                Ui.FitWidth(first, 112);
                LayoutRebuilder.ForceRebuildLayoutImmediate(host);
                Assert.Greater(actions.rect.height, shortHeight + 8);
                Assert.LessOrEqual(((RectTransform)first.transform).rect.width, 260.01f);
                Assert.LessOrEqual(Top((RectTransform)following.transform), Bottom(actions) - 7);
                Assert.IsEmpty(TextOverflowProbe.Run(host));

                first.SetLabel("Nhận"); Ui.FitWidth(first, 112);
                LayoutRebuilder.ForceRebuildLayoutImmediate(host);
                Assert.AreEqual(shortHeight, actions.rect.height, 1f);
                Assert.LessOrEqual(Top((RectTransform)following.transform), Bottom(actions) - 7);
                Assert.IsEmpty(TextOverflowProbe.Run(host));
            }
            finally { DisplaySettings.TextScale = previous; Object.Destroy(canvas); }
            yield return null;
        }
    }
}
#endif
