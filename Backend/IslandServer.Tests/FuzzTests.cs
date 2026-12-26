using System.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer.Tests;

// Seeded fuzzing of what an island process parses and executes. One process
// owns one island and one thread serializes every command (RoomWorker), so the
// C# counterpart of Go's unrecoverable "concurrent map writes" cannot occur;
// what remains is an unexpected exception that marks the session failed. The
// frame decoder may only refuse; game rules may only accept or reject.
//
// Longer local run: WINGS_FUZZ_ITERATIONS=200000 WINGS_FUZZ_SEED=7 dotnet ...Tests.dll
internal static class FuzzTests
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static int Setting(string name, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : fallback;

    internal static void Run()
    {
        int iterations = Setting("WINGS_FUZZ_ITERATIONS", 4000);
        int seed = Setting("WINGS_FUZZ_SEED", 20261221);
        Frames(new Random(seed), iterations * 5, seed);
        Commands(new Random(seed + 1), iterations, seed);
        Console.WriteLine($"PASS fuzz frames and commands (seed {seed}, {iterations} commands)");
    }

    static void Frames(Random rand, int iterations, int seed)
    {
        var valid = new MemoryStream();
        new IslandRequest
        {
            Sequence = 3, Id = Guid.NewGuid().ToString("N"), Uid = "u", Endpoint = "UI_bag_use",
            Target = "ITM_002", Payload = "item_id=ITM_002&quantity=1"
        }.Write(valid);
        byte[] baseline = valid.ToArray();
        for (int i = 0; i < iterations; i++)
        {
            byte[] bytes;
            switch (rand.Next(4))
            {
                case 0: bytes = new byte[rand.Next(64)]; rand.NextBytes(bytes); break;
                case 1:
                    bytes = (byte[])baseline.Clone();
                    for (int k = rand.Next(1, 6); k > 0; k--) bytes[rand.Next(bytes.Length)] = (byte)rand.Next(256);
                    break;
                case 2: bytes = baseline[..rand.Next(baseline.Length)]; break;
                default:
                    // Hostile length prefixes on otherwise valid fields.
                    bytes = (byte[])baseline.Clone();
                    int at = 12 + rand.Next(Math.Max(1, bytes.Length - 16));
                    BitConverter.GetBytes(rand.Next(4) switch { 0 => -1, 1 => int.MaxValue, 2 => 1 << 20, _ => rand.Next() })
                        .CopyTo(bytes, Math.Min(at, bytes.Length - 4));
                    break;
            }
            try { IslandRequest.Read(new MemoryStream(bytes, false)); }
            catch (Exception e) when (e is EndOfStreamException or InvalidDataException or DecoderFallbackException) { }
            catch (Exception e)
            {
                throw new InvalidOperationException($"Frame decoder seed {seed} #{i}: {Convert.ToHexString(bytes)}", e);
            }
        }
    }

    static readonly string[] Endpoints =
    {
        BagPresenter.UseEndpoint, "UI_breed_confirm", "UI_building_build", "UI_building_cancel", "UI_building_collect",
        "UI_building_upgrade", "UI_craft_confirm", "UI_dragon_profile_roster_move", "UI_gear_view_enhance",
        "UI_gear_view_equip", "UI_gear_view_preset_apply", "UI_gear_view_unequip", "UI_hatch_claim", "UI_hatch_start",
        "UI_mail_claim", "UI_mail_claim_all", "UI_pve_resolve", "UI_quest_claim", "UI_skills_equip", "UI_skills_learn",
        "UI_skills_upgrade", "UI_dragon_profile_feed", "UI_island_feed_all", "UI_island_harvest_all", "leader.create",
        "battle.resolve", "UI_story_claim", "building.move", "dragon.assign_task", "dragon.rest", "dragon.release", "dragon.autofeed_settings", "dragon.represent", "dragon.favorite", "skill.template_save", "skill.template_apply", "mail.delete_read", "layout.edit", "building.assign_dragon", "dragon.rename", "building.finish_free", "building.specialize", "build.queue", "build.unqueue", "research.start", "no.such.endpoint", "",
    };

    static readonly string[] Keys =
    {
        "item_id", "quantity", "target_id", "preview_id", "job_id", "dragon_id", "egg_id", "nest_id", "parent_a_id",
        "parent_b_id", "gear_id", "gear_ids", "skill_id", "skill_ids", "slot", "slot_id", "preset_index", "recipe_id",
        "stage_id", "lineup", "tactics", "config_version", "mode", "name", "template", "target_level",
        "expected_revision", "confirm", "swap_dragon_id", "scroll_id", "destination", "x", "y", "rot", "index", "spec", "tech", "level",
    };

    static string Junk(Random rand) => rand.Next(8) switch
    {
        0 => "",
        1 => "-1",
        2 => long.MaxValue.ToString(),
        3 => "2147483648",
        4 => "<size=9999>",
        5 => ",,,",
        6 => new string('9', rand.Next(1, 40)),
        _ => rand.Next(-5, 1000).ToString(),
    };

    static void Commands(Random rand, int iterations, int seed)
    {
        const long now = 1_800_000_000;
        IslandState s = null;
        FakeServer server = null;
        for (int i = 0; i < iterations; i++)
        {
            if (i % 200 == 0)
            {
                s = (i / 200 % 3) switch { 0 => FakeIsland.Create(now), 1 => FakeIsland.CreateBreeding(now), _ => FakeIsland.CreateGrowth(now) };
                server = new FakeServer(s, P1Rules.Default, () => now + i, breedDraw: n => rand.Next(Math.Max(1, n)));
            }
            var ids = new List<string>();
            ids.AddRange(s.Jobs.Select(j => j.Id));
            ids.AddRange(s.Dragons.Select(d => d.Id));
            ids.AddRange(s.Buildings.Select(b => b.Id));
            ids.AddRange(s.Eggs.Select(e => e.Id));
            ids.AddRange(s.Gear.Select(g => g.Id));
            ids.AddRange(s.Mail.Select(m => m.Id));
            ids.AddRange(s.Inventory.Keys);
            string Pick() => rand.Next(4) == 0 || ids.Count == 0 ? Junk(rand) : ids[rand.Next(ids.Count)];

            string endpoint = Endpoints[rand.Next(Endpoints.Length)];
            var payload = new StringBuilder();
            for (int k = rand.Next(6); k > 0; k--)
            {
                if (payload.Length > 0) payload.Append(rand.Next(10) == 0 ? "&&" : "&");
                payload.Append(Keys[rand.Next(Keys.Length)]).Append('=')
                    .Append(rand.Next(2) == 0 ? Pick() : Junk(rand));
            }
            string target = rand.Next(5) == 0 ? null : Pick();
            string text = rand.Next(8) == 0 ? null : payload.ToString();
            FakeReceipt receipt;
            try
            {
                receipt = server.Resolve(Guid.NewGuid().ToString("N"), endpoint, target, text);
                if (receipt.Accepted && !receipt.Pending) FakeServer.Apply(s, receipt);
            }
            catch (Exception e)
            {
                throw new InvalidOperationException($"Command seed {seed} #{i}: {endpoint} target={target} payload={text}", e);
            }
            Require(receipt.Accepted || !string.IsNullOrEmpty(receipt.ErrorCode), $"#{i} {endpoint}: rejection without a code");
            foreach (var kv in s.Inventory) Require(kv.Value >= 0, $"#{i} {endpoint}: negative item {kv.Key}");
            foreach (var kv in s.Balances) Require(kv.Value >= 0, $"#{i} {endpoint}: negative balance {kv.Key}");
        }
    }
}
