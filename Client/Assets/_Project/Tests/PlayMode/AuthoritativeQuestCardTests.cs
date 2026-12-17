#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        [UnityTest]
        public IEnumerator Canvas_quest_cards_show_verified_rewards_and_claim_only_the_selected_period()
        {
            const string day = "day:2026-12-17", daily = "DLY_04";
            const string today = "auth.quest.claim:" + daily + ":" + day;
            const string lifetime = "auth.quest.claim:" + Quest + ":lifetime";
            _transport.Current.Quests = new[] {
                new SliceSnapshot.QuestRow { Id = daily, PeriodId = "day:2026-12-16", Progress = 200, Claimed = true },
                new SliceSnapshot.QuestRow { Id = Quest, PeriodId = "lifetime", Progress = 100, Claimable = true },
                new SliceSnapshot.QuestRow { Id = daily, PeriodId = day, Progress = 200, Claimable = true },
                new SliceSnapshot.QuestRow { Id = "WKL_01", PeriodId = "week:2026-12-14", Progress = 1, Claimable = true },
                new SliceSnapshot.QuestRow { Id = "QST_022", PeriodId = "lifetime", Progress = 200 }
            };
            yield return StartReady();
            yield return Tap("island.side.quest");
            var failures = new List<string>();
            foreach (var language in new[] { Lang.En, Lang.Vi })
            foreach (float scale in new[] { 1f, 2f })
            {
                Loc.SetLang(language);
                DisplaySettings.TextScale = scale;
                yield return Settle();
                Measure("quest cards", failures);
                var button = Node(today).GetComponent<UiButton>();
                var card = button.transform.parent;
                Assert.AreEqual(Loc.Get("ui.btn.claim"), button.Label.text);
                Assert.Less(card.GetSiblingIndex(), Node(lifetime).transform.parent.GetSiblingIndex());
                Assert.IsNotNull(card.GetComponentInChildren<ProgressBar>());
                Assert.IsNotNull(card.Find("QuestRewards/Icon_gold"));
                var weekly = Node("auth.quest.claim:WKL_01:week:2026-12-14").transform.parent;
                Assert.IsNotNull(weekly.Find("QuestRewards/Items/Bag").GetComponent<Image>().sprite);
                var text = string.Join(" ", card.GetComponentsInChildren<Text>().Select(t => t.text));
                StringAssert.Contains("200 / 200", text);
                StringAssert.Contains("20 " + Loc.Get("res.gold"), text);
                StringAssert.Contains("2026-12-17", text);
                Assert.IsNull(Find("auth.quest.claim:DLY_04:day:2026-12-16"));
                Assert.IsNull(Find("auth.quest.claim:QST_022:lifetime"), "Progress alone cannot grant a claim");
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
            Assert.IsEmpty(_transport.Commands);
            var before = _ctx.GameState.Snapshot;
            yield return Tap(today, twice: true);
            var sent = _transport.Commands.Single();
            AssertCommand(sent, LocalP1Action.ClaimQuest, before);
            Assert.AreEqual(daily, sent.TargetId);
            Assert.AreEqual(day, sent.PeriodId);
            AssertWalletDisplay("gold", Amount(before, "gold"));
            var read = NewRead();
            var target = read.Quests.Single(q => q.PeriodId == day);
            target.Claimed = true;
            target.Claimable = false;
            read.Wallet.Single(w => w.Id == "gold").Amount += 20;
            var frame = Ready(read);
            frame.ActionReceipt = Receipt("quest.claim", read);
            frame.Rewards = Reward(read, "quest.claim", "gold", 20);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            CompleteCommand(frame);
            yield return Idle();
            yield return Tap("local.system.reward.dismiss");
            if (Find(lifetime) == null) yield return Tap("island.side.quest");
            Assert.IsNull(Find(today));
            Assert.IsNotNull(Find(lifetime));
            AssertWalletDisplay("gold", Amount(read, "gold"));
            Assert.AreEqual(1, _transport.Commands.Count);
        }
    }
}
#endif
