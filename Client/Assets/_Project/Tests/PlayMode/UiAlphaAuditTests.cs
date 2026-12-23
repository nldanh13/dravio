#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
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
    /// Tổng kiểm tra trước Alpha cho tám màn: Xây, Túi đồ, Sách rồng, Hồ sơ rồng (4 tab), Ấp trứng, Lai tạo, Hộp thư, Cài đặt.
    /// Kiểm hình học ở khung 16:9 và 20:9; vẻ ngoài vẫn phải xem bằng mắt.
    /// </summary>
    public sealed class UiAlphaAuditTests
    {
        static readonly Vector2 Wide16 = new Vector2(768, 432), Wide20 = new Vector2(960, 432);

        static readonly string[] Links =
        {
            "build_catalog", "bag", "codex",
            "dragon_profile?id=DRG_A2&tab=overview", "dragon_profile?id=DRG_A2&tab=genes",
            "dragon_profile?id=DRG_A2&tab=skills", "dragon_profile?id=DRG_A2&tab=gear",
            "hatch", "breed?a=DRG_A4&b=DRG_A6", "mail?tab=reward", "mail?tab=notice",
            "settings?tab=audio", "settings?tab=display", "settings?tab=access", "settings?tab=notify",
            "settings?tab=lang", "settings?tab=account", "settings?tab=support", "settings?tab=legal",
        };

        /// <summary>Màn mở từ tám màn trên: phả hệ, kỹ năng, trang bị, tài khoản, pháp lý, xóa tài khoản.</summary>
        static readonly string[] ChildLinks =
        {
            "genetics_view?id=DRG_A2", "skills?id=DRG_A1", "gear?id=DRG_A4", "account_view", "legal?doc=privacy", "account_delete",
        };

        GameObject _services, _eventSystem;
        UiRoot _root;
        GameContext _ctx;
        System.Action<string> _previousReason;
        float _textScale;
        bool _pseudo;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _previousReason = UiButton.ShowDisabledReason;
            _textScale = DisplaySettings.TextScale;
            _pseudo = EditorPseudoLocale.Enabled;
            DisplaySettings.TextScale = 1f;
            EditorPseudoLocale.Enabled = false;
            Loc.SetLang(Lang.Vi);
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            _services = new GameObject("Services");
            const long now = 1_800_000_000;
            var state = FakeIsland.Create(now);
            state.Dragon("DRG_A4").Health = 90;
            state.Dragon("DRG_A4").Satiety = 80;
            state.Dragon("DRG_A6").Satiety = 80;
            state.Dragon("DRG_A6").Energy = 60;
            _ctx = new GameContext { State = state, Clock = new FixedClock(now), Rules = P1Rules.Default, Uid = "audit-uid" };
            _ctx.Bus = _services.AddComponent<CommandBus>();
            _ctx.Bus.FakeLatencySeconds = 0.05f;
            _ctx.Bus.Init(_ctx, new FakeServer(state, P1Rules.Default, () => now));
            _ctx.Portraits = _services.AddComponent<PortraitService>();
            _ctx.Portraits.Init(new PngCodec(), System.IO.Path.Combine(Application.temporaryCachePath, "portraits-audit"));
            _root = UiRoot.Create(_ctx);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var root = _root != null ? _root : _ctx?.Root;
            if (root != null) Object.Destroy(root.gameObject);
            if (_ctx != null) _ctx.Root = null;
            UiButton.ShowDisabledReason = _previousReason;
            DisplaySettings.TextScale = _textScale;
            EditorPseudoLocale.Enabled = _pseudo;
            if (_services != null) Object.Destroy(_services);
            if (_eventSystem != null) Object.Destroy(_eventSystem);
            _root = null; _ctx = null; _services = null; _eventSystem = null;
            yield return null;
        }

        RectTransform Frame => (RectTransform)_root.LayerRoot(UiRoot.Layer.Screen);

        /// <summary>Đặt lớp màn vào khung cố định để kiểm được cả hai tỷ lệ, không phụ thuộc cỡ cửa sổ Game.</summary>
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

        IEnumerator Open(string link)
        {
            _root.CloseAllScreens();
            _root.Open(link);
            yield return Settle();
        }

        static IEnumerator Settle()
        {
            // Khung đầu dựng cây; các khung sau để màn tự chia lại theo bề ngang thật.
            for (int i = 0; i < 4; i++) yield return null;
            Canvas.ForceUpdateCanvases();
        }

        Rect Dp(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 a = Frame.InverseTransformPoint(corners[0]), b = Frame.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        /// <summary>Phần nhìn thấy: khung của node cắt theo mọi vùng cuộn chứa nó.</summary>
        Rect Seen(RectTransform target)
        {
            var r = Dp(target);
            foreach (var mask in target.GetComponentsInParent<RectMask2D>())
            {
                if (mask.transform == target) continue;
                var m = Dp((RectTransform)mask.transform);
                r = Rect.MinMaxRect(Mathf.Max(r.xMin, m.xMin), Mathf.Max(r.yMin, m.yMin), Mathf.Min(r.xMax, m.xMax), Mathf.Min(r.yMax, m.yMax));
            }
            return r;
        }

        static bool Overlaps(Rect a, Rect b) =>
            Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 1f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 1f;

        static bool Shown(Component c)
        {
            foreach (var group in c.GetComponentsInParent<CanvasGroup>()) if (group.alpha < 0.01f) return false;
            return true;
        }

        static string Id(Component c)
        {
            var ux = c.GetComponentInParent<UxId>();
            return (ux != null ? ux.Value + "/" : "") + c.name;
        }

        UiButton[] Buttons() => Frame.GetComponentsInChildren<UiButton>(false).Where(Shown).ToArray();
        UxId Find(string id) => UxId.All(_root.transform, false).FirstOrDefault(u => u.Value == id && u.gameObject.activeInHierarchy);

        /// <summary>Nút không đè lên chữ, hình thưởng hay nút khác.</summary>
        void CheckOverlap(string at, List<string> issues)
        {
            var buttons = Buttons();
            var others = Frame.GetComponentsInChildren<Text>(false).Where(t => !string.IsNullOrEmpty(t.text)).Select(t => t.rectTransform)
                .Concat(Frame.GetComponentsInChildren<Image>(false).Where(i => i.name == "Icon" || i.name == "Portrait" || i.name == "RewardBadge")
                    .Select(i => i.rectTransform))
                .Concat(buttons.Select(b => (RectTransform)b.transform)).Where(t => Shown(t)).ToArray();
            foreach (var b in buttons)
            {
                var rect = Seen((RectTransform)b.transform);
                foreach (var other in others)
                    if (!other.IsChildOf(b.transform) && !b.transform.IsChildOf(other) && Overlaps(rect, Seen(other)))
                        issues.Add(at + ": " + Id(b) + " đè lên " + Id(other));
            }
        }

        /// <summary>Nút ngoài vùng cuộn nằm trọn trong khung; nút trong vùng cuộn không tràn ngang.</summary>
        void CheckInside(string at, List<string> issues)
        {
            var frame = Frame.rect;
            foreach (var b in Buttons())
            {
                var rect = Dp((RectTransform)b.transform);
                var scroll = b.GetComponentInParent<ScrollRect>();
                var bounds = scroll != null ? Dp(scroll.viewport) : frame;
                bool ok = scroll != null && scroll.horizontal || rect.xMin >= bounds.xMin - 1f && rect.xMax <= bounds.xMax + 1f;
                if (scroll == null) ok &= rect.yMin >= bounds.yMin - 1f && rect.yMax <= bounds.yMax + 1f;
                if (!ok) issues.Add(at + ": " + Id(b) + " ra ngoài khung " + rect);
            }
        }

        [UnityTest]
        public IEnumerator Buttons_never_cover_labels_or_icons_and_stay_inside_the_frame([Values(false, true)] bool wide,
            [Values(false, true)] bool longText)
        {
            SetFrame(wide ? Wide20 : Wide16);
            EditorPseudoLocale.Enabled = longText;
            var issues = new List<string>();
            foreach (string link in Links.Concat(ChildLinks))
            {
                yield return Open(link);
                CheckOverlap(link, issues);
                CheckInside(link, issues);
            }
            Assert.IsEmpty(issues, string.Join("\n", issues));
        }

        [UnityTest]
        public IEnumerator Bottom_actions_are_pinned_outside_the_scroll_area([Values(false, true)] bool wide, [Values(false, true)] bool longText)
        {
            SetFrame(wide ? Wide20 : Wide16);
            EditorPseudoLocale.Enabled = longText;
            foreach (var (link, id) in new[]
            {
                ("bag", "bag.action"), ("codex", "codex.view_dragons"), ("dragon_profile?id=DRG_A2&tab=overview", "dprof.ov.feed"),
                ("hatch", "hatch.breed"), ("breed?a=DRG_A4&b=DRG_A6", "breed.confirm"), ("mail?tab=reward", "mail.claim"),
                ("skills?id=DRG_A1", "skills.upgrade"), ("gear?id=DRG_A4", "gear.equip"), ("account_delete", "del.primary"),
            })
            {
                yield return Open(link);
                if (id == "codex.view_dragons" && Find(id) == null)
                {
                    // Nút chỉ có khi đang nuôi loài đang xem.
                    yield return Open("codex?species=" + _ctx.State.Dragon("DRG_A2").SpeciesId);
                }
                var node = Find(id) ?? Find(id == "gear.equip" ? "gear.unequip" : id);
                Assert.IsNotNull(node, link + " thiếu " + id);
                Assert.IsNull(node.GetComponentInParent<ScrollRect>(), id + " nằm trong vùng cuộn");
                var rect = Dp((RectTransform)node.transform);
                Assert.GreaterOrEqual(rect.yMin, Frame.rect.yMin + 7f, id + " thiếu đệm dưới");
                var label = node.GetComponent<UiButton>().Label;
                Assert.LessOrEqual(label.preferredHeight, label.rectTransform.rect.height + 1f, id + " cắt chữ");
            }
        }

        [UnityTest]
        public IEnumerator Every_action_has_a_visible_frame_and_no_glossy_blue()
        {
            SetFrame(Wide16);
            var blue = Skin.Sprite("button.secondary");
            var issues = new List<string>();
            foreach (string link in Links.Concat(ChildLinks))
            {
                yield return Open(link);
                foreach (var b in Buttons())
                {
                    string id = b.GetComponent<UxId>().Value;
                    // ‹ và × của thanh trên là quy ước chung của mọi màn.
                    if (id.EndsWith(".top.back") || id.EndsWith(".top.close")) continue;
                    if (b.Background.color.a < 0.45f) issues.Add(link + ": " + id + " không có khung");
                    if (blue != null && b.Background.sprite == blue) issues.Add(link + ": " + id + " dùng nút xanh bóng");
                }
            }
            Assert.IsEmpty(issues, string.Join("\n", issues));
            yield return Open("settings?tab=legal");
            Assert.AreEqual(ButtonKind.Secondary, Find("settings.legal.privacy.open").GetComponent<UiButton>().Kind);
            yield return Open("settings?tab=account");
            Assert.AreEqual(ButtonKind.Secondary, Find("settings.account.delete.open").GetComponent<UiButton>().Kind);
            yield return Open("dragon_profile?id=DRG_A2&tab=genes");
            Assert.AreEqual(ButtonKind.Secondary, Buttons().First(b => b.Label.text == Loc.Get("ui.gene.tree")).Kind, "Xem phả hệ");
        }

        [UnityTest]
        public IEnumerator Vietnamese_screens_show_no_english_words_or_raw_keys()
        {
            SetFrame(Wide16);
            // PvE, HP, XP, FPS, Google, Email và "English" (tên ngôn ngữ) là chữ quen dùng, không tính.
            var english = new Regex(@"\b(Demo|Codex|Claim|Open|Close|Back|Upgrade|Skills?|Gear|Bag|Settings|Mail|Build|Hatch|Breed|Level|Boss|Chip|Loading|Error|Unknown|Default)\b|\bui\.[a-z_]+",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            var issues = new List<string>();
            foreach (string link in Links.Concat(ChildLinks))
            {
                yield return Open(link);
                foreach (var t in Frame.GetComponentsInChildren<Text>(false))
                    if (english.IsMatch(t.text)) issues.Add(link + ": " + Id(t) + " = " + t.text);
            }
            Assert.IsEmpty(issues, string.Join("\n", issues));
        }

        [UnityTest]
        public IEnumerator Text_40_percent_longer_fits_on_every_audited_screen([Values(false, true)] bool wide)
        {
            SetFrame(wide ? Wide20 : Wide16);
            EditorPseudoLocale.Enabled = true;
            var issues = new List<string>();
            foreach (string link in Links.Concat(ChildLinks))
            {
                yield return Open(link);
                foreach (var issue in TextOverflowProbe.Run(Frame)) issues.Add(link + " " + issue);
            }
            Assert.IsEmpty(issues, string.Join("\n", issues));
        }

        [UnityTest]
        public IEnumerator Badges_sit_beside_the_text_and_portrait_they_describe()
        {
            SetFrame(Wide16);
            _ctx.State.MailById("MAIL_1").ReadAt = null;
            yield return Open("mail?tab=notice");
            foreach (var badge in Frame.GetComponentsInChildren<Badge>(false))
            {
                var tab = badge.GetComponentInParent<UiButton>();
                Assert.IsFalse(Overlaps(Dp((RectTransform)badge.transform), Dp(tab.Label.rectTransform)), tab.name + ": huy hiệu đè chữ");
            }
            yield return Open("codex");
            foreach (var text in Frame.GetComponentsInChildren<Text>(false).Where(t => t.name == "Badge"))
                Assert.IsFalse(Overlaps(Dp(text.rectTransform), Dp((RectTransform)text.transform.parent.Find("Shape"))),
                    text.transform.parent.name + ": " + text.text + " đè lên chân dung");
        }
    }
}
#endif
