using Dravio.Core.Text;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Thẻ rồng C-08 160 × 200 (UX08 C1): chân dung, tên, cấp, chip nguyên tố, viền độ hiếm, một huy hiệu.
    /// Độ hiếm có nhãn chữ trên thẻ chi tiết; viền màu chỉ là tín hiệu phụ.
    /// </summary>
    public static class DragonCard
    {
        public static RectTransform Create(Transform parent, DragonCardVM vm, GameContext ctx, string speciesId)
        {
            var bg = Ui.Skinned(parent, "Card_" + vm.DragonId, "frame.raised", Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            var rt = bg.rectTransform;
            UxId.Tag(bg.gameObject, "dlist.card");
            var ring = Ui.Ring(rt, "Rarity", Tokens.Rarity(vm.Rarity), Tokens.RadiusM, 2);
            ring.raycastTarget = false;
            // Viền độ hiếm từ skin thay vòng màu tạm (vẫn kèm chữ độ hiếm ở hồ sơ, không chỉ dựa vào màu).
            Skin.Apply(ring, "frame.rarity." + vm.Rarity);

            var portrait = Ui.Image(rt, "Portrait", Tokens.BgPanel, Tokens.RadiusS);
            Ui.Place(portrait.rectTransform, Ui.TopCenter, new Vector2(0, -8), new Vector2(144, 104));
            portrait.type = Image.Type.Simple;
            portrait.preserveAspect = true;
            ctx.Portraits.Request(new PortraitRecipe
            {
                SpeciesId = speciesId, Element = vm.ElementIds[0], Rarity = vm.Rarity, SizePx = 160,
            }, portrait);

            var name = Ui.Text(rt, "Name", vm.NameText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, false, FontStyle.Bold);
            Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(10, -116), new Vector2(140, 22));
            var level = Ui.Text(rt, "Level", vm.LevelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft);
            Ui.Place(level.rectTransform, Ui.TopLeft, new Vector2(10, -140), new Vector2(140, 16));

            var chips = Ui.Node("Elements", rt);
            Ui.Place(chips, Ui.BottomLeft, new Vector2(10, 10), new Vector2(140, 24));
            Ui.Row(chips, Tokens.Space1);
            foreach (var e in vm.ElementIds) Ui.ElementChip(chips, e, Loc.Get("element." + e));

            if (vm.BadgeText != null)
            {
                var badgeColor = vm.Badge == DragonBadge.Done || vm.Badge == DragonBadge.Evolving ? Tokens.SuccessBg : Tokens.DangerBg;
                var badge = Ui.Image(rt, "Badge", badgeColor, 10);
                var t = Ui.Text(badge.rectTransform, "Text", vm.BadgeText, Tokens.TypeCaption, Color.white, TextAnchor.MiddleCenter);
                Ui.Stretch(t.rectTransform, 6, 6, 0, 0);
                Ui.Place(badge.rectTransform, Ui.TopRight, new Vector2(-4, -4), new Vector2(t.preferredWidth + 12, 20));
            }
            if (vm.PreservedText != null)
            {
                // Chip "Bảo tồn" (S30 §9): màu thông tin, không đỏ như mất tài sản; thẻ mờ nhẹ.
                bg.color = Tokens.BgPanelOpaque;
                var chip = Ui.Image(rt, "Preserved", Tokens.Info, 10);
                UxId.Tag(chip.gameObject, "dlist.card.preserved");
                var t = Ui.Text(chip.rectTransform, "Text", vm.PreservedText, Tokens.TypeCaption, Tokens.BgPanelOpaque, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(t.rectTransform, 6, 6, 0, 0);
                Ui.Place(chip.rectTransform, Ui.TopRight, new Vector2(-4, -4), new Vector2(t.preferredWidth + 12, 20));
            }
            return rt;
        }
    }
}
