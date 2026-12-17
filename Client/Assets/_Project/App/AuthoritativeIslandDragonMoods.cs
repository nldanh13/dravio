#if UNITY_EDITOR
using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        void BuildDragonBadges(string selectedId = null)
        {
            // Feeding happens with the profile open. Keep just its dragon's
            // reaction visible beside the panel, even when the camera moves.
            if (selectedId != null) _bindings.Add(() =>
            {
                ReserveMapHud();
                ReserveMapControl(_canvas.Panel);
            });

            // Preserve the projection's stable ID order within each priority.
            // HUD, harvest and jobs already occupy their rectangles.
            foreach (var dragon in _islandDragons.OrderBy(d => d.Badge == DragonBadge.None ? int.MaxValue : (int)d.Badge))
            {
                if (selectedId != null && dragon.DragonId != selectedId) continue;
                MoodBubble bubble = null;
                _bindings.Add(() =>
                {
                    var mood = _world.ReadDragonMood(dragon, out var top);
                    if (mood == IslandDragonMood.None || _confirmAction != null)
                    {
                        if (bubble != null && bubble.Root.gameObject.activeSelf) bubble.Root.gameObject.SetActive(false);
                        return;
                    }
                    bubble ??= new MoodBubble(MapMarkerLayer, dragon.DragonId);
                    bubble.Show(mood);
                    PlaceMapMarker(bubble.Root, top, Tokens.TouchGap, bubble.Tip);
                });
            }
        }

        sealed class MoodBubble
        {
            public readonly RectTransform Root, Tip;
            readonly Image _edge, _tail, _icon;
            readonly Text _caption;
            IslandDragonMood _last;

            public MoodBubble(Transform layer, string id)
            {
                Root = Ui.Node("DragonBadge", layer);
                UxId.Tag(Root.gameObject, "auth.map.dragon.status:" + id);
                _tail = Ui.Image(Root, "Pointer", Tokens.BrandPrimary);
                Tip = _tail.rectTransform;
                Tip.sizeDelta = new Vector2(9, 9);
                Tip.localRotation = Quaternion.Euler(0, 0, 45);
                Ui.Stretch(Ui.Image(Root, "Bubble", Tokens.BgPanelOpaque, Tokens.RadiusM).rectTransform);
                _edge = Ui.Ring(Root, "Rim", Tokens.BrandPrimary, Tokens.RadiusM,
                    DisplaySettings.HighContrast ? Tokens.HighContrastStrokeWidth : Tokens.NightStrokeWidth);
                _icon = Ui.Image(Root, "Mood", Color.white);
                _icon.preserveAspect = true;
                Ui.Place(_icon.rectTransform, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(18, 18));
                _caption = Ui.Text(Root, "Status", "", Tokens.TypeCaption, Tokens.TextPrimary,
                    TextAnchor.MiddleLeft, style: FontStyle.Bold);
                _caption.raycastTarget = false;
                Ui.Stretch(_caption.rectTransform, left: 30, right: 10);
            }

            public void Show(IslandDragonMood mood)
            {
                if (mood == _last) return;
                _last = mood;
                var accent = mood switch
                {
                    IslandDragonMood.Sick or IslandDragonMood.Happy => Tokens.DangerText,
                    IslandDragonMood.Sleeping or IslandDragonMood.Resting => Tokens.Info,
                    _ => Tokens.BrandPrimary
                };
                _edge.color = _tail.color = accent;
                var food = mood == IslandDragonMood.Hungry || mood == IslandDragonMood.Eating
                    ? Skin.Sprite("icon.res.food") : null;
                _icon.sprite = food != null ? food : DragonMoodGlyph.Get(mood);
                _icon.color = food != null ? Color.white : accent;
                _caption.text = Loc.Get(IslandDragonMoods.LabelKey(mood));
                Root.sizeDelta = new Vector2(Mathf.Ceil(_caption.preferredWidth) + 40,
                    Mathf.Max(28, Mathf.Ceil(_caption.preferredHeight) + 10));
            }
        }
    }
}
#endif
