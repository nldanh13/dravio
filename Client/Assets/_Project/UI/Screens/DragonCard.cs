using System.Globalization;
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
        public static Vector2 CardSize => new Vector2(160 * DisplaySettings.TextScale, 200 * DisplaySettings.TextScale);

        public static RectTransform Create(Transform parent, DragonCardVM vm, GameContext ctx, string speciesId)
        {
            float s = DisplaySettings.TextScale;
            float w = CardSize.x;
            var bg = Ui.Skinned(parent, "Card_" + vm.DragonId, "frame.raised", Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            var rt = bg.rectTransform;
            UxId.Tag(bg.gameObject, "dlist.card");
            var ring = Ui.Ring(rt, "Rarity", Tokens.Rarity(vm.Rarity), Tokens.RadiusM, 2);
            ring.raycastTarget = false;
            // Viền độ hiếm từ skin thay vòng màu tạm (vẫn kèm chữ độ hiếm ở hồ sơ, không chỉ dựa vào màu).
            Skin.Apply(ring, "frame.rarity." + vm.Rarity);

            var backdrop = Ui.Image(rt, "PortraitBackdrop", Tokens.BgPanel, Tokens.RadiusS);
            Ui.Place(backdrop.rectTransform, Ui.TopCenter, new Vector2(0, -8 * s), new Vector2(144 * s, 104 * s));
            var portrait = Ui.Image(backdrop.rectTransform, "Portrait", Color.clear);
            Ui.Stretch(portrait.rectTransform, 4, 4, 4, 4);
            portrait.type = Image.Type.Simple;
            portrait.preserveAspect = true;
            ctx.Portraits.Request(new PortraitRecipe
            {
                SpeciesId = speciesId, Element = vm.ElementIds[0], Rarity = vm.Rarity, SizePx = 160,
            }, portrait);

            var name = Ui.Text(rt, "Name", vm.NameText, Skin.Size("size.card_name", Tokens.TypeBody), Tokens.TextPrimary, TextAnchor.UpperLeft, false, FontStyle.Bold);
            Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(10 * s, -116 * s), new Vector2(140 * s, 22 * s));
            Ellipsize(name, w - 20 * s);
            var level = Ui.Text(rt, "Level", vm.LevelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft);
            Ui.Place(level.rectTransform, Ui.TopLeft, new Vector2(10 * s, -140 * s), new Vector2(140 * s, 18 * s));

            var chips = Ui.Node("Elements", rt);
            Ui.Place(chips, Ui.BottomLeft, new Vector2(10 * s, 10 * s), new Vector2(140 * s, 24 * s));
            Ui.Row(chips, Tokens.Space1);
            // S30: only the primary element on a collection card; secondary elements remain in the profile.
            string e = vm.ElementIds[0];
            var primaryChip = Ui.Image(chips, "PrimaryElement", Tokens.Element(e), Tokens.RadiusM);
            var element = Ui.Text(primaryChip.rectTransform, "Text", Loc.Get("element." + e), Tokens.TypeCaption,
                Tokens.ElementGlyph(e), TextAnchor.MiddleCenter);
            Ui.Size(primaryChip, Mathf.Min(140 * s, element.preferredWidth + 16), 24 * s);
            Ui.Stretch(element.rectTransform, 8, 8);
            if (Tokens.ElementNeedsOutline(e)) Ui.Ring(primaryChip.rectTransform, "Outline", Tokens.DarkElementOutline, 12, 2);
            Ellipsize(element, 140 * s - 16);

            if (Dravio.Domain.Presenters.DragonPresenter.RepresentativeOf(ctx.State) == vm.DragonId && vm.PreservedText == null)
            {
                var star = Ui.Image(rt, "Representative", Tokens.BgPanelOpaque, Tokens.RadiusM);
                Ui.Place(star.rectTransform, Ui.TopLeft, new Vector2(4 * s, -4 * s), new Vector2(24 * s, 24 * s));
                UxId.Tag(star.gameObject, "dlist.card.representative");
                var mark = Ui.Text(star.rectTransform, "Star", "★", Tokens.TypeLabel, Tokens.BrandPrimary, TextAnchor.MiddleCenter);
                Ui.Stretch(mark.rectTransform);
            }

            if (vm.BadgeText != null && vm.PreservedText == null)
            {
                var badgeColor = vm.Badge == DragonBadge.Done || vm.Badge == DragonBadge.Evolving ? Tokens.SuccessBg : Tokens.DangerBg;
                var badge = Ui.Image(rt, "Badge", badgeColor, 10);
                var t = Ui.Text(badge.rectTransform, "Text", vm.BadgeText, Tokens.TypeCaption, Color.white, TextAnchor.MiddleCenter);
                Ui.Stretch(t.rectTransform, 6, 6, 0, 0);
                Ellipsize(t, 120 * s - 12);
                Ui.Place(badge.rectTransform, Ui.TopRight, new Vector2(-4 * s, -4 * s), new Vector2(Mathf.Min(120 * s, t.preferredWidth + 12), 24 * s));
            }
            if (vm.PreservedText != null)
            {
                // Chip "Bảo tồn" (S30 §9): màu thông tin, không đỏ như mất tài sản; thẻ mờ nhẹ.
                bg.color = Tokens.BgPanelOpaque;
                var chip = Ui.Image(rt, "Preserved", Tokens.Info, 10);
                UxId.Tag(chip.gameObject, "dlist.card.preserved");
                var t = Ui.Text(chip.rectTransform, "Text", vm.PreservedText, Tokens.TypeCaption, Tokens.BgPanelOpaque, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(t.rectTransform, 6, 6, 0, 0);
                Ellipsize(t, 120 * s - 12);
                Ui.Place(chip.rectTransform, Ui.TopRight, new Vector2(-4 * s, -4 * s), new Vector2(Mathf.Min(120 * s, t.preferredWidth + 12), 24 * s));
            }
            // Ánh lướt / viền động theo độ hiếm; rồng bảo tồn giữ thẻ tĩnh.
            if (vm.PreservedText == null) RarityFlairView.Attach(rt, vm.Rarity, ring, vm.DragonId, Tokens.RadiusM);
            return rt;
        }

        // Trim whole Unicode text elements (including combining marks), never shrink the user's font.
        static void Ellipsize(Text text, float width)
        {
            if (text.preferredWidth <= width) return;
            string full = text.text;
            int[] indices = StringInfo.ParseCombiningCharacters(full);
            for (int n = indices.Length - 1; n >= 0; n--)
            {
                text.text = full.Substring(0, indices[n]) + "…";
                if (text.preferredWidth <= width) return;
            }
            text.text = "…";
        }
    }
}
