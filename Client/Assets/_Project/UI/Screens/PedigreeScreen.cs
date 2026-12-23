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
    /// Phả hệ <c>genetics_view</c> (S32 §3, H04 §4, UX08 C4, wireframe W30). Cây ngang, rồng hiện tại bên trái,
    /// thẻ tự giãn theo chữ, mặc định 2 đời. "+ Tải đời trước" thêm một đời (tối đa 5 đời tính cả rồng
    /// hiện tại). Chạm rồng đã thả để xem loài đã biết trong Codex. Cây cuộn hai chiều.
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
        float _rowHeight;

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
            Ui.FitWidth(center, 104);
            center.Clicked += () => FocusNode(_vm.Nodes[0]);
            _expand = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "gtree.expand", new Vector2(160, Tokens.TouchMin));
            _expand.Clicked += () => Expand(_vm.Nodes.Find(n => n.CanExpand));
        }

        void FocusNode(PedigreeNodeVM node)
        {
            _scroll.StopMovement();
            _canvas.anchoredPosition = new Vector2(-node.Generation * (NodeW + ColGap),
                (node.Row + .5f) * _rowHeight - _canvas.rect.height * .5f);
        }

        void Expand(PedigreeNodeVM branch)
        {
            if (_vm?.Expand == null) return;
            _depth++;
            Refresh();
            if (branch == null || _vm == null) return;
            var node = _vm.Nodes.Find(n => n.Generation == branch.Generation && n.Slot == branch.Slot);
            if (node != null) FocusNode(node);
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
            if (_vm.Expand != null)
            {
                _expand.SetLabel(_vm.Expand.LabelText);
                Ui.FitWidth(_expand, 160);
            }

            var sb = new StringBuilder().Append(_vm.Depth).Append(Loc.Current).Append(DisplaySettings.TextScale);
            foreach (var n in _vm.Nodes)
                sb.Append('|').Append(n.Generation).Append('.').Append(n.Slot).Append(n.DragonId).Append(n.NameText)
                    .Append(n.SpeciesText).Append(n.ElementId).Append(n.Target).Append(n.Released).Append(n.Preserved).Append(n.CanExpand);
            string sig = sb.ToString();
            if (sig == _signature) return;
            bool initial = _signature == null;
            _signature = sig;
            BuildTree();
            if (initial) FocusNode(_vm.Nodes[0]);
        }

        void LateUpdate()
        {
            if (_legend == null || _scroll == null) return;
            float height = Ui.TextHeight(_legend, Mathf.Max(1, _legend.rectTransform.rect.width), LegendH);
            _legend.rectTransform.sizeDelta = new Vector2(0, height);
            _scroll.viewport.offsetMin = new Vector2(0, height + Tokens.Space2);
        }

        /// <summary>Mỗi cột một đời, chiều cao vừa với tên dài nhất.</summary>
        void BuildTree()
        {
            Pve.Clear(_canvas);
            var boxes = new Dictionary<(int, int), RectTransform>();
            float nodeHeight = Tokens.TouchMin;
            int lastGeneration = 0;
            foreach (var n in _vm.Nodes)
            {
                lastGeneration = Mathf.Max(lastGeneration, n.Generation);
                var box = Ui.Image(_canvas, "Node_" + n.DragonId, n.Released ? Tokens.BgPanelOpaque : Tokens.BgRaised, Tokens.RadiusM, raycast: n.Target != null);
                var rt = box.rectTransform;
                boxes[(n.Generation, n.Slot)] = rt;
                UxId.Tag(box.gameObject, n.Released ? "gtree.node.released" : "gtree.node");
                Ui.Column(rt, 2).padding = new RectOffset(26, 8, 6, 6);
                if (n.Generation == 0) Ui.Ring(rt, "Self", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                if (n.ElementId != null)
                {
                    // Chấm lớn hơn để chứa hình nguyên tố; tên nguyên tố vẫn có ở dòng phụ.
                    var dot = Ui.Image(rt, "Element", Tokens.Element(n.ElementId), 8);
                    Ui.Place(dot.rectTransform, Ui.MiddleLeft, new Vector2(5, 0), new Vector2(16, 16));
                    Ui.Le(dot).ignoreLayout = true;
                    Ui.ElementGlyph(dot.rectTransform, n.ElementId, 12);
                }
                var fg = n.Released ? Tokens.TextSecondary : Tokens.TextPrimary;
                var name = Ui.Text(rt, "Name", n.NameText + (n.Target != null ? "  ›" : ""), Tokens.TypeCaption, fg, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                string sub = n.SpeciesText;
                if (n.ElementId != null) sub += " · " + Loc.Get("element." + n.ElementId);
                if (n.Preserved) sub += " · " + Loc.Get("ui.dlist.chip.preserved");
                if (n.Released) sub += " · " + Loc.Get("ui.gene.released");
                if (n.Released && n.Target != null) sub += " · " + Loc.Get("ui.codex.title");
                var species = Ui.Text(rt, "Species", sub, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
                nodeHeight = Mathf.Max(nodeHeight, Ui.TextHeight(name, NodeW - 34) + Ui.TextHeight(species, NodeW - 34) + 14);
                if (n.Target != null)
                {
                    string target = n.Target;
                    var button = box.gameObject.AddComponent<Button>();
                    button.transition = Selectable.Transition.None;
                    button.onClick.AddListener(() => Ctx.Root.Open(target));
                }
            }

            _rowHeight = nodeHeight + Tokens.Space2;
            float trailing = _vm.Expand != null ? Tokens.Space2 + Tokens.TouchMin : 0;
            float width = NodeW + lastGeneration * (NodeW + ColGap) + trailing;
            _canvas.sizeDelta = new Vector2(width, _rowHeight * _vm.RowCount);
            foreach (var n in _vm.Nodes)
            {
                var position = new Vector2(n.Generation * (NodeW + ColGap), -(n.Row + .5f) * _rowHeight);
                var rt = boxes[(n.Generation, n.Slot)];
                rt.anchorMin = rt.anchorMax = Ui.TopLeft;
                rt.pivot = Ui.MiddleLeft;
                rt.anchoredPosition = position;
                rt.sizeDelta = new Vector2(NodeW, nodeHeight);
                if (n.CanExpand)
                {
                    var more = Ui.Button(_canvas, ButtonKind.Secondary, "+", "gtree.branch:" + n.Slot,
                        new Vector2(Tokens.TouchMin, Tokens.TouchMin));
                    Ui.Place((RectTransform)more.transform, Ui.TopLeft,
                        position + new Vector2(NodeW + Tokens.Space2, Tokens.TouchMin * .5f), new Vector2(Tokens.TouchMin, Tokens.TouchMin));
                    more.Clicked += () => Expand(n);
                }
            }

            // Một nhánh nối từ tâm cạnh phải của rồng con đến hai cạnh trái
            // của bố mẹ. Khi chỉ biết một bên, nối thẳng ở cùng độ cao.
            foreach (var n in _vm.Nodes)
            {
                bool a = boxes.TryGetValue((n.Generation + 1, n.Slot * 2), out var first);
                bool b = boxes.TryGetValue((n.Generation + 1, n.Slot * 2 + 1), out var second);
                if (!a && !b) continue;
                var child = boxes[(n.Generation, n.Slot)].anchoredPosition;
                float start = child.x + NodeW;
                float mid = start + ColGap * .5f;
                if (a && b)
                {
                    float top = first.anchoredPosition.y, bottom = second.anchoredPosition.y;
                    LinkLine(start, child.y, ColGap * .5f, 2);
                    LinkLine(mid - 1, (top + bottom) * .5f, 2, top - bottom + 2);
                    LinkLine(mid, top, ColGap * .5f, 2);
                    LinkLine(mid, bottom, ColGap * .5f, 2);
                }
                else LinkLine(start, child.y, ColGap, 2);
            }
        }

        void LinkLine(float x, float y, float width, float height)
        {
            var line = Ui.Image(_canvas, "Link", Tokens.TextTertiary).rectTransform;
            Ui.Place(line, Ui.TopLeft, new Vector2(x, y + height * .5f), new Vector2(width, height));
            line.SetAsFirstSibling();
        }
    }
}
