using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WingsToLight.Core.Network;
using WingsToLight.Domain.Fixtures;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public sealed class BattleTransportWireTests
    {
        static object Pending(string id) => new { request_id = id, status = "pending", battle_id = "battle-31", retry_after_ms = 400 };
        static object Rejected(string id, string code, long rev) => new { request_id = id, status = "rejected",
            server_time = "2026-12-11T00:00:00Z", revision = rev, error_code = code, error_params = new { } };
        static object Win(string id) => new { request_id = id, status = "committed", server_time = "2026-12-11T00:00:00Z", revision = 12,
            result = new { battle_id = "battle-31", outcome = "win", summary = new { ticks = 100, reason = "objective_complete" },
                replay = (object)null, grants = new { resources = new[] { new { resource_id = "gold", amount = 999L } },
                    items = Array.Empty<object>(), gear_instance_ids = Array.Empty<string>(), entitlement_ids = Array.Empty<string>() },
                contributions = new { state = "unavailable", reason = "engine_not_supported" } },
            ledger_ids = Array.Empty<string>() };

        static void Same(JsonElement first, JsonElement retry, long epoch)
        {
            foreach (string field in new[] { "request_id", "config_version", "expected_revision", "payload" })
                Assert.AreEqual(first.GetProperty(field).GetRawText(), retry.GetProperty(field).GetRawText(), field);
            Assert.AreEqual(epoch, retry.GetProperty("session_epoch").GetInt64());
        }

        [Test]
        public void Reward_receipt_public_copy_preserves_grants_without_aliasing()
        {
            var source = new RewardReceipt
            {
                RequestId = "request", Endpoint = "battle.resolve", Revision = 12,
                Entries = new[] { new RewardReceipt.Entry { Kind = "resource", Id = "gold", Amount = 999 } }
            };
            var copy = source.Copy();
            Assert.AreEqual(source.RequestId, copy.RequestId);
            Assert.AreEqual(source.Endpoint, copy.Endpoint);
            Assert.AreEqual(source.Revision, copy.Revision);
            Assert.AreNotSame(source, copy);
            Assert.AreNotSame(source.Entries, copy.Entries);
            Assert.AreNotSame(source.Entries[0], copy.Entries[0]);
            source.Entries[0].Amount = 1;
            Assert.AreEqual(999, copy.Entries[0].Amount);
        }
    }
}
