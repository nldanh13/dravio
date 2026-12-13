using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Lưu cài đặt cục bộ (PlayerPrefs, D21.43) và áp ngay: âm lượng, chất lượng, khung hình, cỡ chữ, tương phản,
    /// giảm chuyển động, ngôn ngữ. Đổi cỡ chữ/tương phản thì dựng lại UI giữ ngăn xếp màn (không khởi động lại).
    /// </summary>
    public static class SettingsStore
    {
        const string Key = "dravio.settings.v1";
        // The initial Unity platform quality, not a new hardware classifier.
        static readonly int PlatformQuality = QualitySettings.GetQualityLevel();

        public static SettingsValues Current { get; private set; } = new SettingsValues();

        public static void Load()
        {
            var json = PlayerPrefs.GetString(Key, null);
            var v = new SettingsValues();
            if (!string.IsNullOrEmpty(json))
            {
                try { JsonUtility.FromJsonOverwrite(json, v); }
                catch (System.ArgumentException) { v = new SettingsValues(); }
            }
            Current = v;
        }

        /// <summary>Áp và lưu; trả true nếu cần dựng lại UI (cỡ chữ, tương phản).</summary>
        public static bool Set(SettingsValues v)
        {
            var old = Current;
            Current = v;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(v));
            PlayerPrefs.Save();
            ApplyRuntime(v);
            if (!string.IsNullOrEmpty(v.Lang) && v.Lang != old.Lang)
            {
                Loc.SetLang(v.Lang == "en" ? Lang.En : Lang.Vi); // UiRoot dựng lại khi đổi ngôn ngữ
                return false;
            }
            return v.TextScalePct != old.TextScalePct || v.HighContrast != old.HighContrast || v.UiScalePct != old.UiScalePct;
        }

        /// <summary>Áp phần không cần dựng lại cây UI; gọi một lần lúc khởi động.</summary>
        public static void ApplyRuntime(SettingsValues v)
        {
            DisplaySettings.TextScale = v.TextScalePct / 100f;
            DisplaySettings.UiScale = v.UiScalePct / 100f;
            DisplaySettings.HighContrast = v.HighContrast;
            DisplaySettings.ReducedMotion = v.ReduceMotion;
            AudioListener.volume = v.MuteAll ? 0f : 1f;
            Application.targetFrameRate = SettingsPresenter.TargetFps(v);
            int levels = QualitySettings.names.Length;
            if (levels > 0)
            {
                // Match the named art tier (Android's default is already Medium).
                // Do not accidentally select Unity's High tier for "medium".
                string name = v.Quality == "low" ? "Low" : v.Quality == "medium" ? "Medium" : "High";
                int idx = v.Quality == "auto" ? Mathf.Clamp(PlatformQuality, 0, levels - 1) : System.Array.IndexOf(QualitySettings.names, name);
                if (idx < 0) idx = 0;
                if (QualitySettings.GetQualityLevel() != idx) QualitySettings.SetQualityLevel(idx, true);
            }
        }

        public static void ApplyStartup()
        {
            Load();
            ApplyRuntime(Current);
            if (!string.IsNullOrEmpty(Current.Lang)) Loc.SetLang(Current.Lang == "en" ? Lang.En : Lang.Vi);
        }
    }
}
