using UnityEngine;

namespace Dravio.UI.Theme
{
    /// <summary>
    /// Token UX05 §1 gom về một chỗ. Màn không gõ mã màu hay cỡ chữ trực tiếp.
    /// Mọi mã màu là [Đề xuất] trong UX05; đổi ở đây khi chốt sau thử ngày/đêm (D21.50).
    /// Đơn vị kích thước là dp: Canvas tham chiếu 768 × 432 dp nên 1 đơn vị UI = 1 dp.
    /// </summary>
    public static class Tokens
    {
        public static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            return c;
        }

        /// <summary>Màu phụ đi qua bảng màu skin (<c>color.&lt;key&gt;</c>, danh sách trong SkinCatalog.PaletteKeys); hex là mặc định của bản tạm.</summary>
        public static Color Pal(string key, string hex, float alpha = 1f) => Skin.Palette("color." + key, Hex(hex, alpha));

        /// <summary>Màu chip/ô hình tạm chung.</summary>
        public static Color Placeholder => Pal("placeholder", "#4F7C93");

        // 1.1 Nền và chữ
        static readonly Color _bgPanel = Hex("#1E2A33", 0.92f);
        public static Color BgPanel => Skin.Palette("color.bg.panel", _bgPanel);
        public static Color BgPanelOpaque { get { var c = BgPanel; c.a = 1f; return c; } }
        static readonly Color _bgRaised = Hex("#2B3A46");
        public static Color BgRaised => Skin.Palette("color.bg.raised", _bgRaised);
        static readonly Color _bgScrim = Hex("#141C22", 0.55f);
        public static Color BgScrim => Skin.Palette("color.bg.scrim", _bgScrim);
        static readonly Color _textPrimary = Hex("#F4F1E8");
        public static Color TextPrimary => Skin.Palette("color.text.primary", _textPrimary);
        static readonly Color _textSecondary = Hex("#B8C2C9");
        public static Color TextSecondary => Skin.Palette("color.text.secondary", _textSecondary);
        static readonly Color _textTertiary = Hex("#8A96A0");
        public static Color TextTertiary => Skin.Palette("color.text.tertiary", _textTertiary);
        public static Color TextDisabled => TextTertiary;
        static readonly Color _textOnBrand = Hex("#1E2A33");
        public static Color TextOnBrand => Skin.Palette("color.text.on_brand", _textOnBrand);
        /// <summary>Chữ có bóng tối đặt thẳng lên cảnh đảo/biển, không có nền panel. Skin nền sáng (chữ panel tối) phải đặt riêng.</summary>
        public static Color TextOnScene => Skin.Palette("color.text.on_scene", TextPrimary);
        /// <summary>Màu chữ trên nền đặc <paramref name="fill"/>: giữ <paramref name="preferred"/> nếu đọc được (≥ 3:1), không thì lấy trắng hoặc tối, cái nào rõ hơn.</summary>
        public static Color On(Color fill, Color preferred)
        {
            if (Contrast(fill, preferred) >= 3f) return preferred;
            return Contrast(fill, Color.white) >= Contrast(fill, _textOnBrand) ? Color.white : _textOnBrand;
        }

        static float Contrast(Color a, Color b)
        {
            float x = Luminance(a), y = Luminance(b);
            return (Mathf.Max(x, y) + 0.05f) / (Mathf.Min(x, y) + 0.05f);
        }

        static float Luminance(Color c) => 0.2126f * Linear(c.r) + 0.7152f * Linear(c.g) + 0.0722f * Linear(c.b);
        static float Linear(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        static readonly Color _brandPrimary = Hex("#F2C94C");
        public static Color BrandPrimary => Skin.Palette("color.brand", _brandPrimary);
        static readonly Color _successBg = Hex("#226B44");
        public static Color SuccessBg => Skin.Palette("color.success.bg", _successBg);
        static readonly Color _successText = Hex("#6FD39A");
        public static Color SuccessText => Skin.Palette("color.success.text", _successText);
        static readonly Color _dangerBg = Hex("#C2412D");
        public static Color DangerBg => Skin.Palette("color.danger.bg", _dangerBg);
        static readonly Color _dangerText = Hex("#FF8A73");
        public static Color DangerText => Skin.Palette("color.danger.text", _dangerText);
        static readonly Color _warning = Hex("#FFD166");
        public static Color Warning => Skin.Palette("color.warning", _warning);
        static readonly Color _info = Hex("#5BB8F5");
        public static Color Info => Skin.Palette("color.info", _info);

        /// <summary>stroke.panel.night: 1 dp #B8C2C9 alpha 0,45 khi cảnh ở chạng vạng/đêm.</summary>
        public static readonly Color NightStroke = Hex("#B8C2C9", 0.45f);
        public const float NightStrokeWidth = 1f;
        public const float HighContrastStrokeWidth = 2f;

        // 1.1b Cửa sổ game nổi: khung gỗ, viền kem, bảng tiêu đề, nút nổi khối
        public static Color FrameWood => Pal("frame.wood", "#B98148");
        public static Color FrameWoodDark => Pal("frame.wood_dark", "#7A4E26");
        public static Color FramePlank => Pal("frame.plank", "#E8C692");
        public static Color FrameLip => Pal("frame.lip", "#FFF3D2");
        /// <summary>Sắc ấm phủ dần xuống đáy lòng cửa sổ.</summary>
        public static Color PaperWarm => Pal("frame.paper_warm", "#EBCF98", 0.45f);
        /// <summary>Chân nổi của nút vàng mật ong.</summary>
        public static Color ButtonEdge => Pal("button.edge", "#A5681B");
        /// <summary>Nền thay cho ảnh đảo khi không chụp được.</summary>
        public static Color BackdropSea => Pal("backdrop.sea", "#7FB9BE");
        public static Color BackdropDim { get { var c = BgScrim; c.a = 0.5f; return c; } }
        public static Color WindowShadow { get { var c = BgScrim; c.a = 0.6f; return c; } }

        // 1.2 Nguyên tố
        public static Color Element(string id) => Skin.Palette("color.element." + id, ElementDefault(id));

        static Color ElementDefault(string id)
        {
            switch (id)
            {
                case "fire": return Hex("#E8572A");
                case "wood": return Hex("#5BA84A");
                case "earth": return Hex("#A0703F");
                case "lightning": return Hex("#8A5CF5");
                case "water": return Hex("#2E86DE");
                case "ice": return Hex("#9ED8F0");
                case "wind": return Hex("#7FD3A6");
                case "light": return Hex("#FFE08A");
                case "dark": return Hex("#3B2F5C");
                default: return BgRaised;
            }
        }

        /// <summary>Băng, Phong, Quang dùng chữ tối trên chip; còn lại chữ trắng.</summary>
        public static Color ElementGlyph(string id) =>
            id == "ice" || id == "wind" || id == "light" ? TextOnBrand : Color.white;

        /// <summary>Ám cần viền 2 dp #B05FA8 vì nền chip chỉ 1,22:1 với panel.</summary>
        public static bool ElementNeedsOutline(string id) => id == "dark";
        public static readonly Color DarkElementOutline = Hex("#B05FA8");

        // 1.4 Độ hiếm
        public static Color Rarity(string rarity) => Skin.Palette("color.rarity." + rarity, RarityDefault(rarity));

        static Color RarityDefault(string rarity)
        {
            switch (rarity)
            {
                case "Uncommon": return Hex("#6FD39A");
                case "Rare": return Hex("#5BB8F5");
                case "Epic": return Hex("#B48CFF");
                case "Legendary": return Hex("#FFB347");
                case "Mythic": return Hex("#FF6F91");
                case "Primordial": return Hex("#F2C94C");
                default: return Hex("#9AA5AE");
            }
        }

        public static readonly Color Resource = Hex("#2B3A46");

        // 1.5 Chữ (sp). Nhân với hệ số phóng chữ, trừ Display.
        public const int TypeDisplay = 40;
        public const int TypeTitle = 26;
        public const int TypeHeading = 20;
        public const int TypeLabel = 18;
        public const int TypeBody = 16;
        public const int TypeCaption = 12;
        /// <summary>Chữ nút phụ dạng viên (C-01b).</summary>
        public const int TypeSmall = 14;
        public const int TypeNumber = 18;

        // 1.6 Khoảng cách, kích thước, bo góc (dp)
        public const float Space1 = 4, Space2 = 8, Space3 = 12, Space4 = 16, Space5 = 24, Space6 = 32;
        public const float TouchMin = 48;
        public const float TouchGap = 8;
        public const float TouchPrimary = 64;
        public const float HudMargin = 16;
        public const float RadiusS = 6, RadiusM = 12, RadiusL = 20, RadiusPill = 999;
        public const float TopBarHeight = 56;
        public const float TabHeight = 56;

        // 1.7 Chuyển động (giây)
        public const float MotionPress = 0.08f;
        public const float MotionPanel = 0.2f;
        public const float MotionScreen = 0.25f;
        public const float MotionNumber = 0.3f; // UX05 §1.7, linear.
        public const float MotionHarvest = 0.4f; // C-20 visual-only flight; skipped in reduced motion.
        public const float ToastIn = 0.15f, ToastHold = 2.5f, ToastOut = 0.15f;

        /// <summary>Khung tham chiếu H01: 768 × 432 dp.</summary>
        public static readonly Vector2 ReferenceDp = new Vector2(768, 432);
        /// <summary>
        /// Khung canvas thực theo cỡ giao diện: 768 × 432 dp ở 100%, lớn hơn khi thu nhỏ (85% → ~904 × 508), nên mọi thứ
        /// đo bằng dp trông nhỏ lại mà bố cục neo theo mép vẫn đúng. Dùng thay ReferenceDp khi đổi dp ↔ px.
        /// </summary>
        public static Vector2 CanvasDp => ReferenceDp / DisplaySettings.UiScale;
    }

    /// <summary>Cài đặt hiển thị cục bộ (L:). Đổi thì UiRoot dựng lại giao diện.</summary>
    public static class DisplaySettings
    {
        static float _textScale = 1f;

        /// <summary>Phóng chữ 100/125/150/200% (UX05 §1.5).</summary>
        public static float TextScale
        {
            get => _textScale;
            set => _textScale = Mathf.Clamp(value, 1f, 2f);
        }

        static float _uiScale = 1f;

        /// <summary>Cỡ cả giao diện 0,75 … 1 (cài đặt Hiển thị).</summary>
        public static float UiScale
        {
            get => _uiScale;
            set => _uiScale = Mathf.Clamp(value, 0.75f, 1f);
        }

        public static bool HighContrast;
        public static bool ReducedMotion;

        public static int Sp(int token)
        {
            if (token == Tokens.TypeDisplay) return token;
            if (token == Tokens.TypeTitle) token = Skin.Size("size.title", token);
            else if (token == Tokens.TypeCaption) token = Skin.Size("size.caption", token);
            return Mathf.RoundToInt(token * _textScale);
        }
    }
}
