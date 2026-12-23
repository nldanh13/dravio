#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Audio;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Dev;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    /// <summary>
    /// Âm thanh, cài đặt âm và các bước hướng dẫn trên đảo mới. Chạy ở Game view 16:9 rồi 20:9: test đo theo khung đang mở.
    /// Âm có hay không vẫn phải nghe bằng tai.
    /// </summary>
    public sealed class UiAudioTutorialTests
    {
        GameObject _services, _eventSystem;
        UiRoot _root;
        GameContext _ctx;
        System.Action<string> _previousReason;
        float _textScale;
        bool _reduced, _pseudo;
        SettingsValues _saved;
        System.Action<SfxCue> _sink;
        System.Action<HapticKind> _haptic;
        FixedClock _clock;
        long _now;
        readonly List<SfxCue> _heard = new List<SfxCue>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _previousReason = UiButton.ShowDisabledReason;
            _textScale = DisplaySettings.TextScale;
            _reduced = DisplaySettings.ReducedMotion;
            _pseudo = EditorPseudoLocale.Enabled;
            _saved = SettingsStore.Current;
            SettingsStore.Set(new SettingsValues { ReduceMotion = false, TextScalePct = 100 });
            _sink = Sfx.Sink;
            _haptic = Haptics.Sink;
            _heard.Clear();
            Sfx.Sink = _heard.Add;
            DisplaySettings.TextScale = 1f;
            DisplaySettings.ReducedMotion = false;
            EditorPseudoLocale.Enabled = false;
            Loc.SetLang(Lang.Vi);
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            _services = new GameObject("Services");
            _now = 1_800_000_000;
            Build(FakeIsland.Create(_now));
            yield return null;
        }

        void Build(IslandState state)
        {
            _clock = new FixedClock(_now);
            _ctx = new GameContext { State = state, Clock = _clock, Rules = P1Rules.Default, Uid = "tut-uid" };
            _ctx.Bus = _services.AddComponent<CommandBus>();
            _ctx.Bus.FakeLatencySeconds = 0.05f;
            _ctx.Bus.Init(_ctx, new FakeServer(state, P1Rules.Default, () => _now));
            _ctx.Portraits = _services.AddComponent<PortraitService>();
            _ctx.Portraits.Init(new PngCodec(), System.IO.Path.Combine(Application.temporaryCachePath, "portraits-tut"));
            _root = UiRoot.Create(_ctx);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var root = _root != null ? _root : _ctx?.Root;
            if (root != null) Object.Destroy(root.gameObject);
            if (_ctx != null) _ctx.Root = null;
            UiButton.ShowDisabledReason = _previousReason;
            Sfx.Sink = _sink;
            Haptics.Sink = _haptic;
            SettingsStore.Set(_saved ?? new SettingsValues());
            DisplaySettings.TextScale = _textScale;
            DisplaySettings.ReducedMotion = _reduced;
            EditorPseudoLocale.Enabled = _pseudo;
            if (_services != null) Object.Destroy(_services);
            if (_eventSystem != null) Object.Destroy(_eventSystem);
            _root = null; _ctx = null; _services = null; _eventSystem = null;
            yield return null;
        }

        /// <summary>Thay đảo mẫu bằng đảo mới chưa qua hướng dẫn.</summary>
        IEnumerator FreshIsland()
        {
            Object.Destroy(_root.gameObject);
            Object.Destroy(_services);
            yield return null;
            _services = new GameObject("Services");
            Build(FakeIsland.CreateNew(_now));
            yield return null;
        }

        static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(done(), what);
        }

        UxId Any(string id) => UxId.All(_root.transform, true).FirstOrDefault(u => u.Value == id);
        bool Shown(string id) => UxId.All(_root.transform, false).Any(u => u.Value == id && u.gameObject.activeInHierarchy);
        UiButton Btn(string id) => Any(id).GetComponent<UiButton>();

        Rect Dp(string id)
        {
            var space = (RectTransform)_root.ContentRoot;
            var corners = new Vector3[4];
            ((RectTransform)Any(id).transform).GetWorldCorners(corners);
            Vector2 a = space.InverseTransformPoint(corners[0]), b = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        bool Has(string ev) => _ctx.State.Account.TutorialFlags.Contains(ev);

        void AssertCoach(string step)
        {
            var screen = ((RectTransform)_root.ContentRoot).rect;
            Assert.IsTrue(screen.Contains(Dp("tut.hole").center), step + ": đích trong khung");
            if (!Shown("tut.bubble")) return;
            var bubble = Dp("tut.bubble");
            Assert.IsFalse(bubble.Overlaps(Dp("tut.hole")), step + ": câu nói che đích");
            Assert.GreaterOrEqual(bubble.yMin, screen.yMin - .5f, step);
            Assert.LessOrEqual(bubble.yMax, screen.yMax + .5f, step);
            Assert.GreaterOrEqual(bubble.xMin, screen.xMin - .5f, step);
            Assert.LessOrEqual(bubble.xMax, screen.xMax + .5f, step);
            var text = Any("tut.bubble").GetComponentInChildren<Text>();
            Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 1f, step + ": chữ tràn khung");
        }

        /// <summary>Chờ camera đứng yên với đích trong khung, kiểm hình học rồi chạm thật vào lỗ sáng.</summary>
        IEnumerator TapStep(string step, string ev)
        {
            yield return Until(() => Shown("tut.hole") && !_root.World.Camera.IsAnimating, 6f, step + ": chưa thấy đích");
            yield return null;
            Canvas.ForceUpdateCanvases();
            AssertCoach(step);
            float gap = Time.realtimeSinceStartup + 1.05f; // Lớp phủ không gửi dồn trong 1 giây.
            while (Time.realtimeSinceStartup < gap) yield return null;
            Any("tut.hole").GetComponent<Button>().onClick.Invoke();
            yield return Until(() => Has(ev), 3f, step + ": chưa có biên nhận " + ev);
        }

        IEnumerator WalkTutorial()
        {
            yield return FreshIsland();
            Assert.IsTrue(Has("region_ok"), "TUT_001 xong ở hồ sơ khu vực");
            Assert.IsFalse(Shown("tut.scrim"), "TUT_002: cảnh cập đảo không phủ");
            yield return Until(() => Shown("tut.skip_intro"), 6f, "nút Bỏ qua sau 3 giây");
            Btn("tut.skip_intro").SimulateClick();
            yield return Until(() => Has("intro_seen"), 3f, "TUT_002");
            yield return Until(() => _root.StackDepth == 1, 3f, "TUT_003 mở màn tạo thủ lĩnh");
            Assert.AreEqual("leader_create", _root.Stack[0].ScreenId);
            Assert.IsFalse(Shown("tut.scrim"));
            Assert.IsTrue(_ctx.Bus.Send(LeaderCreatePresenter.Endpoint, null, "leader_create", null, "template=m&name=Bảo An"));
            yield return Until(() => Has("leader_created"), 3f, "TUT_003");
            _root.CloseAllScreens();
            yield return TapStep("TUT_004", "egg_found");
            yield return TapStep("TUT_005", "egg_placed");
            yield return Until(() => Shown("tut.hole"), 6f, "TUT_006");
            Assert.IsFalse(Any("tut.hole").GetComponent<Button>().interactable, "đang ấp thì chỉ chờ");
            _now += TutorialPresenter.HatchSeconds;
            _clock.NowSeconds = _now;
            yield return Until(() => Has("egg_hatched"), 4f, "TUT_006 tự nhận");
            yield return TapStep("TUT_007", "dragon_1_id");
            yield return TapStep("TUT_008", "farm_1_built");
            yield return TapStep("TUT_009", "first_harvest");
            yield return TapStep("TUT_010", "first_feed");
            float gap = Time.realtimeSinceStartup + 1.1f;
            while (Time.realtimeSinceStartup < gap) yield return null;
            Assert.IsTrue(Shown("tut.bubble"), "TUT_011 có câu kết");
            Any("tut.hole").GetComponent<Button>().onClick.Invoke();
            yield return Until(() => _ctx.State.Account.TutorialDone, 3f, "TUT_011");
            yield return null;
            Assert.IsFalse(Any("tut.hole").gameObject.activeInHierarchy, "trả quyền điều khiển");
        }

        [UnityTest]
        public IEnumerator Tutorial_walks_every_step_with_target_in_view()
        {
            yield return WalkTutorial();
            foreach (var cue in new[] { SfxCue.EggStart, SfxCue.Hatch, SfxCue.BuildDone, SfxCue.Harvest, SfxCue.Feed, SfxCue.LevelUp })
                Assert.AreEqual(1, _heard.Count(c => c == cue), cue + " phát đúng một lần");
        }

        [UnityTest]
        public IEnumerator Tutorial_long_text_grows_the_bubble_and_never_covers_the_target()
        {
            EditorPseudoLocale.Enabled = true;
            yield return WalkTutorial();
        }

        [UnityTest]
        public IEnumerator Tutorial_releases_touch_when_target_is_missing_and_returns_with_it()
        {
            var a = _ctx.State.Account;
            a.TutorialDone = false;
            foreach (var f in new[] { "region_ok", "intro_seen", "leader_created", "egg_found", "egg_placed", "egg_hatched", "dragon_1_id", "farm_1_built" })
                a.TutorialFlags.Add(f);
            Assert.IsNull(_ctx.State.Building(TutorialPresenter.FarmId));
            yield return null; yield return null;
            Assert.IsTrue(Shown("tut.scrim"), "chưa thấy nông trại thì phủ");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("input-watchdog"));
            yield return Until(() => !Shown("tut.scrim"), InputBlockWatchdog.DefaultSeconds + 3f, "quá 8 giây phải nhả cảm ứng");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(Shown("tut.scrim"), "không phủ lại khi đích vẫn thiếu");
        }

        [UnityTest]
        public IEnumerator Tutorial_does_not_cover_an_open_screen()
        {
            var a = _ctx.State.Account;
            a.TutorialDone = false;
            foreach (var f in new[] { "region_ok", "intro_seen", "leader_created", "egg_found", "egg_placed", "egg_hatched" }) a.TutorialFlags.Add(f);
            _root.Open("settings");
            yield return null; yield return null;
            Assert.IsFalse(Shown("tut.scrim"));
            _root.CloseAllScreens();
            yield return null; yield return null;
            Assert.IsTrue(Shown("tut.scrim"));
        }

        [UnityTest]
        public IEnumerator Volume_is_heard_while_dragging_and_saved_on_release()
        {
            _root.Open("settings?tab=audio");
            yield return null; yield return null;
            var drag = Any("settings.audio.sfx.drag").GetComponent<SliderDrag>();
            string disk = PlayerPrefs.GetString("dravio.settings.v1");
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            var corners = new Vector3[4];
            ((RectTransform)drag.transform.parent).GetWorldCorners(corners);
            pointer.position = Vector3.Lerp(corners[0], corners[2], .3f);
            drag.OnPointerDown(pointer);
            Assert.AreEqual(30, SettingsStore.Current.Sfx, "nghe ngay khi đang kéo");
            Assert.AreEqual(disk, PlayerPrefs.GetString("dravio.settings.v1"), "chưa thả tay thì chưa lưu");
            _heard.Clear();
            drag.OnPointerUp(pointer);
            Assert.AreEqual(1, _heard.Count, "một tiếng mẫu ở mức mới");
            SettingsStore.Load();
            Assert.AreEqual(30, SettingsStore.Current.Sfx, "mở lại app vẫn giữ");
        }

        [UnityTest]
        public IEnumerator Closing_settings_mid_drag_restores_the_saved_volume()
        {
            _root.Open("settings?tab=audio");
            yield return null; yield return null;
            var drag = Any("settings.audio.music.drag").GetComponent<SliderDrag>();
            var corners = new Vector3[4];
            ((RectTransform)drag.transform.parent).GetWorldCorners(corners);
            drag.OnPointerDown(new PointerEventData(EventSystem.current) { position = corners[0] });
            Assert.AreEqual(0, SettingsStore.Current.Music);
            _root.CloseAllScreens();
            yield return null;
            Assert.AreEqual(70, SettingsStore.Current.Music);
        }

        [UnityTest]
        public IEnumerator Vibration_row_applies_at_once_and_persists()
        {
            int buzz = 0;
            Haptics.Sink = _ => buzz++;
            _root.Open("settings?tab=audio");
            yield return null;
            Btn("settings.audio.vibration.toggle").SimulateClick();
            Assert.IsFalse(Haptics.Enabled);
            Assert.AreEqual(0, buzz, "tắt thì không rung");
            yield return null;
            Btn("settings.audio.vibration.toggle").SimulateClick();
            Assert.IsTrue(Haptics.Enabled);
            Assert.AreEqual(1, buzz, "bật thì rung thử một nhịp");
            SettingsStore.Load();
            Assert.IsTrue(SettingsStore.Current.Vibration);
        }

        [UnityTest]
        public IEnumerator Director_is_safe_with_empty_slots_and_obeys_mute()
        {
            bool existed = AudioDirector.Instance != null;
            var director = AudioDirector.Ensure();
            try
            {
                Sfx.Sink = null;
                if (existed) Object.DestroyImmediate(director.gameObject);
                director = AudioDirector.Ensure();
                int sources = director.GetComponents<AudioSource>().Length;
                for (int i = 0; i < 40; i++)
                {
                    foreach (SfxCue cue in System.Enum.GetValues(typeof(SfxCue))) Sfx.Play(cue);
                    if (i % 4 == 0) yield return null;
                }
                Assert.AreEqual(sources, director.GetComponents<AudioSource>().Length, "bấm dồn không tạo thêm nguồn phát");
                Assert.LessOrEqual(director.GetComponents<AudioSource>().Count(s => s.isPlaying), AudioDirector.VoiceCount + 2);
                foreach (MusicTrack track in System.Enum.GetValues(typeof(MusicTrack)))
                {
                    AudioDirector.Track = track;
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(0.2f);
                SettingsStore.Set(SettingsPresenter.Apply(SettingsStore.Current, "mute_all"));
                yield return null;
                int played = director.PlayedCount;
                Sfx.Play(SfxCue.Win);
                yield return null; yield return null;
                Assert.AreEqual(played, director.PlayedCount, "tắt hết thì không phát");
            }
            finally
            {
                if (director != null) Object.DestroyImmediate(director.gameObject);
                AudioDirector.Track = MusicTrack.None;
                if (existed)
                {
                    AudioDirector.Ensure(); // Trả lại bộ phát của phiên Editor.
                    _sink = Sfx.Sink;
                }
            }
        }
    }
}
#endif
