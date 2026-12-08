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
    }

    /// <summary>
    /// Máy chủ giả cho khung UI: tính biên nhận từ trạng thái hiện tại. Không phải luật thật;
    /// khi có Network thì CommandBus gửi lệnh tới API và nhận biên nhận thật.
    /// </summary>
    public sealed class FakeServer
    {
        readonly IslandState _s;
        readonly P1Rules _rules;
        readonly Dictionary<string, FakeReceipt> _byRequest = new Dictionary<string, FakeReceipt>(StringComparer.Ordinal);

        public FakeServer(IslandState state, P1Rules rules)
        {
            _s = state;
            _rules = rules;
        }

        /// <summary>Gửi lại cùng request_id trả cùng biên nhận, không cộng lần hai.</summary>
        public FakeReceipt Resolve(string requestId, string endpoint, string targetId)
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
                    r.BuildingsCollected = _s.BuildingsFull;
                    r.BalanceDelta["food"] = 600;
                    r.BalanceDelta["gold"] = 400;
                    break;
                default:
                    r.Accepted = false;
                    r.ErrorCode = "FEATURE_LOCKED";
                    break;
            }
            _byRequest[requestId] = r;
            return r;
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
            if (r.BuildingsCollected > 0) s.BuildingsFull = Math.Max(0, s.BuildingsFull - r.BuildingsCollected);
        }
    }
}
