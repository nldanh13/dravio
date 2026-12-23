using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>
    /// Tim bay lên trên đầu rồng sau khi máy chủ xác nhận cho ăn (GAME_FEEL_SPECS §3 Feed):
    /// 3 trái tim nhỏ nảy ra, lắc nhẹ, bay lên rồi thu nhỏ trong 1,4 s. Chỉ trang trí, không giữ trạng thái.
    /// </summary>
    public sealed class Hearts : MonoBehaviour
    {
        public const float Life = 1.4f;
        public const int Count = 3, MaxBursts = 4;
        Transform[] _hearts;
        float[] _delay, _sway;
        float _t;

        public static Hearts Burst(Transform parent, Vector3 at, int count = Count)
        {
            if (parent == null || !parent.gameObject.activeInHierarchy || DisplaySettings.ReducedMotion) return null;
            int active = 0;
            foreach (Transform child in parent)
                if (child.gameObject.activeSelf && child.GetComponent<Hearts>() != null) active++;
            if (active >= MaxBursts) return null;
            var go = new GameObject("Hearts");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var h = go.AddComponent<Hearts>();
            var color = WorldKit.Pal("heart", "#F0607A");
            count = Mathf.Clamp(count, 1, Count);
            h._hearts = new Transform[count];
            h._delay = new float[count];
            h._sway = new float[count];
            for (int i = 0; i < count; i++)
            {
                h._hearts[i] = Shape(go.transform, color);
                h._hearts[i].localScale = Vector3.zero;
                h._delay[i] = i * 0.18f;
                h._sway[i] = (i - (count - 1) * 0.5f) * 0.35f;
            }
            return h;
        }

        /// <summary>Trái tim từ hai khối cầu và một khối vuông xoay 45°, cao khoảng 0,3 m.</summary>
        static Transform Shape(Transform parent, Color c)
        {
            var root = new GameObject("Heart").transform;
            root.SetParent(parent, false);
            WorldKit.Blob("L", root, new Vector3(-0.075f, 0.06f, 0), new Vector3(0.17f, 0.17f, 0.08f), c);
            WorldKit.Blob("R", root, new Vector3(0.075f, 0.06f, 0), new Vector3(0.17f, 0.17f, 0.08f), c);
            var tip = WorldKit.Box("Tip", root, new Vector3(0, -0.02f, 0), new Vector3(0.17f, 0.17f, 0.075f), c);
            tip.transform.localRotation = Quaternion.Euler(0, 0, 45);
            var collider = tip.GetComponent<Collider>();
            if (collider != null) { collider.enabled = false; Destroy(collider); }
            return root;
        }

        void Update()
        {
            if (DisplaySettings.ReducedMotion) { gameObject.SetActive(false); Destroy(gameObject); return; }
            _t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_t >= Life + _delay[_delay.Length - 1]) { gameObject.SetActive(false); Destroy(gameObject); return; }
            var cam = Camera.main;
            for (int i = 0; i < _hearts.Length; i++)
            {
                float k = Mathf.Clamp01((_t - _delay[i]) / Life);
                // Nảy ra 0 → 1,15 → 1 trong 15% đầu, giữ, rồi thu nhỏ ở 30% cuối.
                float pop = k < 0.15f ? Mathf.Sin(k / 0.15f * Mathf.PI * 0.5f) * 1.15f : k < 0.25f ? Mathf.Lerp(1.15f, 1f, (k - 0.15f) / 0.1f) : 1f;
                float fade = Mathf.Clamp01((1f - k) / 0.3f);
                var hrt = _hearts[i];
                hrt.localScale = Vector3.one * (k <= 0 ? 0 : pop * fade);
                hrt.localPosition = new Vector3(_sway[i] + Mathf.Sin(k * 9f + i) * 0.08f, k * 1.1f, 0);
                if (cam != null) hrt.rotation = Quaternion.LookRotation(hrt.position - cam.transform.position, Vector3.up);
            }
        }
    }
}
