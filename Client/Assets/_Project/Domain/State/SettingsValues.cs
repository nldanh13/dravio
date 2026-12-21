using System;

namespace Dravio.Domain.State
{
    /// <summary>
    /// Cài đặt cục bộ (S55, H06 §8: L:, lưu PlayerPrefs, có hiệu lực ngay). Mặc định theo S55 §2.
    /// Trường công khai để JsonUtility lưu được.
    /// </summary>
    [Serializable]
    public sealed class SettingsValues
    {
        public int Music = 70, Sfx = 80, Voice = 80;
        public bool MuteAll;
        /// <summary>auto · low · medium · high (auto = theo hạng máy, perf_budgets).</summary>
        public string Quality = "auto";
        public int Fps = 30;
        public bool BatterySaver;
        /// <summary>Tự hạ độ phân giải cảnh đảo khi máy nóng hoặc tụt khung (AN09 AN-D09). Mặc định bật; UI luôn nét.</summary>
        public bool AutoPerformance = true;
        public int TextScalePct = 100;
        /// <summary>Cỡ cả giao diện (nút, chữ, khoảng cách) 75 · 85 · 100%. Mặc định 85%: khung 768 × 432 dp ở 100% to so với màn.</summary>
        public int UiScalePct = SettingsDefaults.UiScalePct;
        public bool HighContrast, ReduceMotion, Colorblind;
        public bool Vibration = true;
        public bool PushMaster = true;
        public bool PushEconomy = true, PushHatch = true, PushEvolve = true, PushQuest = true, PushResearch, PushEvent = true;
        /// <summary>Cảnh báo sống còn (đảo bị tấn công, liên minh tập kết): mặc định tắt, chỉ chúng được gửi trong giờ yên tĩnh.</summary>
        public bool PushAttack, PushRally;
        /// <summary>vi · en; rỗng = theo máy.</summary>
        public string Lang = "";
        /// <summary>Thẻ nhắc liên kết (S59): ngày (UTC) đã hiện gần nhất và hạn "Để sau 7 ngày" (giây unix).</summary>
        public long LinkReminderDay = -1, LinkReminderSnoozeUntil;
        /// <summary>L:replay_speed (S42 §4): 1, 2 hoặc 4.</summary>
        public int ReplaySpeed = 1;

        public SettingsValues Clone() => (SettingsValues)MemberwiseClone();
    }

    public static class SettingsDefaults
    {
        public const int UiScalePct = 85;
    }
}
