using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Cây node chuẩn của màn L3 (H01 §3): cửa sổ gỗ kem nổi 92% trên nền đảo mờ, TopBar 52 trên bảng gỗ
    /// (Back · Title · TopRight · Close), Body, PrimaryAction neo dưới phải. Riêng màn tạo thủ lĩnh (chưa có đảo) tràn viền.
    /// </summary>
    public sealed class ScreenChrome
    {
        /// <summary>Vùng nội dung: lòng cửa sổ, hoặc cả vùng an toàn với màn tràn viền.</summary>
        public RectTransform Safe;
        /// <summary>Lề giữa mép vùng nội dung và Body/nút chính.</summary>
        public float Margin { get; private set; } = Tokens.HudMargin;
        public RectTransform TopBar;
        public Text Title;
        /// <summary>Chip trạng thái nhỏ đứng ngay sau tiêu đề (vd. "Đã mở 1/30 loài"); null khi màn không dùng.</summary>
        public RectTransform TitleChip;
        public RectTransform TopRight;
        public RectTransform Body;
        public RectTransform PrimaryHost;
        ScreenChromeLayout _layout;

        /// <summary>Also used by focused layout tests before the next rendered frame.</summary>
        public void RefreshLayout() { if (_layout != null) _layout.Reflow(); }

        public static ScreenChrome Build(RectTransform host, string screenId, UiRoot root)
        {
            var c = new ScreenChrome();
            var safe = Ui.Node("Safe", host);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            bool floating = screenId != "leader_create";
            if (floating)
            {
                c.Safe = GameWindow.Build(safe, screenId);
                c.Margin = Tokens.Space3;
            }
            else
            {
                c.Safe = safe;
                var bg = Ui.Panel(host, "Background", 0, slot: null);
                Ui.Stretch(bg.rectTransform);
                bg.transform.SetAsFirstSibling();
                // Nền màn L3: art riêng của màn, không có thì nền chung, không có nữa thì màu panel tạm.
                if (Skin.Sprite("bg.screen." + screenId) != null) Skin.Apply(bg, "bg.screen." + screenId);
                else if (!Skin.Apply(bg, "bg.screen")) bg.color = Tokens.BgPanelOpaque;
                UxId.Tag(bg.gameObject, screenId);
            }

            c.TopBar = Ui.Node("TopBar", c.Safe);
            c.TopBar.anchorMin = new Vector2(0, 1);
            c.TopBar.anchorMax = new Vector2(1, 1);
            c.TopBar.pivot = new Vector2(0.5f, 1);
            c.TopBar.sizeDelta = new Vector2(0, Tokens.TopBarHeight);
            c.TopBar.anchoredPosition = Vector2.zero;
            if (floating) GameWindow.Plank(c.TopBar);
            // ‹ và × là chữ trên nền màn (Flat), không hộp vuông; ‹ chỉ hiện khi đã vào sâu hơn một tầng.
            var back = Ui.Button(c.TopBar, ButtonKind.Flat, "‹", screenId + ".top.back");
            Ui.Bold(back.Label, Tokens.TypeTitle);
            back.Label.fontSize = Tokens.TypeTitle;
            Ui.Size(back, 48, 48);
            back.Clicked += root.Back;

            // Tiêu đề 20 sp (cũ 26): thanh trên mỏng hơn ~20%, chừa chỗ cho nội dung màn ngang.
            c.Title = Ui.Text(c.TopBar, "Title", "", Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(c.Title.gameObject, screenId + ".top.title");
            Ui.Size(c.Title, null, 48, 1);

            c.TopRight = Ui.Node("TopRight", c.TopBar);
            Ui.Size(c.TopRight, null, 48, 0);

            var close = Ui.Button(c.TopBar, ButtonKind.Flat, "×", screenId + ".top.close");
            Ui.Bold(close.Label, Tokens.TypeTitle);
            close.Label.fontSize = Tokens.TypeTitle;
            Ui.Size(close, 48, 48);
            close.Clicked += root.CloseAllScreens;

            c.Body = Ui.Node("Body", c.Safe);
            Ui.Stretch(c.Body, c.Margin, c.Margin, Tokens.TopBarHeight + Tokens.Space2, c.Margin);

            c.PrimaryHost = Ui.Node("PrimaryAction", c.Safe);
            Ui.Place(c.PrimaryHost, Ui.BottomLeft, new Vector2(c.Margin, c.Margin), new Vector2(10, 0));
            c._layout = c.Safe.gameObject.AddComponent<ScreenChromeLayout>();
            c._layout.Init(c, back, close, root);
            return c;
        }
    }

    /// <summary>Titles and actions share one row when they fit, otherwise actions receive complete extra rows.</summary>
    public sealed class ScreenChromeLayout : MonoBehaviour
    {
        ScreenChrome _chrome;
        UiButton _back, _close;
        UiRoot _root;
        CanvasGroup _backGroup;
        /// <summary>Hàng tiêu đề 48 dp + lề 2 dp hai phía: thanh trên cao đúng 52 dp ở mọi màn, có hay không có nút phụ.</summary>
        const float RowHeight = 48;
        readonly List<RectTransform> _actions = new List<RectTransform>();
        readonly List<RectTransform> _primary = new List<RectTransform>();
        readonly List<float> _widths = new List<float>();
        readonly List<float> _heights = new List<float>();

        public void Init(ScreenChrome chrome, UiButton back, UiButton close, UiRoot root = null)
        {
            _chrome = chrome; _back = back; _close = close; _root = root;
            _backGroup = back.gameObject.AddComponent<CanvasGroup>();
            Reflow();
        }

        void LateUpdate() => Reflow();

        static void Children(RectTransform host, List<RectTransform> result)
        {
            result.Clear();
            for (int i = 0; i < host.childCount; i++)
            {
                var child = host.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf) continue;
                var element = child.GetComponent<LayoutElement>();
                if (element != null && element.ignoreLayout) continue;
                result.Add(child);
            }
        }

        static float DesiredWidth(RectTransform child)
        {
            return Mathf.Max(1, LayoutUtility.GetPreferredWidth(child));
        }

        float Flow(List<RectTransform> children, float width, bool rightAligned)
        {
            _widths.Clear(); _heights.Clear();
            foreach (var child in children)
            {
                float w = Mathf.Min(width, DesiredWidth(child));
                var text = child.GetComponent<Text>();
                if (text != null)
                {
                    text.horizontalOverflow = HorizontalWrapMode.Wrap;
                    text.verticalOverflow = VerticalWrapMode.Overflow;
                }
                child.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
                float h = text != null ? Ui.TextHeight(text, w, LayoutUtility.GetMinHeight(child))
                    : LayoutUtility.GetPreferredHeight(child);
                if (child.GetComponent<UiButton>() != null) h = Mathf.Max(Tokens.TouchMin, h);
                _widths.Add(w); _heights.Add(Mathf.Max(1, h));
            }
            float top = 0;
            int begin = 0;
            while (begin < children.Count)
            {
                int end = begin;
                float rowWidth = 0, rowHeight = 0;
                while (end < children.Count)
                {
                    float next = rowWidth + (end > begin ? Tokens.Space2 : 0) + _widths[end];
                    if (end > begin && next > width + 0.01f) break;
                    rowWidth = next;
                    rowHeight = Mathf.Max(rowHeight, _heights[end]);
                    end++;
                }
                float x = rightAligned ? width - rowWidth : 0;
                for (int i = begin; i < end; i++)
                {
                    Place(children[i], Ui.TopLeft, new Vector2(x, -top - (rowHeight - _heights[i]) * 0.5f),
                        new Vector2(_widths[i], _heights[i]));
                    var button = children[i].GetComponent<UiButton>();
                    if (button != null) button.RefreshLayout();
                    x += _widths[i] + Tokens.Space2;
                }
                top += rowHeight;
                begin = end;
                if (begin < children.Count) top += Tokens.Space2;
            }
            return top;
        }

        static void Place(RectTransform target, Vector2 anchor, Vector2 position, Vector2 size)
        {
            if (target.anchorMin != anchor || target.anchorMax != anchor || target.pivot != anchor ||
                target.anchoredPosition != position || target.sizeDelta != size)
                Ui.Place(target, anchor, position, size);
        }

        public void Reflow()
        {
            if (_chrome == null) return;
            var c = _chrome;
            float width = c.Safe.rect.width;
            if (width <= 0) return;
            float innerWidth = Mathf.Max(1, width - 16);
            // Màn mở thẳng từ đảo: × đã đủ, không cần ‹ làm cùng việc. Màn tự ẩn ‹ (tạo thủ lĩnh) vẫn ẩn.
            bool deep = _root == null || _root.StackDepth > 1;
            if (_backGroup.alpha != (deep ? 1f : 0f))
            {
                _backGroup.alpha = deep ? 1f : 0f;
                _backGroup.interactable = _backGroup.blocksRaycasts = deep;
            }
            bool back = _back.gameObject.activeSelf && deep, close = _close.gameObject.activeSelf;
            float left = back ? Tokens.TouchMin + Tokens.Space2 : 0;
            float right = close ? Tokens.TouchMin + Tokens.Space2 : 0;
            float titleWidth = Mathf.Max(1, innerWidth - left - right);
            Children(c.TopRight, _actions);
            float actionWidth = 0;
            foreach (var action in _actions) actionWidth += DesiredWidth(action);
            if (_actions.Count > 1) actionWidth += (_actions.Count - 1) * Tokens.Space2;
            bool chip = c.TitleChip != null && c.TitleChip.gameObject.activeSelf;
            float chipWidth = chip ? DesiredWidth(c.TitleChip) : 0;
            float chipSpace = chip ? chipWidth + Tokens.Space2 : 0;
            bool inline = _actions.Count > 0 && c.Title.preferredWidth + chipSpace + Tokens.Space2 + actionWidth <= titleWidth;
            if (inline) titleWidth -= actionWidth + Tokens.Space2;
            // Có chip thì chữ tiêu đề chỉ rộng vừa nó để chip đứng sát bên.
            float textWidth = chip ? Mathf.Min(Mathf.Ceil(c.Title.preferredWidth) + 1, Mathf.Max(1, titleWidth - chipSpace)) : titleWidth;
            float titleHeight = Ui.TextHeight(c.Title, textWidth, RowHeight);
            float actionHeight = _actions.Count == 0 ? 0 : Flow(_actions, inline ? actionWidth : innerWidth, true);
            float firstHeight = inline ? Mathf.Max(titleHeight, actionHeight) : titleHeight;
            Place(c.Title.rectTransform, Ui.TopLeft, new Vector2(8 + left, -2), new Vector2(textWidth, firstHeight));
            if (chip)
            {
                float chipHeight = LayoutUtility.GetPreferredHeight(c.TitleChip);
                Place(c.TitleChip, Ui.TopLeft, new Vector2(8 + left + textWidth + Tokens.Space2, -2 - (firstHeight - chipHeight) * 0.5f),
                    new Vector2(chipWidth, chipHeight));
            }
            Place((RectTransform)_back.transform, Ui.TopLeft, new Vector2(8, -2 - (firstHeight - 48) * 0.5f), new Vector2(48, 48));
            Place((RectTransform)_close.transform, Ui.TopRight, new Vector2(-8, -2 - (firstHeight - 48) * 0.5f), new Vector2(48, 48));
            float headerHeight = firstHeight + 4;
            if (inline)
                Place(c.TopRight, Ui.TopLeft, new Vector2(8 + left + titleWidth + Tokens.Space2, -2 - (firstHeight - actionHeight) * 0.5f), new Vector2(actionWidth, actionHeight));
            else
            {
                Place(c.TopRight, Ui.TopLeft, new Vector2(8, -(headerHeight + Tokens.Space2)), new Vector2(innerWidth, actionHeight));
                if (_actions.Count > 0) headerHeight += Tokens.Space2 + actionHeight;
            }
            var headerSize = new Vector2(0, headerHeight);
            if (c.TopBar.sizeDelta != headerSize) c.TopBar.sizeDelta = headerSize;

            Children(c.PrimaryHost, _primary);
            float primaryWidth = Mathf.Max(1, width - 2 * c.Margin);
            float primaryHeight = Flow(_primary, primaryWidth, true);
            Place(c.PrimaryHost, Ui.BottomLeft, new Vector2(c.Margin, c.Margin), new Vector2(primaryWidth, primaryHeight));
            var bottom = new Vector2(c.Margin,
                c.Margin + (_primary.Count > 0 ? primaryHeight + Tokens.Space2 : 0));
            var topOffset = new Vector2(-c.Margin, -(headerHeight + Tokens.Space2));
            if (c.Body.offsetMin != bottom) c.Body.offsetMin = bottom;
            if (c.Body.offsetMax != topOffset) c.Body.offsetMax = topOffset;
        }
    }
}
