using System;
using System.Collections.Generic;

namespace Dravio.Core.Audio
{
    /// <summary>Cue P1 theo D22. Tên enum cũng là tên slot trong AudioBank. Nhóm giao diện đứng trước, số lớn được ưu tiên hơn.</summary>
    public enum SfxCue
    {
        None,
        Tap, Primary, PanelClose, PanelOpen, Denied,
        Feed, BuildStart, EggStart, BattleStart, Harvest, BuildDone, LevelUp, Hatch, Loss, Win,
    }

    public enum MusicTrack { None, IslandDay, IslandNight, Battle }

    /// <summary>
    /// Cửa phát âm chung (D22: sự kiện → router → ưu tiên → pool). Nơi gọi chỉ nêu sự kiện; nền tảng gắn <see cref="Sink"/>
    /// lúc khởi động. Chưa gắn (test, máy chủ, chạy batch) thì không làm gì. Âm gameplay chỉ gọi sau biên nhận đã xác nhận.
    /// </summary>
    public static class Sfx
    {
        public static Action<SfxCue> Sink;
        public static void Play(SfxCue cue)
        {
            if (cue != SfxCue.None) Sink?.Invoke(cue);
        }

        public static bool IsUi(SfxCue cue) => cue >= SfxCue.Tap && cue <= SfxCue.Denied;
    }

    /// <summary>
    /// Chống chồng âm: gom yêu cầu trong một khung hình rồi mới chọn. Một chạm mở bảng chỉ phát tiếng mở bảng; có âm gameplay
    /// thì bỏ tiếng giao diện; mỗi khung tối đa hai âm gameplay; cùng cue phải cách nhau một khoảng ngắn.
    /// </summary>
    public sealed class SfxGate
    {
        public const double UiGap = 0.05, GameplayGap = 0.15, MajorGap = 0.5;
        public const int MaxPerFlush = 2;
        readonly double[] _last = new double[(int)SfxCue.Win + 1];
        double _lastUi = double.NegativeInfinity;
        uint _wanted;

        public SfxGate() => Reset();

        public void Request(SfxCue cue)
        {
            if (cue > SfxCue.None && cue <= SfxCue.Win) _wanted |= 1u << (int)cue;
        }

        /// <summary>Bỏ các yêu cầu đang gom (tắt tiếng, app xuống nền) để không phát bù.</summary>
        public void Clear() => _wanted = 0;

        public void Reset()
        {
            Clear();
            _lastUi = double.NegativeInfinity;
            for (int i = 0; i < _last.Length; i++) _last[i] = double.NegativeInfinity;
        }

        static double Gap(SfxCue cue) => cue >= SfxCue.BuildDone ? MajorGap : GameplayGap;

        public void Flush(double now, List<SfxCue> output)
        {
            output.Clear();
            uint wanted = _wanted;
            _wanted = 0;
            if (wanted == 0) return;
            bool gameplay = false;
            for (int i = (int)SfxCue.Win; i > (int)SfxCue.Denied; i--)
            {
                if ((wanted & (1u << i)) == 0) continue;
                gameplay = true;
                if (output.Count >= MaxPerFlush || now - _last[i] < Gap((SfxCue)i)) continue;
                _last[i] = now;
                output.Add((SfxCue)i);
            }
            if (gameplay || now - _lastUi < UiGap) return;
            for (int i = (int)SfxCue.Denied; i >= (int)SfxCue.Tap; i--)
            {
                if ((wanted & (1u << i)) == 0) continue;
                _lastUi = now;
                output.Add((SfxCue)i);
                return;
            }
        }
    }

    /// <summary>
    /// Chọn nguồn phát trong pool cố định. Mỗi cue tối đa hai tiếng cùng lúc (audio_vfx.json max_concurrent), quá thì thay
    /// tiếng cũ nhất của chính nó. Pool đầy thì tiếng giao diện nhường trước, rồi tới tiếng cũ nhất.
    /// </summary>
    public sealed class SfxVoices
    {
        public const int MaxSame = 2;
        readonly SfxCue[] _cue;
        readonly double[] _start, _end;

        public SfxVoices(int count)
        {
            _cue = new SfxCue[count];
            _start = new double[count];
            _end = new double[count];
        }

        public int Count => _cue.Length;

        /// <summary>Chỉ số nguồn cần dùng; -1 khi tiếng giao diện không được chen vào pool toàn âm gameplay.</summary>
        public int Take(SfxCue cue, double now, double seconds)
        {
            int free = -1, same = 0, oldestSame = -1, oldestUi = -1, oldest = -1;
            for (int i = 0; i < _cue.Length; i++)
            {
                if (_cue[i] == SfxCue.None || _end[i] <= now)
                {
                    if (free < 0) free = i;
                    continue;
                }
                if (oldest < 0 || _start[i] < _start[oldest]) oldest = i;
                if (Sfx.IsUi(_cue[i]) && (oldestUi < 0 || _start[i] < _start[oldestUi])) oldestUi = i;
                if (_cue[i] != cue) continue;
                same++;
                if (oldestSame < 0 || _start[i] < _start[oldestSame]) oldestSame = i;
            }
            int pick = same >= MaxSame ? oldestSame : free >= 0 ? free : oldestUi >= 0 ? oldestUi : Sfx.IsUi(cue) ? -1 : oldest;
            if (pick < 0) return -1;
            _cue[pick] = cue;
            _start[pick] = now;
            _end[pick] = now + seconds;
            return pick;
        }

        public void Clear() => Array.Clear(_cue, 0, _cue.Length);
    }
}
