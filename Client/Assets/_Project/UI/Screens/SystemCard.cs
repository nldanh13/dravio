using System;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Hộp chung của mọi thông báo hệ thống (mất kết nối, đang nối lại, xung đột phiên, bảo trì, lỗi lúc khởi động, mã mời,
    /// điều khoản): nền tối 55%, thẻ giấy ấm giữa màn, hình bên trái, một nút vàng bên phải và tối đa một nút phụ kem.
    /// Thân tự cuộn khi chữ dài; hai nút luôn nằm trong thẻ.
    /// </summary>
    public sealed class SystemCard : MonoBehaviour
    {
        const float Pad = 20, ArtSize = 88;

        public Text Title { get; private set; }
        public Text Body { get; private set; }
        /// <summary>Phần thêm dưới thân (ô nhập, ô đánh dấu); con tự khai chiều cao bằng LayoutElement.</summary>
        public RectTransform Extra { get; private set; }
        public UiButton Primary { get; private set; }
        public UiButton Secondary { get; private set; }
        public RectTransform Box { get; private set; }
        /// <summary>Chạm nền tối; người gọi quyết định có đóng hay không.</summary>
        public event Action ScrimTapped;
        public float Width = 480;

        RectTransform _safe, _viewport, _content;
        Image _art;
        Text _glyph;
        bool _hasArt;
        Vector2 _layoutSize;
        string _layoutTitle, _layoutBody;
        int _layoutPrimary;

        /// <param name="scrim">false khi thẻ đặt trên màn khởi động đang tối sẵn hoặc cần nền giấy.</param>
        public static SystemCard Create(RectTransform host, string boxUxId = null, bool scrim = true)
        {
            var o = host.gameObject.AddComponent<SystemCard>();
            var shade = Ui.Image(host, "Scrim", scrim ? Tokens.BgScrim : new Color(0, 0, 0, 0), 0, raycast: true);
            Ui.Stretch(shade.rectTransform);
            var tap = shade.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => o.ScrimTapped?.Invoke());
            o._safe = Ui.Node("Safe", host);
            Ui.Stretch(o._safe);
            o._safe.gameObject.AddComponent<SafeAreaFitter>();

            var box = Ui.Panel(o._safe, "Card", Tokens.RadiusL);
            box.color = Ui.Lifted;
            o.Box = box.rectTransform;
            Ui.Place(o.Box, Ui.Center, Vector2.zero, new Vector2(o.Width, 200));
            if (boxUxId != null) UxId.Tag(box.gameObject, boxUxId);

            o._art = Ui.Image(o.Box, "Icon", Tokens.BgRaised, Tokens.RadiusPill);
            UxId.Tag(o._art.gameObject, "sys.icon");
            o._glyph = Ui.Text(o._art.rectTransform, "Glyph", "", Tokens.TypeDisplay, Tokens.TextSecondary, TextAnchor.MiddleCenter);
            Ui.Stretch(o._glyph.rectTransform);
            o._art.gameObject.SetActive(false);

            o._viewport = Ui.Node("Details", o.Box);
            o._content = Ui.ScrollV(o._viewport, Tokens.Space2, out _);
            o.Title = Ui.Text(o._content, "Title", "", Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(o.Title.gameObject, "sys.title");
            o.Body = Ui.Text(o._content, "Body", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            UxId.Tag(o.Body.gameObject, "sys.body");
            o.Extra = Ui.Node("Extra", o._content);
            Ui.Column(o.Extra, Tokens.Space2);
            o.Extra.gameObject.SetActive(false);

            o.Secondary = Ui.Button(o.Box, ButtonKind.Secondary, "", "sys.secondary", new Vector2(120, Tokens.TouchMin));
            o.Secondary.gameObject.SetActive(false);
            o.Primary = Ui.Button(o.Box, ButtonKind.Primary, "", "sys.primary", new Vector2(168, Tokens.TouchMin));
            return o;
        }

        /// <summary>Hình minh họa theo slot skin; chưa có art thì ký hiệu chữ trong khung tròn.</summary>
        public void Icon(string glyph, string slot)
        {
            _glyph.text = glyph;
            bool art = slot != null && Skin.Sprite(slot) != null && Skin.Apply(_art, slot);
            if (art) _art.preserveAspect = true;
            _glyph.gameObject.SetActive(!art);
            _hasArt = true;
        }

        void LateUpdate()
        {
            if (_safe.rect.size != _layoutSize || TextChanged()) Layout();
        }

        /// <summary>So từng phần, không nối chuỗi: chạy mỗi khung khi thẻ đang mở.</summary>
        bool TextChanged() => _layoutTitle != Title.text || _layoutBody != Body.text || _layoutPrimary != Primary.Label.text.Length;

        public void Layout()
        {
            _layoutSize = _safe.rect.size;
            _layoutTitle = Title.text;
            _layoutBody = Body.text;
            _layoutPrimary = Primary.Label.text.Length;
            float safeWidth = _safe.rect.width > 0 ? _safe.rect.width : Tokens.CanvasDp.x;
            float safeHeight = _safe.rect.height > 0 ? _safe.rect.height : Tokens.CanvasDp.y;
            float width = Mathf.Max(1, Mathf.Min(Width, safeWidth - 2 * Tokens.HudMargin));
            float inner = width - 2 * Pad;
            // Chữ phóng to cần cả bề ngang: bỏ hình, giữ chữ.
            bool art = _hasArt && BottomCard.Beside;
            _art.gameObject.SetActive(art);
            float lead = art ? ArtSize + Tokens.Space4 : 0;

            bool two = Secondary.gameObject.activeSelf;
            float primaryWidth = Mathf.Min(inner, Mathf.Max(168, Primary.Label.preferredWidth + 32));
            float secondaryWidth = two ? Mathf.Min(inner, Mathf.Max(120, Secondary.Label.preferredWidth + 32)) : 0;
            bool stack = two && primaryWidth + secondaryWidth + Tokens.Space3 > inner;
            if (stack) primaryWidth = secondaryWidth = inner;
            ((RectTransform)Primary.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, primaryWidth);
            ((RectTransform)Secondary.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, secondaryWidth);
            float primaryHeight = Primary.preferredHeight, secondaryHeight = two ? Secondary.preferredHeight : 0;
            float buttons = stack ? primaryHeight + Tokens.TouchGap + secondaryHeight : Mathf.Max(primaryHeight, secondaryHeight);

            float textWidth = inner - lead;
            // Đặt bề ngang thật trước khi đo chữ xuống dòng.
            Ui.Place(Box, Ui.Center, Vector2.zero, new Vector2(width, Box.sizeDelta.y));
            Ui.Place(_viewport, Ui.TopLeft, new Vector2(Pad + lead, -Pad), new Vector2(textWidth, _viewport.sizeDelta.y));
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            float content = LayoutUtility.GetPreferredHeight(_content);
            float chrome = Pad + Tokens.Space4 + buttons + Tokens.Space4;
            float body = Mathf.Min(Mathf.Max(content, art ? ArtSize : 0), Mathf.Max(1, safeHeight - 2 * Tokens.Space3 - chrome));
            Ui.Place(Box, Ui.Center, Vector2.zero, new Vector2(width, chrome + body));
            // Chữ ngắn hơn hình thì canh giữa theo hình.
            float drop = Mathf.Max(0, (body - content) * 0.5f);
            Ui.Place(_viewport, Ui.TopLeft, new Vector2(Pad + lead, -Pad - drop), new Vector2(textWidth, Mathf.Min(body, content)));
            if (art) Ui.Place(_art.rectTransform, Ui.TopLeft, new Vector2(Pad, -Pad), new Vector2(ArtSize, ArtSize));
            Ui.Place((RectTransform)Primary.transform, Ui.BottomRight, new Vector2(-Pad, Tokens.Space4), new Vector2(primaryWidth, primaryHeight));
            Ui.Place((RectTransform)Secondary.transform, stack ? Ui.BottomRight : Ui.BottomLeft,
                stack ? new Vector2(-Pad, Tokens.Space4 + primaryHeight + Tokens.TouchGap) : new Vector2(Pad, Tokens.Space4 + (buttons - secondaryHeight) * 0.5f),
                new Vector2(secondaryWidth, secondaryHeight));
        }
    }
}
