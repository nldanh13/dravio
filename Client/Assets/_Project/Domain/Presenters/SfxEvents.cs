using System.Collections.Generic;
using Dravio.Core.Audio;
using Dravio.Domain.Fixtures;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    /// <summary>
    /// Biên nhận đã xác nhận → cue âm thanh (D22: "gameplay event hợp lệ → audio router"). Một chỗ duy nhất cho mọi màn, nên thu
    /// hoạch hàng loạt chỉ có một cue và lệnh bị từ chối thì im lặng. Trứng nở và kết quả trận do màn tương ứng phát đúng nhịp hình.
    /// </summary>
    public static class SfxEvents
    {
        public static void ForReceipt(FakeReceipt r, List<SfxCue> output)
        {
            output.Clear();
            if (r == null || !r.Accepted || r.Pending) return;
            if (r.BuildingsCollected > 0) output.Add(SfxCue.Harvest);
            if (r.LevelUpDragon != null) output.Add(SfxCue.LevelUp);
            if (r.SatietyAfter.Count > 0 || r.TutorialEvent == "first_feed") output.Add(SfxCue.Feed);
            if (r.StartedJob != null)
                output.Add(r.StartedJob.Kind == JobKind.Build || r.StartedJob.Kind == JobKind.Upgrade ? SfxCue.BuildStart : SfxCue.EggStart);
            if (r.Battle != null) output.Add(SfxCue.BattleStart);
            // Hai bước hướng dẫn không có hộp rồng nở hay việc xây: xong ngay trong biên nhận.
            if (r.TutorialEvent == "egg_hatched") output.Add(SfxCue.Hatch);
            if (r.TutorialEvent == "farm_1_built") output.Add(SfxCue.BuildDone);
        }

        /// <summary>Cấp của các công trình đang xây hoặc nâng, chụp trước khi áp trạng thái mới từ máy chủ.</summary>
        public static Dictionary<string, int> Building(IslandState s)
        {
            Dictionary<string, int> map = null;
            foreach (var j in s.Jobs)
            {
                if (j.Kind != JobKind.Build && j.Kind != JobKind.Upgrade || j.TargetId == null) continue;
                map ??= new Dictionary<string, int>();
                map[j.TargetId] = j.TargetLevel;
            }
            return map;
        }

        /// <summary>Có việc trong <paramref name="before"/> đã xong thật: không còn việc và công trình đạt cấp đích (hủy thì không).</summary>
        public static bool AnyFinished(Dictionary<string, int> before, IslandState after)
        {
            if (before == null) return false;
            foreach (var kv in before)
            {
                var b = after.Building(kv.Key);
                if (b != null && b.Level >= kv.Value && !after.Jobs.Exists(j => j.TargetId == kv.Key &&
                        (j.Kind == JobKind.Build || j.Kind == JobKind.Upgrade))) return true;
            }
            return false;
        }
    }
}
