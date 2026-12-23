#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core;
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
    /// Màn PvE, kết quả trận, ấp trứng, lai tạo và phản hồi "đã tay". Kiểm hình học và điều kiện phát hiệu ứng;
    /// nhịp và cảm giác vẫn phải xem bằng mắt.
    /// </summary>
    public sealed class UiPveHatchFeelTests
    {
        GameObject _services, _eventSystem;
        UiRoot _root;
        GameContext _ctx;
        System.Action<string> _previousReason;
        float _textScale;
        bool _reduced, _pseudo;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _previousReason = UiButton.ShowDisabledReason;
            _textScale = DisplaySettings.TextScale;
            _reduced = DisplaySettings.ReducedMotion;
            _pseudo = EditorPseudoLocale.Enabled;
            DisplaySettings.TextScale = 1f;
            DisplaySettings.ReducedMotion = false;
            EditorPseudoLocale.Enabled = false;
            Loc.SetLang(Lang.Vi);
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            _services = new GameObject("Services");
            const long now = 1_800_000_000;
            var state = FakeIsland.Create(now);
            _ctx = new GameContext { State = state, Clock = new FixedClock(now), Rules = P1Rules.Default, Uid = "feel-uid" };
            _ctx.Bus = _services.AddComponent<CommandBus>();
            _ctx.Bus.FakeLatencySeconds = 0.05f;
            _ctx.Bus.Init(_ctx, new FakeServer(state, P1Rules.Default, () => now));
            _ctx.Portraits = _services.AddComponent<PortraitService>();
            _ctx.Portraits.Init(new PngCodec(), System.IO.Path.Combine(Application.temporaryCachePath, "portraits-feel"));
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
            DisplaySettings.ReducedMotion = _reduced;
            EditorPseudoLocale.Enabled = _pseudo;
            if (_services != null) Object.Destroy(_services);
            if (_eventSystem != null) Object.Destroy(_eventSystem);
            _root = null; _ctx = null; _services = null; _eventSystem = null;
            yield return null;
        }

        IEnumerator Open(string link)
        {
            _root.CloseAllScreens();
            _root.Open(link);
            yield return Settle();
        }

        static IEnumerator Settle()
        {
            yield return null; yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
        }

        UxId Find(string id) => UxId.All(_root.transform, false).FirstOrDefault(u => u.Value == id && u.gameObject.activeInHierarchy);

        RectTransform Node(string id)
        {
            var found = Find(id);
            Assert.IsNotNull(found, id);
            return (RectTransform)found.transform;
        }

        Rect Dp(RectTransform target)
        {
            var space = (RectTransform)_root.ContentRoot;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 a = space.InverseTransformPoint(corners[0]), b = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        void AssertOnScreen(string id)
        {
            var screen = ((RectTransform)_root.ContentRoot).rect;
            var rect = Dp(Node(id));
            Assert.GreaterOrEqual(rect.yMin, screen.yMin - 0.5f, id + " bị cắt đáy");
            Assert.LessOrEqual(rect.yMax, screen.yMax + 0.5f, id);
            Assert.GreaterOrEqual(rect.xMin, screen.xMin - 0.5f, id);
            Assert.LessOrEqual(rect.xMax, screen.xMax + 0.5f, id);
        }

        string[] Primaries(UiRoot.Layer layer) => _root.LayerRoot(layer).GetComponentsInChildren<UiButton>(false)
            .Where(b => b.Kind == ButtonKind.Primary).Select(b => b.GetComponent<UxId>().Value).ToArray();

        static BattleOutcome Outcome(IslandState state, bool win)
        {
            var o = new BattleOutcome { StageId = "PVE_004", Win = win, FirstWin = win, Seconds = 42, Xp = win ? 120 : 0, EnemyHpMax = 900 };
            int tick = 0;
            foreach (var d in state.Dragons.Take(5))
            {
                o.Team.Add(d.Id);
                o.HpMax[d.Id] = 500;
                if (win) o.Progress[d.Id] = (d.Level, d.Level, 120);
                o.Log.Add(new BattleEvent { Tick = ++tick, Actor = d.Id, Target = "enemy", Amount = 100 * tick });
                o.Log.Add(new BattleEvent { Tick = tick, Actor = "enemy", Target = d.Id, Amount = 40 });
            }
            if (win) o.Rewards = new[] { new QuestReward { Type = QuestReward.Kind.Resource, Id = "gold", Qty = 500 },
                new QuestReward { Type = QuestReward.Kind.Item, Id = "ITM_001", Qty = 1 } };
            o.Portraits = DemoReplay.Capture(state, o);
            return o;
        }

        IEnumerator ShowResult(BattleOutcome outcome)
        {
            _ctx.LastBattle = outcome;
            _root.Open("battle_replay");
            yield return null; yield return null;
            Node("replay.skip").GetComponent<UiButton>().SimulateClick();
            yield return Settle();
            Assert.IsNotNull(Find("pve_result"));
        }

        [UnityTest]
        public IEnumerator Each_pve_screen_has_one_honey_button_and_the_map_fits_with_pinned_buttons()
        {
            yield return Open("pve?stage=PVE_004");
            CollectionAssert.AreEqual(new[] { "pve.prepare" }, Primaries(UiRoot.Layer.Screen));
            AssertOnScreen("pve.prepare");
            AssertOnScreen("pve.map");
            yield return Open("pve_prep?stage=PVE_004");
            CollectionAssert.AreEqual(new[] { "prep.fight" }, Primaries(UiRoot.Layer.Screen));
            Assert.AreEqual("Bắt đầu trận", Node("prep.fight").GetComponent<UiButton>().Label.text);
            AssertOnScreen("prep.fight");
        }

        [UnityTest]
        public IEnumerator Squad_cards_share_one_height_and_lead_with_element_and_level([Values(false, true)] bool longText)
        {
            EditorPseudoLocale.Enabled = longText;
            yield return Open("pve_prep?stage=PVE_004");
            var cards = Enumerable.Range(0, 5).Select(i => Dp(Node("prep.slot." + i))).ToArray();
            foreach (var card in cards)
            {
                Assert.AreEqual(cards[0].yMin, card.yMin, 0.5f);
                Assert.AreEqual(cards[0].yMax, card.yMax, 0.5f);
            }
            for (int i = 1; i < cards.Length; i++) Assert.LessOrEqual(cards[i - 1].xMax, cards[i].xMin + 0.5f);
            int filled = 0;
            for (int i = 0; i < 5; i++)
            {
                var level = Find("prep.slot.level." + i);
                if (level == null) continue;
                filled++;
                Assert.IsNotNull(level.transform.parent.Find("Element/Glyph").GetComponent<Image>().sprite);
                foreach (Transform child in Node("prep.slot." + i))
                    if (child.gameObject.activeSelf && child.GetComponent<Text>() != null)
                        Assert.GreaterOrEqual(Dp((RectTransform)child).yMin, cards[i].yMin - 0.5f, child.name + " tràn khỏi thẻ");
            }
            Assert.Greater(filled, 0);
        }

        [UnityTest]
        public IEnumerator Result_keeps_actions_visible_and_lines_up_three_columns()
        {
            yield return ShowResult(Outcome(_ctx.State, true));
            Assert.AreEqual(1, Primaries(UiRoot.Layer.Dialog).Length, "một nút chính");
            foreach (string id in new[] { "result.retry", "result.home", "result.medal", "result.report.row.0" }) AssertOnScreen(id);
            foreach (string metric in new[] { "Dealt", "Taken", "Healed" })
            {
                float right = Dp((RectTransform)Node("result.report.row.0").Find(metric)).xMax;
                for (int i = 1; i < 5; i++)
                    Assert.AreEqual(right, Dp((RectTransform)Node("result.report.row." + i).Find(metric)).xMax, 0.5f, metric);
            }
            // Hàng nút nằm dưới thân cuộn, không nằm trong thân.
            Assert.IsNull(Node("result.home").GetComponentInParent<ScrollRect>());
        }

        [UnityTest]
        public IEnumerator Result_footer_is_two_equal_columns_and_replay_is_a_pill([Values(false, true)] bool win, [Values(1f, 1.5f)] float scale)
        {
            DisplaySettings.TextScale = scale;
            yield return ShowResult(Outcome(_ctx.State, win));
            var footer = Node("result.home").parent;
            Assert.AreEqual(2, footer.Cast<Transform>().Count(t => t.gameObject.activeSelf));
            Rect home = Dp(Node("result.home")), main = Dp((RectTransform)footer.Cast<Transform>().Last(t => t.gameObject.activeSelf));
            Assert.Less(home.xMax, main.xMin, "Về đảo bên trái");
            Assert.AreEqual(home.width, main.width, 0.5f);
            Assert.AreEqual(home.yMin, main.yMin, 0.5f);
            Assert.IsNull(Node("result.home").GetComponentInParent<ScrollRect>());
            foreach (string id in new[] { "result.home", "result.retry", "result.replay" }) AssertOnScreen(id);
            var replay = Node("result.replay").GetComponent<UiButton>();
            Assert.AreEqual(ButtonKind.Secondary, replay.Kind);
            Assert.IsNotNull(replay.Background.transform.Find("Play").GetComponent<Image>().sprite);
        }

        [UnityTest]
        public IEnumerator Locked_map_nodes_have_discs_and_captions_clear_of_the_vertical_links()
        {
            _ctx.State.Account.HqLevel = 3;
            yield return Open("pve?stage=PVE_004");
            var map = Node("pve.map");
            var links = map.Cast<Transform>().Where(t => t.gameObject.activeSelf && t.name == "Link").Select(t => Dp((RectTransform)t)).ToArray();
            Assert.AreEqual(19, links.Length);
            int captions = 0;
            for (int i = 6; i <= 20; i++)
            {
                var node = Node("pve.node.PVE_" + i.ToString("000", System.Globalization.CultureInfo.InvariantCulture));
                Assert.AreNotEqual(Tokens.BgPanelOpaque, node.GetComponent<Image>().color, "màn khóa phải thấy nền tròn");
                var caption = node.Find("Notes/Lock");
                if (caption == null) continue;
                captions++;
                var rect = Dp((RectTransform)caption);
                foreach (var link in links) Assert.IsFalse(rect.Overlaps(link), "nhãn khóa màn " + i + " bị vạch nối đâm qua");
            }
            Assert.Greater(captions, 0);
            foreach (string id in new[] { "pve.card.footer", "pve.prepare" }) AssertOnScreen(id);
            Assert.IsNull(Node("pve.card.footer").GetComponentInParent<ScrollRect>());
        }

        [UnityTest]
        public IEnumerator Empty_squad_slots_are_dashed_cards()
        {
            yield return Open("pve_prep?stage=PVE_004");
            int empty = 0;
            for (int i = 0; i < 5; i++)
            {
                bool filled = Find("prep.slot.level." + i) != null;
                if (!filled) empty++;
                Assert.AreEqual(!filled, Node("prep.slot." + i).Find("Dashed") != null, "ô " + (i + 1));
            }
            Assert.Greater(empty, 0);
        }

        [UnityTest]
        public IEnumerator Replay_arena_spans_the_width_and_skip_matches_the_other_pills()
        {
            _ctx.LastBattle = Outcome(_ctx.State, true);
            _root.Open("battle_replay");
            yield return Settle();
            Rect skip = Dp(Node("replay.skip")), pause = Dp(Node("replay.pause")), arena = Dp(Node("replay.arena"));
            Assert.AreEqual(ButtonKind.Secondary, Node("replay.skip").GetComponent<UiButton>().Kind);
            Assert.AreEqual(pause.height, skip.height, 0.5f);
            Assert.AreEqual(pause.yMin, skip.yMin, 0.5f);
            var safe = Dp((RectTransform)Node("replay.arena").parent.parent);
            Assert.AreEqual(safe.width, arena.width, 0.5f);
            Assert.LessOrEqual(arena.yMax, skip.yMin + 0.5f, "sân không chui dưới hàng nút");
        }

        [UnityTest]
        public IEnumerator Quest_rewards_never_reach_the_claim_button()
        {
            int measured = 0;
            foreach (string tab in new[] { "main", "daily", "weekly" })
            {
                yield return Open("quest?tab=" + tab);
                foreach (var row in UxId.All(_root.transform, false).Where(u => u.Value == "quest.row" && u.gameObject.activeInHierarchy))
                {
                    var button = row.GetComponentInChildren<UiButton>(false);
                    var rewards = row.transform.Find("Rewards");
                    if (button == null || rewards == null) continue;
                    float edge = Dp((RectTransform)button.transform).xMin;
                    foreach (Transform cell in rewards)
                        Assert.LessOrEqual(Dp((RectTransform)cell).xMax, edge - 8f, tab + " " + row.name + " " + cell.name);
                    measured++;
                }
            }
            Assert.Greater(measured, 0);
        }

        [UnityTest]
        public IEnumerator Losing_shows_no_medal_and_fight_again_is_the_main_action()
        {
            yield return ShowResult(Outcome(_ctx.State, false));
            Assert.IsNull(Find("result.medal"));
            CollectionAssert.AreEqual(new[] { "result.retry" }, Primaries(UiRoot.Layer.Dialog));
            Assert.AreEqual(ButtonKind.Secondary, Node("result.home").GetComponent<UiButton>().Kind);
        }

        [UnityTest]
        public IEnumerator Win_rewards_appear_in_beats_and_at_once_with_reduced_motion()
        {
            yield return ShowResult(Outcome(_ctx.State, true));
            Assert.IsNotEmpty(Node("result.rewards").GetComponentsInChildren<RevealBeat>());
            yield return new WaitForSecondsRealtime(1.2f);
            foreach (Transform cell in Node("result.rewards"))
            {
                Assert.AreEqual(Vector3.one, cell.localScale);
                Assert.AreEqual(1f, cell.GetComponent<CanvasGroup>().alpha);
            }
            _root.CloseDialog();
            DisplaySettings.ReducedMotion = true;
            yield return ShowResult(Outcome(_ctx.State, true));
            Assert.IsEmpty(_root.LayerRoot(UiRoot.Layer.Dialog).GetComponentsInChildren<RevealBeat>());
        }

        [UnityTest]
        public IEnumerator Hatchery_has_one_honey_button_and_the_reveal_keeps_its_actions()
        {
            yield return Open("hatch");
            CollectionAssert.AreEqual(new[] { "hatch.claim" }, Primaries(UiRoot.Layer.Screen));
            AssertOnScreen("hatch.claim");
            Node("hatch.claim").GetComponent<UiButton>().SimulateClick();
            yield return new WaitForSecondsRealtime(0.3f);
            Canvas.ForceUpdateCanvases();
            AssertOnScreen("reveal.portrait");
            AssertOnScreen("reveal.home");
            Assert.AreEqual(1, Primaries(UiRoot.Layer.Dialog).Length);
            Assert.IsNull(Node("reveal.home").GetComponentInParent<ScrollRect>());
        }

        [UnityTest]
        public IEnumerator Breeding_shows_parents_time_and_confirm_without_scrolling([Values(false, true)] bool longText)
        {
            _ctx.State.Dragon("DRG_A4").Health = 90;
            _ctx.State.Dragon("DRG_A4").Satiety = 80;
            _ctx.State.Dragon("DRG_A6").Satiety = 80;
            _ctx.State.Dragon("DRG_A6").Energy = 60;
            EditorPseudoLocale.Enabled = longText;
            yield return Open("breed?a=DRG_A4&b=DRG_A6");
            foreach (string id in new[] { "breed.parent_a", "breed.parent_b", "breed.time", "breed.confirm" }) AssertOnScreen(id);
            Assert.IsNull(Node("breed.time").GetComponentInParent<ScrollRect>(), "thời gian ghim ngoài vùng cuộn");
            CollectionAssert.AreEqual(new[] { "breed.confirm" }, Primaries(UiRoot.Layer.Screen));
            Assert.IsNull(Node("breed.parent_a").Find("Dashed"));
        }

        [UnityTest]
        public IEnumerator Long_text_stays_inside_pve_result_hatch_and_breed()
        {
            EditorPseudoLocale.Enabled = true;
            var failures = new List<string>();
            foreach (string link in new[] { "pve?stage=PVE_004", "pve_prep?stage=PVE_004", "hatch", "breed?a=DRG_A4&b=DRG_A6" })
            {
                yield return Open(link);
                foreach (var issue in TextOverflowProbe.Run(_root.ContentRoot)) failures.Add(link + " " + issue.UxId + ": " + issue.Problem);
            }
            _root.CloseAllScreens();
            foreach (bool win in new[] { true, false })
            {
                yield return ShowResult(Outcome(_ctx.State, win));
                yield return new WaitForSecondsRealtime(1.2f);
                foreach (var issue in TextOverflowProbe.Run(_root.ContentRoot)) failures.Add("result " + win + " " + issue.UxId + ": " + issue.Problem);
                _root.CloseDialog();
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [UnityTest]
        public IEnumerator Feeding_celebrates_on_the_portrait_only_after_the_receipt([Values(false, true)] bool reduced)
        {
            DisplaySettings.ReducedMotion = reduced;
            yield return Open("dragon_profile?id=DRG_A2");
            var feed = Node("dprof.ov.feed").GetComponent<UiButton>();
            Assert.IsTrue(feed.Interactable);
            feed.SimulateClick();
            Assert.IsNull(Find("portrait.joy"), "đang chờ thì chưa vui");
            float deadline = Time.realtimeSinceStartup + 5f;
            while (_ctx.State.Dragon("DRG_A2").Satiety < 100 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(100, _ctx.State.Dragon("DRG_A2").Satiety);
            yield return null;
            Assert.AreEqual(!reduced, Find("portrait.joy") != null);
            yield return new WaitForSecondsRealtime(PortraitJoy.Seconds + 0.2f);
            Assert.AreEqual(Vector3.one, Node("dprof.model").localScale, "ảnh về đúng cỡ");
        }

        [UnityTest]
        public IEnumerator Progress_bar_runs_to_the_confirmed_value_and_wraps_on_level_up()
        {
            var bar = Ui.Bar(_root.ContentRoot, "Bar", Color.white);
            bar.Set(0.8f);
            bar.SetSmooth(0.2f, null, 1);
            yield return null;
            Assert.That(bar.Shown, Is.GreaterThanOrEqualTo(0.8f).Or.LessThanOrEqualTo(0.2f), "đi qua mốc đầy, không chạy lùi");
            bar.SetSmooth(0.2f); // Làm mới cùng giá trị không khởi động lại.
            yield return new WaitForSecondsRealtime(ProgressBar.SmoothSeconds + 0.1f);
            Assert.AreEqual(0.2f, bar.Shown, 0.001f);
            DisplaySettings.ReducedMotion = true;
            bar.SetSmooth(0.6f);
            Assert.AreEqual(0.6f, bar.Shown, 0.001f);
            Object.Destroy(bar.gameObject);
        }

        [UnityTest]
        public IEnumerator Resource_strip_punches_back_to_full_size_and_respects_reduced_motion()
        {
            _root.CloseAllScreens();
            yield return null;
            var hud = _root.GetComponentInChildren<Dravio.UI.Screens.SharedIslandHud>();
            Assert.IsNotNull(hud);
            Assert.IsFalse(hud.PulseResource("no_such_resource"));
            Assert.IsTrue(hud.PulseResource("gold"));
            var punched = hud.GetComponentsInChildren<PunchScale>().Single();
            Assert.Greater(punched.transform.localScale.x, 1f);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(Vector3.one, punched.transform.localScale);
            DisplaySettings.ReducedMotion = true;
            Assert.IsFalse(hud.PulseResource("gold"));
        }
    }
}
#endif
