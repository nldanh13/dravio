using Dravio.Domain.Presenters;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Nhớ trên máy phiên bản điều khoản đã đồng ý. Chưa có hợp đồng gửi lần đồng ý lên máy chủ. Năm sinh không bao giờ được lưu.
    /// </summary>
    public static class LegalConsentStore
    {
        const string Key = "dravio.legal.accepted";

        /// <summary>Đã nhập năm sinh dưới tuổi: không cho thử năm khác trong lần mở game này (S04 §1).</summary>
        public static bool AgeBlocked;

        public static bool Needed => LegalPresenter.NeedsAcceptance(PlayerPrefs.GetString(Key, ""));

        public static void Accept()
        {
            PlayerPrefs.SetString(Key, LegalInfo.Version);
            PlayerPrefs.Save();
        }

        /// <summary>Chỉ cho test: trả về trạng thái chưa đồng ý.</summary>
        public static void Forget()
        {
            PlayerPrefs.DeleteKey(Key);
            AgeBlocked = false;
        }
    }
}
