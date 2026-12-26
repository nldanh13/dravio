using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    /// <summary>What came back when the player called off a job that had started.</summary>
    public sealed class RefundRecord
    {
        public long At;
        /// <summary>One of <see cref="EconomyHistory.Kinds"/>.</summary>
        public string Kind;
        /// <summary>The building type, technology, specialization or form, and the level it was heading for (0 when it has none).</summary>
        public string Subject;
        public int Level;
        public readonly Dictionary<string, long> Amounts = new Dictionary<string, long>(StringComparer.Ordinal);
    }

    /// <summary>
    /// The major economic events the player can look up for 30 days (D11.48). Today those are refunds only: nobody can be robbed yet
    /// and there is no diamond purchase. Taking a job out of the waiting line gives back a reservation, not a refund, so it is not here.
    /// </summary>
    public sealed class EconomyHistory
    {
        public const string Build = "build", Upgrade = "upgrade", Research = "research", Specialize = "specialize", Evolve = "evolve";
        public const long Keep = 30 * 86400;
        public const int Max = 50;
        static readonly string[] Kinds = { Build, Upgrade, Research, Specialize, Evolve };

        /// <summary>Oldest first.</summary>
        public readonly List<RefundRecord> Items = new List<RefundRecord>();
        public bool Enabled { get; internal set; }

        internal void Refund(long now, string kind, string subject, int level, IEnumerable<(string res, long amount)> amounts)
        {
            if (!Enabled) return;
            var item = new RefundRecord { At = now, Kind = kind, Subject = subject, Level = level };
            foreach (var (res, amount) in amounts)
                if (amount > 0) item.Amounts[res] = (item.Amounts.TryGetValue(res, out long had) ? had : 0) + amount;
            if (item.Amounts.Count == 0) return;
            Items.Add(item);
            if (Items.Count > Max) Items.RemoveAt(0);
        }

        /// <summary>Forgets what is older than 30 days, also while switched off.</summary>
        internal bool Advance(long now)
        {
            int old = 0;
            while (old < Items.Count && Items[old].At <= now - Keep) old++;
            if (old > 0) Items.RemoveRange(0, old);
            return old > 0;
        }

        internal void Check()
        {
            bool fine = Items.Count <= Max;
            foreach (var item in Items)
            {
                fine &= item.At > 0 && item.Level >= 0 && Array.IndexOf(Kinds, item.Kind) >= 0 && !string.IsNullOrEmpty(item.Subject) && item.Amounts.Count > 0;
                foreach (var amount in item.Amounts) fine &= amount.Value > 0;
            }
            if (!fine) throw new System.IO.InvalidDataException();
        }
    }
}
