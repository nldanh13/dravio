using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class StoryTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Catalog_has_five_chapters_of_five()
        {
            Assert.AreEqual(5, R.Story.Chapters.Count);
            Assert.IsTrue(R.Story.Chapters.All(c => c.QuestIds.Length == 5));
            Assert.AreEqual("STQ_005", R.Story.Get("STQ_006").Previous, "chuỗi nối qua chương");
        }

        [Test]
        public void Screen_opens_current_chapter_with_row_states()
        {
            var s = FakeIsland.Create(Now);
            var vm = StoryPresenter.Screen(s, null, null, Now, Lang.Vi, R);
            Assert.AreEqual("Hành trình đảo", vm.TitleText);
            Assert.AreEqual("Chương 1/5", vm.ChapterText);
            Assert.AreEqual("Bà Mây", vm.NpcText);
            Assert.IsNull(vm.SuggestText, "Nhà chính 4 ≥ gợi ý 3");
            var states = vm.Rows.Select(r => r.State).ToArray();
            CollectionAssert.AreEqual(new[] { QuestRowState.Claimed, QuestRowState.Claimed, QuestRowState.Claimed, QuestRowState.Claimable, QuestRowState.Locked }, states);
            Assert.AreEqual("2/2", vm.Rows[3].ProgressText, "tính cả màn thắng trước (retroactive)");
            Assert.AreEqual("Sau: " + R.Story.Get("STQ_004").Name, vm.Rows[4].LockText);
            Assert.AreEqual("STQ_004", vm.SelectedQuestId);
            Assert.IsTrue(vm.Bubbles.Count > 0);
            Assert.AreEqual("Bà Mây", vm.BubbleSpeaker);
            Assert.AreEqual(0, vm.CompanionBubbles.Count, "chưa nhận thì Rồng Mộc chưa nói");

            Assert.IsTrue(vm.Chapters[0].Dot);
            Assert.IsTrue(vm.Chapters[2].Dim, "chương 3 gợi ý Nhà chính 10");
            Assert.AreEqual("Gợi ý Nhà chính 10", vm.Chapters[2].SuggestText);
            var later = StoryPresenter.Screen(s, "CHP_003", null, Now, Lang.Vi, R);
            Assert.AreEqual("Chương 3/5", later.ChapterText, "chương chưa tới gợi ý vẫn mở được");
            Assert.IsTrue(later.Rows.All(r => r.State == QuestRowState.Locked));
        }

        [Test]
        public void Active_row_has_go_target()
        {
            var s = FakeIsland.Create(Now);
            s.Quests.Claimed["STQ_004"] = Now;
            var row = StoryPresenter.Screen(s, null, null, Now, Lang.Vi, R).Rows[4];
            Assert.AreEqual(QuestRowState.Active, row.State);
            Assert.AreEqual("hatch", row.Go.Target);
        }

        [Test]
        public void Claim_grants_rewards_once_and_shows_complete_dialogue()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var a = StoryPresenter.Screen(s, null, null, Now, Lang.Vi, R).Rows[3].Claim;
            long gold = s.Balance("gold");
            var r = server.Resolve("s1", a.Endpoint, a.TargetId, a.Payload);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            FakeServer.Apply(s, r);
            Assert.AreEqual(gold + 100, s.Balance("gold"));
            Assert.IsTrue(s.Quests.Claimed.ContainsKey("STQ_004"));
            Assert.AreEqual("ALREADY_CLAIMED", server.Resolve("s2", a.Endpoint, a.TargetId, a.Payload).ErrorCode);
            Assert.AreEqual("NOT_READY", server.Resolve("s3", StoryCatalog.ClaimEndpoint, "STQ_006", "story_quest_id=STQ_006").ErrorCode);

            var vm = StoryPresenter.Screen(s, null, "STQ_004", Now, Lang.Vi, R);
            CollectionAssert.AreEqual(StoryPresenter.Bubbles(R.Story.Get("STQ_004").DialogueComplete), vm.Bubbles);
            Assert.AreEqual("Rồng Mộc", vm.CompanionSpeaker);
            CollectionAssert.AreEqual(StoryPresenter.Bubbles(R.Story.Get("STQ_004").DialogueCompanion), vm.CompanionBubbles);
        }

        [Test]
        public void Every_quest_has_spoken_lines_that_fit_a_bubble()
        {
            foreach (var q in R.Story.Chapters.SelectMany(c => c.QuestIds).Select(R.Story.Get))
            {
                Assert.AreNotEqual(q.Description, q.DialogueStart, q.Id + ": lời mở không chép lại mục tiêu");
                foreach (var text in new[] { q.DialogueStart, q.DialogueComplete, q.DialogueCompanion })
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(text), q.Id);
                    foreach (var b in StoryPresenter.Bubbles(text))
                        Assert.LessOrEqual(b.Length, StoryPresenter.BubbleMax, q.Id + ": " + b);
                }
            }
        }

        [Test]
        public void Bubbles_split_by_sentence_under_60()
        {
            var b = StoryPresenter.Bubbles("Đủ thức ăn rồi. Mầm sống cần được chăm từng ngày. Hãy tiếp tục giữ đảo xanh tươi nhé.");
            Assert.IsTrue(b.All(x => x.Length <= StoryPresenter.BubbleMax));
            Assert.AreEqual(2, b.Count);
            Assert.AreEqual("Đủ thức ăn rồi. Mầm sống cần được chăm từng ngày.", b[0]);
        }
    }
}
