using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Hộp thư K3 (S51, H06 §6, UX08 E3): tab Phần thưởng · Thông báo, danh sách trái 40% dòng 72, chi tiết phải 60%.
    /// Tab Báo cáo (báo cáo trận) là P3 nên ẩn. Nhận không hộp xác nhận (S51 chốt D21.39).
    /// </summary>
    public static class MailPresenter
    {
        public const string ClaimEndpoint = "UI_mail_claim";
        public const string ClaimAllEndpoint = "UI_mail_claim_all";
        public const int ExpiresSoonDays = 3;

        public static readonly string[] Tabs = { "reward", "notice" };

        public static bool Expired(MailState m, long now) => m.ExpiresAt.HasValue && m.ExpiresAt.Value <= now;

        /// <summary>Thư còn quà chưa nhận và chưa hết hạn (huy hiệu HUD, dòng todo).</summary>
        public static int UnclaimedCount(IslandState s, long now)
        {
            int n = 0;
            foreach (var m in s.Mail) if (m.HasRewards && m.ClaimedAt == null && !Expired(m, now)) n++;
            return n;
        }

        /// <summary>Thư nhận được bằng Nhận tất cả: có thưởng, chưa nhận, không chờ chỗ, không cần chọn.</summary>
        public static bool SafeToClaim(MailState m, long now) =>
            Payable(m) && !Expired(m, now);

        /// <summary>Thư tự nhập kho được khi hết hạn (D11-Detail §6.1).</summary>
        public static bool Payable(MailState m) =>
            m.HasRewards && m.ClaimedAt == null && m.WaitingReason == null && !m.NeedsChoice;

        public static MailRowState RowState(MailState m)
        {
            if (m.ClaimedAt != null) return MailRowState.Claimed;
            if (m.WaitingReason != null) return MailRowState.Waiting;
            return m.ReadAt == null ? MailRowState.Unread : MailRowState.Read;
        }

        static List<MailState> InTab(IslandState s, string tab, long now)
        {
            var list = s.Mail.FindAll(m => m.Kind == tab && !Expired(m, now));
            // Mới trước; thư đã nhận xuống cuối.
            list.Sort((a, b) =>
            {
                int c = (a.ClaimedAt != null).CompareTo(b.ClaimedAt != null);
                return c != 0 ? c : b.CreatedAt.CompareTo(a.CreatedAt);
            });
            return list;
        }

        public static MailScreenVM Screen(IslandState s, string tab, string selectedId, long now, Lang lang, P1Rules rules)
        {
            if (Array.IndexOf(Tabs, tab) < 0) tab = Tabs[0];
            var vm = new MailScreenVM { Tab = tab };
            foreach (var t in Tabs)
            {
                int unread = s.Mail.FindAll(m => m.Kind == t && m.ReadAt == null && !Expired(m, now)).Count;
                vm.Tabs.Add(new TabVM { Id = t, LabelText = Loc.Get("ui.mail.tab." + t, lang), Selected = t == tab, Count = unread });
            }

            var mails = InTab(s, tab, now);
            if (mails.Count == 0)
            {
                vm.EmptyText = Loc.Get("ui.mail.empty", lang);
                return vm;
            }
            var selected = mails.Find(m => m.Id == selectedId) ?? mails[0];
            int safe = 0;
            foreach (var m in mails)
            {
                if (SafeToClaim(m, now)) safe++;
                var state = RowState(m);
                var row = new MailRowVM
                {
                    MailId = m.Id,
                    State = state,
                    Unread = m.ReadAt == null,
                    HasRewards = m.HasRewards,
                    TitleText = m.Title.Get(lang),
                    AgeText = Loc.Format("ui.mail.ago", lang, ("t", Ago(now - m.CreatedAt, lang))),
                    Selected = m == selected,
                };
                if (state == MailRowState.Waiting) row.WaitingText = Loc.Get("ui.mail.waiting", lang);
                else if (m.ExpiresAt.HasValue && m.ClaimedAt == null)
                {
                    long days = Math.Max(1, (m.ExpiresAt.Value - now + 86399) / 86400);
                    row.ExpiresText = Loc.Format("ui.mail.expires", lang, ("n", days.ToString()));
                    row.ExpiresSoon = days <= ExpiresSoonDays;
                }
                vm.Rows.Add(row);
            }
            vm.Detail = Detail(s, selected, now, lang, rules);
            // Nhận tất cả chỉ nhận thư an toàn; ẩn khi không có (H06 §6).
            if (tab == "reward" && safe > 0)
            {
                vm.ClaimAll = DragonPresenter.WriteAction(s, lang, "mail.claim_all", ClaimAllEndpoint,
                    Loc.Get("ui.mail.claim_all", lang), pendingKey: "mail_all", blockedReasonKey: null);
                var ids = new List<string>();
                foreach (var m in mails) if (SafeToClaim(m, now)) ids.Add(m.Id);
                vm.ClaimAll.Payload = "entitlement_ids=" + string.Join(",", ids);
            }
            return vm;
        }

        public static MailDetailVM Detail(IslandState s, MailState m, long now, Lang lang, P1Rules rules)
        {
            var vm = new MailDetailVM
            {
                MailId = m.Id,
                TitleText = m.Title.Get(lang),
                MetaText = Loc.Format("ui.mail.ago", lang, ("t", Ago(now - m.CreatedAt, lang))),
                BodyText = m.Body.Get(lang),
            };
            foreach (var r in m.Rewards) vm.Rewards.Add(QuestPresenter.Reward(r, lang, rules.Quests));
            if (!m.HasRewards) return vm;
            if (m.ClaimedAt != null)
            {
                vm.ClaimedText = Loc.Get("ui.quest.claimed", lang);
                return vm;
            }
            string reason = m.WaitingReason != null ? "ui.mail.wait." + m.WaitingReason : null;
            vm.Claim = DragonPresenter.WriteAction(s, lang, "mail.claim", ClaimEndpoint, Loc.Get("ui.quest.claim", lang),
                pendingKey: "mail:" + m.Id, blockedReasonKey: reason);
            vm.Claim.TargetId = m.Id;
            if (m.WaitingReason == "egg_storage_full")
            {
                var nest = s.Buildings.Find(b => b.TypeId == "BLD_003");
                if (nest != null)
                    vm.GoFree = new ActionVM { UxId = "mail.go_free", LabelText = Loc.Get("ui.mail.go_nest", lang), Target = "building?id=" + nest.Id };
            }
            return vm;
        }

        /// <summary>Tuổi thư: phút / giờ / ngày, làm tròn xuống.</summary>
        public static string Ago(long seconds, Lang lang)
        {
            if (seconds < 3600) return Loc.Format("ui.time.minutes", lang, ("n", Math.Max(1, seconds / 60).ToString()));
            if (seconds < 86400) return Loc.Format("ui.time.hours", lang, ("n", (seconds / 3600).ToString()));
            return Loc.Format("ui.time.days", lang, ("n", (seconds / 86400).ToString()));
        }
    }
}
