using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    /// <summary>One stat a node raises. Values are cumulative per level; Cap is the limit of the whole stack (D24.15), 0 when none.</summary>
    public sealed class ResearchEffect
    {
        public string Stat;
        public int Cap;
        public int[] Values;
    }

    public sealed class ResearchTech
    {
        public string Id;
        public int Era, UnlockHq;
        public (string id, int level)[] Prerequisites;
        public ResearchEffect[] Effects;
        public (int seconds, (string res, long amount)[] cost)[] Levels;
        /// <summary>Every effect of this node, and of every node before it, already changes the game. Others cannot be bought yet.</summary>
        public bool Playable { get; internal set; }
    }

    /// <summary>D12 research tree, 52 nodes. Numbers come from GameData; nothing is priced here.</summary>
    public sealed partial class ResearchCatalog
    {
        public const string AcademyType = "BLD_009";
        public const int MaxBufferHours = 24;

        readonly Dictionary<string, ResearchTech> _byId = new Dictionary<string, ResearchTech>(StringComparer.Ordinal);
        public IReadOnlyList<ResearchTech> All => Rows;
        public ResearchTech Get(string id) => id != null && _byId.TryGetValue(id, out var t) ? t : null;

        public static readonly ResearchCatalog P2;

        // Runs after every field initializer, including Rows in the generated file.
        static ResearchCatalog() => P2 = new ResearchCatalog();

        ResearchCatalog()
        {
            foreach (var t in Rows) _byId.Add(t.Id, t);
            foreach (var t in Rows) t.Playable = Ready(t);
        }

        bool Ready(ResearchTech t) =>
            t.Effects.Length != 0 && Array.TrueForAll(t.Effects, e => Applied.Contains(e.Stat)) &&
            Array.TrueForAll(t.Prerequisites, p => Ready(_byId[p.id]));

        internal static BuildingDef Academy() => new BuildingDef(AcademyType, new Text2("Học viện", "Academy"), null,
            AcademyLevels().Length, AcademyFootprint, AcademyLevels())
        {
            Category = "production", UnlockHq = AcademyHq,
        };

        static (string, long)[] C(params (string, long)[] items) => items;
        static (string, int)[] P(params (string, int)[] items) => items;
        static (int, (string, long)[]) L(int seconds, (string, long)[] cost) => (seconds, cost);
        static ResearchEffect E(string stat, int cap, params int[] values) => new ResearchEffect { Stat = stat, Cap = cap, Values = values };
        static ResearchTech T(string id, int era, int hq, (string, int)[] prerequisites, ResearchEffect[] effects,
            params (int, (string, long)[])[] levels) =>
            new ResearchTech { Id = id, Era = era, UnlockHq = hq, Prerequisites = prerequisites, Effects = effects, Levels = levels };
        static BuildingLevelDef A(int level, int hq, int steps, long seconds, (string, long)[] cost) =>
            new BuildingLevelDef { Level = level, MinHq = hq, Steps = steps, SecondsEachStep = seconds, CostEachStep = cost };
    }
}
