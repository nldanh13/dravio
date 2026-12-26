using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.IslandServer;

namespace WingsToLight.QA.Playtester;

/// <summary>Where commands go: the server class with a virtual clock, or the real server process.</summary>
internal interface ILink : IDisposable
{
    IslandReply Send(IslandRequest request);
}

/// <summary>Same IslandSession and wire codec as production; only the clock is supplied by the test.</summary>
internal sealed class ClockLink : ILink
{
    readonly IslandSession _session;
    public ClockLink(string directory, Func<long> clock) =>
        _session = new IslandSession(directory, clock, expeditions: false, survival: false, decorations: true, genetics: true, evolution: true);

    public IslandReply Send(IslandRequest request)
    {
        using var wire = new MemoryStream();
        request.Write(wire);
        wire.Position = 0;
        using var reply = new MemoryStream();
        _session.Handle(IslandRequest.Read(wire)).Write(reply);
        reply.Position = 0;
        return IslandReply.Read(reply);
    }

    public void Dispose() => _session.Dispose();
}

/// <summary>The shipped executable over its private pipes, on the machine clock.</summary>
internal sealed class ProcessLink : ILink
{
    readonly Process _process;

    public ProcessLink(string directory)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            ArgumentList = { typeof(IslandSession).Assembly.Location, "--island", directory },
            UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, CreateNoWindow = true
        };
        start.Environment.Remove("WINGS_EXPEDITIONS");
        start.Environment.Remove("WINGS_SURVIVAL");
        start.Environment["WINGS_DECORATIONS"] = "1";
        start.Environment["WINGS_GENETICS"] = "1";
        start.Environment["WINGS_EVOLUTION"] = "1";
        start.Environment["WINGS_EVOLUTION_E2"] = "1";
        start.Environment["WINGS_EVOLUTION_E3"] = "1";
        start.Environment["WINGS_EVOLUTION_REWARDS"] = "1";
        start.Environment["WINGS_EVOLUTION_BRANCH"] = "1";
        _process = Process.Start(start);
    }

    public IslandReply Send(IslandRequest request)
    {
        request.Write(_process.StandardInput.BaseStream);
        _process.StandardInput.BaseStream.Flush();
        return Task.Run(() => IslandReply.Read(_process.StandardOutput.BaseStream))
            .WaitAsync(TimeSpan.FromSeconds(20)).GetAwaiter().GetResult();
    }

    /// <summary>Send without waiting for the answer, then kill the process: the power cut a player can get.</summary>
    public void SendAndKill(IslandRequest request, int delayMs)
    {
        request.Write(_process.StandardInput.BaseStream);
        _process.StandardInput.BaseStream.Flush();
        if (delayMs > 0) Thread.Sleep(delayMs);
        Kill();
    }

    /// <summary>The connection drops in the middle of a frame.</summary>
    public void SendHalf(IslandRequest request, Random random)
    {
        using var wire = new MemoryStream();
        request.Write(wire);
        _process.StandardInput.BaseStream.Write(wire.GetBuffer(), 0, random.Next(1, (int)wire.Length));
        _process.StandardInput.Close();
        if (!_process.WaitForExit(10000)) throw new TimeoutException("Server did not stop after a broken frame");
    }

    public void Kill()
    {
        _process.Kill();
        _process.WaitForExit();
    }

    public void Dispose()
    {
        try
        {
            if (_process.HasExited) return;
            _process.StandardInput.Close();
            if (_process.WaitForExit(10000)) return;
            _process.Kill();
            throw new TimeoutException("Server did not stop after its pipe closed");
        }
        finally { _process.Dispose(); }
    }
}

/// <summary>One virtual player. Checks the books after every reply, whatever the scenario does.</summary>
internal sealed class Island : IDisposable
{
    public static readonly P1Rules Rules = P1Rules.Default;
    static readonly HashSet<string> Catalog = LoadErrorCatalog();

    readonly Report _report;
    readonly string _name;
    ILink _link;
    public IslandReply Now { get; private set; }
    public IslandState S => Now.State;
    public long Time => Now.Now;
    public int Sent, Accepted, Rejected;
    public readonly SortedDictionary<string, int> Errors = new(StringComparer.Ordinal);
    public IslandRequest Last { get; private set; }

    public Island(string name, Report report, ILink link)
    {
        _name = name;
        _report = report;
        _link = link;
        Read();
    }

    static HashSet<string> LoadErrorCatalog()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Root, "GameData/GCD-1.0/error_catalog.json")));
        return doc.RootElement.GetProperty("data").EnumerateArray().Select(x => x.GetProperty("id").GetString()).ToHashSet();
    }

    /// <summary>Close the current link first: the server allows one owner per island.</summary>
    public void Use(Func<ILink> open)
    {
        _link?.Dispose();
        _link = open();
        Read();
    }

    /// <summary>Attach to a reopened island whose last command was already checked by the caller.</summary>
    public void Rebase(Func<ILink> open)
    {
        _link?.Dispose();
        _link = open();
        Now = null;
        Read();
    }

    /// <summary>The link died; keep the last known state so the next link can be compared with it.</summary>
    public void Drop() { _link?.Dispose(); _link = null; }

    public IslandReply Read() => Settle(new IslandRequest(), "read");

    public IslandRequest Next(string endpoint, string target = null, string payload = null) => new()
    {
        Sequence = Now.Sequence + 1, Id = Guid.NewGuid().ToString("N"), Uid = S.Account.Uid,
        Endpoint = endpoint, Target = target, Payload = payload
    };

    public FakeReceipt Do(string endpoint, string target = null, string payload = null) => Send(Next(endpoint, target, payload));

    public FakeReceipt Do(WingsToLight.Domain.ViewModels.ActionVM action) => Do(action.Endpoint, action.TargetId, action.Payload);

    public FakeReceipt Send(IslandRequest request)
    {
        Last = request;
        Sent++;
        var receipt = Settle(request, request.Endpoint).Receipt;
        if (receipt == null)
        {
            _report.Break("Lệnh ghi không có biên nhận", $"{_name}: {Describe(request)}", Describe(request));
            return new FakeReceipt { ErrorCode = "NO_RECEIPT" };
        }
        if (receipt.Accepted) { Accepted++; return receipt; }
        Rejected++;
        string code = receipt.ErrorCode ?? "(null)";
        Errors[code] = Errors.GetValueOrDefault(code) + 1;
        if (!Catalog.Contains(code))
            _report.Break("Mã lỗi ngoài error_catalog: " + code, $"{_name}: {Describe(request)}", Describe(request));
        else if (PlayerError.Key(code) == PlayerError.FallbackKey)
            _report.Note(Severity.Minor, "Mã lỗi không có câu riêng cho người chơi: " + code, Describe(request), Describe(request));
        return receipt;
    }

    public static string Describe(IslandRequest q) => $"{q.Endpoint} target={q.Target ?? "-"} payload={q.Payload ?? "-"}";

    IslandReply Settle(IslandRequest request, string what)
    {
        var before = Now;
        var reply = _link.Send(request);
        if (reply.Error != null) throw new InvalidOperationException($"{_name}: server error {reply.Error} after {what}");
        Now = reply;
        Audit(before, reply, request);
        return reply;
    }

    void Audit(IslandReply before, IslandReply after, IslandRequest request)
    {
        string where = $"{_name}, seq {after.Sequence}, {(request.IsRead ? "đọc trạng thái" : Describe(request))}";
        void Bad(string title, string detail) => _report.Break(title, detail + " · " + where, Describe(request));

        var s = after.State;
        foreach (var kv in s.Balances) if (kv.Value < 0) Bad("Tài nguyên âm: " + kv.Key, kv.Value.ToString());
        foreach (var kv in s.Inventory) if (kv.Value < 0) Bad("Vật phẩm âm: " + kv.Key, kv.Value.ToString());
        foreach (var d in s.Dragons.Concat(s.Preserved))
            if (d.Satiety is < 0 or > 100 || d.Energy is < 0 or > 100 || d.Health is < 30 or > 100 || d.Level < 1)
                Bad("Chỉ số rồng ngoài khoảng", $"{d.Id} no={d.Satiety} sức={d.Energy} khỏe={d.Health} cấp={d.Level}");
        Unique("rồng", s.Dragons.Concat(s.Preserved).Select(d => d.Id));
        Unique("trứng", s.Eggs.Select(e => e.Id).Concat(s.Jobs.Where(j => j.Kind == JobKind.Incubate).Select(j => j.EggId)));
        Unique("việc", s.Jobs.Select(j => j.Id));
        Unique("công trình", s.Buildings.Select(b => b.Id));
        Unique("trang bị", s.Gear.Select(g => g.Id));
        Unique("thư", s.Mail.Select(m => m.Id));
        if (s.BusyBuilders > s.Account.BuildersOwned) Bad("Số việc xây vượt số thợ", $"{s.BusyBuilders}/{s.Account.BuildersOwned}");
        if (s.OwnedCount + s.IncubatingCount > Rules.OwnedCap(s.Account.HqLevel)) Bad("Vượt sức chứa sở hữu", s.OwnedCount.ToString());
        if (s.ActiveCap > 0 && s.Dragons.Count > s.ActiveCap) Bad("Vượt đàn hoạt động", $"{s.Dragons.Count}/{s.ActiveCap}");
        if (before == null) return;
        if (before.State.Account.Uid != s.Account.Uid) Bad("Đổi UID giữa phiên", before.State.Account.Uid);
        if (after.Now < before.Now) Bad("Giờ máy chủ lùi", $"{before.Now} → {after.Now}");

        // The ledger. Every change of a balance or an item must be explained by this reply's own
        // receipt, or by a journey reward for a building the server finished in the meantime.
        bool fresh = after.Receipt?.Accepted == true && after.Sequence > before.Sequence;
        var gold = new Dictionary<string, long>(fresh ? after.Receipt.BalanceDelta : new Dictionary<string, long>());
        foreach (var step in JourneyCatalog.Steps)
        {
            string ev = JourneyPresenter.EventOf(step);
            if (!s.Account.TutorialFlags.Contains(ev) || before.State.Account.TutorialFlags.Contains(ev)) continue;
            if (fresh && after.Receipt.JourneyEvents.Contains(ev)) continue;
            foreach (var (id, qty) in step.Rewards) gold[id] = gold.GetValueOrDefault(id) + qty;
        }
        if (s.Account.TutorialFlags.Contains("fallen_tree_cleared") &&
            !before.State.Account.TutorialFlags.Contains("fallen_tree_cleared"))
        {
            if (!before.State.Quests.Lifetime.TryGetValue(JourneyPresenter.Clearing, out long due) || after.Now < due)
                Bad("OBS_002 completed before deadline", after.Now.ToString());
            gold["wood"] = gold.GetValueOrDefault("wood") + 100;
        }
        // Obstacles: gold when the clearing starts, the promised resource once its time is up.
        foreach (var (id, o) in before.State.Wild.Items)
        {
            var def = ObstacleCatalog.Get(o.TypeId);
            bool there = s.Wild.Items.TryGetValue(id, out var later);
            if (there && o.ClearAt == 0 && later.ClearAt != 0)
            {
                if (!fresh || later.ClearAt != after.Now + def.Seconds) Bad("Dọn chướng ngại sai giờ", id);
                double era = ObstacleCatalog.EraMultiplier[ResearchState.Era(s.Account.HqLevel) - 1];
                if (later.Reward != (long)(def.Amount * era)) Bad("Dọn chướng ngại sai thưởng", $"{id}: {later.Reward}");
                gold["gold"] = gold.GetValueOrDefault("gold") - (long)(def.Gold * era);
            }
            if (there) continue;
            if (o.ClearAt == 0 || o.ClearAt > after.Now) Bad("Chướng ngại biến mất khi chưa dọn xong", id);
            gold[def.Resource] = gold.GetValueOrDefault(def.Resource) + o.Reward;
        }
        if (s.Wild.Items.Values.Sum(o => ObstacleCatalog.Get(o.TypeId).Size * ObstacleCatalog.Get(o.TypeId).Size) > Land.Steps[s.Land.Step].ObstacleCells)
            Bad("Quá nhiều chướng ngại", s.Wild.Items.Count.ToString());
        // Growing the island: paid when it starts, one step at a time, when its time is up.
        var (land, grown) = (before.State.Land, s.Land);
        if (land.EndAt == 0 && grown.EndAt != 0)
        {
            if (!fresh || grown.EndAt != after.Now + grown.Next.Seconds) Bad("Mở rộng đảo sai giờ", grown.EndAt.ToString());
            foreach (var (res, amount) in grown.Next.Cost) gold[res] = gold.GetValueOrDefault(res) - amount;
        }
        if (grown.Step != land.Step && (grown.Step != land.Step + 1 || land.EndAt == 0 || land.EndAt > after.Now)) Bad("Đảo rộng ra khi chưa tới giờ", grown.Step.ToString());
        // Roads: every cell ever bought is on the ground or kept, and only a place command may add or renew one.
        static int Cells(IslandState i) => i.Roads.Tiles.Count + i.Roads.Stored.Sum() + i.Account.TutorialFlags.Count(f => f.StartsWith("road:"));
        if (s.Roads.Tiles.Count + s.Roads.Stored.Sum() != 0)
        {
            int bought = Cells(s) - Cells(before.State), renewed = s.Roads.Tiles.Count(t => before.State.Roads.Tiles.TryGetValue(t.Key, out int old) && t.Value > old);
            if (bought < 0 || bought + renewed != 0 && !fresh) Bad("Số ô đường sai", $"{Cells(before.State)} thành {Cells(s)}");
            int price = Roads.Prices[ResearchState.Era(s.Account.HqLevel) - 1];
            gold["gold"] = gold.GetValueOrDefault("gold") - (bought * 2 + renewed) * price / 2;
        }
        // Decorations: a piece that is neither on the ground nor put away before has just been bought.
        foreach (var def in Decorations.All)
        {
            int Pieces(IslandState i) => i.Decor.Items.Values.Count(d => d.TypeId == def.Id) + i.Decor.Stored.GetValueOrDefault(def.Id);
            int bought = Pieces(s) - Pieces(before.State);
            if (bought != 0 && (bought != 1 || !fresh)) Bad("Số món trang trí sai", $"{def.Id}: {Pieces(before.State)} thành {Pieces(s)}");
            if (bought != 0) gold["gold"] = gold.GetValueOrDefault("gold") - def.Gold;
        }
        // Gene studies are paid in food when they start.
        foreach (var (id, study) in s.Genome.Studies)
        {
            if (before.State.Genome.Studies.TryGetValue(id, out var old) && old.Gene == study.Gene && old.EndAt == study.EndAt) continue;
            if (!fresh) Bad("Phân tích gen tự chạy", id);
            gold["food"] = gold.GetValueOrDefault("food") - Genome.Price(study.Gene.EndsWith(Genome.HiddenMark) ? 2 : 1, s.Account.HqLevel);
        }
        // An evolution is paid when it starts or joins the line. Leaving the line returns all of it, calling off a running one half.
        var (was, evo) = (before.State.Evolution, s.Evolution);
        static HashSet<string> Held(Evolution e) => e.Orders.Select(o => o.DragonId).Concat(e.Ready.Keys)
            .Concat(e.DragonId == null ? Array.Empty<string>() : new[] { e.DragonId }).ToHashSet();
        var (held, holds) = (Held(was), Held(evo));
        static string Form(Evolution e, string id) => e.DragonId == id ? e.NodeId : e.Ready.GetValueOrDefault(id) ?? e.Orders.Find(o => o.DragonId == id)?.NodeId;
        var things = new Dictionary<string, long>(fresh ? after.Receipt.ItemDelta : new Dictionary<string, long>());
        void Halves(string id, string node, int count)
        {
            var form = Evolution.Nodes.First(n => n.Id == node);
            var tier = Evolution.Tiers[form.Tier - 1];
            // The other branch at the same tier costs half the resources and no item.
            var had = Evolution.Nodes.FirstOrDefault(n => n.Id == before.State.AnyDragon(id)?.Form);
            if (had?.Tier == form.Tier) tier = tier with { Food = tier.Food / 2, Gold = tier.Gold / 2, Crystal = tier.Crystal / 2, Items = 0 };
            foreach (var (res, amount) in new[] { ("food", tier.Food), ("gold", tier.Gold), ("crystal", tier.Crystal) })
                if (amount != 0) gold[res] = gold.GetValueOrDefault(res) + count * amount / 2;
            if (tier.Items != 0) things[tier.Item] = things.GetValueOrDefault(tier.Item) + Math.Sign(count) * tier.Items; // never halved
        }
        // Another try costs one essence.
        foreach (var d in s.Dragons)
        {
            int more = (d.Tries?.Extra ?? 0) - (before.State.AnyDragon(d.Id)?.Tries?.Extra ?? 0);
            if (more == 0) continue;
            if (!fresh || more != 1) Bad("Lượt tiến hóa tự mở", d.Id);
            things[Evolution.ExtraItem] = things.GetValueOrDefault(Evolution.ExtraItem) - more;
        }
        foreach (string id in holds.Except(held))
        {
            if (!fresh) Bad("Tiến hóa tự bắt đầu", id);
            Halves(id, Form(evo, id), -2);
        }
        foreach (string id in held.Except(holds))
        {
            if (was.Orders.Exists(o => o.DragonId == id)) { Halves(id, Form(was, id), 2); continue; }
            if (!fresh) Bad("Tiến hóa tự mất", id);
            if (s.AnyDragon(id)?.Form != Form(was, id)) Halves(id, Form(was, id), 1);
            else if (was.DragonId == id && was.EndAt > after.Now) Bad("Tiến hóa xong khi chưa tới giờ", id);
        }
        // Meals the herd took by itself carry no receipt. Fullness says how much must have been eaten and how much can have been.
        long eaten = before.State.Balance("food") + gold.GetValueOrDefault("food") - s.Balance("food");
        if (eaten > 0 && before.State.Account.TutorialDone && before.State.Feeding.Enabled)
        {
            long least = 0, most = 0, hours = (after.Now - before.Now) / 3600 + 1;
            foreach (var old in before.State.Dragons.Where(DemoGrowth.IsTracked))
            {
                var d = s.AnyDragon(old.Id);
                bool fedByHand = fresh && after.Receipt.SatietyAfter.ContainsKey(old.Id);
                int rise = d == null || fedByHand ? 0 : d.Satiety - old.Satiety;
                least += Math.Max(0, rise) * Rules.FoodPerPoint(old.Age);
                // A dragon loses at most four points an hour, and a visit can start with a hungry one.
                most += Math.Max(0, (fedByHand || d == null ? 100 : rise) + 4 * hours) * Rules.FoodPerPoint(d?.Age ?? old.Age);
            }
            if (eaten < least || eaten > most || s.Balance("food") < AutoFeed.Reserve(before.State) && gold.GetValueOrDefault("food") >= 0)
                Bad("Rồng tự ăn sai phần", $"đã trừ {eaten}, phải từ {least} tới {most}, còn {s.Balance("food")}");
            gold["food"] = gold.GetValueOrDefault("food") - eaten;
        }
        Compare("Sổ tài nguyên lệch (cộng trùng hoặc mất)", before.State.Balances, s.Balances, gold);
        Compare("Sổ vật phẩm lệch (cộng trùng hoặc mất)", before.State.Inventory, s.Inventory, things);
        int claims = s.Quests.Claimed.Count - before.State.Quests.Claimed.Count;
        if (claims != (fresh && after.Receipt.QuestClaimKey != null ? 1 : 0)) Bad("Quyền nhận nhiệm vụ lệch", claims.ToString());

        void Unique(string kind, IEnumerable<string> ids)
        {
            var twice = ids.GroupBy(x => x).FirstOrDefault(g => g.Count() > 1);
            if (twice != null) Bad("Trùng mã " + kind, twice.Key);
        }

        void Compare(string title, Dictionary<string, long> old, Dictionary<string, long> now, Dictionary<string, long> delta)
        {
            foreach (string id in old.Keys.Union(now.Keys).Union(delta.Keys))
            {
                long expected = old.GetValueOrDefault(id) + delta.GetValueOrDefault(id);
                if (now.GetValueOrDefault(id) != expected) Bad(title, $"{id}: có {now.GetValueOrDefault(id)}, đúng ra {expected}");
            }
        }
    }

    /// <summary>State without timers and battle archive, to prove that a refusal or a retry changed nothing.</summary>
    public string Fingerprint()
    {
        var s = S;
        string Map(IEnumerable<KeyValuePair<string, long>> m) => string.Join(",", m.Where(x => x.Value != 0).OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + "=" + x.Value));
        return string.Join("|", Map(s.Balances), Map(s.Inventory), Map(s.Quests.Claimed),
            string.Join(",", s.Jobs.Select(j => j.Id + "@" + j.EndAt)), string.Join(",", s.Eggs.Select(e => e.Id)),
            string.Join(",", s.Dragons.Select(d => $"{d.Id}:{d.Level}:{d.Exp}:{string.Join("/", d.Skills.Select(k => k.Id + k.Level + "s" + k.Slot))}")),
            string.Join(",", s.Preserved.Select(d => d.Id)), string.Join(",", s.Buildings.Select(b => $"{b.Id}:{b.Level}")),
            string.Join(",", s.Gear.Select(g => $"{g.Id}:{g.Enhance}:{g.Fails}:{g.DragonId}")),
            string.Join(",", s.Account.TutorialFlags.OrderBy(x => x, StringComparer.Ordinal)), s.Account.LeaderName,
            s.Account.LeaderLevel + ":" + s.Account.LeaderExp, string.Join(",", s.Pve.FirstWins.OrderBy(x => x, StringComparer.Ordinal)), s.Pve.RepeatUsed);
    }

    public void Dispose() => _link?.Dispose();
}

internal static class Repo
{
    public static readonly string Root = Find();

    static string Find()
    {
        foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, "GameData", "implementation-profile.json"))) return d.FullName;
        throw new DirectoryNotFoundException("Hãy chạy trong thư mục dự án Wings to Light.");
    }

    /// <summary>The save file header written by IslandStore: magic, length, SHA-256, payload.</summary>
    public static bool SaveIsIntact(string directory)
    {
        byte[] file;
        try { file = File.ReadAllBytes(Path.Combine(directory, "island.sav")); }
        catch (FileNotFoundException) { return false; }
        return file.Length > 40 && BitConverter.ToUInt32(file, 0) == 0x31495344 &&
            BitConverter.ToInt32(file, 4) == file.Length - 40 && SHA256.HashData(file.AsSpan(40)).AsSpan().SequenceEqual(file.AsSpan(8, 32));
    }
}
