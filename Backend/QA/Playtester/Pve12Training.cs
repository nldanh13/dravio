using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.QA.Playtester;

// Fork the actual day-30 save. All XP, repeat quotas and first wins go through
// the server. Do not carry any hypothetical levels over from Pve12Probe.
internal static class Pve12Training
{
    const string Target = "PVE_012";
    const string Tactic = "lowest_hp";
    const int Days = 45;

    public static void Run(Report report, string source, string fork, long now)
    {
        report.Head("PVE_012 · luyện đội sau ngày 30 bằng lượt đánh lại");
        Directory.CreateDirectory(fork);
        string original = Path.Combine(source, "island.sav");
        var before = File.ReadAllBytes(original);
        File.WriteAllBytes(Path.Combine(fork, "island.sav"), before);
        using var me = new Island("Luyện đội", report, new ClockLink(fork, () => now));
        var rules = Island.Rules;
        var stage = rules.Pve.Stages.Single(s => s.Id == Target);
        if (me.S.Pve.FirstWins.Contains(Target) || PvePresenter.LockReason(me.S, stage, Lang.Vi) != null)
        {
            report.Line("Bỏ qua vì hồ sơ đã thắng hoặc chưa mở PVE_012.");
            return;
        }
        var farms = rules.Pve.Stages.Where(s => me.S.Pve.FirstWins.Contains(s.Id) && s.RepeatXp > 0)
            .OrderByDescending(s => s.RepeatXp).ToArray();
        var enemy = PvePresenter.MainEnemy(stage, rules.Pve);
        string[] team = null;
        int wins = 0, attempts = 0, boss = 0, xp = 0;
        var counts = new SortedDictionary<string, int>();
        string Levels() => string.Join("/", team.Select(id => me.S.Dragon(id).Level));
        string Sample()
        {
            var copy = IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(me.S, false));
            var result = Pve12Probe.Sample(copy, rules, stage, team, Tactic);
            return $"{result.wins}/{Pve12Probe.Trials}";
        }
        BattleOutcome Fight(string id)
        {
            var receipt = me.Do(PvePresenter.ResolveEndpoint, id, PvePresenter.Payload(id, team, Tactic, rules));
            if (!receipt.Accepted || receipt.Battle == null)
                throw new InvalidOperationException($"Luyện đội {id}: {receipt.ErrorCode}");
            return receipt.Battle;
        }

        report.Line("Giữ cố định 5 rồng, đánh mục tiêu ít máu nhất. Nếu thua màn luyện, lùi một màn. Mỗi ngày thử boss một lần.");
        report.Line("Đo trước và sau lượt luyện bằng cùng bộ seed trên bản sao, không tính thưởng hoặc chọn lại kết quả máy chủ.");
        for (int day = 1; day <= Days; day++)
        {
            now += 86400;
            me.Read();
            me.Do("UI_island_harvest_all");
            if (team == null)
            {
                var available = me.S.Dragons.Where(d => PvePresenter.Ineligible(d, now) == null)
                    .OrderByDescending(d => d.Level * (100 + PvePresenter.Match(d, enemy, rules.Pve) * 10))
                    .Take(PveCatalog.TeamMax).Select(d => d.Id).ToArray();
                if (available.Length != PveCatalog.TeamMax) continue;
                team = available;
                report.Line($"- Bắt đầu ngày +{day}, cấp {Levels()}, hạn mức {PveCatalog.RepeatCapPerDay} lượt thưởng/ngày.");
            }
            foreach (var id in team)
            {
                var d = me.S.Dragon(id);
                if (d.Satiety <= 80 && me.S.Balance("food") >= DragonPresenter.FoodToFull(d, rules))
                    me.Do("UI_dragon_profile_feed", id, DemoGrowth.IsTracked(d) ? DragonPresenter.GrowthFeedQuote(d, rules) : null);
            }
            if (team.Any(id => PvePresenter.Ineligible(me.S.Dragon(id), now) != null)) continue;
            string baseline = Sample();
            int index = 0;
            while (index < farms.Length && me.S.Pve.RepeatLeft(now) > 0)
            {
                var farm = farms[index];
                int left = me.S.Pve.RepeatLeft(now);
                var result = Fight(farm.Id);
                attempts++;
                if (!result.Win) { index++; continue; }
                if (result.FirstWin || result.Xp != farm.RepeatXp || me.S.Pve.RepeatLeft(now) != left - 1)
                    throw new InvalidOperationException("Sai XP hoặc hạn mức đánh lại " + farm.Id);
                xp += result.Progress.Values.Sum(p => p.xp);
                counts[farm.Id] = counts.GetValueOrDefault(farm.Id) + 1;
                wins++;
            }
            string levels = Levels();
            string trained = Sample();
            var trial = Fight(Target);
            boss++;
            report.Line($"- Ngày +{day}, mẫu thắng {baseline} → {trained}, cấp trước trận {levels}, đã luyện thắng {wins}/{attempts}, tổng XP luyện cả đội {xp}, PVE_012 {(trial.Win ? "thắng" : "thua")}.");
            if (trial.Win) break;
        }
        bool won = me.S.Pve.FirstWins.Contains(Target);
        report.Line($"- {(won ? "Đã vượt" : "Chưa vượt sau " + Days + " ngày")} PVE_012, {boss} lần thử. Lượt thưởng theo màn " +
            string.Join(", ", counts.Select(p => $"{p.Key} × {p.Value}")));
        me.Use(() => new ClockLink(fork, () => now));
        report.Check(me.S.Pve.FirstWins.Contains(Target) == won && before.SequenceEqual(File.ReadAllBytes(original)),
            "Mở lại giữ kết quả luyện, hồ sơ 30 ngày gốc không đổi");
    }
}
