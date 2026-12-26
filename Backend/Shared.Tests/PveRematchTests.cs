using System.Linq;
using WingsToLight.Core.Navigation;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public sealed class PveRematchTests
    {
        const long Now = 1800000000;
        const string Front = "DRG_A4", Rear = "DRG_A6";
        const string Route = "pve_prep?stage=PVE_001&record=4294967300";
        static readonly P1Rules Rules = P1Rules.Default;

        static IslandState Island()
        {
            var s = FakeIsland.CreateBreeding(Now);
            var outcome = new BattleOutcome { StageId = "PVE_001" };
            outcome.Team.Add(Front);
            outcome.Team.Add(Rear);
            outcome.Portraits = DemoReplay.Capture(s, outcome, new[] { null, Front, null, null, Rear });
            s.Pve.History.Add(new BattleRecord
            {
                Sequence = 4294967300, PlayedAt = Now - 30, Outcome = outcome, Tactics = "strongest"
            });
            return s;
        }

        static PveSquadDraft Open(IslandState s, string link = Route) =>
            new PveSquadDraft(s, DeepLink.Parse(link), Now, Rules);

        [Test]
        public void A_record_prefills_the_exact_slots_and_tactics_but_sends_nothing()
        {
            var s = Island();
            var previous = s.Pve.LastLineup.ToArray();
            var draft = Open(s);
            var preview = draft.Preview(s, Now, Lang.Vi, Rules);
            Assert.AreEqual("ui.prep.record", draft.RecordNoticeKey);
            Assert.IsTrue(preview.Fight.Enabled);
            StringAssert.Contains("lineup=,DRG_A4,,,DRG_A6&tactics=strongest&", preview.Fight.Payload);
            StringAssert.DoesNotContain("record", preview.Fight.Payload);
            CollectionAssert.AreEqual(previous, s.Pve.LastLineup);
            Assert.AreEqual("nearest", s.Pve.Tactics);
            Assert.IsEmpty(s.Pending);
        }

        [Test]
        public void Omitted_dragons_leave_holes_and_a_rebuild_never_undoes_manual_edits()
        {
            var s = Island();
            s.Dragon(Front).Health = 39;
            var draft = Open(s);
            var preview = draft.Preview(s, Now, Lang.En, Rules);
            Assert.AreEqual("ui.prep.record_missing", draft.RecordNoticeKey);
            var original = s.Pve.History[0].Outcome.Portraits.Get(Front);
            StringAssert.Contains("2 · " + original.Name.Get(Lang.En), draft.MissingDragons);
            StringAssert.Contains("lineup=,,,,DRG_A6&", preview.Fight.Payload);
            var rebuilt = Open(s, draft.RebuildLink().ToString());
            rebuilt.Preview(s, Now, Lang.Vi, Rules);
            Assert.AreEqual("ui.prep.record_missing", rebuilt.RecordNoticeKey);
            StringAssert.Contains("2 · " + original.Name.Get(Lang.Vi), rebuilt.MissingDragons);
            rebuilt.Remove(4, Rear);
            rebuilt.CycleTactics();
            s.Dragon(Front).Health = 100;
            var edited = Open(s, rebuilt.RebuildLink().ToString());
            Assert.AreEqual(rebuilt.Tactics, edited.Tactics);
            Assert.IsFalse(edited.Preview(s, Now, Lang.Vi, Rules).Fight.Enabled);
            Assert.IsNull(edited.RecordNoticeKey);
        }

        [Test]
        public void Preserved_and_working_dragons_are_not_substituted_with_the_latest_team()
        {
            var s = Island();
            var front = s.Dragon(Front);
            s.Dragons.Remove(front);
            s.Preserved.Add(front);
            s.Dragon(Rear).Task = new DragonTask { Kind = "build", EndAt = Now + 600 };
            var draft = Open(s);
            var preview = draft.Preview(s, Now, Lang.En, Rules);
            Assert.IsTrue(preview.Slots.All(slot => slot == null));
            Assert.IsFalse(preview.Fight.Enabled);
            Assert.AreEqual("ui.prep.record_missing", draft.RecordNoticeKey);
            draft.FillLast(s, Now);
            Assert.AreEqual(s.Pve.LastLineup[0], draft.At(0));
            Assert.IsNull(draft.RecordNoticeKey);
        }

        [TestCase("pve_prep?stage=PVE_001&record=1")]
        [TestCase("pve_prep?stage=PVE_002&record=4294967300")]
        [TestCase("pve_prep?stage=PVE_001&record=unknown&dragon=DRG_A4")]
        public void Expired_or_mismatched_links_open_an_empty_draft(string link)
        {
            var s = Island();
            var draft = Open(s, link);
            var preview = draft.Preview(s, Now, Lang.Vi, Rules);
            Assert.AreEqual("ui.prep.record_stale", draft.RecordNoticeKey);
            Assert.IsFalse(preview.Fight.Enabled);
            Assert.IsTrue(preview.Slots.All(slot => slot == null));
        }
    }
}
