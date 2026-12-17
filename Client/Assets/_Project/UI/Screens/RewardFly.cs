using System.Collections.Generic;
using Dravio.Core.Skin;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Thưởng thường (S62): thẻ "+n tên" bật ra từ nút vừa chạm, đứng lại đủ đọc rồi bay vào biểu tượng túi ở giữa đáy màn.
    /// Không nhận chạm, không cần xác nhận. Tài sản đã đổi theo biên nhận; đây chỉ là hình. Giảm chuyển động: thẻ hiện yên rồi tắt.
    /// </summary>
    public sealed class RewardFly : MonoBehaviour
    {
        const float PopTime = 0.22f, HoldTime = 0.9f, FlyTime = Tokens.MotionHarvest, Stagger = 0.06f, FadeTime = 0.25f;
        const float ChipH = 40, BagSize = 64;

        sealed class Chip
        {
            public RectTransform Node;
            public CanvasGroup Group;
            public Vector2 Slot;
        }

        static RewardFly _current;
        readonly List<Chip> _chips = new List<Chip>();
        RectTransform _bag;
        CanvasGroup _group;
        Vector2 _from, _bagPos;
        float _time;

        float FlyStart => PopTime + HoldTime;
        float FlyEnd => FlyStart + FlyTime + Stagger * Mathf.Max(0, _chips.Count - 1);

        /// <summary><paramref name="source"/>: vị trí thế giới của nút nhận, null thì bật ra từ giữa màn.</summary>
        public static void Play(RectTransform layer, RewardPopupVM vm, Vector3? source)
        {
            if (layer == null || vm.Cells.Count == 0) return;
            // Nhận liên tiếp: đợt trước nhường chỗ ngay, không chồng thẻ lên nhau.
            if (_current != null)
            {
                _current.gameObject.SetActive(false);
                Destroy(_current.gameObject);
            }
            var root = Ui.Node("RewardFly", layer);
            Ui.Stretch(root);
            UxId.Tag(root.gameObject, "reward.fly");
            var fly = _current = root.gameObject.AddComponent<RewardFly>();
            fly._group = root.gameObject.AddComponent<CanvasGroup>();
            fly._group.blocksRaycasts = false;
            fly._group.interactable = false;
            fly.Build(root, vm, source);
        }

        void Build(RectTransform root, RewardPopupVM vm, Vector3? source)
        {
            Canvas.ForceUpdateCanvases();
            float w = root.rect.width > 0 ? root.rect.width : Tokens.CanvasDp.x;
            float h = root.rect.height > 0 ? root.rect.height : Tokens.CanvasDp.y;
            _from = source.HasValue ? (Vector2)root.InverseTransformPoint(source.Value) - root.rect.center : Vector2.zero;
            _bagPos = new Vector2(0, -h * 0.5f + Tokens.HudMargin + BagSize * 0.5f);

            var bag = Ui.Skinned(root, "Bag", "button.round", Tokens.BgPanelOpaque, BagSize * 0.5f);
            _bag = bag.rectTransform;
            Ui.Place(_bag, Ui.Center, _bagPos, new Vector2(BagSize, BagSize));
            var icon = Ui.Image(_bag, "Icon", Color.white);
            icon.sprite = Skin.Sprite("icon.hud.bag") ?? SpriteFactory.HudIcon("bag");
            icon.preserveAspect = true;
            Ui.Stretch(icon.rectTransform, 12, 12, 12, 12);

            float s = DisplaySettings.TextScale, height = ChipH * s, maxRow = Mathf.Min(w - 2 * Tokens.HudMargin, 600 * s);
            var row = new List<(Chip chip, float width)>();
            var rows = new List<List<(Chip chip, float width)>>();
            float used = 0;
            foreach (var cell in vm.Cells)
            {
                var chip = AddChip(root, cell, height, maxRow, out float width);
                if (row.Count > 0 && used + Tokens.Space2 + width > maxRow)
                {
                    rows.Add(row);
                    row = new List<(Chip, float)>();
                    used = 0;
                }
                used += (row.Count > 0 ? Tokens.Space2 : 0) + width;
                row.Add((chip, width));
                _chips.Add(chip);
            }
            rows.Add(row);

            float y = (rows.Count - 1) * (height + Tokens.Space2) * 0.5f;
            foreach (var line in rows)
            {
                float total = (line.Count - 1) * Tokens.Space2;
                foreach (var (_, width) in line) total += width;
                float x = -total * 0.5f;
                foreach (var (chip, width) in line)
                {
                    chip.Slot = new Vector2(x + width * 0.5f, y);
                    x += width + Tokens.Space2;
                }
                y -= height + Tokens.Space2;
            }
            Apply();
        }

        static Chip AddChip(RectTransform root, RewardCellVM cell, float height, float maxWidth, out float width)
        {
            var w = cell.Reward;
            var bg = Ui.Skinned(root, "Chip", "frame.chip", Tokens.BgPanelOpaque, height * 0.5f);
            UxId.Tag(bg.gameObject, "reward.fly.chip");
            var rt = bg.rectTransform;
            float art = height - 12;
            if (w.IsResource)
                Ui.Place(ResourceIcon.Create(rt, w.Id, art), Ui.MiddleLeft, new Vector2(12, 0), new Vector2(art, art));
            else if (Skin.Sprite(SkinCatalog.SpeciesPortraitPrefix + w.Id) != null)
            {
                // Trứng rồng: hiện luôn chân dung loài sẽ nở.
                var face = Ui.Image(rt, "Art", Color.clear);
                Skin.Apply(face, SkinCatalog.SpeciesPortraitPrefix + w.Id);
                face.preserveAspect = true;
                Ui.Place(face.rectTransform, Ui.MiddleLeft, new Vector2(12, 0), new Vector2(art, art));
            }
            else
            {
                var box = Ui.Image(rt, "Art", Tokens.Placeholder, Tokens.RadiusS);
                Ui.Place(box.rectTransform, Ui.MiddleLeft, new Vector2(12, 0), new Vector2(art, art));
                var initial = Ui.Text(box.rectTransform, "Initial", w.Initial ?? "", Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(initial.rectTransform);
            }
            var label = Ui.Text(rt, "Label", "+" + w.AmountText + " " + w.NameText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            float left = 12 + art + Tokens.Space2;
            width = Mathf.Min(maxWidth, left + label.preferredWidth + 18);
            Ui.Place(rt, Ui.Center, Vector2.zero, new Vector2(width, height));
            Ui.Stretch(label.rectTransform, left, 14);
            return new Chip { Node = rt, Group = bg.gameObject.AddComponent<CanvasGroup>() };
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            if (_time >= FlyEnd + FadeTime)
            {
                Destroy(gameObject);
                return;
            }
            Apply();
        }

        void Apply()
        {
            if (DisplaySettings.ReducedMotion)
            {
                foreach (var c in _chips) c.Node.anchoredPosition = c.Slot;
                _group.alpha = 1f - Mathf.Clamp01((_time - FlyEnd) / FadeTime);
                return;
            }
            float pop = EaseOut(Mathf.Clamp01(_time / PopTime));
            float bump = 0;
            for (int i = 0; i < _chips.Count; i++)
            {
                var c = _chips[i];
                float f = Mathf.Clamp01((_time - FlyStart - i * Stagger) / FlyTime);
                float into = f * f;
                c.Node.anchoredPosition = Vector2.Lerp(Vector2.Lerp(_from, c.Slot, pop), _bagPos, into);
                c.Node.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, pop) * Mathf.Lerp(1f, 0.3f, into));
                c.Group.alpha = Mathf.Min(pop, 1f - Mathf.Clamp01((f - 0.8f) / 0.2f));
                // Túi nảy nhẹ mỗi lần nhận một món.
                float since = _time - FlyStart - i * Stagger - FlyTime;
                if (since > 0 && since < 0.18f) bump = Mathf.Max(bump, Mathf.Sin(since / 0.18f * Mathf.PI));
            }
            _bag.localScale = Vector3.one * (pop * (1f + 0.18f * bump));
            _group.alpha = 1f - Mathf.Clamp01((_time - FlyEnd) / FadeTime);
        }

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

        void OnDestroy()
        {
            if (_current == this) _current = null;
        }
    }
}
