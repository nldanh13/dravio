#if UNITY_EDITOR
using System.Collections;
using Dravio.Core.Network;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        [UnityTest]
        public IEnumerator Canvas_build_cards_show_cost_and_navigate_without_spending()
        {
            _transport.Current.HqLevel = 1;
            _transport.Current.Buildings[0].Level = 1;
            yield return StartReady();
            yield return Tap("island.main.build");
            const string mill = "auth.build.card:BLD_005";
            StringAssert.Contains("150", Node(mill + ".price.gold").GetComponent<Text>().text);
            StringAssert.Contains("100", Node(mill + ".rate").GetComponent<Text>().text);
            var summary = Node(mill + ".name").transform.parent.parent;
            Assert.IsNotNull(summary.Find("Portrait/Miniature").GetComponent<Image>().sprite);
            Assert.IsNull(Find("auth.build.definition:BLD_004"));
            StringAssert.Contains("10", Node("auth.build.card:BLD_004.gate").GetComponent<Text>().text);
            yield return Tap("auth.build.card:BLD_004.existing:" + Farm);
            StringAssert.Contains("Farm", Node("auth.building.title").GetComponent<Text>().text);
            yield return Tap("auth.panel.close");
            yield return Tap("island.main.build");
            yield return Tap("auth.build.card:BLD_010.hq");
            StringAssert.Contains("Main Hall", Node("auth.building.title").GetComponent<Text>().text);
            Assert.IsNull(Find("auth.confirmation"));
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_build_cards_defer_unknown_construction_to_jobs()
        {
            _transport.Current.Jobs = new[] { new SliceSnapshot.JobRow { Id = "new-job", Kind = "build",
                State = "started", TargetId = "new-building", HasEndAt = true, EndAtMilliseconds = InitialTime + 60000 } };
            yield return StartReady();
            yield return Tap("island.main.build");
            Assert.IsNotNull(Find("auth.build.pending"));
            Assert.IsNull(Find("auth.build.card:BLD_005.price.gold"));
            yield return Tap("auth.build.jobs");
            Assert.IsNotNull(Find("auth.select.job:new-job"));
            Assert.IsEmpty(_transport.Commands);
        }
    }
}
#endif
