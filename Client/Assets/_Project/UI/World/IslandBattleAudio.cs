#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.Collections.Generic;
using Dravio.Core.Network;
using Dravio.UI.Navigation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dravio.UI.World
{
    // D22 prototype cues for the local replay and hatchery. No imported audio, global
    // mixer changes or access to the simulation's random number generator.
    public sealed class IslandBattleAudio : IDisposable
    {
        const string Preference = "dravio.battle.sfx.v1";
        const int Rate = 24000;
        enum Cue { None, Cast, Impact, Heal, Block, Down, Phase, Win, Loss, Shell, Chirp }
        readonly AudioSource[] _voices = new AudioSource[3];
        readonly AudioClip[] _clips = new AudioClip[(int)Cue.Chirp + 1];
        readonly GameObject _root;
        static event Action Muted;
        bool _paused, _disposed;
        double _next;
        int _voice;
        Cue _last;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Preference, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(Preference, value ? 1 : 0);
                PlayerPrefs.Save();
                if (!value) Muted?.Invoke();
            }
        }

        public IslandBattleAudio(Transform parent)
        {
            _root = new GameObject("BattleSfx");
            _root.transform.SetParent(parent, false);
            Application.focusChanged += FocusChanged;
            Muted += Stop;
        }

        void FocusChanged(bool focused)
        {
            if (!focused) Stop();
        }

        void Stop()
        {
            foreach (var voice in _voices)
                if (voice != null) voice.Stop();
            _next = 0;
            _last = Cue.None;
        }

        public void Pause(bool paused)
        {
            _paused = paused;
            if (paused) Stop();
        }

        // At 4x a frame may cross several ticks. Keep just the most
        // informative cue in the batch and never queue a catch-up burst.
        public void Play(IReadOnlyList<BattleReplayV1.Event> events)
        {
            Cue chosen = Cue.None;
            for (int i = 0; i < events.Count; ++i)
            {
                var e = events[i];
                Cue cue = Cue.None;
                switch (e.Kind)
                {
                    case BattleReplayV1.Kind.Cast: cue = Cue.Cast; break;
                    case BattleReplayV1.Kind.Hit:
                        if ((e.Flags & BattleReplayV1.HitMiss) == 0)
                            cue = (e.Flags & BattleReplayV1.HitShielded) != 0 ? Cue.Block : Cue.Impact;
                        break;
                    case BattleReplayV1.Kind.Heal: cue = e.Shield ? Cue.Block : Cue.Heal; break;
                    case BattleReplayV1.Kind.Defeat: cue = Cue.Down; break;
                    case BattleReplayV1.Kind.Status:
                        if (e.On && e.StatusKind == 4) cue = Cue.Phase; // replay_v1 BOSS
                        break;
                }
                if (cue > chosen) chosen = cue;
            }
            if (chosen != Cue.None) Sound(chosen);
        }

        public void Result(bool win)
        {
            Stop();
            Sound(win ? Cue.Win : Cue.Loss);
        }

        public void ShellBreak() => Sound(Cue.Shell);
        public void Chirp(string size) => Sound(Cue.Chirp, size == "large" ? .78f : size == "medium" ? .91f : 1f);

        // Tiếng rồng kêu theo thanh Giọng rồng, còn lại theo Hiệu ứng.
        static int Volume(Cue cue) => cue == Cue.Chirp ? SettingsStore.Current.Voice : SettingsStore.Current.Sfx;

        void Sound(Cue cue, float pitch = 1f)
        {
            if (_disposed || _paused || _root == null || !_root.activeInHierarchy ||
                Application.isBatchMode || !Application.isFocused || AudioListener.pause ||
                SettingsStore.Current.MuteAll || Volume(cue) <= 0 || !Enabled) return;
            double now = AudioSettings.dspTime;
            if (now < _next && cue <= _last) return;
            if (_voices[0] == null) Prepare();
            var voice = _voices[_voice];
            var clip = _clips[(int)cue];
            if (clip == null) return;
            voice.Stop();
            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = Mathf.Clamp01(Volume(cue) / 100f);
            voice.Play();
            _voice = (_voice + 1) % _voices.Length;
            _last = cue;
            _next = now + .095;
        }

        void Prepare()
        {
            // A generated Boot scene often has no listener at all. Reuse a
            // scene listener if one is active and leave it alone on disposal.
            var listeners = Object.FindObjectsByType<AudioListener>();
            if (!Array.Exists(listeners, l => l.isActiveAndEnabled)) _root.AddComponent<AudioListener>();
            for (int i = 0; i < _voices.Length; ++i)
            {
                var voice = _voices[i] = _root.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0;
            }
            for (int i = 1; i < _clips.Length; ++i) _clips[i] = Synthesize((Cue)i);
        }

        /// <summary>Dựng sẵn các tiếng khi mở trận, không để tới đòn đầu tiên. Đang tắt tiếng thì khỏi dựng.</summary>
        public void Warm()
        {
            if (_disposed || _voices[0] != null || Application.isBatchMode || !Enabled ||
                SettingsStore.Current.MuteAll || SettingsStore.Current.Sfx <= 0) return;
            Prepare();
        }

        // Linear frequency glide with a short attack and a soft release.
        static double Note(double t, double duration, double start, double end)
        {
            if (t <= 0 || t >= duration) return 0;
            double u = t / duration;
            double phase = 2 * Math.PI * t * (start + .5 * (end - start) * u);
            return Math.Min(1, t * 240) * (1 - u) * (1 - u) *
                (Math.Sin(phase) + .2 * Math.Sin(2.01 * phase));
        }

        static AudioClip Synthesize(Cue cue)
        {
            var pcm = new float[cue == Cue.Win || cue == Cue.Loss ? Rate * 3 / 4 : Rate / 3];
            var noise = new System.Random(73);
            double peak = 0;
            for (int i = 0; i < pcm.Length; ++i)
            {
                double t = i / (double)Rate;
                double value = cue switch
                {
                    Cue.Cast => Note(t, .21, 285, 910) + .25 * Note(t, .16, 610, 1280),
                    Cue.Impact => Note(t, .16, 190, 45) +
                        .42 * Note(t, .065, 950, 250) * (2 * noise.NextDouble() - 1),
                    Cue.Heal => Note(t, .26, 660, 660) + Note(t - .075, .25, 880, 880),
                    Cue.Block => Note(t, .23, 570, 545) + .55 * Note(t, .17, 1510, 1470),
                    Cue.Down => Note(t, .32, 370, 115),
                    Cue.Phase => Note(t, .32, 165, 165) + Note(t - .115, .21, 246, 246),
                    Cue.Shell => (Note(t, .076, 1110, 320) + .6 * Note(t - .077, .078, 920, 240)) *
                        (2 * noise.NextDouble() - 1) + .35 * Note(t - .08, .22, 1175, 1319),
                    Cue.Chirp => Note(t, .15, 570, 1220) + .86 * Note(t - .105, .22, 1175, 750),
                    Cue.Win => Note(t, .32, 392, 392) + Note(t - .1, .33, 523, 523) +
                        Note(t - .2, .34, 659, 659) + Note(t - .3, .45, 784, 784),
                    _ => Note(t, .48, 330, 330) + Note(t - .18, .56, 262, 262)
                };
                peak = Math.Max(peak, Math.Abs(value));
                pcm[i] = (float)value;
            }
            // Peak <= 0.26 per voice, including the brief three-way overlap.
            float gain = (float)(.26 / Math.Max(peak, .001));
            for (int i = 0; i < pcm.Length; ++i) pcm[i] *= gain;
            var clip = AudioClip.Create("Battle_" + cue, pcm.Length, 1, Rate, false);
            if (clip == null || clip.SetData(pcm, 0)) return clip;
            Object.Destroy(clip);
            return null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Application.focusChanged -= FocusChanged;
            Muted -= Stop;
            Stop();
            if (_root != null)
            {
                _root.SetActive(false);
                Object.Destroy(_root);
            }
            foreach (var clip in _clips)
                if (clip != null) Object.Destroy(clip);
        }
    }
}
#endif
