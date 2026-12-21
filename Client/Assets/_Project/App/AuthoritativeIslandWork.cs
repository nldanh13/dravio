#if UNITY_EDITOR
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        // _kind/_id remain the entry point. We only retain the other end of
        // the visit. Neither a pairing nor a route is written to a save file.
        string _workChoice;
        bool _workRouteFailed;

        bool CanVisit(SliceSnapshot read) => OwnsSurface && _panelOpen && _confirmAction == null &&
            _ctx.GameState.CanWrite && !_ctx.Bus.LocalBusy && !_ctx.Bus.BattlePending &&
            read?.ServerReady == true && read.ConfigVersion == 1 && read.CompletedSteps?.Length == 11 &&
            SameCheckpoint(_shown, read);

        bool CurrentVisit(SliceSnapshot read) => CanVisit(read) && SameCheckpoint(read, _ctx.GameState.Snapshot);

        void WorkEntry(Transform body, SliceSnapshot snapshot, string kind, string id)
        {
            if (snapshot.ConfigVersion != 1) return;
            if (kind == "building" && !LocalProductionOverview.Build(snapshot).Any(c => c.Row.Id == id)) return;
            var button = Button(body, Loc.Get("ui.work.open"), "auth.work.open", () =>
            {
                if (_kind != kind || _id != id || !CurrentVisit(snapshot)) return;
                ClearWork();
                OpenPanel(PanelView.Work);
                FrameChoices(snapshot);
            });
            bool enabled = CanVisit(snapshot);
            button.SetEnabled(enabled, enabled ? null : BusyReason() ?? T("read_only"));
        }

        void ClearWork()
        {
            _world?.StopWorkPreview();
            _workChoice = null;
            _workRouteFailed = false;
        }

        void ReconcileWork(SliceSnapshot snapshot)
        {
            _world?.StopWorkPreview();
            _workRouteFailed = false;
            if (_workChoice == null) return;
            if (_kind == "dragon" ? !snapshot.Buildings.Any(b => b.Id == _workChoice)
                : !snapshot.ActiveDragons.Any(d => d.Id == _workChoice)) _workChoice = null;
        }

        void BackFromWork()
        {
            if (_workChoice != null)
            {
                ClearWork();
                OpenPanel(PanelView.Work);
                if (CanVisit(_shown)) FrameChoices(_shown);
            }
            else Select(_kind, _id);
        }

        void FrameChoices(SliceSnapshot read)
        {
            var targets = _kind == "dragon"
                ? LocalProductionOverview.Build(read).Select(c => _world.CenterOf(c.Row.Id))
                : _islandDragons.Select(d => _world.DragonTop(d.DragonId));
            var points = targets.Where(p => p.HasValue).Select(p => p.Value).ToArray();
            if (points.Length == 0) return;
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) bounds.Encapsulate(point);
            _world.FrameWorkChoices(new Vector3(bounds.center.x, 0, bounds.center.z));
        }

        void ReserveWorkHud()
        {
            ReserveMapHud();
            ReserveMapControl(_canvas.Panel);
        }

        void ChoiceMarker(SliceSnapshot read, string id, string resource = null)
        {
            bool producer = resource != null;
            var button = Button(MapMarkerLayer, Loc.Get("ui.work.choose"), "auth.work.map:" + id, () =>
            {
                if (InputEnabled && _workChoice == null) ChooseWork(read, id);
            });
            var marker = (RectTransform)button.transform;
            var tip = StyleMapMarker(button);
            float left = producer ? 39 : 12;
            float width = Mathf.Ceil(button.Label.preferredWidth) + 2;
            float height = Mathf.Max(Tokens.TouchMin, Ui.TextHeight(button.Label, width) + 12);
            marker.sizeDelta = new Vector2(left + width + 12, height);
            Ui.Place(button.Label.rectTransform, Ui.MiddleLeft, new Vector2(left, 0), new Vector2(width, height));
            if (producer)
                Ui.Place(ResourceIcon.Create(marker, resource, 24), Ui.MiddleLeft, new Vector2(9, 0), new Vector2(24, 24));
            _bindings.Add(() =>
            {
                Vector3? point = producer ? _world.TopOf(id) : _world.DragonTop(id);
                PlaceMapMarker(marker, InputEnabled ? point : null, Tokens.TouchGap, tip);
            });
        }

        void ChooseWork(SliceSnapshot read, string id)
        {
            if (_panelView != PanelView.Work || id == null || !CurrentVisit(read) || _world.WorkPreviewActive) return;
            if (_kind == "dragon" ? !LocalProductionOverview.Build(read).Any(c => c.Row.Id == id)
                : !read.ActiveDragons.Any(d => d.Id == id)) return;
            _workChoice = id;
            _workRouteFailed = false;
            OpenPanel(PanelView.Work);
        }

        void PickWork(Vector2 screen)
        {
            if (_workChoice == null && Screen.safeArea.Contains(screen))
                ChooseWork(_shown, _kind == "dragon" ? _world.Pick(screen) : _world.PickDragon(screen));
        }

        static string WorkBlockText(WorkPreviewBlock reason)
        {
            string key = "ui.work.block." + reason;
            if (reason != WorkPreviewBlock.Hungry && reason != WorkPreviewBlock.Tired) return Loc.Get(key);
            var rules = P1Rules.Default;
            return Loc.Format(key, ("n", Fmt.Percent(reason == WorkPreviewBlock.Hungry
                ? rules.HungerNormalMin : rules.EnergyStopBelow, Loc.Current)));
        }

        string WorkerName(SliceSnapshot read, SliceSnapshot.DragonRow dragon) =>
            LevelName(SpeciesName(read, dragon.SpeciesId), dragon.Level) + " · " +
                AuthoritativeIslandPresentation.Age(dragon.Age, Loc.Current);

        string SiteName(SliceSnapshot read, SliceSnapshot.BuildingRow row)
        {
            string title = LevelName(BuildingName(read, row), row.Level);
            return read.Buildings.Count(b => b.DefinitionId == row.DefinitionId) > 1
                ? title + " · (" + N(row.X) + ", " + N(row.Y) + ")" : title;
        }

        void BuildWork(Transform body, SliceSnapshot read)
        {
            bool fromDragon = _kind == "dragon";
            var sites = LocalProductionOverview.Build(read);
            var site = sites.FirstOrDefault(s => s.Row.Id == (fromDragon ? _workChoice : _id));
            var dragon = read.ActiveDragons.FirstOrDefault(d => d.Id == (fromDragon ? _id : _workChoice));
            if (!CanVisit(read))
            {
                Label(body, BusyReason() ?? T("read_only"));
                return;
            }
            if (_workChoice == null)
            {
                Label(body, Loc.Get(fromDragon ? "ui.work.sites" : "ui.work.dragons"), true);
                Label(body, Loc.Get("ui.work.hint"));
                _bindings.Add(ReserveWorkHud);
                if (fromDragon)
                {
                    if (dragon != null) Label(body, WorkerName(read, dragon));
                    if (sites.Length == 0) Label(body, Loc.Get("ui.work.empty"));
                    foreach (var option in sites)
                    {
                        ChoiceMarker(read, option.Row.Id, option.Row.BufferResource);
                        var box = BuildingCard(body, "WorkSite");
                        var line = Ui.Node("Storage", box);
                        Ui.Row(line, Tokens.Space2);
                        Ui.Size(ResourceIcon.Create(line, option.Row.BufferResource, 28), width: 28, height: 28);
                        var stock = option.Production;
                        Label(line, N(stock.Amount) + " / " + N(stock.Capacity) + " · " +
                            Loc.Format("ui.bld.rate_value", ("n", N(stock.BasePerHour))));
                        Ui.Size(ProductionBar(box, stock, 7), height: 7, flexW: 1);
                        Button(box, SiteName(read, option.Row), "auth.work.site:" + option.Row.Id,
                            () => ChooseWork(read, option.Row.Id));
                    }
                }
                else
                {
                    if (site != null) Label(body, SiteName(read, site.Row));
                    if (read.ActiveDragons.Length == 0) Label(body, Loc.Get("ui.work.none"));
                    foreach (var option in read.ActiveDragons)
                    {
                        if (_world.DragonTop(option.Id).HasValue) ChoiceMarker(read, option.Id);
                        var info = LocalDragonWork.Inspect(read, option);
                        string note = info?.Block == WorkPreviewBlock.None ? info.Potential(Loc.Current)
                            : WorkBlockText(info?.Block ?? WorkPreviewBlock.Unavailable);
                        Button(body, WorkerName(read, option) + "\n" + note, "auth.work.dragon:" + option.Id,
                            () => ChooseWork(read, option.Id));
                    }
                }
                Button(body, Loc.Get("ui.btn.back"), "auth.work.back", BackFromWork);
                return;
            }

            if (site == null || dragon == null)
                Label(body, WorkBlockText(WorkPreviewBlock.Unavailable));
            else BuildWorkPair(body, read, site, dragon);
            Button(body, Loc.Get(fromDragon ? "ui.work.change_site" : "ui.work.change_dragon"),
                "auth.work.change", BackFromWork);
        }

        void BuildWorkPair(Transform body, SliceSnapshot read, LocalProductionOverview site, SliceSnapshot.DragonRow dragon)
        {
            var row = site.Row;
            var info = LocalDragonWork.Inspect(read, dragon);
            Label(body, SiteName(read, row), true);
            bool directCollectShown = BuildCourierChoice(body, read, site, dragon);
            var box = BuildingCard(body, "WorkPreview");
            Label(box, WorkerName(read, dragon)).color = Tokens.TextPrimary;
            if (info != null)
            {
                var reference = Label(box, info.Potential(Loc.Current), id: "auth.work.potential");
                reference.color = Tokens.BrandPrimary;
                Ui.Bold(reference);
                Label(box, LocalDragonWork.Vitals(dragon, Loc.Current));
            }
            Label(box, Loc.Get("ui.work.scope"), id: "auth.work.scope");
            var block = info?.At(site) ?? WorkPreviewBlock.Unavailable;
            if (block != WorkPreviewBlock.None)
            {
                Label(box, WorkBlockText(block), id: "auth.work.block");
                if (block == WorkPreviewBlock.Hungry || block == WorkPreviewBlock.Tired)
                    Button(box, Loc.Get("ui.work.care"), "auth.work.care", () => Select("dragon", dragon.Id));
            }
            else if (_world.WorkPreviewActive)
            {
                BuildVisitMarker(dragon.Id, row.BufferResource);
                Button(box, Loc.Get("ui.work.stop"), "auth.work.stop", () =>
                {
                    _world.StopWorkPreview();
                    Invalidate();
                });
            }
            else if (_workRouteFailed || LocalDragonVisit.Plan(read, _islandDragons, dragon.Id,
                row.Id, _showLandscape ? _garden : null) == null)
            {
                if (!directCollectShown) Label(box, Loc.Get("ui.work.no_path"), id: "auth.work.block");
            }
            else Button(box, Loc.Get("ui.work.start"), "auth.work.start", () =>
            {
                if (!CurrentVisit(read) || _world.WorkPreviewActive) return;
                _workRouteFailed = !_world.StartWorkPreview(read, dragon.Id, row.Id, _showLandscape ? _garden : null);
                Invalidate(true);
            }, true);

            // Collection stays a distinct explicit action, independent of the
            // visit. Never put a dragon, bonus, elapsed time or amount on wire.
            var production = BuildingCard(body, "PublishedProduction");
            BuildProductionDetails(production, read, row);
            if (!site.Production.Full)
                Label(production, Loc.Format("ui.work.room", ("n", N(site.Room)), ("resource", Loc.Get("res." + row.BufferResource))));
            if (!directCollectShown && _ctx.Bus.LocalP1Available && site.HasStoredUnits)
                DirectWorkCollect(production, read, row);
        }

        void DirectWorkCollect(Transform body, SliceSnapshot read, SliceSnapshot.BuildingRow row,
            string label = "ui.local_p1.collect")
        {
            CommandButton(body, read, LocalP1Command.At(read, LocalP1Action.CollectBuilding, row.Id),
                Loc.Get(label) + " · " + N(row.BufferAmount) + " " + Loc.Get("res." + row.BufferResource),
                "auth.work.collect", false);
        }

        void BuildVisitMarker(string dragon, string resource)
        {
            var marker = Ui.Node("Visiting", MapMarkerLayer);
            UxId.Tag(marker.gameObject, "auth.work.marker");
            Ui.Stretch(Ui.Image(marker, "Backing", Tokens.BgPanelOpaque, Tokens.RadiusM).rectTransform);
            Ui.Ring(marker, "Edge", Tokens.BrandPrimary, Tokens.RadiusM, 1);
            Ui.Place(ResourceIcon.Create(marker, resource, 22), Ui.MiddleLeft, new Vector2(7, 0), new Vector2(22, 22));
            var title = Ui.Text(marker, "Visit", Loc.Get("ui.work.on_site"), Tokens.TypeCaption,
                Tokens.TextPrimary, TextAnchor.MiddleLeft, style: FontStyle.Bold);
            Ui.Stretch(title.rectTransform, left: 34, right: 8);
            marker.sizeDelta = new Vector2(Mathf.Ceil(title.preferredWidth) + 42, Mathf.Max(34, title.preferredHeight + 10));
            _bindings.Add(() =>
            {
                ReserveWorkHud();
                PlaceMapMarker(marker, _world.WorkPreviewOnSite ? _world.DragonTop(dragon) : null);
            });
        }
    }
}
#endif
