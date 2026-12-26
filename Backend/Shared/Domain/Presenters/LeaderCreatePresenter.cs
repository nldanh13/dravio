using System.Collections.Generic;
using System.Text;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    public sealed class LeaderModelVM
    {
        public string UxId;
        public string Template;
        public string LabelText;
        public bool Selected;
    }

    public sealed class LeaderCreateVM
    {
        public string TitleText;
        public readonly List<LeaderModelVM> Models = new List<LeaderModelVM>();
        public string NameLabelText;
        public string NameHintText;
        /// <summary>Lỗi dưới ô tên (đỏ + "!"); null khi trống hoặc hợp lệ.</summary>
        public string ErrorText;
        public ActionVM Confirm;
    }

    /// <summary>
    /// S07 <c>leader_create</c> (UX08 A5, H06 §3). Gửi <c>leader.create</c> theo hợp đồng vertical-slice-wire-v1
    /// (payload <c>template</c> m|f, <c>name</c> 3–16). Kiểm phía client: 3–16 ký tự, chữ có dấu, số, khoảng trắng đơn.
    /// </summary>
    public static class LeaderCreatePresenter
    {
        public const string Endpoint = "leader.create";
        public static readonly string[] Templates = { "m", "f" };
        public const int NameMin = 3, NameMax = 16;

        /// <summary>Chuẩn hóa NFC để chữ có dấu gõ dạng tổ hợp vẫn tính 1 ký tự.</summary>
        public static string Normalize(string name) => (name ?? "").Normalize(NormalizationForm.FormC);

        /// <summary>Mã lỗi khóa (null = hợp lệ): "length" hoặc NAME_REJECTED (ký tự lạ, khoảng trắng đầu/cuối/kép).</summary>
        public static string Validate(string name)
        {
            name = Normalize(name);
            if (name.Length < NameMin || name.Length > NameMax) return "length";
            if (name[0] == ' ' || name[name.Length - 1] == ' ' || name.Contains("  ")) return "NAME_REJECTED";
            foreach (char c in name)
                if (c != ' ' && !char.IsLetterOrDigit(c)) return "NAME_REJECTED";
            return null;
        }

        public static string ErrorText(string code, Lang lang)
        {
            if (code == null) return null;
            return code == "length" ? Loc.Get("ui.lc.err.length", lang) : PlayerError.Text(code, lang);
        }

        /// <param name="serverError">Mã lỗi từ biên nhận gần nhất cho đúng tên đang gõ.</param>
        public static LeaderCreateVM View(IslandState s, string template, string name, string serverError, Lang lang)
        {
            var vm = new LeaderCreateVM
            {
                TitleText = Loc.Get("ui.lc.title", lang),
                NameLabelText = Loc.Get("ui.lc.name", lang),
                NameHintText = Loc.Format("ui.lc.name_hint", lang, ("min", NameMin.ToString()), ("max", NameMax.ToString())),
            };
            for (int i = 0; i < Templates.Length; i++)
            {
                string t = Templates[i];
                vm.Models.Add(new LeaderModelVM
                {
                    UxId = i == 0 ? "leader.model_a" : "leader.model_b",
                    Template = t,
                    LabelText = Loc.Get("ui.lc.model." + t, lang),
                    Selected = t == template,
                });
            }
            string n = Normalize(name);
            string local = n.Length == 0 ? null : Validate(n);
            vm.ErrorText = ErrorText(local ?? serverError, lang);

            string reason = template == null ? "ui.lc.need_model"
                : n.Length == 0 ? "ui.lc.need_name"
                : local != null || serverError != null ? "ui.lc.need_fix" : null;
            vm.Confirm = DragonPresenter.WriteAction(s, lang, "leader.confirm", Endpoint, Loc.Get("ui.btn.confirm", lang), "leader_create", reason);
            vm.Confirm.Payload = "template=" + template + "&name=" + n;
            return vm;
        }
    }
}
