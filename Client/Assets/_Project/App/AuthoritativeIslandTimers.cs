#if UNITY_EDITOR
using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        readonly LocalBuildTimeline _timeline = new LocalBuildTimeline();

        string JobTitle(SliceSnapshot read, SliceSnapshot.JobRow job) =>
            AuthoritativeIslandPresentation.JobKind(job.Kind, Loc.Current) + " · " +
            _timeline.Target(read, job, Loc.Current);

        // Use the same trusted sample for a dock card and its world marker.
        // Rebinding a card (including measuring text) is unnecessary between ticks.
        void BindJobTimer(BuilderSlotView card, JobSlotVM model, SliceSnapshot.JobRow row)
        {
            long previous = -1;
            IslandJobTiming status = IslandJobTiming.Unknown;
            void UpdateTimer()
            {
                var now = ServerNow;
                var next = AuthoritativeIslandPresentation.Timing(row, now, out var remaining);
                bool hasFill = _timeline.TryFill(row, now, out var fill);
                if (previous == remaining && status == next && hasFill == model.HasProgress) return;
                previous = remaining;
                status = next;
                model.RemainingSeconds = remaining;
                model.DetailText = AuthoritativeIslandPresentation.JobTime(row, now, Loc.Current);
                model.HasProgress = hasFill;
                model.Progress01 = fill;
                card.Bind(model);
            }
            UpdateTimer();
            _bindings.Add(UpdateTimer);
        }

        void BuildUpgradeMarkers(SliceSnapshot read)
        {
            if (!read.ServerReady || read.CompletedSteps.Length != 11) return;
            foreach (var row in read.Jobs.OrderBy(j => j.Id, StringComparer.Ordinal))
            {
                if (row.Kind != "build" || row.State != "started" || !row.HasEndAt ||
                    !_visibleBuildings.Any(b => b.Busy && b.BuildingId == row.TargetId)) continue;
                var button = Button(MapMarkerLayer, "", "auth.map.upgrade:" + row.Id, () =>
                {
                    if (InputEnabled && !_panelOpen && !_ctx.Bus.LocalBusy && !_ctx.Bus.BattlePending &&
                        SameCheckpoint(read, _ctx.GameState.Snapshot)) Select("job", row.Id);
                });
                var marker = (RectTransform)button.transform;
                var tip = StyleMapMarker(button);
                _harvestMarkers.TryGetValue(row.TargetId, out var harvest);
                var icon = Ui.Image(marker, "Hammer", Color.white);
                icon.sprite = Skin.Sprite("icon.hud.build") ?? SpriteFactory.HudIcon("build");
                icon.preserveAspect = true;
                var label = button.Label;
                label.fontStyle = FontStyle.Bold;
                var bar = Ui.Bar(marker, "TimeWindow", Tokens.BrandPrimary, 4);
                long previous = -1;
                bool hadFill = false;
                _bindings.Add(() =>
                {
                    var now = ServerNow;
                    var status = AuthoritativeIslandPresentation.Timing(row, now, out var seconds);
                    if (status != IslandJobTiming.Running && status != IslandJobTiming.AwaitServer)
                    {
                        if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                        return;
                    }
                    bool hasFill = _timeline.TryFill(row, now, out var fraction);
                    if (seconds != previous || hasFill != hadFill)
                    {
                        previous = seconds;
                        hadFill = hasFill;
                        label.text = seconds > 0 ? Fmt.Countdown(seconds, Loc.Current) : Loc.Get("ui.local_p1.waiting_read");
                        float width = Mathf.Max(52, Mathf.Ceil(label.preferredWidth) + 2);
                        float height = Ui.TextHeight(label, width);
                        float lift = hasFill ? 3 : 0;
                        marker.sizeDelta = new Vector2(width + 48, Mathf.Max(Tokens.TouchMin, height + 16 + 2 * lift));
                        Ui.Place(icon.rectTransform, Ui.MiddleLeft, new Vector2(10, lift), new Vector2(24, 24));
                        Ui.Place(label.rectTransform, Ui.MiddleLeft, new Vector2(36, lift), new Vector2(width, height));
                        bar.gameObject.SetActive(hasFill);
                        Ui.Place((RectTransform)bar.transform, Ui.BottomCenter, new Vector2(0, 6), new Vector2(width + 24, 4));
                        if (hasFill) bar.Set(fraction);
                    }
                    PlaceMapMarker(marker, _world.TopOf(row.TargetId), Tokens.TouchGap, tip, harvest);
                });
            }
        }
    }
}
#endif
