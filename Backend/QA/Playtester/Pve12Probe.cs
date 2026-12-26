using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.QA.Playtester;

// Paired trials on a detached copy. No server commands, rewards or changes to the grinder.
internal sealed class Pve12Probe
{
    internal const int Trials = 500;
    byte[] snapshot;
    string[] slots;
    int best = -1;

    public void Observe(IslandState state, List<string> team)
    {
        int score = team.Where(id => id != null).Sum(id => state.Dragon(id).Level);
        if (score <= best) return;
        snapshot = IslandSnapshotCodec.EncodeView(state, false);
        slots = team.Select(id => id ?? "").ToArray();
        best = score;
    }

    public void ReportResults(Report report, P1Rules rules)
    {
        report.Head("PVE_012 · thử nghiệm riêng, không cấp thưởng");
        if (snapshot == null)
        {
            report.Line("Chưa gặp PVE_012 trong lượt cày này, không có mẫu để mô phỏng.");
            return;
        }

        var stage = rules.Pve.Stages.Single(s => s.Id == "PVE_012");
        var ids = slots.Where(id => id.Length > 0).ToArray();
        report.Line($"Lấy đội có tổng cấp cao nhất khi thử màn. Giữ nguyên vị trí, kỹ năng và đồ. Mỗi ô dùng cùng {Trials} seed.");
        report.Line("| Cấp rồng | Chiến thuật | Thắng | Thua trước hạn | Hết giờ |");
        report.Line("|---|---|---:|---:|---:|");
        foreach (int floor in new[] { 0, 10, 12, 15, 20 })
        {
            var copy = IslandSnapshotCodec.DecodeView(snapshot);
            foreach (string id in ids)
            {
                var dragon = copy.Dragon(id);
                dragon.Level = Math.Max(floor, dragon.Level);
            }
            string label = floor == 0 ? "Gốc " + string.Join("/", ids.Select(id => copy.Dragon(id).Level)) : $"Giả định ≥{floor}";
            foreach (string tactic in PvePresenter.Tactics)
            {
                var (wins, expired) = Sample(copy, rules, stage, slots, tactic);
                report.Line($"| {label} | {tactic} | {wins} | {Trials - wins - expired} | {expired} |");
            }
        }
    }

    // Use identical seeds for each point on the earned and hypothetical curves.
    internal static (int wins, int expired) Sample(IslandState copy, P1Rules rules,
        PveStageDef stage, string[] slots, string tactic)
    {
        var ids = slots.Where(id => !string.IsNullOrEmpty(id)).ToArray();
        int wins = 0, expired = 0;
        for (uint i = 1; i <= Trials; i++)
        {
            var result = new BattleOutcome { StageId = stage.Id };
            result.Team.AddRange(ids);
            uint seed = unchecked(i * 2654435761u);
            if (!new DemoBattle(result, rules, seed).Run(copy, stage, slots, tactic))
                throw new InvalidOperationException("Đội PVE_012 không hợp lệ");
            if (result.Win) wins++;
            else if (result.Timeout) expired++;
        }
        return (wins, expired);
    }
}
