using System;
using System.Collections.Generic;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;

namespace Dravio.Domain.Fixtures
{
    /// <summary>Biên nhận giả của một lệnh ghi. Chỉ biên nhận mới được đổi số dư (H01 quy tắc vàng 2).</summary>
    public sealed class FakeReceipt
    {
        public string RequestId;
        public bool Accepted;
        public string ErrorCode;
        public readonly Dictionary<string, long> BalanceDelta = new Dictionary<string, long>(StringComparer.Ordinal);
        public readonly Dictionary<string, int> SatietyAfter = new Dictionary<string, int>(StringComparer.Ordinal);
        public int BuildingsCollected;
        /// <summary>Thời điểm máy chủ chốt đệm (server_timestamp) cho các công trình đã thu.</summary>
        public long SettledAt;
        /// <summary>building_id → số milli đã trừ khỏi đệm khi thu.</summary>
        public readonly Dictionary<string, long> CollectedMilli = new Dictionary<string, long>(StringComparer.Ordinal);
        /// <summary>Tài nguyên của lần thu (khi thu một công trình), cho toast "+{n} {res}".</summary>
        public string CollectedResource;
        public long CollectedAmount;
        /// <summary>Việc nâng cấp/xây máy chủ vừa tạo.</summary>
        public JobState StartedJob;
        /// <summary>Công trình mới (cấp 0, đang xây) khi lệnh là building.create.</summary>
        public BuildingState NewBuilding;
    }

    /// <summary>Việc xây/nâng máy chủ vừa chốt xong (delta), để UI báo toast.</summary>
    public sealed class FakeCompletion
    {
        public string BuildingId;
        public Text2 BuildingName;
        public int Level;
    }

    /// <summary>
    /// Máy chủ giả cho khung UI: tính biên nhận từ trạng thái hiện tại. Không phải luật thật;
    /// khi có Network thì CommandBus gửi lệnh tới API và nhận biên nhận thật.
    /// </summary>
    public sealed class FakeServer
    {
        readonly IslandState _s;
        readonly P1Rules _rules;
        readonly Func<long> _now;
        readonly Dictionary<string, FakeReceipt> _byRequest = new Dictionary<string, FakeReceipt>(StringComparer.Ordinal);
        int _jobSeq;

        /// <param name="now">Giờ máy chủ (giây unix); mặc định giờ máy.</param>
        public FakeServer(IslandState state, P1Rules rules, Func<long> now = null)
        {
            _s = state;
            _rules = rules;
            _now = now ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        /// <summary>Gửi lại cùng request_id trả cùng biên nhận, không cộng lần hai.</summary>
        /// <param name="payload">Tham số thêm dạng <c>k=v&amp;k2=v2</c> (ví dụ def_id, x, y, rotation của lệnh xây).</param>
        public FakeReceipt Resolve(string requestId, string endpoint, string targetId, string payload = null)
        {
            if (_byRequest.TryGetValue(requestId, out var done)) return done;
            var r = new FakeReceipt { RequestId = requestId, Accepted = true };
            switch (endpoint)
            {
                case "UI_dragon_profile_feed":
                {
                    var d = _s.Dragon(targetId);
                    string err = d == null ? "NOT_OWNED" : FeedOne(r, d);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case "UI_island_feed_all":
                    // Kết quả theo từng mục: rồng không đủ thức ăn thì bỏ qua, không hủy cả lệnh.
                    foreach (var d in _s.Dragons)
                        if (d.Satiety < _rules.HungerNormalMin) FeedOne(r, d);
                    break;
                case "UI_island_harvest_all":
                    // Kết quả theo từng công trình; công trình đệm rỗng thì bỏ qua.
                    r.SettledAt = _now();
                    foreach (var b in _s.Buildings) Collect(r, b);
                    break;
                case BuildingPresenter.CollectEndpoint:
                {
                    r.SettledAt = _now();
                    var b = _s.Building(targetId);
                    string err = b == null ? "NOT_OWNED" : !BuildingPresenter.IsProducer(b) ? "NOT_PRODUCER" : null;
                    if (err == null && Collect(r, b))
                    {
                        r.CollectedResource = _rules.Buildings.Get(b.TypeId)?.Produces;
                        r.CollectedAmount = r.CollectedMilli[b.Id] / 1000;
                    }
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case CatalogPresenter.BuildEndpoint:
                {
                    string err = Build(r, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case BuildingPresenter.UpgradeEndpoint:
                {
                    string err = Upgrade(r, _s.Building(targetId));
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                default:
                    r.Accepted = false;
                    r.ErrorCode = "FEATURE_LOCKED";
                    break;
            }
            _byRequest[requestId] = r;
            return r;
        }

        bool Collect(FakeReceipt r, BuildingState b)
        {
            long amount = BuildingPresenter.BufferNow(b, r.SettledAt);
            if (amount < 1) return false;
            string res = _rules.Buildings.Get(b.TypeId)?.Produces;
            if (res == null) return false;
            r.BalanceDelta[res] = (r.BalanceDelta.TryGetValue(res, out var v) ? v : 0) + amount;
            r.CollectedMilli[b.Id] = amount * 1000;
            r.BuildingsCollected++;
            return true;
        }

        /// <summary>Kiểm theo server_preconditions của UI_building_upgrade; trả mã lỗi hoặc null.</summary>
        string Upgrade(FakeReceipt r, BuildingState b)
        {
            if (b == null) return "NOT_OWNED";
            var next = BuildingPresenter.NextLevel(b, _rules.Buildings);
            if (next == null || _s.BuildJobOn(b.Id) != null) return "LEVEL_INVALID";
            if (_s.Account.HqLevel < next.MinHq) return "HQ_LOCKED";
            if (BuildingPresenter.FreeBuilders(_s) < 1) return "NO_BUILDER";
            foreach (var (res, amount) in next.CostEachStep)
                if (_s.Balance(res) < amount) return "INSUFFICIENT";
            foreach (var (res, amount) in next.CostEachStep)
                r.BalanceDelta[res] = (r.BalanceDelta.TryGetValue(res, out var v) ? v : 0) - amount;
            long now = _now();
            r.StartedJob = new JobState
            {
                Id = "JOB_F" + (++_jobSeq),
                Kind = JobKind.Upgrade,
                TargetId = b.Id,
                BuildingName = _rules.Buildings.Get(b.TypeId).Name,
                TargetLevel = b.Level + 1,
                StartAt = now,
                EndAt = now + next.SecondsEachStep,
            };
            return null;
        }

        /// <summary>Kiểm theo server_preconditions của UI_building_build; trả mã lỗi hoặc null.</summary>
        string Build(FakeReceipt r, string payload)
        {
            var args = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in (payload ?? "").Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0) args[pair.Substring(0, eq)] = pair.Substring(eq + 1);
            }
            if (!args.TryGetValue("type", out var type)) return "LEVEL_INVALID";
            var d = _rules.Buildings.Get(type);
            if (d == null || d.Prebuilt) return "FEATURE_LOCKED";
            int.TryParse(args.TryGetValue("x", out var xs) ? xs : "", out int x);
            int.TryParse(args.TryGetValue("y", out var ys) ? ys : "", out int y);
            int.TryParse(args.TryGetValue("rot", out var rs) ? rs : "0", out int rot);
            int hq = _s.Account.HqLevel;
            if (hq < d.UnlockHq) return "HQ_LOCKED";
            if (CatalogPresenter.Count(_s, type) >= BuildingCatalog.MaxAt(d, hq))
                return d.SecondInstanceHq > hq ? "HQ_LOCKED" : "FEATURE_LOCKED";
            if (CatalogPresenter.PlaceBlock(_s, _rules.Buildings, d.Footprint, x, y, Dravio.Core.Text.Lang.Vi) != null) return "CELL_OCCUPIED";
            if (BuildingPresenter.FreeBuilders(_s) < 1) return "NO_BUILDER";
            var cost = CatalogPresenter.NextCost(_s, d);
            foreach (var (res, amount) in cost)
                if (_s.Balance(res) < amount) return "INSUFFICIENT";
            foreach (var (res, amount) in cost)
                r.BalanceDelta[res] = (r.BalanceDelta.TryGetValue(res, out var v) ? v : 0) - amount;
            long now = _now();
            string id = "B_NEW" + (++_jobSeq);
            r.NewBuilding = new BuildingState
            {
                Id = id, TypeId = type, Level = 0, X = x, Y = y, Rotation = rot, LastSettledAt = now,
            };
            r.StartedJob = new JobState
            {
                Id = "JOB_F" + _jobSeq,
                Kind = JobKind.Build,
                TargetId = id,
                BuildingName = d.Name,
                TargetLevel = 1,
                StartAt = now,
                EndAt = now + (d.Level(1)?.SecondsEachStep ?? 0),
            };
            return null;
        }

        /// <summary>
        /// Giả lập delta máy chủ: việc xây/nâng đến end_at thì chốt bậc, lên cấp khi đủ bậc, đổi sản lượng và
        /// sức chứa theo cấp mới. Đệm được chốt theo sản lượng cũ tới lúc xong. Trả về các việc vừa xong.
        /// </summary>
        public List<FakeCompletion> AdvanceTo(long now)
        {
            var done = new List<FakeCompletion>();
            for (int i = _s.Jobs.Count - 1; i >= 0; i--)
            {
                var j = _s.Jobs[i];
                if ((j.Kind != JobKind.Upgrade && j.Kind != JobKind.Build) || j.EndAt > now) continue;
                var b = j.TargetId != null ? _s.Building(j.TargetId) : null;
                _s.Jobs.RemoveAt(i);
                if (b == null) continue;
                var next = BuildingPresenter.NextLevel(b, _rules.Buildings);
                if (next == null) continue;
                Settle(b, j.EndAt);
                b.Step++;
                if (b.Step >= next.Steps)
                {
                    b.Step = 0;
                    b.Level = next.Level;
                    b.RatePerHourMilli = (long)Math.Round(next.RatePerHour * 1000);
                    b.BufferCap = next.Capacity;
                    if (b.TypeId == BuildingCatalog.Hq) _s.Account.HqLevel = b.Level;
                }
                done.Add(new FakeCompletion { BuildingId = b.Id, BuildingName = j.BuildingName, Level = b.Level });
            }
            return done;
        }

        /// <summary>Dồn phần đã sản xuất vào carry tới thời điểm at (giữ phần lẻ milli).</summary>
        static void Settle(BuildingState b, long at)
        {
            if (b.RatePerHourMilli <= 0) { b.LastSettledAt = at; return; }
            long accrued = b.CarryMilli + b.RatePerHourMilli * Math.Max(0, at - b.LastSettledAt) / 3600;
            b.CarryMilli = Math.Min(accrued, b.BufferCap * 1000);
            b.LastSettledAt = at;
        }

        /// <summary>Trả về mã lỗi trong error_catalog, hoặc null khi cho ăn được.</summary>
        string FeedOne(FakeReceipt r, DragonState d)
        {
            long food = DragonPresenter.FoodToFull(d, _rules);
            if (food == 0) return "INVALID_QUANTITY";
            long spent = r.BalanceDelta.TryGetValue("food", out var f) ? f : 0;
            if (food > _s.Balance("food") + spent) return "INSUFFICIENT_FOOD";
            r.BalanceDelta["food"] = spent - food;
            r.SatietyAfter[d.Id] = 100;
            return null;
        }

        /// <summary>Áp biên nhận vào kho đúng một lần.</summary>
        public static void Apply(IslandState s, FakeReceipt r)
        {
            if (!r.Accepted) return;
            foreach (var kv in r.BalanceDelta) s.Balances[kv.Key] = s.Balance(kv.Key) + kv.Value;
            foreach (var kv in r.SatietyAfter)
            {
                var d = s.Dragon(kv.Key);
                if (d != null) d.Satiety = kv.Value;
            }
            foreach (var kv in r.CollectedMilli)
            {
                var b = s.Building(kv.Key);
                if (b == null) continue;
                Settle(b, r.SettledAt);
                b.CarryMilli = Math.Max(0, b.CarryMilli - kv.Value);
            }
            if (r.NewBuilding != null) s.Buildings.Add(r.NewBuilding);
            if (r.StartedJob != null) s.Jobs.Add(r.StartedJob);
        }
    }
}
