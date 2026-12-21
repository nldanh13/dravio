#if UNITY_EDITOR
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
        /// <summary>PlayerPrefs: 1 = bảng nút dev đang mở.</summary>
        public const string PanelOpenKey = "dravio.dev.panel_open";
        const float ToggleW = 48, ToggleH = 24, ToggleBottom = 2, IdleAlpha = 0.45f, CellW = 136, CellH = 40;

        GameContext _ctx;
        UiButton _night, _lang, _scale, _offline, _probe, _fresh, _skin, _slots, _boot;
        Coroutine _fade;

        void OnLangChanged(Lang _) => Relabel();

        // Loc.Changed is static: unsubscribe or the destroyed overlay keeps receiving it.
        void OnDestroy() => Loc.Changed -= OnLangChanged;

        public static DevOverlay Create(GameContext ctx)
        {
            if (!Debug.isDebugBuild) return null;
            var safe = ctx.Root.SafeLayer(UiRoot.Layer.System, "DevSafe");
            // Nút "Dev" là viên nhỏ mờ ở giữa đáy màn: chỗ duy nhất không đè lên HUD (thợ trái dưới, nút tròn phải dưới),
            // thẻ hay tab của các màn. Bảng nút mở ngay trên nó, tự xuống dòng theo bề ngang màn.
            float panelBottom = ToggleBottom + ToggleH + Tokens.Space1;
            var panel = Ui.Panel(safe, "DevOverlay", Tokens.RadiusM, raycast: true, slot: null);
            var bar = panel.rectTransform;
            bar.anchorMin = new Vector2(0, 0);
            bar.anchorMax = new Vector2(1, 0);
            bar.pivot = new Vector2(0.5f, 0);
            bar.offsetMin = new Vector2(Tokens.HudMargin, 0);
            bar.offsetMax = new Vector2(-Tokens.HudMargin, 0);
            bar.anchoredPosition = new Vector2(0, panelBottom);
            var grid = bar.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(CellW, CellH);
            grid.spacing = new Vector2(Tokens.Space1, Tokens.Space1);
            grid.padding = new RectOffset(6, 6, 6, 6);
            grid.startAxis = UnityEngine.UI.GridLayoutGroup.Axis.Horizontal;
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.Flexible;
            var fit = bar.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fit.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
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
            Loc.Changed += o.OnLangChanged;

            // Bảng mặc định ẩn để không che đảo và hướng dẫn; nhớ lựa chọn giữa các lần chạy.
            var toggle = Ui.Button(safe, ButtonKind.Secondary, "Dev", "dev.toggle", new Vector2(ToggleW, ToggleH));
            Ui.Place((RectTransform)toggle.transform, Ui.BottomCenter, new Vector2(0, ToggleBottom), new Vector2(ToggleW, ToggleH));
            toggle.Label.fontSize = DisplaySettings.Sp(10);
            // Mờ khi bảng đóng để gần như không lộ trên ảnh chụp màn hình.
            var toggleGroup = toggle.gameObject.AddComponent<CanvasGroup>();
            bool open = PlayerPrefs.GetInt(PanelOpenKey, 0) == 1;
            bar.gameObject.SetActive(open);
            toggle.SetSelected(open);
            toggleGroup.alpha = open ? 1f : IdleAlpha;
            toggle.Clicked += () =>
            {
                bool show = !bar.gameObject.activeSelf;
                bar.gameObject.SetActive(show);
                toggle.SetSelected(show);
                toggleGroup.alpha = show ? 1f : IdleAlpha;
                PlayerPrefs.SetInt(PanelOpenKey, show ? 1 : 0);
                PlayerPrefs.Save();
            };
            return o;
        }

        UiButton Add(RectTransform bar, string id, System.Action onClick)
        {
            var b = Ui.Button(bar, ButtonKind.Secondary, "", id, new Vector2(CellW, CellH));
            b.Label.fontSize = DisplaySettings.Sp(Tokens.TypeCaption);
            // Ô lưới cố định: chữ dài (cỡ chữ 200%) xuống dòng trong nút thay vì tràn sang nút bên.
            b.Label.horizontalOverflow = HorizontalWrapMode.Wrap;
            b.Label.resizeTextForBestFit = true;
            b.Label.resizeTextMinSize = 8;
            b.Label.resizeTextMaxSize = b.Label.fontSize;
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
                Dravio.UI.World.DayNightLight.Forced = NightBorder.Level = Mathf.Lerp(start, target, t / duration);
                yield return null;
            }
            Dravio.UI.World.DayNightLight.Forced = NightBorder.Level = target;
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
            _ctx.State.NotifyPresentationChanged();
            Relabel();
        }

        IEnumerator ProbeBothLanguages()
        {
            var original = Loc.Current;
            float originalScale = DisplaySettings.TextScale;
            var report = new StringBuilder();
            int total = 0;
            try
            {
                foreach (var lang in new[] { Lang.Vi, Lang.En })
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
                {
                    Loc.SetLang(lang);
                    DisplaySettings.TextScale = scale;
                    _ctx.Root.RebuildAll();
                    yield return null;
                    yield return null;
                    List<TextOverflowProbe.Issue> issues = TextOverflowProbe.Run(_ctx.Root.ContentRoot);
                    total += issues.Count;
                    foreach (var i in issues) report.Append(lang).Append(' ').Append(scale * 100).Append("% ").Append(i).Append('\n');
                }
            }
            finally
            {
                DisplaySettings.TextScale = originalScale;
                Loc.SetLang(original);
                _ctx.Root.RebuildAll();
            }
            if (total == 0) _ctx.Root.Toast(Loc.Get("ui.dev.overflow_ok"), ToastKind.Success);
            else
            {
                Debug.LogWarning("[UI] Tràn chữ (" + total + "):\n" + report);
                _ctx.Root.Toast(Loc.Format("ui.dev.overflow_found", ("n", total.ToString())), ToastKind.Error);
            }
        }
    }
}

#endif
