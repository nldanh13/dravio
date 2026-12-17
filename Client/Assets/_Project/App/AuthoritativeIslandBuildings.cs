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
        void BuildBuildingList(Transform body, SliceSnapshot snapshot)
        {
            Label(body, T("buildings"), true);
            if (snapshot.Buildings.Length == 0) Label(body, T("no_buildings"));
            foreach (var row in snapshot.Buildings)
                Button(body, SelectedLabel("building", row.Id, LevelName(BuildingName(snapshot, row), row.Level) + " · (" +
                    N(row.X) + ", " + N(row.Y) + ")"), "auth.select.building:" + row.Id, () => Select("building", row.Id));
        }

        void BuildBuilding(Transform body, SliceSnapshot snapshot, SliceSnapshot.BuildingRow row)
        {
            if (row == null) return;
            Label(body, LevelName(BuildingName(snapshot, row), row.Level), true, "auth.building.title");
            if (!AuthoritativeIslandProjection.TryBuilding(snapshot, row, Loc.Current, out _)) Label(body, T("unknown_model"));
            bool complete = snapshot.CompletedSteps.Length == 11;
            if (row.DefinitionId == "BLD_003") HatchEntry(body, snapshot, "nest");
            if (LocalConstructionPresentation.IsProducer(snapshot, row))
            {
                var box = BuildingCard(body, "ProductionCard");
                BuildProductionDetails(box, snapshot, row);
                if (complete)
                {
                    CommandButton(box, snapshot, LocalP1Command.At(snapshot, LocalP1Action.CollectBuilding, row.Id),
                        Loc.Get("ui.local_p1.collect"), "auth.building.collect", false);
                    WorkEntry(box, snapshot, "building", row.Id);
                }
            }

            foreach (var job in snapshot.Jobs.Where(j => j.TargetId == row.Id))
            {
                var button = Button(body, "", "auth.building.job:" + job.Id, () => Select("job", job.Id));
                BindLabel(button, () => Loc.Get("ui.local_p1.view_job") + " · " + AuthoritativeIslandPresentation.JobTime(job, ServerNow, Loc.Current));
            }
            if (complete) BuildUpgrade(body, snapshot, row);
            Label(body, Loc.Format("ui.auth_island.anchor", ("x", N(row.X)), ("y", N(row.Y)), ("r", N(row.Rotation))));
        }

        static RectTransform BuildingCard(Transform parent, string name)
        {
            var box = Ui.Image(parent, name, Tokens.BgRaised, Tokens.RadiusM).rectTransform;
            Ui.Column(box, Tokens.Space1).padding = new RectOffset(12, 12, 10, 10);
            return box;
        }

        void BuildUpgrade(Transform body, SliceSnapshot snapshot, SliceSnapshot.BuildingRow row)
        {
            var command = LocalP1Command.At(snapshot, LocalP1Action.UpgradeBuilding, row.Id);
            if (command.Check(snapshot, true) == LocalP1Block.BusyTarget) return;
            if (snapshot.ConfigVersion == 1 && !string.IsNullOrEmpty(row.DefinitionId) &&
                BuildingCatalog.P1.Get(row.DefinitionId)?.MaxLevel == row.Level)
            {
                Label(body, Loc.Get("ui.bld.max"));
                return;
            }
            var box = BuildingCard(body, "UpgradeCard");
            var preview = LocalUpgradePreview.Build(snapshot, command, Loc.Current);
            if (preview?.RequiredHq > 0)
            {
                Label(box, Loc.Format("ui.auth_island.upgrade_hq", ("n", N(preview.RequiredHq))), id: "auth.upgrade.gate");
                var hall = snapshot.Buildings.FirstOrDefault(b => b.DefinitionId == BuildingCatalog.Hq);
                if (hall != null) Button(box, T("visit_hq"), "auth.upgrade.hq", () => Select("building", hall.Id));
                return;
            }
            if (preview?.Quote != null)
            {
                UpgradeDetails(box, preview, "auth.upgrade");
                PriceRows(box, snapshot, preview.Quote, "auth.upgrade");
            }
            CommandButton(box, snapshot, command, Loc.Format("ui.local_p1.upgrade", ("n", N(row.Level + 1))),
                "auth.building.upgrade.review", true);
        }

        void UpgradeDetails(Transform parent, LocalUpgradePreview preview, string prefix, bool confirming = false)
        {
            string duration = Fmt.Duration(preview.Seconds, Loc.Current);
            var title = Label(parent, confirming ? Loc.Format("ui.bld.time", ("t", duration)) :
                Loc.Format("ui.auth_island.next_level", ("n", N(preview.Quote.TargetLevel)), ("t", duration)), id: prefix + ".time");
            Ui.Bold(title);
            title.color = Tokens.BrandPrimary;
            for (int i = 0; i < preview.Changes.Length; i++)
                Label(parent, preview.Changes[i], id: prefix + ".change." + i).color = Tokens.SuccessText;
        }

        void PriceRows(Transform parent, SliceSnapshot snapshot, LocalBuildingQuote quote, string prefix)
        {
            if (quote.Cost.Count == 0) Label(parent, Loc.Get("ui.local_p1.free"));
            foreach (var cost in LocalConstructionPresentation.Costs(snapshot, quote))
            {
                var line = Ui.Node("Price", parent);
                Ui.Row(line, Tokens.Space2);
                Ui.Size(ResourceIcon.Create(line, cost.Resource, 28), width: 28, height: 28);
                string status = cost.Known && !cost.Enough
                    ? Loc.Format("ui.auth_island.missing", ("n", N(cost.Needed - cost.Available)))
                    : Loc.Format("ui.auth_island.spendable", ("n", cost.Known ? N(cost.Available) : T("value_unavailable")));
                var text = Label(line, Loc.Format("ui.auth_island.price", ("n", N(cost.Needed)),
                    ("res", Loc.Get("res." + cost.Resource)), ("status", status)), id: prefix + ".price." + cost.Resource);
                text.color = cost.Enough ? Tokens.TextPrimary : Tokens.DangerText;
            }
        }
    }
}
#endif
