using System.IO;
using System.Text.RegularExpressions;
using WingsToLight.Core;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class DayNightTests
    {
        static readonly DayNightCycle C = new P1Rules().DayNight;

        [Test]
        public void Cycle_is_120_minutes_synced_to_server_epoch()
        {
            Assert.AreEqual(7200, C.Length, "D06.48: 120 phút");
            Assert.AreEqual(DayPhase.Day, C.Phase(0));
            Assert.AreEqual(DayPhase.Day, C.Phase(7200 * 1000L + 10), "mọi máy cùng pha theo giờ máy chủ");
            Assert.AreEqual(DayPhase.Dusk, C.Phase(4500));
            Assert.AreEqual(DayPhase.Night, C.Phase(5100));
            Assert.AreEqual(DayPhase.Dawn, C.Phase(6600));
            Assert.AreEqual(DayPhase.Day, C.Phase(7200));
            Assert.AreEqual(DayPhase.Dawn, C.Phase(-1), "giờ âm vẫn đúng pha");
        }

        [Test]
        public void Night_level_fades_without_jumps()
        {
            Assert.AreEqual(0f, C.NightLevel(100));
            Assert.AreEqual(1f, C.NightLevel(5500));
            Assert.AreEqual(0.5f, C.NightLevel(4500 + 300), 1e-4f, "giữa hoàng hôn");
            float prev = C.NightLevel(0);
            for (int t = 1; t <= 7200; t++)
            {
                float v = C.NightLevel(t);
                Assert.LessOrEqual(System.Math.Abs(v - prev), 0.01f, "không chớp ở giây " + t);
                prev = v;
            }
            Assert.AreEqual(600, C.SecondsToNextPhase(3900), 1e-6);
            Assert.AreEqual(1500, C.SecondsToNextPhase(5100), 1e-6);
        }

        [Test]
        public void Matches_gamedata_biology_rules()
        {
            var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            string file = null;
            while (d != null && file == null)
            {
                var f = Path.Combine(d.FullName, "GameData", "GCD-1.0", "biology_rules.json");
                if (File.Exists(f)) file = f;
                d = d.Parent;
            }
            if (file == null) Assert.Ignore("không thấy GameData");
            var m = Regex.Match(File.ReadAllText(file), "\"day_night_seconds\"\\s*:\\s*\\{([^}]*)\\}");
            Assert.IsTrue(m.Success);
            int Get(string k) => int.Parse(Regex.Match(m.Groups[1].Value, "\"" + k + "\"\\s*:\\s*(\\d+)").Groups[1].Value);
            Assert.AreEqual(Get("day"), C.Day);
            Assert.AreEqual(Get("dusk"), C.Dusk);
            Assert.AreEqual(Get("night"), C.Night);
            Assert.AreEqual(Get("dawn"), C.Dawn);
        }
    }
}
