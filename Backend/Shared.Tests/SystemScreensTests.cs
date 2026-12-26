using System.Linq;
using System.Text.RegularExpressions;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Presenters;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    /// <summary>Màn hệ thống P0: mã lỗi không lộ ra ngoài, hai tầng báo mạng, điều khoản lần đầu, yêu cầu xóa tài khoản.</summary>
    public class SystemScreensTests
    {
        static readonly Lang[] Langs = { Lang.Vi, Lang.En };
        /// <summary>MÃ_LỖI, địa chỉ web, địa chỉ IP, tên công nghệ, dấu ngoặc tham số chưa điền.</summary>
        static readonly Regex Technical = new Regex(@"[A-Z]{2,}_[A-Z]|https?:|wss?:|\d+\.\d+\.\d+\.\d+|localhost|Colyseus|Node\.js|WingsToLightServer|Exception|\{|\}",
            RegexOptions.CultureInvariant);

        [Test]
        public void Every_code_maps_to_friendly_text_and_never_to_itself()
        {
            string[] codes =
            {
                null, "", "DISCONNECTED", "SERVER_BUSY", "SERVER_ERROR", "SERVER_MISSING", "MAINTENANCE", "REALTIME_UNAVAILABLE",
                "CLIENT_UPDATE_REQUIRED", "CONFIG_UPDATE_REQUIRED", "AUTH_REQUIRED", "SESSION_IN_USE", "SESSION_REPLACED", "SYNC_BLOCKED",
                "SAVE_INVALID", "SAVE_UNAVAILABLE", "PENDING_STORAGE", "PENDING_SUPERSEDED", "INVALID_REQUEST", "REQ_MISSING", "JOB_FINISHED",
                "NO_EVOLUTION_ATTEMPT", "QUEUE_FULL", "CHAT_MUTED", "A_CODE_FROM_TOMORROW", "System.NullReferenceException at Foo()",
            };
            foreach (var code in codes)
                foreach (var lang in Langs)
                {
                    string text = PlayerError.Text(code, lang), title = Loc.Get(PlayerError.TitleKey(code), lang);
                    Assert.IsFalse(Technical.IsMatch(text), code + ": " + text);
                    Assert.IsFalse(Technical.IsMatch(title), code + ": " + title);
                    Assert.IsFalse(text.StartsWith("ui.") || text.StartsWith("error.") || title.StartsWith("ui."), code);
                }
            Assert.AreEqual(Loc.Get(PlayerError.FallbackKey, Lang.Vi), PlayerError.Text("A_CODE_FROM_TOMORROW", Lang.Vi));
            Assert.AreEqual("Chưa đạt điều kiện.", PlayerError.Text("REQ_MISSING", Lang.Vi), "câu lấy nguyên từ error_catalog");
            Assert.AreEqual("Mất kết nối. Thử lại khi có mạng.", PlayerError.Text("DISCONNECTED", Lang.Vi));
        }

        [Test]
        public void Player_facing_system_strings_hold_no_technical_terms()
        {
            string[] prefixes = { "error.", "ui.sys.", "ui.boot.", "ui.launch.", "ui.error.", "ui.gate.", "ui.legal.", "ui.del.", "ui.campaign.", "ui.banner." };
            var allowed = new Regex(@"\{[a-z_]+\}", RegexOptions.CultureInvariant);
            foreach (var key in Loc.Keys.Where(k => prefixes.Any(p => k.StartsWith(p, System.StringComparison.Ordinal))))
                foreach (var lang in Langs)
                {
                    string text = allowed.Replace(Loc.Get(key, lang), "");
                    Assert.IsFalse(Technical.IsMatch(text), key + ": " + text);
                }
        }

        [Test]
        public void Network_loss_has_a_quiet_tier_then_two_popups()
        {
            Assert.IsNull(SystemPresenter.NetworkPopup(true, 100));
            Assert.IsNull(SystemPresenter.NetworkPopup(false, 0));
            Assert.IsNull(SystemPresenter.NetworkPopup(false, 2), "dưới 3 giây chỉ có chấm ở góc");
            Assert.AreEqual(SystemKind.Reconnecting, SystemPresenter.NetworkPopup(false, 3));
            Assert.AreEqual(SystemKind.Reconnecting, SystemPresenter.NetworkPopup(false, 29));
            Assert.AreEqual(SystemKind.OfflineFull, SystemPresenter.NetworkPopup(false, 30));
        }

        [Test]
        public void Popups_name_their_buttons_and_only_harmless_ones_close()
        {
            foreach (var kind in new[] { SystemKind.Reconnecting, SystemKind.OfflineFull, SystemKind.Maintenance })
            {
                var vm = SystemPresenter.View(kind, 0, Lang.Vi, t => "21:30", false);
                Assert.IsTrue(SystemPresenter.Dismissible(kind));
                Assert.AreEqual("Thử lại", vm.Primary.LabelText, kind.ToString());
                Assert.AreEqual("Đóng", vm.Secondary.LabelText, kind.ToString());
            }
            foreach (var kind in new[] { SystemKind.SessionReplaced, SystemKind.SessionInUse, SystemKind.TakeoverRequired, SystemKind.SyncBlocked })
            {
                var vm = SystemPresenter.View(kind, 0, Lang.Vi, t => "21:30", false);
                Assert.IsFalse(SystemPresenter.Dismissible(kind), "không về đảo khi phiên chưa rõ: " + kind);
                Assert.AreEqual("Thoát", vm.Secondary.LabelText, kind.ToString());
            }
            Assert.IsNull(SystemPresenter.View(SystemKind.PendingStorage, 0, Lang.Vi, null, false).Secondary, "nút chính đã là Thoát");
            Assert.AreEqual("reconnecting", SystemPresenter.Id(SystemKind.Reconnecting));
        }
    }
}
