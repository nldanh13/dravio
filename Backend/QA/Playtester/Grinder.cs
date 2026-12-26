using System.Text;
using System.Text.Json;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.QA.Playtester;

/// <summary>
/// Cày đều: 3 sessions of 10 minutes a day for 30 virtual days. The first session of each day starts at
/// 23:55 UTC and crosses midnight. The save is closed and reopened between sessions. No grants, no edits.
/// </summary>
internal static class Grinder
{
    const int Days = 30, SessionSeconds = 600, Tick = 30;
    // Food the bot keeps for breeding and research; the rest above it raises the main team.
    const long Pantry = 5000;
    static P1Rules Rules => Island.Rules;

    sealed class StageLog { public int Tries; public long First, Won; public int HqAtWin; public string Team; }

    public static void Run(Report r, string root, string output)
    {
        r.Head("Hồ sơ 2 · Cày đều 30 ngày");
        string directory = Path.Combine(root, "grinder");
        // Monday 2027-01-18 23:55 UTC: every first session crosses a day, and day 7 crosses a week.
        long start = 1800316500, now = start;
        var me = new Island("Cày đều", r, new ClockLink(directory, () => now));
        void Wait(long s) { now += s; me.Read(); }
        try
        {
            Moves.Tutorial(me, Wait);
            var blocked = new SortedDictionary<string, double>(StringComparer.Ordinal);
            var probe = new Pve12Probe();
            var stages = Rules.Pve.Stages.ToDictionary(s => s.Id, _ => new StageLog());
            var dailyDone = Rules.Quests.Daily.ToDictionary(q => q.Id, _ => 0);
            var csv = new StringBuilder("day,hq,active,preserved,eggs,gold,food,wood,stone,crystal,pve_won,hq_blocker\n");
            var hqAt = new SortedDictionary<int, double> { [1] = 0 };
            string blocker = null, longest = null;
            double run = 0, longestRun = 0;
            int midnights = 0, bred = 0, hatched = 1, battles = 0, wins = 0, claims = 0, crafted = 0, replays = 0;
            long nourished = 0;
            int cleared = 0, regrown = 0, paved = 0, joined = 0, decorated = 0;

            r.Line("| Ngày | Nhà chính | Rồng (đảo + bảo tồn) | Trứng | Vàng | Thức ăn | Gỗ | Đá | Tinh thể | PvE | Chặn nâng nhà chính |");
            r.Line("|---|---|---|---|---|---|---|---|---|---|---|");
            long previous = start;
            for (int day = 0; day < Days; day++)
            {
                foreach (int offset in new[] { 0, 7 * 3600, 14 * 3600 })
                {
                    long at = Math.Max(now, start + day * 86400L + offset);
                    now = at;
                    me.Use(() => new ClockLink(directory, () => now)); // close, reload the save, catch up offline
                    double hours = (at - previous) / 3600.0;
                    previous = at;
                    if (blocker != null)
                    {
                        blocked[blocker] = blocked.GetValueOrDefault(blocker) + hours;
                        run += hours;
                        if (run > longestRun) { longestRun = run; longest = blocker; }
                    }
                    long dayBefore = me.S.Quests.DayId;
                    var lifetime = new Dictionary<string, long>(me.S.Quests.Lifetime);
                    bool crossed = false;
                    for (int t = 0; t <= SessionSeconds; t += Tick)
                    {
                        if (t > 0) Wait(Tick);
                        if (me.S.Quests.DayId != dayBefore && !crossed)
                        {
                            crossed = true;
                            midnights++;
                            Midnight(r, me, dayBefore, lifetime);
                        }
                        lifetime = new Dictionary<string, long>(me.S.Quests.Lifetime);
                        Play();
                        hqAt.TryAdd(me.S.Account.HqLevel, (now - start) / 86400.0);
                    }
                    string next = Blocker(me);
                    if (next != blocker) run = 0;
                    blocker = next;
                    foreach (var q in Rules.Quests.Daily)
                        if (offset == 14 * 3600 && QuestPresenter.Progress(me.S, q, Rules.Quests) > 0) dailyDone[q.Id]++;
                }
                var s = me.S;
                csv.AppendLine(string.Join(",", day + 1, s.Account.HqLevel, s.Dragons.Count, s.PreservedCount, s.StoredEggs,
                    s.Balance("gold"), s.Balance("food"), s.Balance("wood"), s.Balance("stone"), s.Balance("crystal"), s.Pve.FirstWins.Count, blocker));
                if (day is 0 or 1 or 2 || (day + 1) % 5 == 0)
                    r.Line($"| {day + 1} | {s.Account.HqLevel} | {s.Dragons.Count} + {s.PreservedCount} | {s.StoredEggs} | {s.Balance("gold")} | {s.Balance("food")} | {s.Balance("wood")} | {s.Balance("stone")} | {s.Balance("crystal")} | {s.Pve.FirstWins.Count}/20 | {blocker ?? "không"} |");
            }

            void Play()
            {
                var s = me.S;
                if (s.Buildings.Any(b => BuildingPresenter.IsProducer(b) && BuildingPresenter.BufferNow(b, now) >= Math.Min(b.BufferCap, 20)))
                    me.Do("UI_island_harvest_all");
                if (me.S.Dragons.Count > 0 && !me.S.Quests.Daily.ContainsKey(DragonPresenter.VisitEndpoint))
                    me.Do(DragonPresenter.VisitEndpoint, me.S.Dragons[0].Id);
                var idle = me.S.Wild.Items.FirstOrDefault(o => o.Value.ClearAt == 0).Key;
                if (idle != null && me.S.Balance("gold") >= 5000 && me.Do(JourneyPresenter.Tree, idle).Accepted)
                {
                    cleared++;
                    // Thirteen stand there at first; higher numbers have grown back.
                    if (int.Parse(idle[2..]) > 13) regrown++;
                }
                if (paved <= (now - start) / 86400 && me.S.Wild.NextSpawnAt != 0 && me.S.Balance("gold") >= 5000 &&
                    CatalogPresenter.NearestFree(me.S, BuildingCatalog.P1, 1, 30, 30, out int rx, out int ry))
                {
                    // One new cell a day, lifted and laid again: the books show it is paid once.
                    foreach (string road in new[] { Roads.PlaceEndpoint, Roads.RemoveEndpoint, Roads.PlaceEndpoint })
                        if (!me.Do(road, null, $"{rx},{ry}").Accepted) r.Break("Lát, gỡ rồi lát lại một ô đường bị từ chối", road, Island.Describe(me.Last));
                    paved++;
                }
                var decor = Decorations.All[decorated % Decorations.All.Length];
                if (decorated <= (now - start) / 86400 && me.S.Wild.NextSpawnAt != 0 && me.S.Account.HqLevel >= decor.Hq && me.S.Balance("gold") >= 5000 &&
                    CatalogPresenter.NearestFree(me.S, BuildingCatalog.P1, decor.Size, 40, 24, out int dx, out int dy) &&
                    me.Do(Decorations.PlaceEndpoint, decor.Id, $"x={dx}&y={dy}").Accepted)
                {
                    // Put away and placed again: the books show it is paid once.
                    string piece = me.S.Decor.Items.Keys.MaxBy(id => int.Parse(id[2..]));
                    if (!me.Do(Decorations.StoreEndpoint, piece).Accepted || !me.Do(Decorations.PlaceEndpoint, decor.Id, $"x={dx}&y={dy}").Accepted)
                        r.Break("Cất rồi đặt lại một món trang trí bị từ chối", decor.Id, Island.Describe(me.Last));
                    decorated++;
                }
                if (JourneyPresenter.Current(me.S)?.Number == 2 && me.S.Balance("gold") >= 50 &&
                    JourneyPresenter.StarterAction(me.S) is string action) me.Do(action);
                claims += Moves.Claim(me);
                foreach (var m in me.S.Mail.Where(m => MailPresenter.SafeToClaim(m, now)).ToArray()) me.Do(MailPresenter.ClaimEndpoint, m.Id);
                foreach (var d in me.S.Dragons.Where(d => d.Satiety <= 80).ToArray())
                    if (me.S.Balance("food") >= DragonPresenter.FoodToFull(d, Rules))
                        me.Do("UI_dragon_profile_feed", d.Id, DemoGrowth.IsTracked(d) ? DragonPresenter.GrowthFeedQuote(d, Rules) : null);
                foreach (var d in me.S.Dragons.Where(d => DemoGrowth.CatalystCut(d) > 0).ToArray())
                    if (me.S.Inventory.GetValueOrDefault("ITM_087") > 0 && !me.Do("UI_bag_use", "ITM_087", "item_id=ITM_087&quantity=1&target_id=" + d.Id).Accepted)
                        r.Break("Xúc tác tăng trưởng bị từ chối", d.Id, Island.Describe(me.Last));
                Hatch();
                Construct(me);
                if (me.S.Land.EndAt == 0 && me.S.Land.Next is { } land && me.S.Account.HqLevel >= land.Hq && BuildingPresenter.FreeBuilders(me.S) > 0 &&
                    land.Cost.All(c => me.S.Balance(c.res) >= c.amount)) me.Do(Land.Endpoint);
                // Nobody idles: a builder with nothing to start joins the longest step.
                var longestJob = me.S.Jobs.Where(j => j.Kind is JobKind.Build or JobKind.Upgrade).OrderByDescending(j => j.EndAt).FirstOrDefault();
                if (longestJob != null && BuildingPresenter.FreeBuilders(me.S) > 0 && me.S.Work.CrewOn(me.S, longestJob.TargetId) < 5 &&
                    me.Do(Workforce.CrewEndpoint, longestJob.TargetId, "count=" + (me.S.Work.CrewOn(me.S, longestJob.TargetId) + 1)).Accepted) joined++;
                Breed();
                Train(me, ref crafted);
                if (now - previous == SessionSeconds / 2) { Nourish(); Replay(); }
                Fight();
            }

            string[] Squad(PveStageDef stage)
            {
                var enemy = PvePresenter.MainEnemy(stage, Rules.Pve);
                return me.S.Dragons.Where(d => PvePresenter.Ineligible(d, now) == null)
                    .OrderByDescending(d => d.Level * (100 + PvePresenter.Match(d, enemy, Rules.Pve) * 10)).Take(PveCatalog.TeamMax).Select(d => d.Id).ToArray();
            }

            // Spare food becomes experience for the five strongest dragons, the lowest of them first.
            void Nourish()
            {
                var team = me.S.Dragons.Where(d => PvePresenter.Ineligible(d, now) == null && !d.Evolving)
                    .OrderByDescending(d => d.Level).ThenBy(d => d.Id, StringComparer.Ordinal).Take(PveCatalog.TeamMax).Select(d => d.Id).ToHashSet();
                while (me.S.Balance("food") > Pantry && me.S.Dragons.Where(d => team.Contains(d.Id) && d.NextXp != null).MinBy(d => d.Level) is { } d)
                {
                    long food = Math.Min(me.S.Balance("food") - Pantry, d.NextXp.Value - d.Exp);
                    var (level, exp) = (d.Level, d.Exp);
                    if (!me.Do("UI_dragon_profile_feed", d.Id, DragonPresenter.NourishKey + food).Accepted) return;
                    var after = me.S.Dragon(d.Id);
                    if (after.Level == level ? after.Exp != exp + food : after.Level != level + 1 || after.Exp != 0)
                        r.Break("Bồi dưỡng cộng sai EXP", $"{food} thức ăn, cấp {level} EXP {exp} thành cấp {after.Level} EXP {after.Exp}", Island.Describe(me.Last));
                    nourished += food;
                }
            }

            // The paid replays of the day, on the highest stage the team can still win.
            void Replay()
            {
                foreach (var farm in Rules.Pve.Stages.Where(x => me.S.Pve.FirstWins.Contains(x.Id)).Reverse().ToArray())
                    while (me.S.Pve.RepeatLeft(now) > 0)
                    {
                        var team = Squad(farm);
                        if (team.Length == 0) return;
                        Array.Resize(ref team, PveCatalog.TeamMax);
                        var receipt = me.Do(PvePresenter.ResolveEndpoint, farm.Id, PvePresenter.Payload(farm.Id, team, "lowest_hp", Rules));
                        if (!receipt.Accepted) return;
                        battles++;
                        if (!receipt.Battle.Win) break;
                        wins++;
                        replays++;
                    }
            }

            void Hatch()
            {
                var screen = HatchPresenter.Screen(me.S, null, "rarity", now, Lang.Vi, Rules);
                foreach (var slot in screen.Slots.Where(x => x.Claim?.Enabled == true))
                    if (me.Do(slot.Claim).Accepted) hatched++;
                screen = HatchPresenter.Screen(me.S, null, "rarity", now, Lang.Vi, Rules);
                if (screen.Start.Enabled) me.Do(screen.Start);
            }

            void Breed()
            {
                if (me.S.StoredEggs > 1 || HatchPresenter.OwnedFull(me.S, Rules)) return;
                foreach (var a in me.S.Dragons)
                    foreach (var b in me.S.Dragons)
                    {
                        if (string.CompareOrdinal(a.Id, b.Id) >= 0 || BreedPresenter.PairError(me.S, a, b, now, Rules) != null) continue;
                        var action = BreedPresenter.Screen(me.S, a.Id, b.Id, now, Lang.Vi, Rules).Start;
                        if (!action.Enabled) continue;
                        if (me.Do(action).Accepted) bred++;
                        return;
                    }
            }

            void Fight()
            {
                var stage = PvePresenter.NextStage(me.S, Rules.Pve);
                var log = stages[stage.Id];
                bool replay = me.S.Pve.FirstWins.Contains(stage.Id);
                // A patient player tries a new stage a few times per session, not forever.
                if (replay ? me.S.Pve.RepeatLeft(now) == 0 : (now - previous) / Tick % 5 != 0) return;
                var team = Squad(stage).ToList();
                if (team.Count == 0) return;
                while (team.Count < 5) team.Add(null);
                if (!replay && stage.Id == "PVE_012") probe.Observe(me.S, team);
                var receipt = me.Do(PvePresenter.ResolveEndpoint, stage.Id,
                    PvePresenter.Payload(stage.Id, team.ToArray(), PvePresenter.Tactics[log.Tries % 4], Rules));
                if (!receipt.Accepted) return;
                battles++;
                if (receipt.Battle.Win) wins++;
                if (replay) return;
                log.Tries++;
                if (log.First == 0) log.First = now;
                log.Team = string.Join("/", team.Where(id => id != null).Select(id => me.S.Dragon(id).Level));
                if (receipt.Battle.Win) { log.Won = now; log.HqAtWin = me.S.Account.HqLevel; }
            }

            Summary();
            probe.ReportResults(r, Rules);
            me.Drop();
            Pve12Training.Run(r, directory, Path.Combine(root, "training"), now);

            void Summary()
            {
                var s = me.S;
                r.Line();
                r.Line($"- Sau {Days} ngày, {Days * 3} phiên: nhà chính cấp {s.Account.HqLevel}, sở hữu {s.OwnedCount} rồng, cấp cao nhất {s.Dragons.Max(d => d.Level)}.");
                r.Line("- Ngày lên nhà chính: " + string.Join(", ", hqAt.Select(h => $"HQ{h.Key} ngày {h.Value:0.0}")));
                r.Line($"- Nở {hatched}, lai {bred}, trận {battles} (thắng {wins}), nhận nhiệm vụ {claims}, chế tạo {crafted}.");
                r.Line($"- Đánh lại màn đã thắng {replays} lượt có thưởng, bồi dưỡng đội chính {nourished} thức ăn.");
                r.Line("- Kho vật phẩm: " + string.Join(", ", s.Inventory.Where(i => i.Value > 0).OrderBy(i => i.Key, StringComparer.Ordinal).Select(i => $"{i.Key}×{i.Value}")));
                r.Line($"- Nút thắt nâng nhà chính, cộng dồn theo giờ: " + string.Join(", ", blocked.OrderByDescending(b => b.Value).Select(b => $"{b.Key} {b.Value:0}h")));
                r.Line($"- Đợt chặn liên tục dài nhất: {longest ?? "không có"} ({longestRun:0} giờ).");
                r.Line($"- Lệnh: {me.Sent} (từ chối {me.Rejected}: {string.Join(", ", me.Errors.Select(e => $"{e.Key}×{e.Value}"))}).");
                r.Line();
                r.Line("| Màn | Lần thử | Từ lần đầu tới khi thắng | Cấp đội ở trận cuối | Trạng thái |");
                r.Line("|---|---|---|---|---|");
                foreach (var st in Rules.Pve.Stages)
                {
                    var log = stages[st.Id];
                    string state = log.Won > 0 ? $"thắng khi HQ{log.HqAtWin}" : log.Tries > 0 ? "KẸT: đánh chưa qua" :
                        s.Account.HqLevel < st.UnlockHq ? $"khóa, cần HQ{st.UnlockHq}" : "khóa, cần màn trước";
                    r.Line($"| {st.Id} | {log.Tries} | {(log.Won > 0 ? $"{(log.Won - log.First) / 3600.0:0.0} giờ" : "–")} | {log.Team ?? "–"} | {state} |");
                }
                r.Line();
                r.Check(midnights >= Days, $"Qua {midnights} mốc 00:00 UTC, việc ngày đặt lại đúng");
                r.Check(Repo.SaveIsIntact(directory), "Tệp lưu nguyên vẹn sau 90 lần đóng mở");
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "grinder.csv"), csv.ToString());
                Walls(r, stages);
                r.Check(cleared >= 13 && regrown > 0, $"Dọn {cleared} chướng ngại, trong đó {regrown} cái mọc lại sau");
                r.Check(paved > 0 && me.S.Roads.Tiles.Count == paved + 5, $"Lát {paved} ô đường, cộng 5 ô của Hành trình đầu tiên");
                r.Check(decorated > 0 && me.S.Decor.Items.Count == decorated, $"Đặt {decorated} món trang trí");
                r.Check(nourished > 0, $"Bồi dưỡng {nourished} thức ăn, EXP cộng đúng từng lượt");
                r.Check(joined > 0, $"Thợ rảnh vào giúp việc đang xây {joined} lần");
                r.Line($"- Đảo rộng {me.S.Land.Grid} × {me.S.Land.Grid} ô sau {Days} ngày.");
                Gaps(r, me, dailyDone);
            }
        }
        finally { me.Dispose(); }
    }

    /// <summary>Yesterday's daily task is no longer claimable and lifetime counters survive the day change.</summary>
    static void Midnight(Report r, Island me, long oldDay, Dictionary<string, long> before)
    {
        var q = Rules.Quests.Daily[0];
        // A build may finish in the same tick as midnight, so the new day may hold that much and no more.
        var carried = me.S.Quests.Daily.Where(e => e.Value > me.S.Quests.Lifetime.GetValueOrDefault(e.Key) - before.GetValueOrDefault(e.Key)).ToArray();
        if (carried.Length != 0) r.Break("Bộ đếm ngày không về 0 sau 00:00 UTC", string.Join(",", carried), "Chơi qua 00:00 UTC");
        if (me.Do(QuestCatalog.ClaimEndpoint, q.Id, $"quest_id={q.Id}&period_id=d{oldDay}").Accepted)
            r.Break("Nhận được việc của ngày hôm trước", q.Id, Island.Describe(me.Last));
    }

    static string Blocker(Island me)
    {
        var s = me.S;
        var hq = s.Building("B_HQ");
        if (s.BuildJobOn("B_HQ") != null) return "đang nâng (thời gian)";
        var next = BuildingPresenter.NextLevel(hq, Rules.Buildings);
        if (next == null) return "hết cấp trong bảng máy chủ";
        var missing = next.CostEachStep.Where(c => s.Balance(c.res) < c.amount)
            .OrderBy(c => (double)s.Balance(c.res) / c.amount).ToArray();
        return missing.Length > 0 ? "thiếu " + missing[0].res : BuildingPresenter.FreeBuilders(s) == 0 ? "hết thợ" : null;
    }

    static void Construct(Island me)
    {
        var cat = Rules.Buildings;
        for (int guard = 0; guard < 8 && BuildingPresenter.FreeBuilders(me.S) > 0; guard++)
        {
            var s = me.S;
            if (BuildingPresenter.UpgradeBlock(s, s.Building("B_HQ"), cat, Lang.Vi) == null) { me.Do(BuildingPresenter.UpgradeEndpoint, "B_HQ"); continue; }
            var next = BuildingPresenter.NextLevel(s.Building("B_HQ"), cat);
            var saving = next == null || s.BuildJobOn("B_HQ") != null ? new HashSet<string>()
                : next.CostEachStep.Where(c => s.Balance(c.res) < c.amount).Select(c => c.res).ToHashSet();
            // Do not spend what the Main Hall is waiting for, except on a mine of that very resource.
            bool Affordable(IEnumerable<(string res, long amount)> cost, string produces) =>
                cost.All(c => s.Balance(c.res) >= c.amount && (!saving.Contains(c.res) || saving.Contains(produces ?? "")));
            var fresh = cat.All.FirstOrDefault(d => CatalogPresenter.BuildBlock(s, d, Lang.Vi) == null && Affordable(CatalogPresenter.NextCost(s, d), d.Produces));
            if (fresh != null && Moves.Build(me, fresh.TypeId)?.Accepted == true) continue;
            var up = s.Buildings.Where(b => b.TypeId != BuildingCatalog.Hq && BuildingPresenter.UpgradeBlock(s, b, cat, Lang.Vi) == null &&
                    Affordable(BuildingPresenter.NextLevel(b, cat).CostEachStep, cat.Get(b.TypeId).Produces))
                .OrderBy(b => cat.Get(b.TypeId).Produces == null).ThenBy(b => b.Level).FirstOrDefault();
            if (up == null || !me.Do(BuildingPresenter.UpgradeEndpoint, up.Id).Accepted) break;
        }
        var job = me.S.BuildJobOn("B_HQ");
        if (job == null) return;
        foreach (string item in new[] { "ITM_005", "ITM_004", "ITM_003", "ITM_002" })
        {
            if (me.S.Inventory.GetValueOrDefault(item) == 0) continue;
            var use = BagPresenter.Use(me.S, item, 1, job.Id, me.Time, Lang.Vi, Rules);
            if (use.WasteText == null && use.Use.Enabled) me.Do(use.Use);
        }
    }

    static void Train(Island me, ref int crafted)
    {
        foreach (var d in me.S.Dragons.OrderByDescending(d => d.Level).Take(5).ToArray())
        {
            var screen = SkillsPresenter.Screen(me.S, d.Id, null, Lang.Vi, Rules, me.Time);
            var learn = screen.LearnOptions.FirstOrDefault(o => o.Learn?.Enabled == true);
            if (learn != null) me.Do(learn.Learn);
            foreach (var skill in me.S.Dragon(d.Id).Skills.ToArray())
            {
                screen = SkillsPresenter.Screen(me.S, d.Id, skill.Id, Lang.Vi, Rules, me.Time);
                int free = me.S.Dragon(d.Id).Skills.Count(k => k.Slot > 0);
                if (skill.Slot == 0 && free < SkillCatalog.SlotsAt(d.Level) && screen.Equip?.Enabled == true) me.Do(screen.Equip);
                else if (skill.Slot > 0 && screen.Upgrade?.Enabled == true) me.Do(screen.Upgrade);
            }
        }
        foreach (var recipe in Rules.Craft.All.Where(x => x.OutGear != null))
        {
            if (me.S.Account.HqLevel < recipe.RequiredHq || CraftPresenter.Craftable(me.S, recipe) < 1 || me.S.Gear.Count(g => g.DefId == recipe.OutGear) >= 2) continue;
            if (me.Do(CraftPresenter.ConfirmEndpoint, null, $"recipe_id={recipe.Id}&quantity=1&preview_id=local").Accepted) crafted++;
        }
        foreach (var g in me.S.Gear.Where(g => g.DragonId == null).ToArray())
        {
            var def = Rules.Gear.Get(g.DefId);
            var wearer = me.S.Dragons.OrderByDescending(d => d.Level).FirstOrDefault(d =>
                GearPresenter.EquipBlock(d, def, Lang.Vi) == null && GearPresenter.Worn(me.S, d.Id, def.Slot, Rules.Gear) == null);
            if (wearer != null) me.Do(GearPresenter.EquipEndpoint, null, $"dragon_id={wearer.Id}&slot={def.Slot}&gear_id={g.Id}");
        }
        foreach (var g in me.S.Gear.Where(g => g.DragonId != null && g.Enhance < 5).ToArray())
            if (me.S.Inventory.GetValueOrDefault(GearCatalog.StoneItem) >= GearCatalog.Stones[g.Enhance] && me.S.Balance("gold") > 3 * GearPresenter.GoldCost(g.Enhance + 1))
                me.Do(GearPresenter.EnhanceEndpoint, null, $"gear_id={g.Id}&target_level={g.Enhance + 1}&preview_id=local");
    }

    /// <summary>A stage that takes far longer than the stages after it is a difficulty spike, not a power gate.</summary>
    static void Walls(Report r, Dictionary<string, StageLog> stages)
    {
        var order = Rules.Pve.Stages.ToArray();
        for (int i = 0; i < order.Length - 1; i++)
        {
            var log = stages[order[i].Id];
            var next = stages[order[i + 1].Id];
            if (log.Tries < 20 || next.Won == 0 || next.Tries > 3) continue;
            r.Note(Severity.Medium, $"{order[i].Id} khó hơn hẳn các màn sau nó",
                $"Bot thử {log.Tries} lần trong {(log.Won - log.First) / 86400.0:0.0} ngày mới qua, đội cấp {log.Team}. {order[i + 1].Id} ngay sau đó qua sau {next.Tries} lần, đội cấp {next.Team}.",
                $"Cày bình thường tới {order[i].Id}, xếp 5 rồng mạnh nhất, đổi đủ 4 chiến thuật. Số lần thử phụ thuộc cách chơi của bot nên cần người cân bằng số xem lại.");
        }
    }

    /// <summary>Promises in the released data that thirty days of play could not reach.</summary>
    static void Gaps(Report r, Island me, Dictionary<string, int> dailyDone)
    {
        foreach (var q in Rules.Quests.Daily.Where(q => dailyDone[q.Id] == 0))
            r.Note(Severity.Medium, $"Việc ngày {q.Id} ({q.Event}) không bao giờ có tiến độ",
                $"0/{Days} ngày có tiến độ. Máy chủ không ghi sự kiện {q.Event} ở lệnh nào.",
                $"Mở Nhiệm vụ → Ngày, làm việc \"{Loc.Get("ui.quest.trig." + q.Event, Lang.Vi)}\". Bộ đếm vẫn 0/{q.Threshold}.");

        r.Check(me.S.Account.TutorialFlags.Contains("road_and_obstacle") &&
            me.S.Account.TutorialFlags.Contains("dragon_support_assigned"), "TUT_018 + TUT_021");
        r.Check(dailyDone["DLY_05"] == Days, $"DLY_05 {dailyDone["DLY_05"]}/{Days}");
        var step = JourneyPresenter.Current(me.S);
        if (step != null && JourneyPresenter.Target(me.S, step) == null)
        {
            var later = JourneyCatalog.Steps.Where(x => x.Number > step.Number && me.S.Account.TutorialFlags.Contains(JourneyPresenter.EventOf(x)));
            var never = JourneyCatalog.Steps.Where(x => !me.S.Account.TutorialFlags.Contains(JourneyPresenter.EventOf(x)));
            r.Note(Severity.Critical, $"Thẻ Hành trình đầu tiên kẹt mãi ở bước {step.Number}/10",
                $"Sau {Days} ngày thẻ vẫn là \"{JourneyPresenter.Goal(step, Lang.Vi)}\" và không có nút Đi tới, dù các bước {string.Join(", ", later.Select(x => x.Number))} đã xong. Bước không có lệnh nào hoàn thành: {string.Join(", ", never.Select(x => $"{x.Number} ({x.CompletionEvent})"))}.",
                "Xong hướng dẫn, thu hoạch nông trại một lần. Thẻ chuyển sang bước 2 và không đi tiếp nữa.");
        }

        using var hqDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Root, "GameData/GCD-1.0/hq_levels_release.json")));
        int released = hqDoc.RootElement.GetProperty("data").EnumerateArray().Max(x => x.GetProperty("id").GetInt32());
        int served = Enumerable.Range(1, released).Last(n => Rules.Buildings.Get(BuildingCatalog.Hq).Level(n) != null);
        if (served < released)
        {
            string answer = "bot chưa tới cấp này nên chưa gửi lệnh";
            if (me.S.Account.HqLevel == served)
            {
                var receipt = me.Do(BuildingPresenter.UpgradeEndpoint, "B_HQ");
                answer = receipt.Accepted ? "máy chủ nhận lệnh" : "máy chủ trả " + receipt.ErrorCode;
            }
            var dead = Rules.Pve.Stages.Where(s => s.UnlockHq > served).ToArray();
            r.Note(Severity.Critical, $"Nhà chính dừng ở cấp {served}, dữ liệu release có tới cấp {released}",
                $"BuildingCatalog của máy chủ chỉ chép cấp 1–{served}. Người chơi không thể mở {dead.Length} màn PvE: {string.Join(", ", dead.Select(s => $"{s.Id} (HQ{s.UnlockHq})"))}. Bot ở HQ{me.S.Account.HqLevel} đã gửi lệnh nâng: {answer}.",
                $"Nâng nhà chính tới cấp {served}, rồi nâng tiếp. Panel Nhà chính ghi đã tối đa, các màn trên khóa vĩnh viễn.");
        }
        Catalog(r);
    }

    /// <summary>The server copies its building table by hand: compare every copied level with the release file.</summary>
    static void Catalog(Report r)
    {
        using var levels = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Root, "GameData/GCD-1.0/building_levels_release.json")));
        var drift = new List<string>();
        int compared = 0;
        foreach (var row in levels.RootElement.GetProperty("data").EnumerateArray())
        {
            var def = Rules.Buildings.Get(row.GetProperty("building_id").GetString());
            var level = def?.Level(row.GetProperty("level").GetInt32());
            if (def == null) continue;
            if (level == null) { drift.Add(row.GetProperty("id").GetString() + " missing"); continue; }
            compared++;
            string id = row.GetProperty("id").GetString();
            var cost = row.GetProperty("cost_each_step").EnumerateObject().Where(c => c.Value.GetInt64() != 0).ToDictionary(c => c.Name, c => c.Value.GetInt64());
            var served = level.CostEachStep.Where(c => c.amount != 0).ToDictionary(c => c.res, c => c.amount);
            if (cost.Count != served.Count || cost.Any(c => served.GetValueOrDefault(c.Key) != c.Value)) drift.Add(id + " giá");
            if (row.GetProperty("min_hq").GetInt32() != level.MinHq) drift.Add(id + " HQ tối thiểu");
            if (row.GetProperty("steps").GetInt32() != level.Steps) drift.Add(id + " số bậc");
            if (row.GetProperty("seconds_each_step").GetInt64() != level.SecondsEachStep) drift.Add(id + " thời gian");
            if (Math.Abs(row.GetProperty("rate_per_hour").GetDouble() - level.RatePerHour) > 0.01) drift.Add(id + " sản lượng");
        }
        if (drift.Count == 0) r.Line($"- [ĐẠT] {compared} cấp công trình trong máy chủ khớp building_levels_release.json.");
        else r.Note(Severity.Medium, "Bảng công trình của máy chủ lệch dữ liệu release",
            $"{drift.Count} điểm lệch trên {compared} cấp: {string.Join(", ", drift.Take(12))}.", "So BuildingCatalog.cs với GameData/GCD-1.0/building_levels_release.json.");
    }
}
