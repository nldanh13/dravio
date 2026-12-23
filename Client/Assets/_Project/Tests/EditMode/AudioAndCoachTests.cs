using System.Collections.Generic;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Audio;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>D22: chống chồng âm, ánh xạ biên nhận → cue; S04 §4: câu hướng dẫn không che đích.</summary>
    public class AudioAndCoachTests
    {
        const long Now = 1_800_000_000;

        static SfxCue[] Flush(SfxGate gate, double now, params SfxCue[] cues)
        {
            var output = new List<SfxCue>();
            foreach (var c in cues) gate.Request(c);
            gate.Flush(now, output);
            return output.ToArray();
        }

        [Test]
        public void One_tap_that_opens_a_panel_makes_one_sound()
        {
            var gate = new SfxGate();
            Assert.AreEqual(new[] { SfxCue.PanelOpen }, Flush(gate, 1, SfxCue.Tap, SfxCue.PanelClose, SfxCue.PanelOpen));
            Assert.IsEmpty(Flush(gate, 1.02, SfxCue.Tap), "bấm dồn trong 50 ms thì bỏ");
            Assert.AreEqual(new[] { SfxCue.Tap }, Flush(gate, 1.1, SfxCue.Tap));
        }

        [Test]
        public void Gameplay_beats_interface_and_repeats_are_spaced()
        {
            var gate = new SfxGate();
            Assert.AreEqual(new[] { SfxCue.LevelUp, SfxCue.Feed }, Flush(gate, 1, SfxCue.Feed, SfxCue.PanelOpen, SfxCue.LevelUp));
            Assert.IsEmpty(Flush(gate, 1.1, SfxCue.LevelUp), "màn hồ sơ báo lại cùng lần lên cấp");
            Assert.AreEqual(2, Flush(gate, 5, SfxCue.Feed, SfxCue.Harvest, SfxCue.LevelUp, SfxCue.Win).Length);
            gate.Request(SfxCue.Win);
            gate.Clear();
            Assert.IsEmpty(Flush(gate, 9), "quay lại app không phát bù");
        }

        [Test]
        public void Voice_pool_never_grows_and_interface_yields_first()
        {
            var v = new SfxVoices(3);
            int a = v.Take(SfxCue.Harvest, 0, 1), b = v.Take(SfxCue.Harvest, .1, 1);
            Assert.AreNotEqual(a, b);
            Assert.AreEqual(a, v.Take(SfxCue.Harvest, .2, 1), "tối đa hai tiếng cùng loại");
            int ui = v.Take(SfxCue.Tap, .3, 1);
            Assert.AreEqual(ui, v.Take(SfxCue.Win, .4, 1));
            Assert.AreEqual(-1, v.Take(SfxCue.Tap, .5, 1), "tiếng giao diện không cắt âm gameplay");
            Assert.GreaterOrEqual(v.Take(SfxCue.Tap, 3, 1), 0);
        }

        [Test]
        public void Receipts_map_to_cues_and_rejections_are_silent()
        {
            var cues = new List<SfxCue>();
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, P1Rules.Default, () => Now);
            SfxEvents.ForReceipt(server.Resolve("x", "tutorial.feed", null, null), cues);
            Assert.IsEmpty(cues);
            SfxEvents.ForReceipt(new FakeReceipt { Accepted = true, BuildingsCollected = 9 }, cues);
            Assert.AreEqual(new[] { SfxCue.Harvest }, cues.ToArray(), "thu hoạch tất cả một cue (D22.14)");
            SfxEvents.ForReceipt(new FakeReceipt { Accepted = true, StartedJob = new JobState { Kind = JobKind.Upgrade } }, cues);
            Assert.AreEqual(new[] { SfxCue.BuildStart }, cues.ToArray());
            SfxEvents.ForReceipt(new FakeReceipt { Accepted = true, StartedJob = new JobState { Kind = JobKind.Incubate } }, cues);
            Assert.AreEqual(new[] { SfxCue.EggStart }, cues.ToArray());
            SfxEvents.ForReceipt(new FakeReceipt { Accepted = true, Battle = new BattleOutcome() }, cues);
            Assert.AreEqual(new[] { SfxCue.BattleStart }, cues.ToArray());
        }

        [Test]
        public void Finished_builds_are_told_apart_from_cancelled_ones()
        {
            var s = FakeIsland.Create(Now);
            s.Jobs.RemoveAll(j => j.Kind == JobKind.Build || j.Kind == JobKind.Upgrade);
            var b = s.Buildings[0];
            var job = new JobState { Id = "J", Kind = JobKind.Upgrade, TargetId = b.Id, TargetLevel = b.Level + 1 };
            s.Jobs.Add(job);
            var before = SfxEvents.Building(s);
            Assert.IsFalse(SfxEvents.AnyFinished(before, s));
            s.Jobs.Remove(job);
            Assert.IsFalse(SfxEvents.AnyFinished(before, s), "hủy thì không báo hoàn thành");
            b.Level++;
            Assert.IsTrue(SfxEvents.AnyFinished(before, s));
            Assert.IsFalse(SfxEvents.AnyFinished(SfxEvents.Building(s), s));
        }

        [Test]
        public void Audio_tab_has_volume_and_vibration_and_clamps_saved_levels()
        {
            var v = new SettingsValues { Music = 900, Sfx = -4 };
            SettingsDefaults.ClampAudio(v);
            Assert.AreEqual((100, 0), (v.Music, v.Sfx));
            var rows = SettingsPresenter.Screen(v, "audio", FakeIsland.Create(Now), "u", "1", "d", false, Dravio.Core.Text.Lang.Vi).Rows;
            Assert.AreEqual(new[] { "music", "sfx", "voice", "vibration", "mute_all" }, rows.Select(r => r.Key).ToArray());
        }

        [Test]
        public void Coach_bubble_never_covers_the_target()
        {
            // 16:9 và 20:9 ở khung 432 dp; 20:9 có tai thỏ 32 dp hai bên. Cao 48–150: câu ngắn tới chữ dài +40%.
            foreach (var safe in new[] { new CoachLayout.Box(0, 0, 768, 432), new CoachLayout.Box(32, 0, 928, 432) })
                foreach (float height in new[] { 48f, 90f, 150f })
                    for (float x = safe.XMin + 24; x <= safe.XMax - 24; x += 8)
                        for (float y = 24; y <= 408; y += 8)
                        {
                            Assert.IsTrue(CoachLayout.Reachable(safe, x, y));
                            var r = CoachLayout.Place(safe, x, y, 112, 300, height);
                            string at = safe.XMax + " " + height + " " + x + "," + y;
                            Assert.AreEqual(0, r.Bubble.Overlap(CoachLayout.Box.Around(x, y, 112, 112)), 0.01, at);
                            Assert.GreaterOrEqual(r.Bubble.YMin, 0, at);
                            Assert.LessOrEqual(r.Bubble.YMax, 432, at);
                            Assert.GreaterOrEqual(r.Bubble.XMin, safe.XMin, at);
                            Assert.LessOrEqual(r.Bubble.XMax, safe.XMax, at);
                            Assert.GreaterOrEqual(r.Hand.YMin, 0, at);
                            Assert.LessOrEqual(r.Hand.YMax, 432, at);
                        }
            Assert.IsFalse(CoachLayout.Reachable(new CoachLayout.Box(0, 0, 768, 432), 780, 200), "đích ngoài khung");
        }
    }
}
