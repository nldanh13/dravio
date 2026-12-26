using System.Text.RegularExpressions;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer.Tests;

// Random commands against a rich island with every post-P1 feature on, through the session the player uses.
// Most commands are well formed, so they get past the parsers. Whatever happens:
//   nothing goes negative, a rejection leaves the island exactly as it was, and reopening the save restores it.
//
// Longer local run: WINGS_FUZZ_ITERATIONS=200000 WINGS_FUZZ_SEED=7 dotnet run -c Release --project Backend/IslandServer.Tests -- --fuzz
internal static class LateFuzzTests
{
    const long Start = 1_800_000_000;

    // "endpoint|target|payload". {name} is replaced by a likely value of that kind.
    static readonly string[] Shapes =
    {
        "UI_building_build||type={type}&x={xy}&y={xy}&rot={rot}", "UI_building_upgrade|{b}|", "UI_building_cancel||job_id={job}&preview_id=local", "UI_building_collect|{b}|",
        "UI_island_harvest_all||", "UI_island_feed_all||", "UI_dragon_profile_feed|{d}|", "UI_dragon_profile_feed|{d}|nourish={n}", "UI_bag_use|{item}|item_id={item}&quantity={n}&target_id={d}",
        "UI_bag_use||item_id={fast}&quantity={n}&target_id={job}&preview_id=local", "UI_craft_confirm||recipe_id={recipe}&quantity={n}&preview_id=local",
        "UI_hatch_start|{egg}|egg_id={egg}&slot_id=1&preview_id=pv_{egg}", "UI_hatch_claim||job_id={job}", "UI_breed_confirm||{pair}",
        "UI_dragon_profile_roster_move|{me}|dragon_id={me}&destination={roster}&expected_revision={rev}", "UI_dragon_profile_roster_move|{me}|dragon_id={me}&destination={roster}&expected_revision={rev}&swap_dragon_id={d}",
        "UI_skills_learn|{me}|dragon_id={me}&skill_id={skill}&scroll_id={item}", "UI_skills_learn|{me}|dragon_id={me}&{scroll}", "UI_skills_teach|{me}|dragon_id={me}&{lesson}", "UI_skills_teach|{me}|dragon_id={me}&skill_id={skill}&teacher_id={d}", "UI_skills_upgrade|{me}|dragon_id={me}&skill_id={skill}&target_level={n}", "UI_skills_upgrade|{me}|dragon_id={me}&{better}",
        "UI_skills_equip|{me}|dragon_id={me}&skill_ids={skill},{skill},,", "skill.template_save|{d}|template={set}&skill_ids={skill},{skill}", "skill.template_apply|{d}|template={set}",
        "UI_gear_view_equip||dragon_id={d}&gear_id={g}&slot={slot}", "UI_gear_view_unequip||dragon_id={d}&slot={slot}", "UI_gear_view_preset_apply||dragon_id={d}&preset_index={n}&gear_ids={outfit}",
        "UI_gear_view_enhance||gear_id={g}&target_level={n}&preview_id=local", "UI_gear_view_socket||gear_id={forged}&socket={two}&gem={gem}", "UI_gear_view_unsocket||gear_id={forged}&socket={two}",
        "UI_gear_view_rarity_upgrade||{merge}", "blueprint.unlock|{gear}|", "forge.claim|{craft}|", "UI_mail_claim|{mail}|", "UI_mail_claim_all||", "mail.delete_read||",
        "UI_quest_claim|{quest}|quest_id={quest}&period_id={period}", "UI_story_claim|{story}|story_quest_id={story}", "achievement.claim|{ach}|", "title.display|{title}|",
        "UI_pve_resolve|{stage}|stage_id={stage}&lineup={d},{d},{d},,&tactics={tactic}&config_version={config}", "pve.trial|{stage}|stage_id={stage}&lineup={d},{d},{d},,&tactics={tactic}&config_version={config}",
        "research.start||slot={two}&{study}", "research.queue||slot={busy}&{study}", "research.cancel||slot={busy}", "research.unqueue||slot={busy}", "research.finish||slot={busy}",
        "mission.preview||{errand}&dragon_ids={d}", "mission.preview||{errand}&dragon_ids={d},{d}", "mission.preview||poi_id={poi}&dragon_ids={d}&mission_type={mission}&tier={n}", "mission.start||preview_id={preview}", "mission.recall||mission_id={trip}",
        "core.tend|{me}|dragon_id={me}", "core.tend||dragon_id=", "core.shelter||storm_at={storm}", "core.defend||storm_at={storm}&dragon_ids={d},{d}",
        "building.move|{b}|x={xy}&y={xy}&rot={rot}", "building.assign_builder|{site}|count={n}", "building.assign_dragon|{site}|dragon={d}", "building.finish_free|{site}|", "building.specialize|{special}", "building.specialize_cancel|{b}|",
        "build.queue|{b}|", "build.queue||type={type}&x={xy}&y={xy}&rot={rot}", "build.unqueue|{waiting}", "build.raise|{later}",
        "dragon.assign_task|{d}|building={b}", "dragon.rest|{d}|", "dragon.release|{d}|", "dragon.represent|{d}|", "dragon.favorite|{d}|on={bit}", "dragon.rename|{d}|name=Mây {n}", "dragon.autofeed_settings||enabled={bit}&below={pct}&to={pct}",
        "dragon.analyze_gene|{d}|gene={gene}", "UI_evolve_confirm|{me}|node={form}", "UI_evolve_change_branch|{me}|node={branch}", "UI_evolve_add_attempt|{d}|", "UI_evolve_cancel|{me}|", "UI_evolve_claim|{d}|", "evolve.queue|{me}|node={form}", "evolve.unqueue|{me}|",
        "island.expand||", "island.clear_obstacle|{wild}|", "island.place_road||{xy},{xy};{xy},{xy}", "island.place_road||{xy},{xy}", "island.remove_road||{road}",
        "decor.place|{decor}|x={xy}&y={xy}&rot={rot}", "decor.move|{piece}|x={xy}&y={xy}&rot={rot}", "decor.store|{piece}|",
        "layout.save|{n}|name=Mùa {n}", "layout.save|{n}|", "layout.activate|{n}|", "layout.edit|{n}|building={b}&x={xy}&y={xy}", "layout.edit|{n}|decor={decor}&x={xy}&y={xy}", "layout.edit|{n}|road={xy},{xy}&on={bit}",
        "scroll.claim|{gift}|", "scroll.choose|{item}|", "event.claim|{n}|week={week}", "event.claim|{n}|return={n}", "cosmetic.wear|{look}|", "cosmetic.wear|{wear}|", "event.claim||holiday={holiday}",
    };

    // Half of the time the next command answers the last one that was accepted: cancel it, queue behind it, help it along.
    static readonly Dictionary<string, string[]> FollowUps = new()
    {
        ["research.start"] = ["research.queue", "research.cancel", "research.finish", "UI_bag_use", "core.defend"], ["research.queue"] = ["research.unqueue", "research.cancel", "research.finish"],
        ["UI_evolve_change_branch"] = ["UI_evolve_cancel"], ["UI_evolve_confirm"] = ["UI_evolve_cancel", "evolve.queue"], ["evolve.queue"] = ["evolve.unqueue"],
        ["building.specialize"] = ["building.specialize_cancel"], ["build.queue"] = ["build.queue", "build.raise", "build.unqueue"],
        ["UI_building_build"] = ["building.assign_dragon", "UI_bag_use"], ["UI_building_upgrade"] = ["building.assign_dragon", "building.assign_builder", "building.finish_free", "UI_bag_use", "UI_building_cancel"],
        ["UI_craft_confirm"] = ["UI_gear_view_socket", "UI_gear_view_rarity_upgrade"], ["UI_gear_view_socket"] = ["UI_gear_view_unsocket", "UI_gear_view_rarity_upgrade"],
        ["core.tend"] = ["core.defend", "core.shelter"], ["mission.preview"] = ["mission.start"], ["mission.start"] = ["mission.recall"],
    };

    // "endpoint code": why the server said no, to see what keeps a kind of command from getting through.
    static readonly SortedDictionary<string, int> Refusals = new(StringComparer.Ordinal);

    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Late fuzz: " + message);
    }

    static int Setting(string name, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : fallback;

    internal static void Run(string root)
    {
        int iterations = Setting("WINGS_FUZZ_ITERATIONS", 4000), seed = Setting("WINGS_FUZZ_SEED", 20261225);
        var accepted = new SortedDictionary<string, int>(StringComparer.Ordinal);
        KnownAbsences(root);
        for (int round = 0; round * 1000 < iterations; round++)
            Play(Path.Combine(root, "Phá " + round), new Random(seed + round), Math.Min(1000, iterations - round * 1000), $"seed {seed} round {round}", accepted);
        string[] never = Shapes.Select(s => s.Split('|')[0]).Distinct().Where(e => !accepted.ContainsKey(e)).ToArray();
        if (Environment.GetEnvironmentVariable("WINGS_FUZZ_ITERATIONS") != null) foreach (string kind in never) Console.WriteLine($"never accepted: {kind} {string.Join(", ", Refusals.Where(r => r.Key.StartsWith(kind + " ")).Select(r => $"{r.Key.Split(' ')[1]} {r.Value}"))}");
        Require(iterations < 4000 || accepted.Count >= 68, $"only {accepted.Count} kinds of command got through");
        Console.WriteLine($"PASS late fuzz (seed {seed}, {iterations} commands, {accepted.Count} kinds accepted)");
    }

    // One bit per feature. A real server turns them on one by one, and may turn one off again.
    static IslandSession Open(string directory, Func<long> clock, int on)
    {
        int next = 0;
        bool Flag() => (on >> next++ & 1) != 0;
        return new(directory, clock, expeditions: Flag(), survival: Flag(), research: Flag(), decorations: Flag(), genetics: Flag(), story: Flag(), evolution: Flag(),
            achievements: Flag(), events: Flag(), forge: Flag(), scrolls: Flag(), weekly: Flag(), festivals: Flag(), layouts: Flag(), mastery: Flag(), statuses: Flag(),
            secondForms: Flag(), history: Flag(), skillSets: Flag(), memories: Flag(), thirdForms: Flag(), formRewards: Flag(), branches: Flag());
    }

    static void Play(string directory, Random rand, int count, string label, SortedDictionary<string, int> accepted)
    {
        long now = Start + rand.Next(400) * 86400L;
        // Three islands in four have everything on; the others change features each time the save is reopened.
        bool mixed = rand.Next(4) == 0;
        int on = -1;
        var session = Open(directory, () => now, on);
        try
        {
            var reply = session.Handle(new IslandRequest());
            Enrich(reply.State, now, rand);
            reply = session.Handle(new IslandRequest());
            // The first research command, even a refused one, lays out the empty slots.
            reply = session.Handle(new IslandRequest { Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1, Endpoint = ResearchState.UnqueueEndpoint, Payload = "slot=1" });
            string last = "", focus = null;
            for (int i = 0; i < count; i++)
            {
                var core = reply.State.Core;
                if (core.StormAt > now && rand.Next(10) == 0) now = core.StormAt + 1;
                else if (rand.Next(6) == 0) now += rand.Next(5) switch { 0 => 1, 1 => 600, 2 => 7200, 3 => 86400, _ => rand.Next(1, 4000) };
                // Just before something ends: a free finish is near, and the end itself falls between two commands.
                else if (rand.Next(12) == 0 && NextEnd(reply.State, now) is long end and > 0) now = Math.Max(now, end - rand.Next(120));
                // Queued work the last command set free starts with this read, so it does not count as a change of the next one.
                reply = session.Handle(new IslandRequest());
                var s = reply.State;
                string[] choice = Shapes;
                bool follow = rand.Next(2) == 0 && FollowUps.ContainsKey(last);
                if (follow) choice = Array.FindAll(Shapes, x => Array.IndexOf(FollowUps[last], x.Split('|')[0]) >= 0);
                string chosen = choice[rand.Next(choice.Length)];
                string[] shape = chosen.Replace("{waiting}", Value("waiting", s, rand)).Replace("{later}", Value("later", s, rand)).Replace("{special}", Value("special", s, rand)).Split('|');
                string me = follow && s.Dragon(focus) != null ? focus : Value("d", s, rand); // the dragon the whole command is about
                string Fill(string text) => text.Length == 0 ? null : Regex.Replace(text, @"\{(\w+)\}", m => m.Groups[1].Value == "me" ? me : m.Groups[1].Value == "form" ? Form(s, me, rand) : m.Groups[1].Value == "branch" ? Branch(s, me) : m.Groups[1].Value == "better" ? Better(s, me, rand) : follow && last != "build.queue" && m.Groups[1].Value == "b" && s.Building(focus) != null ? focus : Value(m.Groups[1].Value, s, rand));
                var q = new IslandRequest
                {
                    Id = Guid.NewGuid().ToString("N"), Uid = s.Account.Uid, Sequence = reply.Sequence + 1,
                    Endpoint = shape[0], Target = Fill(shape[1]), Payload = Fill(shape.Length > 2 ? shape[2] : "")
                };
                string where = $"{label} #{i} {q.Endpoint} target={q.Target} payload={q.Payload}";
                byte[] before = IslandSnapshotCodec.Encode(s);
                try { reply = session.Handle(q); }
                catch (Exception e) { throw new InvalidOperationException("Late fuzz: " + where, e); }
                if (Environment.GetEnvironmentVariable("WINGS_FUZZ_FRAMES") is { Length: > 0 } frames)
                {
                    // What the player's phone receives, for Client/tools/check-monkey.mjs.
                    Directory.CreateDirectory(frames);
                    using var frame = File.Create(Path.Combine(frames, $"{Path.GetFileName(directory).Split(' ')[^1].PadLeft(3, '0')}-{i:0000}.bin"));
                    reply.Write(frame);
                }
                s = reply.State;
                Require(reply.Receipt != null, where + ": no receipt");
                var receipt = reply.Receipt;
                foreach (var kv in s.Inventory) Require(kv.Value >= 0, $"{where}: negative item {kv.Key}");
                foreach (var kv in s.Balances) Require(kv.Value >= 0, $"{where}: negative balance {kv.Key}");
                byte[] after = IslandSnapshotCodec.Encode(s);
                if (reply.Receipt.Accepted)
                {
                    accepted[q.Endpoint] = accepted.GetValueOrDefault(q.Endpoint) + 1;
                    (last, focus) = (q.Endpoint, q.Target);
                }
                else
                {
                    string why = q.Endpoint + " " + receipt.ErrorCode;
                    Refusals[why] = Refusals.GetValueOrDefault(why) + 1;
                    Require(!string.IsNullOrEmpty(reply.Receipt.ErrorCode), where + ": rejection without a code");
                    Require(before.AsSpan().SequenceEqual(after), $"{where}: rejected with {reply.Receipt.ErrorCode} but the island changed:{Differences(before, after)}");
                }
                Again(rand.Next(4) == 0);
                if (rand.Next(10) != 0) continue;
                after = IslandSnapshotCodec.Encode(session.Handle(new IslandRequest()).State);
                session.Dispose();
                if (rand.Next(6) == 0) Away(directory, now, on, rand, $"{label} #{i}");
                bool same = !mixed || rand.Next(2) == 0;
                if (!same) on = rand.Next(3) == 0 ? -1 : rand.Next(1 << 23);
                try { session = Open(directory, () => now, on); reply = session.Handle(new IslandRequest()); }
                catch (Exception e) { throw new InvalidOperationException("Late fuzz: the save does not open after " + where, e); }
                Require(!same || after.AsSpan().SequenceEqual(IslandSnapshotCodec.Encode(reply.State)), where + ": reopening changed the island:" + Differences(after, IslandSnapshotCodec.Encode(reply.State)));
                Again(same); // the server stopped before the answer reached the phone

                // A phone that heard no answer sends the same command again: same answer, and nothing happens twice.
                void Again(bool send)
                {
                    if (!send) return;
                    var first = receipt;
                    byte[] once = IslandSnapshotCodec.Encode(session.Handle(new IslandRequest()).State);
                    reply = session.Handle(q);
                    Require(reply.Receipt != null && reply.Receipt.RequestId == q.Id && reply.Receipt.Accepted == first.Accepted && reply.Receipt.ErrorCode == first.ErrorCode, $"{where}: sent again, the answer changed to {reply.Receipt?.ErrorCode ?? "none"}");
                    Require(once.AsSpan().SequenceEqual(IslandSnapshotCodec.Encode(reply.State)), $"{where}: sent again, it happened twice:{Differences(once, IslandSnapshotCodec.Encode(reply.State))}");
                    // Nor can another command ride on an answered number.
                    var other = Array.FindAll(Shapes, x => !x.StartsWith(q.Endpoint + "|"))[rand.Next(20)].Split('|');
                    var forged = new IslandRequest { Id = rand.Next(2) == 0 ? q.Id : Guid.NewGuid().ToString("N"), Uid = q.Uid, Sequence = q.Sequence, Endpoint = other[0], Target = q.Target, Payload = q.Payload };
                    reply = session.Handle(forged);
                    Require(once.AsSpan().SequenceEqual(IslandSnapshotCodec.Encode(reply.State)), $"{where}: {forged.Endpoint} rode on its number:{Differences(once, IslandSnapshotCodec.Encode(reply.State))}");
                    reply = session.Handle(new IslandRequest());
                }
            }
            session.Dispose();
            for (int i = 0; i < 3; i++) Away(directory, now, on, rand, label);
        }
        finally { session.Dispose(); }
    }

    // What long absences used to lose, one island each.
    static void KnownAbsences(string root)
    {
        void Leave(string name, long now, long seconds, Action<IslandState> arrange, string first = null, string payload = null)
        {
            string directory = Path.Combine(root, name);
            var rand = new Random(1);
            using (var session = Open(directory, () => now, -1))
            {
                session.Handle(new IslandRequest());
                var s = session.Handle(new IslandRequest()).State;
                Enrich(s, now, rand);
                foreach (var tech in ResearchCatalog.P2.All) if (tech.Playable) s.Research.Levels[tech.Id] = tech.Levels.Length;
                var reply = session.Handle(new IslandRequest());
                void Send(string endpoint, string text)
                {
                    reply = session.Handle(new IslandRequest { Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1, Endpoint = endpoint, Payload = text });
                    Require(reply.Receipt.Accepted, $"{name}: {endpoint} {reply.Receipt.ErrorCode}");
                }
                if (first != null) Send(first, payload);
                // Nothing else may happen soon, or it would settle the island by chance.
                reply.State.Work.Posts.Clear();
                reply.State.Wild.NextSpawnAt = now + 10 * 86400;
                arrange(reply.State);
                Send(AutoFeed.Endpoint, "enabled=0&below=40&to=80"); // any command writes the save
            }
            Away(directory, now, -1, rand, name, seconds);
        }
        BuildingState Farm(IslandState s) => s.Buildings.First(b => b.TypeId == "BLD_004");
        void Upgrade(IslandState s, long end) => s.Jobs.Add(new JobState { Id = "JOB_AWAY", Kind = JobKind.Upgrade, TargetId = Farm(s).Id, BuildingName = new("Nông trại", "Farm"), TargetLevel = Farm(s).Level + 1, StartAt = end - 600, EndAt = end });
        const long Noon = Start - Start % 86400 + 43200;
        Leave("Lên cấp rồi nghiên cứu xong", Noon, 7200, s =>
        {
            Upgrade(s, Noon + 60);
            var tech = ResearchCatalog.P2.All.First(x => x.Playable && x.Effects.Any(e => e.Stat == BuildingCatalog.P1.Get(Farm(s).TypeId).Produces + "_production"));
            s.Research.Levels[tech.Id] = tech.Levels.Length - 1;
            s.Research.Slots.Clear();
            s.Research.Slots.Add(new ResearchSlot { TechId = tech.Id, Level = tech.Levels.Length, StartAt = Noon - 600, EndAt = Noon + 3600 });
            foreach (var b in s.Buildings) (b.CarryMilli, b.LastSettledAt) = (0, Noon);
        });
        Leave("Việc ngày xong trước nửa đêm", Noon, 2 * 86400, s =>
        {
            Upgrade(s, Noon + 3600);
            foreach (var q in P1Rules.Default.Quests.Daily) s.Quests.Daily[q.Event] = q.Threshold - 1;
        });
        Leave("Rồng về nhận việc", Noon, 3600, s =>
        {
            foreach (var d in s.Dragons) if (d.Id != "DRG_F1") d.Energy = 0;
            foreach (var b in s.Buildings) (b.CarryMilli, b.LastSettledAt) = (0, Noon);
            s.Work.Posts[Farm(s).Id] = new WorkPost();
        }, "core.tend", "dragon_id=DRG_F1");
    }

    // Time away must count exactly like time spent watching: one copy of the island is looked at now and then, the other only at the end.
    static void Away(string directory, long now, int on, Random rand, string label, long seconds = 0)
    {
        long end = now + (seconds > 0 ? seconds : rand.Next(3) switch { 0 => rand.Next(60, 7200), 1 => rand.Next(7200, 86400), _ => rand.Next(86400, 5 * 86400) });
        byte[] Live(string name, bool watching)
        {
            string copy = directory + name;
            if (Directory.Exists(copy)) Directory.Delete(copy, true);
            foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
            {
                string to = Path.Combine(copy, Path.GetRelativePath(directory, file));
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(file, to);
            }
            long at = now;
            using var session = Open(copy, () => at, on);
            session.Handle(new IslandRequest());
            while (watching && at < end)
            {
                at = Math.Min(end, at + rand.Next(1, (int)Math.Max(2, (end - now) / 200)));
                session.Handle(new IslandRequest());
            }
            at = end;
            return IslandSnapshotCodec.Encode(session.Handle(new IslandRequest()).State);
        }
        byte[] watched = Live(" xem", true), away = Live(" vắng", false);
        // Not the same by nature: random ids, when a letter was sent or a gift booked, and the fraction of a health that heals bit by bit.
        string found = Differences(watched, away, (path, x, y) => path.Contains("Revision") || x is string id && id.StartsWith("JOB_Q") || path.EndsWith("At") && path.StartsWith(".Mail") || path.StartsWith(".Quests.Claimed[") ||
            path.EndsWith("_health") || path.EndsWith(".Health") && Math.Abs(Convert.ToInt64(x) - Convert.ToInt64(y)) <= 1);
        Require(found.EndsWith("encoding)"), $"{label}: {end - now} seconds away are not worth the same as watching:{found}");
    }

    /// <summary>The fields that differ between two saves, for the failure message.</summary>
    static string Differences(byte[] a, byte[] b, Func<string, object, object, bool> skip = null)
    {
        var found = new List<string>();
        void Walk(object x, object y, string path, int depth)
        {
            if (found.Count >= 8 || depth > 8 || Equals(x, y) || skip != null && skip(path, x, y)) return;
            if (x == null || y == null || x is string || x.GetType().IsPrimitive || x.GetType().IsEnum) { found.Add($"{path} {x ?? "null"} -> {y ?? "null"}"); return; }
            if (x is System.Collections.IEnumerable xs && y is System.Collections.IEnumerable ys)
            {
                var left = xs.Cast<object>().ToArray(); var right = ys.Cast<object>().ToArray();
                if (left.Length != right.Length) { found.Add($"{path} {left.Length} -> {right.Length} items"); return; }
                for (int i = 0; i < left.Length; i++) Walk(left[i], right[i], $"{path}[{i}]", depth + 1);
                return;
            }
            foreach (var f in x.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                Walk(f.GetValue(x), f.GetValue(y), $"{path}.{f.Name}", depth + 1);
        }
        Walk(IslandSnapshotCodec.Decode(a), IslandSnapshotCodec.Decode(b), "", 0);
        return found.Count == 0 ? " (nothing but the encoding)" : " " + string.Join("; ", found);
    }

    /// <summary>Turns a saved island into a late one, for Client/tools/check-monkey.mjs --live.</summary>
    internal static void Seed(string saves, int seed)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string directory = Path.GetDirectoryName(Directory.GetFiles(saves, "island.sav", SearchOption.AllDirectories).Single());
        using var session = Open(directory, () => now, -1);
        Enrich(session.Handle(new IslandRequest()).State, now, new Random(seed));
        var reply = session.Handle(new IslandRequest());
        // Only a command writes the save; the first research command, even a refused one, lays out the empty slots.
        session.Handle(new IslandRequest { Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1, Endpoint = ResearchState.UnqueueEndpoint, Payload = "slot=1" });
    }

    /// <summary>A late island: Main Hall 25, a herd of three ages, every item, some gear and every stage won.</summary>
    static void Enrich(IslandState s, long now, Random rand)
    {
        var grown = FakeIsland.CreateGrowth(now);
        s.Buildings.Clear(); s.Buildings.AddRange(grown.Buildings);
        s.Jobs.Clear();
        s.Account.TutorialDone = true;
        s.Account.BuildersOwned = rand.Next(1, 4); // one builder leaves a queue
        s.Buildings.First(b => b.TypeId == BuildingCatalog.Hq).Level = s.Account.HqLevel = 25;
        AddAcademy(s, rand);
        s.Dragons.Clear();
        s.Memories.Items.Clear(); s.Memories.Won.Clear(); // they belong to the dragons that just left
        string[] species = { "DRG_001", "DRG_002", "DRG_003", "DRG_006", "DRG_011", "DRG_016" };
        for (int i = 0; i < 10; i++)
        {
            var d = FakeIsland.CreateGrowth(now).Dragons[0];
            d.Id = "DRG_F" + i; d.SpeciesId = species[i % species.Length]; d.Task = null; d.Evolving = false; d.Growth = null;
            d.Age = i == 7 ? AgeStage.Baby : AgeStage.Adult; d.Level = Math.Min(45, 10 + i * 5); d.Energy = d.Satiety = d.Health = 100;
            string extra = $"SKL_{rand.Next(3, 25):000}";
            if (SkillCatalog.P1.Get(extra) != null && !d.Skills.Exists(k => k.Id == extra)) d.Skills.Add(new DragonSkill { Id = extra });
            foreach (var known in d.Skills) known.Level = Math.Max(known.Level, rand.Next(1, 5)); // from level 3 a dragon can teach
            DemoGrowth.Begin(d, now);
            s.Dragons.Add(d);
        }
        // Two grown ones wait for their third form: one has the line for it, the other does not.
        foreach (var d in s.Dragons.GetRange(8, 2))
        {
            (d.Level, d.Exp, d.Form) = (44, 0, Evolution.Nodes.First(n => n.SpeciesId == d.SpeciesId && n.Tier == 2).Id);
            s.Evolution.Reached.Add(d.Form);
        }
        var heir = s.Dragons[8];
        heir.Inheritance = new DemoInheritance(rand.Next, heir, s.Dragons.First(d => P1Rules.Default.Breed.Outcomes(heir.SpeciesId, d.SpeciesId) != null), P1Rules.Default.Breed, true);
        for (int i = 0; i < heir.Inheritance.Potential.Length; i++) heir.Inheritance.Potential[i] = 6;
        s.Account.RepresentativeDragonId = "DRG_F0";
        foreach (string res in new[] { "gold", "food", "wood", "stone", "crystal" }) s.Balances[res] = 5_000_000;
        for (int i = 1; i <= 100; i++) if (rand.Next(4) != 0) s.Inventory[$"ITM_{i:000}"] = rand.Next(1, 60);
        for (int i = 1; i <= 12; i++) s.Gear.Add(new GearState { Id = "G" + i, DefId = $"GEA_{(i + 2) / 3:000}" });
        foreach (var tech in ResearchCatalog.P2.All) if (tech.Playable && (tech.Id == "TEC_023" || rand.Next(3) != 0)) s.Research.Levels[tech.Id] = rand.Next(1, tech.Levels.Length + 1);
        foreach (string title in new[] { "ACH_001", "ACH_002" }) s.Account.TitlesOwned.Add(title);
        s.World.Discovered.Add(WorldMapPresenter.HomeId);
        for (int i = 1; i <= 26; i++) if (WorldCatalog.P2Preview.Get($"POI_{i:000}") != null) s.World.Discovered.Add($"POI_{i:000}");
        foreach (var stage in P1Rules.Default.Pve.Stages) if (rand.Next(4) != 0) s.Pve.FirstWins.Add(stage.Id);
        s.Quests.Weekly[Scrolls.WeeklyEvent] = Scrolls.WeeklyWins;
        s.Quests.Weekly["daily_complete"] = 5;
        s.Wild.NextSpawnAt = now + 3600;
        s.NotifyChanged();
    }

    static void AddAcademy(IslandState s, Random rand)
    {
        s.Buildings.RemoveAll(b => b.TypeId == ResearchCatalog.AcademyType);
        for (int at = 0; at < 64 * 64; at++)
        {
            string site = $"type={ResearchCatalog.AcademyType}&x={at % 64}&y={at / 64}&rot=0";
            if (FakeServer.CheckSite(s, BuildingCatalog.P1, site, out var def, out int x, out int y, out int rot) != null) continue;
            s.Buildings.Add(new BuildingState { Id = "B_ACADEMY", TypeId = def.TypeId, Level = rand.Next(1, def.MaxLevel + 1), X = x, Y = y, Rotation = rot });
            return;
        }
        throw new InvalidOperationException("Late fuzz: no room for the Academy");
    }

    /// <summary>When the first running step, research or trip ends, 0 without one.</summary>
    static long NextEnd(IslandState s, long now) =>
        s.Jobs.Select(j => j.EndAt).Concat(s.Research.Slots.Where(r => r.TechId != null).Select(r => r.EndAt)).Concat(s.World.Missions.Select(m => m.ReturnAt))
            .Where(end => end > now && end < Workforce.Waiting).DefaultIfEmpty().Min();

    /// <summary>A place on the map with the kind of trip it takes now.</summary>
    static string Errand(IslandState s, Random rand)
    {
        var poi = WorldCatalog.P2Preview.Get($"POI_{rand.Next(1, 27):000}");
        if (poi == null || poi.Id == WorldMapPresenter.HomeId) return "poi_id=NOPE&mission_type=gather";
        string type = WorldMapPresenter.MissionType(s, poi);
        return $"poi_id={poi.Id}&mission_type={type}" + (poi.Id == Expeditions.RuinId ? $"&tier={rand.Next(1, 4)}" : "");
    }

    /// <summary>Three pieces of one slot and rarity that nobody wears, when the bag has them.</summary>
    static string Merge(IslandState s, Random rand)
    {
        var free = s.Gear.Where(g => g.DragonId == null).GroupBy(g => (GearCatalog.P1.Get(g.DefId).Slot, GearCatalog.P1.Get(g.DefId).Rarity)).Where(g => g.Count() >= 3).ToArray();
        if (free.Length == 0) return "gear_id=NOPE&with=NOPE&output=GEA_011";
        var three = free[rand.Next(free.Length)].OrderBy(_ => rand.Next()).Take(3).ToArray();
        return $"gear_id={three[0].Id}&with={three[1].Id},{three[2].Id}&output=GEA_{rand.Next(11, 41):000}";
    }

    static string Form(IslandState s, string dragon, Random rand)
    {
        var d = s.Dragon(dragon);
        var nodes = Evolution.Nodes.Where(n => d == null || n.SpeciesId == d.SpeciesId && n.From == d.Form).ToArray();
        return nodes.Length == 0 ? "NOPE" : nodes[rand.Next(nodes.Length)].Id;
    }

    static string Branch(IslandState s, string dragon)
    {
        var now = Evolution.Nodes.FirstOrDefault(n => n.Id == s.Dragon(dragon)?.Form);
        return Evolution.Nodes.FirstOrDefault(n => now != null && n.SpeciesId == now.SpeciesId && n.Tier == now.Tier && n != now)?.Id ?? "NOPE";
    }

    static string ScrollOf(int n) => $"skill_id=SKL_{n:000}&scroll_id=ITM_{n + 20:000}";

    /// <summary>The next level of something the player may study now, mostly.</summary>
    static string Study(IslandState s, Random rand)
    {
        int Known(string id) => s.Research.Levels.GetValueOrDefault(id);
        var open = ResearchCatalog.P2.All.Where(t => t.Playable && Known(t.Id) < t.Levels.Length && t.Prerequisites.All(p => Known(p.Item1) >= p.Item2)).ToArray();
        string tech = open.Length == 0 || rand.Next(5) == 0 ? $"TEC_{rand.Next(1, 53):000}" : open[rand.Next(open.Length)].Id;
        return $"tech={tech}&level={Known(tech) + 1}";
    }

    static string Lesson(IslandState s, Random rand)
    {
        var teacher = s.Dragons[rand.Next(s.Dragons.Count)];
        return $"skill_id={(teacher.Skills.Count == 0 ? "NOPE" : teacher.Skills[rand.Next(teacher.Skills.Count)].Id)}&teacher_id={teacher.Id}";
    }

    static string Better(IslandState s, string dragon, Random rand)
    {
        var skills = s.Dragon(dragon)?.Skills;
        var known = skills == null || skills.Count == 0 ? null : skills[rand.Next(skills.Count)];
        return $"skill_id={known?.Id ?? "NOPE"}&target_level={(known?.Level ?? 0) + 1}";
    }

    static string Pair(IslandState s, Random rand)
    {
        DragonState a = s.Dragons[rand.Next(s.Dragons.Count)], b = s.Dragons[rand.Next(s.Dragons.Count)];
        return $"parent_a_id={a.Id}&parent_b_id={b.Id}&preview_id={BreedPresenter.PreviewId(s, a, b)}";
    }

    static string Value(string kind, IslandState s, Random rand)
    {
        string Of(IEnumerable<string> list) { var all = list.ToArray(); return all.Length == 0 || rand.Next(40) == 0 ? "NOPE" : all[rand.Next(all.Length)]; }
        string Numbered(string prefix, int last) => $"{prefix}_{rand.Next(1, last + 1):000}";
        return kind switch
        {
            "d" => Of(s.Dragons.Concat(s.Preserved).Select(d => d.Id)),
            "b" => Of(s.Buildings.Select(b => b.Id)),
            "g" => Of(s.Gear.Select(g => g.Id)),
            "egg" => Of(s.Eggs.Select(e => e.Id)),
            "job" => Of(s.Jobs.Select(j => j.Id).Concat(s.Research.Slots.Where(r => r.TechId != null).Select(r => "research." + r.TechId))),
            "mail" => Of(s.Mail.Select(m => m.Id)),
            "wild" => Of(s.Wild.Items.Keys),
            "piece" => Of(s.Decor.Items.Keys),
            "decor" => Of(Decorations.All.Select(d => d.Id)),
            "trip" => Of(s.World.Missions.Select(m => m.Id)),
            "preview" => s.World.Preview?.Id ?? "NOPE",
            "storm" => s.Core.StormAt.ToString(),
            "skill" => rand.Next(2) == 0 ? Of(s.Dragons.SelectMany(d => d.Skills).Select(k => k.Id)) : Numbered("SKL", 50),
            "type" => Numbered("BLD", 12),
            "item" => Numbered("ITM", 100),
            "gear" => Numbered("GEA", 50),
            "recipe" => Numbered("REC", 42),
            "tech" => Numbered("TEC", 52),
            "poi" => Numbered("POI", 26),
            "stage" => Numbered("PVE", 12),
            "quest" => Numbered("QST", 60),
            "story" => Numbered("STQ", 30),
            "ach" => Numbered("ACH", 40),
            "special" => Of(s.Buildings.SelectMany(b => Specializations.Rows.Where(x => x.TypeId == b.TypeId).Select(x => $"{b.Id}|spec={x.Id}"))),
            "busy" => Math.Max(0, s.Research.Slots.FindIndex(r => r.TechId != null)).ToString(),
            "roster" => rand.Next(2) == 0 ? "active" : "preserved",
            "mission" => new[] { "gather", "scout", "guard", "ruin" }[rand.Next(4)],
            "tactic" => new[] { "nearest", "lowest_hp" }[rand.Next(2)],
            "slot" => new[] { "attack", "defense", "support" }[rand.Next(3)],
            "set" => rand.Next(2) == 0 ? "combat" : "work",
            "gene" => new[] { "horn", "tail", "eye", "pattern", "activity" }[rand.Next(5)],
            "wear" => new[] { "badge", "frame", "card", "outfit" }[rand.Next(4)],
            "look" => Of(s.Festival.Owned),
            "week" => s.Festival.Week.ToString(),
            "holiday" => s.Festival.Holiday ?? "NOPE",
            "gift" => new[] { "PVE_003:ITM_063", "PVE_004:ITM_064", "PVE_005:ITM_065", "PVE_008:ITM_068" }[rand.Next(4)],
            "period" => rand.Next(3) switch { 0 => "w" + s.Quests.WeekId, 1 => "d" + s.Quests.DayId, _ => "" },
            "road" => Of(s.Roads.Tiles.Keys).Replace(':', ','),
            "pair" => Pair(s, rand),
            "scroll" => ScrollOf(rand.Next(44, 51)),
            "lesson" => Lesson(s, rand),
            "study" => Study(s, rand),
            "two" => rand.Next(2).ToString(),
            "fast" => Of(P1Rules.Default.Items.All.Where(i => i.UseAction == "job.speedup").Select(i => i.Id)),
            "site" => Of(s.Buildings.Where(b => s.BuildJobOn(b.Id) != null).Select(b => b.Id)),
            "gem" => $"ITM_{rand.Next(14, 17):000}",
            "craft" => Of([Forge.WeeklyId, Forge.BlueprintId]),
            "forged" => Of(s.Forge.Makes.Where(m => m.Value.Gems.Length > 0).Select(m => m.Key)),
            "outfit" => string.Join(",", GearCatalog.Slots.Select(slot => rand.Next(3) == 0 ? "" : Of(s.Gear.Where(g => GearCatalog.P1.Get(g.DefId).Slot == slot).Select(g => g.Id)))),
            "merge" => Merge(s, rand),
            "title" => Of(s.Account.TitlesOwned),
            "errand" => Errand(s, rand),
            // A step may only pass one of another building.
            "later" => Enumerable.Range(1, Math.Max(0, s.Builds.Orders.Count - 1)).Where(i => s.Builds.Orders[i - 1].BuildingId != s.Builds.Orders[i].BuildingId)
                .Select(i => $"{s.Builds.Orders[i].BuildingId}|index={i}").DefaultIfEmpty("NOPE|index=0").MinBy(_ => rand.Next()),
            "waiting" => s.Builds.Orders.Count == 0 ? "NOPE|index=0" : Of(s.Builds.Orders.Select((o, i) => $"{o.BuildingId}|index={i}")),
            "config" => P1Rules.Default.DataVersion,
            "rev" => s.Revision.ToString(),
            "rot" => (rand.Next(4) * 90).ToString(),
            "xy" => rand.Next(10, 54).ToString(),
            "pct" => rand.Next(0, 101).ToString(),
            "bit" => rand.Next(2).ToString(),
            _ => rand.Next(0, 5).ToString(),
        };
    }
}
