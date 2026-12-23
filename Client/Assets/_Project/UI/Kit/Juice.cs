using System;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Nảy nhẹ một phần tử rồi về đúng cỡ 1 (GAME_FEEL_SPECS §3: thanh tài nguyên 1,15 → 1 trong 120 ms). Chỉ đổi scale,
    /// không khóa chạm; Giảm chuyển động thì không chạy. Gọi lại khi đang nảy thì bắt đầu lại từ đầu, không cộng dồn.
    /// </summary>
    public sealed class PunchScale : MonoBehaviour
    {
        float _peak, _seconds, _t;

        public static bool Play(Component target, float peak = 1.15f, float seconds = 0.12f)
        {
            if (target == null || !target.gameObject.activeInHierarchy || DisplaySettings.ReducedMotion) return false;
            if (!target.TryGetComponent<PunchScale>(out var punch)) punch = target.gameObject.AddComponent<PunchScale>();
            punch._peak = peak;
            punch._seconds = Mathf.Max(0.01f, seconds);
            punch._t = 0;
            punch.enabled = true;
            punch.Apply();
            return true;
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            Apply();
        }

        void Apply()
        {
            float k = DisplaySettings.ReducedMotion ? 1f : Mathf.Clamp01(_t / _seconds);
            transform.localScale = Vector3.one * Mathf.Lerp(_peak, 1f, k);
            if (k >= 1f) enabled = false;
        }

        void OnDisable() => transform.localScale = Vector3.one;
    }

    /// <summary>
    /// Một nhịp xuất hiện: phần tử ẩn tới giây <c>at</c> của đồng hồ chung rồi hiện dần và phồng nhẹ về cỡ 1.
    /// Đồng hồ do nơi gọi giữ nên hộp thoại dựng lại giữa chừng không phát lại từ đầu. Giảm chuyển động: hiện ngay.
    /// </summary>
    public sealed class RevealBeat : MonoBehaviour
    {
        public const float Seconds = 0.24f;
        const float From = 0.86f;
        Func<float> _clock;
        float _at;
        CanvasGroup _group;

        public static void Attach(Component target, Func<float> clock, float at)
        {
            if (target == null || clock == null || DisplaySettings.ReducedMotion || clock() >= at + Seconds) return;
            var beat = target.gameObject.AddComponent<RevealBeat>();
            beat._clock = clock;
            beat._at = at;
            if (!target.TryGetComponent(out beat._group)) beat._group = target.gameObject.AddComponent<CanvasGroup>();
            beat.Apply();
        }

        void Update() => Apply();

        void Apply()
        {
            float k = DisplaySettings.ReducedMotion ? 1f : Mathf.Clamp01((_clock() - _at) / Seconds);
            _group.alpha = k;
            float u = k - 1f;
            // EaseOutBack nhẹ: vượt cỡ khoảng 4% rồi về 1.
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(From, 1f, 1f + 2.70158f * u * u * u + 1.70158f * u * u);
            if (k >= 1f) enabled = false;
        }
    }

    /// <summary>
    /// Chân dung vui (GAME_FEEL_SPECS §3 Feed): ảnh nhún nhẹ và vài trái tim bay lên trong khung. Chỉ gọi sau khi máy chủ
    /// xác nhận; chỉ trang trí, không giữ trạng thái và không nhận chạm.
    /// </summary>
    public sealed class PortraitJoy : MonoBehaviour
    {
        public const float Seconds = 0.9f, BounceSeconds = 0.35f;
        const int Hearts = 3;
        const float HeartSize = 22, Step = 0.12f;
        readonly RectTransform[] _hearts = new RectTransform[Hearts];
        readonly CanvasGroup[] _groups = new CanvasGroup[Hearts];
        RectTransform _portrait, _layer;
        float _t;

        /// <param name="host">Khung chứa chân dung, tim bay trong khung này.</param>
        /// <param name="portrait">Ảnh rồng sẽ nhún.</param>
        public static bool Play(RectTransform host, RectTransform portrait)
        {
            if (host == null || portrait == null || !host.gameObject.activeInHierarchy || DisplaySettings.ReducedMotion) return false;
            if (!host.TryGetComponent<PortraitJoy>(out var joy))
            {
                joy = host.gameObject.AddComponent<PortraitJoy>();
                joy.Build(host);
            }
            joy._portrait = portrait;
            joy._t = 0;
            joy._layer.SetAsLastSibling();
            joy.enabled = true;
            joy.Apply();
            return true;
        }

        void Build(RectTransform host)
        {
            _layer = Ui.Stretch(Ui.Node("Joy", host));
            Ui.Le(_layer).ignoreLayout = true;
            UxId.Tag(_layer.gameObject, "portrait.joy");
            for (int i = 0; i < Hearts; i++)
            {
                var heart = Ui.Image(_layer, "Heart", Tokens.Pal("world.heart", "#F0607A"));
                heart.sprite = SpriteFactory.Heart();
                Ui.Place(heart.rectTransform, Ui.Center, Vector2.zero, new Vector2(HeartSize, HeartSize));
                _hearts[i] = heart.rectTransform;
                _groups[i] = heart.gameObject.AddComponent<CanvasGroup>();
                _groups[i].blocksRaycasts = false;
            }
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            Apply();
        }

        void Apply()
        {
            if (DisplaySettings.ReducedMotion || _portrait == null || _t >= Seconds)
            {
                enabled = false;
                return;
            }
            // Nhún: lùn xuống một chút rồi vươn lên, tắt dần; hai trục ngược nhau để giữ cảm giác thể tích.
            float b = Mathf.Clamp01(_t / BounceSeconds);
            float wave = Mathf.Sin(b * Mathf.PI * 2f) * (1f - b);
            _portrait.localScale = new Vector3(1f + 0.05f * wave, 1f - 0.07f * wave, 1f);
            float height = _layer.rect.height;
            for (int i = 0; i < Hearts; i++)
            {
                float k = Mathf.Clamp01((_t - i * Step) / (Seconds - (Hearts - 1) * Step));
                _groups[i].alpha = k <= 0 ? 0 : Mathf.Clamp01((1f - k) / 0.35f);
                _hearts[i].localScale = Vector3.one * Mathf.Min(1f, k / 0.2f);
                _hearts[i].anchoredPosition = new Vector2((i - 1) * 34 + Mathf.Sin(k * 7f + i) * 5f, height * (0.02f + 0.38f * k));
            }
        }

        void OnDisable()
        {
            if (_portrait != null) _portrait.localScale = Vector3.one;
            foreach (var g in _groups) if (g != null) g.alpha = 0;
        }
    }

    /// <summary>Quầng sáng ấm phía sau huy hiệu thắng: màu mật ong nhạt, đứng yên, không nhấp nháy.</summary>
    public static class WarmGlow
    {
        public static Image Behind(RectTransform host, float size)
        {
            var color = Skin.Palette("color.selected", Tokens.BgRaised);
            var glow = Ui.Image(host, "Glow", color);
            glow.sprite = SpriteFactory.Glow();
            Ui.Place(glow.rectTransform, Ui.Center, Vector2.zero, new Vector2(size, size));
            Ui.Le(glow).ignoreLayout = true;
            glow.rectTransform.SetAsFirstSibling();
            return glow;
        }
    }
}
