#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.UI.Dev;
using Dravio.UI.Kit;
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
                Assert.AreEqual(52, chrome.Title.fontSize);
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
