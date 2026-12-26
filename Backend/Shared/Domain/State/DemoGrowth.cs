using System;
using Rules = WingsToLight.Domain.State.DemoGrowthCatalog;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// D06 §2–5, §8 and ROSTER_V1 for the explicitly scheduled Demo cohort.
    /// The Demo has no polygenic biology rolls. Like the 015 hatchery it uses
    /// neutral 5/5/5 biology. All deadlines are in fake-server seconds.
    /// </summary>
    public sealed partial class DemoGrowth
    {
        const int Hour = 3600;
        const int WellFedMin = 75; // D06-Detail §5.1, also the threshold used by 015.
        readonly (int baby, int juvenile, int workingLoss) _size;
        long _last;
        int _elapsed;
        bool _preserved, _fed;
        // 1/3600 of a point. The integer HUD need not consume an entire
        // hunger point, energy point or health point on each short tick.
        int _loss, _energy, _health;
        // Research in percent, copied from the island before every settlement. It is not saved with the dragon.
        int _slowerHunger, _fasterRest, _fasterGrowth;
        // Seconds the Growth Catalyst already took off this age stage (D06.29).
        int _catalyst;

        DemoGrowth(DragonState d, long now, bool preserved, (int, int, int) size)
        {
            _size = size;
            _last = now;
            _preserved = preserved;
            _fed = d.Satiety >= WellFedMin;
        }

        public static void Begin(DragonState d, long now, bool preserved = false)
        {
            if (d == null || d.Growth != null || now < 0) return;
            var size = Rules.Size(SpeciesCatalog.P1.Get(d.SpeciesId)?.Size);
            if (size.baby > 0) d.Growth = new DemoGrowth(d, now, preserved, size);
        }

        public static bool IsTracked(DragonState d) => d?.Growth != null;
        public static long Elapsed(DragonState d) => d?.Growth?._elapsed ?? 0;

        public static int Duration(DragonState d)
        {
            var g = d?.Growth;
            if (g == null || d.Age == AgeStage.Adult) return 0;
            int duration = g.Stage(d) - g._catalyst;
            int fedDuration = g.Stage(d) * (100 - Rules.WellFedPercent) / 100 - g._catalyst;
            return g.CanStayFed(d, Math.Max(0, fedDuration - g._elapsed)) ? fedDuration : duration;
        }

        public static bool WellFed(DragonState d)
        {
            var g = d?.Growth;
            return g != null && d.Age != AgeStage.Adult &&
                Duration(d) < g.Stage(d) - g._catalyst;
        }

        /// <summary>Seconds one more catalyst takes off, 0 when it would do nothing (biology_rules catalyst_effect_formula).</summary>
        public static int CatalystCut(DragonState d)
        {
            if (NextAt(d) == 0) return 0;
            var g = d.Growth;
            int whole = d.Age == AgeStage.Baby ? g._size.baby : g._size.juvenile, duration = Duration(d);
            int cut = Math.Min(Math.Min(Rules.CatalystSeconds, g.MostCatalyst(d) - g._catalyst),
                Math.Min(whole * Rules.SpeedupPercent / 100 - (whole - duration), duration - g._elapsed));
            return Math.Max(0, cut);
        }

        int MostCatalyst(DragonState d) => (d.Age == AgeStage.Baby ? _size.baby : _size.juvenile) * Rules.CatalystPercent / 100;

        internal static void Catalyze(DragonState d) => d.Growth._catalyst += CatalystCut(d);

        // Age stage length without the well-fed bonus.
        int Stage(DragonState d)
        {
            int seconds = d.Age == AgeStage.Baby ? _size.baby : _size.juvenile;
            return _fasterGrowth == 0 ? seconds : (seconds * 100 + 99 + _fasterGrowth) / (100 + _fasterGrowth);
        }

        // Whole units a percent rate yields between two moments. Counted from the clock instead of the step,
        // so a thousand short ticks add up to the same amount as one long one.
        static int Yield(long from, int span, int percentRate) =>
            (int)((from + span) * percentRate / 100 - from * percentRate / 100);

        public static long NextAt(DragonState d)
        {
            var g = d?.Growth;
            if (g == null || g._preserved || d.Evolving || d.Age == AgeStage.Adult) return 0;
            int left = Duration(d) - g._elapsed;
            // Faster growth can already have passed the end of the stage: due at once.
            left = Math.Max(0, left);
            return g._last <= long.MaxValue - left ? g._last + left : 0;
        }

        static bool Works(DragonState d, long at) =>
            d.Task != null && d.Task.EndAt > at && d.Task.EndAt != Workforce.Waiting && d.Task.Kind != "breed" && d.Task.Kind != "core";

        internal static long SettledAt(DragonState d) => d.Growth._last;

        /// <summary>Work left in seconds before a helper is tired.</summary>
        internal static long ShiftSeconds(DragonState d, bool build = false) =>
            Math.Max(0, ((d.Energy - Rules.TiredBelow) * Hour + d.Growth._energy) / -(build ? Rules.Build : Rules.Production));

        /// <summary>Seconds from <see cref="SettledAt"/> until fullness shows <paramref name="value"/> if nothing changes.</summary>
        internal static long SecondsUntilSatiety(DragonState d, int value, int slowerHunger)
        {
            var g = d.Growth;
            return g.SecondsFor((d.Satiety - value) * Hour - g._loss,
                (Works(d, g._last) ? g._size.workingLoss : Rules.IdleLoss) * (100 - slowerHunger));
        }

        internal static long SecondsUntilRested(DragonState d, int value, int fasterRest) =>
            d.Growth.SecondsFor((value - d.Energy) * Hour - d.Growth._energy, Rules.Rest * (100 + fasterRest));

        // The first second at which Yield reaches the needed units.
        long SecondsFor(long units, int percentRate) => units <= 0 ? 0 :
            ((units + _last * percentRate / 100) * 100 + percentRate - 1) / percentRate - _last;

        // The forecast assumes the current assignment ends on schedule and
        // no more food arrives. Feeding before the threshold can improve it.
        bool CanStayFed(DragonState d, int seconds)
        {
            if (!_fed || seconds < 0) return false;
            long work = Works(d, _last) ? Math.Min(seconds, d.Task.EndAt - _last) : 0;
            long required = work * _size.workingLoss + (seconds - work) * Rules.IdleLoss;
            // One unit per assignment for rounding, so the forecast never promises more than happens.
            if (_slowerHunger > 0) required = required * (100 - _slowerHunger) / 100 + 2;
            return (d.Satiety - WellFedMin) * Hour - _loss >= required;
        }

        public static void SetSatiety(DragonState d, int value)
        {
            if (d == null || d.Growth?._preserved == true) return;
            d.Satiety = Math.Max(0, Math.Min(Rules.Full, value));
            if (d.Growth == null) return;
            d.Growth._loss = 0;
            d.Growth._fed &= d.Satiety >= WellFedMin;
        }

        public static void SetPreserved(DragonState d, bool preserved, long now, DragonMemories memories = null)
        {
            var g = d?.Growth;
            if (g == null || now < g._last || preserved == g._preserved) return;
            if (preserved) g.Tick(d, now, memories);
            g._last = now;
            g._preserved = preserved;
        }

        /// <summary>Percent from research and from the worn P2 charm.</summary>
        internal static int FasterRest(IslandState s, DragonState d) => s.Research.Total("energy_recovery") + s.Forge.Total(s, d, "energy_recovery_pct");

        // Called by FakeServer only. A UI countdown reaching zero is never
        // authority to change age, spend inventory or grant rewards.
        public static bool Advance(IslandState state, long now)
        {
            bool changed = false;
            foreach (var d in state.Dragons)
            {
                var g = d.Growth;
                if (g == null) continue;
                g._slowerHunger = state.Research.Total("hunger_decay");
                g._fasterRest = FasterRest(state, d);
                g._fasterGrowth = state.Research.Total("growth_speed");
                changed |= g.Tick(d, now, state.Memories);
            }
            return changed;
        }

        bool Tick(DragonState d, long now, DragonMemories memories = null)
        {
            if (now <= _last || _preserved) return false;
            if (d.Evolving) { _last = now; return false; }
            var before = (d.Age, d.Satiety, d.Energy, d.Health);
            // At most two age boundaries and one assignment boundary.
            while (_last < now)
            {
                long step = now - _last;
                if (d.Task != null && d.Task.EndAt > _last) step = Math.Min(step, d.Task.EndAt - _last);
                int duration = Duration(d);
                if (duration > 0) step = Math.Min(step, Math.Max(0, duration - _elapsed));
                SettleVitals(d, step);
                _last += step;
                if (duration == 0) continue;
                _elapsed += (int)step;
                if (_elapsed < duration) continue;
                d.Age = d.Age == AgeStage.Baby ? AgeStage.Juvenile : AgeStage.Adult;
                if (d.Age == AgeStage.Adult) memories?.Grow(d, _last);
                _elapsed = 0;
                _catalyst = 0;
                _fed = d.Satiety * Hour - _loss >= WellFedMin * Hour;
            }
            return before != (d.Age, d.Satiety, d.Energy, d.Health);
        }

        void SettleVitals(DragonState d, long seconds)
        {
            // After 200 hours of uninterrupted activity all three bounded
            // meters have reached their limiting values, even at 1 point/h.
            int span = (int)Math.Min(seconds, 2 * Rules.Full * Hour);
            bool resting = d.Task == null || d.Task.EndAt <= _last || d.Task.Kind == "core";
            // Points per hour in percent, so research can take a few percent off.
            int loss = (Works(d, _last) ? _size.workingLoss : Rules.IdleLoss) * (100 - _slowerHunger);
            int energyRate = resting ? Rules.Rest : d.Task.EndAt == Workforce.Waiting ? 0 : d.Task.Kind switch
            {
                "production" => Rules.Production,
                "build" => Rules.Build,
                "gather" => Rules.Gather,
                "expedition" => Rules.Gather,
                "combat" => Rules.Combat,
                _ => 0,
            };
            int start = d.Satiety * Hour - _loss;
            int end = Math.Max(0, start - Yield(_last, span, loss));
            d.Satiety = (end + Hour - 1) / Hour;
            _loss = d.Satiety * Hour - end;
            _fed &= end >= WellFedMin * Hour;

            int energy = Math.Max(0, Math.Min(Rules.Full * Hour, d.Energy * Hour + _energy + (resting ? Yield(_last, span, energyRate * (100 + _fasterRest)) : span * energyRate)));
            d.Energy = energy / Hour;
            _energy = energy % Hour;

            // A long jump can include both recovery and starvation. Apply
            // the cap between the two rather than netting their deltas.
            int healing = resting ? Math.Min(span, Math.Max(0, start - Rules.RecoverMin * Hour) * 100 / loss) : 0;
            int beforeLow = (Math.Max(0, start - Rules.ConservationBelow * Hour) * 100 + loss - 1) / loss;
            int low = Math.Max(0, span - beforeLow);
            int health = Math.Min(Rules.Full * Hour, d.Health * Hour + _health + Rules.Recovery * healing);
            health = Math.Max(Rules.HealthFloor * Hour, health + Rules.Conservation * low);
            d.Health = health / Hour;
            _health = health % Hour;
        }
    }
}
