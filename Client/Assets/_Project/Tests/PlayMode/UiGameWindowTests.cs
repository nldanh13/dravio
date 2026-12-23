#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Media;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests.PlayMode
{
    /// <summary>Đợt 6: màn con là cửa sổ gỗ kem nổi trên đảo mờ, nút nổi khối, PvE và Tiến trình có hình.</summary>
    public sealed class UiGameWindowTests
    {
        UiRoot _root;
        GameContext _ctx;
        GameObject _services, _eventSystem;
        float _textScale;
        bool _reduced;
        System.Action<string> _previousReason;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _textScale = DisplaySettings.TextScale;
            _reduced = DisplaySettings.ReducedMotion;
            _previousReason = UiButton.ShowDisabledReason;
            DisplaySettings.TextScale = 1f;
            DisplaySettings.ReducedMotion = false;
            Loc.SetLang(Lang.Vi);
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            _services = new GameObject("Services");
            const long now = 1_800_000_000;
            var state = FakeIsland.Create(now);
            _ctx = new GameContext { State = state, Clock = new FixedClock(now), Rules = P1Rules.Default, Uid = "window-uid" };
            _ctx.Bus = _services.AddComponent<CommandBus>();
            _ctx.Bus.Init(_ctx, new FakeServer(state, P1Rules.Default, () => now));
            _ctx.Portraits = _services.AddComponent<PortraitService>();
            _ctx.Portraits.Init(new PngCodec(), System.IO.Path.Combine(Application.temporaryCachePath, "portraits-window"));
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
            if (_services != null) Object.Destroy(_services);
            if (_eventSystem != null) Object.Destroy(_eventSystem);
            _root = null; _ctx = null; _services = null; _eventSystem = null;
            yield return null;
        }

        RectTransform Frame => (RectTransform)_root.LayerRoot(UiRoot.Layer.Screen);

        IEnumerator Open(string link)
        {
            _root.CloseAllScreens();
            _root.Open(link);
            for (int i = 0; i < 4; i++) yield return null;
            Canvas.ForceUpdateCanvases();
        }

        RectTransform Node(string id)
        {
            var found = UxId.All(_root.transform, false).FirstOrDefault(u => u.Value == id && u.gameObject.activeInHierarchy);
            Assert.IsNotNull(found, id);
            return (RectTransform)found.transform;
        }

        [UnityTest]
        public IEnumerator Child_screens_float_as_a_window_over_the_dimmed_island()
        {
            foreach (var (link, id) in new[] { ("quest", "quest"), ("bag", "bag"), ("codex", "codex"), ("build_catalog", "build_catalog"),
                ("progress", "progress"), ("leader_profile", "leader"), ("dragon_profile?id=DRG_A2", "dragon_profile"),
                ("skills?id=DRG_A1", "skills"), ("pve", "pve") })
            {
                yield return Open(link);
                var window = (RectTransform)Node(id).parent;
                var safe = (RectTransform)window.parent;
                Assert.That(window.rect.width / safe.rect.width, Is.InRange(0.90f, 0.925f), id);
                Assert.That(window.rect.height / safe.rect.height, Is.InRange(0.90f, 0.925f), id);
                Assert.IsNotNull(window.Find("Inside/TopBar/Plank"), id + " thiếu bảng gỗ tiêu đề");
                var dim = _root.LayerRoot(UiRoot.Layer.Panel).Find("ScreenBackdrop/Dim");
                Assert.IsTrue(dim.gameObject.activeInHierarchy, id);
                Assert.AreEqual(0.5f, dim.GetComponent<Image>().color.a, 0.01f);
                Assert.IsFalse(_root.World.SceneVisible, "đảo chỉ chụp một khung, không vẽ tiếp phía sau");
            }
            _root.CloseAllScreens();
            Assert.IsFalse(_root.LayerRoot(UiRoot.Layer.Panel).Find("ScreenBackdrop").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Buttons_stand_on_a_darker_foot_and_sink_while_pressed()
        {
            yield return Open("quest");
            var button = Node("quest.progress").GetComponent<UiButton>();
            var foot = button.Background.GetComponent<Shadow>();
            Assert.AreEqual(-Ui.BevelDepth, foot.effectDistance.y, 0.01f);
            float face = button.Background.rectTransform.anchoredPosition.y, label = button.Label.rectTransform.anchoredPosition.y;
            foreach (bool reduced in new[] { false, true })
            {
                DisplaySettings.ReducedMotion = reduced;
                button.OnPointerDown(null);
                Assert.Less(button.Background.rectTransform.anchoredPosition.y, face);
                Assert.Less(button.Label.rectTransform.anchoredPosition.y, label);
                Assert.Greater(foot.effectDistance.y, -Ui.BevelDepth, "chân ngắn lại khi lún");
                button.OnPointerUp(null);
                Assert.AreEqual(face, button.Background.rectTransform.anchoredPosition.y, 0.01f);
                Assert.AreEqual(label, button.Label.rectTransform.anchoredPosition.y, 0.01f);
            }
            button.SetEnabled(false, "khóa");
            Assert.IsFalse(foot.enabled, "nút khóa nằm phẳng");
        }

        [UnityTest]
        public IEnumerator Round_icons_and_the_builders_chip_are_never_stretched()
        {
            var issues = new List<string>();
            foreach (string link in new[] { "quest", "pve", "pve_prep?stage=PVE_005", "build_catalog", "progress" })
            {
                yield return Open(link);
                foreach (var rt in Frame.GetComponentsInChildren<RectTransform>(false))
                    if ((rt.name == "RewardBadge" || rt.name.StartsWith("Icon_") || rt.name == "Kind") &&
                        Mathf.Abs(rt.rect.width - rt.rect.height) > 0.5f)
                        issues.Add(link + ": " + rt.name + " " + rt.rect.size);
            }
            Assert.IsEmpty(issues, string.Join("\n", issues));
            yield return Open("build_catalog");
            Assert.Less(((RectTransform)Node("catalog.builders").parent).rect.height, 40f, "chip Thợ rảnh");
        }

        [UnityTest]
        public IEnumerator Pve_shows_the_island_map_and_a_dragon_facing_the_enemy()
        {
            yield return Open("pve?stage=PVE_005");
            var map = Node("pve.map");
            var island = map.Find("Island").GetComponent<Image>();
            Assert.AreSame(SpriteFactory.IslandMap(), island.sprite);
            Assert.AreEqual(map.rect.height, island.rectTransform.rect.height, 0.5f);
            Assert.AreEqual(19, map.GetComponentsInChildren<DashedPath>(false).Length);
            yield return Open("pve_prep?stage=PVE_005");
            Assert.IsNotNull(Node("prep.versus.enemy").GetComponent<Image>().sprite, "Cua cát");
            Assert.AreSame(EnemyMiniature.Get("ENM_004"), Node("prep.versus.enemy").GetComponent<Image>().sprite);
            Assert.IsNotNull(Node("prep.versus.dragon"));
            Assert.IsNotNull(Node("prep.slot.portrait.0"));
        }

        [UnityTest]
        public IEnumerator Progress_card_shows_the_main_hall()
        {
            yield return Open("progress");
            var art = Node("progress.art");
            Assert.AreEqual(art.rect.width, art.rect.height, 0.5f);
            Assert.IsTrue(art.GetComponentsInChildren<Image>(false).Any(i => i.transform != art && i.sprite != null));
        }

        [UnityTest]
        public IEnumerator Resource_popup_keeps_each_resource_on_one_row()
        {
            _root.Open("resource_ledger");
            for (int i = 0; i < 3; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            var rows = _root.LayerRoot(UiRoot.Layer.Dialog).GetComponentsInChildren<RectTransform>(false)
                .Where(t => t.name.StartsWith("Row_")).ToArray();
            Assert.IsNotEmpty(rows);
            foreach (var row in rows)
            {
                var name = (RectTransform)row.Find("Name");
                var amount = (RectTransform)row.Find("Amount");
                Assert.AreEqual(name.position.y, amount.position.y, 1f, row.name);
                Assert.LessOrEqual(amount.GetComponent<Text>().preferredWidth, amount.rect.width + 0.5f, row.name);
            }
        }
    }
}
#endif
