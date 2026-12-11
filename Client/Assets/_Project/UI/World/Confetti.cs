using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>Pháo giấy khi công trình lên cấp: các mảnh nhỏ nhiều màu bắn lên rồi rơi, xoay và mờ trong 1,6 s.</summary>
    public sealed class Confetti : MonoBehaviour
    {
        const float Life = 1.6f;
        public const int MaxBits = 28, MaxBursts = 3;
        Transform[] _bits;
        Vector3[] _vel, _spin;
        float _t;

        public static Confetti Burst(Transform parent, Vector3 at, int count)
        {
            // Decorative feedback only; cap simultaneous effects per island
            // so several confirmed upgrades cannot create unbounded objects.
            if (parent == null || !parent.gameObject.activeInHierarchy || count <= 0 || DisplaySettings.ReducedMotion) return null;
            int active = 0;
            foreach (Transform child in parent)
                if (child.gameObject.activeSelf && child.GetComponent<Confetti>() != null) active++;
            if (active >= MaxBursts) return null;
            count = Mathf.Min(count, MaxBits);
            var go = new GameObject("Confetti");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var c = go.AddComponent<Confetti>();
            var colors = new[]
            {
                WorldKit.Pal("select", "#F2C94C"), WorldKit.Pal("mat.flag", "#D9483B"),
                WorldKit.Pal("mat.window", "#9ED4E8"), WorldKit.Pal("mat.crop", "#6DB54A"), WorldKit.Pal("mat.flower", "#F2A0B6"),
            };
            c._bits = new Transform[count];
            c._vel = new Vector3[count];
            c._spin = new Vector3[count];
            var rng = new System.Random(at.GetHashCode());
            for (int i = 0; i < count; i++)
            {
                var b = WorldKit.Box("Bit", go.transform, Vector3.zero, new Vector3(0.14f, 0.02f, 0.09f), colors[i % colors.Length]);
                var collider = b.GetComponent<Collider>();
                if (collider != null)
                {
                    collider.enabled = false;
                    Destroy(collider);
                }
                c._bits[i] = b.transform;
                double a = rng.NextDouble() * Mathf.PI * 2;
                float h = 1.2f + (float)rng.NextDouble() * 1.6f;
                c._vel[i] = new Vector3((float)System.Math.Cos(a) * h, 4.2f + (float)rng.NextDouble() * 2.2f, (float)System.Math.Sin(a) * h);
                c._spin[i] = new Vector3((float)rng.NextDouble() * 720 - 360, (float)rng.NextDouble() * 720 - 360, (float)rng.NextDouble() * 720 - 360);
            }
            return c;
        }

        void Update()
        {
            if (DisplaySettings.ReducedMotion)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            // A hitch must not reverse particle velocity or keep expired
            // bursts alive. Use exponential drag and bounded simulation step.
            _t += Time.unscaledDeltaTime;
            if (_t >= Life)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float drag = Mathf.Exp(-1.2f * dt);
            float shrink = Mathf.Clamp01((Life - _t) / 0.4f);
            for (int i = 0; i < _bits.Length; i++)
            {
                _vel[i] += Vector3.down * 9f * dt;
                _vel[i] *= drag;
                _bits[i].localPosition += _vel[i] * dt;
                _bits[i].localRotation *= Quaternion.Euler(_spin[i] * dt);
                _bits[i].localScale = new Vector3(0.14f, 0.02f, 0.09f) * shrink;
            }

        }
    }
}
