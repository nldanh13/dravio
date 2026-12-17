#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        static SliceSnapshot.QuestRow PartialQuest(string id, long progress) =>
            new SliceSnapshot.QuestRow { Id = id, PeriodId = "lifetime", Progress = progress };

        [UnityTest]
        public IEnumerator Canvas_quest_guide_rebinds_to_verified_progress_without_spending_or_claiming()
        {
            _transport.Current.Quests = new[] { PartialQuest("QST_051", 50), PartialQuest("QST_031", 0) };
            yield return StartReady();
            yield return Tap("island.side.quest");
            Assert.IsNull(Find("auth.quest.claim:QST_051:lifetime"));
            yield return Tap("auth.guide.go:QST_051", twice: true);
            Assert.IsNotNull(Find("auth.care.review"));
            Assert.IsNull(Find("auth.confirmation"));
            yield return Tap("auth.panel.close");
            var failures = new List<string>();
            foreach (var language in new[] { Lang.Vi, Lang.En })
            foreach (float scale in new[] { 2f, 1f })
            {
                Loc.SetLang(language);
                DisplaySettings.TextScale = scale;
                yield return Settle();
                var dock = Node("auth.guide.dock").GetComponent<UiButton>();
                StringAssert.Contains("50 / 100", dock.Label.text);
                Assert.IsNotNull(dock.GetComponentInChildren<ProgressBar>());
                Measure("tracked milestone", failures);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
            var previous = Node("auth.guide.dock");
            var read = NewRead();
            read.Quests[0].Progress = 100;
            read.Quests[0].Claimable = true;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(read)));
            DispatchClick(previous.gameObject, Center((UnityEngine.RectTransform)previous.transform));
            yield return Settle();
            Assert.IsNull(Find("auth.care.review"), "A retired target cannot navigate after the revision changes");
            StringAssert.Contains(Loc.Get("ui.guide.reward"), Node("auth.guide.dock").GetComponent<UiButton>().Label.text);
            yield return Tap("auth.guide.dock", twice: true);
            Assert.IsNotNull(Find("auth.quest.claim:QST_051:lifetime"));
            Assert.IsNull(Find("auth.guide.go:QST_051"));
            Assert.IsEmpty(_transport.Commands);
            yield return Tap("auth.panel.close");
            var claimed = NewRead();
            claimed.Quests[0].Claimable = false;
            claimed.Quests[0].Claimed = true;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(claimed)));
            yield return Settle();
            Assert.IsNull(Find("auth.guide.dock"));
            yield return Tap("island.side.quest");
            yield return Tap("auth.quest.history");
            Assert.IsNull(Find("auth.quest.claim:QST_051:lifetime"));
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_quest_guide_opens_a_draft_or_farm_and_keeps_earned_only_islands_usable()
        {
            _transport.Current.Quests = System.Array.Empty<SliceSnapshot.QuestRow>();
            yield return StartReady();
            yield return Tap("island.side.quest");
            yield return Tap("auth.guide.go:QST_031");
            var world = _host.GetComponentInChildren<IslandWorld>();
            Assert.IsNotNull(world.GhostTop);
            Assert.IsNotNull(Find("auth.build.review"));
            Assert.IsNull(Find("auth.confirmation"));
            yield return Tap("auth.panel.close");
            Assert.IsNull(world.GhostTop);
            Assert.IsNull(Node("auth.guide.dock").GetComponentInChildren<ProgressBar>(), "Never invent progress");
            yield return Tap("island.side.quest");
            yield return Tap("auth.guide.go:QST_021");
            Assert.IsNotNull(Find("auth.building.collect"));
            yield return Tap("auth.panel.close");
            yield return Tap("auth.guide.dock");
            Assert.IsNotNull(Find("auth.building.collect"));
            yield return Tap("auth.panel.close");
            yield return Tap("island.side.quest");
            yield return Tap("auth.guide.stop");
            yield return Tap("auth.panel.close");
            Assert.IsNull(Find("auth.guide.dock"));
            Assert.IsNull(Find("auth.guide.marker"));
            Assert.AreEqual(200, _ctx.GameState.Snapshot.Buildings.Single(b => b.Id == Farm).BufferAmount);
            Assert.IsEmpty(_transport.Commands);
        }
    }
}
#endif
