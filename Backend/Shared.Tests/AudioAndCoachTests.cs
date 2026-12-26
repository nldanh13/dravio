using System.Collections.Generic;
using System.Linq;
using WingsToLight.Core;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    /// <summary>D22: chống chồng âm, ánh xạ biên nhận → cue; S04 §4: câu hướng dẫn không che đích.</summary>
    public class AudioAndCoachTests
    {
        const long Now = 1_800_000_000;

        [Test]
        public void Audio_tab_has_volume_and_vibration_and_clamps_saved_levels()
        {
            var v = new SettingsValues { Music = 900, Sfx = -4 };
            SettingsDefaults.ClampAudio(v);
            Assert.AreEqual((100, 0), (v.Music, v.Sfx));
            var rows = SettingsPresenter.Screen(v, "audio", FakeIsland.Create(Now), "u", "1", "d", false, WingsToLight.Core.Text.Lang.Vi).Rows;
            Assert.AreEqual(new[] { "music", "sfx", "voice", "vibration", "mute_all" }, rows.Select(r => r.Key).ToArray());
        }
    }
}
