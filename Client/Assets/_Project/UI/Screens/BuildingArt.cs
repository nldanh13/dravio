using Dravio.Core.Skin;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>Ô ảnh công trình dùng chung cho màn Xây và bảng công trình; skin chưa có ảnh thì giữ khối màu + chữ cái đầu.</summary>
    static class BuildingArt
    {
        public static Image Create(RectTransform parent, string typeId, string initial, bool dim)
        {
            string slot = SkinCatalog.BuildingPortraitPrefix + typeId;
            bool hasArt = Skin.Sprite(slot) != null;
            var color = hasArt ? Tokens.Placeholder : IslandScene.ColorOf(typeId);
            var box = Ui.Image(parent, "Image", dim ? Color.Lerp(color, Tokens.BgPanelOpaque, 0.6f) : color, Tokens.RadiusM);
            if (hasArt || Skin.ShowSlotNames)
            {
                var art = Ui.Image(box.rectTransform, "Art", Color.clear);
                art.raycastTarget = false;
                Ui.Stretch(art.rectTransform, 4, 4, 4, 4);
                if (Skin.Apply(art, slot) && dim) art.color = new Color(1, 1, 1, 0.5f);
            }
            if (!hasArt)
            {
                var letter = Ui.Text(box.rectTransform, "Initial", initial, Tokens.TypeDisplay, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(letter.rectTransform);
            }
            return box;
        }
    }
}
