using System;
using Dravio.Core.Audio;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Bảng clip đã duyệt (D22.44): mỗi slot là tên một <see cref="SfxCue"/> hoặc <see cref="MusicTrack"/>. Slot trống là hợp lệ,
    /// slot đó im lặng. Tệp nằm ở Assets/_Project/Audio/Sfx/ (WAV) và Assets/_Project/Audio/Music/ (WAV/OGG) để
    /// DravioAssetImportRules tự đặt ADPCM và Streaming. Không để trong Resources. Tạo asset đúng đường dẫn
    /// <see cref="EditorPath"/>; khi build, thêm nó vào Player Settings → Preloaded Assets.
    /// Chỉ gán clip đã có chứng từ quyền dùng (D22.47).
    /// </summary>
    [CreateAssetMenu(menuName = "Dravio/Audio Bank", fileName = "AudioBank")]
    public sealed class AudioBank : ScriptableObject
    {
        public const string EditorPath = "Assets/_Project/Audio/AudioBank.asset";

        [Serializable]
        public struct Entry
        {
            public string Slot;
            public AudioClip Clip;
        }

        public Entry[] Entries;

        /// <summary>Bảng đang dùng; null khi dự án chưa có âm thanh cuối.</summary>
        public static AudioBank Current { get; private set; }

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        public static AudioClip Find(SfxCue cue) => cue == SfxCue.None ? null : Find(cue.ToString());
        public static AudioClip Find(MusicTrack track) => track == MusicTrack.None ? null : Find(track.ToString());

        static AudioClip Find(string slot)
        {
            var bank = Current;
            if (bank == null || bank.Entries == null) return null;
            foreach (var e in bank.Entries)
                if (e.Slot == slot && e.Clip != null) return e.Clip;
            return null;
        }
    }
}
