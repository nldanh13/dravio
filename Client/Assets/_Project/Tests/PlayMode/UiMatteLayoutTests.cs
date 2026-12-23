#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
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
    /// <summary>Bố cục và chất liệu "lì ấm" của HUD đảo và các màn con P1. Kiểm hình học, không thay việc nhìn bằng mắt.</summary>
    public sealed class UiMatteLayoutTests
    {
        GameObject _services, _eventSystem;
        UiRoot _root;
        GameContext _ctx;
        System.Action<string> _previousReason;
        float _textScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _previousReason = UiButton.ShowDisabledReason;
            _textScale = DisplaySettings.TextScale;
            DisplaySettings.TextScale = 1f;
            Loc.SetLang(Lang.Vi);
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            _services = new GameObject("Services");
            const long now = 1_800_000_000;
            var state = FakeIsland.Create(now);
            _ctx = new GameContext { State = state, Clock = new FixedClock(now), Rules = P1Rules.Default, Uid = "matte-uid" };
            _ctx.Bus = _services.AddComponent<CommandBus>();
            _ctx.Bus.FakeLatencySeconds = 0.05f;
            _ctx.Bus.Init(_ctx, new FakeServer(state, P1Rules.Default, () => now));
            _ctx.Portraits = _services.AddComponent<PortraitService>();
            _ctx.Portraits.Init(new PngCodec(), System.IO.Path.Combine(Application.temporaryCachePath, "portraits-matte"));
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
            if (_services != null) Object.Destroy(_services);
            if (_eventSystem != null) Object.Destroy(_eventSystem);
            _root = null; _ctx = null; _services = null; _eventSystem = null;
            yield return null;
        }

        IEnumerator Open(string link)
        {
            _root.CloseAllScreens();
            _root.Open(link);
            // Khung đầu dựng cây, hai khung sau để các lưới tự chia theo bề ngang thật.
            yield return null; yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
        }

        IEnumerable<UxId> Live(string id) => UxId.All(_root.transform, false).Where(u => u.Value == id && u.gameObject.activeInHierarchy);
        RectTransform Node(string id)
        {
            var found = Live(id).FirstOrDefault();
            Assert.IsNotNull(found, id);
            return (RectTransform)found.transform;
        }

        /// <summary>Khung của node theo đơn vị dp của canvas.</summary>
        Rect Dp(RectTransform target)
        {
            var space = (RectTransform)_root.ContentRoot;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 a = space.InverseTransformPoint(corners[0]), b = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        int Primaries() => _root.LayerRoot(UiRoot.Layer.Screen).GetComponentsInChildren<UiButton>(false)
            .Count(b => b.Kind == ButtonKind.Primary);

        [UnityTest]
        public IEnumerator Child_screens_share_a_52dp_header_and_only_deep_screens_show_back()
        {
            foreach (var id in new[] { "quest", "bag", "codex", "build_catalog", "dragon_list" })
            {
                yield return Open(id);
                Assert.That(((RectTransform)Node(id + ".top.title").parent).rect.height, Is.InRange(51.5f, 56.5f), id);
                Assert.AreEqual(0f, Node(id + ".top.back").GetComponent<CanvasGroup>().alpha, id + ": tầng 1 chỉ có ×");
                Assert.IsFalse(Node(id + ".top.back").GetComponent<CanvasGroup>().blocksRaycasts, id);
                Assert.IsTrue(Node(id + ".top.close").gameObject.activeInHierarchy, id);
            }
            _root.Open("dragon_profile?id=DRG_A2");
            yield return null; yield return null;
            Assert.AreEqual(2, _root.StackDepth);
            Assert.AreEqual(1f, Node("dragon_profile.top.back").GetComponent<CanvasGroup>().alpha, "tầng 2 có ‹");
        }

        [UnityTest]
        public IEnumerator Header_tools_are_matte_and_quest_keeps_one_honey_button()
        {
            foreach (var pair in new[] { ("bag", "bag.search"), ("bag", "bag.sort"), ("codex", "codex.filter.family"),
                ("codex", "codex.filter.element"), ("quest", "quest.progress"), ("dragon_profile?id=DRG_A2", "dprof.mode") })
            {
                yield return Open(pair.Item1);
                var button = Node(pair.Item2).GetComponent<UiButton>();
                Assert.AreEqual(ButtonKind.Secondary, button.Kind, pair.Item2);
                Assert.IsFalse(button.Skinned, pair.Item2 + " không dùng art bóng");
            }
            yield return Open("quest");
            Assert.AreEqual(ButtonKind.Primary, Node("quest.claim_all").GetComponent<UiButton>().Kind);
            Assert.AreEqual(1, Primaries(), "chỉ Nhận tất cả mang màu vàng");
        }

        [UnityTest]
        public IEnumerator Todo_popup_dims_the_island_aligns_its_buttons_and_closes_on_the_scrim()
        {
            _root.Open("todo");
            yield return new WaitForSecondsRealtime(0.3f);
            Canvas.ForceUpdateCanvases();
            var panel = _root.LayerRoot(UiRoot.Layer.Panel);
            var scrim = panel.GetComponentsInChildren<Image>(false).First(i => i.name == "Scrim");
            Assert.That(scrim.color.a, Is.InRange(0.5f, 0.6f));
            var actions = panel.GetComponentsInChildren<UiButton>(false).Where(b => b.GetComponent<UxId>().Value.EndsWith(".action")).ToArray();
            Assert.IsNotEmpty(actions);
            var first = Dp((RectTransform)actions[0].transform);
            foreach (var action in actions)
            {
                var rect = Dp((RectTransform)action.transform);
                Assert.AreEqual(first.xMin, rect.xMin, 0.5f, action.name);
                Assert.AreEqual(first.width, rect.width, 0.5f, action.name);
                if (action.Kind == ButtonKind.Primary) Assert.AreEqual("todo.row.harvest.action", action.GetComponent<UxId>().Value);
            }
            scrim.GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsNull(_root.OpenPanelId);
        }

        [UnityTest]
        public IEnumerator Connected_banner_is_a_thin_strip_at_the_top_and_hides_itself()
        {
            var host = Ui.Node("BannerHost", _root.ContentRoot);
            Ui.Stretch(host);
            var banner = NetworkBanner.Create(host);
            banner.Set(true, true);
            banner.Set(true, false);
            yield return null;
            var rect = (RectTransform)banner.transform;
            Assert.IsTrue(banner.gameObject.activeSelf);
            Assert.That(rect.rect.height, Is.InRange(28f, 32f));
            Assert.Less(rect.rect.width, 240f, "rộng ôm chữ");
            Assert.GreaterOrEqual(rect.anchoredPosition.y, -4f, "neo sát mép trên");
            yield return new WaitForSecondsRealtime(2.3f);
            Assert.IsFalse(banner.gameObject.activeSelf);
            Object.Destroy(host.gameObject);
        }

        [UnityTest]
        public IEnumerator Bag_uses_18_47_35_columns_and_exactly_four_cells_per_row()
        {
            yield return Open("bag");
            var body = (RectTransform)Node("bag.detail").parent;
            Assert.AreEqual(0.65f, Node("bag.detail").anchorMin.x, 0.001f);
            var grid = body.GetComponentsInChildren<GridLayoutGroup>(false).Single();
            float width = ((RectTransform)grid.transform).rect.width;
            Assert.AreEqual(4, Mathf.FloorToInt((width + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));
            Assert.Less(width - (4 * grid.cellSize.x + 3 * grid.spacing.x), 4f, "không còn dải trống bên phải lưới");
        }

        [UnityTest]
        public IEnumerator Codex_cards_share_one_size_and_progress_sits_beside_the_title()
        {
            yield return Open("codex");
            var cards = Live("codex.cell").Concat(Live("codex.cell.unknown")).Select(u => Dp((RectTransform)u.transform)).ToArray();
            Assert.Greater(cards.Length, 4);
            foreach (var card in cards)
            {
                Assert.AreEqual(cards[0].width, card.width, 0.5f);
                Assert.AreEqual(cards[0].height, card.height, 0.5f);
            }
            var title = Dp(Node("codex.top.title"));
            var chip = Dp((RectTransform)Node("codex.progress").parent);
            Assert.That(chip.xMin - title.xMax, Is.InRange(0f, 16f), "chip đứng sát tiêu đề");
            Assert.LessOrEqual(chip.xMax, Dp(Node("codex.filter.family")).xMin + 0.5f);
        }

        [UnityTest]
        public IEnumerator Balanced_lines_never_leave_the_last_syllable_alone()
        {
            var text = Ui.Text(_root.ContentRoot, "Balance", "Rồng Dương Xỉ", Tokens.TypeCaption, Color.black, wrap: true);
            float full = text.preferredWidth;
            Ui.BalanceLines(text, full + 1);
            Assert.AreEqual("Rồng Dương Xỉ", text.text, "đủ chỗ thì giữ một dòng");
            Ui.BalanceLines(text, full - 2);
            Assert.AreEqual("Rồng\nDương Xỉ", text.text);
            Object.Destroy(text.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Build_cards_are_fully_visible_with_their_status_at_the_bottom()
        {
            yield return Open("build_catalog");
            var cards = UxId.All(_root.transform, false).Where(u => u.gameObject.activeInHierarchy &&
                u.Value.StartsWith("catalog.card.BLD_")).Select(u => (RectTransform)u.transform).ToArray();
            Assert.IsNotEmpty(cards);
            var viewport = Dp((RectTransform)cards[0].GetComponentInParent<RectMask2D>().transform);
            foreach (var card in cards)
            {
                var rect = Dp(card);
                Assert.GreaterOrEqual(rect.yMin, viewport.yMin - 0.5f, card.name + " bị cắt đáy");
                Assert.LessOrEqual(rect.yMax, viewport.yMax + 0.5f, card.name);
                Assert.GreaterOrEqual(Dp((RectTransform)card.Find("Foot")).yMin, rect.yMin - 0.5f, card.name + " nút/trạng thái tràn khỏi thẻ");
            }
        }

        [UnityTest]
        public IEnumerator Profile_uses_32_16_52_columns_and_one_line_identity_and_tabs()
        {
            yield return Open("dragon_profile?id=DRG_A2&tab=genes");
            var tabs = Node("dprof.tabs");
            var body = (RectTransform)tabs.parent;
            float width = body.rect.width;
            Assert.AreEqual(0.32f, tabs.anchoredPosition.x / width, 0.01f);
            var right = (RectTransform)body.Find("Right");
            Assert.That(right.rect.width / width, Is.InRange(0.48f, 0.53f));
            var identity = Node("dprof.ov.identity").GetComponent<Text>();
            Assert.LessOrEqual(identity.preferredWidth, identity.rectTransform.rect.width + 0.5f, "danh tính vừa một dòng");
            foreach (var id in new[] { "overview", "genes", "skills", "gear" })
            {
                var label = Node("dprof.tab." + id).GetComponent<UiButton>().Label;
                Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width + 0.5f, id + " vừa một dòng");
            }
            var father = Dp(Node("dprof.gen.parent:0"));
            var mother = Dp(Node("dprof.gen.parent:1"));
            Assert.AreEqual(father.yMax, mother.yMax, 0.5f, "Bố và Mẹ chung một hàng");
            Assert.Less(father.xMax, mother.xMin);
        }

        [UnityTest]
        public IEnumerator Profile_shows_its_tabs_in_simple_mode_without_changing_the_saved_mode()
        {
            string pref = "dprof.mode." + _ctx.Uid;
            string saved = PlayerPrefs.GetString(pref, null);
            PlayerPrefs.DeleteKey(pref);
            try
            {
                yield return Open("dragon_profile?id=DRG_A2");
                foreach (var id in new[] { "overview", "genes", "skills", "gear" })
                {
                    var tab = Dp(Node("dprof.tab." + id));
                    Assert.GreaterOrEqual(tab.width, 47.5f, id);
                    Assert.GreaterOrEqual(tab.height, 47.5f, id);
                }
                Assert.IsEmpty(Live("dprof.ov.combat"), "mặc định vẫn là Đơn giản");
                Node("dprof.tab.overview").GetComponent<UiButton>().SimulateClick();
                yield return null;
                Assert.IsEmpty(Live("dprof.ov.combat"), "chạm Tổng quan không tự bật Chi tiết");

                foreach (var (id, content) in new[] { ("genes", "dprof.gen.parents"), ("skills", "dprof.sk.slots"), ("gear", "dprof.gear.preset") })
                {
                    yield return Open("dragon_profile?id=DRG_A2");
                    Node("dprof.tab." + id).GetComponent<UiButton>().SimulateClick();
                    yield return null;
                    Node(content);
                }
                Assert.IsFalse(PlayerPrefs.HasKey(pref), "xem tab không đổi chế độ đã nhớ");

                yield return Open("dragon_profile?id=DRG_P1");
                Assert.IsEmpty(Live("dprof.tabs"), "rồng bảo tồn chỉ có Tổng quan");
            }
            finally
            {
                if (string.IsNullOrEmpty(saved)) PlayerPrefs.DeleteKey(pref);
                else PlayerPrefs.SetString(pref, saved);
            }
        }

        [UnityTest]
        public IEnumerator Profile_skill_cells_have_icons_and_gear_presets_stay_on_one_row()
        {
            yield return Open("dragon_profile?id=DRG_A2&tab=skills");
            var slots = Node("dprof.sk.slots");
            Assert.AreEqual(5, slots.childCount);
            foreach (Transform slot in slots)
                Assert.IsNotNull(slot.Find("Glyph").GetComponent<Image>().sprite, slot.name);
            yield return Open("dragon_profile?id=DRG_A2&tab=gear");
            var presets = Node("dprof.gear.preset").Cast<Transform>().Select(t => Dp((RectTransform)t)).ToArray();
            Assert.AreEqual(3, presets.Length);
            foreach (var preset in presets) Assert.AreEqual(presets[0].yMax, preset.yMax, 0.5f);
        }

        [UnityTest]
        public IEnumerator Quest_rewards_use_round_badges_without_letters()
        {
            yield return Open("quest");
            var badges = _root.GetComponentsInChildren<RectTransform>(false).Where(t => t.name == "RewardBadge").ToArray();
            Assert.IsNotEmpty(badges, "XP thủ lĩnh là huy hiệu");
            foreach (var badge in badges)
            {
                Assert.IsEmpty(badge.GetComponentsInChildren<Text>(true));
                Assert.IsNotNull(badge.Find("Face/Glyph").GetComponent<Image>().sprite);
                Assert.AreEqual(badge.rect.width, badge.rect.height, 0.5f);
            }
        }

        [UnityTest]
        public IEnumerator Bag_dot_and_side_icons_stay_inside_the_right_column()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            var settings = Dp(Node("island.side.settings"));
            var bag = Dp(Node("island.side.bag"));
            var more = Dp(Node("island.side.more"));
            Assert.AreEqual(settings.center.x, bag.center.x, 0.5f);
            Assert.AreEqual(settings.center.x, more.center.x, 0.5f);
            var dot = Dp((RectTransform)Node("island.side.bag").GetComponentInChildren<Badge>(true).transform);
            Assert.LessOrEqual(dot.xMax, bag.xMax + 0.5f, "chấm đỏ không bị mép phải cắt");
            Assert.LessOrEqual(dot.yMax, bag.yMax + 0.5f);
        }
    }
}
#endif
