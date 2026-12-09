using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Công trình giữ chỗ trên cảnh đảo (H03 §1 <c>island.scene.building</c>, <c>island.scene.bubble</c>) khi chưa có
    /// cảnh 2.5D: khối màu có tên và cấp, giàn giáo khi đang nâng, bong bóng thu hoạch khi đệm ≥ 50%.
    /// Chạm công trình chỉ mở panel (không gọi mạng); chạm bong bóng gửi <c>UI_building_collect</c>.
    /// </summary>
    public sealed class IslandScene : ViewBase
    {
        static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            { "BLD_001", "#C98B4B" }, { "BLD_003", "#8E6FB5" }, { "BLD_004", "#9CBF4E" }, { "BLD_005", "#8A6239" },
            { "BLD_006", "#8B98A3" }, { "BLD_007", "#D9A93A" }, { "BLD_008", "#6F8796" },
        };

        public static Color ColorOf(string typeId) => Tokens.Hex(Colors.TryGetValue(typeId, out var hex) ? hex : "#7A7A7A");

        sealed class Item
        {
            public RectTransform Root;
            public Image Select;
            public Text Level;
            public RectTransform Scaffold;
            public ProgressBar JobBar;
            public RectTransform Bubble;
            public Image BubbleBg;
            public Text BubbleMark;
            public string BubbleResource;
        }

        readonly Dictionary<string, Item> _items = new Dictionary<string, Item>();
        RectTransform _island;
        float _bubbleTimer;

        /// <summary>Dựng trên nút đảo của SceneBackdrop; chỗ đặt theo tỉ lệ (0–1) trong khung đảo.</summary>
        public void Attach(RectTransform island) => _island = island;

        protected override void Build() { }

        public override void Tick()
        {
            // Bong bóng không cần cập nhật mỗi giây (H03 §1: mỗi 5 giây); giàn giáo theo tiến độ thì cập nhật luôn.
            _bubbleTimer += 1f;
            if (_bubbleTimer < 5f && !AnyBusy()) return;
            _bubbleTimer = 0f;
            Refresh();
        }

        bool AnyBusy()
        {
            foreach (var j in Ctx.State.Jobs)
                if (j.TargetId != null) return true;
            return false;
        }

        /// <summary>Dựng lại toàn bộ (đổi ngôn ngữ, phóng chữ).</summary>
        public void Rebuild()
        {
            foreach (var it in _items.Values) if (it.Root != null) Destroy(it.Root.gameObject);
            _items.Clear();
            Refresh();
        }

        public override void Refresh()
        {
            if (_island == null) return;
            var vms = BuildingPresenter.Scene(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules.Buildings);
            var link = Ctx.Root.OpenPanelLink;
            string selected = link != null && link.ScreenId == "building" ? link.Arg("id") : null;
            foreach (var vm in vms)
            {
                if (!_items.TryGetValue(vm.BuildingId, out var it))
                {
                    it = Create(vm);
                    _items[vm.BuildingId] = it;
                }
                Bind(it, vm, vm.BuildingId == selected);
            }
        }

        Item Create(SceneBuildingVM vm)
        {
            bool hq = vm.TypeId == "BLD_001";
            var size = hq ? new Vector2(96, 72) : new Vector2(72, 56);
            var it = new Item();
            var color = ColorOf(vm.TypeId);
            var body = Ui.Image(_island, "Bld_" + vm.BuildingId, color, Tokens.RadiusM, raycast: true);
            it.Root = body.rectTransform;
            var anchor = new Vector2(vm.X, vm.Y);
            it.Root.anchorMin = it.Root.anchorMax = anchor;
            it.Root.pivot = new Vector2(0.5f, 0.5f);
            it.Root.anchoredPosition = Vector2.zero;
            it.Root.sizeDelta = size;
            UxId.Tag(body.gameObject, "island.scene.building");
            var id = vm.BuildingId;
            var tap = body.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => Ctx.Root.Open("building?id=" + id));

            it.Select = Ui.Ring(it.Root, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 3);
            it.Select.raycastTarget = false;

            var name = Ui.Text(it.Root, "Name", vm.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            Ui.Stretch(name.rectTransform, 4, 4, 4, 18);
            var shadow = name.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.6f);

            var chip = Ui.Image(it.Root, "LevelChip", Tokens.BgPanelOpaque, 9);
            Ui.Place(chip.rectTransform, Ui.BottomCenter, new Vector2(0, 2), new Vector2(28, 16));
            it.Level = Ui.Text(chip.rectTransform, "Level", vm.LevelText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter);
            Ui.Stretch(it.Level.rectTransform);

            // Giàn giáo: khung sọc vàng + thanh tiến độ dưới đáy.
            it.Scaffold = Ui.Node("Scaffold", it.Root);
            Ui.Stretch(it.Scaffold);
            var frame = Ui.Ring(it.Scaffold, "Frame", Tokens.Hex("#F2C94C", 0.9f), Tokens.RadiusM, 2);
            frame.raycastTarget = false;
            it.JobBar = Ui.Bar(it.Scaffold, "Job", Tokens.BrandPrimary, 4);
            Ui.Place((RectTransform)it.JobBar.transform, Ui.TopCenter, new Vector2(0, 6), new Vector2(size.x - 8, 4));

            // Bong bóng C-20: 40 dp, vùng chạm 48.
            it.Bubble = Ui.Node("Bubble", it.Root);
            Ui.Place(it.Bubble, Ui.TopCenter, new Vector2(0, 50), new Vector2(48, 48));
            var hit = Ui.Image(it.Bubble, "Hit", new Color(0, 0, 0, 0), 0, raycast: true);
            Ui.Stretch(hit.rectTransform);
            it.BubbleBg = Ui.Image(it.Bubble, "Bg", Tokens.TextPrimary, 20);
            Ui.Place(it.BubbleBg.rectTransform, Ui.Center, Vector2.zero, new Vector2(40, 40));
            it.BubbleResource = vm.BubbleResource;
            if (vm.BubbleResource != null)
            {
                var icon = ResourceIcon.Create(it.BubbleBg.rectTransform, vm.BubbleResource, 26);
                Ui.Place(icon, Ui.Center, Vector2.zero, new Vector2(26, 26));
            }
            it.BubbleMark = Ui.Text(it.Bubble, "Full", "!", Tokens.TypeCaption, Tokens.TextOnBrand, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            var markBg = Ui.Image(it.Bubble, "FullBg", Tokens.BrandPrimary, 9);
            Ui.Place(markBg.rectTransform, Ui.TopRight, new Vector2(-2, -2), new Vector2(18, 18));
            it.BubbleMark.transform.SetParent(markBg.transform, false);
            Ui.Stretch(it.BubbleMark.rectTransform);
            UxId.Tag(it.Bubble.gameObject, "island.scene.bubble");
            var bubbleTap = hit.gameObject.AddComponent<Button>();
            bubbleTap.transition = Selectable.Transition.None;
            bubbleTap.onClick.AddListener(() =>
            {
                var a = new ActionVM { Endpoint = BuildingPresenter.CollectEndpoint, TargetId = id, PendingKey = "collect:" + id };
                ActionBinder.Run(Ctx, a);
            });
            return it;
        }

        static void Bind(Item it, SceneBuildingVM vm, bool selected)
        {
            it.Level.text = vm.LevelText;
            it.Select.gameObject.SetActive(selected);
            it.Scaffold.gameObject.SetActive(vm.Busy);
            if (vm.Busy) it.JobBar.Set(vm.Job01);
            it.Bubble.gameObject.SetActive(vm.Bubble);
            if (!vm.Bubble) return;
            it.BubbleBg.color = vm.BubblePending ? Tokens.TextDisabled : Tokens.TextPrimary;
            // Đầy: thêm dấu, không đổi sang màu cảnh báo (D11.47).
            it.BubbleMark.transform.parent.gameObject.SetActive(vm.BubbleFull);
        }
    }
}
