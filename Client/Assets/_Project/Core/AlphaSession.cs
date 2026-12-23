using System;

namespace Dravio.Core
{
    // Deliberately numeric-only serialization schema. No account/dragon IDs,
    // device identifiers, absolute timestamps, player text, logs or URLs.
    [Serializable]
    public sealed class AlphaSession
    {
        public int schema = 1;
        public int platformCode, installedRamGiB, gcCollections, missingLocalizationLookups, ioFailures;
        public int pendingStage; // 0 = none; 1–20 = sent but no terminal receipt yet
        public double minRenderScale = 1;
        public int resolutionChanges;
        public double[] resolutionSeconds = new double[4];
        [NonSerialized] int _scaleBucket = -1;
        public int tutorialAtStart, tutorialCompleted;
        public double[] tutorialSeconds = new double[11];
        public double activeSeconds, frameSeconds;
        public long frames, peakUnityReservedBytes, peakProcessWorkingSetBytes;
        public double worstFrameSeconds;
        public int harvests, builds, upgrades, feeds;
        public int[] pveWins = new int[20], pveLosses = new int[20], pveUnconfirmed = new int[20], replaySkipped = new int[20];
        // Fixed categories: NRE, argument, invalid operation, OOM, other exception, error/assert.
        public int[] exceptions = new int[6];
        public bool closed;
        public double averageFps => frameSeconds > 0 ? frames / frameSeconds : 0;
        public double minimumFps => worstFrameSeconds > 0 ? 1 / worstFrameSeconds : 0;
        public double meanFps, minFps;

        public void Start(int completed) => tutorialAtStart = tutorialCompleted = completed & 2047;
        public void ObserveTutorial(int completed) => tutorialCompleted |= completed & 2047;
        public void Frame(double seconds)
        {
            if (seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return;
            activeSeconds += seconds;
            frameSeconds += seconds;
            frames++;
            worstFrameSeconds = Math.Max(worstFrameSeconds, seconds);
            for (int i = 0; i < 11; i++)
                if ((tutorialCompleted & (1 << i)) == 0) { tutorialSeconds[i] += seconds; break; }
        }
        public void Resolution(double scale, double seconds)
        {
            if (scale <= 0 || scale > 1.01 || seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds) || double.IsNaN(scale)) return;
            int bucket = scale >= .95 ? 0 : scale >= .875 ? 1 : scale >= .80 ? 2 : 3;
            if (_scaleBucket >= 0 && _scaleBucket != bucket) resolutionChanges++;
            _scaleBucket = bucket;
            minRenderScale = Math.Min(minRenderScale, scale);
            resolutionSeconds[bucket] += seconds;
        }
        public void Memory(long unityReserved, long workingSet)
        {
            peakUnityReservedBytes = Math.Max(peakUnityReservedBytes, unityReserved);
            peakProcessWorkingSetBytes = Math.Max(peakProcessWorkingSetBytes, workingSet);
        }
        public static int Stage(string id)
        {
            if (id == null || id.Length != 7 || !id.StartsWith("PVE_", StringComparison.Ordinal) ||
                id[4] != '0' || id[5] < '0' || id[5] > '9' || id[6] < '0' || id[6] > '9') return -1;
            int n = (id[5] - '0') * 10 + id[6] - '0';
            return n >= 1 && n <= 20 ? n - 1 : -1;
        }
        public void Battle(int stage, bool win)
        {
            if (stage < 0 || stage >= 20) return;
            if (win) pveWins[stage]++; else pveLosses[stage]++;
        }
        public void Unconfirmed(int stage) { if (stage >= 0 && stage < 20) pveUnconfirmed[stage]++; }
        public void SkipReplay(int stage) { if (stage >= 0 && stage < 20) replaySkipped[stage]++; }
        public void ExceptionCategory(int category)
        {
            if (category >= 0 && category < exceptions.Length && exceptions[category] < int.MaxValue) exceptions[category]++;
        }
        public void Summarize() { meanFps = averageFps; minFps = minimumFps; }
    }
}
