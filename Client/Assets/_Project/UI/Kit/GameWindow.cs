using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Khung cửa sổ của màn con: bóng mềm, thanh gỗ dày, viền kem, lòng giấy có vân. Nằm giữa màn, chừa mép để thấy đảo phía sau.
    /// </summary>
    public static class GameWindow
    {
        /// <summary>Cửa sổ chiếm 92% mỗi chiều của vùng an toàn.</summary>
        public const float Share = 0.92f;
        public const float Wood = 6, Lip = 2, Frame = Wood + Lip;
        const float Radius = 22, ShadowSpread = 20;

        /// <summary>Dựng khung trong <paramref name="safe"/>; trả về phần lòng để đặt thanh tiêu đề và nội dung.</summary>
        public static RectTransform Build(RectTransform safe, string uxId)
        {
            const float edge = (1 - Share) / 2;
            var window = Ui.Node("Window", safe);
            window.anchorMin = new Vector2(edge, edge);
            window.anchorMax = new Vector2(1 - edge, 1 - edge);
            window.offsetMin = window.offsetMax = Vector2.zero;

            var shadow = Ui.Image(window, "SoftShadow", Tokens.WindowShadow);
            shadow.sprite = SpriteFactory.Soft(ShadowSpread);
            shadow.type = Image.Type.Sliced;
            Ui.Stretch(shadow.rectTransform, -ShadowSpread / 2, -ShadowSpread / 2, -4, -ShadowSpread);

            var wood = Ui.Image(window, "Wood", Tokens.FrameWood, Radius, raycast: true);
            Ui.Stretch(wood.rectTransform);
            Ui.Bevel(wood, Tokens.FrameWoodDark, 4);
            UxId.Tag(wood.gameObject, uxId);
            Ui.Shine(wood.rectTransform, Radius);
            var lip = Ui.Image(window, "Lip", Tokens.FrameLip, Radius - Wood);
            Ui.Stretch(lip.rectTransform, Wood, Wood, Wood, Wood);

            var inside = Ui.Node("Inside", window);
            Ui.Stretch(inside, Frame, Frame, Frame, Frame);
            const float inner = Radius - Frame;
            var paper = Ui.Image(inside, "Paper", Tokens.BgPanelOpaque, inner);
            Ui.Stretch(paper.rectTransform);
            if (!DisplaySettings.HighContrast)
            {
                // Sắc ấm đậm dần xuống đáy và vân giấy: nền không còn là một mảng màu phẳng.
                var warm = Ui.Image(inside, "Warmth", Tokens.PaperWarm);
                warm.sprite = SpriteFactory.Fade();
                Ui.Stretch(warm.rectTransform, 4, 4, 4, 4);
                Tile(inside, "PaperGrain", SpriteFactory.Paper(), 4);
            }
            return inside;
        }

        /// <summary>Bảng gỗ phủ thanh tiêu đề, cao theo thanh; chữ tối đặt lên trên vẫn đọc rõ.</summary>
        public static void Plank(RectTransform bar)
        {
            const float radius = Radius - Frame;
            var plank = Ui.Image(bar, "Plank", Tokens.FramePlank, radius);
            Ui.Stretch(plank.rectTransform);
            Ui.Bevel(plank, Tokens.FrameWoodDark, 3);
            if (!DisplaySettings.HighContrast) Tile(plank.rectTransform, "WoodGrain", SpriteFactory.Wood(), 4);
            Ui.Shine(plank.rectTransform, radius);
        }

        static void Tile(RectTransform parent, string name, Sprite sprite, float inset)
        {
            var grain = Ui.Image(parent, name, Color.white);
            grain.sprite = sprite;
            grain.type = Image.Type.Tiled;
            Ui.Stretch(grain.rectTransform, inset, inset, inset, inset);
        }
    }
}
