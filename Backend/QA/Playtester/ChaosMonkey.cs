using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.IslandServer;

namespace WingsToLight.QA.Playtester;

/// <summary>
/// Phá game: seeded abuse of the real server process. The books in <see cref="Island"/> are checked after
/// every reply; here we add what only this profile can prove: retries, kills and reopened saves.
/// </summary>
internal static class ChaosMonkey
{
    static P1Rules Rules => Island.Rules;

    public static void Run(Report r, string root, int seed, int commands)
    {
        r.Head($"Hồ sơ 3 · Phá game (seed {seed})");
        string directory = Path.Combine(root, "chaos");
        var random = new Random(seed);
        // Two quiet days on the virtual clock give the monkey something to break.
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 2 * 86400;
        using var me = new Island("Phá game", r, new ClockLink(directory, () => now));
        void Wait(long s) { now += s; me.Read(); }
        Moves.Tutorial(me, Wait);
        foreach (string type in new[] { "BLD_005", "BLD_006" }) Moves.Build(me, type);
        Wait(3600);
        Moves.Build(me, "BLD_007");
        Wait(86400);
        me.Do("UI_island_harvest_all");
        Moves.Claim(me);
        Wait(3600);

        ProcessLink link = null;
        me.Use(() => link = new ProcessLink(directory));
        var count = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int kills = 0, applied = 0, sent = 0;
        void Count(string what) { count[what] = count.GetValueOrDefault(what) + 1; sent++; }

        while (sent < commands)
        {
            int roll = random.Next(100);
            if (roll < 25) DoubleClick();
            else if (roll < 38) EmptyHarvest();
            else if (roll < 52) CancelBuild();
            else if (roll < 62) CutPower();
            else if (roll < 66) BrokenFrame();
            else if (roll < 78) Forged();
            else Garbage();
        }

        // Same command twice in a row, same ID: one effect, same receipt.
        void DoubleClick()
        {
            var q = Useful();
            var first = me.Send(q);
            string after = me.Fingerprint();
            for (int i = random.Next(1, 4); i > 0; i--)
            {
                var again = me.Send(q);
                Count("bấm đúp cùng mã");
                if (after != me.Fingerprint()) r.Break("Bấm đúp cùng mã đổi trạng thái lần hai", Island.Describe(q), Island.Describe(q) + " gửi hai lần cùng ID");
                if (again.Accepted != first.Accepted || again.ErrorCode != first.ErrorCode)
                    r.Break("Gửi lại cùng mã nhận biên nhận khác", $"{first.ErrorCode} → {again.ErrorCode}", Island.Describe(q));
            }
            Count("lệnh thường");
        }

        void EmptyHarvest()
        {
            var b = me.S.Buildings.Where(BuildingPresenter.IsProducer).OrderBy(_ => random.Next()).First();
            me.Do("UI_island_harvest_all");
            long total = me.S.Balances.Values.Sum(), since = me.Time;
            me.Do(BuildingPresenter.CollectEndpoint, b.Id);
            me.Do(BuildingPresenter.CollectEndpoint, b.Id);
            me.Do("UI_island_harvest_all");
            for (int i = 0; i < 4; i++) Count("thu hoạch khi rỗng");
            // Only what the mines really made in the elapsed seconds, plus one rounding unit each.
            var mines = me.S.Buildings.Where(BuildingPresenter.IsProducer).ToArray();
            long most = mines.Sum(m => m.RatePerHourMilli) * (me.Time - since) / 3_600_000 + mines.Length;
            long got = me.S.Balances.Values.Sum() - total;
            if (got > most) r.Break("Thu hoạch khi rỗng vẫn sinh tài nguyên", $"{b.Id}: +{got}, tối đa {most}", "Thu hoạch " + b.Id + " hai lần liền");
        }

        void CancelBuild()
        {
            var job = me.S.Jobs.Find(j => j.Kind is JobKind.Build or JobKind.Upgrade);
            if (job == null)
            {
                foreach (var b in me.S.Buildings.OrderBy(_ => random.Next()).ToArray())
                {
                    Count("bắt đầu xây");
                    if (me.Do(BuildingPresenter.UpgradeEndpoint, b.Id).Accepted) break;
                }
                job = me.S.Jobs.Find(j => j.Kind is JobKind.Build or JobKind.Upgrade);
                if (job == null) { Moves.Build(me, "BLD_008"); Count("bắt đầu xây"); return; }
            }
            string payload = $"job_id={job.Id}&preview_id=local";
            var cost = BuildingPresenter.JobCost(me.S, job, Rules.Buildings);
            var receipt = me.Do(BuildingPresenter.CancelEndpoint, null, payload);
            Count("hủy xây giữa chừng");
            if (receipt.Accepted)
                foreach (var (res, amount) in cost)
                    if (receipt.BalanceDelta.GetValueOrDefault(res) != amount / 2)
                        r.Break("Hoàn tiền hủy xây khác 50%", $"{res}: {receipt.BalanceDelta.GetValueOrDefault(res)} / {amount}", Island.Describe(me.Last));
            if (me.Do(BuildingPresenter.CancelEndpoint, null, payload).Accepted) r.Break("Hủy một việc hai lần", payload, Island.Describe(me.Last));
            Count("hủy lần hai");
        }

        // Kill -9 while a command is in flight. After reopening, the island is either before or after the
        // command, never in between, and sending the same command again settles it exactly once.
        void CutPower()
        {
            var q = Useful();
            long sequence = me.Now.Sequence;
            link.SendAndKill(q, random.Next(4) switch { 0 => 0, 1 => 3, 2 => 15, _ => 60 });
            Count("ngắt nguồn giữa lệnh");
            kills++;
            me.Drop();
            if (!Repo.SaveIsIntact(directory))
                throw new InvalidDataException("island.sav thiếu hoặc hỏng sau lần ngắt " + kills +
                    ", sequence " + sequence + ", seed " + seed);
            link = new ProcessLink(directory);
            var probe = link.Send(new IslandRequest());
            if (probe.Error != null) throw new InvalidOperationException("Không mở lại được island.sav: " + probe.Error);
            if (probe.Sequence != sequence && probe.Sequence != sequence + 1)
                r.Break("Số thứ tự lệnh nhảy sau khi mở lại", $"{sequence} → {probe.Sequence}", Island.Describe(q));
            bool committed = probe.Sequence == sequence + 1;
            if (committed) applied++;
            var replay = link.Send(q);
            string once = Wallet(replay.State);
            var twice = link.Send(q);
            if (replay.Receipt == null || replay.Receipt.ErrorCode == "REQUEST_CONFLICT")
                r.Break("Gửi lại sau mất kết nối bị xung đột", Island.Describe(q), Island.Describe(q));
            else
            {
                // Old wallet + one receipt = new wallet, whether or not the first copy reached the disk.
                foreach (string res in me.S.Balances.Keys)
                {
                    long expected = me.S.Balance(res) + (replay.Receipt.Accepted ? replay.Receipt.BalanceDelta.GetValueOrDefault(res) : 0);
                    if (replay.State.Balance(res) != expected && !FinishedBuild(me.S, replay))
                        r.Break("Cộng trùng hoặc mất tài nguyên sau khi ngắt nguồn", $"{res}: {replay.State.Balance(res)}, đúng ra {expected}", Island.Describe(q));
                }
            }
            if (once != Wallet(twice.State)) r.Break("Gửi lại lần ba vẫn đổi số dư", Island.Describe(q), Island.Describe(q));
            link.Dispose();
            Restart();
        }

        void BrokenFrame()
        {
            string before = me.Fingerprint();
            var q = Useful();
            link.SendHalf(q, random);
            Count("đứt giữa gói tin");
            me.Drop();
            if (random.Next(2) == 0) File.WriteAllBytes(Path.Combine(directory, "island.tmp"), new byte[random.Next(500)]);
            Restart();
            if (before.Split('|')[0] != me.Fingerprint().Split('|')[0]) r.Break("Gói tin đứt vẫn được thực hiện", Island.Describe(q), Island.Describe(q));
        }

        void Forged()
        {
            var q = Useful();
            switch (random.Next(5))
            {
                case 0: q.Sequence += random.Next(1, 50); break;
                case 1: q.Sequence = Math.Max(1, q.Sequence - random.Next(2, 50)); break;
                case 2: q.Uid = Guid.NewGuid().ToString("N"); break;
                case 3: q.Id = "not-a-guid"; break;
                default:
                    if (me.Last == null) return;
                    // The previous ID with other content.
                    q = new IslandRequest { Sequence = me.Now.Sequence, Id = me.Last.Id, Uid = me.S.Account.Uid, Endpoint = "UI_island_harvest_all", Payload = "x=" + random.Next() };
                    break;
            }
            string before = me.Fingerprint();
            var receipt = me.Send(q);
            Count("lệnh giả mạo");
            if (receipt.Accepted || receipt.ErrorCode != "REQUEST_CONFLICT" || before != me.Fingerprint())
                r.Break("Lệnh giả mạo không bị chặn", $"{receipt.Accepted} {receipt.ErrorCode}", Island.Describe(q) + $" seq={q.Sequence} id={q.Id}");
            if (random.Next(4) != 0) return;
            using var second = new ProcessLink(directory);
            Count("mở hai phiên cùng lúc");
            if (second.Send(new IslandRequest()).Error != "SAVE_UNAVAILABLE") r.Break("Hai tiến trình cùng mở một đảo", "", "Mở hai máy chủ trên cùng thư mục lưu");
        }

        void Garbage()
        {
            string[] endpoints = { BagPresenter.UseEndpoint, BreedPresenter.ConfirmEndpoint, CatalogPresenter.BuildEndpoint, CraftPresenter.ConfirmEndpoint,
                GearPresenter.EnhanceEndpoint, HatchPresenter.StartEndpoint, HatchPresenter.ClaimEndpoint, MailPresenter.ClaimAllEndpoint,
                PvePresenter.ResolveEndpoint, QuestCatalog.ClaimEndpoint, SkillsPresenter.EquipEndpoint, DragonPresenter.RosterMoveEndpoint, "UI_dragon_profile_feed" };
            string[] keys = { "item_id", "quantity", "target_id", "preview_id", "job_id", "dragon_id", "egg_id", "gear_id", "target_level", "stage_id", "lineup", "type", "x", "y", "rot" };
            string[] values = { "", "-1", "0", "2147483648", "9223372036854775807", "ITM_001", "B_HQ", "PVE_001", ",,,,", "<b>", "BLD_004", me.S.Dragons[0].Id };
            string payload = string.Join("&", Enumerable.Range(0, random.Next(6)).Select(_ => keys[random.Next(keys.Length)] + "=" + values[random.Next(values.Length)]));
            me.Do(endpoints[random.Next(endpoints.Length)], random.Next(3) == 0 ? null : values[random.Next(values.Length)], payload);
            Count("dữ liệu rác");
        }

        IslandRequest Useful()
        {
            var s = me.S;
            var options = new List<IslandRequest> { me.Next("UI_island_harvest_all"), me.Next("UI_island_feed_all"), me.Next(BuildingPresenter.CollectEndpoint, TutorialPresenter.FarmId) };
            foreach (var b in s.Buildings) options.Add(me.Next(BuildingPresenter.UpgradeEndpoint, b.Id));
            foreach (var j in s.Jobs.Where(j => j.Kind is JobKind.Build or JobKind.Upgrade)) options.Add(me.Next(BuildingPresenter.CancelEndpoint, null, $"job_id={j.Id}&preview_id=local"));
            foreach (var j in s.Jobs.Where(j => j.Kind is JobKind.Build or JobKind.Upgrade))
                for (int crew = 0; crew < 3; crew++) options.Add(me.Next(Workforce.CrewEndpoint, j.TargetId, "count=" + crew));
            string cell = $"x={random.Next(16, 48)}&y={random.Next(16, 48)}";
            if (s.Dragons.Count > 0) options.Add(me.Next(Genome.StudyEndpoint, s.Dragons[random.Next(s.Dragons.Count)].Id, "gene=horn"));
            options.Add(me.Next(Decorations.PlaceEndpoint, Decorations.All[random.Next(Decorations.All.Length)].Id, cell));
            foreach (string id in s.Decor.Items.Keys.Take(2))
            {
                options.Add(me.Next(Decorations.MoveEndpoint, id, cell));
                options.Add(me.Next(Decorations.StoreEndpoint, id));
            }
            foreach (var tab in QuestPresenter.Tabs)
                foreach (var quest in QuestPresenter.ClaimableIn(s, tab, Rules.Quests)) options.Add(me.Next(QuestCatalog.ClaimEndpoint, quest.Id, $"quest_id={quest.Id}&period_id={QuestPresenter.PeriodId(quest, s.Quests)}"));
            var start = HatchPresenter.Screen(s, null, "newest", me.Time, Lang.Vi, Rules).Start;
            if (start.Enabled) options.Add(me.Next(start.Endpoint, start.TargetId, start.Payload));
            var fighters = s.Dragons.Where(d => PvePresenter.Ineligible(d, me.Time) == null).Select(d => d.Id).Concat(new string[5]).Take(5).ToArray();
            string stage = PvePresenter.NextStage(s, Rules.Pve).Id;
            options.Add(me.Next(PvePresenter.ResolveEndpoint, stage, PvePresenter.Payload(stage, fighters, "nearest", Rules)));
            return options[random.Next(options.Count)];
        }

        void Restart()
        {
            // The killed process may have settled the command, so the old snapshot is no baseline any more.
            me.Rebase(() => link = new ProcessLink(directory));
        }

        r.Line("- Lệnh phá: " + sent + " (" + string.Join(", ", count.Select(c => $"{c.Key} {c.Value}")) + ")");
        r.Line($"- Ngắt nguồn {kills} lần, {applied} lần lệnh đã kịp ghi đĩa trước khi chết. Từ chối: " + string.Join(", ", me.Errors.Select(e => $"{e.Key}×{e.Value}")));
        me.Drop();
        r.Check(Repo.SaveIsIntact(directory), "island.sav nguyên vẹn sau toàn bộ đợt phá");
        Restart();
        r.Check(me.S.Account.TutorialDone && me.S.Dragons.Count > 0, "Mở lại lần cuối vẫn đúng người chơi, đủ rồng");
        r.Check(sent >= 200, $"Đủ {sent} lệnh phá, máy chủ không sập ngoài các lần bot chủ động tắt");
        SelfChosenLuck(r, Path.Combine(root, "luck"));
    }

    static string Wallet(IslandState s) => string.Join(",", s.Balances.OrderBy(b => b.Key, StringComparer.Ordinal)) + string.Join(",", s.Inventory.OrderBy(b => b.Key, StringComparer.Ordinal));

    static bool FinishedBuild(IslandState before, IslandReply after) =>
        after.State.Account.TutorialFlags.Count(f => !before.Account.TutorialFlags.Contains(f)) > after.Receipt.JourneyEvents.Count;

    /// <summary>
    /// The enhancement roll is a hash of the request ID, and the client chooses that ID. A modified client can
    /// therefore pick only lucky IDs. Disposable fixture: gear and money are placed in the island directly.
    /// </summary>
    static void SelfChosenLuck(Report r, string directory)
    {
        const int items = 20, target = 10;
        long now = 1800000000;
        using var session = new IslandSession(directory, () => now, expeditions: false, survival: false);
        var reply = session.Handle(new IslandRequest());
        var s = reply.State;
        s.Account.TutorialDone = true;
        s.Balances["gold"] = 10_000_000;
        s.Inventory[GearCatalog.StoneItem] = 10_000;
        for (int i = 0; i < items; i++) s.Gear.Add(new GearState { Id = "G" + i, DefId = "GEA_001", Enhance = target - 1 });
        int chance = GearCatalog.Chance(target, 0), won = 0;
        for (int i = 0; i < items; i++)
        {
            string id;
            do id = Guid.NewGuid().ToString("N"); while (Hash(id) % 100 >= chance);
            reply = session.Handle(new IslandRequest
            {
                Sequence = reply.Sequence + 1, Id = id, Uid = s.Account.Uid, Endpoint = GearPresenter.EnhanceEndpoint,
                Payload = $"gear_id=G{i}&target_level={target}&preview_id=local"
            });
            if (reply.Receipt.Accepted && reply.Receipt.GearEnhanceOk) won++;
        }
        r.Line($"- Tự chọn mã lệnh khi cường hóa +{target}: thành công {won}/{items}, tỉ lệ công bố {chance}%.");
        if (won == items)
            r.Note(Severity.Medium, "Client tự chọn được kết quả cường hóa trang bị",
                $"Chọn trước mã lệnh có hash đẹp thì +{target} thành công {won}/{items} dù tỉ lệ công bố {chance}%. FakeServer.GearAction lấy hash của RequestId do client gửi. DemoBattle cũng lấy seed trận từ RequestId.",
                $"Sửa client: sinh GUID tới khi FNV-1a(id) % 100 < {chance}, rồi gửi {GearPresenter.EnhanceEndpoint}. Lai trứng đã dùng RandomNumberGenerator của máy chủ nên không bị.");
    }

    static uint Hash(string id)
    {
        uint seed = 2166136261;
        foreach (char c in id) seed = unchecked((seed ^ c) * 16777619);
        return seed;
    }
}
