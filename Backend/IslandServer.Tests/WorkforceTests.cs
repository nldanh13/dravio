using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer.Tests;

// D11.19-24 through the same session, clock and save the player uses.
internal static class WorkforceTests
{
    const long Start = 1800000000;
    const int Hour = 3600;

    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Workforce: " + message);
    }

    sealed class Player : IDisposable
    {
        readonly string _directory;
        IslandSession _session;
        internal IslandReply Reply;
        internal long Now;
        internal bool Decorations, Genetics, Story, Evolving, Achieving, Forging, Scrolling, Weekly, Festive, Arranging, Learning, Reacting, Deeper, Studying, Remembering, Packing, Reminiscing, Deepest, Gifting, Branching;
        internal Player(string directory, long now) { _directory = directory; Now = now; Reopen(); }
        internal IslandState S => Reply.State;
        internal void Reopen()
        {
            _session?.Dispose();
            _session = new IslandSession(_directory, () => Now, expeditions: Scrolling, survival: false, research: Studying, decorations: Decorations, genetics: Genetics, story: Story, evolution: Evolving, achievements: Achieving, forge: Forging, scrolls: Scrolling, weekly: Weekly, festivals: Festive, layouts: Arranging, mastery: Learning, statuses: Reacting, secondForms: Deeper, history: Remembering, skillSets: Packing, memories: Reminiscing, thirdForms: Deepest, formRewards: Gifting, branches: Branching);
            Reply = _session.Handle(new IslandRequest());
        }
        internal void At(long time) { Now = time; Reply = _session.Handle(new IslandRequest()); }
        internal void Send(string endpoint, string target, string payload = null, string error = null)
        {
            Reply = _session.Handle(new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = S.Account.Uid, Sequence = Reply.Sequence + 1,
                Endpoint = endpoint, Target = target, Payload = payload
            });
            Require(Reply.Receipt.ErrorCode == error, $"{endpoint} {target} {payload}: expected {error ?? "success"}, got {Reply.Receipt.ErrorCode}");
        }
        internal void Assign(string dragon, string building, string error = null) =>
            Send(Workforce.AssignEndpoint, dragon, "building=" + building, error);
        internal BuildingState Of(string type) => S.Buildings.First(b => b.TypeId == type);
        public void Dispose() => _session?.Dispose();
    }

    /// <summary>An island past the tutorial with three idle dragons of 3, 4 and 2 production stars.</summary>
    static void Prepare(IslandState s, long now)
    {
        var grown = FakeIsland.Create(now - 10000);
        s.Buildings.Clear(); s.Buildings.AddRange(grown.Buildings);
        s.Jobs.Clear();
        s.Account.TutorialDone = true;
        s.Account.BuildersOwned = 3;
        s.Feeding.Enabled = false; // these tests set hunger themselves
        s.Buildings.First(b => b.TypeId == BuildingCatalog.Hq).Level = s.Account.HqLevel = 15;
        s.Dragons.Clear();
        foreach (var (id, species) in new[] { ("a", "DRG_001"), ("b", "DRG_003"), ("c", "DRG_002") })
        {
            var d = grown.Dragons[0];
            grown.Dragons.RemoveAt(0);
            d.Id = id; d.SpeciesId = species; d.Task = null; d.Evolving = false; d.Growth = null;
            d.Age = AgeStage.Adult; d.Energy = d.Satiety = d.Health = 100;
            d.Skills.Clear(); // work skills would change every number below
            DemoGrowth.Begin(d, now);
            s.Dragons.Add(d);
        }
        foreach (string type in new[] { "BLD_004", "BLD_005" })
        {
            var b = s.Buildings.First(x => x.TypeId == type);
            var level = BuildingCatalog.P1.Get(type).Level(b.Level);
            b.RatePerHourMilli = (long)Math.Round(level.RatePerHour * 1000);
            b.BufferCap = level.Capacity;
            b.CarryMilli = 0; b.LastSettledAt = now;
        }
        foreach (string res in new[] { "gold", "food", "wood", "stone" }) s.Balances[res] = 50000;
    }

    internal static void Run(string root)
    {
        Commands(Path.Combine(root, "Giao việc"));
        Shifts(Path.Combine(root, "Ca làm"));
        Meals(Path.Combine(root, "Tự ăn"));
        Wild(Path.Combine(root, "Chướng ngại"));
        Paving(Path.Combine(root, "Lát đường"));
        Decorating(Path.Combine(root, "Trang trí"));
        Arranged(Path.Combine(root, "Bố cục"));
        Learned(Path.Combine(root, "Thành thạo"));
        Reacted(Path.Combine(root, "Phản ứng"));
        Potentials(Path.Combine(root, "Tiềm năng"));
        Story(Path.Combine(root, "Cốt truyện"));
        Titles(Path.Combine(root, "Danh hiệu"));
        Forged(Path.Combine(root, "Trang bị bậc cao"));
        Scrolled(Path.Combine(root, "Cuộn thám hiểm"));
        MoreWeekly(Path.Combine(root, "Quà tuần thêm"));
        Catalyst(Path.Combine(root, "Xúc tác"));
        WeeklyEvents(Path.Combine(root, "Sự kiện tuần"));
        HolidaysAndReturns(Path.Combine(root, "Ngày lễ"));
        Evolve(Path.Combine(root, "Tiến hóa"));
        EvolveAgain(Path.Combine(root, "Tiến hóa bậc 2"));
        EvolveThird(Path.Combine(root, "Tiến hóa bậc 3"));
        EvolveGifts(Path.Combine(root, "Quà tiến hóa"));
        Branches(Path.Combine(root, "Đổi nhánh"));
        Remembered(Path.Combine(root, "Lịch sử"));
        Packed(Path.Combine(root, "Bộ kỹ năng"));
        Reminded(Path.Combine(root, "Kỷ niệm"));
        Herd(Path.Combine(root, "Chia tay"));
        Builders(Path.Combine(root, "Giúp thợ"));
        Crews(Path.Combine(root, "Nhiều thợ"));
        Pause(Path.Combine(root, "Tạm dừng"));
        WorkSkills(Path.Combine(root, "Kỹ năng lao động"));
        Expansion(Path.Combine(root, "Mở rộng"));
        SameAwayAsWatching(root);
        LongBuildAway(root);
    }

    static void Commands(string directory)
    {
        using var p = new Player(directory, Start);
        p.Assign("a", "x", "FEATURE_LOCKED"); // tutorial first
        Prepare(p.S, Start);
        var farm = p.Of("BLD_004");
        string F = farm.Id, G = p.Of("BLD_005").Id;
        long plain = farm.RatePerHourMilli;
        Require(Save(p.S)[4] == 2, "an island without helpers keeps its save version");
        p.Assign("nobody", F, "NOT_OWNED");
        p.Assign("a", "nowhere", "TARGET_INVALID");
        p.Assign("a", p.Of(BuildingCatalog.Hq).Id, "TARGET_INVALID");
        p.Send(Workforce.AssignEndpoint, "a", error: "TARGET_INVALID");
        p.Send(Workforce.RestEndpoint, "a", error: "NOT_READY");
        p.Send(Workforce.RestEndpoint, null, "building=" + F, "TARGET_INVALID");
        p.S.Dragon("a").Energy = 39;
        p.Assign("a", F, "BIOLOGY_LOW");
        p.S.Dragon("a").Energy = 100;
        DemoGrowth.SetSatiety(p.S.Dragon("a"), 24);
        p.Assign("a", F, "BIOLOGY_LOW");
        DemoGrowth.SetSatiety(p.S.Dragon("a"), 100);

        p.At(Start + Hour);
        long made = BuildingPresenter.BufferNow(p.Of("BLD_004"), p.Now);
        p.Assign("a", F);
        Require(p.Of("BLD_004").RatePerHourMilli == plain * 130 / 100 &&
            BuildingPresenter.BufferNow(p.Of("BLD_004"), p.Now) == made, "three stars add 30% from now on");
        Require(p.S.Dragon("a").Task.EndAt == p.Now + 16 * Hour, "100 energy lasts 16 hours (D11-Detail §3)");
        p.Assign("a", G, "DRAGON_BUSY");
        p.Assign("b", F); // replaces a
        Require(p.S.Dragon("a").Task == null && p.S.Dragon("b").Task.BuildingId == F &&
            p.Of("BLD_004").RatePerHourMilli == plain * 140 / 100, "one dragon a building");
        byte[] save = Save(p.S);
        Require(save[4] == 8 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v8");
        using (var data = new MemoryStream())
        {
            p.Reply.Write(data);
            data.Position = 0;
            Require(IslandReply.Read(data).State.Work.Posts[F].Bonus == 4000, "reaches the player");
        }
        p.Reopen();
        Require(p.S.Dragon("b").Task.BuildingId == F && p.Of("BLD_004").RatePerHourMilli == plain * 140 / 100, "survives a restart");

        // Names: same rule as the leader's, free, empty means the species name again.
        foreach (string bad in new[] { "ab", "12345678901234567", " Mây", "Mây  Trắng", "<b>x</b>", "a&b" })
            p.Send(DragonNames.Endpoint, "a", "name=" + bad, "NAME_REJECTED");
        p.Send(DragonNames.Endpoint, "a", null, "NAME_REJECTED");
        p.Send(DragonNames.Endpoint, "nobody", "name=Mây Trắng", "NOT_OWNED");
        p.Send(DragonNames.Endpoint, "a", "name=Mây Trắng");
        p.Reopen();
        Require(p.S.Dragon("a").Nickname == "Mây Trắng", "a name stays");
        p.Send(DragonNames.Endpoint, "a", "name=");
        Require(p.S.Dragon("a").Nickname == null, "species name again");

        // Young and hungry dragons help less; food brings the strength back at once.
        p.Send(Workforce.RestEndpoint, "b");
        Require(p.S.Dragon("b").Task == null && p.Of("BLD_004").RatePerHourMilli == plain && p.S.Work.Posts.Count == 0, "called home");
        p.S.Dragon("a").Age = AgeStage.Juvenile;
        Require(Workforce.BonusOf(p.S, p.S.Dragon("a")) == 2250, "three quarters");
        p.S.Dragon("a").Age = AgeStage.Baby;
        Require(Workforce.BonusOf(p.S, p.S.Dragon("a")) == 1500, "half");
        p.S.Dragon("a").Age = AgeStage.Adult;
        DemoGrowth.SetSatiety(p.S.Dragon("a"), 25);
        p.Assign("a", F);
        string shown = DragonPresenter.GrowthFeedQuote(p.S.Dragon("a"), P1Rules.Default);
        p.At(p.Now + Hour);
        Require(p.S.Dragon("a").Satiety < 25 && p.Of("BLD_004").RatePerHourMilli == plain * 115 / 100, "hungry works at half");
        long stock = p.S.Balance("food");
        p.Send("UI_dragon_profile_feed", "a", shown, "PREVIEW_EXPIRED");
        Require(p.S.Balance("food") == stock && p.S.Dragon("a").Satiety < 25, "stale feed quote changes nothing");
        long cost = DragonPresenter.FoodToFull(p.S.Dragon("a"), P1Rules.Default);
        p.Send("UI_dragon_profile_feed", "a", DragonPresenter.GrowthFeedQuote(p.S.Dragon("a"), P1Rules.Default));
        p.Reopen();
        Require(p.S.Balance("food") == stock - cost && p.S.Dragon("a").Satiety == 100, "quoted meal survives reopening");
        Require(p.Of("BLD_004").RatePerHourMilli == plain * 130 / 100, "fed again");

        // Extra food for a full dragon: one experience each, saved, and a wrong amount changes nothing.
        var eater = p.S.Dragon("a");
        var (level, exp, left) = (eater.Level, eater.Exp, p.S.Balance("food"));
        foreach (string bad in new[] { "0", "-1", "x", "", "99999999999" }) p.Send("UI_dragon_profile_feed", "a", "nourish=" + bad, "INVALID_QUANTITY");
        p.Send("UI_dragon_profile_feed", "a", "nourish=1");
        p.Reopen();
        Require(p.S.Balance("food") == left - 1 && p.S.Dragon("a").Level == level && p.S.Dragon("a").Exp == exp + 1, "one food is one experience");

        // A new level keeps the helper.
        p.Send(BuildingPresenter.CollectEndpoint, F);
        p.Send(BuildingPresenter.UpgradeEndpoint, F);
        p.At(p.S.BuildJobOn(F).EndAt + 60);
        var up = p.Of("BLD_004");
        Require(up.RatePerHourMilli == (long)Math.Round(BuildingCatalog.P1.Get("BLD_004").Level(up.Level).RatePerHour * 1000) * 130 / 100, "new level");
    }

    static void Shifts(string directory)
    {
        using var p = new Player(directory, Start);
        Prepare(p.S, Start);
        string F = p.Of("BLD_004").Id;
        long plain = p.Of("BLD_004").RatePerHourMilli;

        // A full buffer costs no energy and the shift goes on after the harvest.
        p.Assign("a", F);
        long full = BuildingPresenter.FullAt(p.Of("BLD_004"), Start);
        p.At(full + 2 * Hour);
        int energy = p.S.Dragon("a").Energy;
        Require(p.S.Dragon("a").Task.EndAt == Workforce.Waiting && energy == 100 - (int)Math.Ceiling((full - Start) * 5 / 3600.0), "waits at a full buffer");
        p.At(full + 20 * Hour);
        Require(p.S.Dragon("a").Energy == energy, "waiting is free");
        DemoGrowth.SetSatiety(p.S.Dragon("a"), 100);
        p.Send(BuildingPresenter.CollectEndpoint, F);
        long end = p.S.Dragon("a").Task.EndAt;
        Require(end > p.Now && end <= p.Now + (energy - 19) * Hour / 5, "goes on");

        // Tired: the strongest rested dragon steps in, never one that is busy or below 60 energy.
        foreach (string id in new[] { "b", "c" }) DemoGrowth.SetSatiety(p.S.Dragon(id), 100);
        p.S.Dragon("b").Task = new DragonTask { Kind = "breed", EndAt = end + 100 * Hour, BuildingName = p.S.Dragon("a").Task.BuildingName };
        for (long t = p.Now; t < end; t = Math.Min(end, t + 4 * Hour)) { p.At(t); p.Send(BuildingPresenter.CollectEndpoint, F); }
        end = p.S.Dragon("a").Task.EndAt;
        while (p.S.Dragon("a").Task != null) { p.At(Math.Min(end, p.Now + 4 * Hour)); if (p.Now < end) p.Send(BuildingPresenter.CollectEndpoint, F); end = p.S.Dragon("a").Task?.EndAt ?? 0; }
        Require(p.S.Dragon("a").Energy is 19 or 20 && p.S.Dragon("c").Task?.BuildingId == F &&
            p.Of("BLD_004").RatePerHourMilli == plain * 120 / 100, "the next shift");

        // Nobody left: plain rate, and the post fills itself when someone has rested.
        p.S.Dragons.Remove(p.S.Dragon("b"));
        p.S.Dragons.Remove(p.S.Dragon("c"));
        p.S.Work.Posts[F].DragonId = null;
        DemoGrowth.SetSatiety(p.S.Dragon("a"), 100);
        p.Send(BuildingPresenter.CollectEndpoint, F);
        Require(p.Of("BLD_004").RatePerHourMilli == plain && p.S.Work.Posts[F].DragonId == null, "plain rate while everyone rests");
        long back = p.S.Work.NextEnd(p.S);
        Require(back > p.Now && back <= p.Now + 3 * Hour, "40 energy at 15 an hour");
        p.At(back - 1);
        Require(p.S.Dragon("a").Task == null, "not before 60 energy");
        p.At(back);
        Require(p.S.Dragon("a").Energy == 60 && p.S.Dragon("a").Task?.BuildingId == F, "back to work");
        p.Send(Workforce.RestEndpoint, null, "building=" + F);
        Require(p.S.Dragon("a").Task == null && p.S.Work.Posts.Count == 0, "the building itself can end it");

        // Starving dragons go home and nobody hungry replaces them.
        DemoGrowth.SetSatiety(p.S.Dragon("a"), 25);
        p.Assign("a", F);
        p.At(p.Now + 40 * Hour);
        Require(p.S.Dragon("a").Task == null && p.S.Work.Posts[F].DragonId == null && p.Of("BLD_004").RatePerHourMilli == plain, "starving");
    }

    /// <summary>Obstacles: the numbers of D03-Detail §2, never over 3% of the land, and the same after an absence.</summary>
    static void Wild(string directory)
    {
        Player Begin(string name)
        {
            var p = new Player(Path.Combine(directory, name), Start);
            Prepare(p.S, Start);
            p.S.Account.Uid = "wild"; // the same dice in every run
            p.At(Start + 1);
            Require(p.S.Wild.Items.Count == 0 && Save(p.S)[4] == 2, "nothing before the first journey teaches clearing");
            p.S.Account.TutorialFlags.Add(Obstacles.OpenFlag);
            p.At(Start + 2);
            return p;
        }
        int Cells(IslandState s) => s.Wild.Items.Values.Sum(o => ObstacleCatalog.Get(o.TypeId).Size * ObstacleCatalog.Get(o.TypeId).Size);
        void Free(IslandState s)
        {
            Require(Cells(s) <= 30, "3% of the land");
            foreach (var o in s.Wild.Items.ToArray())
            {
                s.Wild.Items.Remove(o.Key);
                int size = ObstacleCatalog.Get(o.Value.TypeId).Size;
                Require(CatalogPresenter.PlaceBlock(s, BuildingCatalog.P1, size + 2, o.Value.X - 1, o.Value.Y - 1, Core.Text.Lang.Vi) == null, "a cell from everything");
                s.Wild.Items[o.Key] = o.Value;
            }
        }

        using (var p = Begin("Dọn"))
        {
            var kinds = p.S.Wild.Items.Values.GroupBy(o => o.TypeId).ToDictionary(g => g.Key, g => g.Count());
            Require(kinds.Count == 3 && (kinds["OBS_001"], kinds["OBS_002"], kinds["OBS_004"]) == (5, 5, 3), "the first ones");
            Free(p.S);
            byte[] save = IslandSnapshotCodec.Encode(p.S);
            Require(save[4] == 11 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v11");
            var (rock, where) = p.S.Wild.Items.First(o => o.Value.TypeId == "OBS_004");
            var (bush, _) = p.S.Wild.Items.First(o => o.Value.TypeId == "OBS_001");
            p.Send(IslandLayout.MoveEndpoint, p.Of("BLD_004").Id, $"x={where.X}&y={where.Y}", "CELL_OCCUPIED");
            p.Send(JourneyPresenter.Tree, "nothing", null, "NOT_OWNED");
            p.S.Account.HqLevel = 10; // era III: 4.5 times
            p.S.Balances["gold"] = 674;
            p.Send(JourneyPresenter.Tree, rock, null, "INSUFFICIENT");
            p.S.Balances["gold"] = 675 + 225;
            p.Send(JourneyPresenter.Tree, rock);
            p.Send(JourneyPresenter.Tree, rock, null, "BUSY");
            p.Send(JourneyPresenter.Tree, bush); // several at once, without a builder
            p.S.Account.HqLevel = 25;
            long stone = p.S.Balance("stone"), food = p.S.Balance("food");
            Require(p.S.Balance("gold") == 0 && p.S.BuildJobCount == 0, "paid in gold only");
            p.At(p.Now + 119);
            Require(p.S.Balance("food") == food + 360 && p.S.Balance("stone") == stone && p.S.Wild.Items.ContainsKey(rock), "the bush went first");
            p.Reopen();
            p.At(p.Now + 1);
            Require(p.S.Balance("stone") == stone + 1260 && !p.S.Wild.Items.ContainsKey(rock), "the reward of the era it was started in");
            p.S.Account.HqLevel = 15;
            p.Send(IslandLayout.MoveEndpoint, p.Of("BLD_004").Id, $"x={where.X}&y={where.Y}");
        }
        string Grown(string name, long step)
        {
            using var p = Begin(name);
            p.S.Wild.Items.Clear();
            for (long end = Start + 100 * 24 * Hour; p.Now < end;)
            {
                p.At(Math.Min(end, p.Now + step));
                Require(Cells(p.S) <= 30, "limit");
            }
            Free(p.S);
            Require(p.S.Wild.Items.Count >= 8, "they grow back");
            return p.S.Wild.NextSpawnAt + " " + string.Join(" ", p.S.Wild.Items.Select(o => $"{o.Key}:{o.Value.TypeId}@{o.Value.X},{o.Value.Y}"));
        }
        string away = Grown("Trăm ngày, đi vắng", 100 * 24 * Hour), watching = Grown("Trăm ngày, ngồi xem", 5 * Hour + 7);
        Require(away == watching, away + " is not " + watching);
    }

    /// <summary>Roads: the prices of D03-Detail §3, and a removed cell comes back for nothing.</summary>
    static void Paving(string directory)
    {
        using var p = new Player(directory, Start);
        Prepare(p.S, Start);
        p.S.Account.HqLevel = 4;
        p.S.Balances["gold"] = 1000;
        void Place(string cells, string error = null) => p.Send(Roads.PlaceEndpoint, null, cells, error);
        void Lift(string cells, string error = null) => p.Send(Roads.RemoveEndpoint, null, cells, error);
        Place("20,20", "FEATURE_LOCKED"); // the first journey teaches it
        var flags = p.S.Account.TutorialFlags;
        flags.Add(Obstacles.OpenFlag);
        flags.Add(JourneyPresenter.Paved);
        for (int x = 18; x < 23; x++) flags.Add(JourneyPresenter.Tile(x, 18));
        p.At(Start + 1);
        p.S.Wild.Items.Clear();
        p.S.Wild.NextSpawnAt = p.Now + 10000 * Hour;
        Require(Save(p.S)[4] == 11, "no road of one's own yet");
        foreach (string bad in new[] { "", "20", "20,20,1", "20,20;20,20", "-1,20", "+1,20", "64,20", "20,20;" }) Place(bad, "TARGET_INVALID");
        string Row(int y, int n) => string.Join(";", Enumerable.Range(0, n).Select(i => $"{17 + i % 30},{y + i / 30}"));
        Place(Row(19, 65), "TARGET_INVALID");
        Place("15,20", "CELL_OCCUPIED"); // outside the land
        Place("18,18", "CELL_OCCUPIED"); // paved by the first journey
        var farm = p.Of("BLD_004");
        Place($"17,19;{farm.X},{farm.Y}", "CELL_OCCUPIED");
        Require(p.S.Balance("gold") == 1000 && p.S.Roads.Tiles.Count == 5 && !flags.Any(f => f.StartsWith("road:")), "all or nothing");

        Place("17,19;18,19;19,19");
        Require(p.S.Balance("gold") == 970 && p.S.Roads.Tiles.Count == 8, "10 gold a cell in the first era");
        p.Send(IslandLayout.MoveEndpoint, farm.Id, "x=17&y=19", "CELL_OCCUPIED");
        byte[] save = IslandSnapshotCodec.Encode(p.S);
        Require(save[4] == 12 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v12");
        Lift("17,19;30,19", "NOT_OWNED");
        Lift("17,19;18,18");
        p.Reopen();
        Require(p.S.Balance("gold") == 970 && p.S.Roads.Stored[0] == 2 && p.S.Roads.Tiles.Count == 6, "kept, not refunded");
        p.S.Account.HqLevel = 5; // era II: 25 gold
        p.S.Balances["gold"] = 36;
        Place("20,19;21,19;22,19;18,19", "INSUFFICIENT"); // two kept, one new, one renewed: 37
        p.S.Balances["gold"] = 37;
        Place("20,19;21,19;22,19;18,19");
        Require(p.S.Balance("gold") == 0 && p.S.Roads.Stored[0] == 0, "kept cells are free, a new material is half price");
        Require(p.S.Roads.Tiles["20:19"] == 1 && p.S.Roads.Tiles["22:19"] == 2 && p.S.Roads.Tiles["18:19"] == 2, "materials");
        Place("18,19", "CELL_OCCUPIED");
    }

    /// <summary>Decorations: paid once, put away and placed again for nothing, and only bought while the server flag is on.</summary>
    static void Decorating(string directory)
    {
        using var p = new Player(directory, Start) { Decorations = true };
        p.Reopen();
        Prepare(p.S, Start);
        p.S.Account.HqLevel = 2;
        p.S.Balances["gold"] = 1000;
        void Place(string type, int x, int y, string error = null) => p.Send(Decorations.PlaceEndpoint, type, $"x={x}&y={y}", error);
        void Move(string id, int x, int y, string error = null) => p.Send(Decorations.MoveEndpoint, id, $"x={x}&y={y}", error);
        void Store(string id, string error = null) => p.Send(Decorations.StoreEndpoint, id, null, error);
        Place("DEC_001", 17, 17, "FEATURE_LOCKED"); // the first journey comes first
        p.S.Account.TutorialFlags.Add(Obstacles.OpenFlag);
        p.S.Account.TutorialFlags.Add(JourneyPresenter.Paved);
        p.At(Start + 1);
        p.S.Wild.Items.Clear();
        p.S.Wild.NextSpawnAt = p.Now + 10000 * Hour;
        Require(Save(p.S)[4] == 11, "an island without any keeps its version");

        foreach (string bad in new[] { null, "", "x=17", "x=17&y=17&rot=1", "y=17&x=17", "x=-1&y=17", "x=64&y=17", "x= 17&y=17" })
            p.Send(Decorations.PlaceEndpoint, "DEC_001", bad, "TARGET_INVALID");
        Place("DEC_031", 17, 17, "TARGET_INVALID");
        Place("DEC_013", 17, 17, "HQ_LOCKED");
        Place("DEC_001", 15, 17, "CELL_OCCUPIED"); // outside the land
        var farm = p.Of("BLD_004");
        Place("DEC_001", farm.X, farm.Y, "CELL_OCCUPIED");
        Require(p.S.Balance("gold") == 1000 && p.S.Decor.Items.Count == 0, "nothing happened yet");

        Place("DEC_004", 17, 17); // a statue of 2 by 2 cells for 50
        Place("DEC_007", 19, 17); // a flower for 100
        Require(p.S.Balance("gold") == 850 && p.S.Decor.Items.Count == 2, "paid once each");
        Place("DEC_001", 18, 18, "CELL_OCCUPIED");
        p.Send(Roads.PlaceEndpoint, null, "18,18", "CELL_OCCUPIED");
        p.Send(IslandLayout.MoveEndpoint, farm.Id, "x=17&y=18", "CELL_OCCUPIED");
        Move("DC1", 18, 17, "CELL_OCCUPIED"); // the flower
        Move("DC1", 17, 18); // over its own old cells
        Move("DC9", 20, 20, "NOT_OWNED");
        Store("DC9", "NOT_OWNED");
        byte[] save = IslandSnapshotCodec.Encode(p.S);
        Require(save[4] == 16 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v16");

        // Turned a quarter at a time; a move that says nothing about it keeps the way a piece faces.
        foreach (string bad in new[] { "x=17&y=18&rot=45", "x=17&y=18&rot=360", "x=17&y=18&rot=", "x=17&y=18&rot=90&rot=90" })
            p.Send(Decorations.MoveEndpoint, "DC1", bad, "TARGET_INVALID");
        p.Send(Decorations.MoveEndpoint, "DC1", "x=17&y=18&rot=90");
        Move("DC1", 17, 19);
        Require(p.S.Decor.Turns["DC1"] == 90, "a move keeps it");
        save = IslandSnapshotCodec.Encode(p.S);
        Require(save[4] == 41 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v41");
        p.Send(Decorations.MoveEndpoint, "DC1", "x=17&y=18&rot=0");
        Require(p.S.Decor.Turns.Count == 0 && IslandSnapshotCodec.Encode(p.S)[4] == 16, "back to the older save");
        p.Send(Decorations.MoveEndpoint, "DC1", "x=17&y=18&rot=180");
        p.Send(IslandLayout.MoveEndpoint, farm.Id, $"x={farm.X}&y={farm.Y}&rot=45", "TARGET_INVALID");
        p.Send(IslandLayout.MoveEndpoint, farm.Id, $"x={farm.X}&y={farm.Y}&rot=270");
        p.Reopen();
        Require(p.Of("BLD_004").Rotation == 270 && p.S.Decor.Turns["DC1"] == 180, "both survive a restart");

        Store("DC1");
        Store("DC1", "NOT_OWNED");
        p.Decorations = false;
        p.Reopen();
        Require(p.S.Decor.Stored["DEC_004"] == 1 && p.S.Balance("gold") == 850, "put away, not refunded");
        Require(p.S.Decor.Turns.Count == 0, "a piece in the store has no direction");
        Place("DEC_001", 17, 17, "FEATURE_LOCKED");
        p.S.Balances["gold"] = 0;
        Place("DEC_004", 17, 17);
        Require(p.S.Decor.Stored.Count == 0 && p.S.Decor.Items.Count == 2, "an owned piece is free, also with the flag off");
        p.Decorations = true;
        p.Reopen();
        Place("DEC_004", 21, 17, "INSUFFICIENT");
        p.S.Balances["gold"] = 50;
        Place("DEC_004", 21, 17);
        Require(p.S.Balance("gold") == 0 && p.S.Decor.Items.ContainsKey("DC4"), "ids are never used twice");
    }

    /// <summary>Dragons learn their element by fighting, and dragons of one element help each other. Both add only to the elemental share.</summary>
    static void Learned(string directory)
    {
        using var p = new Player(directory, Start);
        p.Reopen();
        Prepare(p.S, Start);
        foreach (var d in p.S.Dragons) { d.Level = 40; d.Form = null; }
        void Fight(params string[] ids)
        {
            foreach (string id in ids) { var d = p.S.Dragon(id); d.Health = d.Energy = d.Satiety = 100; }
            p.Send(PvePresenter.ResolveEndpoint, "PVE_001", PvePresenter.Payload("PVE_001", ids.Concat(new string[5 - ids.Length]).ToArray(), PvePresenter.Tactics[0], P1Rules.Default));
        }
        long Dealt(params string[] ids)
        {
            var fight = new BattleOutcome { StageId = "PVE_020" };
            fight.Team.AddRange(ids);
            Require(new DemoBattle(fight, P1Rules.Default, 7u).Run(p.S, P1Rules.Default.Pve.Get("PVE_020"), ids.Concat(new string[5 - ids.Length]).ToArray(), PvePresenter.Tactics[0]), "runs");
            return fight.Log.First(e => e.Actor == ids[0] && !e.Heal && !e.Cast).Amount;
        }
        Fight("a");
        Require(p.S.Mastery.Exp.Count == 0 && Save(p.S)[4] < 35, "nothing is learned while switched off");
        long plain = Dealt("a");
        p.S.Mastery.Exp["a"] = 3600;
        Require(Dealt("a") == plain, "and nothing is added");
        p.S.Mastery.Exp.Clear();

        p.Learning = true;
        p.Reopen();
        Fight("a", "b");
        Require(p.Reply.Receipt.Battle.Win && p.S.Mastery.Exp["a"] == 10 && !p.S.Mastery.Exp.ContainsKey("c"), "ten for a win, only for those who fought");
        var hits = p.Reply.Receipt.Battle.Log;
        Require(p.S.Mastery.Exp.ContainsKey("b") == hits.Exists(e => e.Actor == "b" && e.EnemyIndex >= 0 && e.Amount > 0 && !e.Heal && !e.Cast), "and struck");
        byte[] save = Save(p.S);
        Require(save[4] == 35 && save.SequenceEqual(Save(IslandSnapshotCodec.Decode(save))), "save v35");
        p.Reopen();
        Require(p.S.Mastery.Exp["a"] == 10 && p.S.Mastery.Enabled, "kept");

        var lost = new BattleOutcome { StageId = "PVE_001" };
        lost.Team.Add("a");
        p.S.Mastery.Learn(p.S, lost);
        Require(p.S.Mastery.Exp["a"] == 10, "a dragon that never struck learns nothing");
        lost.Log.Add(new BattleEvent { Actor = "a", Target = "enemy", EnemyIndex = 0, EnemyActorIndex = -1, Amount = 3 });
        p.S.Mastery.Learn(p.S, lost);
        Require(p.S.Mastery.Exp["a"] == 14, "four for a loss");

        Require(Mastery.Level(99) == 0 && Mastery.Level(100) == 1 && Mastery.Level(3599) == 5 && Mastery.Level(10000) == 10, "levels");
        var a = p.S.Dragon("a");
        p.S.Mastery.Exp["a"] = 3595;
        Fight("a");
        Require(p.S.Mastery.Exp["a"] == 3600 && Mastery.Cap(a) == 6 && p.S.Mastery.Bonus(a) == 12, "stops at the cap of its body");
        Fight("a");
        Require(p.S.Mastery.Exp["a"] == 3600, "nothing is banked");
        long skilled = Dealt("a");
        Require(skilled > plain && skilled * 100 < plain * 112, "only the elemental share grows");
        a.Form = Evolution.Nodes.First(n => n.SpeciesId == a.SpeciesId).Id;
        Require(Mastery.Cap(a) == 7, "an evolution opens one more");
        Fight("a");
        Require(p.S.Mastery.Exp["a"] == 3610, "and it learns on");
        a.Form = null;

        // Three of one element, against the same three when one of them turned to another.
        p.S.Mastery.Exp.Clear();
        long alone = Dealt("a", "b", "c");
        string own = p.S.Dragon("b").ElementPrimary;
        p.S.Dragon("b").ElementPrimary = p.S.Dragon("c").ElementPrimary = a.ElementPrimary;
        Require(Dealt("a", "b", "c") >= alone && p.S.Mastery.Synergy(1) == 0 && p.S.Mastery.Synergy(2) == 3 && p.S.Mastery.Synergy(3) == 5 && p.S.Mastery.Synergy(5) == 6, "synergy");
        p.S.Dragon("b").ElementPrimary = own;

        p.S.Mastery.Exp["b"] = 20;
        p.S.Dragon("b").Task = null;
        p.Send(DragonHerd.ReleaseEndpoint, "b", null);
        Require(!p.S.Mastery.Exp.ContainsKey("b") && IslandSnapshotCodec.Decode(Save(p.S)).Dragon("b") == null, "a released dragon leaves nothing behind");
        Console.WriteLine("PASS element mastery and team synergy");
    }

    /// <summary>The refund history of D11.48: exact amounts, thirty days, fifty lines, and nothing at all while switched off.</summary>
    static void Remembered(string directory)
    {
        using var p = new Player(directory, Start) { Evolving = true, Studying = true };
        p.Reopen();
        Prepare(p.S, Start);
        p.S.Evolution.Enabled = true;
        void Fill() { foreach (string id in new[] { "food", "wood", "stone", "gold", "crystal" }) p.S.Balances[id] = 1000000; }
        void CallOff()
        {
            Fill();
            p.Send(BuildingPresenter.UpgradeEndpoint, p.Of("BLD_004").Id);
            Fill();
            p.Send(BuildingPresenter.CancelEndpoint, null, $"job_id={p.S.BuildJobOn(p.Of("BLD_004").Id).Id}&preview_id=1");
        }
        long Gained(RefundRecord item, string id) => p.S.Balance(id) - 1000000 - item.Amounts.GetValueOrDefault(id);
        void Paid(string kind, string subject, int level)
        {
            var item = p.S.History.Items[^1];
            Require(item.Kind == kind && item.Subject == subject && item.Level == level && item.At == p.Now && item.Amounts.Count > 0, $"{kind}: {item.Kind} {item.Subject} {item.Level}");
            Require(new[] { "food", "wood", "stone", "gold", "crystal" }.All(id => Gained(item, id) == 0), kind + " tells exactly what came back");
        }
        CallOff();
        Require(p.S.History.Items.Count == 0 && Save(p.S)[4] < 38, "nothing is written while switched off");

        p.Remembering = true;
        p.Reopen();
        byte[] view = IslandSnapshotCodec.EncodeView(p.S);
        Require(view[4] == 38 && IslandSnapshotCodec.DecodeView(view).History.Enabled && Save(p.S)[4] < 38, "an empty history is not saved");
        CallOff();
        Paid(EconomyHistory.Upgrade, "BLD_004", p.Of("BLD_004").Level + 1);

        p.S.Research.Levels["TEC_014"] = 1;
        p.Send(Specializations.Endpoint, p.Of("BLD_004").Id, "spec=BLD_004_output");
        p.Send(Specializations.Endpoint, p.Of("BLD_004").Id, "spec=BLD_004_buffer");
        Fill();
        p.Send(Specializations.CancelEndpoint, p.Of("BLD_004").Id);
        Paid(EconomyHistory.Specialize, "BLD_004_buffer", 0);

        var a = p.S.Dragon("a");
        (a.Level, a.Age) = (20, AgeStage.Adult);
        var form = Evolution.Nodes[0];
        Fill();
        p.Send(Evolution.StartEndpoint, "a", "node=" + form.Id);
        Fill();
        p.Send(Evolution.CancelEndpoint, "a");
        Paid(EconomyHistory.Evolve, form.Id, 0);

        byte[] save = Save(p.S);
        Require(save[4] == 38 && save.SequenceEqual(Save(IslandSnapshotCodec.Decode(save))), "save v38");
        long first = p.Now;
        p.At(first + EconomyHistory.Keep - 1);
        Require(p.S.History.Items.Count == 3, "kept for thirty days");
        p.Remembering = false;
        p.Reopen();
        p.At(first + EconomyHistory.Keep);
        Require(p.S.History.Items.Count == 0 && Save(p.S)[4] < 38, "then forgotten, also while switched off");
        p.S.History.Enabled = true;
        for (int i = 0; i < EconomyHistory.Max + 5; i++) p.S.History.Refund(p.Now + i, EconomyHistory.Build, "BLD_004", 1, new[] { ("gold", 1L) });
        Require(p.S.History.Items.Count == EconomyHistory.Max && p.S.History.Items[0].At == p.Now + 5, "the oldest makes room");
        p.S.History.Refund(p.Now, EconomyHistory.Build, "BLD_004", 1, new[] { ("gold", 0L) });
        Require(p.S.History.Items.Count == EconomyHistory.Max, "a refund of nothing is no event");
        Console.WriteLine("PASS refund history");
    }

    /// <summary>Milestones of each dragon, kept with their own time, and gone with the dragon.</summary>
    static void Reminded(string directory)
    {
        using var p = new Player(directory, Start);
        p.Reopen();
        Prepare(p.S, Start);
        p.Send(DragonHerd.FavoriteEndpoint, "b", "on=1");
        p.S.Memories.Win(new[] { "a" }, p.Now);
        Require(p.S.Memories.IsEmpty && Save(p.S)[4] < 40, "nothing is written while switched off");

        p.Reminiscing = true;
        p.Reopen();
        Require(IslandSnapshotCodec.EncodeView(p.S)[4] == 40 && Save(p.S)[4] < 40, "only the view tells it is open");
        var log = p.S.Memories;
        var a = p.S.Dragon("a");
        for (int i = 0; i < 12; i++) log.Win(new[] { "a", "b" }, p.Now + i);
        Require(log.Won["a"] == 12 && string.Join(",", log.Items.FindAll(m => m.DragonId == "a").ConvertAll(m => m.Count)) == "1,10", "first and tenth win");
        a.Level = 23;
        log.Rise(a, 9, p.Now + 20);
        log.Rise(a, 22, p.Now + 21);
        Require(log.Items.FindAll(m => m.Kind == DragonMemories.Level).Count == 1 && log.Items[^1].Count == 20, "only the highest ten it passed");
        log.Grow(a, p.Now + 5);
        Require(log.Items[^1].Kind == DragonMemories.Level && log.Items.Exists(m => m.Kind == DragonMemories.Grown), "a late note goes to its own time");
        var child = new DragonState { Id = "kid", SpeciesId = "DRG_002", ParentIds = new[] { "a", "gone" } };
        log.Hatch(p.S, child, p.Now + 30);
        log.Hatch(p.S, child, p.Now + 31);
        Require(log.Items.FindAll(m => m.Kind == DragonMemories.Child).Count == 1, "the first child only");
        for (int i = 0; i < 40; i++) log.Grow(a, p.Now + 40 + i);
        Require(log.Items.FindAll(m => m.DragonId == "a").Count == DragonMemories.PerDragon, "at most twenty");

        p.Send(DragonHerd.FavoriteEndpoint, "b", "on=0");
        p.Reopen();
        byte[] save = Save(p.S);
        Require(save[4] == 40 && save.SequenceEqual(Save(IslandSnapshotCodec.Decode(save))), "save v40");
        var seen = IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(p.S)).Memories;
        Require(seen.Enabled && seen.Won["b"] == 12 && seen.Items.Count == p.S.Memories.Items.Count, "sent to the player");

        // A youngster that grows up while nobody is looking keeps the moment it happened.
        var young = p.S.Dragon("b");
        young.Age = AgeStage.Baby;
        young.Task = null;
        young.Growth = null;
        DemoGrowth.Begin(young, p.Now);
        p.At(p.Now + 3 * 86400);
        var grown = p.S.Memories.Items.Find(m => m.DragonId == "b" && m.Kind == DragonMemories.Grown);
        Require(p.S.Dragon("b").Age == AgeStage.Adult && grown != null && grown.At < p.Now - 86400, "grown at its own time");

        p.S.Account.RepresentativeDragonId = "a";
        p.Send(DragonHerd.ReleaseEndpoint, "b");
        Require(!p.S.Memories.Won.ContainsKey("b") && !p.S.Memories.Items.Exists(m => m.DragonId == "b"), "a released dragon takes its memories along");
        Console.WriteLine("PASS dragon memories");
    }

    /// <summary>Two saved loadouts per dragon: saving changes nothing in use, applying swaps every slot at once.</summary>
    static void Packed(string directory)
    {
        using var p = new Player(directory, Start);
        p.Reopen();
        Prepare(p.S, Start);
        var a = p.S.Dragon("a");
        a.Level = 10;
        a.Skills.Clear();
        foreach (string id in new[] { "SKL_001", "SKL_002", "SKL_003" }) a.Skills.Add(new DragonSkill { Id = id, Level = 1, Slot = a.Skills.Count + 1 });
        string Slots() => string.Join(",", Enumerable.Range(1, 5).Select(n => p.S.Dragon("a").Skills.Find(k => k.Slot == n)?.Id ?? "-"));
        void Store(string payload, string error = null) => p.Send(SkillTemplates.SaveEndpoint, "a", payload, error);
        void Wear(string payload, string error = null) => p.Send(SkillTemplates.ApplyEndpoint, "a", payload, error);
        Store("template=combat&skill_ids=SKL_001,SKL_002,", "FEATURE_LOCKED");
        Require(Save(p.S)[4] < 39, "nothing is written while switched off");

        p.Send(DragonHerd.FavoriteEndpoint, "b", "on=1"); // an accepted command writes the island down

        p.Packing = true;
        p.Reopen();
        Require(IslandSnapshotCodec.EncodeView(p.S)[4] == 39 && Save(p.S)[4] < 39, "only the view tells it is open");
        Wear("template=combat", "TARGET_INVALID"); // never saved
        Store("template=other&skill_ids=SKL_001,,", "TARGET_INVALID");
        Store("template=combat", "TARGET_INVALID");
        Store("template=combat&skill_ids=,,", "TARGET_INVALID");
        Store("template=combat&skill_ids=SKL_001,,,", "SLOT_CAP");
        Store("template=combat&skill_ids=SKL_009,,", "SKILL_NOT_LEARNED");
        Store("template=combat&skill_ids=SKL_001,SKL_001,", "DUPLICATE_SKILL");
        p.Send(SkillTemplates.SaveEndpoint, "nobody", "template=combat&skill_ids=SKL_001", "NOT_OWNED");
        Store("template=combat&skill_ids=SKL_003,,SKL_001");
        Store("template=work&skill_ids=SKL_002,,");
        Require(Slots() == "SKL_001,SKL_002,SKL_003,-,-", "saving leaves the slots in use alone");
        p.Reopen();
        byte[] save = Save(p.S);
        Require(save[4] == 39 && save.SequenceEqual(Save(IslandSnapshotCodec.Decode(save))), "save v39");
        Require(IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(p.S)).SkillSets.Items.Count == 2, "sent to the player");

        Wear("template=combat&x=1", "TARGET_INVALID");
        Wear("template=combat");
        Require(Slots() == "SKL_003,-,SKL_001,-,-", "every slot at once");
        p.S.Dragon("a").Level = 25; // a slot opened since
        Wear("template=work");
        Require(Slots() == "SKL_002,-,-,-,-", "new slots stay empty");
        p.S.Dragon("a").Task = new DragonTask { Kind = "expedition", EndAt = p.Now + 60 };
        Wear("template=combat", "DRAGON_BUSY");
        Require(Slots() == "SKL_002,-,-,-,-", "a refusal changes nothing");
        p.S.Dragon("a").Task = null;

        p.S.Dragon("c").Skills.Add(new DragonSkill { Id = "SKL_001", Level = 1 });
        p.Send(SkillTemplates.SaveEndpoint, "c", "template=work&skill_ids=SKL_001");
        Require(p.S.SkillSets.Items.Count == 3, "each dragon has its own");
        p.S.Account.RepresentativeDragonId = "a";
        p.Send(DragonHerd.ReleaseEndpoint, "c");
        Require(p.S.SkillSets.Items.Count == 2, "a released dragon takes its sets along");
        p.Packing = false;
        p.Reopen();
        Wear("template=combat", "FEATURE_LOCKED");
        Require(p.S.SkillSets.Items.Count == 2, "kept while switched off");
        Console.WriteLine("PASS skill sets");
    }

    /// <summary>Elemental statuses and reactions: only when switched on, and each one does what its data says.</summary>
    static void Reacted(string directory)
    {
        using var p = new Player(directory, Start);
        p.Reopen();
        Prepare(p.S, Start);
        string[] ids = { "a", "b", "c" };
        foreach (var d in p.S.Dragons) { d.Level = 40; d.Form = null; }
        BattleOutcome Fight(uint seed, string stage, params string[] elements)
        {
            for (int i = 0; i < 3; i++) p.S.Dragon(ids[i]).ElementPrimary = elements[i];
            var fight = new BattleOutcome { StageId = stage };
            fight.Team.AddRange(ids);
            Require(new DemoBattle(fight, P1Rules.Default, seed).Run(p.S, P1Rules.Default.Pve.Get(stage), ids.Concat(new string[2]).ToArray(), PvePresenter.Tactics[0]), "runs");
            return fight;
        }
        static bool Marked(BattleEvent e) => e.SkillId != null && (e.SkillId.StartsWith("STS_") || e.SkillId.StartsWith("REA_"));
        static string Text(BattleOutcome o) => string.Join("\n", o.Log.Select(e => $"{e.Tick} {e.Actor} {e.EnemyActorIndex} {e.Target} {e.EnemyIndex} {e.SkillId} {e.Amount} {e.Crit} {e.Cast} {e.Defeat}"));
        Require(!Fight(1u, "PVE_020", "fire", "water", "ice").Log.Exists(Marked) && !p.S.StatusesEnabled, "nothing while switched off");

        p.Reacting = true;
        p.Reopen();
        Prepare(p.S, Start);
        foreach (var d in p.S.Dragons) { d.Level = 40; d.Form = null; }
        using var view = new MemoryStream();
        p.Reply.Write(view);
        view.Position = 0;
        Require(p.S.StatusesEnabled && IslandReply.Read(view).State.StatusesEnabled && Save(p.S)[4] < 36, "told to the player, never saved");

        var seen = new HashSet<string>();
        string[][] teams = { new[] { "water", "lightning", "ice" }, new[] { "fire", "wind", "wood" }, new[] { "light", "dark", "earth" } };
        for (uint seed = 1; seed <= 40; seed++)
            foreach (string stage in new[] { "PVE_012", "PVE_020" })
                foreach (var team in teams)
                {
                    var fight = Fight(seed, stage, team);
                    if (seed == 1) Require(Text(fight) == Text(Fight(seed, stage, team)), "the same seed plays the same battle");
                    var wet = new Dictionary<string, int>();
                    var last = new Dictionary<string, int>();
                    var frozen = new Dictionary<string, int>();
                    string Unit(string id, int slot) => id == "enemy" ? "enemy" + slot : id;
                    foreach (var e in fight.Log)
                    {
                        string from = Unit(e.Actor, e.EnemyActorIndex), to = Unit(e.Target, e.EnemyIndex);
                        if (e.SkillId == "STS_001" && !e.Cast)
                        {
                            long max = e.Target == "enemy" ? fight.EnemyMaxima[e.EnemyIndex] : fight.HpMax[e.Target];
                            Require(e.Amount <= Math.Max(1, max / 50), "burning takes two in a hundred");
                            seen.Add("burnt");
                            continue;
                        }
                        if (e.SkillId == "STS_008" && !e.Cast) { Require(e.Amount == 0, "a miss does nothing"); seen.Add("missed"); }
                        if (!Marked(e)) { Require(!frozen.TryGetValue(from, out int until) || e.Tick >= until || e.SkillId == "SKL_005" || e.SkillId == null && e.Cast, "a frozen one does not act"); continue; }
                        if (!e.Cast) continue;
                        seen.Add(e.SkillId);
                        if (e.SkillId == "STS_005") wet[to] = e.Tick;
                        if (!e.SkillId.StartsWith("REA_")) continue;
                        Require(!last.TryGetValue(to, out int before) || e.Tick - before >= 20, "one reaction on a target every two seconds");
                        last[to] = e.Tick;
                        if (e.SkillId is "REA_001" or "REA_002") Require(wet.TryGetValue(to, out int at) && e.Tick - at < 40, "only on a wet target");
                        if (e.SkillId == "REA_002") { frozen[to] = e.Tick + 10; wet.Remove(to); }
                    }
                }
        Require(seen.SetEquals(new[] { "STS_001", "STS_004", "STS_005", "STS_006", "STS_008", "STS_009", "REA_001", "REA_002", "REA_003", "REA_005", "REA_006", "burnt", "missed" }),
            "all of them happen: " + string.Join(" ", seen.OrderBy(x => x)));

        p.Reacting = false;
        p.Reopen();
        Console.WriteLine("PASS elemental statuses and reactions");
    }

    /// <summary>Layouts: the same buildings, roads and decorations stand elsewhere, nothing is lost or copied, one switch a day.</summary>
    static void Arranged(string directory)
    {
        using var p = new Player(directory, Start) { Arranging = true, Decorations = true };
        p.Reopen();
        Prepare(p.S, Start);
        void Save(string slot, string error = null) => p.Send(Layouts.SaveEndpoint, slot, null, error);
        void Use(string slot, string error = null) => p.Send(Layouts.ActivateEndpoint, slot, null, error);
        Save("2", "FEATURE_LOCKED"); // the first journey comes first
        p.S.Account.TutorialFlags.Add(Obstacles.OpenFlag);
        p.S.Account.TutorialFlags.Add(JourneyPresenter.Paved);
        p.At(Start + 1);
        p.S.Wild.Items.Clear();
        p.S.Wild.NextSpawnAt = p.Now + 100000 * Hour;
        p.S.Balances["gold"] = 100000;
        p.S.Account.HqLevel = 15;
        foreach (string bad in new[] { null, "", "0", "1", "6", "22" }) { Save(bad, "TARGET_INVALID"); Use(bad, "TARGET_INVALID"); }
        Save("4", "HQ_LOCKED");
        Use("2", "TARGET_INVALID"); // empty

        bool Free(int size, int x, int y) => CatalogPresenter.PlaceBlock(p.S, BuildingCatalog.P1, size, x, y, WingsToLight.Core.Text.Lang.Vi) == null;
        (int X, int Y) Spot(int size)
        {
            for (int x = p.S.Land.Min; x < p.S.Land.Max; x++)
                for (int y = p.S.Land.Min; y < p.S.Land.Max; y++)
                    if (Free(size, x, y)) return (x, y);
            throw new InvalidOperationException("no room");
        }
        string Look() => string.Join(" ", p.S.Buildings.Select(b => $"{b.Id}@{b.X},{b.Y}/{b.Rotation}").Concat(p.S.Roads.Tiles.Select(t => $"{t.Key}={t.Value}").Order())
            .Concat(p.S.Decor.Items.Select(d => $"{d.Value.TypeId}@{d.Value.X},{d.Value.Y}/{p.S.Decor.Turns.GetValueOrDefault(d.Key)}").Order()));
        int Pieces() => p.S.Decor.Items.Count + p.S.Decor.Stored.Values.Sum();
        int Cells() => p.S.Roads.Tiles.Count + p.S.Roads.Stored.Sum();

        var at = Spot(1);
        p.Send(Roads.PlaceEndpoint, null, $"{at.X},{at.Y}");
        at = Spot(2);
        p.Send(Decorations.PlaceEndpoint, "DEC_004", $"x={at.X}&y={at.Y}&rot=90");
        var pit = p.Of("BLD_001");
        p.Send(IslandLayout.MoveEndpoint, pit.Id, $"x={pit.X}&y={pit.Y}&rot=180");
        long gold = p.S.Balance("gold");
        string first = Look();
        Save("2");
        Require(p.S.Layouts.Plans.ContainsKey("2") && Look() == first, "saving moves nothing");

        // Rearrange the island in use: it is layout 1, the drawing in 2 stays.
        var farm = p.Of("BLD_004");
        at = Spot(3);
        p.Send(IslandLayout.MoveEndpoint, farm.Id, $"x={at.X}&y={at.Y}&rot=90");
        p.Send(IslandLayout.MoveEndpoint, pit.Id, $"x={pit.X}&y={pit.Y}&rot=0");
        at = Spot(1);
        p.Send(Roads.PlaceEndpoint, null, $"{at.X},{at.Y}");
        gold = p.S.Balance("gold");
        string second = Look();
        int cells = Cells(), pieces = Pieces(), buildings = p.S.Buildings.Count;
        Use("2");
        Require(Look() == first && Cells() == cells && Pieces() == pieces && p.S.Roads.Stored.Sum() == 1, "back to the first arrangement, the extra road is kept");
        Require(p.S.Layouts.Active == 2 && p.S.Layouts.Plans.Keys.Single() == "1" && p.S.Balance("gold") == gold, "one in use, for free");
        Use("1", "LAYOUT_COOLDOWN");
        p.Reopen();
        Require(Look() == first && p.S.Layouts.Active == 2, "survives a restart");
        p.At(p.S.Layouts.SwitchedAt + Layouts.Cooldown - 1);
        Use("1", "LAYOUT_COOLDOWN");

        // A rock where the farm stood, and a building the drawing has never heard of.
        var known = p.S.Layouts.Plans["1"];
        int home = known.Buildings[farm.Id], mill = known.Buildings[p.Of("BLD_005").Id];
        known.Buildings.Remove(p.Of("BLD_005").Id);
        p.S.Wild.Items["rock"] = new Obstacle { TypeId = ObstacleCatalog.All[0].Id, X = home / 64, Y = home % 64 };
        p.At(p.S.Layouts.SwitchedAt + Layouts.Cooldown);
        Use("1");
        farm = p.Of("BLD_004");
        Require((farm.X, farm.Y) != (home / 64, home % 64) && Math.Abs(farm.X - home / 64) <= 4 && Math.Abs(farm.Y - home % 64) <= 4, "the farm stands beside the rock");
        foreach (var b in p.S.Buildings)
            Require(CatalogPresenter.PlaceBlock(p.S, BuildingCatalog.P1, BuildingCatalog.P1.Get(b.TypeId).Footprint, b.X, b.Y, WingsToLight.Core.Text.Lang.Vi, b.Id) == null, b.Id + " stands on free ground");
        Require(p.S.Buildings.Count == buildings && Cells() == cells && Pieces() == pieces && p.S.Balance("gold") == gold, "nothing lost, copied or paid");

        // Editing a drawing: the island stays, buildings and rocks block, a road underneath leaves the drawing.
        void Edit(string slot, string id, int x, int y, string error = null) => p.Send(Layouts.EditEndpoint, slot, $"building={id}&x={x}&y={y}", error);
        string now = Look();
        var drawing = p.S.Layouts.Plans["2"];
        string mine = p.Of("BLD_005").Id;
        int other = drawing.Buildings[farm.Id];
        Edit("1", farm.Id, 20, 20, "TARGET_INVALID"); // in use
        Edit("3", farm.Id, 20, 20, "TARGET_INVALID"); // empty
        Edit("2", "nobody", 20, 20, "NOT_OWNED");
        Edit("2", farm.Id, 0, 0, "CELL_OCCUPIED"); // outside the open land
        Edit("2", farm.Id, 64, 20, "TARGET_INVALID");
        Edit("2", mine, other / 64, other % 64, "CELL_OCCUPIED");
        Edit("2", farm.Id, home / 64, home % 64, "CELL_OCCUPIED"); // the rock
        foreach (string bad in new[] { null, "", "building=" + farm.Id, $"building={farm.Id}&x=-1&y=3", $"x=1&y=2&building={farm.Id}" })
            p.Send(Layouts.EditEndpoint, "2", bad, "TARGET_INVALID");
        int roads = Convert.FromBase64String(drawing.Roads).Length / 3;
        Require(roads > 0, "the drawing has a road");
        byte[] tile = Convert.FromBase64String(drawing.Roads);
        drawing.Turns.Clear();
        foreach (var b in p.S.Buildings.Where(b => b.Id != farm.Id)) // clear the way, only in the drawing
            if (drawing.Buildings.TryGetValue(b.Id, out int c) && Math.Abs(c / 64 - tile[0]) < 8 && Math.Abs(c % 64 - tile[1]) < 8) drawing.Buildings.Remove(b.Id);
        Edit("2", farm.Id, tile[0], tile[1]);
        Require(drawing.Buildings[farm.Id] == tile[0] * 64 + tile[1] && Convert.FromBase64String(drawing.Roads).Length / 3 < roads, "drawn there, over the road");
        void Change(string payload, string error = null) => p.Send(Layouts.EditEndpoint, "2", payload, error);
        int Drawn() => Convert.FromBase64String(drawing.Roads).Length / 3;
        string At(int dx, int dy) => $"{p.S.Land.Min + 20 + dx},{p.S.Land.Min + 20 + dy}";
        string Piece(string type, int dx, int dy) => $"decor={type}&x={p.S.Land.Min + 20 + dx}&y={p.S.Land.Min + 20 + dy}";
        p.S.Wild.Items.Clear();
        drawing.Buildings.Clear();
        drawing.Decor.Clear();
        drawing.Roads = "";
        Change($"building={farm.Id}&x={tile[0]}&y={tile[1]}");
        Require(cells == 2 && pieces == 1, "two roads and one decoration are owned");
        Change($"road={At(1, 1)}&on=1");
        Change($"road={At(1, 1)}&on=1", "CELL_OCCUPIED");
        Change($"road={At(1, 2)};{At(1, 3)}&on=1", "INSUFFICIENT");
        Require(Drawn() == 1, "all or nothing");
        Change($"road={At(1, 2)}&on=0", "NOT_OWNED");
        Change($"road={At(1, 2)}&on=1");
        Change($"road={At(1, 2)}&on=0");
        foreach (string bad in new[] { "road=&on=1", $"road={At(1, 2)}&on=2", $"road={At(1, 2)}", "decor=DEC_999&x=20&y=20", "decor=DEC_004&x=20" }) Change(bad, "TARGET_INVALID");
        Change($"road={tile[0]},{tile[1]}&on=1", "CELL_OCCUPIED"); // the farm
        Change(Piece("DEC_004", 0, 1), "CELL_OCCUPIED"); // the road
        Change(Piece("DEC_004", 4, 4));
        Change(Piece("DEC_004", 8, 8), "INSUFFICIENT");
        Change(Piece("DEC_005", 8, 8), "INSUFFICIENT"); // never bought
        Change($"road={At(4, 4)}&on=1", "CELL_OCCUPIED");
        Change(Piece("", 4, 4));
        Change(Piece("", 4, 4), "NOT_OWNED");
        Change(Piece("DEC_004", 8, 8));
        Require(Look() == now && Cells() == cells && Pieces() == pieces, "the island itself did not move");
        p.Reopen();
        farm = p.Of("BLD_004");
        p.At(p.S.Layouts.SwitchedAt + Layouts.Cooldown);
        Use("2");
        farm = p.Of("BLD_004");
        Require((farm.X, farm.Y) == (tile[0], tile[1]) && p.S.Buildings.Count == buildings && Cells() == cells && Pieces() == pieces, "used as edited, nothing lost");
        Require(p.S.Roads.Covers(p.S.Land.Min + 21, p.S.Land.Min + 21) && p.S.Roads.Tiles.Count == 1 && p.S.Decor.Items.Values.Single().X == p.S.Land.Min + 28, "roads and decorations as drawn");
        Use("1", "LAYOUT_COOLDOWN");

        p.Arranging = false;
        p.Reopen();
        p.At(p.Now + Layouts.Cooldown);
        Use("1", "FEATURE_LOCKED");
        Save("3", "FEATURE_LOCKED");
        Require(p.S.Layouts.Plans.ContainsKey("1"), "drawings are kept while the feature is off");
        Console.WriteLine("PASS island layouts");
    }

    /// <summary>Bred dragons take after their parents within the budget of their rarity, and the player learns the rest by studying.</summary>
    static void Potentials(string directory)
    {
        using var p = new Player(directory, Start) { Genetics = true };
        p.Reopen();
        Prepare(p.S, Start);
        var (a, b, c) = (p.S.Dragon("a"), p.S.Dragon("b"), p.S.Dragon("c"));
        foreach (var d in p.S.Dragons) d.KnownGenes.Clear();
        Require(Genome.Stars(a, "production") == 3 && Genome.Stars(b, "build") == 4 && Genome.Stars(c, "cargo") == 4, "a founder has those of its species");

        var rules = P1Rules.Default;
        var dice = new Random(7);
        var sums = new double[8];
        const int Eggs = 20000;
        for (int i = 0; i < Eggs; i++)
        {
            var egg = new DemoInheritance(dice.Next, a, b, rules.Breed, true);
            Require(egg.Potential.All(v => v is >= 0 and <= 10) &&
                egg.Potential.Sum() <= DemoInheritanceCatalog.Budgets[SpeciesCatalog.RarityIndex(egg.Rarity)], "within the budget");
            for (int j = 0; j < 8; j++) sums[j] += egg.Potential[j];
        }
        // Parents average 5 for health and 3.5 for attack. The budget only trims, and from the highest first.
        Require(Math.Abs(sums[0] / Eggs - 5) < 0.35 && Math.Abs(sums[1] / Eggs - 3.5) < 0.15 && sums[4] > sums[0], "around the average of the parents");
        Require(new DemoInheritance(dice.Next, a, b, rules.Breed).Potential == null, "none without the server flag");

        var child = new DemoInheritance(dice.Next, a, b, rules.Breed, true);
        child.Reveal(c);
        c.Skills.Clear();
        int own = child.Potential[5];
        Require(Workforce.BonusOf(p.S, c) == Math.Min(5000, 1000 * (1 + new[] { 2, 4, 6, 8 }.Count(most => own > most))), "it works with its own stars");
        var battle = new DemoBattle(new BattleOutcome(), rules, 1);
        int health = battle.FormationStats(p.S, c).hp;
        child.Potential[0] = child.Potential[0] > 5 ? 0 : 10;
        Require(battle.FormationStats(p.S, c).hp != health, "it fights with its own health");

        p.At(Start + 1);
        Require(a.KnownGenes.Count(g => int.TryParse(g.Value, out _)) == 8 && !a.KnownGenes.ContainsKey("horn"), "nothing about a grown founder's potentials is secret");
        Require(c.KnownGenes["hp"] == child.Potential[0].ToString() && !c.KnownGenes.ContainsKey("production"), "a grown child shows the four of combat");
        string hint = c.KnownGenes["production" + Genome.RangeMark];
        int[] ends = Array.ConvertAll(hint.Split('-'), int.Parse);
        Require(ends[0] >= 0 && ends[1] <= 10 && ends[1] - ends[0] == Genome.RangeWidth && ends[0] <= own && own <= ends[1], $"{hint} holds {own}");
        Require(!c.KnownGenes.ContainsKey("hp" + Genome.RangeMark) && !a.KnownGenes.Keys.Any(g => g.EndsWith(Genome.RangeMark)), "no range beside the exact number");
        string[] tempers = { Genome.Calm, Genome.Mixed, Genome.Active };
        Require(new[] { a, b, c }.All(d => DemoInheritanceCatalog.Tempers.All(g => tempers.Contains(d.KnownGenes[g]))), "each has a personality");
        var born = (c.ParentIds, activity: c.KnownGenes["activity"], a: a.KnownGenes["activity"], b: b.KnownGenes["activity"]);
        c.ParentIds = new[] { a.Id, b.Id };
        foreach (var (left, right, only) in new[] { (Genome.Calm, Genome.Calm, Genome.Calm), (Genome.Active, Genome.Active, Genome.Active), (Genome.Active, Genome.Calm, Genome.Mixed) })
        {
            (a.KnownGenes["activity"], b.KnownGenes["activity"]) = (left, right);
            c.KnownGenes.Remove("activity");
            p.At(Start + 1);
            Require(c.KnownGenes["activity"] == only, $"{left} and {right} have {only} children");
        }
        (c.ParentIds, c.KnownGenes["activity"], a.KnownGenes["activity"], b.KnownGenes["activity"]) = born;
        p.At(Start + 2);
        Require(c.KnownGenes["production" + Genome.RangeMark] == hint && c.KnownGenes["activity"] == born.activity, "drawn once");
        byte[] save = IslandSnapshotCodec.Encode(p.S);
        Require(save[4] == 17 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v17");
        var view = IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(p.S));
        Require(view.Genome.Enabled && view.Dragon("c").Inheritance == null && !view.Dragon("c").KnownGenes.ContainsKey("production"), "the client is not told");

        void Study(string id, string gene, string error = null) => p.Send(Genome.StudyEndpoint, id, "gene=" + gene, error);
        p.S.Balances["food"] = 100000;
        Study("c", "production", "FEATURE_LOCKED"); // the academy comes first
        p.S.Research.Levels["TEC_006"] = 1;
        Study("c", "hp", "TARGET_INVALID"); // known
        Study("c", "tail:3", "TARGET_INVALID");
        Study("c", "base_color:2", "TARGET_INVALID"); // both of its alleles show
        Study("x", "production", "NOT_OWNED");
        long food = p.S.Balance("food"), price = Genome.Price(1, 15);
        Require(Genome.Price(1, 1) == 200 && price > 200 && Genome.Price(2, 1) == 400, "prices");
        p.S.Balances["food"] = price - 1;
        Study("c", "production", "INSUFFICIENT");
        p.S.Balances["food"] = food;
        Study("c", "production");
        Require(p.S.Balance("food") == food - price, "paid once");
        Study("c", "build", "BUSY");
        Study("a", "horn"); // each dragon has its own study
        Study("b", "horn");
        p.Send(DragonHerd.ReleaseEndpoint, "b"); // the study goes with the dragon; it used to stay and break the save
        Require(p.S.Genome.Studies.Count == 2 && p.S.AnyDragon("b") == null, "nobody studies a dragon that has left");
        p.At(p.Now + 599);
        Require(!c.KnownGenes.ContainsKey("production"), "not yet");
        p.Genetics = false;
        p.Now += 1;
        p.Reopen();
        (a, c) = (p.S.Dragon("a"), p.S.Dragon("c"));
        Require(c.KnownGenes["production"] == own.ToString() && !c.KnownGenes.ContainsKey("production" + Genome.RangeMark) && a.KnownGenes.ContainsKey("horn") && p.S.Genome.Studies.Count == 0, "a running study ends with the flag off");
        Study("c", "build", "FEATURE_LOCKED");
        p.Genetics = true;
        p.Reopen();
        (a, c) = (p.S.Dragon("a"), p.S.Dragon("c"));

        string look = DemoInheritanceCatalog.Appearance.First(g => !g.codominant && c.KnownGenes[g.id] == g.first).id;
        Study("c", look + Genome.HiddenMark, "FEATURE_LOCKED");
        p.S.Research.Levels["TEC_017"] = 1;
        food = p.S.Balance("food");
        Study("c", look + Genome.HiddenMark);
        Require(food - p.S.Balance("food") == 2 * price, "the second level costs twice as much");
        p.At(p.Now + 1200);
        Require(c.KnownGenes[look + Genome.HiddenMark] is "standard" or "variant", "the allele it hides");
        Study("c", look + Genome.HiddenMark, "TARGET_INVALID");

        Require(!c.KnownGenes.ContainsKey("build"), "still a secret");
        p.S.Research.Levels["TEC_026"] = 1;
        p.At(p.Now + 1);
        Require(DemoInheritanceCatalog.Potentials.All(c.KnownGenes.ContainsKey), "potential analysis opens all eight");

        var hiding = DemoInheritanceCatalog.Appearance.Where(g => !g.codominant && c.KnownGenes[g.id] == g.first && g.id != look).ToArray();
        Require(hiding.Length > 0 && hiding.All(g => !c.KnownGenes.ContainsKey(g.id + Genome.HiddenMark)), "looks still hide something");
        p.S.Research.Levels["TEC_044"] = 1;
        p.At(p.Now + 1);
        Require(hiding.All(g => c.KnownGenes[g.id + Genome.HiddenMark] == DemoInheritance.Hidden(c, g.id)), "a complete genome hides nothing");
        Require(DemoInheritanceCatalog.Appearance.All(g => a.KnownGenes[g.id] == DemoInheritance.Look(a, g.id)), "nor does a founder");
        Require(p.S.Dragons.Where(d => d.Age == AgeStage.Adult).All(d => !DemoInheritanceCatalog.Appearance.Any(g => g.codominant && d.KnownGenes.ContainsKey(g.id + Genome.HiddenMark))), "a codominant look hides nothing");
    }

    static byte[] Save(IslandState s)
    {
        bool feeding = s.Feeding.Enabled;
        s.Feeding.Enabled = true;
        byte[] save = IslandSnapshotCodec.Encode(s);
        s.Feeding.Enabled = feeding;
        return save;
    }

    /// <summary>The herd eats by itself: at the same second whether or not anyone watches, and never from the reserve.</summary>
    static void Meals(string directory)
    {
        Player Begin(string name)
        {
            var p = new Player(Path.Combine(directory, name), Start);
            Prepare(p.S, Start);
            p.S.Feeding.Enabled = true;
            return p;
        }
        void Set(Player p, string payload, string error = null) => p.Send(AutoFeed.Endpoint, null, payload, error);
        string Herd(Player p) => p.S.Balance("food") + " " + string.Join(" ", p.S.Dragons.Select(d => $"{d.Id}:{d.Satiety}/{d.Energy}/{d.Health}"));

        // An idle dragon loses a point an hour: hungry at 24 after 76 hours, then eats 51 points of 3 food.
        using (var p = Begin("Một lần"))
        {
            p.S.Buildings.RemoveAll(b => b.TypeId == BuildingCatalog.Warehouse);
            long reserve = AutoFeed.Reserve(p.S);
            Require(reserve == P1Rules.Default.ProtectionBase["food"] / 5, "a fifth of the protected food");
            p.S.Balances["food"] = 10000 + reserve;
            p.At(Start + 75 * Hour);
            Require(p.S.Dragons.All(d => d.Satiety == 25) && p.S.Balance("food") == 10000 + reserve, "not hungry yet: " + Herd(p));
            p.At(Start + 76 * Hour);
            Require(p.S.Dragons.All(d => d.Satiety == 75) && p.S.Balance("food") == 10000 + reserve - 3 * 51 * 3, "fed: " + Herd(p));
            Require(IslandSnapshotCodec.Encode(p.S)[4] == 2, "the usual settings keep the save version");

            // Short of food: the starving one first, then the working one, and the reserve stays.
            p.S.Balances["food"] = reserve + 200;
            DemoGrowth.SetSatiety(p.S.Dragon("a"), 20);
            DemoGrowth.SetSatiety(p.S.Dragon("b"), 9);
            DemoGrowth.SetSatiety(p.S.Dragon("c"), 100);
            p.At(p.Now + 1);
            Require(p.S.Dragon("b").Satiety == 75 && p.S.Dragon("a").Satiety == 20 && p.S.Balance("food") == reserve + 2, "starving first: " + Herd(p));
            p.At(p.Now + 30 * Hour);
            Require(p.S.Dragon("a").Satiety == 0 && p.S.Balance("food") == reserve + 2, "never the reserve: " + Herd(p));
            p.S.Balances["food"] += 1000;
            p.At(p.Now + 1);
            Require(p.S.Dragon("a").Satiety == 75, "eats as soon as there is food");
            p.S.Dragon("a").Growth = null;
            DemoGrowth.SetSatiety(p.S.Dragon("a"), 5);
            p.At(p.Now + 1); // a dragon outside the growth clock never gets hungry by itself
            Require(p.S.Dragon("a").Satiety == 5, "untracked");
        }

        using (var p = Begin("Cài đặt"))
        {
            foreach (string bad in new[] { null, "", "enabled=1", "enabled=2&below=25&to=75", "enabled=1&below=9&to=75", "enabled=1&below=51&to=75",
                "enabled=1&below=25&to=49", "enabled=1&below=25&to=101", "enabled=1&below=50&to=50", "enabled=1&below=-25&to=75", "below=25&enabled=1&to=75" })
                Set(p, bad, "INVALID_QUANTITY");
            Set(p, "enabled=1&below=50&to=100");
            p.Reopen();
            Require((p.S.Feeding.Enabled, p.S.Feeding.Below, p.S.Feeding.To) == (true, 50, 100), "kept");
            byte[] save = IslandSnapshotCodec.Encode(p.S);
            Require(save[4] == 10 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v10");
            p.At(Start + 51 * Hour);
            Require(p.S.Dragons.All(d => d.Satiety == 100), "own numbers: " + Herd(p));
            Set(p, "enabled=0&below=25&to=75");
            p.At(p.Now + 90 * Hour);
            Require(p.S.Dragons.All(d => d.Satiety == 10), "switched off: " + Herd(p));
        }

        // Ten working days: many visits and one visit end the same, and nobody ever works hungry.
        string Ten(string name, long step)
        {
            using var p = Begin(name);
            foreach (string type in new[] { "BLD_004", "BLD_005" }) p.Of(type).BufferCap = 1_000_000;
            p.Assign("a", p.Of("BLD_004").Id);
            p.Assign("b", p.Of("BLD_005").Id);
            for (long end = Start + 240 * Hour; p.Now < end;)
            {
                p.At(Math.Min(end, p.Now + step));
                Require(p.S.Dragons.All(d => d.Satiety >= 25), "hungry with food in store: " + Herd(p));
            }
            return Herd(p) + " " + string.Join(" ", p.S.Work.Posts.Values.Select(x => x.DragonId + x.Bonus)) + " " + BuildingPresenter.BufferNow(p.Of("BLD_004"), p.Now);
        }
        string away = Ten("Mười ngày, đi vắng", 240 * Hour), watching = Ten("Mười ngày, ngồi xem", 1201);
        Require(away == watching, away + " is not " + watching);
    }

    static void Herd(string directory)
    {
        using var p = new Player(directory, Start);
        Prepare(p.S, Start);
        void Release(string dragon, string error = null) => p.Send(DragonHerd.ReleaseEndpoint, dragon, null, error);
        void Represent(string dragon, string error = null) => p.Send(DragonHerd.RepresentEndpoint, dragon, null, error);
        p.S.Account.RepresentativeDragonId = null;
        p.S.Dragon("a").ParentIds = null;
        p.S.Dragon("b").ParentIds = new[] { "a", "c" };
        p.S.Dragon("b").Nickname = "Gió";
        p.S.Dragon("b").Level = 20;

        // The representative: once a day, and it cannot be let go.
        Release("a", "ROSTER_MOVE_BLOCKED");
        Represent("a", "TARGET_INVALID");
        Represent("nobody", "NOT_OWNED");
        Represent("b");
        Require(p.S.Account.RepresentativeDragonId == "b", "chosen");
        Represent("c", "NOT_READY");
        Release("b", "ROSTER_MOVE_BLOCKED");
        Release("a", "ROSTER_MOVE_BLOCKED"); // the first friend always stays
        p.At(Start + DragonHerd.RepresentWait);
        Represent("c");

        // Goodbye: the design's example, 1,800 food and 900 gold at era III.
        p.Of(BuildingCatalog.Hq).Level = p.S.Account.HqLevel = 10;
        Require(DragonHerd.Reward(p.S.Dragon("b"), 10) == (1800, 900), "design example");
        p.S.Dragon("b").Age = AgeStage.Baby;
        Require(DragonHerd.Reward(p.S.Dragon("b"), 10) == (900, 450), "young");
        p.S.Dragon("b").Age = AgeStage.Adult;
        DemoGrowth.SetSatiety(p.S.Dragon("b"), 100);
        p.Assign("b", p.Of("BLD_004").Id);
        Release("b", "DRAGON_BUSY");
        p.Send(Workforce.RestEndpoint, "b");
        p.S.Gear.Clear();
        p.S.Gear.Add(new GearState { Id = "g", DefId = "GEA_001", DragonId = "b" });
        p.S.Pve.LastLineup[0] = "b";
        long food = p.S.Balance("food"), gold = p.S.Balance("gold");
        Release("b");
        p.Reopen();
        Require(p.S.AnyDragon("b") == null && p.S.Balance("food") == food + 1800 && p.S.Balance("gold") == gold + 900, "reward");
        Require(p.S.Gear.Single().DragonId == null && p.S.Pve.LastLineup[0] == null, "gear back");
        var node = p.S.Lineage["b"];
        Require(node.Released && node.Name == "Gió" && node.ParentIds.SequenceEqual(new[] { "a", "c" }), "family tree remembers");
        Release("b", "NOT_OWNED");

        // A star guards a dragon, and is written only while there is one.
        void Star(string dragon, string on, string error = null) => p.Send(DragonHerd.FavoriteEndpoint, dragon, on, error);
        Star("nobody", "on=1", "NOT_OWNED");
        Star("c", "on=0", "TARGET_INVALID");
        Star("c", null, "TARGET_INVALID");
        Require(IslandSnapshotCodec.Encode(p.S)[4] < 33, "no star, old format");
        Star("c", "on=1");
        Star("c", "on=1", "TARGET_INVALID");
        p.Reopen();
        Require(p.S.Favorites.Single() == "c" && IslandSnapshotCodec.Encode(p.S)[4] == 33, "remembered");
        Require(IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(p.S)).Favorites.Contains("c"), "sent to the player");
        p.S.Account.RepresentativeDragonId = "a";
        Release("c", "ROSTER_MOVE_BLOCKED");
        Star("c", "on=0");
        Require(p.S.Favorites.Count == 0, "cleared");
        p.S.Account.RepresentativeDragonId = "c";

        // Tidying the mailbox never touches a gift still waiting.
        p.S.Mail.Clear();
        p.Send(Letters.TidyEndpoint, null, null, "NOT_READY");
        MailState Letter(string id, long? claimed) => new MailState
        {
            Id = id, Kind = "reward", CreatedAt = Start, ClaimedAt = claimed,
            Rewards = new[] { new QuestReward { Type = QuestReward.Kind.Resource, Id = "gold", Qty = 5 } }
        };
        p.S.Mail.Add(Letter("taken", Start));
        p.S.Mail.Add(Letter("waiting", null));
        p.Send(Letters.TidyEndpoint, null);
        Require(p.S.Mail.Single().Id == "waiting", "the gift stays");
        p.S.Mail.Clear();

        // From the 21st a day on, nothing is paid.
        DragonState New(string id)
        {
            var d = IslandSnapshotCodec.Decode(IslandSnapshotCodec.Encode(p.S)).Dragon("c");
            (d.Id, d.Level) = (id, 1);
            return d;
        }
        p.S.Quests.Daily[DragonHerd.ReleasedToday] = 19;
        p.S.Preserved.Add(New("d"));
        p.S.Preserved.Add(New("e"));
        food = p.S.Balance("food");
        Release("d"); // from the sanctuary
        Require(p.S.Balance("food") == food + 90, "the 20th pays");
        Release("e");
        Require(p.S.Balance("food") == food + 90 && p.S.Preserved.Count == 0, "the 21st does not");
    }

    static void Builders(string directory)
    {
        using var p = new Player(directory, Start);
        Prepare(p.S, Start);
        var S = p.S;
        string H = p.Of(BuildingCatalog.Hq).Id, F = p.Of("BLD_004").Id;
        foreach (string res in new[] { "gold", "food", "wood", "stone", "crystal" }) S.Balances[res] = 100000000;
        void Help(string dragon, string building, string error = null) => p.Send(Workforce.BuildEndpoint, building, "dragon=" + dragon, error);
        JobState Job() => p.S.BuildJobOn(H);

        Help("a", H, "JOB_FINISHED");
        p.Send(BuildingPresenter.UpgradeEndpoint, H);
        long alone = Job().EndAt - p.Now;
        Require(alone > 24 * Hour, "a long step");
        Help("nobody", H, "NOT_OWNED");
        Help("a", "nowhere", "NOT_OWNED");
        p.S.Dragon("a").Age = AgeStage.Baby;
        Help("a", H, "BIOLOGY_LOW");
        p.S.Dragon("a").Age = AgeStage.Juvenile;
        Require(Workforce.BuildBonusOf(p.S, p.S.Dragon("a")) == 1500, "young");
        p.S.Dragon("a").Age = AgeStage.Adult;

        // Three stars: 20% faster until tired after 13 h 20 min, then the builders alone (D04.22).
        Help("a", H);
        const long shift = 80 * Hour / 6;
        Require(p.S.Dragon("a").Task.EndAt == p.Now + shift && Job().EndAt == p.Now + alone - shift / 5, "20% for one shift");
        p.Assign("a", F, "DRAGON_BUSY");
        byte[] save = Save(p.S);
        Require(save[4] == 9 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v9");
        p.Reopen();

        // Called home at half: half the gain stays.
        p.At(p.Now + shift / 2);
        p.Send(Workforce.RestEndpoint, "a");
        Require(p.S.Work.Projects.Count == 0 && p.S.Dragon("a").Task == null && Math.Abs(Job().EndAt - (Start + alone - shift / 10)) <= 1, "gain kept");

        // The strongest rested dragon follows a tired one: b (four stars, 25%).
        long end = Job().EndAt;
        Help("c", H); // two stars, 15%
        long tired = p.S.Dragon("c").Task.EndAt, plan = Job().EndAt;
        Require(Math.Abs(end - plan - (tired - p.Now) * 15 / 100) <= 1, "two stars");
        DemoGrowth.SetSatiety(p.S.Dragon("b"), 100);
        p.At(tired);
        Require(p.S.Work.Projects[H].DragonId == "b" && p.S.Dragon("c").Task == null && Job().EndAt < plan, "next shift");

        // A cancelled step sends the dragon home.
        p.Send("UI_building_cancel", null, $"job_id={Job().Id}&preview_id=local");
        Require(p.S.Work.Projects.Count == 0 && p.S.Dragon("b").Task == null, "cancelled");

        // A short step: done 20% sooner, and the dragon is free that second.
        p.Of("BLD_004").Level = 5;
        p.Send(BuildingPresenter.UpgradeEndpoint, F);
        alone = p.S.BuildJobOn(F).EndAt - p.Now;
        p.S.Dragon("b").Energy = 100;
        DemoGrowth.SetSatiety(p.S.Dragon("b"), 100);
        Help("b", F);
        end = p.S.BuildJobOn(F).EndAt;
        Require(end - p.Now == (alone * 100 + 124) / 125, "25% faster");
        p.At(end - 1);
        Require(p.S.Dragon("b").Task != null, "still at it");
        p.At(end);
        Require(p.Of("BLD_004").Level == 6 && p.S.Dragon("b").Task == null && p.S.Work.Projects.Count == 0, "done together");
    }

    /// <summary>The island grows 32, 40, 48, 56, 64 (D03-Detail §1), the same in an absence, and never a fifth time.</summary>
    static void Expansion(string directory)
    {
        string Grown(string name, bool watch)
        {
            using var p = new Player(Path.Combine(directory, name), Start);
            Prepare(p.S, Start);
            p.S.Account.Uid = "land";
            p.S.Account.TutorialFlags.Add(Obstacles.OpenFlag);
            p.At(Start + 1);
            foreach (string res in new[] { "gold", "food", "wood", "stone", "crystal" }) p.S.Balances[res] = 1000000;
            p.S.Account.HqLevel = 4;
            var farm = p.Of("BLD_004");
            var was = (farm.X, farm.Y);
            p.Send(Land.Endpoint, null, null, "HQ_LOCKED");
            p.S.Account.HqLevel = 5;
            p.S.Balances["stone"] = 728;
            p.Send(Land.Endpoint, null, null, "INSUFFICIENT");
            p.S.Balances["stone"] = 1000000;
            int builders = p.S.Account.BuildersOwned;
            p.S.Account.BuildersOwned = p.S.BusyBuilders;
            p.Send(Land.Endpoint, null, null, "NO_BUILDER");
            p.S.Account.BuildersOwned = builders;
            int free = BuildingPresenter.FreeBuilders(p.S);
            p.Send(Land.Endpoint, null);
            Require(p.S.Balance("gold") == 1000000 - 1210 && p.S.Balance("wood") == 1000000 - 972 && p.S.Balance("stone") == 1000000 - 729 &&
                p.S.Land.EndAt == p.Now + 1800 && BuildingPresenter.FreeBuilders(p.S) == free - 1, "price, time and one builder");
            p.Send(Land.Endpoint, null, null, "BUSY");
            p.Send(IslandLayout.MoveEndpoint, farm.Id, "x=12&y=12", "CELL_OCCUPIED");
            byte[] save = IslandSnapshotCodec.Encode(p.S);
            Require(save[4] == 14 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v14");
            p.At(p.Now + 1799);
            Require(p.S.Land.Grid == 32, "not yet");
            p.Reopen();
            p.At(p.Now + 1);
            Require(p.S.Land.Grid == 40 && p.S.Land.Min == 12 && BuildingPresenter.FreeBuilders(p.S) == free &&
                (p.Of("BLD_004").X, p.Of("BLD_004").Y) == was, "40 cells, everything in its place");
            Require(Cells(p.S) <= 48, "the new limit");
            foreach (var o in p.S.Wild.Items.Where(o => o.Value.ClearAt == 0).ToArray()) p.S.Wild.Items.Remove(o.Key);
            p.Send(IslandLayout.MoveEndpoint, farm.Id, "x=12&y=12");

            p.S.Account.HqLevel = 25;
            foreach (int grid in new[] { 48, 56, 64 })
            {
                p.Send(Land.Endpoint, null);
                long end = p.S.Land.EndAt;
                while (watch && p.Now + 3601 < end) p.At(p.Now + 3601);
                p.At(end + (watch ? 0 : 40));
                Require(p.S.Land.Grid == grid && Cells(p.S) >= Land.Steps[p.S.Land.Step].ObstacleCells / 2 && Cells(p.S) <= Land.Steps[p.S.Land.Step].ObstacleCells, "grown to " + grid);
                p.At(end + 40);
            }
            p.Send(Land.Endpoint, null, null, "LEVEL_INVALID");
            p.Send(IslandLayout.MoveEndpoint, farm.Id, "x=62&y=0", "CELL_OCCUPIED");
            return string.Join(" ", p.S.Wild.Items.Select(o => $"{o.Key}:{o.Value.TypeId}@{o.Value.X},{o.Value.Y}"));
        }
        int Cells(IslandState s) => s.Wild.Items.Values.Sum(o => ObstacleCatalog.Get(o.TypeId).Size * ObstacleCatalog.Get(o.TypeId).Size);
        Require(Grown("Đi vắng", false) == Grown("Ngồi xem", true), "the same obstacles");
    }

    /// <summary>Several builders on one step: the speeds of D04-Detail §2.2, together with a helping dragon.</summary>
    static void Crews(string directory)
    {
        using var p = new Player(directory, Start);
        Prepare(p.S, Start);
        string H = p.Of(BuildingCatalog.Hq).Id, F = p.Of("BLD_004").Id;
        foreach (string res in new[] { "gold", "food", "wood", "stone", "crystal" }) p.S.Balances[res] = 100000000;
        p.Of(BuildingCatalog.Hq).Level = p.S.Account.HqLevel = 17;
        p.S.Account.BuildersOwned = 3;
        void Crew(string building, int count, string error = null) => p.Send(Workforce.CrewEndpoint, building, "count=" + count, error);
        long Left() => p.S.BuildJobOn(H).EndAt - p.Now;

        Crew("nowhere", 2, "NOT_OWNED");
        Crew(H, 2, "JOB_FINISHED");
        p.Send(BuildingPresenter.UpgradeEndpoint, H);
        long alone = Left();
        foreach (int bad in new[] { 1, 6, 22, -1 }) Crew(H, bad, "TARGET_INVALID");
        Crew(H, 4, "NO_BUILDER");
        Crew(H, 2);
        Require(Left() == (alone * 100 + 164) / 165 && BuildingPresenter.FreeBuilders(p.S) == 1, "two builders");
        byte[] save = Save(p.S);
        Require(save[4] == 13 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v13");
        Crew(H, 3);
        Require(Math.Abs(Left() - alone * 100 / 210) <= 2 && BuildingPresenter.FreeBuilders(p.S) == 0, $"three builders: {Left()} of {alone}");
        p.Send(BuildingPresenter.UpgradeEndpoint, F, null, "NO_BUILDER");
        for (int i = 0; i < 20; i++) Crew(H, i % 2 + 1);
        Crew(H, 1, p.S.Work.CrewOn(p.S, H) == 1 ? "TARGET_INVALID" : null);
        Require(Left() >= alone && Left() <= alone + 40, "changing back and forth never saves time: " + (Left() - alone));

        // An hour of three builders is worth 2.1 hours, and a helper of 20% multiplies it.
        long before = Left();
        Crew(H, 3);
        p.At(p.Now + Hour);
        p.Reopen();
        Crew(H, 1);
        Require(Math.Abs(before - Left() - Hour * 21 / 10) <= 2, "progress is kept");
        before = Left();
        p.Send(Workforce.BuildEndpoint, H, "dragon=a");
        Crew(H, 2);
        p.At(p.Now + Hour);
        p.Send(Workforce.RestEndpoint, "a");
        Crew(H, 1);
        Require(Math.Abs(before - Left() - Hour * 165 * 120 / 10000) <= 3, "builders times helper");

        // Everybody is free again at the end, and with the step cancelled.
        Crew(H, 3);
        p.At(p.Now + Left());
        Require(p.S.Account.HqLevel == 18 && p.S.Work.Crews.Count == 0 && BuildingPresenter.FreeBuilders(p.S) == 3, "done");
        p.Send(BuildingPresenter.UpgradeEndpoint, F);
        Crew(F, 2);
        p.Send("UI_building_cancel", null, $"job_id={p.S.BuildJobOn(F).Id}&preview_id=local");
        Require(p.S.Work.Crews.Count == 0 && BuildingPresenter.FreeBuilders(p.S) == 3, "cancelled");

        // Finished for free: the waiting step of the same building starts with one builder and its own time.
        p.Send(BuildingPresenter.UpgradeEndpoint, F);
        Crew(F, 2);
        int level = p.Of("BLD_004").Level;
        var next = BuildingCatalog.P1.Get("BLD_004").Level(level + 2);
        p.S.Builds.Orders.Add(new BuildOrder { BuildingId = F, Level = level + 2, Step = 0, Cost = next.CostEachStep.ToArray() });
        p.Send(FreeFinish.BuildEndpoint, F);
        Require(p.S.BuildJobOn(F).TargetLevel == level + 2 && p.S.Work.CrewOn(p.S, F) == 1 &&
            p.S.BuildJobOn(F).EndAt == p.Now + next.SecondsEachStep, "a new step starts alone");
    }

    /// <summary>D10-Detail §4: equipped work skills add to what a dragon gives, up to the caps of D24.07 and D24.15.</summary>
    static void WorkSkills(string directory)
    {
        using var p = new Player(directory, Start);
        Prepare(p.S, Start);
        var a = p.S.Dragon("a");
        a.Skills.Clear();
        int make = Workforce.BonusOf(p.S, a), build = Workforce.BuildBonusOf(p.S, a);
        void Has(string skill, int level, int slot) => a.Skills.Add(new DragonSkill { Id = skill, Level = level, Slot = slot });
        Has("SKL_006", 5, 0);
        Has("SKL_007", 1, 0);
        Require(Workforce.BonusOf(p.S, a) == make && Workforce.BuildBonusOf(p.S, a) == build, "only equipped skills count");
        foreach (var skill in a.Skills) skill.Slot = 1;
        Require(Workforce.BonusOf(p.S, a) == make + 1000 && Workforce.BuildBonusOf(p.S, a) == build + 500, "work skills");
        Has("SKL_047", 1, 2);
        Require(Workforce.BuildBonusOf(p.S, a) == Math.Min(3000, build + 1300) && Workforce.BuildBonusOf(p.S, a, true) == build + 500, "new buildings and the cap");
        Has("SKL_006", 5, 3); Has("SKL_006", 5, 4); // more than a real dragon can have
        Require(Workforce.BonusOf(p.S, a) == 5000, "never above half");

        a.Skills.Clear();
        a.Level = 30;
        foreach (string charm in new[] { "GEA_006", "GEA_009" }) p.S.Gear.Add(new GearState { Id = charm, DefId = charm, Enhance = 5 });
        void Wear(string charm) => p.Send(GearPresenter.EquipEndpoint, null, $"dragon_id=a&gear_id={charm}&slot=support");
        Require(Workforce.BonusOf(p.S, a) == make, "a charm in the bag does nothing");
        p.Assign("a", p.Of("BLD_004").Id);
        long rate = p.Of("BLD_004").RatePerHourMilli;
        Wear("GEA_006");
        a = p.S.Dragon("a");
        Require(Workforce.BonusOf(p.S, a) == make + 390 && Workforce.BuildBonusOf(p.S, a) == build, "3% and 30% of that");
        Require(p.Of("BLD_004").RatePerHourMilli > rate, "the farm notices at once");
        Wear("GEA_009");
        a = p.S.Dragon("a");
        Require(Workforce.BonusOf(p.S, a) == make && Workforce.BuildBonusOf(p.S, a) == build + 390 && p.Of("BLD_004").RatePerHourMilli == rate, "the other charm helps builders");
        p.Send(GearPresenter.UnequipEndpoint, null, "dragon_id=a&slot=support");
        p.Send(Workforce.RestEndpoint, "a");
        a = p.S.Dragon("a");
        Has("SKL_006", 5, 1);

        // Taking the skill off while the dragon works changes the farm at once.
        a.Skills.RemoveRange(1, a.Skills.Count - 1);
        string F = p.Of("BLD_004").Id;
        p.Assign("a", F);
        long with = p.Of("BLD_004").RatePerHourMilli;
        p.Send(SkillsPresenter.EquipEndpoint, "a", SkillsPresenter.EquipPayload(a, new string[SkillCatalog.SlotsAt(a.Level)]));
        Require(p.Of("BLD_004").RatePerHourMilli < with && p.S.Work.Posts[F].Bonus == make, "unequipped");
    }

    /// <summary>D04.19: without a builder a step stands still and keeps its progress, however long the player is away.</summary>
    static void Pause(string directory)
    {
        using var p = new Player(directory, Start);
        Prepare(p.S, Start);
        string H = p.Of(BuildingCatalog.Hq).Id, F = p.Of("BLD_004").Id;
        foreach (string res in new[] { "gold", "food", "wood", "stone", "crystal" }) p.S.Balances[res] = 100000000;
        p.Of(BuildingCatalog.Hq).Level = p.S.Account.HqLevel = 17;
        p.S.Account.BuildersOwned = 2;
        p.S.Inventory["ITM_003"] = 5;
        void Crew(string building, int count, string error = null) => p.Send(Workforce.CrewEndpoint, building, "count=" + count, error);
        JobState Job() => p.S.BuildJobOn(H);
        long Left() => Job().EndAt - p.Now;
        void Paused(long left) => Require(Job().EndAt == Workforce.Waiting && Math.Abs(p.S.Work.Pauses[H].Left - left) <= 2 &&
            p.S.Work.CrewOn(p.S, H) == 0 && p.S.Work.Projects.Count == 0, $"paused with {p.S.Work.Pauses[H].Left}, not {left}");

        p.Send(BuildingPresenter.UpgradeEndpoint, H);
        long alone = Left(), started = p.Now;
        p.At(p.Now + Hour);
        Crew(H, 0);
        Paused(alone - Hour);
        Require(BuildingPresenter.FreeBuilders(p.S) == 2, "the builder is free");
        byte[] save = Save(p.S);
        Require(save[4] == 15 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v15");

        // Nothing ends, shortens or helps a step nobody works on.
        Crew(H, 0, "TARGET_INVALID");
        Crew(H, 3, "NO_BUILDER");
        p.Send(FreeFinish.BuildEndpoint, H, null, "NOT_READY");
        p.Send(Workforce.BuildEndpoint, H, "dragon=a", "NO_BUILDER");
        string speed = $"item_id=ITM_003&quantity=1&target_id={Job().Id}&preview_id=local";
        p.Send(BagPresenter.UseEndpoint, null, speed, "NO_BUILDER");
        p.At(p.Now + 10 * 24 * Hour);
        p.Reopen();
        p.At(p.Now + Hour);
        Paused(alone - Hour);

        // It goes on where it stopped, also for two builders at once.
        Crew(H, 1);
        Require(Left() == alone - Hour && p.Now - Job().StartAt == Hour && p.S.Work.Pauses.Count == 0, "one builder is back");
        Crew(H, 0);
        Crew(H, 2);
        Require(Left() == ((alone - Hour) * 100 + 164) / 165, "two builders are back");
        for (int i = 0; i < 20; i++) Crew(H, i % 2 * 2);
        Require(Left() >= ((alone - Hour) * 100 + 164) / 165, "pausing never saves time");
        p.At(p.Now + Hour);

        // The helper goes home rested as it is, and what it added stays.
        Crew(H, 1);
        long before = Left();
        p.S.Dragon("a").Energy = p.S.Dragon("a").Satiety = 100; // nobody fed it for ten days
        p.Send(Workforce.BuildEndpoint, H, "dragon=a");
        p.At(p.Now + Hour);
        Crew(H, 0);
        Paused(before - Hour * 12 / 10);
        Require(p.S.Dragon("a").Task == null, "the helper is free");

        // The builder who left takes what waits, so the paused step has to wait for the next one.
        p.S.Account.BuildersOwned = 1;
        Crew(H, 1);
        var next = BuildingCatalog.P1.Get("BLD_004").Level(p.Of("BLD_004").Level + 1);
        p.S.Builds.Orders.Add(new BuildOrder { BuildingId = F, Level = next.Level, Step = 0, Cost = next.CostEachStep.ToArray() });
        Crew(H, 0);
        Require(p.S.BuildJobOn(F) != null && p.S.Builds.Orders.Count == 0, "the queue goes on");
        Crew(H, 1, "NO_BUILDER");
        p.At(p.S.BuildJobOn(F).EndAt);
        Crew(H, 1);
        p.At(Job().EndAt);
        Require(p.S.Account.HqLevel == 18 && p.S.Work.Pauses.Count == 0, "done in the end");

        p.Send(BuildingPresenter.UpgradeEndpoint, F);
        Crew(F, 0);
        p.Send("UI_building_cancel", null, $"job_id={p.S.BuildJobOn(F).Id}&preview_id=local");
        Require(p.S.BuildJobOn(F) == null && p.S.Work.Pauses.Count == 0 && p.S.BusyBuilders == 0, "cancelled while paused");
    }

    /// <summary>A long step helped by changing dragons ends at the same second whether the player watches or not.</summary>
    static void LongBuildAway(string root)
    {
        Player Begin(string name)
        {
            var p = new Player(Path.Combine(root, name), Start);
            Prepare(p.S, Start);
            foreach (string res in new[] { "gold", "food", "wood", "stone", "crystal" }) p.S.Balances[res] = 100000000;
            p.Of(BuildingCatalog.Hq).Level = p.S.Account.HqLevel = 17;
            p.S.Dragon("c").Age = AgeStage.Baby;
            p.Send(BuildingPresenter.UpgradeEndpoint, p.Of(BuildingCatalog.Hq).Id);
            p.Send(Workforce.BuildEndpoint, p.Of(BuildingCatalog.Hq).Id, "dragon=a");
            return p;
        }
        using var watching = Begin("Xây lúc ngồi xem");
        JobState Job() => watching.S.BuildJobOn(watching.Of(BuildingCatalog.Hq).Id);
        long end = 0, helpers = 0;
        string last = null;
        while (Job() != null)
        {
            end = Job().EndAt;
            string now = watching.S.Work.Projects.Values.Single().DragonId;
            if (now != null && now != last) helpers++;
            last = now;
            watching.At(Math.Min(end, watching.Now + 1201));
        }
        Require(helpers >= 3, "several shifts");
        using var away = Begin("Xây lúc đi vắng");
        away.At(end - 2);
        Require(away.S.Account.HqLevel == 17, "not earlier");
        away.At(end + 2);
        watching.At(end + 2);
        Require(away.S.Account.HqLevel == 18 && away.S.Work.Projects.Count == 0, "not later");
        string Herd(Player p) => string.Join(" ", p.S.Dragons.Select(d => $"{d.Id}:{d.Age}/{d.Satiety}/{d.Energy}/{d.Task?.Kind}"));
        Require(Herd(away) == Herd(watching), $"{Herd(away)} is not {Herd(watching)}");
    }

    /// <summary>P2 gear (D05-Detail §9): rolled once, gems come back, and three pieces become one of the next rarity.</summary>
    static void Forged(string directory)
    {
        using var p = new Player(directory, Start) { Forging = true };
        p.Reopen();
        void Craft(string recipe, int count = 1, string error = null) =>
            p.Send(CraftPresenter.ConfirmEndpoint, "", $"recipe_id={recipe}&quantity={count}&preview_id={CraftPresenter.LocalPreviewId}", error);
        void Claim(string id, string error = null) => p.Send(Forge.ClaimEndpoint, id, null, error);
        void Insert(string gear, int at, string gem, string error = null) =>
            p.Send(Forge.SocketEndpoint, gear, $"gear_id={gear}&socket={at}&gem={gem}", error);
        void Remove(string gear, int at, string error = null) =>
            p.Send(Forge.UnsocketEndpoint, gear, $"gear_id={gear}&socket={at}", error);
        void Merge(GearState kept, GearState one, GearState two, string output, string error = null) =>
            p.Send(Forge.UpgradeEndpoint, kept.Id, $"gear_id={kept.Id}&with={one.Id},{two.Id}&output={output}", error);
        long Has(string id) => p.S.Inventory.GetValueOrDefault(id);
        Claim(Forge.WeeklyId, "FEATURE_LOCKED"); // tutorial first
        Prepare(p.S, Start);
        p.At(Start);
        p.S.Gear.Clear();
        foreach (string id in new[] { "ITM_014", "ITM_015", "ITM_016", "ITM_017", "ITM_018", "ITM_019" }) p.S.Inventory.Remove(id);
        foreach (string id in new[] { "ITM_010", "ITM_011", "ITM_012", "ITM_013" }) p.S.Inventory[id] = 1000;
        p.S.Balances["gold"] = 1000000;

        // Sources: once a week after three full days, and one blueprint in a lifetime.
        p.S.Quests.Weekly["daily_complete"] = 2;
        Claim(Forge.WeeklyId, "NOT_READY");
        Claim("DLY_01", "TARGET_INVALID");
        p.S.Quests.Weekly["daily_complete"] = 3;
        Claim(Forge.WeeklyId);
        Claim(Forge.WeeklyId, "ALREADY_CLAIMED");
        Require((Has("ITM_014"), Has("ITM_015"), Has("ITM_016"), Has("ITM_018"), Has("ITM_019")) == (1, 1, 1, 1, 3), "the weekly parcel");
        p.At(QuestProgress.NextWeekAt(p.Now) + 1);
        Claim(Forge.WeeklyId, "NOT_READY"); // a new week counts from nothing
        p.S.Pve.FirstWins.Clear();
        Claim(Forge.BlueprintId, "NOT_READY");
        for (int i = 1; i <= Forge.BlueprintWins; i++) p.S.Pve.FirstWins.Add($"PVE_{i:000}");
        p.Send(Forge.UnlockEndpoint, "", null, "ITEM_MISSING");
        Claim(Forge.BlueprintId);
        Claim(Forge.BlueprintId, "ALREADY_CLAIMED");
        p.S.Inventory["ITM_018"] = p.S.Inventory["ITM_019"] = 100;
        Craft("REC_023", 1, "FEATURE_LOCKED"); // Rare waits for the blueprint
        p.S.Account.HqLevel = 9;
        p.Send(Forge.UnlockEndpoint, "", null, "FEATURE_LOCKED");
        p.S.Account.HqLevel = 15;
        p.Send(Forge.UnlockEndpoint, "");
        p.Send(Forge.UnlockEndpoint, "", null, "ALREADY_CLAIMED");
        Require(Has(Forge.BlueprintItem) == 0, "the blueprint is used once");

        // Making.
        Craft("REC_032", 1, "FEATURE_LOCKED"); // main hall 18
        Craft("REC_014", 0, "INVALID_QUANTITY");
        Craft("REC_014", 11, "INVALID_QUANTITY");
        long gold = p.S.Balance("gold"), ore = Has("ITM_010");
        Craft("REC_014", 10);
        Require(p.S.Gear.Count == 10 && p.S.Balance("gold") == gold - 3500 && Has("ITM_010") == ore - 40 && Has("ITM_019") == 90, "ten fangs at the listed price");
        Craft("REC_023", 7);
        foreach (var g in p.S.Gear)
        {
            var make = p.S.Forge.Makes[g.Id];
            Require(make.Substats.Count == 1 && make.Substats.Single() is { Key: "accuracy_pct" or "crit_chance_pct", Value: >= 2 and <= 4 } &&
                make.Gems.Length == (g.DefId == "GEA_022" ? 1 : 0), "one line, and a socket from Rare on");
        }
        p.S.Inventory["ITM_019"] = 0;
        Craft("REC_014", 1, "INSUFFICIENT");
        Require(Save(p.S)[4] == 23, "saved with its lines");
        var lines = p.S.Forge.Makes.ToDictionary(m => m.Key, m => string.Join(",", m.Value.Substats));
        p.Reopen();
        Require(p.S.Forge.Makes.Count == 17 && p.S.Forge.Makes.All(m => lines[m.Key] == string.Join(",", m.Value.Substats)), "the same lines after a restart");

        // Gems.
        List<GearState> Of(string def) => p.S.Gear.FindAll(g => g.DefId == def);
        var rare = Of("GEA_022");
        var fang = rare[0];
        Insert(Of("GEA_013")[0].Id, 0, "ITM_014", "SOCKET_CAP");
        Insert(fang.Id, 1, "ITM_014", "SOCKET_CAP");
        Insert(fang.Id, 0, "ITM_088", "ITEM_MISSING");
        Insert("nobody", 0, "ITM_014", "NOT_OWNED");
        Remove(fang.Id, 0, "SOCKET_EMPTY");
        Insert(fang.Id, 0, "ITM_014");
        Insert(fang.Id, 0, "ITM_015", "SOCKET_OCCUPIED");
        Insert(rare[1].Id, 0, "ITM_014", "ITEM_MISSING");
        Require(Has("ITM_014") == 0, "the gem sits in the fang");

        // Effects in a battle.
        var a = p.S.Dragon("b");
        a.SpeciesId = SpeciesCatalog.P1.All.First(x => x.FamilyId == "FAM_002").Id; // the first family cannot wear stone fangs
        a.Level = 40;
        a.Age = AgeStage.Adult;
        fang.Enhance = 0;
        fang.DragonId = "b";
        var steady = p.S.Forge.Makes[fang.Id];
        (int hp, int atk, int def) Stats() => new DemoBattle(new BattleOutcome(), P1Rules.Default, 1).FormationStats(p.S, a);
        var with = Stats();
        steady.Gems[0] = null;
        var without = Stats();
        steady.Gems[0] = "ITM_014";
        Require(with.atk == without.atk + without.atk * 3 / 100 && with.hp == without.hp && with.def == without.def, "a gem adds 3% attack");
        steady.Substats.Clear();
        steady.Substats["crit_chance_pct"] = 4;
        Require(p.S.Forge.Total(p.S, a, "crit_chance_pct") == 4 && p.S.Forge.Total(p.S, p.S.Dragon("a"), "crit_chance_pct") == 0, "lines work for the wearer only");
        a.Level = 1;
        Require(p.S.Forge.Total(p.S, a, "crit_chance_pct") == 0, "a piece above the dragon's level is asleep");
        a.Level = 40;

        // Three into one: identity and best enhancement kept, gems back, new room for lines.
        Merge(fang, rare[1], rare[2], "GEA_031", "GEAR_ALREADY_EQUIPPED");
        fang.DragonId = null;
        Merge(fang, rare[1], rare[1], "GEA_031", "GEAR_RECIPE_INVALID");
        Merge(fang, rare[1], Of("GEA_013")[0], "GEA_031", "GEAR_RECIPE_INVALID");
        Merge(fang, rare[1], rare[2], "GEA_041", "GEAR_RECIPE_INVALID");
        Merge(fang, rare[1], rare[2], "GEA_032", "GEAR_RECIPE_INVALID");
        (rare[1].Enhance, rare[1].Fails) = (7, 1);
        int count = p.S.Gear.Count;
        Merge(fang, rare[1], rare[2], "GEA_031");
        var epic = p.S.GearById(fang.Id);
        Require(p.S.Gear.Count == count - 2 && (epic.DefId, epic.Enhance, epic.Fails) == ("GEA_031", 7, 1), "the kept piece grew");
        Require(p.S.Forge.Makes[epic.Id].Substats.Count == 2 && p.S.Forge.Makes[epic.Id].Substats["crit_chance_pct"] == 4 &&
            p.S.Forge.Makes[epic.Id].Gems.SequenceEqual(new string[] { null }) && Has("ITM_014") == 1, "its line stays and the gem is back in the bag");
        Require(!p.S.Forge.Makes.ContainsKey(rare[1].Id) && !p.S.Forge.Makes.ContainsKey(rare[2].Id), "the others are gone");
        for (int i = 0; i < 3; i++) p.S.Gear.Add(new GearState { Id = "common" + i, DefId = i == 1 ? "GEA_004" : "GEA_001" });
        Merge(p.S.GearById("common0"), p.S.GearById("common1"), p.S.GearById("common2"), "GEA_016");
        Require(p.S.GearById("common0").DefId == "GEA_016" && p.S.Forge.Makes["common0"].Substats.Count == 1, "ordinary P1 pieces start the ladder");

        // The charm of a helper and of a tired dragon.
        p.S.Gear.Add(new GearState { Id = "charm", DefId = "GEA_046", DragonId = "b" });
        var charm = p.S.Forge.Makes["charm"] = new GearMake { Gems = new string[2] };
        a.Level = 50;
        int plain = Workforce.BonusOf(p.S, a), rest = DemoGrowth.FasterRest(p.S, a);
        charm.Substats["production_pct"] = 4;
        charm.Substats["energy_recovery_pct"] = 3;
        charm.Substats["speed_pct"] = 2;
        Require(Workforce.BonusOf(p.S, a) == plain + 400 && DemoGrowth.FasterRest(p.S, a) == rest + 3, "work and rest");

        using (var data = new MemoryStream())
        {
            p.Reply.Write(data);
            data.Position = 0;
            var view = IslandReply.Read(data).State;
            Require(view.Forge.Enabled && view.Forge.Makes["charm"].Substats["energy_recovery_pct"] == 3, "reaches the player");
        }

        // Closed again: nothing new, but what is owned keeps working and gems can be taken out.
        charm.Gems[0] = "ITM_016";
        p.At(p.Now + 61);
        p.Forging = false;
        p.Reopen();
        Craft("REC_014", 1, "FEATURE_LOCKED");
        Insert("charm", 1, "ITM_015", "FEATURE_LOCKED");
        Remove("charm", 0);
        Require(Has("ITM_016") == 2 && p.S.Forge.Total(p.S, p.S.Dragon("b"), "production_pct") == 4, "nothing is lost");
    }

    /// <summary>P2 skill scrolls: a gift per won stage, one choice a week, and expedition skills that change the quote they promise.</summary>
    static void Scrolled(string directory)
    {
        using var p = new Player(directory, Start) { Scrolling = true };
        p.Reopen();
        void Gift(string id, string error = null) => p.Send(Scrolls.GiftEndpoint, id, null, error);
        void Choose(string item, string error = null) => p.Send(Scrolls.ChooseEndpoint, item, null, error);
        long Has(string id) => p.S.Inventory.GetValueOrDefault(id);
        Gift("PVE_003:ITM_063", "FEATURE_LOCKED"); // tutorial first
        Prepare(p.S, Start);

        Gift("PVE_003:ITM_063", "NOT_READY");
        for (int i = 1; i <= 10; i++) if (i != 9) p.S.Pve.FirstWins.Add($"PVE_{i:000}");
        Gift("PVE_003:ITM_043", "TARGET_INVALID");
        Gift("PVE_009:ITM_069", "NOT_READY");
        foreach (string id in new[] { "PVE_003:ITM_063", "PVE_005:ITM_065", "PVE_008:ITM_028", "PVE_008:ITM_068", "PVE_010:ITM_070" }) Gift(id);
        Gift("PVE_003:ITM_063", "ALREADY_CLAIMED");
        Require(Has("ITM_063") == 1 && Has("ITM_028") == 1 && Has("ITM_068") == 1, "one scroll each");

        p.S.Quests.Weekly[Scrolls.WeeklyEvent] = Scrolls.WeeklyWins - 1;
        Choose("ITM_063", "NOT_READY");
        p.S.Quests.Weekly[Scrolls.WeeklyEvent]++;
        Choose("ITM_069", "NOT_READY"); // stage 9 is not won
        Choose("ITM_001", "TARGET_INVALID");
        long before = Has("ITM_021");
        Choose("ITM_021");
        Choose("ITM_063", "ALREADY_CLAIMED");
        Require(Has("ITM_021") == before + 1, "a P1 scroll can be chosen too");
        p.At(p.Now + 7 * 86400);
        Choose("ITM_063", "NOT_READY"); // a new week counts from nothing
        p.S.Quests.Weekly[Scrolls.WeeklyEvent] = Scrolls.WeeklyWins;
        Choose("ITM_063");
        Require(Has("ITM_063") == 2, "the gift and the choice");

        foreach (string id in new[] { "a", "b" })
        {
            var d = p.S.Dragon(id);
            (d.Age, d.Level, d.Energy, d.Satiety, d.Health, d.Task) = (AgeStage.Adult, 20, 100, 100, 100, null);
        }
        var map = WorldCatalog.P2Preview;
        WorldPoi Site(string resource) => map.Pois.Where(x => x.Resource == resource && x.Tier is > 0 and < 4 && x.MinHq <= p.S.Account.HqLevel).OrderBy(x => x.Tier).First();
        foreach (string resource in new[] { "food", "wood" }) p.S.World.Discovered.Add(Site(resource).Id);
        Expedition Quote(string resource, string team)
        {
            p.Send("mission.preview", "", $"poi_id={Site(resource).Id}&dragon_ids={team}&mission_type=gather");
            return p.S.World.Preview;
        }
        long Way(Expedition e) => e.ArriveAt - e.StartAt;
        long Home(Expedition e) => e.HomeAt - e.ReturnAt;
        void Know(string dragon, string skill, int level = 1)
        {
            var d = p.S.Dragon(dragon);
            d.Skills.Clear();
            if (skill != null) d.Skills.Add(new DragonSkill { Id = skill, Level = level, Slot = 1 });
        }
        Know("a", null); Know("b", null);
        var food = Quote("food", "a,b");
        var wood = Quote("wood", "a");
        Require(Way(food) == Home(food), "the same way back without the skill");

        // Learned from the scroll and put in a slot like any other skill.
        p.Send(SkillsPresenter.LearnEndpoint, "a", "dragon_id=a&skill_id=SKL_043&scroll_id=ITM_063");
        Require(Quote("food", "a").RateTenths == food.RateTenths / 2, "only equipped skills count");
        Know("a", "SKL_043");
        var faster = Quote("food", "a,b");
        int half = food.RateTenths / 2;
        Require(faster.RateTenths == half + half * 108 / 100, "8% of what this dragon gathers, not of the whole team");
        Require(Quote("wood", "a").RateTenths == wood.RateTenths, "food only");
        Know("a", "SKL_045", 5);
        Require(Scrolls.Bonus(p.S.Dragon("a"), "cargo_bonus_pct", 0, "wood") == 1120 && Scrolls.Bonus(p.S.Dragon("a"), "cargo_bonus_pct", 0, "stone") == 0 &&
            Scrolls.Bonus(p.S.Dragon("a"), "cargo_bonus_pct", 25, "wood") == 3000, "one resource, and never above 30% with research");
        Require(Quote("wood", "a").Cargo >= wood.Cargo, "carries no less");

        Know("a", "SKL_050", 5); Know("b", "SKL_050");
        var home = Quote("food", "a,b");
        Require(Way(home) == Way(food) && Home(home) == (long)Math.Ceiling(Way(food) / 1.112), $"the best guide leads, only on the way back: {Way(food)} and {Home(home)}");
        p.Send("mission.start", "", "preview_id=" + home.Id);
        Require(p.S.Dragon("a").Task.EndAt == p.S.World.Missions.Single().HomeAt, "back when it says");
        long left = Way(home) / 2;
        p.At(p.Now + left);
        p.Send("mission.recall", "", "mission_id=" + p.S.World.Missions.Single().Id);
        long turned = Home(p.S.World.Missions.Single());
        Require(turned < left && turned >= left * 100 / 112, $"half way out is half of the quick way home: {turned} of {left}");
        p.At(p.Now + turned);
        Require(p.S.World.Missions.Count == 0 && p.S.Dragon("a").Task == null, "home again");

        using (var data = new MemoryStream())
        {
            p.Reply.Write(data);
            data.Position = 0;
            Require(IslandReply.Read(data).State.ScrollsEnabled, "reaches the player");
        }
        p.Scrolling = false;
        p.Reopen();
        Choose("ITM_063", "FEATURE_LOCKED");
        Gift("PVE_004:ITM_064", "FEATURE_LOCKED");
        p.Send(SkillsPresenter.LearnEndpoint, "b", "dragon_id=b&skill_id=SKL_008&scroll_id=ITM_028");
        Require(p.S.Dragon("a").Skills[0].Id == "SKL_050", "nothing is lost");
    }

    /// <summary>Enhancement stones for three full days and skill books for three rewarded wins, once a week each (D20-Detail §4).</summary>
    /// <summary>LIVEOPS_28D_V1: days with something done count, rewards are cosmetics, nothing earned is lost.</summary>
    static void WeeklyEvents(string directory)
    {
        const int Day = 86400;
        long Monday(int week) => ((Festivals.FirstWeek + week) * 7 - 3) * Day;
        Require(DateTimeOffset.FromUnixTimeSeconds(Monday(0)).ToString("yyyy-MM-dd ddd", System.Globalization.CultureInfo.InvariantCulture) == "2027-01-25 Mon", "the first cycle");
        Require(string.Join(",", Enumerable.Range(0, 5).Select(w => Festivals.EventAt(Monday(w) + 5))) ==
            "EVT_BUILD_FESTIVAL,EVT_NURTURE_SEASON,EVT_FAMILY_TRIAL,EVT_SEASON_FAIR,EVT_BUILD_FESTIVAL" &&
            Festivals.EventAt(Monday(0) - 1) == "EVT_SEASON_FAIR" && Festivals.EventAt(Monday(1) - 1) == "EVT_BUILD_FESTIVAL", "they take turns, before the first year too");
        Require(Festivals.Rewards(Festivals.FirstWeek - 5).SequenceEqual(new[] { "badge.guest", "badge.festival.4", "outfit.season.12" }), "the aurora closes the twelfth cycle");
        Require(Festivals.Rewards(Festivals.FirstWeek + 4 * 13).SequenceEqual(Festivals.Rewards(Festivals.FirstWeek)), "it returns every year");
        Require(string.Join(",", Enumerable.Range(0, 4).SelectMany(c => Festivals.FamiliesOf(Festivals.FirstWeek + 4 * c + 2))) ==
            "FAM_001,FAM_002,FAM_003,FAM_004,FAM_005,FAM_006,FAM_001,FAM_002", "families take turns");

        using var p = new Player(directory, Monday(0) + 3600);
        void Claim(int days, string error = null) => p.Send(Festivals.ClaimEndpoint, days.ToString(), "week=" + QuestProgress.Week(p.Now), error);
        void Harvest(long at)
        {
            p.At(at);
            var farm = p.Of("BLD_004");
            farm.CarryMilli = 5000000;
            p.Send(BuildingPresenter.CollectEndpoint, farm.Id);
        }
        Prepare(p.S, p.Now);
        Claim(2, "FEATURE_LOCKED");
        Require(Save(p.S)[4] < 27, "a closed event leaves no trace");
        p.Festive = true;
        p.Reopen();
        Claim(2, "NOT_READY"); Claim(3, "TARGET_INVALID");
        Harvest(p.Now); Harvest(p.Now + 60);
        Require(p.S.Festival.Days == 1, "one day, however much");
        Claim(2, "NOT_READY");
        Harvest(Monday(0) + 2 * Day);
        Require(p.S.Festival.Days == 5, "Monday and Wednesday");
        p.Send(Festivals.ClaimEndpoint, "2", "week=1", "NOT_READY");
        var balances = new Dictionary<string, long>(p.S.Balances);
        Claim(2); Claim(2, "ALREADY_CLAIMED");
        Require(balances.Count == p.S.Balances.Count && balances.All(b => p.S.Balance(b.Key) == b.Value), "cosmetics only");
        p.Send(Festivals.WearEndpoint, "badge.builder", error: "NOT_OWNED");
        p.Send(Festivals.WearEndpoint, "gold", error: "TARGET_INVALID");
        p.Send(Festivals.WearEndpoint, "badge.brick");
        Harvest(Monday(0) + 3 * Day); Harvest(Monday(0) + 6 * Day);
        p.Reopen();
        Require(Save(p.S)[4] == 29 && p.S.Festival.Worn[0] == "badge.brick", "kept");

        // Nobody claims the frame. The next login hands it over once, with a note.
        p.S.Mail.Clear();
        p.At(Monday(1) + 100);
        Require(p.S.Festival.Owned.SetEquals(new[] { "badge.brick", "frame.scaffold.1" }) && p.S.Mail.Single().Kind == "notice" && p.S.Festival.Days == 0, "handed over");
        Harvest(p.Now);
        Require(p.S.Festival.Days == 0, "a harvest is not care");
        DemoGrowth.SetSatiety(p.S.Dragon("a"), 60);
        p.Send("UI_dragon_profile_feed", "a", DragonPresenter.GrowthFeedQuote(p.S.Dragon("a"), P1Rules.Default));
        Require(p.S.Festival.Days == 1, "a meal is");
        p.Send(Festivals.WearEndpoint, "frame.scaffold.1");
        p.Send(Festivals.WearEndpoint, "badge");
        Require(p.S.Festival.Worn[0] == null && p.S.Festival.Worn[1] == "frame.scaffold.1", "taken off");

        // Only a win with an honoured family counts in the third week.
        p.At(Monday(2) + 50);
        var win = new FakeReceipt { Accepted = true, Battle = new BattleOutcome() };
        win.ProgressDelta["rewarded_pve_wins"] = 1;
        p.S.Dragon("a").SpeciesId = SpeciesCatalog.P1.All.First(x => x.FamilyId == "FAM_003").Id;
        win.Battle.Team.Add("a");
        Festivals.Mark(p.S, win, p.Now);
        Require(p.S.Festival.Days == 0, "another family");
        p.S.Dragon("b").SpeciesId = SpeciesCatalog.P1.All.First(x => x.FamilyId == "FAM_002").Id;
        win.Battle.Team.Add("b");
        Festivals.Mark(p.S, win, p.Now);
        Require(p.S.Festival.Days == 1, "honoured");
        Festivals.Mark(p.S, win, p.Now - 7 * Day);
        Require(p.S.Festival.Days == 1, "nothing from before");

        p.At(Monday(40));
        Require(p.S.Mail.Count == 0 && p.S.Festival.Week == QuestProgress.Week(p.Now), "one day earned nothing, the old note is gone");
        p.Festive = false;
        p.Reopen();
        Claim(2, "FEATURE_LOCKED");
        Require(p.S.Festival.Owned.Count == 2, "closing keeps what was earned");
    }

    /// <summary>HOLIDAY_OVERLAYS_V1 and WELCOME_BACK_V1: beside the weekly event, cosmetics only, once.</summary>
    static void HolidaysAndReturns(string directory)
    {
        const int Day = 86400;
        long At(string date) => DateTimeOffset.Parse(date + "T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture).ToUnixTimeSeconds();
        string On(string date) => Festivals.HolidayAt(At(date) / Day);
        foreach (var (id, first, last) in new[] {
            ("christmas.2026", "2026-12-21", "2026-12-29"), ("new_year.2027", "2026-12-30", "2027-01-03"), ("tet.2027", "2027-02-03", "2027-02-10"),
            ("valentine.2027", "2027-02-12", "2027-02-16"), ("mid_autumn.2027", "2027-09-12", "2027-09-18"), ("halloween.2027", "2027-10-26", "2027-11-03") })
        {
            Require(On(first) == id && On(last) == id, id);
            Require(Festivals.HolidayAt(At(first) / Day - 1) != id && Festivals.HolidayAt(At(last) / Day + 1) != id, id + " is not longer");
        }
        Require(On("2026-12-20") == null && On("2030-02-03") == null, "ordinary days, and years the lunar table does not know");
        Require(Festivals.HolidayRewards("tet.2027")[0] == "badge.holiday.tet.7" && Festivals.HolidayRewards("new_year.2027")[0] == "badge.holiday.new_year.2027", "the goat, and the year");

        using var p = new Player(directory, At("2026-12-20") + 3600) { Festive = true };
        void Harvest(long at)
        {
            p.At(at);
            var farm = p.Of("BLD_004");
            farm.CarryMilli = 5000000;
            p.Send(BuildingPresenter.CollectEndpoint, farm.Id);
        }
        p.Reopen();
        Prepare(p.S, p.Now);
        Harvest(p.Now);
        Require(p.S.Festival.Holiday == null && p.S.Festival.ReturnDay == 0, "nothing yet");
        for (int i = 0; i < 3; i++) Harvest(At("2026-12-22") + i * Day);
        Require(p.S.Festival.Holiday == "christmas.2026" && p.S.Festival.HolidayDays == 14 && p.S.Festival.Days == 14, "both count the same day");
        p.Send(Festivals.ClaimEndpoint, "holiday", "holiday=christmas.2026", "NOT_READY");
        Harvest(At("2026-12-28"));
        p.Send(Festivals.ClaimEndpoint, "holiday", "holiday=christmas.2025", "NOT_READY");
        p.Send(Festivals.ClaimEndpoint, "holiday", "holiday=christmas.2026");
        p.Send(Festivals.ClaimEndpoint, "holiday", "holiday=christmas.2026", "ALREADY_CLAIMED");
        Require(p.S.Festival.Owned.Contains("badge.holiday.christmas") && p.S.Festival.Owned.Contains("outfit.holiday.christmas"), "four of seven days");
        p.Send(Festivals.WearEndpoint, "outfit.holiday.christmas");
        Harvest(At("2026-12-31")); Harvest(At("2027-01-01"));
        p.S.Mail.Clear();
        p.At(At("2027-01-04"));
        Require(p.S.Festival.Holiday == null && p.S.Festival.Owned.Contains("badge.holiday.new_year.2027") && p.S.Mail.Any(m => m.Id == "HOL@new_year.2027"), "handed over");

        // Away from 01/01 to 01/03. An open connection alone starts nothing.
        p.At(At("2027-03-01"));
        Require(p.S.Festival.ReturnDay == 0, "still away");
        Harvest(p.Now);
        var book = p.S.Festival;
        Require(book.ReturnDay == At("2027-03-01") / Day && book.ReturnMarks == 1 &&
            book.ReturnRewards.SequenceEqual(new[] { "badge.return", "outfit.season.1", "frame.season.1" }), "the newest missed pieces: " + string.Join(",", book.ReturnRewards));
        string back = "return=" + book.ReturnDay;
        p.Send(Festivals.ClaimEndpoint, "3", back, "NOT_READY");
        p.Send(Festivals.ClaimEndpoint, "1", back);
        p.Send(Festivals.ClaimEndpoint, "1", back, "ALREADY_CLAIMED");
        Harvest(p.Now + Day); Harvest(p.Now + Day);
        p.Reopen();
        Require(p.S.Festival.ReturnMarks == 7 && p.S.Festival.ReturnRewards.Length == 3, "kept");
        p.At(At("2027-03-08"));
        Require(p.S.Festival.Owned.Contains("outfit.season.1") && !p.S.Festival.Owned.Contains("frame.season.1"), "three days, two rewards");
        Harvest(At("2027-04-20"));
        Require(p.S.Festival.ReturnDay == At("2027-03-01") / Day, "once in ninety days");
        Harvest(At("2027-06-20"));
        Require(p.S.Festival.ReturnDay == At("2027-06-20") / Day && p.S.Festival.ReturnMarks == 1, "then again");
    }

    /// <summary>ITM_087 (D06.29): half an hour a dose, a quarter of the age stage at most, never wasted.</summary>
    static void Catalyst(string directory)
    {
        using var p = new Player(directory, Start);
        Prepare(p.S, Start);
        void Dose(string dragon, string error = null, int quantity = 1) =>
            p.Send("UI_bag_use", "ITM_087", $"item_id=ITM_087&quantity={quantity}&target_id={dragon}", error);
        var d = p.S.Dragon("b");
        p.S.Inventory["ITM_087"] = 9;
        Dose("b", "TARGET_INVALID"); // grown up
        p.At(p.Now);
        Require(Save(p.S)[4] == 2, "no young dragon keeps the save version");
        string size = SpeciesCatalog.P1.Get(d.SpeciesId).Size;
        int whole = size == "small" ? 5400 : size == "medium" ? 7200 : 10800;
        d.Age = AgeStage.Baby;
        d.Growth = null;
        DemoGrowth.SetSatiety(d, 70); // no well-fed bonus
        DemoGrowth.Begin(d, p.Now);
        long born = p.Now;
        p.At(p.Now + 60);
        d = p.S.Dragon("b");
        Require(DemoGrowth.NextAt(d) == born + whole, "the plain stage");
        int fullness = d.Satiety; long xp = d.Exp;
        Dose("nobody", "TARGET_INVALID"); Dose("b", "INVALID_QUANTITY", 2);
        int left = whole / 4, doses = 0;
        while (left > 0)
        {
            int cut = Math.Min(1800, left);
            Require(DemoGrowth.CatalystCut(p.S.Dragon("b")) == cut, "what the next dose does");
            Dose("b");
            left -= cut; doses++;
            Require(DemoGrowth.NextAt(p.S.Dragon("b")) == born + whole - (whole / 4 - left), "sooner by one dose");
        }
        d = p.S.Dragon("b");
        Dose("b", "TARGET_INVALID");
        Require(p.S.Inventory["ITM_087"] == 9 - doses && d.Satiety == fullness && d.Exp == xp && d.Age == AgeStage.Baby, "only the clock moves");
        p.Reopen();
        Require(DemoGrowth.NextAt(p.S.Dragon("b")) == born + whole * 3 / 4, "kept over a restart");
        p.At(born + whole * 3 / 4 - 1);
        Require(p.S.Dragon("b").Age == AgeStage.Baby, "not a second early");
        p.At(p.Now + 1);
        Require(p.S.Dragon("b").Age == AgeStage.Juvenile && DemoGrowth.CatalystCut(p.S.Dragon("b")) == 1800, "the next stage counts from nothing");
        p.At(DemoGrowth.NextAt(p.S.Dragon("b")) - 100);
        Require(DemoGrowth.CatalystCut(p.S.Dragon("b")) == 100, "no more than what is left");
        Dose("b");
        Require(p.S.Dragon("b").Age == AgeStage.Juvenile, "the server clock does the growing");
        p.At(p.Now + 1);
        Require(p.S.Dragon("b").Age == AgeStage.Adult, "grown up");
        Dose("b", "TARGET_INVALID");
        p.Reopen();
    }

    static void MoreWeekly(string directory)
    {
        using var p = new Player(directory, Start);
        Prepare(p.S, Start);
        p.At(p.Now + 1);
        void Claim(string id, string error = null) => p.Send(QuestCatalog.ClaimEndpoint, id, "period_id=w" + p.S.Quests.WeekId, error);
        p.S.Quests.Weekly["daily_complete"] = 3;
        p.S.Quests.Weekly["rewarded_pve_wins"] = 2;
        Claim("WEEKLY_ENHANCE", "FEATURE_LOCKED");
        p.At(p.Now + 61);
        p.Weekly = true;
        p.Reopen();
        long stones = p.S.Inventory.GetValueOrDefault("ITM_088"), books = p.S.Inventory.GetValueOrDefault("ITM_001");
        Claim("WEEKLY_ENHANCE");
        Claim("WEEKLY_ENHANCE", "ALREADY_CLAIMED");
        Claim("WEEKLY_PVE_BOOKS", "NOT_READY");
        p.S.Quests.Weekly["rewarded_pve_wins"]++;
        Claim("WEEKLY_PVE_BOOKS");
        Require(p.S.Inventory["ITM_088"] == stones + 8 && p.S.Inventory["ITM_001"] == books + 3, "8 stones and 3 books");
        p.At(p.Now + 7 * 86400);
        Claim("WEEKLY_ENHANCE", "NOT_READY"); // a new week counts from nothing

        // Forgotten rewards arrive by mail: two tasks claimed, one only finished, which also opens the chest and the day.
        p.At(QuestProgress.NextWeekAt(p.Now) + 5);
        p.S.Mail.Clear();
        void Daily(string id, string error = null) => p.Send(QuestCatalog.ClaimEndpoint, id, "period_id=d" + p.S.Quests.DayId, error);
        p.S.Quests.Weekly.Clear();
        p.S.Quests.Daily.Clear();
        p.S.Quests.Daily["collect_any"] = 3;
        p.S.Quests.Daily["build_steps_or_pve_win"] = p.S.Quests.Daily["visit_dragon_profile"] = 1;
        p.S.Quests.Daily["collect_food"] = 199;
        Daily("DLY_01"); Daily("DLY_03");
        long lived = p.S.Quests.Lifetime.GetValueOrDefault("daily_complete");
        Require(p.S.Mail.Count == 0, "nothing during the day");
        p.At(QuestProgress.NextDayAt(p.Now) + 5);
        var letter = p.S.Mail.Single();
        Require(letter.Rewards.Single(r => r.Id == "gold").Qty == 120 && letter.Rewards.Single(r => r.Id == "ITM_001").Qty == 1, "one task and the chest");
        Require(letter.ExpiresAt == letter.CreatedAt + 14 * 86400, "two weeks to claim it");
        Require(p.S.Quests.Lifetime["daily_complete"] == lived + 1, "the day counts as complete");
        long gold = p.S.Balance("gold");
        p.Send(MailPresenter.ClaimEndpoint, letter.Id);
        Require(p.S.Balance("gold") == gold + 120, "paid");
        p.Send(MailPresenter.ClaimEndpoint, letter.Id, null, "ALREADY_CLAIMED");
        p.At(QuestProgress.NextDayAt(p.Now) + 5);
        Require(p.S.Mail.Count == 1, "an idle day posts nothing");
        p.S.Mail.Clear();

        p.S.Quests.Weekly.Clear();
        p.S.Quests.Weekly["daily_complete"] = 3;
        p.At(QuestProgress.NextWeekAt(p.Now) + 40 * 86400); // away for weeks
        letter = p.S.Mail.Single();
        Require(letter.Id.StartsWith("QST@w") && letter.CreatedAt == p.Now && letter.Rewards.Single(r => r.Id == "ITM_088").Qty == 8 &&
            letter.Rewards.Single(r => r.Id == "ITM_003").Qty == 3, "milestones, materials and stones in one letter");
        p.At(p.Now + 61);
        p.Reopen();
        Require(p.S.Mail.Count == 1, "posted once");
        p.At(p.Now + 61);
        p.Weekly = false;
        p.Reopen();
        p.S.Quests.Daily["collect_any"] = 3;
        p.At(QuestProgress.NextDayAt(p.Now) + 5);
        Require(p.S.Mail.Count == 1, "closed: as before");

        // A letter that runs out pays by itself, once; text is dropped; at most a hundred letters stay.
        gold = p.S.Balance("gold");
        long left = p.S.Inventory.GetValueOrDefault("ITM_088"), due = letter.Rewards.Where(r => r.Id == "gold").Sum(r => r.Qty);
        p.S.Mail.Add(new MailState { Id = "T_NOTE", Kind = "notice", CreatedAt = p.Now, ExpiresAt = p.Now + 60 });
        p.At(letter.ExpiresAt.Value + 1);
        letter = p.S.Mail.Single();
        Require(letter.ClaimedAt == p.Now && p.S.Inventory.GetValueOrDefault("ITM_088") == left + 8 && p.S.Balance("gold") == gold + due, "paid by itself");
        p.At(p.Now + 61);
        Require(p.S.Inventory.GetValueOrDefault("ITM_088") == left + 8, "paid once");
        for (int i = 0; i < 101; i++)
            p.S.Mail.Add(new MailState { Id = "T_" + i, Kind = "reward", CreatedAt = p.Now + i, Rewards = new[] { new QuestReward { Type = QuestReward.Kind.Resource, Id = "crystal", Qty = 1 } } });
        long crystal = p.S.Balance("crystal");
        p.At(p.Now + 1);
        Require(p.S.Mail.Count == 100 && p.S.Mail[0].Id == "T_1" && p.S.Balance("crystal") == crystal + 1, "the claimed one goes first, then the oldest is paid");
        p.S.Mail.Clear();
        p.Weekly = true;
        p.Reopen();
        using var data = new MemoryStream();
        p.Reply.Write(data);
        data.Position = 0;
        Require(IslandReply.Read(data).State.MoreWeekly, "reaches the player");
    }

    /// <summary>A milestone pays once, with the ones before it, and its title can be worn or hidden (D20-Detail §5).</summary>
    static void Titles(string directory)
    {
        using var p = new Player(directory, Start) { Achieving = true };
        p.Reopen();
        void Claim(string id, string error = null) => p.Send(Achievements.ClaimEndpoint, id, null, error);
        void Wear(string id, string error = null) => p.Send(Achievements.DisplayEndpoint, id, null, error);
        Claim("ACH_031", "FEATURE_LOCKED"); // tutorial first
        Prepare(p.S, Start);
        p.S.Quests.Lifetime.Clear();
        p.S.Quests.Lifetime["build_steps"] = 4;
        Claim("ACH_031", "NOT_READY");
        Claim("ACH_999", "TARGET_INVALID");
        Wear("ACH_031", "NOT_OWNED");
        p.S.Quests.Lifetime["build_steps"] = 17; // done before the player ever looked
        Claim("ACH_034", "NOT_READY");
        long stones = p.S.Inventory.GetValueOrDefault("ITM_006"), food = p.S.Balance("food");
        (p.S.Account.LeaderLevel, p.S.Account.LeaderExp) = (1, 0);
        Claim("ACH_033");
        Require(p.S.Inventory["ITM_006"] == stones + 3 && p.Reply.Receipt.LeaderXp == 600 && p.S.Balance("food") == food, "three milestones at once");
        Require(p.S.Account.LeaderLevel == 2 && p.S.Account.LeaderExp == 400, "the leader learns");
        Require(p.S.Account.TitlesOwned.SetEquals(new[] { "ACH_031", "ACH_032", "ACH_033" }), "three titles");
        Claim("ACH_032", "ALREADY_CLAIMED");
        p.S.Quests.Lifetime["build_steps"] = 50;
        Claim("ACH_040");
        Require(p.S.Inventory["ITM_006"] == stones + 9 && p.S.Inventory["ITM_009"] == 1, "the last one pays another item");
        Wear("ACH_032");
        using (var data = new MemoryStream())
        {
            p.Reply.Write(data);
            data.Position = 0;
            var view = IslandReply.Read(data).State;
            Require(view.AchievementsEnabled && view.Account.EquippedTitle == "ACH_032", "reaches the player");
        }
        Require(Save(p.S)[4] < 21, "the flag is not part of a save");
        p.Achieving = false;
        p.Reopen();
        Require(!p.S.AchievementsEnabled && p.S.Account.EquippedTitle == "ACH_032" && p.S.Account.TitlesOwned.Count == 10, "titles stay for good");
        Wear("", "FEATURE_LOCKED");
        p.Achieving = true;
        p.Reopen();
        Wear("");
        Require(p.S.Account.EquippedTitle == null, "hidden again");
    }

    /// <summary>Story quests count what was done before, open one after another and pay once (S27).</summary>
    static void Story(string directory)
    {
        using var p = new Player(directory, Start) { Story = true };
        p.Reopen();
        void Claim(string id, string error = null) => p.Send(StoryCatalog.ClaimEndpoint, id, "story_quest_id=" + id, error);
        Claim("STQ_001", "FEATURE_LOCKED"); // tutorial first
        Prepare(p.S, Start);
        p.S.Quests.Lifetime.Clear();
        Require(!p.S.Quests.Claimed.ContainsKey("STQ_001"), "nothing claimed yet");
        p.S.Quests.Lifetime["collect_food"] = 199;
        Claim("STQ_001", "NOT_READY");
        p.S.Quests.Lifetime["collect_food"] = 200;
        p.S.Quests.Lifetime["build_steps"] = 4;
        Claim("STQ_002", "NOT_READY"); // the one before is not claimed
        Claim("STQ_999", "NOT_OWNED");
        long gold = p.S.Balance("gold"), exp = p.S.Account.LeaderExp;
        Claim("STQ_001");
        Require(p.S.Balance("gold") == gold + 100 && p.S.Account.LeaderExp == exp + 75, "the reward of the catalog");
        Claim("STQ_001", "ALREADY_CLAIMED");
        Claim("STQ_002");
        Claim("STQ_003"); // the hall was raised long ago
        Claim("STQ_004", "NOT_READY");
        using (var data = new MemoryStream())
        {
            p.Reply.Write(data);
            data.Position = 0;
            var view = IslandReply.Read(data).State;
            Require(view.StoryEnabled && view.Quests.Claimed.ContainsKey("STQ_003"), "reaches the player");
        }
        Require(Save(p.S)[4] < 18, "the flag is not part of a save");
        p.S.Quests.Lifetime["pve_first_wins"] = 2;
        p.Story = false;
        p.Reopen();
        Claim("STQ_004", "FEATURE_LOCKED");
        Require(!p.S.StoryEnabled && p.S.Quests.Claimed.ContainsKey("STQ_003"), "what was claimed stays claimed");
    }

    /// <summary>The first evolution: what it asks for, what it costs, what stays and what grows (D08-Detail).</summary>
    /// <summary>Three dragons, one place in line, two more from research.</summary>
    static void Line(Player p)
    {
        string For(string id) => "node=" + Evolution.Nodes.First(n => n.SpeciesId == p.S.Dragon(id).SpeciesId && Genome.Of(p.S.Dragon(id), n.Locus) >= n.Least).Id;
        void Queue(string id, string error = null) => p.Send(Evolution.QueueEndpoint, id, For(id), error);
        foreach (string id in new[] { "a", "b" }) p.S.Dragon(id).Form = null;
        p.S.Evolution.Reached.Clear();
        foreach (var d in p.S.Dragons.Where(d => d.Form == null)) (d.Level, d.Age) = (20, AgeStage.Adult);
        var three = p.S.Dragons.Where(d => d.Form == null && d.Growth != null).Take(3).Select(d => d.Id).ToArray();
        var (x, y, z) = (three[0], three[1], three[2]);
        p.S.Balances["food"] = p.S.Balances["gold"] = 50000;
        p.Send(Evolution.StartEndpoint, x, For(x));
        Queue(x, "DRAGON_BUSY");
        Queue(y);
        Queue(z, "QUEUE_FULL");
        p.Send(Evolution.StartEndpoint, z, For(z), "BUSY");
        long gold = p.S.Balance("gold");
        Require(gold == 50000 - 2 * Evolution.Tiers[0].Gold && !p.S.Dragon(y).Evolving, "paid in full, lives as usual");
        p.Send(Evolution.UnqueueEndpoint, z, null, "TARGET_INVALID");
        p.Send(Evolution.UnqueueEndpoint, y);
        Require(p.S.Balance("gold") == gold + Evolution.Tiers[0].Gold, "all of it comes back");
        p.S.Research.Levels["TEC_027"] = 1;
        Queue(y);
        Queue(y, "BUSY");
        p.S.Dragon(y).Task = new DragonTask { Kind = "breed", EndAt = Start + 1000 * 86400 }; // busy: the next one passes
        Queue(z);
        byte[] save = Save(p.S);
        Require(save[4] == 20 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v20");
        long end = p.S.Evolution.EndAt;
        p.Evolving = false;
        p.Now = end + 60;
        p.Reopen();
        Require(p.S.Evolution.DragonId == z && p.S.Evolution.EndAt == end + Evolution.Tiers[0].Seconds && p.S.Evolution.Ready.ContainsKey(x) && p.S.Dragon(x).Evolving, "no gap while away");
        p.Send(Evolution.CancelEndpoint, x, null, "JOB_FINISHED");
        p.Send(Evolution.ClaimEndpoint, x);
        Require(p.S.Dragon(x).Form != null && p.S.Evolution.DragonId == z && !p.S.Dragon(x).Evolving, "claimed from the side");
        p.S.Dragon(y).Task = null;
        p.Send(Evolution.CancelEndpoint, z);
        Require(p.S.Evolution.DragonId == y && !p.S.Evolution.HasQueue, "calling one off lets the next begin");
        p.At(p.S.Evolution.EndAt);
        p.Send(Evolution.ClaimEndpoint, y);
        Require(p.S.Evolution.IsDefault(p.S) == false && p.S.Evolution.DragonId == null, "empty again");
    }

    static void Evolve(string directory)
    {
        using var p = new Player(directory, Start) { Evolving = true };
        p.Reopen();
        var node = Evolution.Nodes[0];
        void Go(string id, string form = null, string error = null) => p.Send(Evolution.StartEndpoint, id, "node=" + (form ?? node.Id), error);
        Go("a", null, "FEATURE_LOCKED"); // tutorial first
        Prepare(p.S, Start);
        var a = p.S.Dragon("a");
        a.Level = 14; a.Exp = 7;
        Require(node.SpeciesId == a.SpeciesId && node.Branch == "assault" && Evolution.Nodes.Length == 180, "the catalog");
        Go("x", null, "NOT_OWNED");
        Go("a", "EVO_002", "TARGET_INVALID"); // the second tier is not open
        Go("b", null, "TARGET_INVALID"); // of another species
        Go("a", null, "NOT_READY"); // level
        a.Level = 40; a.Exp = 0; a.NextXp = null;
        a.Age = AgeStage.Baby;
        Go("a", null, "NOT_READY");
        a.Age = AgeStage.Juvenile;
        p.S.Dragon("b").Level = 20;
        Go("b", Evolution.Nodes.First(n => n.SpeciesId == "DRG_003" && n.Branch == "assault").Id, "NOT_READY"); // too weak an attack
        p.S.Account.HqLevel = 4;
        Go("a", null, "HQ_LOCKED");
        p.S.Account.HqLevel = 15;
        a.Task = new DragonTask { Kind = "work", EndAt = Start + 100 };
        Go("a", null, "DRAGON_BUSY");
        a.Task = null;
        p.S.Balances["food"] = Evolution.Tiers[0].Food - 1;
        Go("a", null, "INSUFFICIENT");
        p.S.Balances["food"] = 50000;
        Require(Save(p.S)[4] < 18, "an island without one keeps its save version");

        var battle = new DemoBattle(new BattleOutcome(), P1Rules.Default, 1);
        var plain = battle.FormationStats(p.S, a);
        string body = $"{a.Satiety}/{a.Energy}/{a.Health}";
        long gold = p.S.Balance("gold");
        Go("a");
        Require(p.S.Balance("food") == 50000 - Evolution.Tiers[0].Food && p.S.Balance("gold") == gold - Evolution.Tiers[0].Gold && a.Evolving, "paid when it starts");
        Go("a", null, "BUSY");
        p.S.Dragon("c").Level = 20;
        Go("c", Evolution.Nodes.First(n => n.SpeciesId == "DRG_002" && n.Branch == "assault").Id, "BUSY"); // one on an island
        p.Send(Evolution.ClaimEndpoint, "a", null, "NOT_READY");
        p.Assign("a", p.Of("BLD_004").Id, "DRAGON_BUSY");
        p.Send(Evolution.CancelEndpoint, "c", null, "TARGET_INVALID");
        p.At(p.Now + 3600);
        long food = p.S.Balance("food");
        p.Send(Evolution.CancelEndpoint, "a");
        Require(p.S.Balance("food") == food + Evolution.Tiers[0].Food / 2 && p.S.Balance("gold") == gold - Evolution.Tiers[0].Gold / 2 && !a.Evolving && a.Form == null, "half comes back");
        p.Send(Evolution.CancelEndpoint, "a", null, "TARGET_INVALID");

        Go("a");
        byte[] save = Save(p.S);
        Require(save[4] == 19 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v19");
        p.Evolving = false; // one that runs ends with the flag off
        p.Now += Evolution.Tiers[0].Seconds - 1;
        p.Reopen();
        p.Send(Evolution.ClaimEndpoint, "a", null, "NOT_READY");
        p.At(p.Now + 1);
        p.Send(Evolution.CancelEndpoint, "a", null, "JOB_FINISHED");
        a = p.S.Dragon("a");
        Require($"{a.Satiety}/{a.Energy}/{a.Health}" == body && a.Age == AgeStage.Juvenile, "body stands still: " + body);
        p.Send(Evolution.ClaimEndpoint, "a");
        Require(a.Form == node.Id && !a.Evolving && a.Level == 40 && a.NextXp != null && p.S.Quests.Lifetime["evolve_success"] == 1, "it keeps its level and can go on to learn");
        Require(DemoBattleXp.Plan(a, int.MaxValue).level == 42, "two levels more");
        var strong = battle.FormationStats(p.S, a);
        Require(strong == (plain.hp + plain.hp * node.Hp / 100, plain.atk + plain.atk * node.Atk / 100, plain.def + plain.def * node.Def / 100), $"{plain} became {strong}");
        Go("a", null, "FEATURE_LOCKED");
        p.Evolving = true;
        p.Reopen();
        Go("a", null, "TARGET_INVALID"); // once
        Require(p.S.Dragon("a").Form == node.Id, "saved");
        var view = IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(p.S));
        Require(view.Evolution.Enabled && !view.StoryEnabled && view.Dragon("a").Form == node.Id, "reaches the player");
        Require(Save(p.S)[4] == 19 && view.Evolution.Reached.Contains(node.Id), "the living dragon is record enough");
        p.S.Dragon("a").Form = null; // as if it had been released
        save = Save(p.S);
        Require(save[4] == 32 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v32");
        p.Reopen();
        view = IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(p.S));
        Require(view.Evolution.Reached.Single() == node.Id, "the book remembers");
        Line(p);
    }

    /// <summary>The second form: only when switched on, only along the branch, and its bonus adds to the first.</summary>
    static void EvolveAgain(string directory)
    {
        using var p = new Player(directory, Start) { Evolving = true };
        p.Reopen();
        Prepare(p.S, Start);
        var first = Evolution.Nodes[0];
        var second = Evolution.Nodes.First(n => n.From == first.Id);
        var other = Evolution.Nodes.First(n => n.Tier == 2 && n.SpeciesId == first.SpeciesId && n.Id != second.Id);
        var tier = Evolution.Tiers[1];
        void Go(string error = null, string form = null) => p.Send(Evolution.StartEndpoint, "a", "node=" + (form ?? second.Id), error);
        DragonState A() => p.S.Dragon("a");
        void Purse()
        {
            (p.S.Balances["food"], p.S.Balances["gold"], p.S.Balances["crystal"]) = (tier.Food, tier.Gold, tier.Crystal);
        }
        string Left() => $"{p.S.Balance("food")}/{p.S.Balance("gold")}/{p.S.Balance("crystal")}";
        p.S.Feeding.Enabled = false;
        (A().Level, A().Age) = (40, AgeStage.Adult);
        A().Skills.Clear();
        p.S.Account.HqLevel = 15;
        Purse();
        Go("TARGET_INVALID"); // the first form comes first
        var battle = new DemoBattle(new BattleOutcome(), P1Rules.Default, 1);
        var plain = battle.FormationStats(p.S, A());
        A().Form = first.Id;
        p.S.Evolution.Reached.Add(first.Id);
        Go("FEATURE_LOCKED"); // its own switch
        p.Deeper = true;
        p.Evolving = false;
        p.Reopen();
        Require(!p.S.Evolution.SecondEnabled, "nothing opens without the first tier");
        p.Evolving = true;
        p.Reopen();
        byte[] view = IslandSnapshotCodec.EncodeView(p.S);
        Require(view[4] == 37 && IslandSnapshotCodec.DecodeView(view).Evolution.SecondEnabled && Save(p.S)[4] < 36, "told to the player, never saved");
        p.S.Feeding.Enabled = false;
        Go("TARGET_INVALID", other.Id); // a branch is kept
        Go("NOT_READY"); // no skill yet
        var skill = new DragonSkill { Id = "SKL_001", Level = tier.Skill - 1 };
        A().Skills.Add(skill);
        Go("NOT_READY");
        skill.Level = tier.Skill;
        A().Level = tier.Level - 1;
        Go("NOT_READY");
        A().Level = 40;
        A().Age = AgeStage.Juvenile;
        Go("NOT_READY");
        A().Age = AgeStage.Adult;
        p.S.Account.HqLevel = tier.Hq - 1;
        Go("HQ_LOCKED");
        p.S.Account.HqLevel = 15;
        p.S.Balances["crystal"] = tier.Crystal - 1;
        Go("INSUFFICIENT");
        Purse();
        Go();
        Require(Left() == "0/0/0" && p.S.Evolution.EndAt == p.Now + 43200 && A().Evolving && A().Form == first.Id, "paid, twelve hours: " + Left());
        byte[] save = Save(p.S);
        Require(save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "saved while it runs");
        p.Send(Evolution.CancelEndpoint, "a");
        Require(Left() == "6000/3000/100" && A().Form == first.Id && !A().Evolving, "half comes back, the first form stays: " + Left());

        // In line behind another one, then out again with all of it.
        var c = p.S.Dragon("c");
        (c.Level, c.Age, c.Form) = (20, AgeStage.Adult, null);
        var way = Evolution.Nodes.First(n => n.SpeciesId == c.SpeciesId && n.Tier == 1 && Genome.Of(c, n.Locus) >= n.Least);
        p.S.Balances["food"] = p.S.Balances["gold"] = 50000;
        p.Send(Evolution.StartEndpoint, "c", "node=" + way.Id);
        Purse();
        p.Send(Evolution.QueueEndpoint, "a", "node=" + second.Id);
        Require(Left() == "0/0/0" && !A().Evolving, "waits, paid");
        p.Send(Evolution.UnqueueEndpoint, "a");
        Require(Left() == "12000/6000/200", "all of it comes back: " + Left());
        p.Send(Evolution.QueueEndpoint, "a", "node=" + second.Id);
        p.Deeper = false; // paid ones still go on
        p.At(p.S.Evolution.EndAt);
        Require(p.S.Evolution.DragonId == "a" && p.S.Evolution.Ready.ContainsKey("c"), "its turn");
        p.Now = p.S.Evolution.EndAt;
        p.Reopen();
        p.Send(Evolution.ClaimEndpoint, "a");
        Require(A().Form == second.Id && A().Level == 40 && A().Skills.Count == 1, "a new form, the same dragon");
        Require(DemoBattleXp.Plan(A(), int.MaxValue).level == 44 && Mastery.Cap(A()) == 8, "two more levels and one more mastery each time");
        var strong = battle.FormationStats(p.S, A());
        Require(strong == (plain.hp + plain.hp * 12 / 100, plain.atk + plain.atk * 32 / 100, plain.def + plain.def * 8 / 100), $"{plain} became {strong}");
        Go("TARGET_INVALID", first.Id);
        p.Reopen();
        Require(A().Form == second.Id && p.S.Evolution.Reached.Contains(first.Id) && p.S.Evolution.Reached.Contains(second.Id), "both pages of the book stay");
        Console.WriteLine("PASS second evolutions");
    }

    /// <summary>The third form: its own switch, an Ancient Scale, and a line that proves itself when the egg is laid.</summary>
    static void EvolveThird(string directory)
    {
        using var p = new Player(directory, Start) { Evolving = true, Deeper = true };
        p.Reopen();
        Prepare(p.S, Start);
        var second = Evolution.Nodes.First(n => n.Tier == 2);
        var third = Evolution.Nodes.First(n => n.From == second.Id);
        var tier = Evolution.Tiers[2];
        DragonState A() => p.S.Dragon("a");
        void Go(string error = null) => p.Send(Evolution.StartEndpoint, "a", "node=" + third.Id, error);
        void Purse() => (p.S.Balances["food"], p.S.Balances["gold"], p.S.Balances["crystal"], p.S.Inventory["ITM_008"]) = (tier.Food, tier.Gold, tier.Crystal, 1);
        string Left() => $"{p.S.Balance("food")}/{p.S.Balance("gold")}/{p.S.Balance("crystal")}/{p.S.Inventory["ITM_008"]}";

        // What an egg proves. A draw of 9999 never gives the ancient gene, 0 always does.
        DragonState Parent(string id) => p.S.Dragon(id);
        DemoInheritance Egg(DragonState a, DragonState b, int draw = 9999, Func<string, DragonState> find = null) => new(_ => draw, a, b, P1Rules.Default.Breed, true, find);
        DragonState Child(DemoInheritance birth, params string[] parents)
        {
            var d = new DragonState { Id = "child", SpeciesId = second.SpeciesId, SpeciesName = A().SpeciesName, Rarity = "Common", ElementPrimary = "wood", ParentIds = parents };
            d.Inheritance = birth;
            return d;
        }
        var b = Parent("b");
        Require(Egg(A(), b).Proof == 0 && !Egg(A(), b, 0).Ancient, "plain parents prove nothing");
        A().Form = Evolution.Nodes.First(n => n.Id == second.From).Id;
        Require(Egg(A(), b).Proof == 0, "one evolution is not enough");
        A().Form = second.Id;
        var born = Egg(A(), b);
        Require(born.Proof == 1 && !born.Ancient && Egg(A(), b, 0).Ancient, "a parent is proof");
        A().Form = null;
        Require(Egg(Child(born, "a", "b"), b).Proof == 2 && Egg(Child(Egg(Child(born), b)), b).Proof == 0, "two generations, not three");
        var plain = Child(Egg(A(), b), "a", "b");
        A().Form = second.Id;
        Require(plain.Inheritance.Proof == 0 && Egg(plain, b, 9999, p.S.AnyDragon).Proof == 2, "a grandparent that evolved later proves the next egg, not the one before");
        Require(Egg(Child(Egg(A(), b, 0)), b, 0).Ancient && !Egg(Child(Egg(A(), b, 0)), b).Ancient, "half of the eggs inherit the gene");

        p.S.Feeding.Enabled = false;
        (A().Level, A().Age) = (tier.Level, AgeStage.Adult);
        p.S.Account.HqLevel = tier.Hq;
        Purse();
        Go("FEATURE_LOCKED"); // its own switch
        p.S.Evolution.Reached.Add(second.Id);
        p.Send("dragon.favorite", "a", "on=1"); // saves the island
        p.Deepest = true;
        p.Deeper = false;
        p.Reopen();
        Require(!p.S.Evolution.ThirdEnabled, "nothing opens without the second tier");
        p.Deeper = true;
        p.Reopen();
        p.S.Feeding.Enabled = false;
        // Eight sixes stand for any locus.
        void Birth(DemoInheritance from)
        {
            for (int i = 0; i < from.Potential.Length; i++) from.Potential[i] = 6;
            A().Inheritance = from;
        }
        Birth(plain.Inheritance);
        byte[] view = IslandSnapshotCodec.EncodeView(p.S);
        Require(view[4] == 42 && Save(p.S)[4] < 42 && IslandSnapshotCodec.DecodeView(view).Evolution is { ThirdEnabled: true, Heirs.Count: 0 }, "the switch is told, never saved");
        Go("NOT_READY"); // no such line
        Birth(born);
        byte[] save = Save(p.S);
        Require(save[4] == 42 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))) && IslandSnapshotCodec.Decode(save).Dragon("a").Inheritance.Proof == 1, "save v42");
        Require(IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(p.S)).Evolution.Heirs.Single() == "a", "the player hears who qualifies");
        A().Level = tier.Level - 1;
        Go("NOT_READY");
        A().Level = tier.Level;
        p.S.Account.HqLevel = tier.Hq - 1;
        Go("HQ_LOCKED");
        p.S.Account.HqLevel = tier.Hq;
        p.S.Inventory["ITM_008"] = 0;
        Go("ITEM_MISSING");
        Purse();
        Go();
        Require(Left() == "0/0/0/0" && p.S.Evolution.EndAt == p.Now + 86400, "paid with the scale, one day: " + Left());
        p.Send(Evolution.CancelEndpoint, "a");
        Require(Left() == "40000/25000/750/1" && A().Form == second.Id, "half comes back and the whole scale: " + Left());
        Purse();
        Go();
        p.Deepest = false; // a running one still ends
        p.Now = p.S.Evolution.EndAt;
        p.Reopen();
        p.Send(Evolution.ClaimEndpoint, "a");
        Require(A().Form == third.Id && Evolution.Steps(A()) == 3 && Evolution.Bonus(A().Form).atk == 48, "three forms add up");
        p.Reopen();
        Require(A().Form == third.Id && A().Inheritance.Proof == 1, "saved");

        // One Ancient Scale a day, from stage 15 on.
        var stages = P1Rules.Default.Pve;
        bool Has(QuestReward[] rewards) => rewards.Any(r => r.Id == "ITM_008");
        Require(!Has(DailyScale.With(p.S, stages.Get("PVE_015"))), "not while switched off");
        p.S.Evolution.ThirdEnabled = true;
        Require(!Has(DailyScale.With(p.S, stages.Get("PVE_014"))) && Has(DailyScale.With(p.S, stages.Get("PVE_015"))), "stage 15 and later");
        DailyScale.Note(p.S, new BattleOutcome { Rewards = DailyScale.With(p.S, stages.Get("PVE_016")) });
        Require(!Has(DailyScale.With(p.S, stages.Get("PVE_016"))), "once a day");
        p.At(p.Now + 86400);
        p.S.Evolution.ThirdEnabled = true;
        Require(Has(DailyScale.With(p.S, stages.Get("PVE_016"))), "again tomorrow");
        Console.WriteLine("PASS third evolutions");
    }

    /// <summary>The gift for a form this island never had: once per form, and one more for the first form of a tier.</summary>
    static void EvolveGifts(string directory)
    {
        using var p = new Player(directory, Start) { Gifting = true };
        p.Reopen();
        Require(!p.S.Evolution.RewardsEnabled, "nothing opens without evolution");
        p.Evolving = true;
        p.Reopen();
        Prepare(p.S, Start);
        p.S.Feeding.Enabled = false;
        p.S.Account.HqLevel = 15;
        byte[] view = IslandSnapshotCodec.EncodeView(p.S);
        Require(view[4] == 43 && Save(p.S)[4] < 43 && IslandSnapshotCodec.DecodeView(view).Evolution.RewardsEnabled, "told to the player, never saved");
        var ways = Evolution.Nodes.Where(n => n.SpeciesId == p.S.Dragon("a").SpeciesId && n.Tier == 1).ToArray();
        string Bag() => $"{p.S.Inventory.GetValueOrDefault("ITM_006")}/{p.S.Inventory.GetValueOrDefault("ITM_007")}";
        long Xp(DragonState d) => d.Exp + Enumerable.Range(1, d.Level - 1).Sum(level => (long)Math.Floor(100 * Math.Pow(level, 1.35)));
        // Everything a dragon needs, then the whole evolution. Returns what it learned.
        long Evolve(string id, EvolutionNode node)
        {
            var d = p.S.Dragon(id);
            // At the level cap of a common dragon: only the new form lets it learn again.
            (d.SpeciesId, d.Rarity, d.Level, d.Exp, d.NextXp, d.Age, d.Form) = (node.SpeciesId, "Common", 30, 0, null, AgeStage.Adult, node.From);
            for (int i = 0; i < d.Inheritance?.Potential.Length; i++) d.Inheritance.Potential[i] = 6;
            foreach (string res in new[] { "food", "gold", "crystal" }) p.S.Balances[res] = 50000;
            long before = Xp(d);
            p.Send(Evolution.StartEndpoint, id, "node=" + node.Id);
            p.At(p.S.Evolution.EndAt);
            p.Send(Evolution.ClaimEndpoint, id);
            Require(p.S.Dragon(id).Form == node.Id, "a new form");
            return Xp(p.S.Dragon(id)) - before;
        }
        var fits = ways.Where(n => Genome.Of(p.S.Dragon("a"), n.Locus) >= n.Least).ToArray();
        long got = Evolve("a", fits[0]);
        Require(got == 1000 && Bag() == "2/1", $"a form and a tier: {got} {Bag()}");
        Require(p.Reply.Receipt.DragonXp["a"] == 1000 && p.Reply.Receipt.ItemDelta["ITM_006"] == 2, "the receipt says so");
        p.Reopen();
        p.S.Feeding.Enabled = false;
        got = Evolve("b", fits[0]);
        Require(got == 0 && Bag() == "2/1", $"once, also for another dragon: {got} {Bag()}");
        var other = Evolution.Nodes.First(n => n.Tier == 1 && n.SpeciesId != fits[0].SpeciesId && n.Least <= 0 || n.Tier == 1 && n.Id != fits[0].Id && Genome.Of(new DragonState { Id = "b", SpeciesId = n.SpeciesId, Rarity = "Common" }, n.Locus) >= n.Least);
        got = Evolve("b", other);
        Require(got == 1000 && Bag() == "4/1", $"another form, the same tier: {got} {Bag()}");
        p.Gifting = false;
        p.Reopen();
        Require(!p.S.Evolution.RewardsEnabled && Bag() == "4/1", "switched off, nothing is taken back");
        Console.WriteLine("PASS evolution gifts");
    }

    /// <summary>The other branch at the same tier for half the price, and lifetime tries with up to three more for essence.</summary>
    static void Branches(string directory)
    {
        using var p = new Player(directory, Start) { Branching = true };
        p.Reopen();
        Require(!p.S.Evolution.BranchEnabled, "nothing opens without evolution");
        (p.Evolving, p.Deeper, p.Deepest, p.Gifting) = (true, true, true, true);
        p.Reopen();
        Prepare(p.S, Start);
        p.S.Feeding.Enabled = false;
        p.S.Account.HqLevel = 40;
        DragonState A() => p.S.Dragon("a");
        EvolutionNode[] Line(string branch) => Evolution.Nodes.Where(n => n.SpeciesId == A().SpeciesId && n.Branch == branch).OrderBy(n => n.Tier).ToArray();
        var (one, two) = (Line("assault"), Line("guardian"));
        void Fill(EvolutionTier price, int part)
        {
            (p.S.Balances["food"], p.S.Balances["gold"], p.S.Balances["crystal"]) = (price.Food / part, price.Gold / part, price.Crystal / part);
        }
        string Left() => $"{p.S.Balance("food")}/{p.S.Balance("gold")}/{p.S.Balance("crystal")}";
        void Switch(EvolutionNode to, string error = null) => p.Send(Evolution.SwitchEndpoint, "a", "node=" + to.Id, error);
        void Again() { p.Reopen(); p.S.Feeding.Enabled = false; }
        var tier = Evolution.Tiers[0];
        (A().Level, A().Exp, A().NextXp, A().Age, A().Rarity) = (44, 0, null, AgeStage.Adult, "Common");
        A().Skills.Clear();
        A().Skills.Add(new DragonSkill { Id = "SKL_001", Level = 5 });
        var parent = p.S.Dragons.First(d => P1Rules.Default.Breed.Outcomes(A().SpeciesId, d.SpeciesId) != null);
        string born = parent.Form;
        parent.Form = Evolution.Nodes.First(n => n.SpeciesId == parent.SpeciesId && n.Tier == 2).Id; // the line for a third form
        A().Inheritance = new DemoInheritance(_ => 0, A(), parent, P1Rules.Default.Breed, true);
        parent.Form = born;
        Array.Fill(A().Inheritance.Potential, 6);
        Fill(tier, 2);
        Switch(two[0], "TARGET_INVALID"); // nothing to switch from
        Require(Save(p.S)[4] < 44 && IslandSnapshotCodec.EncodeView(p.S)[4] == 44, "an untouched island saves as before");
        A().Form = one[0].Id;
        p.S.Evolution.Reached.Add(one[0].Id);
        Switch(one[0], "TARGET_INVALID");
        Switch(two[1], "TARGET_INVALID"); // a tier up is an evolution
        Array.Fill(A().Inheritance.Potential, 0);
        Switch(two[0], "NOT_READY"); // the gene of the other branch still counts
        Array.Fill(A().Inheritance.Potential, 6);
        p.S.Balances["food"]--;
        Switch(two[0], "INSUFFICIENT");
        p.S.Balances["food"]++;

        // Half the price and twelve hours. Calling it off gives half of that back, and neither try nor wait.
        Switch(two[0]);
        Require(Left() == "0/0/0" && p.S.Evolution.EndAt == p.Now + 12 * 3600, "half the price, twelve hours");
        Again();
        Require(A().Evolving && A().Form == one[0].Id && Save(p.S)[4] == 44, "a switch survives a restart");
        p.Send(Evolution.CancelEndpoint, "a");
        Require(Left() == $"{tier.Food / 4}/{tier.Gold / 4}/0" && A().Tries == null && Evolution.TriesLeft(A()) == 2, "called off");
        Fill(tier, 2);
        Switch(two[0]);
        p.At(p.S.Evolution.EndAt - 1);
        p.Send(Evolution.ClaimEndpoint, "a", null, "NOT_READY");
        p.At(p.S.Evolution.EndAt);
        long rest = p.Now + 7 * 86400;
        p.S.Quests.Lifetime.Remove("evolve_success");
        p.Send(Evolution.ClaimEndpoint, "a");
        Require(A().Form == two[0].Id && Evolution.Steps(A()) == 1 && Evolution.TriesLeft(A()) == 1, "the other branch, one try less");
        Require(Evolution.Bonus(A().Form) == (two[0].Hp, two[0].Atk, two[0].Def), "the old bonus is gone");
        Require(!p.S.Quests.Lifetime.ContainsKey("evolve_success"), "a switch is no new evolution");
        Require(p.Reply.Receipt.ItemDelta["ITM_006"] == 2 && !p.Reply.Receipt.ItemDelta.ContainsKey("ITM_007"), "a form the book did not have, not a new tier");
        Again();
        Fill(tier, 2);
        Switch(one[0], "NOT_READY");
        p.At(rest - 1);
        Fill(tier, 2);
        Switch(one[0], "NOT_READY");
        p.At(rest);
        p.S.Feeding.Enabled = false;
        Fill(tier, 2);
        Switch(one[0]);
        p.At(p.S.Evolution.EndAt);
        p.Send(Evolution.ClaimEndpoint, "a");
        Require(p.Reply.Receipt.ItemDelta.Count == 0 && p.Reply.Receipt.DragonXp.Count == 0, "back to a known form: no second gift");

        // One evolution and two switches: the tries are gone until essence opens another.
        tier = Evolution.Tiers[1];
        Fill(tier, 1);
        p.Send(Evolution.StartEndpoint, "a", "node=" + one[1].Id, "NO_EVOLUTION_ATTEMPT");
        p.Send(Evolution.QueueEndpoint, "a", "node=" + one[1].Id, "NO_EVOLUTION_ATTEMPT");
        p.S.Inventory.Remove("ITM_007");
        p.Send(Evolution.ExtendEndpoint, "a", null, "ITEM_MISSING");
        p.S.Inventory["ITM_007"] = 4;
        for (int i = 1; i <= 3; i++) p.Send(Evolution.ExtendEndpoint, "a");
        p.Send(Evolution.ExtendEndpoint, "a", null, "NOT_READY");
        Require(p.S.Inventory["ITM_007"] == 1 && Evolution.TriesLeft(A()) == 3, "three more at most");
        p.Send(Evolution.StartEndpoint, "a", "node=" + one[1].Id);
        p.Send(Evolution.QueueEndpoint, "a", "node=" + one[1].Id, "DRAGON_BUSY");
        p.At(p.S.Evolution.EndAt);
        p.Send(Evolution.ClaimEndpoint, "a");
        tier = Evolution.Tiers[2];
        Fill(tier, 1);
        p.S.Inventory["ITM_008"] = 1;
        p.Send(Evolution.StartEndpoint, "a", "node=" + one[2].Id);
        p.At(p.S.Evolution.EndAt);
        p.Send(Evolution.ClaimEndpoint, "a");
        // The top form switches as well, and the one ancient scale has no half.
        p.At(Math.Max(p.Now, A().Tries.NextSwitchAt));
        p.S.Feeding.Enabled = false;
        p.Deepest = false;
        Again();
        Switch(two[2], "FEATURE_LOCKED");
        p.Deepest = true;
        Again();
        Fill(tier, 2);
        p.S.Inventory.Remove("ITM_008");
        Switch(two[2]);
        Require(Left() == "0/0/0", "half of the third tier, no item");
        // Another dragon joins the line: the finished switch waits outside the slot.
        var b = p.S.Dragon("b");
        (b.Level, b.Age) = (30, AgeStage.Adult);
        var way = Evolution.Nodes.First(n => n.SpeciesId == b.SpeciesId && n.Tier == 1 && Genome.Of(b, n.Locus) >= n.Least);
        Fill(Evolution.Tiers[0], 1);
        p.Send(Evolution.QueueEndpoint, "b", "node=" + way.Id);
        p.At(p.S.Evolution.EndAt);
        Require(p.S.Evolution.Ready["a"] == two[2].Id && p.S.Evolution.DragonId == "b", "done and out of the way");
        Again();
        p.Send(Evolution.ClaimEndpoint, "a");
        Require(A().Form == two[2].Id && Evolution.TriesLeft(A()) == 0, "every try used");
        p.At(A().Tries.NextSwitchAt);
        p.Send(Evolution.ClaimEndpoint, "b");
        Fill(tier, 2);
        Switch(one[2], "NO_EVOLUTION_ATTEMPT");

        // Off again: nothing new starts, what was opened stays.
        p.Branching = false;
        Again();
        Switch(one[2], "FEATURE_LOCKED");
        p.Send(Evolution.ExtendEndpoint, "b", null, "FEATURE_LOCKED");
        Require(A().Tries.Extra == 3 && A().Tries.Switches == 3, "kept");
        A().Tries.Extra = 4;
        try { IslandSnapshotCodec.Decode(Save(p.S)); Require(false, "a fourth extra try must not load"); }
        catch (InvalidDataException) { }
        A().Tries.Extra = 3;
        Console.WriteLine("PASS branch switches and extra tries");
    }

    /// <summary>One jump over four days gives the same island as looking in every few minutes.</summary>
    static void SameAwayAsWatching(string root)
    {
        IslandState Play(string name, long step)
        {
            using var p = new Player(Path.Combine(root, name), Start);
            Prepare(p.S, Start);
            // Buffers large enough that shifts, not full buffers, set the rhythm.
            foreach (string type in new[] { "BLD_004", "BLD_005" })
            {
                var b = p.Of(type);
                b.Level = 12;
                var level = BuildingCatalog.P1.Get(type).Level(12);
                b.RatePerHourMilli = (long)Math.Round(level.RatePerHour * 1000);
                b.BufferCap = level.Capacity;
            }
            p.S.Dragon("a").Age = AgeStage.Baby;
            p.Assign("a", p.Of("BLD_004").Id);
            p.Assign("b", p.Of("BLD_005").Id);
            for (int visit = 1; visit <= 8; visit++)
            {
                long next = Start + visit * 9 * Hour;
                while (p.Now + step < next) p.At(p.Now + step);
                p.At(next);
                p.Send(BuildingPresenter.CollectEndpoint, p.Of("BLD_004").Id);
                p.Send(BuildingPresenter.CollectEndpoint, p.Of("BLD_005").Id);
            }
            return p.S;
        }
        var away = Play("Đi vắng", long.MaxValue / 2);
        var watching = Play("Ngồi xem", 397);
        foreach (var d in away.Dragons)
        {
            var o = watching.Dragon(d.Id);
            Require((d.Age, d.Satiety, d.Energy, d.Task?.BuildingId, d.Task?.EndAt) == (o.Age, o.Satiety, o.Energy, o.Task?.BuildingId, o.Task?.EndAt),
                $"{d.Id}: {(d.Age, d.Satiety, d.Energy, d.Task?.BuildingId, d.Task?.EndAt)} is not {(o.Age, o.Satiety, o.Energy, o.Task?.BuildingId, o.Task?.EndAt)}");
        }
        foreach (string res in new[] { "gold", "food" })
            Require(Math.Abs(away.Balance(res) - watching.Balance(res)) <= 8, $"{res}: {away.Balance(res)} is not {watching.Balance(res)}");
    }
}
