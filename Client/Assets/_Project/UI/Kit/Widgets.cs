using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>C-22 huy hiệu số: tròn 20 dp, nền danger, chữ trắng ≥ 12 sp; "9+" khi &gt; 9. Chấm khi chỉ báo "Mới".</summary>
    public sealed class Badge : MonoBehaviour
    {
        Image _bg;
        Text _text;

        public void Build()
        {
            _bg = gameObject.AddComponent<Image>();
            _bg.sprite = SpriteFactory.Circle();
            _bg.type = Image.Type.Sliced;
            _bg.color = Tokens.DangerBg;
            _bg.raycastTarget = false;
            Skin.Apply(_bg, "frame.badge");
            _text = Ui.Text(transform, "Count", "", Tokens.TypeCaption, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(_text.rectTransform);
            Set(0, false);
        }

        public void Set(int count, bool dot)
        {
            var rt = (RectTransform)transform;
            if (count > 0)
            {
                gameObject.SetActive(true);
                _text.text = count > 9 ? "9+" : count.ToString();
                float width = Mathf.Max(20, _text.preferredWidth + 10);
                rt.sizeDelta = new Vector2(width, Mathf.Max(20, Ui.TextHeight(_text, width) + 4));
                _bg.pixelsPerUnitMultiplier = 1f;
            }
            else if (dot)
            {
                gameObject.SetActive(true);
                _text.text = "";
                rt.sizeDelta = new Vector2(12, 12);
                // Chấm nhỏ hơn khung 9 mảnh (bo 10): thu góc theo cỡ chấm để vẫn tròn như huy hiệu số, không thành ô vuông.
                _bg.pixelsPerUnitMultiplier = 20f / 12f;
            }
            else gameObject.SetActive(false);
        }
    }

    /// <summary>C-10 thanh tiến độ: cao 12 dp, nhãn số luôn hiện; vạch ngưỡng cho chỉ số sinh học.</summary>
    public sealed class ProgressBar : MonoBehaviour
    {
        Image _fill;
        RectTransform _ticks;
        string _tickKey;
        float _shown, _from, _target, _laps, _t = 1f;

        public void Build(Color fill)
        {
            var bg = Ui.Skinned(transform, "Track", "bar.track", Tokens.BgRaised, Tokens.RadiusS);
            Ui.Stretch(bg.rectTransform);
            _fill = Ui.Image(bg.rectTransform, "Fill", fill, Tokens.RadiusS);
            // Phần đầy từ skin nên là ảnh trắng: game vẫn tô màu trạng thái (đủ/thiếu, sinh học).
            if (Skin.Apply(_fill, "bar.fill")) _fill.color = fill;
            _fill.rectTransform.anchorMin = Vector2.zero;
            _fill.rectTransform.anchorMax = new Vector2(0, 1);
            _fill.rectTransform.pivot = new Vector2(0, 0.5f);
            _fill.rectTransform.offsetMin = _fill.rectTransform.offsetMax = Vector2.zero;
            _ticks = Ui.Node("Ticks", bg.rectTransform);
            Ui.Stretch(_ticks);
        }

        public void Set(float value01, Color? fill = null)
        {
            _target = Mathf.Clamp01(value01);
            _laps = 0;
            _t = 1f;
            Show(_target);
            if (fill.HasValue) _fill.color = fill.Value;
        }

        /// <summary>Phần đang vẽ (0–1), kể cả khi thanh còn đang chạy.</summary>
        public float Shown => _shown;
        /// <summary>GAME_FEEL_SPECS §3: thanh chạy 350 ms tới đúng giá trị đã xác nhận.</summary>
        public const float SmoothSeconds = 0.35f;

        /// <summary>
        /// Chạy mượt từ phần đang vẽ tới giá trị mới. Gọi lại với cùng giá trị (làm mới mỗi giây) không khởi động lại.
        /// <paramref name="levels"/> &gt; 0: vừa lên cấp, thanh đầy rồi chạy tiếp từ 0. Giảm chuyển động thì đặt ngay.
        /// </summary>
        public void SetSmooth(float value01, Color? fill = null, int levels = 0)
        {
            value01 = Mathf.Clamp01(value01);
            if (fill.HasValue) _fill.color = fill.Value;
            if (levels <= 0 && Mathf.Approximately(value01, _target)) return;
            if (DisplaySettings.ReducedMotion || !isActiveAndEnabled) { Set(value01); return; }
            _from = _shown;
            _target = value01;
            _laps = levels > 0 ? 1 : 0;
            _t = 0;
        }

        void Show(float value01)
        {
            _shown = value01;
            _fill.rectTransform.anchorMax = new Vector2(value01, 1);
            _fill.enabled = value01 > 0.001f;
        }

        void Update()
        {
            if (_t >= 1f) return;
            _t = DisplaySettings.ReducedMotion ? 1f : Mathf.Min(1f, _t + Time.unscaledDeltaTime / SmoothSeconds);
            if (_t >= 1f) { Show(_target); return; }
            float eased = 1f - (1f - _t) * (1f - _t);
            float at = Mathf.Lerp(_from, _target + _laps, eased);
            Show(at > 1f ? at - 1f : at);
        }

        void OnDisable()
        {
            if (_t < 1f) { _t = 1f; Show(_target); }
        }

        /// <summary>Vạch ngưỡng trên thang 0–100 (no 25 và 10; năng lượng 20; sức khỏe 40).</summary>
        public void SetThresholds(int[] thresholds)
        {
            string key = thresholds == null ? "" : string.Join(",", thresholds);
            if (key == _tickKey) return;
            _tickKey = key;
            for (int i = _ticks.childCount - 1; i >= 0; i--) Destroy(_ticks.GetChild(i).gameObject);
            if (thresholds == null) return;
            foreach (var t in thresholds)
            {
                var tick = Ui.Image(_ticks, "Tick_" + t, Tokens.TextPrimary);
                var rt = tick.rectTransform;
                rt.anchorMin = new Vector2(t / 100f, 0);
                rt.anchorMax = new Vector2(t / 100f, 1);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(2, 4);
                rt.anchoredPosition = Vector2.zero;
            }
        }
    }

    /// <summary>
    /// Viền ngoài 1 dp ban đêm (UX05 §1.1 stroke.panel.night). Hiện/tắt mờ dần theo pha ánh sáng cảnh,
    /// không chớp. Tương phản cao dùng viền 2 dp và thắng luật này.
    /// </summary>
    public sealed class NightBorder : MonoBehaviour
    {
        Image _ring;
        float _radius, _stroke;

        /// <summary>Mức đêm 0 (ngày) … 1 (đêm), do hệ thống ngày đêm của cảnh đặt. Mọi viền đọc chung giá trị này.</summary>
        public static float Level;

        public static NightBorder Attach(RectTransform panel, float radius)
        {
            var nb = panel.gameObject.AddComponent<NightBorder>();
            float width = DisplaySettings.HighContrast ? Tokens.HighContrastStrokeWidth : Tokens.NightStrokeWidth;
            nb._radius = Mathf.Max(radius, 1);
            nb._stroke = width;
            nb._ring = Ui.Ring(panel, "NightBorder", Tokens.NightStroke, nb._radius, width);
            nb.Apply();
            return nb;
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            if (_ring == null) return;
            float stroke = DisplaySettings.HighContrast ? Tokens.HighContrastStrokeWidth : Tokens.NightStrokeWidth;
            if (_stroke != stroke)
            {
                _stroke = stroke;
                _ring.sprite = SpriteFactory.Ring(_radius, stroke);
            }
            // Nâu nhạt cùng tông giấy: trên nền kem, viền xám lạnh 1 dp trông như khung dây.
            var c = DisplaySettings.HighContrast ? Tokens.TextSecondary : Ui.SoftStroke;
            float a = DisplaySettings.HighContrast ? 1f : Tokens.NightStroke.a * Mathf.Clamp01(Level);
            c.a = a;
            _ring.color = c;
            _ring.enabled = a > 0.001f;
        }
    }

    /// <summary>
    /// Áp Screen.safeArea cho vùng chứa nút và chữ (CLIENT_ARCHITECTURE §8 mục 3). Cập nhật khi safe area hoặc
    /// hướng xoay đổi (LandscapeLeft ↔ LandscapeRight hoán vị cạnh tai thỏ). Nền vẫn tràn viền.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect _last;
        Vector2Int _lastSize;
        ScreenOrientation _lastOrientation;

        void OnEnable() => Apply(true);
        void Update() => Apply(false);

        void Apply(bool force)
        {
            var area = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (!force && area == _last && size == _lastSize && Screen.orientation == _lastOrientation) return;
            // During fold/unfold keep the last valid anchors and try again
            // next frame; do not cache a transient invalid safe rect.
            if (!IntegrationSafeArea.TryAnchors(area, size.x, size.y, out var min, out var max)) return;
            _last = area;
            _lastSize = size;
            _lastOrientation = Screen.orientation;
            var rt = (RectTransform)transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
