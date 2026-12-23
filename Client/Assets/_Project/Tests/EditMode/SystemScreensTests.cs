using System.Linq;
using System.Text.RegularExpressions;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Màn hệ thống P0: mã lỗi không lộ ra ngoài, hai tầng báo mạng, điều khoản lần đầu, yêu cầu xóa tài khoản.</summary>
    public class SystemScreensTests
    {
        static readonly Lang[] Langs = { Lang.Vi, Lang.En };
        /// <summary>MÃ_LỖI, địa chỉ web, địa chỉ IP, tên công nghệ, dấu ngoặc tham số chưa điền.</summary>
        static readonly Regex Technical = new Regex(@"[A-Z]{2,}_[A-Z]|https?:|wss?:|\d+\.\d+\.\d+\.\d+|localhost|Colyseus|Node\.js|DravioServer|Exception|\{|\}",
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

        [Test]
        public void First_run_gate_needs_age_and_both_ticks()
        {
            Assert.AreEqual(BirthYearState.Missing, LegalPresenter.BirthYear("", 2026));
            Assert.AreEqual(BirthYearState.Missing, LegalPresenter.BirthYear("199", 2026));
            Assert.AreEqual(BirthYearState.Invalid, LegalPresenter.BirthYear("1800", 2026));
            Assert.AreEqual(BirthYearState.Invalid, LegalPresenter.BirthYear("2030", 2026));
            Assert.AreEqual(BirthYearState.TooYoung, LegalPresenter.BirthYear("2014", 2026));
            Assert.AreEqual(BirthYearState.Ok, LegalPresenter.BirthYear("2013", 2026));
            Assert.AreEqual("ui.gate.need_birth", LegalPresenter.BlockedKey(BirthYearState.Invalid, true, true));
            Assert.AreEqual("ui.gate.need_terms", LegalPresenter.BlockedKey(BirthYearState.Ok, false, false));
            Assert.AreEqual("ui.gate.need_privacy", LegalPresenter.BlockedKey(BirthYearState.Ok, true, false));
            Assert.IsNull(LegalPresenter.BlockedKey(BirthYearState.Ok, true, true));
            Assert.IsTrue(LegalPresenter.NeedsAcceptance(""));
            Assert.IsTrue(LegalPresenter.NeedsAcceptance("older"));
            Assert.IsFalse(LegalPresenter.NeedsAcceptance(LegalInfo.Version));
        }

        [Test]
        public void Legal_pages_are_complete_and_hold_no_placeholders()
        {
            foreach (var id in new[] { LegalPresenter.Terms, LegalPresenter.Privacy })
                foreach (var lang in Langs)
                {
                    var doc = LegalPresenter.Doc(id, lang);
                    Assert.AreEqual(6, doc.Sections.Count);
                    foreach (var text in doc.Sections.SelectMany(s => new[] { s.HeadingText, s.BodyText }).Concat(new[] { doc.TitleText, doc.NoteText }))
                    {
                        Assert.IsFalse(text.StartsWith("ui."), text);
                        Assert.IsFalse(text.Contains("["), "chỗ trống của bản nháp: " + text);
                    }
                }
            Assert.AreEqual(LegalPresenter.Terms, LegalPresenter.Doc("../x", Lang.Vi).Id, "đích lạ về Điều khoản");
        }

        [Test]
        public void Deletion_needs_the_exact_word_and_never_claims_to_be_sent()
        {
            Assert.IsTrue(AccountDeletePresenter.WordMatches(" xóa ", Lang.Vi));
            Assert.IsTrue(AccountDeletePresenter.WordMatches("XÓA".Normalize(System.Text.NormalizationForm.FormD), Lang.Vi), "bàn phím gõ dấu rời");
            Assert.IsFalse(AccountDeletePresenter.WordMatches("XOA", Lang.Vi));
            Assert.IsFalse(AccountDeletePresenter.WordMatches(null, Lang.En));
            Assert.IsTrue(AccountDeletePresenter.WordMatches("delete", Lang.En));
            StringAssert.Contains("uid-full-1234567890", AccountDeletePresenter.Request("uid-full-1234567890", "0.1.0", Lang.En));
            StringAssert.Contains("chưa được gửi", Loc.Get("ui.del.3.lead", Lang.Vi));
        }

        [Test]
        public void Boot_always_says_what_it_is_doing()
        {
            Assert.AreEqual("Đang kết nối…", BootPresenter.View(BootStep.Session, false, 1, 0, "1", "u", Lang.Vi).StageText);
            Assert.AreEqual("Đang tải đảo của bạn…", BootPresenter.View(BootStep.Bootstrap, false, 1, 0, "1", "u", Lang.Vi).StageText);
            Assert.AreEqual("Preparing your island…", BootPresenter.View(BootStep.Done, false, 1, 0, "1", "u", Lang.En).StageText);
        }
    }
}
