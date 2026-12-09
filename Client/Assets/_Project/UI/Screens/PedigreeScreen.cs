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
        const float NodeW = 160, NodeH = 48, ColGap = 24, LegendH = 24;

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

            _legend = Ui.Text(_chrome.Body, "Legend", "", Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft);
            Ui.Place(_legend.rectTransform, Ui.BottomLeft, Vector2.zero, new Vector2(520, LegendH));
            UxId.Tag(_legend.gameObject, "gtree.legend");

            var center = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, Loc.Get("ui.gtree.center"), "gtree.center", new Vector2(104, 40));
            Ui.Size(center, 104, 40);
            center.Clicked += () => _scroll.normalizedPosition = new Vector2(0, 0.5f);
            _expand = Ui.Button(_chrome.TopRight, ButtonKind.Primary, "", "gtree.expand", new Vector2(160, 40));
            Ui.Size(_expand, 160, 40);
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

        /// <summary>Cột theo đời; mỗi nút canh giữa khoảng của mình (đời g có 2^g ô).</summary>
        void BuildTree()
        {
            Pve.Clear(_canvas);
            int gens = _vm.Depth + 1;
            float leafSlots = 1 << _vm.Depth;
            float height = Mathf.Max(leafSlots * (NodeH + Tokens.Space2), NodeH + Tokens.Space2);
            float width = gens * NodeW + (gens - 1) * ColGap;
            _canvas.sizeDelta = new Vector2(width, height);

            var pos = new Dictionary<(int, int), Vector2>();
            foreach (var n in _vm.Nodes)
            {
                float span = height / (1 << n.Generation);
                float y = -(n.Slot + 0.5f) * span;
                float x = n.Generation * (NodeW + ColGap);
                pos[(n.Generation, n.Slot)] = new Vector2(x, y);
            }
            // Đường nối con → bố mẹ (vẽ trước để nằm dưới nút).
            foreach (var n in _vm.Nodes)
            {
                if (n.Generation == 0 || !pos.TryGetValue((n.Generation - 1, n.Slot / 2), out var child)) continue;
                var p = pos[(n.Generation, n.Slot)];
                var line = Ui.Image(_canvas, "Link", Tokens.TextTertiary, 0);
                var rt = line.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 0.5f);
                float x0 = child.x + NodeW, x1 = p.x;
                rt.anchoredPosition = new Vector2(x0, (child.y + p.y) / 2);
                rt.sizeDelta = new Vector2(x1 - x0, 2);
                rt.localRotation = Quaternion.identity;
                // Đoạn dọc ở giữa khoảng cột.
                var v = Ui.Image(_canvas, "LinkV", Tokens.TextTertiary, 0);
                var vr = v.rectTransform;
                vr.anchorMin = vr.anchorMax = new Vector2(0, 1);
                vr.pivot = new Vector2(0.5f, 0.5f);
                vr.anchoredPosition = new Vector2(x0 + (x1 - x0) / 2, (child.y + p.y) / 2);
                vr.sizeDelta = new Vector2(2, Mathf.Abs(child.y - p.y));
            }
            foreach (var n in _vm.Nodes)
            {
                var p = pos[(n.Generation, n.Slot)];
                var box = Ui.Image(_canvas, "Node_" + n.DragonId, n.Released ? Tokens.BgPanelOpaque : Tokens.BgRaised, Tokens.RadiusM, raycast: true);
                var rt = box.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = p;
                rt.sizeDelta = new Vector2(NodeW, NodeH);
                UxId.Tag(box.gameObject, n.Released ? "gtree.node.released" : "gtree.node");
                if (n.Generation == 0) Ui.Ring(rt, "Self", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                if (n.ElementId != null)
                {
                    var dot = Ui.Image(rt, "Element", Tokens.Element(n.ElementId), 6);
                    Ui.Place(dot.rectTransform, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(12, 12));
                }
                var fg = n.Released ? Tokens.TextSecondary : Tokens.TextPrimary;
                var name = Ui.Text(rt, "Name", n.NameText, Tokens.TypeCaption, fg, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(26, -4), new Vector2(NodeW - 32, 18));
                string sub = n.SpeciesText + (n.Released ? " · " + Loc.Get("ui.gene.released") : "");
                var st = Ui.Text(rt, "Species", sub, Tokens.TypeCaption, Tokens.TextTertiary);
                Ui.Place(st.rectTransform, Ui.BottomLeft, new Vector2(26, 4), new Vector2(NodeW - 32, 18));
                if (n.Owned && n.Generation > 0)
                {
                    string target = "dragon_profile?id=" + n.DragonId;
                    var btn = box.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(() => Ctx.Root.Open(target));
                }
                if (n.CanExpand)
                {
                    var plus = Ui.Text(rt, "More", "+", Tokens.TypeHeading, Tokens.BrandPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    Ui.Place(plus.rectTransform, Ui.MiddleRight, new Vector2(18, 0), new Vector2(16, 24));
                }
            }
        }
    }
}
