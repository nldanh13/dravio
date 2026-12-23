#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using Dravio.Core.Audio;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Tiếng giữ chỗ tổng hợp cho Editor và desktop khi slot chưa có clip duyệt. Ngắn, êm, đỉnh thấp để hai tiếng chồng nhau
    /// không vỡ. Không dùng cho bản Android.
    /// </summary>
    static class PlaceholderSfx
    {
        const int Rate = 24000;

        // Mỗi nốt: bắt đầu, dài (giây), tần số đầu, tần số cuối, độ lớn.
        static float[] Notes(SfxCue cue)
        {
            switch (cue)
            {
                case SfxCue.Tap: return new[] { 0f, .05f, 520, 430, 1 };
                case SfxCue.Primary: return new[] { 0f, .07f, 440, 560, 1, .03f, .08f, 660, 700, .6f };
                case SfxCue.PanelOpen: return new[] { 0f, .12f, 330, 520, 1 };
                case SfxCue.PanelClose: return new[] { 0f, .11f, 480, 310, 1 };
                case SfxCue.Denied: return new[] { 0f, .12f, 240, 200, 1 };
                case SfxCue.Feed: return new[] { 0f, .09f, 420, 560, 1, .1f, .12f, 500, 720, .9f };
                case SfxCue.BuildStart: return new[] { 0f, .09f, 210, 130, 1, .13f, .1f, 230, 140, .9f };
                case SfxCue.EggStart: return new[] { 0f, .2f, 392, 440, 1, .12f, .24f, 587, 587, .6f };
                case SfxCue.BattleStart: return new[] { 0f, .2f, 196, 294, 1, .14f, .3f, 392, 392, .8f };
                case SfxCue.Harvest: return new[] { 0f, .21f, 740, 810, 1, .06f, .23f, 1110, 1250, .72f };
                case SfxCue.BuildDone: return new[] { 0f, .2f, 392, 392, 1, .1f, .22f, 494, 494, .9f, .2f, .35f, 587, 587, .9f };
                case SfxCue.LevelUp: return new[] { 0f, .18f, 523, 523, 1, .09f, .2f, 659, 659, .9f, .18f, .36f, 784, 784, .9f };
                case SfxCue.Hatch: return new[] { 0f, .08f, 1110, 320, .7f, .09f, .22f, 587, 880, 1, .24f, .4f, 1175, 1175, .6f };
                case SfxCue.Loss: return new[] { 0f, .48f, 330, 330, 1, .18f, .56f, 262, 262, .9f };
                case SfxCue.Win: return new[] { 0f, .32f, 392, 392, 1, .1f, .33f, 523, 523, 1, .2f, .34f, 659, 659, 1, .3f, .45f, 784, 784, 1 };
                default: return null;
            }
        }

        public static AudioClip Create(SfxCue cue)
        {
            var notes = Notes(cue);
            if (notes == null) return null;
            float seconds = 0;
            for (int n = 0; n < notes.Length; n += 5) seconds = Mathf.Max(seconds, notes[n] + notes[n + 1]);
            var pcm = new float[Mathf.CeilToInt(seconds * Rate)];
            float peak = 0.001f;
            for (int i = 0; i < pcm.Length; i++)
            {
                double v = 0, at = i / (double)Rate;
                for (int n = 0; n < notes.Length; n += 5)
                {
                    double t = at - notes[n], d = notes[n + 1];
                    if (t <= 0 || t >= d) continue;
                    double u = t / d, phase = 2 * Math.PI * t * (notes[n + 2] + .5 * (notes[n + 3] - notes[n + 2]) * u);
                    v += notes[n + 4] * Math.Min(1, t * 240) * (1 - u) * (1 - u) * (Math.Sin(phase) + .2 * Math.Sin(2 * phase));
                }
                pcm[i] = (float)v;
                peak = Mathf.Max(peak, Mathf.Abs(pcm[i]));
            }
            float gain = (Sfx.IsUi(cue) ? .12f : .24f) / peak;
            for (int i = 0; i < pcm.Length; i++) pcm[i] *= gain;
            var clip = AudioClip.Create("Placeholder_" + cue, pcm.Length, 1, Rate, false);
            if (clip == null || clip.SetData(pcm, 0)) return clip;
            Object.Destroy(clip);
            return null;
        }
    }
}
#endif
