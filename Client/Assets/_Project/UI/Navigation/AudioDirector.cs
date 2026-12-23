using System;
using System.Collections.Generic;
using Dravio.Core.Audio;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Chủ duy nhất của âm giao diện, cue gameplay và nhạc nền (D22.04, .31, .34, .39, .40). Pool nguồn tạo một lần, không tạo/hủy
    /// theo sự kiện. Âm lượng đọc thẳng từ <see cref="SettingsStore"/> mỗi khung hình nên kéo thanh nghe thấy ngay.
    /// Slot chưa có clip thì im lặng, không lỗi. Riêng Editor và bản desktop có tiếng tổng hợp giữ chỗ; bản Android thì không,
    /// vì âm tổng hợp phải qua duyệt nghe trước (AUDIO_LICENSED_V1).
    /// </summary>
    [DefaultExecutionOrder(9000)]
    public sealed class AudioDirector : MonoBehaviour
    {
        public const int VoiceCount = 8;
        public const float CrossfadeSeconds = 1.2f;

        public static AudioDirector Instance { get; private set; }

        readonly SfxGate _gate = new SfxGate();
        readonly SfxVoices _voices = new SfxVoices(VoiceCount);
        readonly List<SfxCue> _batch = new List<SfxCue>(SfxGate.MaxPerFlush);
        readonly AudioClip[] _made = new AudioClip[(int)SfxCue.Win + 1];
        readonly AudioSource[] _sources = new AudioSource[VoiceCount];
        readonly AudioSource[] _music = new AudioSource[2];
        readonly float[] _musicFade = new float[2];
        int _musicOn;
        MusicTrack _track;
        AudioListener _listener;
        float _nextListenerCheck;

        /// <summary>Bản nhạc của màn hiện tại; đặt lại cùng giá trị thì không phát lại từ đầu.</summary>
        public static MusicTrack Track { get; set; }

        /// <summary>Số cue đã thực sự gửi tới nguồn phát (cho test).</summary>
        public int PlayedCount { get; private set; }
        public float MusicVolume => _music[_musicOn] != null ? _music[_musicOn].volume : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!Application.isBatchMode) Ensure();
        }

        public static AudioDirector Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AudioDirector");
            DontDestroyOnLoad(go);
            return go.AddComponent<AudioDirector>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            for (int i = 0; i < _sources.Length; i++) _sources[i] = Source(false);
            for (int i = 0; i < _music.Length; i++) _music[i] = Source(true);
            Sfx.Sink = Receive;
#if UNITY_EDITOR
            if (AudioBank.Current == null) UnityEditor.AssetDatabase.LoadAssetAtPath<AudioBank>(AudioBank.EditorPath);
#endif
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0;
            s.loop = loop;
            s.priority = loop ? 0 : 64;
            return s;
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            if (Sfx.Sink == Receive) Sfx.Sink = null;
            foreach (var clip in _made)
                if (clip != null) Destroy(clip);
        }

        void Receive(SfxCue cue) => _gate.Request(cue);

        void OnApplicationPause(bool paused) { if (paused) Silence(); }

        // Quay lại app không phát bù cue cũ (D22.35).
        void Silence()
        {
            _gate.Clear();
            _voices.Clear();
            foreach (var s in _sources)
                if (s != null) s.Stop();
        }

        static float Level(int percent) => Mathf.Clamp01(percent / 100f);

        void LateUpdate()
        {
            var settings = SettingsStore.Current;
            float sfx = settings.MuteAll ? 0f : Level(settings.Sfx);
            foreach (var s in _sources) s.volume = sfx;
            if (sfx <= 0f || AudioListener.pause) _gate.Clear();
            else
            {
                double now = Time.unscaledTimeAsDouble;
                _gate.Flush(now, _batch);
                foreach (var cue in _batch) Emit(cue, now);
            }
            Music(settings.MuteAll ? 0f : Level(settings.Music));
        }

        AudioClip ClipFor(SfxCue cue)
        {
            var clip = AudioBank.Find(cue);
            if (clip != null) return clip;
#if UNITY_EDITOR || UNITY_STANDALONE
            return _made[(int)cue] != null ? _made[(int)cue] : _made[(int)cue] = PlaceholderSfx.Create(cue);
#else
            return null;
#endif
        }

        void Emit(SfxCue cue, double now)
        {
            var clip = ClipFor(cue);
            if (clip == null || clip.loadState == AudioDataLoadState.Failed) return;
            int i = _voices.Take(cue, now, clip.length);
            if (i < 0) return;
            NeedListener();
            var s = _sources[i];
            s.Stop();
            s.clip = clip;
            s.Play();
            PlayedCount++;
        }

        void Music(float level)
        {
            if (_track != Track)
            {
                _track = Track;
                var clip = AudioBank.Find(_track);
                // Chuyển sang bản không có clip thì bản cũ vẫn mờ dần, không cắt đột ngột.
                if (clip == null || clip != _music[_musicOn].clip || !_music[_musicOn].isPlaying)
                {
                    _musicOn = 1 - _musicOn;
                    var next = _music[_musicOn];
                    next.Stop();
                    next.clip = clip;
                    _musicFade[_musicOn] = 0f;
                    if (clip != null) { NeedListener(); next.Play(); }
                }
            }
            float step = Time.unscaledDeltaTime / CrossfadeSeconds;
            for (int i = 0; i < _music.Length; i++)
            {
                _musicFade[i] = Mathf.MoveTowards(_musicFade[i], i == _musicOn ? 1f : 0f, step);
                _music[i].volume = level * _musicFade[i];
                if (i != _musicOn && _musicFade[i] <= 0f && _music[i].clip != null)
                {
                    _music[i].Stop();
                    _music[i].clip = null; // Nhả bộ đệm streaming.
                }
            }
        }

        // Cảnh Boot sinh bằng mã thường không có AudioListener; chỉ thêm khi không ai có, và nhường khi cảnh có cái khác.
        void NeedListener()
        {
            if (Time.unscaledTime < _nextListenerCheck) return;
            _nextListenerCheck = Time.unscaledTime + 1f;
            bool other = false;
            foreach (var l in FindObjectsByType<AudioListener>())
                if (l != _listener && l.isActiveAndEnabled) other = true;
            if (_listener == null && !other) _listener = gameObject.AddComponent<AudioListener>();
            else if (_listener != null) _listener.enabled = !other;
        }
    }
}
