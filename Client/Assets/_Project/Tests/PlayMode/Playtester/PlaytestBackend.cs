#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Dravio.Tests.Playtester
{
    /// <summary>Một phần của lượt kiểm thử chung, thành một dòng trong bảng tổng kết.</summary>
    sealed class PlaytestPart
    {
        public string Name, Note, Detail;
        public Verdict Verdict;

        public static string Summary(IReadOnlyList<PlaytestPart> parts)
        {
            var sb = new StringBuilder("| Phần | Kết quả | Ghi chú |\n|---|---|---|\n");
            foreach (var p in parts)
                sb.Append("| ").Append(p.Name).Append(" | ").Append(p.Verdict.ToString().ToUpperInvariant()).Append(" | ").Append(p.Note).Append(" |\n");
            return sb.ToString();
        }
    }

    /// <summary>Chạy bot Backend và ba kiểm tra dữ liệu ngoài Unity, song song, bằng .NET 8 và Node.js trong PATH.</summary>
    static class PlaytestBackend
    {
        const float LimitSeconds = 600f;

        sealed class Job
        {
            public string Name, File, Arguments, StartError;
            public Process Process;
            public readonly List<string> Output = new List<string>();

            public void Start(string folder)
            {
                Process = new Process
                {
                    StartInfo = new ProcessStartInfo(File, Arguments)
                    {
                        WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true,
                        RedirectStandardOutput = true, RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
                    },
                };
                // Biến của Editor không được lọt vào máy chủ đang kiểm.
                Process.StartInfo.EnvironmentVariables.Remove("DRAVIO_EDITOR_MODE");
                Process.StartInfo.EnvironmentVariables.Remove("DRAVIO_EDITOR_CONNECTION");
                Process.OutputDataReceived += Keep;
                Process.ErrorDataReceived += Keep;
                try
                {
                    Process.Start();
                    Process.BeginOutputReadLine();
                    Process.BeginErrorReadLine();
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    StartError = "không chạy được lệnh " + File + ". Cần " + (File == "dotnet" ? ".NET 8 SDK" : "Node.js 22") + " trong PATH, cài xong mở lại Unity";
                }
            }

            void Keep(object sender, DataReceivedEventArgs e)
            {
                if (e.Data == null) return;
                lock (Output) Output.Add(e.Data);
            }

            public bool Done => StartError != null || Process.HasExited;
        }

        public static IEnumerator Run(Action<PlaytestPart> finished)
        {
            string root = Path.GetFullPath(Path.Combine(PlaytestFlags.Client, ".."));
            var jobs = new[]
            {
                new Job { Name = "Bot Backend (Tân thủ, 30 ngày, Phá game)", File = "dotnet", Arguments = "run --project Backend/QA/Playtester -c Release" },
                new Job { Name = "Dữ liệu game (check-all)", File = "node", Arguments = "GameData/check-all.mjs" },
                new Job { Name = "Vòng đời UI (check-ui-lifetime)", File = "node", Arguments = "Client/tools/check-ui-lifetime.mjs" },
                new Job { Name = "Văn hóa máy (check-culture)", File = "node", Arguments = "Client/tools/check-culture.mjs" },
            };
            try
            {
                foreach (var job in jobs) job.Start(root);
                float end = Time.realtimeSinceStartup + LimitSeconds;
                while (jobs.Any(j => !j.Done) && Time.realtimeSinceStartup < end) yield return null;
                foreach (var job in jobs) finished(Judge(job));
            }
            finally
            {
                foreach (var job in jobs)
                {
                    if (job.Process == null) continue;
                    if (!job.Done) job.Process.Kill();
                    job.Process.Dispose();
                }
            }
        }

        static PlaytestPart Judge(Job job)
        {
            var part = new PlaytestPart { Name = job.Name, Verdict = Verdict.Fail };
            if (job.StartError != null) part.Note = part.Detail = job.StartError;
            else if (!job.Process.HasExited) part.Note = part.Detail = "quá " + PerfGate.N(LimitSeconds) + " giây chưa xong";
            else
            {
                job.Process.WaitForExit(); // Chờ đọc hết dòng cuối.
                string[] lines;
                lock (job.Output) lines = job.Output.ToArray();
                int findings = lines.Count(l => l.StartsWith("### [", StringComparison.Ordinal));
                int code = job.Process.ExitCode;
                part.Verdict = code != 0 ? Verdict.Fail : findings > 0 ? Verdict.Warn : Verdict.Pass;
                part.Note = code != 0 ? "mã thoát " + code : findings > 0 ? "máy chủ ổn định, " + findings + " lỗi nội dung cần sửa" : "đạt";
                // Báo cáo bot giữ nguyên; các kiểm tra khác chỉ cần phần cuối.
                part.Detail = string.Join("\n", job.File == "dotnet" ? lines.Select(l => l.StartsWith("#", StringComparison.Ordinal) ? "##" + l : l)
                    : lines.Skip(Math.Max(0, lines.Length - 20)));
            }
            return part;
        }
    }
}
#endif
