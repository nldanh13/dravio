using System.Collections;
using System.Collections.Generic;
using System.Text;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.Dev
{
    /// <summary>
    /// Công cụ chỉ có trong Editor và bản dev: bật đêm, đổi vi/en, phóng chữ, giả mất mạng, kiểm tràn chữ.
    /// Không có trong bản phát hành.
    /// </summary>
    public sealed class DevOverlay : MonoBehaviour
    {
        /// <summary>PlayerPrefs: 1 = lần mở sau dùng đảo mới (hướng dẫn S08).</summary>
        public const string FreshIslandKey = "dravio.dev.fresh_island";

        GameContext _ctx;
        UiButton _night, _lang, _scale, _offline, _probe, _fresh, _skin, _slots, _boot;
        Coroutine _fade;

        public static DevOverlay Create(GameContext ctx)
        {
            if (!Debug.isDebugBuild) return null;
            var safe = ctx.Root.SafeLayer(UiRoot.Layer.System, "DevSafe");
            // Đặt dưới hàng tài nguyên và banner mạng, tránh ô thợ (DT) và nút tròn (DP) của HUD.
            var bar = Ui.Node("DevOverlay", safe);
            Ui.Place(bar, Ui.TopCenter, new Vector2(0, -(Tokens.HudMargin + 40 + Tokens.Space2 + 40 + Tokens.Space2)), new Vector2(10, 48));
            Ui.Row(bar, Tokens.Space1, TextAnchor.MiddleCenter);
            var fit = bar.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fit.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var o = bar.gameObject.AddComponent<DevOverlay>();
            o._ctx = ctx;
            o._night = o.Add(bar, "dev.night", o.ToggleNight);
            o._lang = o.Add(bar, "dev.lang", () => Loc.SetLang(Loc.Current == Lang.Vi ? Lang.En : Lang.Vi));
            o._scale = o.Add(bar, "dev.text_scale", o.CycleScale);
            o._offline = o.Add(bar, "dev.offline", o.ToggleOffline);
            o._probe = o.Add(bar, "dev.overflow", () => o.StartCoroutine(o.ProbeBothLanguages()));
            o._fresh = o.Add(bar, "dev.fresh", o.ToggleFresh);
            o._skin = o.Add(bar, "dev.skin", o.CycleSkin);
            o._slots = o.Add(bar, "dev.slots", o.ToggleSlots);
            o._boot = o.Add(bar, "dev.boot", () => ctx.Root.Open("boot"));
            o.Relabel();
            Loc.Changed += _ => o.Relabel();

            // Nút "Dev" dưới avatar để ẩn/hiện thanh khi cần chụp màn hình sạch.
            var toggle = Ui.Button(safe, ButtonKind.Secondary, "Dev", "dev.toggle", new Vector2(64, 48));
            Ui.Place((RectTransform)toggle.transform, Ui.TopLeft, new Vector2(Tokens.HudMargin, -(Tokens.HudMargin + 64 + Tokens.Space5)), new Vector2(64, 48));
            toggle.Label.fontSize = DisplaySettings.Sp(Tokens.TypeCaption);
            toggle.SetSelected(true);
            toggle.Clicked += () =>
            {
                bool show = !bar.gameObject.activeSelf;
                bar.gameObject.SetActive(show);
                toggle.SetSelected(show);
            };
            return o;
        }

        UiButton Add(RectTransform bar, string id, System.Action onClick)
        {
            var b = Ui.Button(bar, ButtonKind.Secondary, "", id, new Vector2(88, 48));
            b.Label.fontSize = DisplaySettings.Sp(Tokens.TypeCaption);
            b.Clicked += onClick;
            return b;
        }

        void Relabel()
        {
            if (this == null) return;
            _night.SetLabel(Loc.Get("ui.dev.night"));
            _night.SetSelected(NightBorder.Level > 0.5f);
            _lang.SetLabel(Loc.Get("ui.dev.lang"));
            _scale.SetLabel(Loc.Format("ui.dev.text_scale", ("p", Fmt.Percent(DisplaySettings.TextScale * 100, Loc.Current))));
            _offline.SetLabel(Loc.Get("ui.dev.offline"));
            _offline.SetSelected(!_ctx.State.Online);
            _probe.SetLabel(Loc.Get("ui.dev.overflow"));
            _fresh.SetLabel(Loc.Get("ui.dev.fresh"));
            _fresh.SetSelected(PlayerPrefs.GetInt(FreshIslandKey, 0) == 1);
            _skin.SetLabel(Loc.Format("ui.dev.skin", ("id", Skin.Id)));
            _slots.SetLabel(Loc.Get("ui.dev.slots"));
            _slots.SetSelected(Skin.ShowSlotNames);
            _boot.SetLabel(Loc.Get("ui.dev.boot"));
            foreach (var b in new[] { _night, _lang, _scale, _offline, _probe, _fresh, _skin, _slots, _boot }) Ui.FitWidth(b, 72);
        }

        /// <summary>Đổi sang skin kế trong Resources/Skins/index.txt rồi dựng lại giao diện; báo số ảnh bị từ chối.</summary>
        void CycleSkin()
        {
            var list = Skin.Available();
            int i = list.IndexOf(Skin.Id);
            Skin.Load(list[(i + 1) % list.Count]);
            _ctx.Root.RebuildAll();
            Relabel();
            string msg = Loc.Format("ui.dev.skin_loaded", ("id", Skin.Id), ("n", Skin.Rejected.Count.ToString()));
            _ctx.Root.Toast(msg, Skin.Rejected.Count > 0 ? ToastKind.Error : ToastKind.Info);
        }

        /// <summary>Hiện/ẩn mã slot trên mọi chỗ thay được art (cho người làm art).</summary>
        void ToggleSlots()
        {
            Skin.ShowSlotNames = !Skin.ShowSlotNames;
            _ctx.Root.RebuildAll();
            Relabel();
        }

        void ToggleFresh()
        {
            bool on = PlayerPrefs.GetInt(FreshIslandKey, 0) != 1;
            PlayerPrefs.SetInt(FreshIslandKey, on ? 1 : 0);
            PlayerPrefs.Save();
            _fresh.SetSelected(on);
            _ctx.Root.Toast(Loc.Get(on ? "ui.dev.fresh_on" : "ui.dev.fresh_off"), ToastKind.Info);
        }

        void ToggleNight()
        {
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(FadeNight(NightBorder.Level > 0.5f ? 0f : 1f));
        }

        IEnumerator FadeNight(float target)
        {
            // Viền hiện/tắt mờ dần theo chuyển ánh sáng, không chớp (UX05 §1.1).
            float start = NightBorder.Level, t = 0, duration = 1.5f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                NightBorder.Level = Mathf.Lerp(start, target, t / duration);
                yield return null;
            }
            NightBorder.Level = target;
            Relabel();
        }

        void CycleScale()
        {
            float[] steps = { 1f, 1.25f, 1.5f, 2f };
            int i = System.Array.IndexOf(steps, DisplaySettings.TextScale);
            DisplaySettings.TextScale = steps[(i + 1) % steps.Length];
            _ctx.Root.RebuildAll();
            Relabel();
        }

        void ToggleOffline()
        {
            _ctx.State.Online = !_ctx.State.Online;
            _ctx.State.NotifyChanged();
            Relabel();
        }

        IEnumerator ProbeBothLanguages()
        {
            var original = Loc.Current;
            var report = new StringBuilder();
            int total = 0;
            foreach (var lang in new[] { Lang.Vi, Lang.En })
            {
                Loc.SetLang(lang);
                yield return null;
                yield return null;
                List<TextOverflowProbe.Issue> issues = TextOverflowProbe.Run(_ctx.Root.ContentRoot);
                total += issues.Count;
                foreach (var i in issues) report.Append(lang).Append(' ').Append(i).Append('\n');
            }
            Loc.SetLang(original);
            yield return null;
            if (total == 0)
            {
                Debug.Log("[UI] " + Loc.Get("ui.dev.overflow_ok"));
                _ctx.Root.Toast(Loc.Get("ui.dev.overflow_ok"), ToastKind.Success);
            }
            else
            {
                Debug.LogWarning("[UI] Tràn chữ (" + total + "):\n" + report);
                _ctx.Root.Toast(Loc.Format("ui.dev.overflow_found", ("n", total.ToString())), ToastKind.Error);
            }
        }
    }
}
