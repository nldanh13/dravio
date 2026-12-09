using System.Text;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Hộp thư, mẫu K3 (S51, H06 §6, UX08 E3). Thanh trên: ‹ · "Hộp thư" · Nhận tất cả (48, chỉ thư an toàn) · ×.
    /// Tab Phần thưởng · Thông báo (huy hiệu chưa đọc). Trái 40%: dòng 72 (chưa đọc đậm + chấm, "Còn {n} ngày",
    /// "Chờ chỗ trống", đã nhận mờ). Phải 60%: nội dung, thưởng, Nhận (64) hoặc lý do khóa + "Tới Tổ rồng".
    /// Mở thư đánh dấu đọc ngay (mail.read không đổi tài sản, H06 §6). Deeplink: <c>mail?tab=reward|notice</c>.
    /// Chưa có "Xóa thư đã nhận": screen_actions không có lệnh xóa thư.
    /// </summary>
    public sealed class MailScreen : ViewBase
    {
        const float RowH = 72;

        ScreenChrome _chrome;
        UiButton _claimAll;
        RectTransform _tabs, _list, _detail;
        string _tab, _selected, _signature;
        MailScreenVM _vm;

        protected override void Build()
        {
            _tab = Link.Arg("tab") ?? "reward";
            _chrome = ScreenChrome.Build((RectTransform)transform, "mail", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.mail.title");
            _claimAll = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "mail.claim_all");
            _claimAll.Clicked += ClaimAll;

            _tabs = Ui.Node("Tabs", _chrome.Body);
            _tabs.anchorMin = new Vector2(0, 1);
            _tabs.anchorMax = new Vector2(1, 1);
            _tabs.pivot = new Vector2(0.5f, 1);
            _tabs.sizeDelta = new Vector2(0, Tokens.TabHeight);
            Ui.Row(_tabs, Tokens.Space2);
            UxId.Tag(_tabs.gameObject, "mail.tabs");

            var left = Ui.Node("ListArea", _chrome.Body);
            left.anchorMin = new Vector2(0, 0);
            left.anchorMax = new Vector2(0.4f, 1);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-Tokens.Space2, -(Tokens.TabHeight + Tokens.Space2));
            _list = Ui.ScrollV(left, Tokens.Space2, out _);

            var right = Ui.Panel(_chrome.Body, "Detail", Tokens.RadiusM);
            _detail = right.rectTransform;
            _detail.anchorMin = new Vector2(0.4f, 0);
            _detail.anchorMax = new Vector2(1, 1);
            _detail.offsetMin = new Vector2(Tokens.Space2, 0);
            _detail.offsetMax = new Vector2(0, -(Tokens.TabHeight + Tokens.Space2));
            UxId.Tag(right.gameObject, "mail.detail");
        }

        public override void Tick() { }

        public override void Refresh()
        {
            _vm = MailPresenter.Screen(Ctx.State, _tab, _selected, Ctx.Now, Loc.Current, Ctx.Rules);
            _tab = _vm.Tab;
            _selected = _vm.Detail?.MailId;
            MarkRead(_selected);

            _claimAll.gameObject.SetActive(_vm.ClaimAll != null);
            if (_vm.ClaimAll != null)
            {
                ActionBinder.Apply(_claimAll, _vm.ClaimAll);
                Ui.FitWidth(_claimAll, 140);
            }

            string sig = Signature(_vm);
            if (sig == _signature) return;
            _signature = sig;

            Clear(_tabs);
            foreach (var t in _vm.Tabs)
            {
                var b = Ui.Button(_tabs, ButtonKind.Flat, t.LabelText, "mail.tab." + t.Id);
                Ui.FitWidth(b, 128);
                b.SetSelected(t.Selected);
                if (t.Count > 0)
                {
                    var badge = Ui.Badge(b.transform);
                    badge.Set(t.Count, false);
                    Ui.Place((RectTransform)badge.transform, Ui.TopRight, new Vector2(-2, -2), ((RectTransform)badge.transform).sizeDelta);
                }
                string id = t.Id;
                b.Clicked += () =>
                {
                    if (_tab == id) return;
                    _tab = id;
                    _selected = null;
                    Refresh();
                };
            }

            Clear(_list);
            Clear(_detail);
            if (_vm.EmptyText != null)
            {
                var empty = Ui.Text(_detail, "Empty", _vm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter);
                Ui.Stretch(empty.rectTransform);
                UxId.Tag(empty.gameObject, "mail.empty");
                return;
            }
            foreach (var r in _vm.Rows) AddRow(r);
            BuildDetail(_vm.Detail);
        }

        /// <summary>mail.read: đổi giao diện ngay, không chờ biên nhận (ngoại lệ duy nhất, không đổi tài sản).</summary>
        void MarkRead(string id)
        {
            var m = id != null ? Ctx.State.MailById(id) : null;
            if (m == null || m.ReadAt != null) return;
            m.ReadAt = Ctx.Now;
            Ctx.State.NotifyChanged();
        }

        static string Signature(MailScreenVM vm)
        {
            var sb = new StringBuilder(vm.Tab);
            foreach (var t in vm.Tabs) sb.Append('|').Append(t.LabelText).Append(t.Count);
            foreach (var r in vm.Rows) sb.Append('|').Append(r.MailId).Append(r.State).Append(r.Unread).Append(r.Selected).Append(r.TitleText).Append(r.ExpiresText);
            var d = vm.Detail;
            if (d != null) sb.Append('|').Append(d.MailId).Append(d.Claim?.Pending).Append(d.Claim?.Enabled).Append(d.ClaimedText);
            return sb.ToString();
        }

        static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                var child = rt.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        void AddRow(MailRowVM r)
        {
            bool dim = r.State == MailRowState.Claimed;
            var row = Ui.Image(_list, "Row_" + r.MailId, r.Selected ? Tokens.Pal("selected", "#36485A") : Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            Ui.Size(row, null, RowH);
            UxId.Tag(row.gameObject, "mail.row");
            var rt = row.rectTransform;
            if (r.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);

            // Biểu tượng loại: quà hoặc thư; chấm chưa đọc ở góc.
            var icon = Ui.Image(rt, "Kind", dim ? Tokens.BgPanelOpaque : r.HasRewards ? Tokens.Pal("reward", "#D9A93A") : Tokens.Placeholder, 10);
            Ui.Place(icon.rectTransform, Ui.MiddleLeft, new Vector2(10, 0), new Vector2(40, 40));
            if (r.Unread)
            {
                var dot = Ui.Image(rt, "Unread", Tokens.BrandPrimary, 5);
                Ui.Place(dot.rectTransform, Ui.TopLeft, new Vector2(6, -6), new Vector2(10, 10));
            }

            var title = Ui.Text(rt, "Title", r.TitleText, Tokens.TypeBody, dim ? Tokens.TextSecondary : Tokens.TextPrimary, TextAnchor.MiddleLeft,
                false, r.Unread ? FontStyle.Bold : FontStyle.Normal);
            Ui.Place(title.rectTransform, Ui.TopLeft, new Vector2(60, -10), new Vector2(0, 22));
            title.rectTransform.anchorMax = new Vector2(1, 1);
            title.rectTransform.offsetMax = new Vector2(-8, -10);

            string sub = r.State == MailRowState.Claimed ? r.AgeText + " · " + Loc.Get("ui.quest.claimed")
                : r.WaitingText ?? (r.ExpiresText != null ? r.AgeText + " · " + r.ExpiresText : r.AgeText);
            var color = r.WaitingText != null ? Tokens.Pal("waiting", "#F2C94C") : r.ExpiresSoon ? Tokens.Warning : Tokens.TextSecondary;
            var meta = Ui.Text(rt, "Meta", sub, Tokens.TypeCaption, color, TextAnchor.MiddleLeft);
            Ui.Place(meta.rectTransform, Ui.BottomLeft, new Vector2(60, 10), new Vector2(0, 18));
            meta.rectTransform.anchorMax = new Vector2(1, 0);
            meta.rectTransform.offsetMax = new Vector2(-8, 28);

            var btn = row.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            string id = r.MailId;
            btn.onClick.AddListener(() =>
            {
                _selected = id;
                Refresh();
            });
        }

        void BuildDetail(MailDetailVM d)
        {
            var col = Ui.Node("Content", _detail);
            Ui.Stretch(col, 16, 16, 12, RowH + 8);
            Ui.Column(col, Tokens.Space2);
            var title = Ui.Text(col, "Title", d.TitleText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Size(title, null, 28);
            var meta = Ui.Text(col, "Meta", d.MetaText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft);
            Ui.Size(meta, null, 18);
            var body = Ui.Text(col, "Body", d.BodyText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Size(body, null, 64);

            if (d.Rewards.Count > 0)
            {
                var rewards = Ui.Node("Rewards", col);
                Ui.Row(rewards, Tokens.Space3);
                Ui.Size(rewards, null, 48);
                UxId.Tag(rewards.gameObject, "mail.rewards");
                foreach (var w in d.Rewards) AddReward(rewards, w);
            }

            var actions = Ui.Node("Actions", _detail);
            Ui.Place(actions, Ui.BottomRight, new Vector2(-12, 8), new Vector2(10, RowH - 8));
            Ui.Row(actions, Tokens.Space2, TextAnchor.MiddleRight).childForceExpandHeight = false;
            actions.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            if (d.GoFree != null)
            {
                var go = Ui.Button(actions, ButtonKind.Secondary, d.GoFree.LabelText, d.GoFree.UxId);
                Ui.FitWidth(go, 140);
                string target = d.GoFree.Target;
                go.Clicked += () =>
                {
                    Ctx.Root.CloseAllScreens();
                    Ctx.Root.Open(target);
                };
            }
            if (d.Claim != null)
            {
                var claim = Ui.Button(actions, ButtonKind.Primary, d.Claim.LabelText, "mail.claim");
                ActionBinder.Apply(claim, d.Claim);
                Ui.FitWidth(claim, 140);
                var a = d.Claim;
                string mailId = d.MailId;
                claim.Clicked += () =>
                {
                    var m = Ctx.State.MailById(mailId);
                    var popup = m != null && m.HasRewards ? RewardPresenter.Popup(Ctx.State, m.Rewards, Loc.Current, Ctx.Rules.Quests) : null;
                    Ctx.Bus.Send(a.Endpoint, a.TargetId, a.PendingKey, r =>
                    {
                        // S62: nhận một thư có quà → reward_popup; "Nhận tất cả" vẫn gộp một toast.
                        if (r.Accepted && popup != null) Ctx.Root.ShowDialog(RewardPopup.Spec(popup));
                    });
                };
            }
            else if (d.ClaimedText != null)
            {
                var t = Ui.Text(actions, "Claimed", d.ClaimedText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleRight);
                Ui.Size(t, 120, 48);
            }
        }

        static void AddReward(RectTransform parent, RewardVM w)
        {
            var cell = Ui.Image(parent, "Reward_" + w.Id, Tokens.BgRaised, 8);
            Ui.Size(cell, 96, 48);
            if (w.IsResource)
            {
                var icon = ResourceIcon.Create(cell.rectTransform, w.Id, 24);
                Ui.Place(icon, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(24, 24));
            }
            else
            {
                var chip = Ui.Image(cell.rectTransform, "Chip", Tokens.Placeholder, 6);
                Ui.Place(chip.rectTransform, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(28, 24));
                var t = Ui.Text(chip.rectTransform, "Initial", w.Initial ?? "", Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(t.rectTransform);
            }
            var amount = Ui.Text(cell.rectTransform, "Amount", w.IsResource || w.Id.StartsWith("ITM") ? "×" + w.AmountText : w.NameText,
                Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft);
            Ui.Stretch(amount.rectTransform, 40, 4, 0, 0);
        }

        /// <summary>UI_mail_claim_all: chỉ thư an toàn; tóm tắt "Đã nhận {n} thư · {m} thư cần mở" (S51 §4).</summary>
        void ClaimAll()
        {
            var a = _vm?.ClaimAll;
            if (a == null) return;
            int needOpen = 0;
            foreach (var m in Ctx.State.Mail)
                if (m.Kind == "reward" && m.HasRewards && m.ClaimedAt == null && !MailPresenter.SafeToClaim(m, Ctx.Now)
                    && !MailPresenter.Expired(m, Ctx.Now)) needOpen++;
            Ctx.Bus.Send(a.Endpoint, null, a.PendingKey, r =>
            {
                if (!r.Accepted) return;
                Ctx.Root.Toast(Loc.Format("ui.mail.claim_all_done", ("n", r.MailClaimed.Count.ToString()), ("m", (needOpen + r.MailSkipped).ToString())),
                    ToastKind.Success);
            }, a.Payload);
        }
    }
}
