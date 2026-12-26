using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    /// <summary>One thing worth remembering about one dragon.</summary>
    public sealed class DragonMoment
    {
        public long At;
        public string DragonId;
        /// <summary>One of <see cref="DragonMemories.Kinds"/>.</summary>
        public string Kind;
        /// <summary>The form it took or the species of its first child; empty for the others.</summary>
        public string Subject = "";
        /// <summary>The level or the number of wins; 0 for the others.</summary>
        public int Count;
    }

    /// <summary>
    /// What each dragon lived through (D05.49): milestones only, at most 20 a dragon, and how many battles it won.
    /// Nothing here changes a number in the game. Hatching is not listed: <see cref="DragonState.BornAt"/> tells it.
    /// </summary>
    public sealed class DragonMemories
    {
        public const string Grown = "grown", Evolved = "evolved", Level = "level", Wins = "wins", Child = "child";
        public static readonly string[] Kinds = { Grown, Evolved, Level, Wins, Child };
        public const int PerDragon = 20, Max = 2000, LevelStep = 10;
        static readonly int[] WinMarks = { 1, 10, 50, 100, 500 };

        /// <summary>Oldest first.</summary>
        public readonly List<DragonMoment> Items = new List<DragonMoment>();
        /// <summary>Battles won, by dragon id.</summary>
        public readonly Dictionary<string, int> Won = new Dictionary<string, int>(StringComparer.Ordinal);
        public bool Enabled { get; internal set; }

        internal bool IsEmpty => Items.Count == 0 && Won.Count == 0;

        void Note(long at, string dragon, string kind, string subject = "", int count = 0)
        {
            if (!Enabled || Items.FindAll(m => m.DragonId == dragon).Count >= PerDragon) return;
            // A growth that ended while the player was away is noted late, but belongs before what came after it.
            int place = Items.Count;
            while (place > 0 && Items[place - 1].At > at) place--;
            Items.Insert(place, new DragonMoment { At = at, DragonId = dragon, Kind = kind, Subject = subject, Count = count });
            if (Items.Count > Max) Items.RemoveAt(0);
        }

        internal void Grow(DragonState d, long at) => Note(at, d.Id, Grown);

        internal void Evolve(DragonState d, long at) => Note(at, d.Id, Evolved, d.Form);

        /// <summary>Every tenth level it passed on the way to its new one; only the highest when it passed several.</summary>
        internal void Rise(DragonState d, int before, long at)
        {
            int mark = d.Level / LevelStep * LevelStep;
            if (mark > before) Note(at, d.Id, Level, count: mark);
        }

        internal void Win(IEnumerable<string> team, long at)
        {
            if (!Enabled) return;
            foreach (string id in team)
            {
                Won[id] = (Won.TryGetValue(id, out int had) ? had : 0) + 1;
                if (Array.IndexOf(WinMarks, Won[id]) >= 0) Note(at, id, Wins, count: Won[id]);
            }
        }

        internal void Hatch(IslandState s, DragonState child, long at)
        {
            foreach (string id in new HashSet<string>(child.ParentIds ?? Array.Empty<string>()))
                if (!string.IsNullOrEmpty(id) && s.AnyDragon(id) != null && !Items.Exists(m => m.DragonId == id && m.Kind == Child))
                    Note(at, id, Child, child.SpeciesId);
        }

        internal void Forget(string dragon)
        {
            Items.RemoveAll(m => m.DragonId == dragon);
            Won.Remove(dragon);
        }

        internal void Check(IslandState s)
        {
            bool fine = Items.Count <= Max;
            long last = 0;
            foreach (var m in Items)
            {
                fine &= m.At > 0 && m.At >= last && m.Count >= 0 && m.Subject != null && Array.IndexOf(Kinds, m.Kind) >= 0 && s.AnyDragon(m.DragonId) != null;
                last = m.At;
            }
            foreach (var won in Won) fine &= won.Value > 0 && s.AnyDragon(won.Key) != null;
            if (!fine) throw new System.IO.InvalidDataException();
        }
    }
}
