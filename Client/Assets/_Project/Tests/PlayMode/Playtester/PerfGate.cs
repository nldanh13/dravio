#if UNITY_EDITOR || DRAVIO_QA_DOTNET
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Dravio.Tests.Playtester
{
    // A camera can keep its tween flag while clamped at the same target.
    // Compare against a fixed anchor so slow drift cannot pass as settled.
    public struct TutorialFocus
    {
        float _since, _x, _y, _focusX, _focusZ, _distance;
        bool _tracking;
        public bool Ready(float time, bool visible, bool animating, float x, float y, float focusX, float focusZ, float distance)
        {
            if (!visible) { _tracking = false; return false; }
            if (!animating) return true;
            if (!_tracking || Math.Abs(x - _x) > 1 || Math.Abs(y - _y) > 1 ||
                Math.Abs(focusX - _focusX) > .01f || Math.Abs(focusZ - _focusZ) > .01f ||
                Math.Abs(distance - _distance) > .01f)
            {
                _tracking = true;
                _since = time;
                _x = x; _y = y; _focusX = focusX; _focusZ = focusZ; _distance = distance;
                return false;
            }
            return time - _since >= .25f;
        }
    }

    public enum Verdict { Pass, Warn, Fail }

    /// <summary>Số đo thô, cấp phát trước để chính bot không tạo rác trong lúc đo.</summary>
    public sealed class PerfSample
    {
        public readonly double[] Ms;
        public readonly long[] Gc, Draw, Batches, SetPass, Triangles;
        public int Count, Unfocused;

        public PerfSample(int capacity)
        {
            Ms = new double[capacity];
            Gc = new long[capacity];
            Draw = new long[capacity];
            Batches = new long[capacity];
            SetPass = new long[capacity];
            Triangles = new long[capacity];
        }

        public bool Full => Count >= Ms.Length;
    }

    public sealed class PerfRow
    {
        public string Scene, Tier;
        public int Frames;
        public double AvgFps, Low1Fps, P95Ms, GcMean, GcFramesPct;
        public long GcMax, DrawMax, BatchesMax, SetPassMax, TrianglesMax;
        public double DrawAvg;
        public Verdict Verdict;
        public readonly List<string> Notes = new List<string>();
        public string Key => Scene + "/" + Tier;
    }

    /// <summary>
    /// Ngưỡng lấy từ Docs/GDD-2.0/03-Tech/D21-Interface-Measurement.md (M-10, M-11, M-12). Mức "low" là hạng máy của
    /// ngân sách đó nên vượt là FAIL; riêng island_zoom áp dụng mục tiêu < 120 cho cả low/medium.
    /// Các cảnh khác giữ chính sách medium WARN.
    /// Không dùng API Unity để kiểm được bằng dotnet.
    /// </summary>
    public static class PerfGate
    {
        public const double P95Ms = 33.3, SlowMs = 34, SlowPct = 5, StallMs = 50, StallPct = 1;
        public const double FailFps = 30, FailLowFps = 20;
        // Editor chạy trên PC: dưới 60 (trung bình) hoặc 30 (1% low) thì điện thoại gần như chắc chắn hụt 30 FPS.
        public const double WarnFps = 60, WarnLowFps = 30;
        public const long MaxDraw = 150, MaxTriangles = 150_000;
        public const long IslandZoomDrawTarget = 120; // strict acceptance for both tiers
        // M-11: 0 byte ở ≥ 99% khung. Ngưỡng FAIL 4 KB/khung là của bộ QA (≈ 7 MB rác mỗi phút ở 30 FPS).
        public const double GcFramesPct = 1, GcFailMean = 4096;
        // So với mốc đã lưu trước khi gộp nhánh đồ họa.
        public const double DropPct = 10;

        public static PerfRow Judge(string scene, string tier, PerfSample s, PerfSample idle, PerfRow before)
        {
            var row = new PerfRow { Scene = scene, Tier = tier, Frames = s.Count };
            if (s.Count < 60)
            {
                Raise(row, Verdict.Fail, "chỉ đo được " + s.Count + " khung, cần ít nhất 60");
                return row;
            }
            var ms = s.Ms.Take(s.Count).OrderBy(v => v).ToArray();
            int worst = Math.Max(1, s.Count / 100);
            row.AvgFps = 1000 / ms.Average();
            row.Low1Fps = 1000 / ms.Skip(s.Count - worst).Average();
            row.P95Ms = ms[Math.Min(s.Count - 1, (int)Math.Ceiling(s.Count * 0.95) - 1)];

            // Trừ phần Editor tự cấp phát và tự vẽ, đo lúc cảnh trống.
            long gcIdle = Median(idle.Gc, idle.Count), drawIdle = Median(idle.Draw, idle.Count);
            var gc = s.Gc.Take(s.Count).Select(v => Math.Max(0, v - gcIdle)).ToArray();
            row.GcMean = gc.Average();
            row.GcMax = gc.Max();
            row.GcFramesPct = 100.0 * gc.Count(v => v > 0) / s.Count;
            row.DrawMax = Math.Max(0, s.Draw.Take(s.Count).Max() - drawIdle);
            row.DrawAvg = Math.Max(0, s.Draw.Take(s.Count).Average() - drawIdle);
            row.BatchesMax = Math.Max(0, s.Batches.Take(s.Count).Max() - Median(idle.Batches, idle.Count));
            row.SetPassMax = Math.Max(0, s.SetPass.Take(s.Count).Max() - Median(idle.SetPass, idle.Count));
            row.TrianglesMax = Math.Max(0, s.Triangles.Take(s.Count).Max() - Median(idle.Triangles, idle.Count));

            double slow = 100.0 * ms.Count(v => v > SlowMs) / s.Count, stall = 100.0 * ms.Count(v => v > StallMs) / s.Count;
            if (row.AvgFps < FailFps) Raise(row, Verdict.Fail, "FPS trung bình " + N(row.AvgFps) + " < 30");
            else if (row.AvgFps < WarnFps) Raise(row, Verdict.Warn, "FPS trung bình " + N(row.AvgFps) + " < 60 trên PC, điện thoại dễ hụt 30");
            if (row.Low1Fps < FailLowFps) Raise(row, Verdict.Fail, "1% low " + N(row.Low1Fps) + " < 20");
            else if (row.Low1Fps < WarnLowFps) Raise(row, Verdict.Warn, "1% low " + N(row.Low1Fps) + " < 30");
            if (row.P95Ms > P95Ms) Raise(row, Verdict.Fail, "p95 " + N(row.P95Ms) + " ms > 33,3 ms");
            if (slow > SlowPct) Raise(row, Verdict.Fail, N(slow) + "% khung chậm hơn 34 ms, cho phép 5%");
            if (stall > StallPct) Raise(row, Verdict.Fail, N(stall) + "% khung chậm hơn 50 ms, cho phép 1%");

            var heavy = tier == "low" ? Verdict.Fail : Verdict.Warn;
            bool islandZoom = scene == "island_zoom";
            if (s.Draw.Take(s.Count).All(v => v <= 0))
                Raise(row, islandZoom ? Verdict.Fail : Verdict.Warn, "không đọc được bộ đếm draw call");
            else if (islandZoom && row.DrawMax >= IslandZoomDrawTarget)
                Raise(row, Verdict.Fail, "island_zoom: draw call cao nhất " + row.DrawMax + " phải dưới 120");
            else if (row.DrawMax > MaxDraw) Raise(row, heavy, "draw call cao nhất " + row.DrawMax + " > 150");
            if (islandZoom && s.SetPass.Take(s.Count).All(v => v <= 0))
                Raise(row, Verdict.Warn, "không đọc được bộ đếm SetPass");
            if (row.TrianglesMax > MaxTriangles) Raise(row, heavy, "tam giác cao nhất " + row.TrianglesMax + " > 150000");

            if (idle.Gc.Take(idle.Count).Concat(s.Gc.Take(s.Count)).All(v => v <= 0))
                Raise(row, Verdict.Warn, "bộ đếm GC toàn 0, kiểm lại Profiler trước khi tin");
            else if (row.GcMean > GcFailMean) Raise(row, Verdict.Fail, "cấp phát trung bình " + N(row.GcMean) + " byte mỗi khung");
            else if (row.GcFramesPct > GcFramesPct) Raise(row, Verdict.Warn, N(row.GcFramesPct) + "% khung có cấp phát, mục tiêu tối đa 1%");
            if (s.Unfocused > 0) Raise(row, Verdict.Warn, s.Unfocused + " khung đo lúc Unity mất focus, hãy đo lại");

            if (before != null)
            {
                Compare(row, "FPS trung bình", before.AvgFps, row.AvgFps, false);
                Compare(row, "1% low", before.Low1Fps, row.Low1Fps, false);
                Compare(row, "draw call cao nhất", before.DrawMax, row.DrawMax, true);
                if (before.SetPassMax > 0) Compare(row, "SetPass cao nhất", before.SetPassMax, row.SetPassMax, true);
                if (row.GcMean > before.GcMean + 256) Compare(row, "GC mỗi khung", before.GcMean, row.GcMean, true);
            }
            return row;
        }

        static void Compare(PerfRow row, string what, double was, double now, bool lowerIsBetter)
        {
            double limit = lowerIsBetter ? was * (1 + DropPct / 100) : was * (1 - DropPct / 100);
            if (lowerIsBetter ? now > limit : now < limit) Raise(row, Verdict.Warn, what + " kém mốc đã lưu: " + N(was) + " thành " + N(now));
        }

        static void Raise(PerfRow row, Verdict verdict, string note)
        {
            if (verdict > row.Verdict) row.Verdict = verdict;
            row.Notes.Add(verdict.ToString().ToUpperInvariant() + ": " + note);
        }

        static long Median(long[] values, int count)
        {
            if (count == 0) return 0;
            var sorted = values.Take(count).OrderBy(v => v).ToArray();
            return sorted[count / 2];
        }

        public static string N(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

        public const string CsvHeader = "scene,tier,frames,avg_fps,low1_fps,p95_ms,draw_max,draw_avg,batches_max,setpass_max,triangles_max,gc_mean,gc_max,gc_frames_pct,verdict";

        public static string Csv(PerfRow r) => string.Join(",", r.Scene, r.Tier, r.Frames.ToString(CultureInfo.InvariantCulture),
            N(r.AvgFps), N(r.Low1Fps), N(r.P95Ms), N(r.DrawMax), N(r.DrawAvg), N(r.BatchesMax), N(r.SetPassMax), N(r.TrianglesMax),
            N(r.GcMean), N(r.GcMax), N(r.GcFramesPct), r.Verdict.ToString().ToUpperInvariant());

        /// <summary>Đọc mốc đã lưu; dòng hỏng thì bỏ qua thay vì làm hỏng lượt đo.</summary>
        public static Dictionary<string, PerfRow> Parse(string csv)
        {
            var rows = new Dictionary<string, PerfRow>(StringComparer.Ordinal);
            foreach (string line in (csv ?? "").Split('\n').Skip(1))
            {
                var c = line.Trim().Split(',');
                if (c.Length < 12 || !D(c[3], out double avg) || !D(c[4], out double low) || !D(c[6], out double draw) || !D(c[11], out double gc)) continue;
                D(c[9], out double setPass);
                var row = new PerfRow { Scene = c[0], Tier = c[1], AvgFps = avg, Low1Fps = low, DrawMax = (long)draw, SetPassMax = (long)setPass, GcMean = gc };
                rows[row.Key] = row;
            }
            return rows;
        }

        static bool D(string text, out double value) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        public static string Table(IEnumerable<PerfRow> rows)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("| Cảnh | Chất lượng | FPS TB | 1% low | p95 ms | Draw call max | Batches max | SetPass max | GC TB/khung | Khung có GC | Kết quả |\n");
            sb.Append("|---|---|---|---|---|---|---|---|---|---|---|\n");
            foreach (var r in rows)
                sb.Append("| ").Append(string.Join(" | ", r.Scene, r.Tier, N(r.AvgFps), N(r.Low1Fps), N(r.P95Ms), N(r.DrawMax), N(r.BatchesMax),
                    N(r.SetPassMax), N(r.GcMean) + " B", N(r.GcFramesPct) + "%", r.Verdict.ToString().ToUpperInvariant())).Append(" |\n");
            foreach (var r in rows)
                foreach (string note in r.Notes) sb.Append("- ").Append(r.Key).Append(" · ").Append(note).Append('\n');
            return sb.ToString();
        }
    }
}
#endif
