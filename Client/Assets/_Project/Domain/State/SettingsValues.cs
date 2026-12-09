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
        public int TextScalePct = 100;
        public bool HighContrast, ReduceMotion, Colorblind;
        public bool Vibration = true;
        public bool PushMaster = true;
        public bool PushEconomy = true, PushHatch = true, PushEvolve = true, PushQuest = true, PushResearch, PushEvent = true;
        /// <summary>vi · en; rỗng = theo máy.</summary>
        public string Lang = "";

        public SettingsValues Clone() => (SettingsValues)MemberwiseClone();
    }
}
