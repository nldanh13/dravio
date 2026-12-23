using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Nhà máy dựng node uGUI bằng code (C-01…C-26 tối thiểu). Màn chỉ gọi các hàm này, không tự đặt màu/cỡ.
    /// Khi có prefab từ art, thay phần dựng ở đây; view-model và UxId giữ nguyên.
    /// </summary>
    public static class Ui
    {
        static Font _font;

        /// <summary>
        /// Font tạm: font dựng sẵn của Unity (đủ dấu tiếng Việt). D21.46 chốt TextMeshPro + font OFL có atlas tĩnh
        /// đủ ký tự Việt; đổi ở đúng chỗ này khi font được duyệt.
        /// </summary>
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return _font;
            }
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Kéo giãn theo cha với lề (dp).</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Đặt theo một điểm neo: anchor = pivot, pos tính từ neo (dp), size (dp).</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static readonly Vector2 TopLeft = new Vector2(0, 1), TopRight = new Vector2(1, 1), TopCenter = new Vector2(0.5f, 1),
            BottomLeft = new Vector2(0, 0), BottomRight = new Vector2(1, 0), BottomCenter = new Vector2(0.5f, 0),
            Center = new Vector2(0.5f, 0.5f), MiddleRight = new Vector2(1, 0.5f), MiddleLeft = new Vector2(0, 0.5f);

        public static Image Image(Transform parent, string name, Color color, float radius = 0, bool raycast = false)
        {
            var rt = Node(name, parent);
            Image img = rt.gameObject.AddComponent<UiImage>();
            img.color = color;
            img.raycastTarget = raycast;
            if (radius > 0)
            {
                img.sprite = SpriteFactory.Rounded(radius);
                img.type = UnityEngine.UI.Image.Type.Sliced;
            }
            return img;
        }

        public static Image Ring(Transform parent, string name, Color color, float radius, float stroke)
        {
            var img = Image(parent, name, color);
            img.sprite = SpriteFactory.Ring(radius, stroke);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            Stretch(img.rectTransform);
            // Viền là lớp trang trí: không chiếm chỗ khi cha có LayoutGroup.
            img.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return img;
        }

        /// <summary>
        /// Nền panel: tấm kem sáng hơn nền màn một bậc + bóng nâu ấm, không khung art viền kép (đánh giá 22/12: viền trong
        /// 1 px của frame.panel làm mọi hộp trông như khung dây). Viền đêm 1 dp vẫn giữ.
        /// </summary>
        /// <param name="slot">Slot skin của nền; mặc định không dùng art. null = người gọi tự gắn slot.</param>
        public static Image Panel(Transform parent, string name, float radius = Tokens.RadiusL, bool raycast = true, string slot = PanelArt)
        {
            var lifted = Lifted;
            lifted.a = DisplaySettings.HighContrast ? 1f : Tokens.BgPanel.a;
            var img = Image(parent, name, lifted, radius, raycast);
            if (slot != null && slot != PanelArt) Skin.Apply(img, slot);
            if (slot == PanelArt) LiftShadow(img);
            NightBorder.Attach(img.rectTransform, radius);
            return img;
        }

        const string PanelArt = "frame.panel";

        /// <summary>Kem sáng hơn nền màn một bậc (đặc): tấm panel, tab/ô chọn chưa chọn.</summary>
        public static Color Lifted { get { var c = Color.Lerp(Tokens.BgPanel, Color.white, 0.55f); c.a = 1f; return c; } }

        /// <summary>Bóng nâu ấm đậm hơn SoftShadow một chút: tách tấm panel/thẻ khỏi nền kem cùng tông.</summary>
        public static void LiftShadow(Graphic g)
        {
            var shadow = g.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.36f, 0.22f, 0.1f, 0.22f);
            shadow.effectDistance = new Vector2(0, -3);
        }

        /// <summary>Viền nâu nhạt của viên nút phụ (lọc, sắp xếp, đổi chế độ): thấy được mép mà không thành khung dây sẫm.</summary>
        public static Color SoftStroke => Color.Lerp(Tokens.TextSecondary, Tokens.BgRaised, 0.55f);

        /// <summary>Nền ô con không viền: kem đậm hơn nền màn một tông; ô khóa hoặc trống nhạt hơn nửa bậc.</summary>
        public static Color CellFill(bool dim) => dim ? Color.Lerp(Tokens.BgPanelOpaque, Tokens.BgRaised, 0.5f) : Tokens.BgRaised;

        /// <summary>
        /// Chữ dài hơn một dòng thì ngắt ở khoảng trắng cho hai dòng cân nhất ("Rồng / Dương Xỉ"), không để rớt lẻ một chữ.
        /// Vẫn không vừa hai dòng thì giữ nguyên để tự xuống dòng như thường.
        /// </summary>
        public static void BalanceLines(Text t, float width)
        {
            string source = t.text;
            if (string.IsNullOrEmpty(source) || t.preferredWidth <= width) return;
            string best = null;
            float bestWidth = width;
            for (int i = source.IndexOf(' '); i >= 0; i = source.IndexOf(' ', i + 1))
            {
                string candidate = source.Substring(0, i) + "\n" + source.Substring(i + 1);
                t.text = candidate;
                float w = t.preferredWidth;
                if (w > bestWidth) continue;
                bestWidth = w;
                best = candidate;
            }
            t.text = best ?? source;
        }

        /// <summary>Thẻ/ô nổi trên nền màn: nền BgRaised bo góc + bóng ấm, không khung art.</summary>
        public static Image Card(Transform parent, string name, float radius = Tokens.RadiusM, bool raycast = false)
        {
            var img = Image(parent, name, Tokens.BgRaised, radius, raycast);
            SoftShadow(img);
            return img;
        }

        /// <summary>Image theo slot skin; không có art thì là hình tạm màu <paramref name="placeholder"/> bo góc <paramref name="radius"/>.</summary>
        public static Image Skinned(Transform parent, string name, string slot, Color placeholder, float radius = 0, bool raycast = false)
        {
            var img = Image(parent, name, placeholder, radius, raycast);
            Skin.Apply(img, slot);
            return img;
        }

        public static Text Text(Transform parent, string name, string text, int sp, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false, FontStyle style = FontStyle.Normal)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text;
            t.fontSize = DisplaySettings.Sp(sp);
            ApplyFont(t, sp, style);
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1f;
            return t;
        }

        /// <summary>
        /// Font theo vai trò: tiêu đề, số, nhãn nút và chữ thân đậm dùng font.heading; còn lại font.body / font.body_bold.
        /// Font skin đã có nét đậm riêng nên không bật Bold giả. Skin không khai báo font thì giữ font tạm như cũ.
        /// </summary>
        static void ApplyFont(Text t, int sp, FontStyle style)
        {
            bool bold = style == FontStyle.Bold || style == FontStyle.BoldAndItalic;
            var font = Skin.Font(sp >= Tokens.TypeNumber || bold && sp >= Tokens.TypeBody ? "font.heading" : bold ? "font.body_bold" : "font.body");
            t.font = font != null ? font : Font;
            t.fontStyle = font != null && bold ? FontStyle.Normal : style;
        }

        /// <summary>Đổi chữ đã tạo sang đậm, đúng font của skin. Không gán fontStyle trực tiếp.</summary>
        public static void Bold(Text t, int sp = Tokens.TypeBody) => ApplyFont(t, sp, FontStyle.Bold);

        /// <summary>Bóng đổ mềm tông nâu ấm: tách lớp thẻ/nút khỏi nền bằng chiều sâu thay vì kẻ viền cứng.</summary>
        public static void SoftShadow(Graphic g)
        {
            var shadow = g.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.36f, 0.22f, 0.1f, 0.2f);
            shadow.effectDistance = new Vector2(0, -2);
        }

        /// <summary>
        /// Chân nổi: bản sao đặc màu <paramref name="edge"/> nằm dưới hình <paramref name="depth"/> dp, cho cảm giác khối đồ chơi.
        /// Không thêm node hay lượt vẽ.
        /// </summary>
        public static Shadow Bevel(Graphic g, Color edge, float depth = BevelDepth)
        {
            var shadow = g.gameObject.AddComponent<Shadow>();
            edge.a = 1;
            shadow.effectColor = edge;
            shadow.effectDistance = new Vector2(0, -depth);
            return shadow;
        }

        public const float BevelDepth = 3;

        /// <summary>Viền sáng mảnh ở cạnh trên.</summary>
        public static Image Shine(RectTransform host, float radius)
        {
            var img = Image(host, "Shine", new Color(1, 1, 1, 0.7f));
            img.sprite = SpriteFactory.Shine(radius, 1.5f);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            Stretch(img.rectTransform);
            Le(img).ignoreLayout = true;
            return img;
        }

        /// <summary>Nút theo loại; kích thước mặc định theo token (≥ 48 dp chạm).</summary>
        public static UiButton Button(Transform parent, ButtonKind kind, string label, string uxId, Vector2? size = null)
        {
            var rt = Node("Btn_" + (uxId ?? label), parent);
            Vector2 sz = size ?? DefaultSize(kind);
            sz = new Vector2(Mathf.Max(Tokens.TouchMin, sz.x), Mathf.Max(Tokens.TouchMin, sz.y));
            rt.sizeDelta = sz;
            var b = rt.gameObject.AddComponent<UiButton>();
            b.Kind = kind;
            b.WidthFloor = sz.x;
            b.HeightFloor = sz.y;
            b.RoundDiameter = sz.x;

            // C-01b phụ (lọc, sắp xếp, đổi chế độ, xem): viên kem viền nâu nhạt, không art bóng, phần nhìn 36 dp
            // giữa ô chạm 48. Chỉ nút chính (Primary) mang màu nổi (UX05 C-01b).
            const float secondaryInset = 6;
            float radius = kind == ButtonKind.Round || kind == ButtonKind.Icon ? sz.y / 2f
                : kind == ButtonKind.Secondary ? (sz.y - 2 * secondaryInset) / 2f : Tokens.RadiusM;
            var bgRt = Node("Bg", rt);
            float bgHeight = kind == ButtonKind.Round ? sz.x : 0;
            if (kind == ButtonKind.Round)
                Place(bgRt, TopCenter, Vector2.zero, new Vector2(sz.x, sz.x));
            else if (kind == ButtonKind.Secondary)
                Stretch(bgRt, 0, 0, secondaryInset, secondaryInset);
            else
                Stretch(bgRt);
            b.Background = bgRt.gameObject.AddComponent<Image>();
            b.Background.sprite = kind == ButtonKind.Round ? SpriteFactory.Circle() : SpriteFactory.Rounded(radius);
            b.Background.type = UnityEngine.UI.Image.Type.Sliced;
            b.Background.raycastTarget = true;
            if (kind == ButtonKind.Icon || kind == ButtonKind.Secondary)
            {
                // 48 đơn vị UI chỉ còn ~34–40 dp thật trên điện thoại ngang cao 360–412 dp (cỡ giao diện 85%).
                // Nút nhỏ (đóng, bật khiên, xuất kích phụ) được nới vùng chạm vô hình tới 48 dp, tối đa nửa khe 8.
                float slop = CanvasFit.TouchSlop(Mathf.Min(sz.x, sz.y));
                b.Background.raycastPadding = new Vector4(-slop, -slop, -slop, -slop);
            }
            // Nút phụ và nút phẳng (tab, ô chọn) không dùng art có viền trong: nền lì.
            b.Skinned = kind != ButtonKind.Secondary && kind != ButtonKind.Flat &&
                Skin.Apply(b.Background, "button." + kind.ToString().ToLowerInvariant());
            // Mọi nút nổi khối: chân đậm 3 dp phía dưới, viền sáng phía trên. Màu theo trạng thái ở UiButton.ApplyVisual.
            b.Edge = Bevel(b.Background, Tokens.FrameWoodDark);
            if (!b.Skinned && kind != ButtonKind.Round) b.Gloss = Shine(bgRt, radius);

            b.Outline = Ring(bgRt, "Outline", Tokens.TextSecondary, kind == ButtonKind.Round ? 64 : radius,
                kind == ButtonKind.Secondary && !DisplaySettings.HighContrast ? 1.5f : 2f);

            // Nút biểu tượng của HUD đảo (cột phải, thẻ mục tiêu có Việc cần làm; vuông hoặc không hộp) dùng art như nút tròn.
            bool hudSide = (kind == ButtonKind.Icon || kind == ButtonKind.Flat) && uxId != null &&
                (uxId.StartsWith("island.side.", System.StringComparison.Ordinal) || uxId == "island.main.todo");
            if (kind == ButtonKind.Round || hudSide)
            {
                string hud = uxId == null ? null : uxId.Substring(uxId.LastIndexOf('.') + 1);
                var iconSprite = Skin.Sprite("icon.hud." + hud) ?? SpriteFactory.HudIcon(hud);
                if (Skin.ShowSlotNames && hud != null) SlotLabel.Attach(bgRt, "icon.hud." + hud);
                if (iconSprite != null)
                {
                    var icon = Image(bgRt, "IconArt", Color.white);
                    icon.sprite = iconSprite;
                    icon.preserveAspect = true;
                    float iconSize = hudSide ? 26 : 32;
                    Place(icon.rectTransform, Center, Vector2.zero, new Vector2(iconSize, iconSize));
                    b.IconArt = icon;
                }
            }
            if (kind == ButtonKind.Round)
            {
                // Biểu tượng 32 dp trong vòng tròn (56 dp trên HUD đảo) + nhãn 12 sp bên dưới (C-01c).
                b.Label = Text(bgRt, "Icon", "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Stretch(b.Label.rectTransform);
                b.Caption = Text(rt, "Caption", label, Tokens.TypeCaption, Tokens.TextOnScene, TextAnchor.UpperCenter, true);
                Place(b.Caption.rectTransform, TopCenter, new Vector2(0, -(bgHeight + 2)), new Vector2(sz.x, 16));
                // Viền chữ nâu đậm + bóng: nhãn trắng dưới nút tròn vẫn đọc rõ trên nền cỏ sáng.
                var outline = b.Caption.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = new Color(0.24f, 0.14f, 0.06f, 0.9f);
                outline.effectDistance = new Vector2(1.2f, -1.2f);
                var shadow = b.Caption.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0, 0, 0, 0.8f);
                Bold(b.Caption, Tokens.TypeCaption);
            }
            else
            {
                int sp = kind == ButtonKind.Primary ? Tokens.TypeLabel : kind == ButtonKind.Secondary ? Tokens.TypeSmall
                    : Skin.Size("size.button", Tokens.TypeBody);
                b.Label = Text(rt, "Label", label, sp, Tokens.TextPrimary, TextAnchor.MiddleCenter, kind != ButtonKind.Icon,
                    kind == ButtonKind.Primary ? FontStyle.Bold : FontStyle.Normal);
                Stretch(b.Label.rectTransform, 12, 12, 0, 0);
            }
            b.SetLabel(b.IconArt != null ? "" : kind == ButtonKind.Round ? IconGlyph(uxId) : label);
            UxId.Tag(rt.gameObject, uxId);
            b.SetEnabled(true);
            b.RefreshLayout();
            return b;
        }

        static Vector2 DefaultSize(ButtonKind kind)
        {
            switch (kind)
            {
                case ButtonKind.Primary: return new Vector2(176, Tokens.TouchPrimary);
                case ButtonKind.Icon: return new Vector2(Tokens.TouchMin, Tokens.TouchMin);
                case ButtonKind.Round: return new Vector2(64, 80);
                default: return new Vector2(120, Tokens.TouchMin);
            }
        }

        /// <summary>Ký hiệu tạm (chỉ ký tự có trong font dựng sẵn) cho biểu tượng HUD; thay bằng icon atlas ui_core.</summary>
        static string IconGlyph(string uxId)
        {
            if (uxId == null) return "•";
            if (uxId.EndsWith(".todo")) return "√";
            if (uxId.EndsWith(".dragons")) return "R";
            if (uxId.EndsWith(".pve")) return "P";
            if (uxId.EndsWith(".build")) return "+";
            return "•";
        }

        /// <summary>Cho nút tự rộng theo chữ, không nhỏ hơn minWidth (chữ dài hơn 30% vẫn vừa, D21-Detail §3).</summary>
        public static void FitWidth(UiButton b, float minWidth)
        {
            var le = Le(b);
            float w = Mathf.Max(minWidth, b.Label.preferredWidth + 32);
            le.minWidth = Mathf.Max(Tokens.TouchMin, minWidth);
            le.preferredWidth = w;
            // Retain the declared floor, not the height allocated by a previous
            // wrapped layout; otherwise a later shorter label could never shrink.
            le.minHeight = Mathf.Max(Mathf.Max(Tokens.TouchMin, b.HeightFloor), le.minHeight);
            le.preferredHeight = -1;
            var rt = (RectTransform)b.transform;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
        }

        public static Badge Badge(Transform parent, string uxId = null)
        {
            var rt = Node("Badge", parent);
            Place(rt, TopRight, new Vector2(6, 6), new Vector2(20, 20));
            var b = rt.gameObject.AddComponent<Badge>();
            b.Build();
            return b;
        }

        public static ProgressBar Bar(Transform parent, string name, Color fill, float height = 12)
        {
            var rt = Node(name, parent);
            rt.sizeDelta = new Vector2(100, height);
            var bar = rt.gameObject.AddComponent<ProgressBar>();
            bar.Build(fill);
            return bar;
        }

        /// <summary>Chip nguyên tố: màu + chữ tên (không chỉ dựa vào màu, D21.29), cao 24 dp.</summary>
        const float ElementChipGlyph = 14;

        /// <summary>
        /// Đặt biểu tượng hình học của nguyên tố lên giữa một ô màu (chip, chấm, huy hiệu), cùng màu chữ của chip.
        /// Trả null với nguyên tố lạ; ô màu vẫn giữ nhưng nơi gọi phải có chữ đi kèm.
        /// </summary>
        public static Image ElementGlyph(RectTransform host, string elementId, float sizeDp)
        {
            var sprite = SpriteFactory.ElementIcon(elementId);
            if (sprite == null) return null;
            var icon = Image(host, "Glyph", Tokens.ElementGlyph(elementId));
            icon.sprite = sprite;
            icon.preserveAspect = true;
            Place(icon.rectTransform, Center, Vector2.zero, new Vector2(sizeDp, sizeDp));
            Le(icon).ignoreLayout = true;
            return icon;
        }

        public static RectTransform ElementChip(Transform parent, string elementId, string name)
        {
            var bg = Image(parent, "Chip_" + elementId, Tokens.Element(elementId), 12);
            // Khung chip từ skin vẫn tô màu nguyên tố (màu là thông tin, D21.29).
            if (Skin.Apply(bg, "frame.chip")) bg.color = Tokens.Element(elementId);
            // Hình nguyên tố đứng trước tên: không thông tin nào chỉ dựa vào màu (UX07 §1.4).
            var glyph = ElementGlyph(bg.rectTransform, elementId, ElementChipGlyph);
            float lead = glyph != null ? ElementChipGlyph + 4 : 0;
            if (glyph != null) Place(glyph.rectTransform, MiddleLeft, new Vector2(8, 0), new Vector2(ElementChipGlyph, ElementChipGlyph));
            var t = Text(bg.rectTransform, "Text", name, Tokens.TypeCaption, Tokens.ElementGlyph(elementId), TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 8 + lead, 8, 0, 0);
            if (Tokens.ElementNeedsOutline(elementId))
                Ring(bg.rectTransform, "Outline", Tokens.DarkElementOutline, 12, 2);
            var le = Le(bg);
            le.preferredWidth = t.preferredWidth + 16 + lead;
            le.preferredHeight = TextHeight(t, le.preferredWidth - 16, 24);
            bg.rectTransform.sizeDelta = new Vector2(le.preferredWidth, le.preferredHeight);
            return bg.rectTransform;
        }

        public static HorizontalLayoutGroup Row(RectTransform rt, float spacing, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return h;
        }

        /// <summary>Opt-in rows that reflow instead of placing long actions outside their container.</summary>
        public static WrappingLayoutGroup WrapRow(RectTransform rt, float spacing)
        {
            var group = rt.gameObject.AddComponent<WrappingLayoutGroup>();
            group.spacing = new Vector2(spacing, spacing);
            return group;
        }

        public static VerticalLayoutGroup Column(RectTransform rt, float spacing, TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        /// <summary>LayoutElement có sẵn hoặc thêm mới (không dùng ?? với object Unity).</summary>
        public static LayoutElement Le(Component c)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            return le;
        }

        public static LayoutElement Size(Component c, float? width = null, float? height = null, float flexW = -1)
        {
            var le = Le(c);
            if (width.HasValue)
                le.minWidth = le.preferredWidth = c.GetComponent<UiButton>() != null ? Mathf.Max(Tokens.TouchMin, width.Value) : width.Value;
            // A requested height is a floor. Text, buttons and nested layout
            // groups must still contribute their measured preferred height.
            // Plain nodes without another layout provider retain this floor.
            if (height.HasValue)
            {
                le.minHeight = c.GetComponent<UiButton>() != null ? Mathf.Max(Tokens.TouchMin, height.Value) : height.Value;
                le.preferredHeight = -1;
            }
            le.flexibleWidth = flexW;
            return le;
        }

        /// <summary>Measure text at its real font size and constrained width; callers grow the containing row as well.</summary>
        public static float TextHeight(Text text, float width, float minimum = 0)
        {
            if (text == null || string.IsNullOrEmpty(text.text)) return minimum;
            var settings = text.GetGenerationSettings(new Vector2(Mathf.Max(1, width), 0));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            float height = text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings) / text.pixelsPerUnit;
            return Mathf.Max(minimum, Mathf.Ceil(height));
        }

        const int ScrollFade = 8;

        /// <summary>Vùng cuộn dọc; trả về Content để thêm phần tử (có VerticalLayoutGroup + ContentSizeFitter).</summary>
        public static RectTransform ScrollV(RectTransform area, float spacing, out ScrollRect scroll)
        {
            // Màn dựng lại nội dung trên cùng một vùng: ScrollRect không gắn được hai lần, dùng lại cái cũ.
            if (!area.TryGetComponent(out scroll)) scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Node("Viewport", area);
            Stretch(viewport);
            // Mép cắt nới ra 8 dp và mờ dần: dấu tiếng Việt, chân nút ở mép không bị xén, dòng cuộn dở mờ đi thay vì đứt ngang.
            var mask = viewport.gameObject.AddComponent<RectMask2D>();
            mask.padding = new Vector4(-4, -ScrollFade, -4, -ScrollFade);
            mask.softness = new Vector2Int(0, ScrollFade);
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            Column(content, spacing);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }
    }
}
