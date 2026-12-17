#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        [UnityTest]
        public IEnumerator Canvas_feed_shortcuts_preview_reserved_food_and_reject_stale_taps()
        {
            yield return StartReady();
            yield return Tap("island.main.dragons");
            yield return Tap("auth.select.dragon:" + Dragon);
            foreach (string stat in new[] { "satiety", "energy", "health" })
            {
                var bar = Node("auth.care.bar." + stat).transform;
                Assert.AreEqual(1f, ((RectTransform)bar.Find("Track/Fill")).anchorMax.x);
                Assert.Greater(bar.Find("Track/Ticks").childCount, 0);
            }
            Assert.IsNull(Find("auth.care.source"));

            yield return Type("auth.care.quantity", "0");
            Assert.IsNull(Find("auth.care.remaining"));
            Assert.IsFalse(Node("auth.care.review").GetComponent<UiButton>().Interactable);
            yield return Tap("auth.care.portion:50");
            Assert.AreEqual("50", Node("auth.care.quantity").GetComponent<InputField>().text);
            StringAssert.Contains("850", Node("auth.care.remaining").GetComponent<Text>().text);
            Assert.IsNull(Find("auth.confirm"));
            Assert.IsEmpty(_transport.Commands);
            yield return Tap("auth.care.review");
            StringAssert.Contains("850", Node("auth.care.confirm.remaining").GetComponent<Text>().text);
            yield return Tap("auth.cancel");

            var stale = Node("auth.care.portion:1").GetComponent<UiButton>();
            var next = NewRead();
            next.Wallet.Single(w => w.Id == "food").Reserved = 990;
            next.ActiveDragons.Single().EnergyMilli = 19999;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(next)));
            stale.SimulateClick();
            yield return Settle();
            Assert.AreEqual("50", Node("auth.care.quantity").GetComponent<InputField>().text);
            StringAssert.Contains(Loc.Get("ui.local_care.low"), Node("auth.care.stat.energy").GetComponent<Text>().text);
            Assert.IsFalse(Node("auth.care.portion:50").GetComponent<UiButton>().Interactable);
            Assert.IsFalse(Node("auth.care.review").GetComponent<UiButton>().Interactable);
            Assert.IsNull(Find("auth.care.remaining"));
            StringAssert.Contains("40", Node("auth.care.reason").GetComponent<Text>().text);
            yield return Tap("auth.care.portion:10");
            Assert.AreEqual(Loc.Format("ui.local_care.after", ("n", "0")), Node("auth.care.remaining").GetComponent<Text>().text);
            Assert.IsNull(Find("auth.care.source"));
            yield return Type("auth.care.quantity", "11");
            yield return Tap("auth.care.source");
            Assert.IsNotNull(Find("auth.building.collect"));
            Assert.IsEmpty(_transport.Commands, "Drafts and visiting a harvest must not send any command.");
        }
    }
}
#endif
