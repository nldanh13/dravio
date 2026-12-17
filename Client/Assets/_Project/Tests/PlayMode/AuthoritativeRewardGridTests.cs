#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        [UnityTest]
        public IEnumerator Canvas_reward_grid_preserves_each_grant_and_close_cannot_spend_or_claim()
        {
            yield return StartReady();
            var read = NewRead();
            var frame = Ready(read);
            frame.Rewards = Reward(read, "battle.resolve", "gold", 1250);
            frame.Rewards.Entries = new[] {
                frame.Rewards.Entries[0],
                new RewardReceipt.Entry { Kind = "item", Id = "ITM_001", Amount = 3 },
                new RewardReceipt.Entry { Kind = "resource", Id = "gold", Amount = 8 },
                new RewardReceipt.Entry { Kind = "gear", Id = "private-instance-id", Amount = 1 }
            };
            Assert.IsTrue(_ctx.GameState.Apply(frame));
            yield return Settle();

            const string grant = "local.system.reward.grant:";
            const string close = "local.system.reward.dismiss";
            var failures = new List<string>();
            foreach (var lang in new[] { Lang.Vi, Lang.En })
            {
                Loc.SetLang(lang);
                DisplaySettings.TextScale = lang == Lang.Vi ? 1 : 2;
                yield return Settle();
                var coin = Node(grant + 0).transform;
                Assert.AreEqual(Vector3.one, coin.Find("Icon/Icon_gold").localScale, "Reduced motion");
                Assert.AreEqual(lang == Lang.Vi ? "+1.250" : "+1,250", coin.Find("Amount").GetComponent<Text>().text);
                Assert.AreEqual(lang == Lang.Vi ? "Sách kỹ năng" : "Skill Book",
                    Node(grant + 1).transform.Find("Name").GetComponent<Text>().text);
                Assert.AreEqual("+8", Node(grant + 2).transform.Find("Amount").GetComponent<Text>().text);
                Assert.AreEqual(Loc.Get("ui.craft.kind.gear"), Node(grant + 3).transform.Find("Name").GetComponent<Text>().text);
                Assert.IsNull(Find(grant + 4));
                Assert.IsNull(Find("local.system.identity"));
                Assert.AreEqual(Loc.Get("ui.btn.close"), Node(close).GetComponent<UiButton>().Label.text);
                Measure("multiple grants", failures);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
            var next = Ready(NewRead());
            next.Rewards = Reward(next.Snapshot, "quest.claim", "food", 20);
            Assert.IsTrue(_ctx.GameState.Apply(next));
            DisplaySettings.ReducedMotion = false;
            yield return Settle();
            Assert.AreEqual(Vector3.one, Node(grant + 0).transform.Find("Icon/Icon_gold").localScale,
                "Rebinding the same receipt must not replay an entrance");
            yield return Tap(close, twice: true);
            yield return Settle();
            Assert.AreEqual("+20", Node(grant + 0).transform.Find("Amount").GetComponent<Text>().text,
                "A second click on the retired control must not dismiss the next receipt");
            DisplaySettings.ReducedMotion = true;
            yield return Settle();
            Assert.AreEqual(Vector3.one, Node(grant + 0).transform.Find("Icon/Icon_food").localScale);
            yield return Tap(close);
            Assert.IsNull(Find(close));
            Assert.IsEmpty(_transport.Commands);
            Assert.AreEqual(Amount(read, "gold"), Amount(_ctx.GameState.Snapshot, "gold"));
        }
    }
}
#endif
