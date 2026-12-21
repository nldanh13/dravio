using Dravio.Core.Navigation;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class NavigationTests
    {
        static DeepLink L(string s) => DeepLink.Parse(s);

        [Test]
        public void Stack_never_exceeds_two_layers()
        {
            var st = new ScreenStack();
            Assert.AreEqual(StackOp.Push, st.Open(L("dragon_profile?id=A")).Op);
            Assert.AreEqual(StackOp.Push, st.Open(L("skills?id=A")).Op);
            var change = st.Open(L("gear_view?id=A"));
            Assert.AreEqual(StackOp.ReplaceTop, change.Op);
            Assert.AreEqual(2, st.Count);
            Assert.AreEqual("dragon_profile", st.Items[0].ScreenId);
            Assert.AreEqual("gear_view", st.Top.ScreenId);
            Assert.AreEqual("skills", change.Removed[0].ScreenId);
        }

        [Test]
        public void Reopening_same_screen_pops_to_it_with_new_args()
        {
            var st = new ScreenStack();
            st.Open(L("pve_prep"));
            st.Open(L("dragon_profile?id=A"));
            var change = st.Open(L("pve_prep?stage=3"));
            Assert.AreEqual(StackOp.PopTo, change.Op);
            Assert.AreEqual(1, st.Count);
            Assert.AreEqual("3", st.Top.Arg("stage"));
        }

        [Test]
        public void Back_pops_one_then_returns_to_island()
        {
            var st = new ScreenStack();
            st.Open(L("dragon_list"));
            st.Open(L("dragon_profile?id=A"));
            Assert.AreEqual("dragon_profile", st.Pop().ScreenId);
            Assert.AreEqual("dragon_list", st.Pop().ScreenId);
            Assert.IsNull(st.Pop());
        }

        [Test]
        public void DeepLink_round_trip()
        {
            var l = DeepLink.Parse("island?focus=building%3ABLD_008");
            Assert.AreEqual("island", l.ScreenId);
            Assert.AreEqual("building:BLD_008", l.Arg("focus"));
            Assert.AreEqual("island?focus=building%3ABLD_008", l.ToString());
        }

        [Test]
        public void Dialog_queue_shows_one_at_a_time()
        {
            var q = new DialogQueue<string>();
            Assert.IsTrue(q.Enqueue("a"));
            Assert.IsFalse(q.Enqueue("b"));
            Assert.AreEqual("a", q.Current);
            Assert.AreEqual("b", q.CloseCurrent());
            Assert.IsNull(q.CloseCurrent());
        }

        [Test]
        public void Dialog_queue_shows_higher_priority_next_without_preempting()
        {
            var q = new DialogQueue<string>();
            Assert.IsTrue(q.Enqueue("upgrade", DialogPriority.Action));
            Assert.IsFalse(q.Enqueue("welcome", DialogPriority.Notice));
            Assert.IsFalse(q.Enqueue("reward_a", DialogPriority.Reward));
            Assert.IsFalse(q.Enqueue("sync", DialogPriority.Critical));
            Assert.IsFalse(q.Enqueue("reward_b", DialogPriority.Reward));
            Assert.AreEqual("upgrade", q.Current);
            Assert.AreEqual("sync", q.CloseCurrent());
            Assert.AreEqual("reward_a", q.CloseCurrent());
            Assert.AreEqual("reward_b", q.CloseCurrent());
            Assert.AreEqual("welcome", q.CloseCurrent());
            Assert.IsNull(q.CloseCurrent());
            Assert.AreEqual(0, q.Waiting);
        }

        [Test]
        public void Toasts_cap_at_two_and_evict_oldest()
        {
            var t = new ToastSlots<string>();
            Assert.IsNull(t.Add("1"));
            Assert.IsNull(t.Add("2"));
            Assert.AreEqual("1", t.Add("3"));
            CollectionAssert.AreEqual(new[] { "2", "3" }, t.Visible);
        }
    }
}
