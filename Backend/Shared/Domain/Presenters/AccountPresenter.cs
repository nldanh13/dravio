using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Tài khoản (S56–S59, H06 §10, D01-Account-Detail §2). Khách: "Chưa liên kết" vàng + Liên kết tài khoản (64);
    /// đã liên kết: nhà cung cấp + email đã che. Liên kết gửi <c>UI_account_view_link</c> (provider, proof). Màn xung đột,
    /// đăng xuất và xóa tài khoản chưa có thao tác nên chưa hiện.
    /// </summary>
    public enum AccountAccess { Fixture, PersonalIsland, RealmInvite }

    public static class AccountPresenter
    {
        public const string LinkEndpoint = "UI_account_view_link";
        /// <summary>Nhà cung cấp trên Android (S57 §1); iOS thêm Apple.</summary>
        public static readonly string[] Providers = { "google", "email" };
        /// <summary>Bằng chứng giả thay cho token đăng nhập hệ thống (chưa có lớp Auth): máy chủ giả chỉ nhận mã này.</summary>
        public const string FakeProof = "fake_proof";
        public const long ReminderSnoozeSeconds = 7 * 86400;
        public const long ReminderMinPlaySeconds = 86400;
        public const long ReminderSessionGraceSeconds = 60;
        public const int ReminderHq = 3;

        /// <summary>"thuthu@gmail.com" → "t•••@gmail.com".</summary>
        public static string MaskEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return "";
            int at = email.IndexOf('@');
            if (at <= 0) return email;
            return email.Substring(0, 1) + "•••" + email.Substring(at);
        }

        public static AccountVM View(IslandState s, Lang lang, AccountAccess access = AccountAccess.Fixture)
        {
            var a = s.Account;
            var vm = new AccountVM
            {
                Guest = a.LinkedProvider == null,
                Uid = a.Uid,
                UidText = LeaderPresenter.ShortUid(a.Uid),
                RegionText = Loc.Get("ui.acc.region." + a.Region, lang),
                NoteText = Loc.Get("ui.acc.region_note", lang),
            };
            // The campaign has no reviewed OAuth contract. Do not expose fake
            // proofs or treat an imported snapshot field as verified linkage.
            if (access != AccountAccess.Fixture)
            {
                vm.Guest = true;
                bool realm = access == AccountAccess.RealmInvite;
                vm.StatusText = Loc.Get(realm ? "ui.acc.realm_invite" : "ui.acc.personal_island", lang);
                vm.NoteText = Loc.Get(realm ? "ui.acc.realm_invite_note" : "ui.acc.personal_note", lang);
                if (realm) vm.RegionText = Loc.Get("ui.acc.realm_configured_region", lang);
                return vm;
            }
            vm.StatusText = vm.Guest ? Loc.Get("ui.acc.guest", lang)
                : Loc.Get("ui.acc.provider." + a.LinkedProvider, lang) + (a.LinkedEmail != null ? " · " + MaskEmail(a.LinkedEmail) : "");
            if (vm.Guest)
            {
                vm.Link = new ActionVM { UxId = "acc.link", LabelText = Loc.Get("ui.acc.link", lang) };
                foreach (var p in Providers)
                {
                    var opt = DragonPresenter.WriteAction(s, lang, "link.provider." + p, LinkEndpoint,
                        Loc.Get("ui.acc.provider." + p, lang), "account_link", null);
                    opt.Payload = "provider=" + p + "&proof=" + FakeProof;
                    vm.ProviderOptions.Add(opt);
                }
                if (!s.Online)
                {
                    vm.Link.Enabled = false;
                    vm.Link.DisabledReasonText = Loc.Get("ui.reason.offline", lang);
                }
            }
            return vm;
        }

        /// <summary>
        /// Thẻ nhắc liên kết (S59 §4): khách, chơi ≥ 24 giờ hoặc Nhà chính 3; không trong 60 giây đầu phiên, không khi có
        /// hộp thoại khác; đã chạm Liên kết thì thôi trong ngày (tối đa 1 lần/ngày); "Để sau 7 ngày" thì im tới hạn.
        /// </summary>
        public static bool ShowReminder(IslandState s, long now, long sessionStart, bool dialogOpen, long shownDay, long snoozeUntil)
        {
            var a = s.Account;
            if (a.LinkedProvider != null || !a.TutorialDone || dialogOpen) return false;
            if (sessionStart < 0 || now - sessionStart < ReminderSessionGraceSeconds) return false;
            if (now < snoozeUntil) return false;
            // Đã chạm thẻ hôm nay (Liên kết) thì không hiện lại trong ngày.
            if (shownDay == QuestProgress.Day(now)) return false;
            bool played = a.CreatedAt > 0 && now - a.CreatedAt >= ReminderMinPlaySeconds;
            return played || a.HqLevel >= ReminderHq;
        }
    }
}
