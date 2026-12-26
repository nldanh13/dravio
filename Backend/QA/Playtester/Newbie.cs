using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.QA.Playtester;

/// <summary>
/// Tân thủ: the tutorial runs on the real server process and the machine clock. At every step the bot first
/// does everything it should not, then the right thing. The same save then continues on a virtual clock.
/// </summary>
internal static class Newbie
{
    static P1Rules Rules => Island.Rules;

    public static void Run(Report r, string root)
    {
        r.Head("Hồ sơ 1 · Tân thủ");
        string directory = Path.Combine(root, "newbie");
        using var me = new Island("Tân thủ", r, new ProcessLink(directory));
        Tutorial(r, me);

        long now = me.Time;
        me.Use(() => new ClockLink(directory, () => now));
        AfterTutorial(r, me);
        EarlyBattles(r, me, seconds => { now += seconds; me.Read(); });

        r.Line($"- Lệnh: {me.Sent} (nhận {me.Accepted}, từ chối {me.Rejected}). Mã lỗi: " +
            string.Join(", ", me.Errors.Select(e => $"{e.Key}×{e.Value}")));
    }

    /// <summary>A refused command must give a code and leave the island exactly as it was.</summary>
    static bool Refused(Report r, Island me, string endpoint, string target = null, string payload = null, string code = null)
    {
        string before = me.Fingerprint();
        var receipt = me.Do(endpoint, target, payload);
        string sent = Island.Describe(me.Last);
        if (receipt.Accepted) { r.Break("Máy chủ nhận lệnh đáng lẽ phải từ chối", sent, sent); return false; }
        if (code != null && receipt.ErrorCode != code)
        {
            r.Break($"Mã lỗi không đúng nguyên nhân: chờ {code}, nhận {receipt.ErrorCode}", sent, sent);
            return false;
        }
        if (before != me.Fingerprint()) { r.Break("Lệnh bị từ chối vẫn đổi trạng thái", sent, sent); return false; }
        return true;
    }

    static void Tutorial(Report r, Island me)
    {
        r.Check(me.S.Account.TutorialFlags.Contains("region_ok"), "TUT_001 khu vực sẵn sàng khi tạo đảo");
        int steps = 1, traps = 0, ok = 0;
        void Trap(string endpoint, string target = null, string payload = null)
        {
            traps++;
            if (Refused(r, me, endpoint, target, payload)) ok++;
        }
        foreach (var step in TutorialPresenter.Steps)
        {
            var prompt = TutorialPresenter.Current(me.S, me.Time, 15, Lang.Vi, Rules);
            if (prompt?.Def.Id != step.Id)
            {
                r.Break("Kẹt hướng dẫn ở " + step.Id, "Bước hiện tại: " + (prompt?.Def.Id ?? "không có"), "Chơi hướng dẫn tới " + step.Id);
                return;
            }
            // Wrong order: every other tutorial command, then the features that open later.
            foreach (var other in TutorialPresenter.Steps)
                if (other.Endpoint != step.Endpoint) Trap(other.Endpoint, other.Endpoint == TutorialPresenter.CollectEndpoint ? TutorialPresenter.FarmId : null);
            Trap(BuildingPresenter.UpgradeEndpoint, "B_HQ");
            Trap(CatalogPresenter.BuildEndpoint, null, CatalogPresenter.BuildPayload("BLD_005", 20, 20, 0));
            Trap(PvePresenter.ResolveEndpoint, "PVE_001", PvePresenter.Payload("PVE_001", new string[5], "nearest", Rules));
            Trap("UI_island_harvest_all");
            // Right button, wrong content.
            if (step.Id == "TUT_002") Trap(step.Endpoint, null, "mode=xyz");
            if (step.Id == "TUT_003")
                foreach (string name in new[] { "", "a", "   ", new string('x', 80), "<b>hack</b>" })
                    Trap(step.Endpoint, null, "template=m&name=" + name);
            if (step.Id == "TUT_005") Trap(step.Endpoint, null, "egg_id=EGG_X&nest_id=B_NEST");
            if (step.Id == "TUT_006") Trap(step.Endpoint, null, prompt.Payload); // still incubating
            if (step.Id is "TUT_007" or "TUT_010") Trap(step.Endpoint, null, "dragon_id=DRG_X");
            if (step.Id == "TUT_009") Trap(step.Endpoint, "B_HQ");

            for (int wait = 0; TutorialPresenter.Current(me.S, me.Time, 15, Lang.Vi, Rules).SecondsLeft > 0 && wait < 40; wait++)
            {
                Thread.Sleep(500);
                me.Read();
            }
            var receipt = me.Do(step.Endpoint, prompt.TargetId,
                step.Endpoint == LeaderCreatePresenter.Endpoint ? "template=f&name=Bé Na" : prompt.Payload);
            if (!receipt.Accepted)
            {
                r.Break("Kẹt hướng dẫn ở " + step.Id, "Lệnh đúng bị từ chối: " + receipt.ErrorCode, Island.Describe(me.Last));
                return;
            }
            steps++;
        }
        r.Check(steps == 11 && me.S.Account.TutorialDone, $"Đi hết {steps}/11 bước hướng dẫn trên tiến trình máy chủ thật");
        r.Check(ok == traps, $"{ok}/{traps} thao tác sai trong hướng dẫn bị từ chối, không đổi trạng thái");
    }

    static void AfterTutorial(Report r, Island me)
    {
        string dragon = me.S.Dragons[0].Id;
        int ok = 0, all = 0;
        void Trap(string code, string endpoint, string target = null, string payload = null)
        {
            all++;
            if (Refused(r, me, endpoint, target, payload, code)) ok++;
        }
        string Lineup(string stage, string tactics = "nearest", params string[] ids) =>
            PvePresenter.Payload(stage, ids.Concat(new string[5]).Take(5).ToArray(), tactics, Rules);

        Trap("DRAGON_INELIGIBLE", PvePresenter.ResolveEndpoint, "PVE_001", Lineup("PVE_001", "nearest", dragon));
        Trap("STAGE_LOCKED", PvePresenter.ResolveEndpoint, "PVE_002", Lineup("PVE_002", "nearest", dragon));
        Trap("STAGE_LOCKED", PvePresenter.ResolveEndpoint, "PVE_020", Lineup("PVE_020", "nearest", dragon));
        Trap("LINEUP_INVALID", PvePresenter.ResolveEndpoint, "PVE_001", Lineup("PVE_001"));
        Trap("TACTICS_INVALID", PvePresenter.ResolveEndpoint, "PVE_001", Lineup("PVE_001", "win", dragon));
        Trap("VERSION_MISMATCH", PvePresenter.ResolveEndpoint, "PVE_001", "stage_id=PVE_001&lineup=,,,,&tactics=nearest&config_version=old");
        Trap("HQ_LOCKED", CatalogPresenter.BuildEndpoint, null, CatalogPresenter.BuildPayload("BLD_010", 20, 20, 0));
        Trap("HQ_LOCKED", CatalogPresenter.BuildEndpoint, null, CatalogPresenter.BuildPayload("BLD_004", 20, 20, 0));
        Trap("CELL_OCCUPIED", CatalogPresenter.BuildEndpoint, null, CatalogPresenter.BuildPayload("BLD_005", 30, 30, 0));
        Trap("CELL_OCCUPIED", CatalogPresenter.BuildEndpoint, null, CatalogPresenter.BuildPayload("BLD_005", -5, 900, 0));
        Trap("TARGET_INVALID", CatalogPresenter.BuildEndpoint, null, CatalogPresenter.BuildPayload("BLD_005", 20, 20, 45));
        Trap("HQ_LOCKED", BuildingPresenter.UpgradeEndpoint, "B_NEST");
        Trap("NOT_OWNED", BuildingPresenter.UpgradeEndpoint, "B_NONE");
        Trap("NOT_PRODUCER", BuildingPresenter.CollectEndpoint, "B_HQ");
        Trap("NOT_OWNED", BuildingPresenter.CancelEndpoint, null, "job_id=JOB_X&preview_id=local");
        Trap("NOT_OWNED", HatchPresenter.StartEndpoint, null, "egg_id=EGG_X&slot_id=1&preview_id=pv_EGG_X");
        Trap("NOT_OWNED", HatchPresenter.ClaimEndpoint, null, "job_id=JOB_X");
        Trap("PAIR_INVALID", BreedPresenter.ConfirmEndpoint, null, $"parent_a_id={dragon}&parent_b_id={dragon}&preview_id=x");
        Trap("ITEM_MISSING", BagPresenter.UseEndpoint, "ITM_003", "item_id=ITM_003&quantity=1&target_id=x&preview_id=local");
        Trap("INVALID_QUANTITY", BagPresenter.UseEndpoint, "ITM_003", "item_id=ITM_003&quantity=-5&target_id=x&preview_id=local");
        Trap("INSUFFICIENT", CraftPresenter.ConfirmEndpoint, null, "recipe_id=REC_002&quantity=1&preview_id=local");
        Trap("INVALID_QUANTITY", CraftPresenter.ConfirmEndpoint, null, "recipe_id=REC_002&quantity=0&preview_id=local");
        Trap("ITEM_MISSING", SkillsPresenter.LearnEndpoint, dragon, $"dragon_id={dragon}&skill_id=SKL_001&scroll_id=ITM_021");
        Trap("NOT_READY", QuestCatalog.ClaimEndpoint, "QST_001", "quest_id=QST_001&period_id=");
        Trap("NOT_OWNED", MailPresenter.ClaimEndpoint, "MAIL_X");
        Trap("ROSTER_MOVE_BLOCKED", DragonPresenter.RosterMoveEndpoint, dragon, "destination=preserved");
        Trap("FEATURE_LOCKED", "session.takeover", null, "confirm=true&expected_previous_epoch=1");
        Trap("FEATURE_LOCKED", "tutorial.feed", null, "dragon_id=" + dragon);
        Trap("FEATURE_LOCKED", "lệnh.không.có");

        // Spend builders and money until the server says no.
        foreach (string type in new[] { "BLD_005", "BLD_006" }) Moves.Build(me, type);
        Trap("NO_BUILDER", BuildingPresenter.UpgradeEndpoint, "B_HQ");
        r.Check(ok == all, $"{ok}/{all} hành động sai sau hướng dẫn bị từ chối đúng nguyên nhân");
    }

    static void EarlyBattles(Report r, Island me, Action<long> wait)
    {
        string first = me.S.Dragons[0].Id;
        wait(600);
        Moves.Claim(me);
        bool brokeFound = false;
        // Buy upgrades until the wallet is empty: INSUFFICIENT must appear and must not cost anything.
        for (int i = 0; i < 40 && !brokeFound; i++)
        {
            foreach (var b in me.S.Buildings.ToArray())
            {
                var receipt = me.Do(BuildingPresenter.UpgradeEndpoint, b.Id);
                brokeFound |= receipt.ErrorCode == "INSUFFICIENT";
            }
            foreach (string type in new[] { "BLD_007", "BLD_008" })
                if (CatalogPresenter.Count(me.S, type) == 0) brokeFound |= Moves.Build(me, type)?.ErrorCode == "INSUFFICIENT";
            wait(400);
        }
        r.Check(brokeFound, "Tiêu cạn tài nguyên thì nhận INSUFFICIENT, không âm");

        long grown = DemoGrowth.NextAt(me.S.Dragon(first));
        wait(Math.Max(1, grown - me.Time));
        r.Check(PvePresenter.Ineligible(me.S.Dragon(first), me.Time) == null, "Rồng đầu tiên lớn và đủ điều kiện ra trận");
        int lost = 0, won = 0;
        string stuck = null;
        for (int i = 0; i < 30 && lost < 5; i++)
        {
            var stage = PvePresenter.NextStage(me.S, Rules.Pve);
            string before = me.Fingerprint();
            var receipt = me.Do(PvePresenter.ResolveEndpoint, stage.Id,
                PvePresenter.Payload(stage.Id, new[] { first, null, null, null, null }, PvePresenter.Tactics[i % 4], Rules));
            if (!receipt.Accepted) { r.Break("Không đánh được màn đang mở", stage.Id + " " + receipt.ErrorCode, Island.Describe(me.Last)); return; }
            if (receipt.Battle.Win) { won++; if (!receipt.Battle.FirstWin) break; continue; }
            lost++;
            stuck = stage.Id;
            if (before != me.Fingerprint()) r.Break("Thua PvE làm mất tài sản", stage.Id, Island.Describe(me.Last));
        }
        r.Line($"- Đánh PvE khi yếu: thắng {won}, thua {lost}{(stuck == null ? "" : $", dừng ở {stuck}")}");
        r.Check(me.S.Pve.FirstWins.Contains("PVE_001"), "Một rồng non vượt được PVE_001");
        wait(3600);
        r.Check(me.Do("UI_island_harvest_all").BuildingsCollected > 0, "Sau khi thua và cạn tiền vẫn thu hoạch để chơi tiếp");
    }
}

/// <summary>Correct moves shared by the profiles, always through the same presenter payloads as the UI.</summary>
internal static class Moves
{
    static P1Rules Rules => Island.Rules;

    public static FakeReceipt Build(Island me, string type)
    {
        var def = Rules.Buildings.Get(type);
        if (!CatalogPresenter.NearestFree(me.S, Rules.Buildings, def.Footprint, 24, 24, out int x, out int y)) return null;
        return me.Do(CatalogPresenter.BuildEndpoint, null, CatalogPresenter.BuildPayload(type, x, y, 0));
    }

    public static int Claim(Island me)
    {
        int n = 0;
        foreach (var tab in QuestPresenter.Tabs)
            while (QuestPresenter.ClaimableIn(me.S, tab, Rules.Quests).FirstOrDefault() is { } q)
            {
                var receipt = me.Do(QuestCatalog.ClaimEndpoint, q.Id, $"quest_id={q.Id}&period_id={QuestPresenter.PeriodId(q, me.S.Quests)}");
                if (!receipt.Accepted) break;
                n++;
            }
        return n;
    }

    public static void Tutorial(Island me, Action<long> wait)
    {
        foreach (var step in TutorialPresenter.Steps)
        {
            var prompt = TutorialPresenter.Current(me.S, me.Time, 15, Lang.Vi, Rules);
            if (prompt.SecondsLeft > 0) wait(prompt.SecondsLeft);
            var receipt = me.Do(step.Endpoint, prompt.TargetId,
                step.Endpoint == LeaderCreatePresenter.Endpoint ? "template=m&name=Bảo An" : prompt.Payload);
            if (!receipt.Accepted) throw new InvalidOperationException($"Tutorial {step.Id}: {receipt.ErrorCode}");
        }
    }
}
