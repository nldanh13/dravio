#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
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
    /// <summary>Luồng hệ thống P0: Boot → Điều khoản → vào đảo → mất mạng → nối lại, và chữ dài +40% ở 16:9 lẫn 20:9.</summary>
    public sealed class UiSystemFlowTests
    {
        static readonly Vector2[] Sizes = { new Vector2(768, 432), new Vector2(960, 432) };

        GameObject _services, _eventSystem;
        UiRoot _root;
        GameContext _ctx;
        System.Action<string> _previousReason;
        float _textScale;
        bool _pseudo, _consentNeeded, _ageBlocked;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _previousReason = UiButton.ShowDisabledReason;
            _textScale = DisplaySettings.TextScale;
            _pseudo = EditorPseudoLocale.Enabled;
            _consentNeeded = LegalConsentStore.Needed;
            _ageBlocked = LegalConsentStore.AgeBlocked;
            EditorPseudoLocale.Enabled = false;
            DisplaySettings.TextScale = 1f;
            Loc.SetLang(Lang.Vi);
            LegalConsentStore.Forget();
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            _services = new GameObject("Services");
            const long now = 1_800_000_000;
            var state = FakeIsland.Create(now);
            _ctx = new GameContext { State = state, Clock = new FixedClock(now), Rules = P1Rules.Default, Uid = "system-uid" };
            _ctx.Bus = _services.AddComponent<CommandBus>();
            _ctx.Bus.FakeLatencySeconds = 0.05f;
            _ctx.Bus.Init(_ctx, new FakeServer(state, P1Rules.Default, () => now));
            _ctx.Portraits = _services.AddComponent<PortraitService>();
            _ctx.Portraits.Init(new PngCodec(), System.IO.Path.Combine(Application.temporaryCachePath, "portraits-system"));
            _root = UiRoot.Create(_ctx);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            EditorPseudoLocale.Enabled = _pseudo;
            LegalConsentStore.Forget();
            if (!_consentNeeded) LegalConsentStore.Accept();
            LegalConsentStore.AgeBlocked = _ageBlocked;
            var root = _root != null ? _root : _ctx?.Root;
            if (root != null) Object.Destroy(root.gameObject);
            if (_ctx != null) _ctx.Root = null;
            UiButton.ShowDisabledReason = _previousReason;
            DisplaySettings.TextScale = _textScale;
            if (_services != null) Object.Destroy(_services);
            if (_eventSystem != null) Object.Destroy(_eventSystem);
            _root = null; _ctx = null; _services = null; _eventSystem = null;
            yield return null;
        }

        static UxId Find(Transform under, string id) =>
            UxId.All(under, false).FirstOrDefault(u => u.Value == id && u.gameObject.activeInHierarchy);

        static UiButton Button(Transform under, string id)
        {
            var found = Find(under, id);
            Assert.IsNotNull(found, id);
            return found.GetComponent<UiButton>();
        }

        RectTransform Host(Vector2 size)
        {
            var host = Ui.Node("SystemHost", _root.ContentRoot);
            Ui.Place(host, Ui.Center, Vector2.zero, size);
            return host;
        }

        static IEnumerator Settle()
        {
            yield return null; yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
        }

        static Rect In(RectTransform space, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 a = space.InverseTransformPoint(corners[0]), b = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        static void Inside(RectTransform outer, RectTransform inner, string what)
        {
            Rect a = outer.rect, b = In(outer, inner);
            Assert.GreaterOrEqual(b.xMin, a.xMin - 0.5f, what + " tràn trái");
            Assert.LessOrEqual(b.xMax, a.xMax + 0.5f, what + " tràn phải");
            Assert.GreaterOrEqual(b.yMin, a.yMin - 0.5f, what + " tràn đáy");
            Assert.LessOrEqual(b.yMax, a.yMax + 0.5f, what + " tràn đỉnh");
        }

        static readonly Regex Raw = new Regex(@"[A-Z]{2,}_[A-Z]|https?:|wss?:|localhost|Exception|\bui\.[a-z]|\berror\.[A-Z]");

        /// <summary>Không chữ nào bị cắt chiều cao, không lộ mã, khóa hay địa chỉ.</summary>
        static void TextsAreClean(RectTransform host, string what)
        {
            foreach (var text in host.GetComponentsInChildren<Text>(false))
            {
                if (string.IsNullOrEmpty(text.text)) continue;
                Assert.IsFalse(Raw.IsMatch(text.text), what + " lộ chữ kỹ thuật: " + text.text);
                // Khung một ký hiệu (✓, ‹, ☁) canh giữa, không phải đoạn chữ.
                if (text.text.Length < 3) continue;
                Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 1.5f, what + " cắt chữ: " + text.text);
            }
        }

        static void CardFits(RectTransform host, string what)
        {
            var card = host.GetComponentInChildren<SystemCard>();
            Assert.IsNotNull(card, what);
            Inside(host, card.Box, what);
            foreach (var button in new[] { card.Primary, card.Secondary })
            {
                if (!button.gameObject.activeSelf) continue;
                Inside(card.Box, (RectTransform)button.transform, what + "/" + button.Label.text);
                Assert.GreaterOrEqual(((RectTransform)button.transform).rect.height, Tokens.TouchMin - 0.5f, what);
            }
            Assert.AreEqual(1, host.GetComponentsInChildren<UiButton>(false).Count(b => b.Kind == ButtonKind.Primary), what + ": một nút vàng");
            var scrim = host.GetComponentsInChildren<Image>(false).First(i => i.name == "Scrim");
            Assert.AreEqual(0.55f, scrim.color.a, 0.02f, what);
            TextsAreClean(host, what);
        }

        [UnityTest]
        public IEnumerator Boot_then_terms_then_offline_then_reconnected()
        {
            // 1. Khởi động: khung có logo, trạng thái và thanh tải ngay khung đầu.
            var host = Host(Sizes[0]);
            var launch = LaunchScreen.Build(host);
            yield return Settle();
            foreach (var id in new[] { "boot.logo", "boot.status", "boot.progress" }) Assert.IsNotNull(Find(host, id), id);
            Assert.IsNotEmpty(Find(host, "boot.status").GetComponent<Text>().text);

            // 2. Điều khoản: chưa đủ thì khóa, đọc được toàn văn mà không mất ô đã đánh dấu.
            int accepted = 0;
            launch.Legal(() => accepted++);
            yield return Settle();
            Button(host, "sys.primary").SimulateClick();
            Assert.AreEqual(0, accepted);
            Assert.AreEqual(Loc.Get("ui.gate.need_birth"), Find(host, "gate.note").GetComponent<Text>().text);
            Find(host, "gate.birth").GetComponent<InputField>().text = "2000";
            Button(host, "gate.terms").SimulateClick();
            Button(host, "gate.privacy.read").SimulateClick();
            yield return Settle();
            Assert.IsNotNull(Find(host, "launch.reader"));
            launch.Back();
            yield return null;
            Assert.IsNull(Find(host, "launch.reader"));
            Assert.AreEqual("✓", Button(host, "gate.terms").Label.text);
            Button(host, "sys.primary").SimulateClick();
            Assert.AreEqual(0, accepted, "còn thiếu Chính sách quyền riêng tư");
            Button(host, "gate.privacy").SimulateClick();
            Button(host, "sys.primary").SimulateClick();
            Assert.AreEqual(1, accepted);
            Assert.IsFalse(LegalConsentStore.Needed, "lần sau không hỏi lại");

            // 3. Dựng đảo.
            int done = 0;
            _root.ShowBoot(() => done++);
            launch.Close();
            float limit = Time.realtimeSinceStartup + 6f;
            while (_root.Booting && Time.realtimeSinceStartup < limit) yield return null;
            Assert.AreEqual(1, done);

            // 4. Mất mạng: dưới 3 giây chỉ có chấm ở góc.
            _ctx.State.Online = false;
            _ctx.State.NotifyChanged();
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsNull(_root.SystemShown, "dưới 3 giây chưa có popup");
            Assert.IsNotNull(Find(_root.transform, "island.net_cue"));
            Assert.IsNull(Find(_root.transform, "island.banner"));
            limit = Time.realtimeSinceStartup + 5f;
            while (_root.SystemShown == null && Time.realtimeSinceStartup < limit) yield return null;
            Assert.AreEqual(SystemKind.Reconnecting, _root.SystemShown);
            yield return new WaitForSecondsRealtime(0.4f);
            var layer = _root.LayerRoot(UiRoot.Layer.System);
            Assert.AreEqual(Loc.Get("ui.btn.retry"), Button(layer, "sys.primary").Label.text);
            Assert.AreEqual(Loc.Get("ui.btn.close"), Button(layer, "sys.secondary").Label.text);
            Assert.IsNull(Find(layer, "island.net_cue"), "popup hiện thì chấm góc ẩn");

            // 5. Đóng: popup không tự bật lại, dải mảnh giữ trạng thái và chạm vào thì mở lại.
            Button(layer, "sys.secondary").SimulateClick();
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsNull(_root.SystemShown);
            var banner = Find(layer, "island.banner");
            Assert.IsNotNull(banner);
            ExecuteEvents.Execute(banner.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            Assert.IsNotNull(_root.SystemShown);

            // 6. Nối lại: popup tự đóng.
            _ctx.State.Online = true;
            _ctx.State.NotifyChanged();
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsNull(_root.SystemShown);
            Assert.IsNull(Find(layer, "island.net_cue"));
        }

        [UnityTest]
        public IEnumerator Session_conflict_cannot_be_dismissed()
        {
            _root.ShowSystem(SystemKind.SessionInUse);
            yield return null;
            _root.DismissSystem();
            _root.Back();
            Assert.AreEqual(SystemKind.SessionInUse, _root.SystemShown);
            Assert.AreEqual(Loc.Get("ui.btn.quit"), Button(_root.transform, "sys.secondary").Label.text);
        }

        [UnityTest]
        public IEnumerator Terms_fit_one_screen_without_scrolling()
        {
            foreach (var size in Sizes)
            {
                var host = Host(size);
                LaunchScreen.Build(host).Legal(() => { });
                yield return Settle();
                CardFits(host, "điều khoản " + size);
                var scroll = host.GetComponentInChildren<SystemCard>().GetComponentInChildren<ScrollRect>();
                Assert.LessOrEqual(scroll.content.rect.height, ((RectTransform)scroll.transform).rect.height + 1f, "cỡ chữ thường không phải cuộn");
                Object.DestroyImmediate(host.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Every_system_surface_survives_40_percent_longer_text()
        {
            EditorPseudoLocale.Enabled = true;
            foreach (var lang in new[] { Lang.Vi, Lang.En })
            foreach (var size in Sizes)
            {
                Loc.SetLang(lang);
                string at = lang + " " + size.x + " ";

                var host = Host(size);
                var launch = LaunchScreen.Build(host);
                foreach (var retry in new System.Action[] { null, () => { } })
                {
                    launch.Progress(BootStep.Session, retry != null, retry);
                    yield return Settle();
                    foreach (var id in new[] { "boot.logo", "boot.status", "boot.progress", "boot.version" })
                        Inside(host, (RectTransform)Find(host, id).transform, at + id);
                    if (retry != null) Inside(host, (RectTransform)Button(host, "boot.retry").transform, at + "boot.retry");
                    TextsAreClean(host, at + "boot");
                }
                launch.Legal(() => { });
                yield return Settle();
                CardFits(host, at + "điều khoản");
                launch.Invite("ui.launch.invite_invalid", _ => { });
                yield return Settle();
                CardFits(host, at + "mã mời");
                launch.Error("ui.launch.error_title", "ui.error.generic", "ui.btn.retry", () => { });
                yield return Settle();
                CardFits(host, at + "lỗi khởi động");
                Object.DestroyImmediate(host.gameObject);

                foreach (SystemKind kind in System.Enum.GetValues(typeof(SystemKind)))
                {
                    host = Host(size);
                    SystemOverlay.Create(host, _ctx, kind, 1_800_003_600);
                    yield return Settle();
                    CardFits(host, at + kind);
                    Object.DestroyImmediate(host.gameObject);
                }
            }
        }
    }
}
#endif
