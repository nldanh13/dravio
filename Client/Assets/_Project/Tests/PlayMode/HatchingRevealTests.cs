#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Audio;
using Dravio.Core.Media;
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
using Object = UnityEngine.Object;

namespace Dravio.Tests
{
    /// <summary>
    /// Lớp nở trứng: chỉ mở sau biên nhận, chạm để tua, hai nút đáy, chữ dài +40%, 16:9 và 20:9. Nhịp và vẻ ngoài vẫn phải xem
    /// bằng mắt.
    /// </summary>
    public sealed class HatchingRevealTests
    {
        static readonly Vector2 Wide16 = new Vector2(768, 432), Wide20 = new Vector2(960, 432);
        GameObject _services, _eventSystem;
        UiRoot _root;
        GameContext _ctx;
        Action<string> _previousReason;
        Action<SfxCue> _previousSink;
        readonly List<SfxCue> _heard = new List<SfxCue>();
        float _textScale;
        bool _reduced, _pseudo;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _previousReason = UiButton.ShowDisabledReason;
            _previousSink = Sfx.Sink;
            _textScale = DisplaySettings.TextScale;
            _reduced = DisplaySettings.ReducedMotion;
            _pseudo = EditorPseudoLocale.Enabled;
            DisplaySettings.TextScale = 1f;
            DisplaySettings.ReducedMotion = false;
            EditorPseudoLocale.Enabled = false;
            Loc.SetLang(Lang.Vi);
            _heard.Clear();
            Sfx.Sink = _heard.Add;
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            _services = new GameObject("Services");
            const long now = 1_800_000_000;
            var state = FakeIsland.Create(now);
            _ctx = new GameContext { State = state, Clock = new FixedClock(now), Rules = P1Rules.Default, Uid = "hatch-uid" };
            _ctx.Bus = _services.AddComponent<CommandBus>();
            _ctx.Bus.FakeLatencySeconds = 0.05f;
            _ctx.Bus.Init(_ctx, new FakeServer(state, P1Rules.Default, () => now));
            _ctx.Portraits = _services.AddComponent<PortraitService>();
            _ctx.Portraits.Init(new PngCodec(), System.IO.Path.Combine(Application.temporaryCachePath, "portraits-hatch"));
            _root = UiRoot.Create(_ctx);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
            if (_ctx != null) _ctx.Root = null;
            UiButton.ShowDisabledReason = _previousReason;
            Sfx.Sink = _previousSink;
            DisplaySettings.TextScale = _textScale;
            DisplaySettings.ReducedMotion = _reduced;
            EditorPseudoLocale.Enabled = _pseudo;
            if (_services != null) Object.Destroy(_services);
            if (_eventSystem != null) Object.Destroy(_eventSystem);
            _root = null; _ctx = null; _services = null; _eventSystem = null;
            yield return null;
        }

        HatchingReveal View => _root.GetComponentInChildren<HatchingReveal>();
        UxId Find(string id) => UxId.All(_root.transform, false).FirstOrDefault(u => u.Value == id && u.gameObject.activeInHierarchy);

        RectTransform Node(string id)
        {
            var found = Find(id);
            Assert.IsNotNull(found, id);
            return (RectTransform)found.transform;
        }

        /// <summary>Nhận con rồng đang chờ trong tổ mẫu rồi đợi lớp nở mở ra.</summary>
        IEnumerator Claim()
        {
            _root.Open("hatch");
            yield return null; yield return null;
            Node("hatch.claim").GetComponent<UiButton>().SimulateClick();
            Assert.IsNull(View, "chưa có biên nhận thì chưa nở");
            float deadline = Time.realtimeSinceStartup + 5f;
            while (View == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsNotNull(View);
        }

        static IEnumerator Until(Func<bool> done, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(done());
        }

        /// <summary>Chạm thật qua EventSystem để kiểm cả thứ tự lớp, không gọi tắt hàm.</summary>
        static GameObject Tap(Vector2 screen)
        {
            var data = new PointerEventData(EventSystem.current) { position = screen };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Assert.IsNotEmpty(hits);
            return ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler);
        }

        // Canvas overlay: tọa độ thế giới chính là điểm ảnh màn hình.
        static Vector2 Centre(RectTransform rt) => rt.TransformPoint(rt.rect.center);

        void SetFrame(Vector2 size)
        {
            foreach (var layer in new[] { UiRoot.Layer.Screen, UiRoot.Layer.Dialog })
            {
                var rt = (RectTransform)_root.LayerRoot(layer);
                rt.anchorMin = rt.anchorMax = rt.pivot = Ui.Center;
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = size;
            }
        }

        Rect Dp(RectTransform target)
        {
            var frame = _root.LayerRoot(UiRoot.Layer.Dialog);
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 a = frame.InverseTransformPoint(corners[0]), b = frame.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        [UnityTest]
        public IEnumerator Egg_plays_through_to_the_result_and_sounds_each_cue_once()
        {
            yield return Claim();
            Assert.IsFalse(View.Settled);
            Assert.IsNotNull(Find("reveal.egg"));
            Assert.IsNotNull(Find("reveal.skip"));
            Assert.AreEqual(0.65f, Node("reveal.scrim").GetComponent<Image>().color.a, 0.01f);
            CollectionAssert.DoesNotContain(_heard, SfxCue.Hatch, "vỏ chưa vỡ thì chưa kêu");
            var first = View;
            _ctx.State.NotifyChanged();
            Assert.AreSame(first, View, "kho đổi không phát lại từ đầu");
            yield return Until(() => View.Settled, HatchRevealPlan.Settled + 3f);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsNull(Find("reveal.egg"));
            Assert.IsNull(Find("reveal.skip"));
            Assert.AreEqual(1, _heard.Count(c => c == SfxCue.Hatch));
            Assert.AreEqual(1, _heard.Count(c => c == SfxCue.LevelUp));
            Assert.Less(_heard.IndexOf(SfxCue.Hatch), _heard.IndexOf(SfxCue.LevelUp));
            foreach (string id in new[] { "reveal.name", "reveal.active", "reveal.portrait", "reveal.title" }) Assert.IsNotNull(Find(id), id);
            Assert.IsNotNull(Node("reveal.card").GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("Chip_", StringComparison.Ordinal))
                .Find("Glyph").GetComponent<Image>().sprite, "chip nguyên tố có biểu tượng");
        }

        [UnityTest]
        public IEnumerator A_tap_anywhere_skips_to_the_result_and_does_not_press_a_hidden_button()
        {
            yield return Claim();
            yield return null;
            // Chạm đúng chỗ nút sẽ hiện: phải là tua nhanh, không phải bấm nút.
            Tap(Centre(Node("reveal.profile")));
            Assert.IsTrue(View != null && View.Settled);
            Assert.AreEqual("hatch", _root.Stack[_root.StackDepth - 1].ScreenId);
            yield return null; yield return null;
            Assert.IsNull(Find("reveal.skip"));
            foreach (string id in new[] { "reveal.card", "reveal.title" }) Assert.AreEqual(1f, Node(id).GetComponent<CanvasGroup>().alpha, 0.001f, id);
            Assert.AreEqual(1f, Node("reveal.portrait").localScale.x, 0.001f);
            // Ở kết quả, chạm nền không đóng nhầm.
            Assert.IsFalse(View.Skip());
            Node("reveal.scrim").GetComponent<Button>().onClick.Invoke();
            Assert.IsNotNull(View);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(1, _heard.Count(c => c == SfxCue.Hatch));
            Assert.AreEqual(1, _heard.Count(c => c == SfxCue.LevelUp));
        }

        [UnityTest]
        public IEnumerator View_dragon_opens_the_new_dragons_profile_and_home_returns_to_the_island()
        {
            var before = _ctx.State.Dragons.Select(d => d.Id).ToArray();
            yield return Claim();
            string born = _ctx.State.Dragons.Select(d => d.Id).Except(before).Single();
            View.Skip();
            yield return null; yield return null;
            var buttons = _root.LayerRoot(UiRoot.Layer.Dialog).GetComponentsInChildren<UiButton>(false);
            CollectionAssert.AreEqual(new[] { "reveal.home", "reveal.profile" }, buttons.Select(b => b.GetComponent<UxId>().Value));
            CollectionAssert.AreEqual(new[] { ButtonKind.Secondary, ButtonKind.Primary }, buttons.Select(b => b.Kind));
            CollectionAssert.AreEqual(new[] { "Về đảo", "Xem rồng" }, buttons.Select(b => b.Label.text));
            Tap(Centre(Node("reveal.profile")));
            yield return null;
            Assert.IsNull(View);
            var top = _root.Stack[_root.StackDepth - 1];
            Assert.AreEqual("dragon_profile", top.ScreenId);
            Assert.AreEqual(born, top.Arg("id"));

            HatchingReveal.Show(_ctx, new FakeReceipt { Accepted = true, NewDragon = _ctx.State.Dragon(born) });
            yield return null;
            View.Skip();
            yield return null;
            Tap(Centre(Node("reveal.home")));
            yield return null;
            Assert.IsNull(View);
            Assert.AreEqual(0, _root.StackDepth);
        }

        [UnityTest]
        public IEnumerator Back_skips_first_and_closes_second()
        {
            yield return Claim();
            _root.Back();
            Assert.IsTrue(View != null && View.Settled);
            _root.Back();
            yield return null;
            Assert.IsNull(View);
            Assert.AreEqual("hatch", _root.Stack[_root.StackDepth - 1].ScreenId);
        }

        [UnityTest]
        public IEnumerator Reduced_motion_goes_straight_to_a_still_result()
        {
            DisplaySettings.ReducedMotion = true;
            yield return Claim();
            Assert.IsTrue(View.Settled);
            Assert.IsNull(Find("reveal.egg"));
            Assert.IsNull(Find("reveal.skip"));
            Assert.IsEmpty(View.GetComponentsInChildren<RevealBeat>());
            Vector2 at = Node("reveal.portrait").anchoredPosition;
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(at, Node("reveal.portrait").anchoredPosition);
            Assert.AreEqual(Vector3.one, Node("reveal.portrait").localScale);
            Assert.AreEqual(1f, View.transform.Find("Content").GetComponent<CanvasGroup>().alpha, 0.001f);
            Assert.AreEqual(1, _heard.Count(c => c == SfxCue.Hatch));
            Assert.AreEqual(1, _heard.Count(c => c == SfxCue.LevelUp));
        }

        [UnityTest]
        public IEnumerator A_rejected_or_empty_receipt_never_opens_the_moment_and_missing_audio_is_safe()
        {
            HatchingReveal.Show(_ctx, null);
            HatchingReveal.Show(_ctx, new FakeReceipt { Accepted = false, NewDragon = _ctx.State.Dragons[0] });
            HatchingReveal.Show(_ctx, new FakeReceipt { Accepted = true });
            Assert.IsNull(View);
            Sfx.Sink = null;
            HatchingReveal.Show(_ctx, new FakeReceipt { Accepted = true, NewDragon = _ctx.State.Dragons[0] });
            View.Skip();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(View.Settled);
        }

        [UnityTest]
        public IEnumerator Result_fits_one_screen([Values(false, true)] bool wide, [Values(false, true)] bool longText,
            [Values(false, true)] bool preserved)
        {
            SetFrame(wide ? Wide20 : Wide16);
            EditorPseudoLocale.Enabled = longText;
            HatchingReveal.Show(_ctx, new FakeReceipt
                { Accepted = true, NewDragon = _ctx.State.Dragons[0], HatchPreserved = preserved, CodexFirst = true });
            View.Skip();
            for (int i = 0; i < 4; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsNotNull(Find(preserved ? "reveal.preserved" : "reveal.active"));
            Assert.IsNull(Find(preserved ? "reveal.active" : "reveal.preserved"));

            var frame = ((RectTransform)_root.LayerRoot(UiRoot.Layer.Dialog)).rect;
            var ids = new[] { "reveal.title", "reveal.portrait", "reveal.card", "reveal.home", "reveal.profile" };
            var rects = ids.Select(id => Dp(Node(id))).ToArray();
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.GreaterOrEqual(rects[i].xMin, frame.xMin - 0.5f, ids[i]);
                Assert.LessOrEqual(rects[i].xMax, frame.xMax + 0.5f, ids[i]);
                Assert.GreaterOrEqual(rects[i].yMin, frame.yMin - 0.5f, ids[i]);
                Assert.LessOrEqual(rects[i].yMax, frame.yMax + 0.5f, ids[i]);
                for (int j = 0; j < i; j++) Assert.IsFalse(rects[i].Overlaps(rects[j]), ids[i] + " đè " + ids[j]);
            }
            Assert.GreaterOrEqual(rects[1].width, 200f, "chân dung phải nổi bật");
            Assert.IsNull(Node("reveal.profile").GetComponentInParent<ScrollRect>());
            var scroll = Node("reveal.card").GetComponentInChildren<ScrollRect>();
            Assert.LessOrEqual(scroll.content.rect.height, scroll.viewport.rect.height + 1f, "thẻ không phải cuộn");
            var issues = TextOverflowProbe.Run(_root.LayerRoot(UiRoot.Layer.Dialog)).Select(i => i.UxId + ": " + i.Problem).ToArray();
            Assert.IsEmpty(issues, string.Join("\n", issues));
        }
    }
}
#endif
