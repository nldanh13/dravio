using Dravio.Core.Skin;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Ô ảnh công trình dùng chung cho màn Xây và bảng công trình. Thứ tự: ảnh skin đã duyệt, rồi ảnh thu nhỏ
    /// vẽ từ chính mô hình 3D dựng bằng code (<see cref="BuildingMiniature"/>), cuối cùng khối màu + chữ cái đầu.
    /// </summary>
    static class BuildingArt
    {
        public static Image Create(RectTransform parent, string typeId, string initial, bool dim)
        {
            string slot = SkinCatalog.BuildingPortraitPrefix + typeId;
            bool hasArt = Skin.Sprite(slot) != null;
            var miniature = hasArt ? null : BuildingMiniature.Get(typeId, Footprint(typeId));
            var color = hasArt ? Tokens.Placeholder : IslandScene.ColorOf(typeId);
            if (miniature != null) color = Color.Lerp(color, Tokens.BgRaised, 0.72f);
            var box = Ui.Image(parent, "Image", dim ? Color.Lerp(color, Tokens.BgPanelOpaque, 0.6f) : color, Tokens.RadiusM);
            if (hasArt || Skin.ShowSlotNames)
            {
                var art = Ui.Image(box.rectTransform, "Art", Color.clear);
                art.raycastTarget = false;
                Ui.Stretch(art.rectTransform, 4, 4, 4, 4);
                if (Skin.Apply(art, slot) && dim) art.color = new Color(1, 1, 1, 0.5f);
            }
            if (miniature != null)
            {
                var mini = Ui.Image(box.rectTransform, "Miniature", dim ? new Color(1, 1, 1, 0.5f) : Color.white);
                mini.sprite = miniature;
                mini.type = Image.Type.Simple;
                mini.preserveAspect = true;
                mini.raycastTarget = false;
                Ui.Stretch(mini.rectTransform, 3, 3, 3, 3);
            }
            else if (!hasArt)
            {
                var letter = Ui.Text(box.rectTransform, "Initial", initial, Tokens.TypeDisplay, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(letter.rectTransform);
            }
            return box;
        }

        static int Footprint(string typeId) =>
            LocalBuildPlacement.TryFootprint(typeId, out int size) ? size : BuildingCatalog.P1.Get(typeId)?.Footprint ?? 3;
    }
}
