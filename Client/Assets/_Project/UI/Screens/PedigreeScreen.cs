using System.Collections.Generic;
using System.Text;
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
    /// Phả hệ <c>genetics_view</c> (S32 §3, H04 §4, UX08 C4, wireframe W30). Cây ngang, rồng hiện tại bên trái; nút
    /// 160 × 48 (chip nguyên tố, tên, loài); mặc định 2 đời, "+ Tải đời trước" thêm một đời (tối đa 5 đời tính cả rồng
    /// hiện tại); rồng đã thả mờ + "đã thả", chạm không mở hồ sơ. Cây rộng hơn màn thì kéo ngang. Chú giải góc trái dưới.
    /// Deeplink: <c>genetics_view?id=DRG_x</c>.
    /// </summary>
    public sealed class PedigreeScreen : ViewBase
    {
        const float LegendH = 24;
        static float NodeW => 200 * DisplaySettings.TextScale;
        static float ColGap => 40 * DisplaySettings.TextScale + Tokens.Space2;

        ScreenChrome _chrome;
        RectTransform _canvas;
        ScrollRect _scroll;
        Text _legend;
        UiButton _expand;
        string _dragonId, _signature;
        int _depth = DragonTabsPresenter.PedigreeDefaultDepth;
        PedigreeVM _vm;

        protected override void Build()
        {
            _dragonId = Link.Arg("id");
            _chrome = ScreenChrome.Build((RectTransform)transform, "genetics_view", Ctx.Root);

            var view = Ui.Node("Viewport", _chrome.Body);
            Ui.Stretch(view, 0, 0, 0, LegendH + Tokens.Space2);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            _canvas = Ui.Node("Tree", view);
            _canvas.anchorMin = _canvas.anchorMax = new Vector2(0, 0.5f);
            _canvas.pivot = new Vector2(0, 0.5f);
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _canvas;
            _scroll.viewport = view;
            _scroll.horizontal = true;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            UxId.Tag(view.gameObject, "gtree");

            _legend = Ui.Text(_chrome.Body, "Legend", "", Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
            _legend.rectTransform.anchorMin = Vector2.zero;
            _legend.rectTransform.anchorMax = new Vector2(1, 0);
            _legend.rectTransform.pivot = new Vector2(0.5f, 0);
            _legend.rectTransform.sizeDelta = new Vector2(0, LegendH);
            UxId.Tag(_legend.gameObject, "gtree.legend");

            var center = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, Loc.Get("ui.gtree.center"), "gtree.center", new Vector2(104, Tokens.TouchMin));
            Ui.Size(center, 104, Tokens.TouchMin);
            center.Clicked += () => _scroll.normalizedPosition = new Vector2(0, 0.5f);
            _expand = Ui.Button(_chrome.TopRight, ButtonKind.Primary, "", "gtree.expand", new Vector2(160, Tokens.TouchMin));
            Ui.Size(_expand, 160, Tokens.TouchMin);
            _expand.Clicked += () =>
            {
                _depth++;
                Refresh();
            };
        }

        public override void Refresh()
        {
            _vm = DragonTabsPresenter.Pedigree(Ctx.State, _dragonId, _depth, Loc.Current, Ctx.Rules);
            if (_vm == null)
            {
                Ctx.Root.Back();
                return;
            }
            _depth = _vm.Depth;
            _chrome.Title.text = _vm.TitleText;
            _legend.text = _vm.LegendText;
            _expand.gameObject.SetActive(_vm.Expand != null);
            if (_vm.Expand != null) _expand.SetLabel(_vm.Expand.LabelText);

            var sb = new StringBuilder().Append(_vm.Depth);
            foreach (var n in _vm.Nodes) sb.Append('|').Append(n.DragonId).Append(n.NameText);
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            BuildTree();
        }

        void LateUpdate()
        {
            if (_legend == null || _scroll == null) return;
            float height = Ui.TextHeight(_legend, Mathf.Max(1, _legend.rectTransform.rect.width), LegendH);
            _legend.rectTransform.sizeDelta = new Vector2(0, height);
            _scroll.viewport.offsetMin = new Vector2(0, height + Tokens.Space2);
        }

        /// <summary>Each generation keeps its column; measured node heights reserve space for complete names.</summary>
        void BuildTree()
        {
            Pve.Clear(_canvas);
            var boxes = new Dictionary<(int, int), RectTransform>();
            float nodeHeight = 48;
            float trailingWidth = 0;
            foreach (var n in _vm.Nodes)
            {
                var box = Ui.Image(_canvas, "Node_" + n.DragonId, n.Released ? Tokens.BgPanelOpaque : Tokens.BgRaised, Tokens.RadiusM, raycast: true);
                var rt = box.rectTransform;
                boxes[(n.Generation, n.Slot)] = rt;
                UxId.Tag(box.gameObject, n.Released ? "gtree.node.released" : "gtree.node");
                Ui.Column(rt, 2).padding = new RectOffset(26, 8, 6, 6);
                if (n.Generation == 0) Ui.Ring(rt, "Self", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                if (n.ElementId != null)
                {
                    var dot = Ui.Image(rt, "Element", Tokens.Element(n.ElementId), 6);
                    Ui.Place(dot.rectTransform, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(12, 12));
                    Ui.Le(dot).ignoreLayout = true;
                }
                var fg = n.Released ? Tokens.TextSecondary : Tokens.TextPrimary;
                var name = Ui.Text(rt, "Name", n.NameText, Tokens.TypeCaption, fg, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                string sub = n.SpeciesText + (n.Released ? " · " + Loc.Get("ui.gene.released") : "");
                var species = Ui.Text(rt, "Species", sub, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
                nodeHeight = Mathf.Max(nodeHeight, Ui.TextHeight(name, NodeW - 34) + Ui.TextHeight(species, NodeW - 34) + 14);
                if (n.Owned && n.Generation > 0)
                {
                    string target = "dragon_profile?id=" + n.DragonId;
                    var button = box.gameObject.AddComponent<Button>();
                    button.transition = Selectable.Transition.None;
                    button.onClick.AddListener(() => Ctx.Root.Open(target));
                }
                if (n.CanExpand)
                {
                    var more = Ui.Text(rt, "More", "+", Tokens.TypeHeading, Tokens.BrandPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    float size = Mathf.Max(more.preferredWidth, more.preferredHeight) + 8;
                    if (n.Generation == _vm.Depth) trailingWidth = Mathf.Max(trailingWidth, size);
                    Ui.Place(more.rectTransform, Ui.MiddleRight, new Vector2(size, 0), new Vector2(size, size));
                    Ui.Le(more).ignoreLayout = true;
                }
            }
            int generations = _vm.Depth + 1;
            float leafSlots = 1 << _vm.Depth;
            float height = Mathf.Max(leafSlots * (nodeHeight + Tokens.Space2), nodeHeight + Tokens.Space2);
            float width = generations * NodeW + (generations - 1) * ColGap + trailingWidth;
            _canvas.sizeDelta = new Vector2(width, height);
            var positions = new Dictionary<(int, int), Vector2>();
            foreach (var n in _vm.Nodes)
            {
                float span = height / (1 << n.Generation);
                var position = new Vector2(n.Generation * (NodeW + ColGap), -(n.Slot + 0.5f) * span);
                positions[(n.Generation, n.Slot)] = position;
                var rt = boxes[(n.Generation, n.Slot)];
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = position;
                rt.sizeDelta = new Vector2(NodeW, nodeHeight);
            }
            foreach (var n in _vm.Nodes)
            {
                if (n.Generation == 0 || !positions.TryGetValue((n.Generation - 1, n.Slot / 2), out var child)) continue;
                var parent = positions[(n.Generation, n.Slot)];
                float x0 = child.x + NodeW, x1 = parent.x;
                var line = Ui.Image(_canvas, "Link", Tokens.TextTertiary);
                var rt = line.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = new Vector2(x0, (child.y + parent.y) / 2);
                rt.sizeDelta = new Vector2(x1 - x0, 2);
                rt.SetAsFirstSibling();
                var vertical = Ui.Image(_canvas, "LinkV", Tokens.TextTertiary);
                var vr = vertical.rectTransform;
                vr.anchorMin = vr.anchorMax = new Vector2(0, 1);
                vr.pivot = new Vector2(0.5f, 0.5f);
                vr.anchoredPosition = new Vector2(x0 + (x1 - x0) / 2, (child.y + parent.y) / 2);
                vr.sizeDelta = new Vector2(2, Mathf.Abs(child.y - parent.y));
                vr.SetAsFirstSibling();
            }
        }
    }
}
