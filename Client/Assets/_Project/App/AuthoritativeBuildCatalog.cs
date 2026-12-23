#if UNITY_EDITOR
using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        void BuildCatalog(Transform body, SliceSnapshot snapshot, Func<bool> current)
        {
            Label(body, Loc.Get("ui.build_card.title"), true);
            var cards = LocalBuildCard.Build(snapshot);
            if (cards.Length == 0) { Label(body, T("read_only")); return; }
            // New construction jobs omit their definition in this read model.
            // One recovery action is clearer than seven identical blocked rows.
            if (cards[0].Block == LocalQuoteBlock.UnpublishedConstruction)
            {
                Label(body, Loc.Get("ui.build_card.pending"), id: "auth.build.pending");
                Button(body, Loc.Get("ui.guide.job"), "auth.build.jobs", () =>
                {
                    if (current()) OpenPanel(PanelView.Jobs);
                });
                return;
            }

            var hall = snapshot.Buildings.FirstOrDefault(b => b.DefinitionId == BuildingCatalog.Hq);
            foreach (var card in cards)
            {
                var def = card.Definition;
                string prefix = "auth.build.card:" + def.TypeId;
                var box = BuildingCard(body, "Build_" + def.TypeId);
                var head = Ui.Node("Summary", box);
                Ui.Row(head, Tokens.Space2);
                CatalogPortrait(head, def);
                var info = Ui.Node("Info", head);
                Ui.Column(info, Tokens.Space1);
                Ui.Size(info, flexW: 1);
                string name = def.Name.Get(Loc.Current);
                var title = Ui.Text(info, "Name", name, Tokens.TypeHeading, Tokens.TextPrimary,
                    TextAnchor.UpperLeft, true, FontStyle.Bold);
                UxId.Tag(title.gameObject, prefix + ".name");
                string built = Loc.Format("ui.catalog.built", ("a", N(card.Existing.Length)), ("b", N(card.Limit)));
                Label(info, built + " · " + N(def.Footprint) + " × " + N(def.Footprint), id: prefix + ".slots");
                var level = def.Level(1);
                if (def.Produces != null && level?.RatePerHour > 0 && level.RatePerHour % 1 == 0)
                    Label(info, Loc.Format("ui.build_card.rate", ("n", N((long)level.RatePerHour)),
                        ("res", Loc.Get("res." + def.Produces))), id: prefix + ".rate").color = Tokens.SuccessText;

                if (card.Quote != null)
                {
                    int hq = card.Existing.Length == 0 ? def.UnlockHq : def.SecondInstanceHq;
                    string time = Loc.Format("ui.bld.time", ("t", Fmt.Duration(card.Seconds, Loc.Current)));
                    Label(box, time + " · " + Loc.Format("ui.bld.req_hq", ("n", N(hq))), id: prefix + ".time");
                    PriceRows(box, snapshot, card.Quote, prefix);
                    var choose = Button(box, Loc.Get(card.Affordable ? "ui.build_card.site" : "ui.build_card.preview"),
                        "auth.build.definition:" + def.TypeId, () =>
                        {
                            if (current()) StartBuildDraft(snapshot, def.TypeId, layoutOnly: !card.Affordable);
                        }, card.Affordable);
                    BindEnabled(choose, box, () => current() ? null : T("read_only"));
                    if (card.Affordable)
                    {
                        var preview = Button(box, Loc.Get("ui.layout_preview.title"), "auth.build.preview:" + def.TypeId,
                            () => { if (current()) StartBuildDraft(snapshot, def.TypeId, layoutOnly: true); });
                        BindEnabled(preview, box, () => current() ? null : T("read_only"));
                    }
                    continue;
                }

                if (card.RequiredHq > 0)
                {
                    string key = card.Existing.Length > 0 ? "ui.build_card.second" : "ui.build_card.unlock";
                    Label(box, Loc.Format(key, ("n", N(card.RequiredHq))), id: prefix + ".gate").color = Tokens.BrandPrimary;
                    if (hall != null)
                        Button(box, T("visit_hq"), prefix + ".hq", () =>
                        {
                            if (current()) Select("building", hall.Id);
                        });
                }
                else Label(box, Loc.Get(card.Block == LocalQuoteBlock.InstanceLimit ?
                    "ui.catalog.full" : "ui.local_p1.quote." + card.Block), id: prefix + ".gate");

                foreach (var row in card.Existing)
                {
                    string label = Loc.Get("ui.local_p1.view_building");
                    if (card.Existing.Length > 1) label += " · (" + N(row.X) + ", " + N(row.Y) + ")";
                    Button(box, label, prefix + ".existing:" + row.Id, () =>
                    {
                        if (current()) Select("building", row.Id);
                    });
                }
            }
        }

        static void CatalogPortrait(Transform head, BuildingDef def)
        {
            const float size = 92;
            var frame = Ui.Image(head, "Portrait", Tokens.BgPanelOpaque, Tokens.RadiusM).rectTransform;
            Ui.Size(frame, width: size, height: size);
            var miniature = BuildingMiniature.Get(def.TypeId, def.Footprint);
            if (miniature != null)
            {
                var image = Ui.Image(frame, "Miniature", Color.white);
                image.sprite = miniature;
                image.preserveAspect = true;
                Ui.Stretch(image.rectTransform, 3, 3, 3, 3);
                return;
            }
            // Only a type without its own island mesh reaches this point; never
            // draw the default cottage as if it represented that building.
            var icon = ResourceIcon.Create(frame, def.Produces ?? "crystal", size * .65f);
            Ui.Place(icon, Ui.Center, Vector2.zero, Vector2.one * (size * .65f));
        }
    }
}
#endif
