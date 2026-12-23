using System.Collections.Generic;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Navigation;
using Dravio.Core.Patching;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class PatchManifestTests
    {
        const string Host = "patch.example.test";
        static string Sha(char c) => new string(c, 64);

        static PatchManifest Manifest(params PatchBundle[] bundles) => new PatchManifest
        {
            schema = 1, content_version = "1.0.3", base_url = "https://" + Host + "/dravio/", bundles = bundles,
        };

        static PatchBundle B(string name, long size, string group = PatchGroups.Background, long unpacked = 0) =>
            new PatchBundle { name = name, size = size, sha256 = Sha('a'), group = group, unpacked_size = unpacked };

        [Test]
        public void Valid_manifest_builds_versioned_immutable_urls()
        {
            var m = Manifest(B("dragons_core.bundle", 10, PatchGroups.Boot), B("islands_hd.bundle", 20));
            PatchManifestRules.Validate(m, Host);
            Assert.AreEqual("https://patch.example.test/dravio/1.0.3/islands_hd.bundle", PatchManifestRules.Url(m, m.bundles[1]));
        }

        [TestCase("http://patch.example.test/dravio/")]
        [TestCase("https://evil.example.test/dravio/")]
        [TestCase("https://patch.example.test:8443/dravio/")]
        [TestCase("https://user:pw@patch.example.test/dravio/")]
        [TestCase("https://patch.example.test/dravio/?sig=1")]
        [TestCase("https://patch.example.test/dravio")]
        public void Rejects_untrusted_base_urls(string url)
        {
            var m = Manifest(B("a.bundle", 1));
            m.base_url = url;
            Assert.Throws<PatchManifestError>(() => PatchManifestRules.Validate(m, Host));
        }

        [TestCase("../x.bundle")]
        [TestCase("sub/x.bundle")]
        [TestCase("X.bundle")]
        [TestCase("a.bundle.part")]
        [TestCase("")]
        public void Rejects_unsafe_file_names(string name)
        {
            Assert.Throws<PatchManifestError>(() => PatchManifestRules.Validate(Manifest(B(name, 1)), Host));
        }

        [Test]
        public void Rejects_duplicates_bad_hash_size_and_group()
        {
            Assert.Throws<PatchManifestError>(() => PatchManifestRules.Validate(Manifest(B("a", 1), B("a", 2)), Host));
            var bad = B("a", 1); bad.sha256 = "ABC";
            Assert.Throws<PatchManifestError>(() => PatchManifestRules.Validate(Manifest(bad), Host));
            Assert.Throws<PatchManifestError>(() => PatchManifestRules.Validate(Manifest(B("a", 0)), Host));
            Assert.Throws<PatchManifestError>(() => PatchManifestRules.Validate(Manifest(B("a", 1, "later")), Host));
            Assert.Throws<PatchManifestError>(() => PatchManifestRules.Validate(Manifest(B("a", 1)), null));
            var m = Manifest(B("a", 1)); m.schema = 2;
            Assert.Throws<PatchManifestError>(() => PatchManifestRules.Validate(m, Host));
        }
    }

    public class RangeResumeTests
    {
        [Test]
        public void First_request_has_no_range_and_resume_sends_strong_if_range()
        {
            Assert.AreEqual(0, RangeResume.Headers(0, 100, "\"e1\"").Count);
            var h = RangeResume.Headers(40, 100, "\"e1\"");
            Assert.AreEqual("bytes=40-", h["Range"]);
            Assert.AreEqual("\"e1\"", h["If-Range"]);
            Assert.IsFalse(RangeResume.Headers(40, 100, "W/\"weak\"").ContainsKey("If-Range"));
            Assert.AreEqual(0, RangeResume.Headers(101, 100, null).Count);
        }

        [Test]
        public void Partial_content_appends_only_for_the_exact_range()
        {
            Assert.AreEqual(ResumeAction.Append, RangeResume.Classify(206, "bytes 40-99/100", 40, 100));
            Assert.AreEqual(ResumeAction.Discard, RangeResume.Classify(206, "bytes 0-99/100", 40, 100));
            Assert.AreEqual(ResumeAction.Discard, RangeResume.Classify(206, "bytes 40-99/120", 40, 100));
            Assert.AreEqual(ResumeAction.Discard, RangeResume.Classify(206, null, 40, 100));
            Assert.AreEqual(ResumeAction.Discard, RangeResume.Classify(206, "bytes 0-99/100", 0, 100));
        }

        [Test]
        public void Ignored_range_restarts_full_file_and_416_completes_only_at_full_size()
        {
            Assert.AreEqual(ResumeAction.Restart, RangeResume.Classify(200, null, 40, 100));
            Assert.AreEqual(ResumeAction.Complete, RangeResume.Classify(416, "bytes */100", 100, 100));
            Assert.AreEqual(ResumeAction.Discard, RangeResume.Classify(416, "bytes */100", 60, 100));
            Assert.AreEqual(ResumeAction.Retry, RangeResume.Classify(503, null, 40, 100));
            Assert.AreEqual(ResumeAction.Retry, RangeResume.Classify(0, null, 40, 100));
        }

        [Test]
        public void Retry_backs_off_but_progress_resets_the_stall_counter()
        {
            var r = new PatchRetry(() => 0.5);
            Assert.AreEqual(1, r.Fail(false), 1e-9);
            Assert.AreEqual(2, r.Fail(false), 1e-9);
            Assert.AreEqual(4, r.Fail(false), 1e-9);
            Assert.AreEqual(1, r.Fail(true), 1e-9);
            Assert.AreEqual(0, r.Stalled);
            for (int i = 0; i < PatchRetry.MaxStalledAttempts; i++) Assert.LessOrEqual(r.Fail(false), 30 * 1.25);
            Assert.IsTrue(r.Exhausted);
        }
    }

    public class StorageAndProgressTests
    {
        static PatchBundle B(string name, long size, string group, long unpacked = 0) =>
            new PatchBundle { name = name, size = size, sha256 = new string('b', 64), group = group, unpacked_size = unpacked };

        [Test]
        public void Budget_counts_remaining_bytes_unpacking_and_a_margin()
        {
            const long MB = 1024 * 1024;
            var pending = new[] { B("a", 100 * MB, PatchGroups.Boot, 150 * MB), B("b", 50 * MB, PatchGroups.Background) };
            long required = StorageBudget.Required(pending, b => b.name == "a" ? 40 * MB : 0);
            Assert.AreEqual(60 * MB + 150 * MB + 50 * MB, required);
            var low = StorageBudget.Check(200 * MB, required);
            Assert.IsFalse(low.Ok);
            Assert.AreEqual(required + StorageBudget.MinimumMargin - 200 * MB, low.Shortfall);
            Assert.IsTrue(StorageBudget.Check(2048 * MB, required).Ok);
            Assert.IsTrue(StorageBudget.Check(-1, required).Ok, "unknown free space never blocks");
            Assert.IsTrue(StorageBudget.Check(0, 0).Ok);
        }

        [Test]
        public void Progress_keeps_partial_bytes_and_opens_island_after_boot_group()
        {
            var p = new PatchProgress(new[] { B("bg", 300, PatchGroups.Background), B("boot", 100, PatchGroups.Boot) });
            Assert.AreEqual("boot", p.Pending().First().name, "boot files download first");
            p.Written("boot", 60);
            Assert.AreEqual(60.0 / 400, p.Fraction(), 1e-9);
            p.Written("boot", 999);
            Assert.AreEqual(100, p.DoneBytes(PatchGroups.Boot));
            Assert.IsFalse(p.Ready(PatchGroups.Boot));
            p.Verified("boot");
            Assert.IsTrue(p.Ready(PatchGroups.Boot));
            Assert.IsFalse(p.Ready(PatchGroups.Background));
            p.Written("boot", 0);
            Assert.AreEqual(100, p.DoneBytes(PatchGroups.Boot), "a verified file never goes backwards");
            CollectionAssert.AreEqual(new[] { "bg" }, p.Pending().Select(b => b.name).ToArray());
        }

        [Test]
        public void Patched_files_map_remote_ids_by_file_name()
        {
            PatchedFiles.Clear();
            PatchedFiles.Register("dragons_core.bundle", "/data/Patch/1.0.3/dragons_core.bundle");
            Assert.AreEqual("dragons_core.bundle", PatchedFiles.FileName("https://cdn/x/1.0.3/dragons_core.bundle?v=2"));
            Assert.IsTrue(PatchedFiles.TryLocal(PatchedFiles.FileName("https://cdn/x/dragons_core.bundle"), out var path));
            Assert.AreEqual("/data/Patch/1.0.3/dragons_core.bundle", path);
            Assert.IsFalse(PatchedFiles.TryLocal("other.bundle", out _));
            Assert.IsNull(PatchedFiles.FileName("https://cdn/x/"));
            PatchedFiles.Clear();
        }
    }

    public class AppLifecycleTests
    {
        double _now;
        AppLifecycle Make(List<AppPresence> changes, List<AppResume> resumes)
        {
            _now = 0;
            var l = new AppLifecycle(() => _now);
            l.Changed += changes.Add;
            l.Resumed += resumes.Add;
            return l;
        }

        [Test]
        public void Ios_order_focus_then_pause_suspends_and_resumes_with_resync()
        {
            var changes = new List<AppPresence>(); var resumes = new List<AppResume>();
            var l = Make(changes, resumes);
            l.Focus(false); l.Pause(true);
            Assert.AreEqual(AppPresence.Background, l.Presence);
            Assert.IsFalse(l.SimulationRunning);
            Assert.AreEqual(1, l.TargetFps(60));
            _now = 42;
            l.Pause(false); l.Focus(true);
            Assert.AreEqual(AppPresence.Foreground, l.Presence);
            Assert.AreEqual(1, resumes.Count);
            Assert.IsTrue(resumes[0].Resync);
            Assert.AreEqual(42, resumes[0].AwaySeconds, 1e-9);
            CollectionAssert.AreEqual(new[] { AppPresence.Background, AppPresence.Foreground }, changes);
        }

        [Test]
        public void Android_resume_without_focus_event_and_duplicate_callbacks()
        {
            var changes = new List<AppPresence>(); var resumes = new List<AppResume>();
            var l = Make(changes, resumes);
            l.Pause(true); l.Pause(true);
            _now = 3;
            l.Pause(false); l.Pause(false);
            Assert.AreEqual(AppPresence.Foreground, l.Presence);
            Assert.AreEqual(1, resumes.Count);
            Assert.IsTrue(resumes[0].Resync, "any OS pause requires a server re-read");
        }

        [Test]
        public void Brief_focus_loss_and_soft_keyboard_do_not_throttle()
        {
            var changes = new List<AppPresence>(); var resumes = new List<AppResume>();
            var l = Make(changes, resumes);
            l.Focus(false, softKeyboard: true);
            _now = 10; l.Tick();
            Assert.AreEqual(AppPresence.Foreground, l.Presence);
            l.Focus(false);
            _now = 10.5; l.Tick();
            l.Focus(true);
            Assert.AreEqual(0, changes.Count);
            Assert.AreEqual(60, l.TargetFps(60));
        }

        [Test]
        public void Lasting_focus_loss_throttles_and_long_absence_resyncs()
        {
            var changes = new List<AppPresence>(); var resumes = new List<AppResume>();
            var l = Make(changes, resumes);
            l.Focus(false);
            _now = 1.5; l.Tick();
            Assert.AreEqual(AppPresence.Unfocused, l.Presence);
            Assert.AreEqual(AppLifecycle.UnfocusedFps, l.TargetFps(60));
            Assert.AreEqual(AppLifecycle.UnfocusedRenderInterval, l.RenderInterval);
            _now = 3; l.Focus(true);
            Assert.IsFalse(resumes[0].Resync, "3 s behind a notification shade needs no re-read");
            l.Focus(false); _now = 5; l.Tick();
            _now = 20; l.Focus(true);
            Assert.IsTrue(resumes[1].Resync);
            Assert.AreEqual(17, resumes[1].AwaySeconds, 1e-9);
        }
    }

    public class InviteLinkTests
    {
        const string Host = "go.example.test";
        const string Code = "s1.abcdefghijklmnopqrstuvwxyz";

        [Test]
        public void Parses_universal_link_custom_scheme_referrer_and_pasted_code()
        {
            Assert.IsTrue(InviteLink.TryUrl("https://go.example.test/i/" + Code, Host, out var a));
            Assert.AreEqual("s1", a.RealmId);
            Assert.IsTrue(InviteLink.TryUrl("dravio://invite?code=" + Code, Host, out var b));
            Assert.AreEqual(Code, b.Value);
            Assert.IsTrue(InviteLink.TryReferrer("utm_source=invite&dravio_invite=s1.abcdefghijklmnopqrstuvwxyz", out var c));
            Assert.AreEqual("s1", c.RealmId);
            Assert.IsTrue(InviteLink.TryReferrer("utm_source%3Dx&dravio_invite=s1.ABCDEFGHIJKLMNOPQRSTUVWXYZ", out _));
            Assert.IsTrue(InviteLink.TryCode("  S1.ABCDEFGHIJKLMNOPQRSTUVWXYZ \n", out var d));
            Assert.AreEqual(Code, d.Value);
            Assert.AreEqual("https://go.example.test/i/" + Code, d.Url(Host));
        }

        [TestCase("https://evil.example.test/i/s1.abcdefghijklmnopqrstuvwxyz")]
        [TestCase("http://go.example.test/i/s1.abcdefghijklmnopqrstuvwxyz")]
        [TestCase("https://go.example.test:444/i/s1.abcdefghijklmnopqrstuvwxyz")]
        [TestCase("https://u@go.example.test/i/s1.abcdefghijklmnopqrstuvwxyz")]
        [TestCase("https://go.example.test/x/s1.abcdefghijklmnopqrstuvwxyz")]
        [TestCase("https://go.example.test/i/s1.abcdefghijklmnopqrstuvwxyz/more")]
        [TestCase("https://go.example.test/i/s1.abc")]
        [TestCase("dravio://other?code=s1.abcdefghijklmnopqrstuvwxyz")]
        [TestCase("dravio://invite?code=s1.abcdefghijklmnopqrstuvwxyz&code=s2.abcdefghijklmnopqrstuvwxyz")]
        [TestCase("javascript:alert(1)")]
        public void Rejects_other_hosts_schemes_and_malformed_codes(string url)
        {
            Assert.IsFalse(InviteLink.TryUrl(url, Host, out var invite));
            Assert.IsNull(invite);
        }

        [Test]
        public void Rejects_bad_realm_ids_and_secrets()
        {
            Assert.IsFalse(InviteLink.TryCode("S 1.abcdefghijklmnopqrstuvwxyz", out _));
            Assert.IsFalse(InviteLink.TryCode("-s1.abcdefghijklmnopqrstuvwxyz", out _));
            Assert.IsFalse(InviteLink.TryCode("s1.abcdefghijklmnopqrstuvwxy0", out _));
            Assert.IsFalse(InviteLink.TryCode("s1abcdefghijklmnopqrstuvwxyz", out _));
            Assert.IsFalse(InviteLink.TryReferrer("utm_source=organic", out _));
            Assert.IsFalse(InviteLink.TryUrl("https://go.example.test/i/" + Code, null, out _));
        }
    }
}
