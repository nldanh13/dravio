using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Tài khoản (S56 account_view + S57 bước 1, H06 §10, wireframe W44/W45). Dòng Trạng thái (khách: chữ vàng "Chưa liên
    /// kết · dữ liệu chỉ ở máy này"), UID rút gọn + Sao chép, Khu vực (chỉ đọc). Khách: Liên kết tài khoản (64) → hộp chọn
    /// Google · Email (64) → <c>UI_account_view_link</c>. Đăng nhập hệ thống, màn xung đột, Đăng xuất và Xóa tài khoản chưa
    /// có (thiếu lớp Auth và thao tác). Mở từ Cài đặt → Tài khoản và thẻ nhắc liên kết.
    /// </summary>
    public sealed class AccountScreen : ViewBase
    {
        const float PanelW = 520;

        ScreenChrome _chrome;
        RectTransform _list, _area;
        UiButton _link;
        string _signature;
        AccountVM _vm;

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "account", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.acc.title");
            var panel = Ui.Panel(_chrome.Body, "Account", Tokens.RadiusL);
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0);
            rt.anchorMax = new Vector2(0.5f, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(PanelW, 0);
            rt.anchoredPosition = Vector2.zero;
            UxId.Tag(panel.gameObject, "acc.panel");
            var area = _area = Ui.Node("List", rt);
            Ui.Stretch(area, 16, 16, 12, 12 + Tokens.TouchPrimary + Tokens.Space2);
            _list = Ui.ScrollV(area, Tokens.Space2, out _);

            _link = Ui.Button(rt, ButtonKind.Primary, "", "acc.link");
            Ui.Place((RectTransform)_link.transform, Ui.BottomCenter, new Vector2(0, 12), new Vector2(PanelW - 32, Tokens.TouchPrimary));
            _link.Clicked += OpenProviders;
        }

        public override void Refresh()
        {
            var access = !Ctx.Campaign ? AccountAccess.Fixture :
                Ctx.CampaignRemoteRealm ? AccountAccess.RealmInvite : AccountAccess.PersonalIsland;
            _vm = AccountPresenter.View(Ctx.State, Loc.Current, access);
            _link.gameObject.SetActive(_vm.Link != null);
            Ui.Stretch(_area, 16, 16, 12, _vm.Link == null ? 12 : 12 + Tokens.TouchPrimary + Tokens.Space2);
            if (_vm.Link != null) ActionBinder.Apply(_link, _vm.Link);
            string sig = _vm.StatusText + _vm.Uid + _vm.RegionText + _vm.NoteText;
            if (sig == _signature) return;
            _signature = sig;
            Pve.Clear(_list);

            Row("acc.status", Loc.Get("ui.acc.status"), _vm.StatusText, _vm.Guest ? Tokens.Warning : Tokens.TextPrimary);
            var uidRow = Row("acc.uid", Loc.Get("ui.acc.uid"), _vm.UidText, Tokens.TextPrimary);
            var copy = Ui.Button(uidRow, ButtonKind.Secondary, Loc.Get("ui.leader.copy"), "acc.uid.copy", new Vector2(96, Tokens.TouchMin));
            Ui.Size(copy, null, Tokens.TouchMin);
            string uid = _vm.Uid;
            copy.Clicked += () =>
            {
                GUIUtility.systemCopyBuffer = uid;
                Ctx.Root.Toast(Loc.Get("ui.leader.copied"), ToastKind.Success);
            };
            Row("acc.region", Loc.Get("ui.acc.region"), _vm.RegionText, Tokens.TextPrimary);
            Ui.Text(_list, "Note", _vm.NoteText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.UpperLeft, true);
        }

        RectTransform Row(string uxId, string label, string value, Color valueColor)
        {
            var row = Ui.Node("Row", _list);
            Ui.Size(row, null, 56);
            UxId.Tag(row.gameObject, uxId);
            Ui.Column(row, Tokens.Space1).padding = new RectOffset(0, 0, 4, 4);
            Ui.Text(row, "Label", label, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Text(row, "Value", value, Tokens.TypeBody, valueColor, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            return row;
        }

        /// <summary>account_link bước 1: chọn nhà cung cấp (nút 64 có chữ). Hủy thì về, không lỗi.</summary>
        void OpenProviders()
        {
            if (_vm?.Link == null || !_vm.Link.Enabled) return;
            var options = _vm.ProviderOptions;
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "account_link",
                Title = Loc.Get("ui.acc.link"),
                Body = Loc.Get("ui.remind.body"),
                SecondaryLabel = Loc.Get("ui.btn.cancel"),
                BuildBody = (body, c) =>
                {
                    foreach (var o in options)
                    {
                        var b = Ui.Button(body, ButtonKind.Secondary, o.LabelText, o.UxId, new Vector2(280, Tokens.TouchPrimary));
                        Ui.Size(b, null, Tokens.TouchPrimary);
                        ActionBinder.Apply(b, o);
                        var a = o;
                        b.Clicked += () =>
                        {
                            c.Root.CloseDialog();
                            ActionBinder.Run(c, a);
                        };
                    }
                },
            });
        }
    }
}
