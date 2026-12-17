#if UNITY_EDITOR
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        // UI_quest_track is local navigation. Retain only a lifetime milestone
        // ID in this session. Recompute the destination on each fresh read.
        string _trackedQuest;
        LocalQuestGuide _questRoute;
        bool _historyOpen;

        void ResetQuestGuide()
        {
            _trackedQuest = null;
            _questRoute = null;
            _historyOpen = false;
        }

        bool CanGuide(SliceSnapshot read) => OwnsSurface && _confirmAction == null &&
            _ctx.Bus.LocalP1Available && !_ctx.Bus.LocalBusy && !_ctx.Bus.BattlePending &&
            _ctx.GameState.CanWrite && read?.ServerReady == true && read.ConfigVersion == 1 &&
            read.CompletedSteps?.Length == 11 && SameCheckpoint(read, _ctx.GameState.Snapshot);

        string DestinationName(SliceSnapshot read, LocalQuestGuide route)
        {
            switch (route.Destination)
            {
                case LocalQuestDestination.Jobs: return Loc.Get("ui.guide.job");
                case LocalQuestDestination.Build:
                    return Loc.Format("ui.guide.build", ("name", BuildingCatalog.P1.Get(route.TargetId).Name.Get(Loc.Current)));
                case LocalQuestDestination.Feed:
                    var dragon = read.ActiveDragons.First(d => d.Id == route.TargetId);
                    return Loc.Format("ui.guide.focus", ("name", SpeciesName(read, dragon.SpeciesId)));
                default:
                    var building = read.Buildings.First(b => b.Id == route.TargetId);
                    return Loc.Format("ui.guide.focus", ("name", BuildingName(read, building)));
            }
        }

        void GoToQuest(SliceSnapshot read, LocalQuestGuide route)
        {
            if (!CanGuide(read) || !SameCheckpoint(_shown, read)) return;
            var current = LocalQuestGuide.Build(_ctx.GameState.Snapshot).FirstOrDefault(g => g.Quest.Id == route.Quest.Id);
            if (current == null || current.Destination != route.Destination || current.TargetId != route.TargetId) return;
            _trackedQuest = current.Quest.Id;
            switch (current.Destination)
            {
                case LocalQuestDestination.Build: StartBuildDraft(read, current.TargetId); break;
                case LocalQuestDestination.Jobs: Select("job", current.TargetId); break;
                case LocalQuestDestination.Feed: Select("dragon", current.TargetId); break;
                default: Select("building", current.TargetId); break;
            }
        }

        void GuideButton(Transform parent, SliceSnapshot read, LocalQuestGuide route)
        {
            Button(parent, DestinationName(read, route), "auth.guide.go:" + route.Quest.Id,
                () => GoToQuest(read, route));
        }

        bool BuildQuestDock(SliceSnapshot read)
        {
            _questRoute = null;
            if (_trackedQuest == null || !CanGuide(read)) return false;
            var card = LocalQuestPresentation.Build(read, Loc.Current)
                .FirstOrDefault(c => c.QuestId == _trackedQuest && c.PeriodId == "lifetime");
            var route = LocalQuestGuide.Build(read).FirstOrDefault(g => g.Quest.Id == _trackedQuest);
            if (card?.Group == LocalQuestGroup.Claimed || (card == null && route == null))
            {
                _trackedQuest = null;
                return false;
            }
            _questRoute = route;
            var title = card?.Title ?? route.Quest.Name?.Get(Loc.Current);
            var action = card?.Claim != null ? Loc.Get("ui.guide.reward") :
                route != null ? DestinationName(read, route) : Loc.Get("ui.hud.side.quest");
            if (card?.Fill01 != null) action = card.Progress + " · " + action;
            var button = Button(_canvas.Jobs, title + "\n" + action, "auth.guide.dock", () =>
            {
                if (_panelOpen || !InputEnabled || !CanGuide(read)) return;
                if (route == null) NavigateHud("quest");
                else GoToQuest(read, route);
            });
            if (card?.Fill01 != null)
            {
                var bar = Ui.Bar(button.transform, "Progress", card.Claim == null ? Tokens.Info : Tokens.SuccessText, 4);
                Ui.Place((RectTransform)bar.transform, Ui.BottomCenter, new Vector2(0, 4), new Vector2(0, 4));
                var rt = (RectTransform)bar.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.right;
                rt.sizeDelta = new Vector2(-28, 4);
                bar.Set(card.Fill01.Value);
            }
            return true;
        }

        void BuildQuestMarker(SliceSnapshot read)
        {
            var route = _questRoute;
            if (route == null || route.Destination == LocalQuestDestination.Build) return;
            bool dragon = route.Destination == LocalQuestDestination.Feed;
            string target = route.Destination == LocalQuestDestination.Jobs ?
                read.Jobs.FirstOrDefault(j => j.Id == route.TargetId)?.TargetId : route.TargetId;
            if (string.IsNullOrEmpty(target)) return;
            var button = Button(MapMarkerLayer, "", "auth.guide.marker", () =>
            {
                if (!_panelOpen && InputEnabled) GoToQuest(read, route);
            });
            var marker = (RectTransform)button.transform;
            var tip = StyleMapMarker(button);
            marker.sizeDelta = Vector2.one * Tokens.TouchMin;
            var icon = Ui.Image(marker, "Quest", Color.white);
            icon.sprite = Skin.Sprite("icon.hud.quest") ?? SpriteFactory.HudIcon("quest");
            icon.preserveAspect = true;
            Ui.Stretch(icon.rectTransform, 8, 8, 8, 8);
            _harvestMarkers.TryGetValue(target, out var partner);
            _bindings.Add(() =>
            {
                var point = dragon ? _world.DragonTop(target) : _world.TopOf(target);
                PlaceMapMarker(marker, InputEnabled ? point : null, Tokens.TouchGap, tip, partner);
            });
        }
    }
}
#endif
