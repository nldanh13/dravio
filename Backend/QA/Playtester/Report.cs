using System.Text;

namespace WingsToLight.QA.Playtester;

internal enum Severity { Critical, Medium, Minor }

internal sealed record Finding(Severity Level, string Title, string Evidence, string Repro);

/// <summary>Collects facts from every profile. A failed invariant is a finding and makes the run exit 1.</summary>
internal sealed class Report
{
    readonly StringBuilder _text = new();
    readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    public readonly List<Finding> Findings = new();
    public int Broken { get; private set; }

    public void Line(string text = "")
    {
        Console.WriteLine(text);
        _text.AppendLine(text);
    }

    public void Head(string text) { Line(); Line("## " + text); Line(); }

    /// <summary>Content or design gap noticed while playing. Reported, but does not fail the run.</summary>
    public void Note(Severity level, string title, string evidence, string repro)
    {
        if (_seen.Add(title)) Findings.Add(new Finding(level, title, evidence, repro));
    }

    /// <summary>Broken guarantee (crash, negative balance, duplicated reward, stuck flow). Fails the run.</summary>
    public void Break(string title, string evidence, string repro)
    {
        Broken++;
        Note(Severity.Critical, title, evidence, repro);
    }

    public void Check(bool ok, string what, string evidence = "", string repro = "")
    {
        Line($"- {(ok ? "PASS" : "FAIL")} {what}");
        if (!ok) Break(what, evidence, repro);
    }

    public void Save(string directory)
    {
        Head($"Lỗi phát hiện ({Findings.Count})");
        if (Findings.Count == 0) Line("Không có.");
        foreach (var level in new[] { Severity.Critical, Severity.Medium, Severity.Minor })
            foreach (var f in Findings.Where(x => x.Level == level))
            {
                string label = level switch { Severity.Critical => "Nghiêm trọng", Severity.Medium => "Trung bình", _ => "Nhỏ" };
                Line($"### [{label}] {f.Title}");
                Line();
                Line("- Bằng chứng: " + f.Evidence);
                Line("- Tái hiện: " + f.Repro);
                Line();
            }
        Line(Broken == 0 ? "KẾT QUẢ: PASS (không vi phạm bất biến nào)" : $"KẾT QUẢ: FAIL ({Broken} vi phạm bất biến)");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "report.md"), _text.ToString());
    }
}
