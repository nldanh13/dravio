using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer
{
    // The host's side of the pipe. Never forward the file verbatim to peers.
    // No save, login, inventory, genes, request ids or player-chosen stats here.
    // The host-only ftue and economy blocks carry flags and counts, never ids.
    internal sealed class RealmProjection
    {
        readonly string _path;
        byte[] _previous;
        internal RealmProjection(string directory) => _path = Path.Combine(directory, "realm-public.json");

        internal static RealmProjection ForWorker(string directory) =>
            Guid.TryParse(Environment.GetEnvironmentVariable("WINGS_REALM_ACCOUNT_ID"), out _)
                ? new RealmProjection(directory) : null;

        internal void Publish(IslandReply reply)
        {
            var bytes = Encode(reply.State, reply.Now);
            if (_previous != null && bytes.AsSpan().SequenceEqual(_previous)) return;
            File.WriteAllBytes(_path + ".next", bytes);
            File.Move(_path + ".next", _path, true);
            _previous = bytes;
        }

        internal static byte[] Encode(IslandState island, long now)
        {
            var battle = new DemoBattle(new BattleOutcome(), P1Rules.Default, 0u);
            var rules = P1Rules.Default.Pve;
            var team = island.Dragons.Where(d => PvePresenter.Ineligible(d, now) == null)
                .Take(PveCatalog.TeamMax).Select(d =>
            {
                var stats = battle.FormationStats(island, d);
                return new {
                    hp = stats.hp, atk = stats.atk, def = stats.def, element = d.ElementPrimary,
                    factors = rules.ElementStatus.Keys.ToDictionary(e => e, e =>
                        rules.FactorPercent(d.ElementPrimary, e))
                };
            }).ToArray();
            // Give the gateway the next short flight segment. Re-sample on each
            // heartbeat, and never disclose the unexplored destination or cargo.
            var flights = island.World.Missions.Where(m => now < m.HomeAt).Select(m =>
            {
                var path = new WorldFlightPath(WorldCatalog.P2Preview, m.Path);
                long endAt = Math.Min(now + 12, m.HomeAt);
                foreach (long boundary in new[] { m.ArriveAt, m.ReturnAt })
                    if (boundary > now) endAt = Math.Min(endAt, boundary);
                var a = path.Sample(m.Progress(now));
                var b = path.Sample(m.Progress(endAt));
                return new { a.x, a.y, toX = b.x, toY = b.y, startAt = now, endAt };
            });
            var sites = WorldCatalog.P2Preview.Pois.Where(p =>
                p.Type != "home_anchor" && island.World.Discovered.Contains(p.Id))
                .Select(p => new {
                    x = p.X, y = p.Y, type = p.Type, resource = p.Resource,
                    name = p.NameVi, stock = island.World.Stock(p.Id, now)
                });
            return JsonSerializer.SerializeToUtf8Bytes(new {
                name = island.Account.LeaderName, hq = island.Account.HqLevel,
                ready = island.World.Enabled && island.Account.TutorialDone &&
                    island.Account.HqLevel >= WorldCatalog.HqMin,
                // Host-only signals; social.mjs publishes neither this object nor raw JSON.
                ftue = new {
                    newTutorial = !island.Account.TutorialDone && !island.Account.TutorialFlags.Contains("intro_seen"),
                    intro = island.Account.TutorialFlags.Contains("intro_seen"),
                    hatch = island.Account.TutorialFlags.Contains("egg_hatched"),
                    harvest = island.Account.TutorialFlags.Contains("first_harvest"),
                    tutorial = island.Account.TutorialDone,
                    hq3 = island.Account.HqLevel >= 3,
                    coreTended = island.Core.Enabled && island.Core.Tended > 0
                },
                // Host-only economy totals for the anomaly sentinel (economy.mjs).
                // Never forwarded to peers; carries counts, not item or egg ids.
                economy = new {
                    balances = island.Balances.Where(kv => kv.Value != 0)
                        .ToDictionary(kv => kv.Key, kv => kv.Value),
                    eggs = island.Eggs.Select(e => e.Rarity)
                        .Concat(island.Jobs.Where(j => j.Kind == JobKind.Incubate).Select(j => j.Rarity))
                        .GroupBy(r => r ?? "Common").ToDictionary(g => g.Key, g => (long)g.Count()),
                    dragons = (long)island.OwnedCount,
                    items = island.Inventory.Values.Where(v => v > 0).Sum()
                },
                team, flights, sites
            });
        }
    }
}
