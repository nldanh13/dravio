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
using UnityEngine;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        void DragonVitals(Transform body, SliceSnapshot snapshot, SliceSnapshot.DragonRow dragon)
        {
            var card = Ui.Image(body, "DragonVitals", Tokens.BgPanelOpaque, Tokens.RadiusM).rectTransform;
            Ui.Column(card, Tokens.Space1).padding = new RectOffset(12, 12, 10, 12);
            Label(card, AuthoritativeIslandPresentation.Age(dragon.Age, Loc.Current) + " · " +
                AuthoritativeIslandPresentation.Activity(dragon.Activity, Loc.Current)).color = Tokens.TextPrimary;

            var rules = P1Rules.Default;
            void Meter(string stat, int value, Color fill, params int[] thresholds)
            {
                bool known = value >= 0 && value <= 100000;
                bool useRules = known && snapshot.ConfigVersion == 1;
                int minimum = thresholds[thresholds.Length - 1];
                bool low = useRules && value < minimum * 1000;
                string number = useRules ? LocalDragonWork.Meter(value, minimum, Loc.Current) :
                    AuthoritativeIslandPresentation.Stat(value, Loc.Current);
                Label(card, Loc.Format("ui.auth_island.dragon_" + stat, ("n", number)) +
                    (low ? " · " + Loc.Get("ui.local_care.low") : ""), id: "auth.care.stat." + stat);
                if (!known) return;
                var bar = Ui.Bar(card, stat, low ? Tokens.Warning : fill, 10);
                Ui.Size(bar, height: 10, flexW: 1);
                bar.Set(value / 100000f);
                if (useRules) bar.SetThresholds(thresholds);
                UxId.Tag(bar.gameObject, "auth.care.bar." + stat);
            }
            Meter("satiety", dragon.SatietyMilli, Tokens.BrandPrimary, rules.HungerStarvingMax + 1, rules.HungerNormalMin);
            Meter("energy", dragon.EnergyMilli, Tokens.Info, rules.EnergyStopBelow);
            Meter("health", dragon.HealthMilli, Tokens.SuccessBg, rules.HealthLowBelow);
        }

        void BuildCare(Transform body, SliceSnapshot snapshot, SliceSnapshot.DragonRow dragon)
        {
            var heading = Ui.Node("Feed", body);
            Ui.Row(heading, Tokens.Space2);
            Ui.Size(ResourceIcon.Create(heading, "food", 32), width: 32, height: 32);
            Label(heading, Loc.Get("ui.local_care.title"), true);
            var wallet = new LocalFeedBudget(snapshot, 0);
            Label(body, Loc.Format("ui.local_care.available", ("n", wallet.Available.HasValue ? N(wallet.Available.Value) : T("value_unavailable"))));
            Label(body, Loc.Get("ui.local_care.quantity"));

            bool CanEdit() => _ctx.GameState.CanWrite && !_ctx.Bus.LocalBusy && _ctx.Bus.LocalP1Available &&
                SameCheckpoint(snapshot, _ctx.GameState.Snapshot);

            LocalP1Block Check(string text, out LocalP1Command command)
            {
                var block = LocalDragonCarePresentation.Draft(snapshot, dragon.Id, text, out command);
                return block == LocalP1Block.None ? _ctx.Bus.LocalP1Block(command) : block;
            }

            // BuildView replaces this panel on checkpoint, connection or
            // pending changes. Always recheck the live gate on dispatch too.
            Action update = null;
            var field = Input(body, _feedQuantity, "auth.care.quantity", 24, value =>
            {
                if (!CanEdit()) return;
                _feedQuantity = value;
                update?.Invoke();
            });
            field.interactable = CanEdit();
            var row = Ui.Node("Portions", body);
            Ui.WrapRow(row, Tokens.TouchGap);
            var portions = new[] { "1", "10", "50" };
            var buttons = new UiButton[portions.Length];
            for (int i = 0; i < portions.Length; i++)
            {
                string portion = portions[i];
                var button = Button(row, portion, "auth.care.portion:" + portion, () =>
                {
                    if (Check(portion, out _) != LocalP1Block.None) return;
                    field.text = portion;
                });
                Ui.FitWidth(button, 84);
                var gate = Check(portion, out _);
                if (gate != LocalP1Block.None) button.SetEnabled(false, Loc.Get("ui.local_p1.block." + gate));
                buttons[i] = button;
            }

            var quantity = Label(body, "", id: "auth.care.cost");
            var remaining = Label(body, "", id: "auth.care.remaining");
            var reason = Label(body, "", id: "auth.care.reason");
            var source = LocalProductionOverview.Build(snapshot, "food").FirstOrDefault(p => p.HasStoredUnits);
            UiButton visit = null;
            if (source != null)
                visit = Button(body, Loc.Get("ui.local_p1.view_building") + " · " + BuildingName(snapshot, source.Row),
                    "auth.care.source", () =>
                    {
                        if (CanEdit()) Select("building", source.Row.Id);
                    });
            var review = Button(body, Loc.Get("ui.local_care.review"), "auth.care.review", () =>
            {
                if (Check(_feedQuantity, out var command) == LocalP1Block.None) Review(snapshot, command);
            }, true);
            update = () =>
            {
                var block = Check(_feedQuantity, out var command);
                var budget = new LocalFeedBudget(snapshot, command?.FoodQuantity ?? 0);
                for (int i = 0; i < portions.Length; i++) buttons[i].SetSelected(_feedQuantity == portions[i]);
                quantity.text = command == null ? "" : Loc.Format("ui.local_care.cost", ("n", N(command.FoodQuantity)));
                quantity.gameObject.SetActive(command != null);
                remaining.text = budget.Remaining.HasValue ? Loc.Format("ui.local_care.after", ("n", N(budget.Remaining.Value))) : "";
                remaining.gameObject.SetActive(budget.Remaining.HasValue);
                bool shortfall = block == LocalP1Block.InsufficientFood && budget.Shortage.HasValue;
                string blocked = shortfall ? Loc.Format("ui.local_care.short", ("n", N(budget.Shortage.Value))) :
                    block == LocalP1Block.None ? null : Loc.Get("ui.local_p1.block." + block);
                reason.text = blocked ?? "";
                reason.gameObject.SetActive(blocked != null);
                if (visit != null) visit.gameObject.SetActive(shortfall && CanEdit());
                review.SetEnabled(block == LocalP1Block.None, blocked);
            };
            update();
            Label(body, Loc.Get("ui.local_care.full"));
        }
    }
}
#endif
