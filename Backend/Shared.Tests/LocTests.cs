using System.Linq;
using System.Text.RegularExpressions;
using WingsToLight.Core.Text;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class LocTests
    {
        [Test]
        public void Every_key_has_vi_and_en_with_same_placeholders()
        {
            var ph = new Regex(@"\{[a-z_]+\}");
            foreach (var key in Loc.Keys)
            {
                string vi = Loc.Get(key, Lang.Vi), en = Loc.Get(key, Lang.En);
                Assert.IsFalse(string.IsNullOrWhiteSpace(vi), key + " thiếu vi");
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), key + " thiếu en");
                var a = ph.Matches(vi).Cast<Match>().Select(m => m.Value).OrderBy(x => x);
                var b = ph.Matches(en).Cast<Match>().Select(m => m.Value).OrderBy(x => x);
                CollectionAssert.AreEqual(a.ToArray(), b.ToArray(), key + ": tham số vi/en khác nhau");
            }
        }

        [TestCase("BATTLE_BUSY")]
        [TestCase("BATTLE_ABORTED")]
        public void Battle_sync_errors_have_distinct_localized_copy_and_cta(string code)
        {
            foreach (var lang in new[] { Lang.Vi, Lang.En })
            {
                var key = "error." + code;
                Assert.IsTrue(Loc.Has(key));
                Assert.IsTrue(Loc.Has(key + ".cta"));
                Assert.IsTrue(Loc.Has("ui.sync_error.title." + code));
                Assert.AreNotEqual(Loc.Get("error.BATTLE_BUSY", lang), Loc.Get("error.BATTLE_ABORTED", lang));
                Assert.AreEqual(lang == Lang.Vi ? "Đồng bộ lại" : "Sync State", Loc.Get(key + ".cta", lang));
                Assert.IsTrue(WingsToLight.Domain.Presenters.SystemPresenter.IsSyncModal(code));
            }
        }

        [Test]
        public void Takeover_and_offline_frames_cannot_open_writes_or_change_wallet()
        {
            var state = new WingsToLight.Core.Network.GameState();
            var snapshot = BattleTestData.Snapshot();
            Assert.IsTrue(state.Apply(new WingsToLight.Core.Network.LocalTransportFrame
            { HasSnapshot = true, Snapshot = snapshot, CanStart = true }));
            foreach (bool takeover in new[] { true, false })
            {
                Assert.IsTrue(state.Apply(new WingsToLight.Core.Network.LocalTransportFrame
                { TakeoverRequired = takeover, Pending = true, Status = takeover ? "takeover_required" : "offline" }));
                Assert.IsFalse(state.CanWrite);
                Assert.IsFalse(state.Allows("battle.resolve"));
                Assert.AreEqual(takeover, state.TakeoverRequired);
                Assert.IsTrue(state.Pending);
                Assert.AreEqual(snapshot.Revision, state.Snapshot.Revision);
                Assert.AreEqual(snapshot.Wallet.Select(x => x.Amount), state.Snapshot.Wallet.Select(x => x.Amount));
                Assert.IsFalse(state.Apply(new WingsToLight.Core.Network.LocalTransportFrame
                { HasSnapshot = true, Snapshot = snapshot, CanStart = true, Pending = true, TakeoverRequired = takeover }));
                Assert.IsFalse(state.CanWrite);
            }
        }

        [Test]
        public void Missing_key_returns_key_itself()
        {
            Assert.AreEqual("ui.khong_co", Loc.Get("ui.khong_co", Lang.Vi));
        }
    }
}
