#if UNITY_EDITOR
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        void BuildQuests(Transform body, SliceSnapshot snapshot)
        {
            Label(body, Loc.Get("ui.local_p1.quests"), true);
            var cards = LocalQuestPresentation.Build(snapshot, Loc.Current);
            var routes = CanGuide(snapshot) ? LocalQuestGuide.Build(snapshot) : System.Array.Empty<LocalQuestGuide>();
            if (cards.Length == 0 && routes.Length == 0)
            {
                Label(body, Loc.Get("ui.local_p1.quest_cards.empty"));
                return;
            }
            if (_trackedQuest != null)
                Button(body, Loc.Get("ui.guide.unpin"), "auth.guide.stop", () =>
                {
                    ResetQuestGuide();
                    Invalidate(true);
                });

            foreach (var group in cards.Where(c => c.Group != LocalQuestGroup.Claimed).GroupBy(card => card.Group))
            {
                bool ready = group.Key == LocalQuestGroup.Ready;
                string key = ready ? "ui.local_p1.quest_cards.ready" : "ui.local_p1.quest_cards.waiting";
                Ui.Text(body, "QuestGroup", Loc.Format(key, ("n", N(group.Count()))), Tokens.TypeLabel,
                    ready ? Tokens.BrandPrimary : Tokens.TextSecondary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                if (!ready && routes.Length > 0) Label(body, Loc.Get("ui.guide.hint"));
                foreach (var card in group.OrderByDescending(c => IsTracked(c)))
                {
                    var route = card.PeriodId == "lifetime" ? routes.FirstOrDefault(g => g.Quest.Id == card.QuestId) : null;
                    BuildQuestCard(body, snapshot, card, route);
                }
            }

            // Earned-only fixtures can still navigate. Keep catalog hints out of
            // the verified progress list and never fabricate a progress value.
            if (!cards.Any(c => c.Group == LocalQuestGroup.Waiting && c.PeriodId == "lifetime") && routes.Length > 0)
            {
                Label(body, Loc.Get("ui.guide.suggestions"), true);
                Label(body, Loc.Get("ui.guide.no_progress"));
                foreach (var route in routes.OrderByDescending(r => r.Quest.Id == _trackedQuest))
                {
                    var box = BuildingCard(body, "QuestSuggestion");
                    if (_trackedQuest == route.Quest.Id) Label(box, Loc.Get("ui.guide.tracking")).color = Tokens.BrandPrimary;
                    Label(box, route.Quest.Description?.Get(Loc.Current));
                    GuideButton(box, snapshot, route);
                }
            }

            var history = cards.Where(c => c.Group == LocalQuestGroup.Claimed).ToArray();
            if (history.Length == 0) return;
            Button(body, _historyOpen ? Loc.Get("ui.guide.fold") : Loc.Format("ui.guide.history", ("n", N(history.Length))),
                "auth.quest.history", () => { _historyOpen = !_historyOpen; Invalidate(); });
            if (_historyOpen)
                foreach (var card in history) BuildQuestCard(body, snapshot, card, null);
        }

        bool IsTracked(LocalQuestPresentation card) => card.PeriodId == "lifetime" && card.QuestId == _trackedQuest;

        void BuildQuestCard(Transform body, SliceSnapshot snapshot, LocalQuestPresentation card, LocalQuestGuide route)
        {
            var box = Ui.Image(body, "QuestCard", Tokens.BgRaised, Tokens.RadiusM).rectTransform;
            Ui.Column(box, Tokens.Space1).padding = new RectOffset(12, 12, 10, 10);
            if (card.Claim != null) Ui.Ring(box, "Ready", Tokens.BrandPrimary, Tokens.RadiusM, 1);
            if (IsTracked(card)) Label(box, Loc.Get("ui.guide.tracking")).color = Tokens.BrandPrimary;
            Ui.Text(box, "QuestTitle", card.Title, Tokens.TypeHeading, Tokens.TextPrimary,
                TextAnchor.UpperLeft, true, FontStyle.Bold);
            if (card.Goal != null) Label(box, card.Goal);
            Label(box, card.Period + "  ·  " + card.Progress);
            if (card.Group == LocalQuestGroup.Claimed) return;

            if (card.Fill01.HasValue)
            {
                var bar = Ui.Bar(box, "QuestProgress", card.Claim != null ? Tokens.SuccessText : Tokens.Info, 8);
                Ui.Size(bar, height: 8, flexW: 1);
                bar.Set(card.Fill01.Value);
            }
            if (card.RewardText != null)
            {
                var line = Ui.Node("QuestRewards", box);
                Ui.Row(line, Tokens.Space2);
                if (card.RewardResource != null)
                    Ui.Size(ResourceIcon.Create(line, card.RewardResource, 28), width: 28, height: 28);
                else
                {
                    // The reviewed item-only milestones use the inventory icon.
                    var holder = Ui.Node("Items", line);
                    Ui.Size(holder, width: 28, height: 28);
                    var icon = Ui.Image(holder, "Bag", Color.white);
                    icon.sprite = Skin.Sprite("icon.hud.bag") ?? SpriteFactory.HudIcon("bag");
                    icon.preserveAspect = true;
                    Ui.Stretch(icon.rectTransform);
                }
                var rewards = Label(line, card.RewardText);
                rewards.color = Tokens.BrandPrimary;
                rewards.fontStyle = FontStyle.Bold;
            }
            if (route != null && card.Group == LocalQuestGroup.Waiting) GuideButton(box, snapshot, route);
            var command = card.Claim;
            if (command != null)
                CommandButton(box, snapshot, command, Loc.Get("ui.btn.claim"),
                    "auth.quest.claim:" + command.TargetId + ":" + command.PeriodId, false);
        }
    }
}
#endif
