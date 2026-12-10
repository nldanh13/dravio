using Dravio.Core.Media;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Ánh lướt và viền động theo độ hiếm (EMOTIONAL_REWARD_V1 §5) cho thẻ rồng, khung hồ sơ và hộp rồng nở.
    /// Vẽ bằng một vạch sáng trong vùng cắt RectMask2D và đổi màu viền sẵn có; không thêm mesh, không chặn chạm.
    /// Giảm chuyển động bật lúc đang chạy thì về trạng thái tĩnh ngay.
    /// </summary>
    public sealed class RarityFlairView : MonoBehaviour
    {
        const float SheenWidth = 28f, SheenAlpha = 0.22f, SheenTilt = 20f, BorderLift = 0.45f;

        RarityFlair _flair;
        RectTransform _clip, _sheen;
        Image _ring;
        Color _ringBase;
        float _phase;

        /// <summary>
        /// Gắn hiệu ứng vào <paramref name="host"/> (khung thẻ). <paramref name="ring"/> là viền độ hiếm có sẵn, có thể null.
        /// Trả null khi độ hiếm không có hiệu ứng hoặc đang Giảm chuyển động.
        /// </summary>
        public static RarityFlairView Attach(RectTransform host, string rarity, Image ring, string id, float radius)
        {
            var flair = RarityFlair.For(rarity, DisplaySettings.ReducedMotion);
            if (!flair.Any) return null;
            var view = host.gameObject.AddComponent<RarityFlairView>();
            view._flair = flair;
            view._ring = ring;
            view._ringBase = ring != null ? ring.color : Color.clear;
            view._phase = RarityFlair.Phase(id, flair.SheenPeriodSeconds > 0 ? flair.SheenPeriodSeconds : RarityFlair.BorderPulseSeconds);
            if (flair.SheenPeriodSeconds > 0f)
            {
                view._clip = Ui.Node("Sheen", host);
                Ui.Stretch(view._clip, 2, 2, 2, 2);
                view._clip.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int((int)radius / 2, (int)radius / 2);
                view._clip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var bar = Ui.Image(view._clip, "Bar", new Color(1f, 1f, 1f, SheenAlpha));
                bar.raycastTarget = false;
                view._sheen = bar.rectTransform;
                view._sheen.anchorMin = new Vector2(0f, 0.5f);
                view._sheen.anchorMax = new Vector2(0f, 0.5f);
                view._sheen.pivot = new Vector2(0.5f, 0.5f);
                view._sheen.localRotation = Quaternion.Euler(0f, 0f, -SheenTilt);
                view._sheen.gameObject.SetActive(false);
            }
            return view;
        }

        void Update()
        {
            if (DisplaySettings.ReducedMotion)
            {
                if (_sheen != null) _sheen.gameObject.SetActive(false);
                if (_ring != null) _ring.color = _ringBase;
                return;
            }
            float t = Time.unscaledTime + _phase;
            if (_sheen != null)
            {
                float period = _flair.SheenPeriodSeconds;
                float into = t % period;
                bool on = into < RarityFlair.SheenSweepSeconds;
                if (_sheen.gameObject.activeSelf != on) _sheen.gameObject.SetActive(on);
                if (on)
                {
                    var size = _clip.rect.size;
                    float k = into / RarityFlair.SheenSweepSeconds;
                    k = k * k * (3f - 2f * k);
                    _sheen.sizeDelta = new Vector2(SheenWidth, size.y * 1.6f);
                    _sheen.anchoredPosition = new Vector2(Mathf.Lerp(-SheenWidth, size.x + SheenWidth, k), 0f);
                }
            }
            if (_flair.AnimatedBorder && _ring != null)
            {
                float wave = 0.5f - 0.5f * Mathf.Cos(t / RarityFlair.BorderPulseSeconds * 2f * Mathf.PI);
                _ring.color = Color.Lerp(_ringBase, Color.white, wave * BorderLift);
            }
        }

        /// <summary>Gỡ hiệu ứng (đổi rồng trên cùng khung): trả viền về màu gốc.</summary>
        public void Remove()
        {
            if (_ring != null) _ring.color = _ringBase;
            if (_clip != null) Destroy(_clip.gameObject);
            Destroy(this);
        }

        void OnDisable()
        {
            if (_ring != null) _ring.color = _ringBase;
            if (_sheen != null) _sheen.gameObject.SetActive(false);
        }
    }
}
