using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Thẻ đáy màn dùng chung cho mẫu K2 (công trình, rồng, việc cần làm): rộng tối đa 600 dp × cỡ chữ ở giữa, chừa cột nút bên
    /// phải, cao vừa nội dung (tối đa 80% màn rồi cuộn). Chữ phóng to quá 1,3 lần thì rộng hết màn.
    /// Thân xếp theo một khuôn: hình · thông tin · cột nút bên phải; chữ phóng to thì cột nút xuống dưới.
    /// </summary>
    public sealed class BottomCard : MonoBehaviour
    {
        public const float MaxWidth = 600, ActionWidth = 176, ArtSize = 96;
        const float PadX = 20, PadTop = 12, PadBottom = 18, Bottom = 12, MaxFraction = 0.8f;

        public RectTransform Sheet { get; private set; }
        public RectTransform Head { get; private set; }
        public RectTransform Body { get; private set; }
        RectTransform _area;

        /// <summary>
        /// Bảng chọn giữa màn (Việc cần làm, đặc tả 22/12): rộng ~64% màn, cao theo nội dung tối đa 75% rồi cuộn,
        /// căn giữa dọc thay vì bám đáy.
        /// </summary>
        public bool Centered;
        const float CenteredWidth = 0.64f, CenteredMaxFraction = 0.75f;
        float _slide;

        /// <summary>Đủ chỗ đặt cột nút cạnh thông tin.</summary>
        public static bool Beside => DisplaySettings.TextScale <= 1.3f;

        public static BottomCard Create(RectTransform root, string uxId, float bodySpacing = Tokens.Space2)
        {
            var bg = Ui.Panel(root, "Sheet", Tokens.RadiusL);
            // Nền đặc để chữ không lẫn với cảnh phía sau; viền mảnh lại cho gọn.
            var color = bg.color;
            color.a = 1f;
            bg.color = color;
            bg.pixelsPerUnitMultiplier = 1.5f;
            UxId.Tag(bg.gameObject, uxId);
            var card = bg.gameObject.AddComponent<BottomCard>();
            card.Sheet = bg.rectTransform;
            card.Sheet.anchorMin = Vector2.zero;
            card.Sheet.anchorMax = new Vector2(1, 0);
            card.Sheet.pivot = new Vector2(0.5f, 0);

            var head = card.Head = Ui.Node("Head", card.Sheet);
            head.anchorMin = new Vector2(0, 1);
            head.anchorMax = new Vector2(1, 1);
            head.pivot = new Vector2(0.5f, 1);
            head.anchoredPosition = new Vector2(0, -PadTop);
            Ui.Row(head, Tokens.Space2).padding = new RectOffset((int)PadX, 14, 0, 0);

            card._area = Ui.Node("Body", card.Sheet);
            card.Body = Ui.ScrollV(card._area, bodySpacing, out _);
            card.Layout();
            return card;
        }

        /// <summary>Tiêu đề cỡ heading, chiếm phần còn lại của thanh đầu.</summary>
        public Text Title(string text, string uxId)
        {
            var t = Ui.Text(Head, "Title", text, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(t.gameObject, uxId);
            Ui.Size(t, null, Tokens.TouchMin, 1);
            return t;
        }

        public UiButton Close(string uxId)
        {
            var close = Ui.Button(Head, ButtonKind.Icon, "×", uxId);
            Ui.Size(close, Tokens.TouchMin, Tokens.TouchMin);
            Slim(close, 4);
            return close;
        }

        /// <summary>Hàng thân: trả về cột thông tin (co giãn); hình, nếu có, được thêm vào <paramref name="row"/> trước cột này.</summary>
        public RectTransform Columns(System.Func<RectTransform, Component> art, out RectTransform actions)
        {
            var row = Ui.Node("Summary", Body);
            Ui.Row(row, Tokens.Space4, TextAnchor.UpperLeft);
            if (art != null) Ui.Size(art(row), ArtSize, ArtSize);
            var info = Ui.Node("Info", row);
            Ui.Column(info, Tokens.Space1);
            Ui.Le(info).flexibleWidth = 1;
            actions = Ui.Node("Actions", Beside ? row : Body);
            Ui.Column(actions, Beside ? 0 : Tokens.Space2);
            if (Beside) Ui.Size(actions, ActionWidth, null, 0);
            return info;
        }

        /// <summary>Vẽ nút thấp hơn vùng chạm: vùng chạm vẫn đủ 48/64 dp, hình nhìn gọn hơn.</summary>
        public static void Slim(UiButton b, float inset)
        {
            var bg = b.Background.rectTransform;
            bg.offsetMin = new Vector2(bg.offsetMin.x, inset);
            bg.offsetMax = new Vector2(bg.offsetMax.x, -inset);
            // Phần chừa ra vẫn nhận chạm.
            b.Background.raycastPadding = new Vector4(0, -inset, 0, -inset);
        }

        void Update()
        {
            // motion.panel: trượt lên 200 ms ease-out-cubic; giảm chuyển động thì hiện ngay.
            if (_slide < 1f)
                _slide = DisplaySettings.ReducedMotion ? 1f : Mathf.Min(1f, _slide + Time.unscaledDeltaTime / Tokens.MotionPanel);
        }

        void LateUpdate() => Layout();

        void Layout()
        {
            var screen = ((RectTransform)Sheet.parent).rect;
            float screenW = screen.width > 0 ? screen.width : Tokens.CanvasDp.x;
            float screenH = screen.height > 0 ? screen.height : Tokens.CanvasDp.y;
            float width = screenW - 2 * Tokens.HudMargin;
            if (Beside) width = Mathf.Min(width, MaxWidth * Mathf.Max(1f, DisplaySettings.TextScale));
            if (Centered && Beside) width = Mathf.Min(width, Mathf.Max(360, screenW * CenteredWidth));

            float head = Mathf.Max(Tokens.TouchMin, LayoutUtility.GetPreferredHeight(Head));
            Head.sizeDelta = new Vector2(0, head);
            Ui.Stretch(_area, PadX, PadX, PadTop + head + Tokens.Space1, PadBottom);
            float height = Mathf.Min((Centered ? CenteredMaxFraction : MaxFraction) * screenH,
                PadTop + head + Tokens.Space1 + LayoutUtility.GetPreferredHeight(Body) + PadBottom);
            Sheet.sizeDelta = new Vector2(width - screenW, height);
            float k = 1f - Mathf.Pow(1f - _slide, 3f);
            float rest = Centered ? Mathf.Max(Bottom, (screenH - height) / 2) : Bottom;
            Sheet.anchoredPosition = new Vector2(0, Mathf.Lerp(-height, rest, k));
        }
    }
}
