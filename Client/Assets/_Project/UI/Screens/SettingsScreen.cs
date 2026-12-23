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
    /// Cài đặt, mẫu K3 (S55, H06 §8, UX08 E6): cột 8 tab dọc 56 dp cuộn được, dòng 72 dp (nhãn trái, điều khiển phải,
    /// mô tả phụ dưới nhãn), đổi có hiệu lực ngay, không nút Lưu. Chân trang: phiên bản app + dữ liệu.
    /// Thanh trượt âm lượng kéo được, nghe thử ngay khi kéo, thả tay mới lưu; −/+ 48 dp đổi từng bước 10.
    /// </summary>
    public sealed class SettingsScreen : ViewBase
    {
        const float RowH = 64, TabW = 160, LabelW = 190, LinkW = 112;

        /// <summary>Giữ tab qua lần dựng lại UI (đổi cỡ chữ/tương phản/ngôn ngữ).</summary>
        static string _lastTab = "audio";

        ScreenChrome _chrome;
        RectTransform _tabs, _rows, _rowsArea;
        Text _footer;
        string _tab;

        protected override void Build()
        {
            _tab = Link.Arg("tab") ?? _lastTab;
            _chrome = ScreenChrome.Build((RectTransform)transform, "settings", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.set.title");

            var tabsArea = Ui.Node("TabsArea", _chrome.Body);
            tabsArea.anchorMin = new Vector2(0, 0);
            tabsArea.anchorMax = new Vector2(0, 1);
            tabsArea.pivot = new Vector2(0, 0.5f);
            tabsArea.offsetMin = Vector2.zero;
            tabsArea.offsetMax = new Vector2(TabW, 0);
            _tabs = Ui.ScrollV(tabsArea, 2, out _);
            UxId.Tag(tabsArea.gameObject, "settings.tabs");

            var rowsArea = Ui.Node("RowsArea", _chrome.Body);
            _rowsArea = rowsArea;
            rowsArea.anchorMin = new Vector2(0, 0);
            rowsArea.anchorMax = new Vector2(1, 1);
            rowsArea.offsetMin = new Vector2(TabW + Tokens.Space3, 24);
            rowsArea.offsetMax = Vector2.zero;
            _rows = Ui.ScrollV(rowsArea, Tokens.Space2, out _);

            _footer = Ui.Text(_chrome.Body, "Footer", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
            Ui.Place(_footer.rectTransform, Ui.BottomRight, Vector2.zero, new Vector2(520, 20));
            UxId.Tag(_footer.gameObject, "settings.footer");
        }

        public override void Tick() { }

        void LateUpdate()
        {
            if (_footer == null) return;
            // Dòng phiên bản chỉ nằm dưới cột phải, để cột tab dùng hết chiều cao.
            float width = _chrome.Body.rect.width - TabW - Tokens.Space3;
            if (width <= 0) return;
            float height = Ui.TextHeight(_footer, width, 20);
            if (_footer.rectTransform.sizeDelta != new Vector2(width, height))
                Ui.Place(_footer.rectTransform, Ui.BottomRight, Vector2.zero, new Vector2(width, height));
            var rowsOffset = _rowsArea.offsetMin;
            rowsOffset.y = height + Tokens.Space2;
            if (_rowsArea.offsetMin != rowsOffset) _rowsArea.offsetMin = rowsOffset;
        }

        public override void Refresh()
        {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (Ctx.Campaign && _tab == "account") _tab = "support";
#endif
            var vm = SettingsPresenter.Screen(SettingsStore.Current, _tab, Ctx.State, Ctx.Uid, Application.version,
                Ctx.Rules.DataVersion, SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 4096, Loc.Current);
            _tab = _lastTab = vm.Tab;
            _footer.text = vm.UpdateText != null ? "● " + vm.UpdateText + " · " + vm.FooterText : vm.FooterText;

            Clear(_tabs);
            foreach (var t in vm.Tabs)
            {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                if (Ctx.Campaign && t.Id == "account") continue;
#endif
                var b = Ui.Button(_tabs, ButtonKind.Flat, t.LabelText, "settings.tab." + t.Id);
                Ui.Size(b, null, Tokens.TouchMin);
                b.SetSelected(t.Selected);
                string id = t.Id;
                b.Clicked += () =>
                {
                    if (_tab == id) return;
                    _tab = id;
                    Refresh();
                };
            }

            Clear(_rows);
            foreach (var r in vm.Rows)
            {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                if (Ctx.Campaign && (r.Key == "report_bug" || r.Target == "account_view")) continue;
#endif
                AddRow(r);
            }
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_tab == "support" && Ctx.CampaignRealtime && RealmPanel.Available(Ctx))
            {
                var support = Ui.Button(_rows, ButtonKind.Secondary, Loc.Get("ui.realm.cs.title"), "settings.support.realm");
                Ui.Size(support, null, Tokens.TouchMin);
                support.Clicked += () => RealmPanel.OpenSupport((RectTransform)transform, Ctx);
            }
#endif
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

        void Change(string key, string option = null, int delta = 0)
        {
            bool rebuild = SettingsStore.Set(SettingsPresenter.Apply(SettingsStore.Current, key, option, delta));
            if (rebuild) Ctx.Root.RebuildAll(); // cỡ chữ / tương phản: dựng lại, giữ màn đang mở
            else if (key != "lang") Refresh();
            // Nghe/cảm nhận ngay mức vừa đặt.
            if (key == "sfx") Dravio.Core.Audio.Sfx.Play(Dravio.Core.Audio.SfxCue.Primary);
            else if (key == "vibration") Dravio.Core.Haptics.Play(Dravio.Core.HapticKind.Confirm, Time.unscaledTimeAsDouble);
        }

        void AddRow(SettingRowVM r)
        {
            var row = Ui.Image(_rows, "Row_" + r.Key, Tokens.BgRaised, Tokens.RadiusM);
            Ui.Size(row, null, r.Kind == SettingKind.Note ? 48 : RowH);
            UxId.Tag(row.gameObject, r.UxId);
            var rt = row.rectTransform;

            // Cỡ chữ thường: nhãn bên trái, nút bên phải trên cùng một dòng; cỡ chữ lớn thì xếp dọc.
            bool beside = BottomCard.Beside && r.Kind != SettingKind.Note;
            var labels = rt;
            if (beside)
            {
                Ui.Row(rt, Tokens.Space3).padding = new RectOffset(14, 12, 8, 8);
                labels = Ui.Node("Labels", rt);
                Ui.Column(labels, 2);
                Ui.Size(labels, LabelW, null, r.Kind == SettingKind.Slider || r.Kind == SettingKind.Choice ? 0 : 1);
            }
            else Ui.Column(rt, Tokens.Space2).padding = new RectOffset(16, 16, 12, 12);
            Ui.Text(labels, "Label", r.LabelText, r.Kind == SettingKind.Note ? Tokens.TypeCaption : Tokens.TypeBody,
                r.Kind == SettingKind.Note ? Tokens.TextSecondary : Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            if (r.DescText != null || r.WarningText != null)
            {
                Ui.Text(labels, "Desc", r.WarningText ?? r.DescText, Tokens.TypeCaption, r.WarningText != null ? Tokens.Warning : Tokens.TextSecondary,
                    TextAnchor.UpperLeft, true);
            }

            if (r.Kind == SettingKind.Note) return;

            var ctrl = Ui.Node("Control", rt);
            if (r.Kind == SettingKind.Slider) Ui.Row(ctrl, Tokens.Space2, TextAnchor.MiddleRight);
            else if (beside && r.Kind != SettingKind.Choice) Ui.Row(ctrl, Tokens.Space2, TextAnchor.MiddleRight);
            else Ui.WrapRow(ctrl, Tokens.Space2);
            if (!beside) Ui.Size(ctrl, null, Tokens.TouchMin);
            else if (r.Kind == SettingKind.Slider || r.Kind == SettingKind.Choice) Ui.Size(ctrl, 0, Tokens.TouchMin, 1);
            else Ui.Size(ctrl, r.Kind == SettingKind.Info ? 320 : r.Kind == SettingKind.Link ? LinkW : 160, Tokens.TouchMin, 0);

            switch (r.Kind)
            {
                case SettingKind.Slider:
                {
                    var minus = Ui.Button(ctrl, ButtonKind.Secondary, "−", r.UxId + ".minus");
                    Ui.Size(minus, 48, 48);
                    minus.SetEnabled(r.Enabled && r.Value > 0, r.DisabledReasonText);
                    minus.Clicked += () => Change(r.Key, delta: -SettingsPresenter.SliderStep);
                    var bar = Ui.Bar(ctrl, "Bar", r.Enabled ? Tokens.BrandPrimary : Tokens.TextDisabled, 12);
                    Ui.Size(bar, null, 12, 1);
                    bar.Set(r.Value / 100f);
                    // Reserve all three digits while dragging; changing from 0
                    // to 100 must not outgrow the initial value's narrow slot.
                    var v = Ui.Text(ctrl, "Value", "100", Tokens.TypeNumber, r.Enabled ? Tokens.TextPrimary : Tokens.TextDisabled, TextAnchor.MiddleCenter);
                    float valueWidth = Mathf.Max(44, v.preferredWidth + 8);
                    v.text = r.ValueText;
                    Ui.Size(v, valueWidth, 48);
                    if (r.Enabled)
                    {
                        // Kéo/chạm thẳng lên thanh (vùng chạm cao 48 dp quanh thanh 12 dp); thả tay mới lưu.
                        var drag = SliderDrag.Attach(bar, v, r.Value, r.UxId + ".drag");
                        string key = r.Key;
                        drag.Previewed += value => SettingsStore.PreviewAudio(
                            SettingsPresenter.Apply(SettingsStore.Current, key, value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                        drag.Committed += value => Change(key, value.ToString());
                    }
                    var plus = Ui.Button(ctrl, ButtonKind.Secondary, "+", r.UxId + ".plus");
                    Ui.Size(plus, 48, 48);
                    plus.SetEnabled(r.Enabled && r.Value < 100, r.DisabledReasonText);
                    plus.Clicked += () => Change(r.Key, delta: SettingsPresenter.SliderStep);
                    break;
                }
                case SettingKind.Toggle:
                {
                    // Công tắc là trạng thái, không phải nút chính: bật = nền vàng kem, tắt = kem.
                    var b = Ui.Button(ctrl, ButtonKind.Secondary, r.StateText, r.UxId + ".toggle");
                    b.SetSelected(r.On);
                    Ui.Size(b, 112, 48);
                    b.SetEnabled(r.Enabled, r.DisabledReasonText);
                    b.Clicked += () => Change(r.Key);
                    break;
                }
                case SettingKind.Choice:
                    foreach (var o in r.Options)
                    {
                        var b = Ui.Button(ctrl, ButtonKind.Flat, o.LabelText, r.UxId + "." + o.Id);
                        // Chữ 16 sp, ô hẹp hơn: bốn lựa chọn Chất lượng nằm một hàng.
                        b.Label.fontSize = Tokens.TypeBody;
                        Ui.FitWidth(b, 56);
                        Ui.Size(b, null, 48);
                        b.SetSelected(o.Selected);
                        b.SetEnabled(r.Enabled, r.DisabledReasonText);
                        string id = o.Id;
                        b.Clicked += () => { if (!o.Selected) Change(r.Key, id); };
                    }
                    break;
                case SettingKind.Link:
                {
                    // Viên phụ có chữ, không phải dấu › trơ trên nền: Điều khoản, Chính sách, Xóa tài khoản đều trông bấm được.
                    var b = Ui.Button(ctrl, ButtonKind.Secondary, Loc.Get("ui.btn.open") + " ›", r.UxId + ".open");
                    Ui.Size(b, LinkW, Tokens.TouchMin);
                    b.SetEnabled(r.Enabled, r.DisabledReasonText);
                    string target = r.Target;
                    b.Clicked += () => { if (target != null) Ctx.Root.Open(target); };
                    break;
                }
                case SettingKind.Info:
                {
                    var v = Ui.Text(ctrl, "Value", r.ValueText, Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight, true);
                    Ui.Size(v, 120, 48, 1);
                    var b = Ui.Button(ctrl, ButtonKind.Secondary, r.ButtonText, r.UxId + ".copy");
                    Ui.FitWidth(b, 112);
                    string text = r.CopyText ?? r.ValueText;
                    b.Clicked += () =>
                    {
                        GUIUtility.systemCopyBuffer = text;
                        Ctx.Root.Toast(Loc.Get("ui.set.copied"), ToastKind.Success);
                    };
                    break;
                }
                case SettingKind.Button:
                {
                    var b = Ui.Button(ctrl, ButtonKind.Secondary, r.ButtonText, r.UxId + ".open");
                    Ui.FitWidth(b, 140);
                    b.SetEnabled(r.Enabled, r.DisabledReasonText);
                    b.Clicked += OpenReport;
                    break;
                }
            }
        }

        // ── Gửi báo lỗi (UI_settings_report_bug → support.report) ─────────────

        void OpenReport()
        {
            string text = "";
            bool attach = true;
            InputField field = null;
            var spec = new DialogSpec
            {
                Id = "settings.report",
                Title = Loc.Get("ui.set.report"),
                PrimaryLabel = Loc.Get("ui.set.report.send"),
                SecondaryLabel = Loc.Get("ui.btn.cancel"),
                BuildBody = (body, ctx) =>
                {
                    if (field != null) text = field.text;
                    field = Input(body, text);
                    var t = Ui.Button(body, ButtonKind.Secondary,
                        Loc.Get("ui.set.report.attach") + " · " + Loc.Get(attach ? "ui.set.on" : "ui.set.off"), "settings.report.attach");
                    Ui.Size(t, null, 48);
                    t.SetSelected(attach); // công tắc: bật = nền vàng kem; nút vàng duy nhất của hộp là Gửi
                    t.Clicked += () =>
                    {
                        attach = !attach;
                        t.SetSelected(attach);
                        t.SetLabel(Loc.Get("ui.set.report.attach") + " · " + Loc.Get(attach ? "ui.set.on" : "ui.set.off"));
                    };
                },
                OnPrimary = () =>
                {
                    string desc = field != null ? field.text : text;
                    if (desc.Trim().Length < SettingsPresenter.ReportMinChars)
                    {
                        Ctx.Root.Toast(Loc.Get("ui.set.report.short"), ToastKind.Info);
                        return;
                    }
                    string payload = "description=" + System.Uri.EscapeDataString(desc) + "&attach_log=" + (attach ? "1" : "0")
                        + "&app_version=" + System.Uri.EscapeDataString(Application.version);
                    Ctx.Bus.Send(SettingsPresenter.ReportEndpoint, null, "report_bug", r =>
                    {
                        if (r.Accepted) Ctx.Root.Toast(Loc.Format("ui.set.report.sent", ("id", r.TicketId)), ToastKind.Success);
                    }, payload);
                },
            };
            Ctx.Root.ShowDialog(spec);
        }

        static InputField Input(RectTransform parent, string value)
        {
            var bg = Ui.Image(parent, "Input", Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            Ui.Size(bg, null, 96);
            UxId.Tag(bg.gameObject, "settings.report.text");
            var text = Ui.Text(bg.rectTransform, "Text", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Stretch(text.rectTransform, 12, 12, 8, 8);
            text.supportRichText = false;
            var hint = Ui.Text(bg.rectTransform, "Placeholder", Loc.Get("ui.set.report.hint"), Tokens.TypeBody, Tokens.TextDisabled, TextAnchor.UpperLeft, true);
            Ui.Stretch(hint.rectTransform, 12, 12, 8, 8);
            var f = bg.gameObject.AddComponent<InputField>();
            f.textComponent = text;
            f.placeholder = hint;
            f.lineType = InputField.LineType.MultiLineNewline;
            f.characterLimit = 1000;
            f.text = value;
            return f;
        }
    }
}
