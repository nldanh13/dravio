using System.Security.Cryptography;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer.Tests;

// Client half of the realm config hand-off: silent fetch, verify, switch at a transition.
internal static class ConfigHandoffTests
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Config hand-off: " + message);
    }

    internal static void Run()
    {
        byte[] bundle = System.Text.Encoding.UTF8.GetBytes("{\"building_levels\":\"reviewed\"}");
        string sha = Convert.ToHexString(SHA256.HashData(bundle)).ToLowerInvariant();
        const string url = "https://cdn.example.invalid/config/2.json";
        var h = new ConfigHandoff();
        Require(h.Applied == 1 && h.Observe(1, sha, 0, null, 100) == null, "baseline needs no download");
        Require(h.Observe(2, sha, bundle.Length, "http://cdn.example.invalid/2.json", 100) == null, "HTTPS only");
        Require(h.Observe(2, sha, bundle.Length, url, 100) == url, "fetch announced version");
        Require(h.Observe(2, sha, bundle.Length, url, 101) == null, "one download in flight");
        // Corrupt download: rejected, retried after backoff, never applied.
        Require(!h.Deliver(2, new byte[bundle.Length], 102) && h.Ready == 0, "digest mismatch rejected");
        Require(h.Observe(2, sha, bundle.Length, url, 120) == null, "backoff respected");
        Require(h.Observe(2, sha, bundle.Length, url, 132) == url, "retry after 30 s");
        Require(h.Deliver(2, bundle, 133) && h.Ready == 2, "verified bundle ready");
        // Ready but not applied until a scene transition; the server still accepts v1.
        Require(h.Applied == 1 && h.Observe(2, sha, bundle.Length, url, 140) == null, "no re-download");
        Require(h.ApplyAtTransition() && h.Applied == 2 && h.AppliedBundle.SequenceEqual(bundle), "applied at transition");
        Require(!h.ApplyAtTransition(), "second transition is a no-op");
        Require(h.Observe(2, sha, bundle.Length, url, 150) == null, "current version stays");
        // A newer publish replaces a stale pending download.
        Require(h.Observe(3, sha, bundle.Length, "https://cdn.example.invalid/config/3.json", 160) != null, "next version");
        Require(!h.Deliver(2, bundle, 161), "late delivery for an older version ignored");
        // A realm rolled back to the built-in baseline switches back at the next transition.
        h.Observe(1, sha, 0, null, 170);
        Require(h.ApplyAtTransition() && h.Applied == 1 && h.AppliedBundle == null, "rollback to baseline");
        Console.WriteLine("PASS config hand-off: silent fetch, digest check, backoff, apply at transition, rollback");
    }
}
