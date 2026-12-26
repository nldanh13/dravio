using System;
using System.Collections.Generic;
using System.Text;

namespace WingsToLight.Core.Network
{
    // ENGINE_V1 replay_v1 decoder (D13 Detail §11, Backend/vs2/lib/battle-replay.mjs).
    // Presentation only: the replay is what the server already settled. Nothing
    // here re-simulates, predicts or grants. Strict: any malformed byte rejects.
    public sealed class BattleReplayV1
    {
        public const int MaxBytes = 65536, MaxTicks = 1800, MaxEntities = 64, MaxText = 128;

        public enum Kind { Move = 1, Cast = 2, Hit = 3, Heal = 4, Status = 5, Reaction = 6, Defeat = 7, End = 8 }

        // Hit flags as emitted by the engine.
        public const int HitMiss = 1, HitCrit = 2, HitShielded = 4, HitReflect = 8, HitDot = 16;

        public sealed class Entity
        {
            public bool Enemy;
            public int Position;
            public string Ref;
            public long X, Y;          // milli-tiles
            public long MaxHpMilli;
        }

        // One event. Field use by kind:
        // Move: Entity, X, Y. Cast: Entity, Skill, Target. Hit: Source, Entity,
        // Amount (damage HP), Flags, Skill. Heal: Source, Entity, Amount (HP),
        // Shield. Status: Entity, StatusKind, StatusId, On. Reaction: Entity,
        // StatusId (reaction number). Defeat: Entity. End: Win.
        public sealed class Event
        {
            public Kind Kind;
            public int Tick;
            public int Entity, Source, Target, Skill, Flags, StatusKind, StatusId;
            public long X, Y, Amount;
            public bool Shield, On, Win;
            // Known only for an in-memory Demo projection, together with Skill on
            // a Heal. replay_v1 carries neither, so a decoded event leaves them unset.
            public bool Counter;
        }

        public string EngineVersion, ConfigVersion, BattleId, StageId;
        public int Ticks;
        public bool Win;
        public readonly List<Entity> Entities = new List<Entity>();
        public readonly List<Event> Events = new List<Event>();

        static FormatException Invalid(string what) => new FormatException("Invalid replay_v1: " + what);

        sealed class Reader
        {
            readonly byte[] _b;
            public int I;
            public Reader(byte[] b, int start) { _b = b; I = start; }
            public bool Done => I == _b.Length;
            public long U()
            {
                long n = 0, m = 1;
                for (int i = 0; ; i++)
                {
                    if (I >= _b.Length) throw Invalid("truncated");
                    if (i >= 8) throw Invalid("varint too long");
                    int x = _b[I++];
                    n += (x & 0x7f) * m;
                    if ((x & 0x80) == 0)
                    {
                        // Minimal encoding only (a trailing zero group is non-canonical).
                        if (i > 0 && x == 0) throw Invalid("non-minimal varint");
                        break;
                    }
                    m *= 0x80;
                }
                if (n > SessionBarrier.MaxWireInteger) throw Invalid("varint range");
                return n;
            }
            public int Small(long max, string what)
            {
                long v = U();
                if (v > max) throw Invalid(what);
                return (int)v;
            }
            public string S()
            {
                int len = Small(MaxText, "text length");
                if (I + len > _b.Length) throw Invalid("truncated text");
                string s;
                try { s = new UTF8Encoding(false, true).GetString(_b, I, len); }
                catch (ArgumentException) { throw Invalid("text encoding"); }
                I += len;
                return s;
            }
        }

        public static BattleReplayV1 Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 5 || bytes.Length > MaxBytes) throw Invalid("size");
            if (bytes[0] != 'D' || bytes[1] != 'R' || bytes[2] != 'V' || bytes[3] != '1') throw Invalid("magic");
            var r = new Reader(bytes, 4);
            var replay = new BattleReplayV1
            {
                EngineVersion = r.S(), ConfigVersion = r.S(), BattleId = r.S(), StageId = r.S(),
                Ticks = r.Small(MaxTicks, "ticks")
            };
            if (replay.EngineVersion != "ENGINE_V1") throw Invalid("engine");
            long outcome = r.U();
            if (outcome > 1) throw Invalid("outcome");
            replay.Win = outcome == 1;
            int count = r.Small(MaxEntities, "entity count");
            if (count < 2) throw Invalid("entity count");
            for (int i = 0; i < count; i++)
            {
                long side = r.U();
                if (side > 1) throw Invalid("side");
                var e = new Entity { Enemy = side == 1, Position = r.Small(MaxEntities, "position"), Ref = r.S(),
                    X = r.U(), Y = r.U(), MaxHpMilli = r.U() };
                if (e.Ref.Length == 0 || e.MaxHpMilli < 1) throw Invalid("entity");
                replay.Entities.Add(e);
            }
            if (!replay.Entities.Exists(e => !e.Enemy) || !replay.Entities.Exists(e => e.Enemy)) throw Invalid("sides");
            int events = r.Small(bytes.Length, "event count");
            int tick = 0, max = count - 1;
            for (int i = 0; i < events; i++)
            {
                long kind = r.U();
                if (kind < 1 || kind > 8) throw Invalid("kind");
                long delta = r.U();
                if (tick + delta > replay.Ticks) throw Invalid("tick");
                tick += (int)delta;
                var ev = new Event { Kind = (Kind)kind, Tick = tick };
                switch (ev.Kind)
                {
                    case Kind.Move: ev.Entity = r.Small(max, "entity"); ev.X = r.U(); ev.Y = r.U(); break;
                    case Kind.Cast: ev.Entity = r.Small(max, "entity"); ev.Skill = r.Small(999, "skill"); ev.Target = r.Small(max, "target"); break;
                    case Kind.Hit:
                        ev.Source = r.Small(max, "source"); ev.Entity = r.Small(max, "entity"); ev.Amount = r.U();
                        ev.Flags = r.Small(31, "flags"); ev.Skill = r.Small(999, "skill"); break;
                    case Kind.Heal:
                        ev.Source = r.Small(max, "source"); ev.Entity = r.Small(max, "entity"); ev.Amount = r.U();
                        ev.Shield = r.Small(1, "shield") == 1; break;
                    case Kind.Status:
                        ev.Entity = r.Small(max, "entity"); ev.StatusKind = r.Small(4, "status kind");
                        ev.StatusId = r.Small(999, "status id"); ev.On = r.Small(1, "status on") == 1; break;
                    case Kind.Reaction: ev.Entity = r.Small(max, "entity"); ev.StatusId = r.Small(999, "reaction"); break;
                    case Kind.Defeat: ev.Entity = r.Small(max, "entity"); break;
                    case Kind.End: ev.Win = r.Small(1, "end outcome") == 1; break;
                }
                replay.Events.Add(ev);
            }
            if (!r.Done) throw Invalid("trailing bytes");
            var last = replay.Events.Count == 0 ? null : replay.Events[replay.Events.Count - 1];
            if (last == null || last.Kind != Kind.End || last.Win != replay.Win || last.Tick != replay.Ticks ||
                replay.Events.FindIndex(e => e.Kind == Kind.End) != replay.Events.Count - 1)
                throw Invalid("end event");
            return replay;
        }

        public static BattleReplayV1 FromBase64(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > (MaxBytes + 2) / 3 * 4) throw Invalid("base64 size");
            try { return Decode(Convert.FromBase64String(text)); }
            catch (FormatException e) when (!e.Message.StartsWith("Invalid replay_v1", StringComparison.Ordinal))
            { throw Invalid("base64"); }
        }
    }

    // Playback state at a tick, folded from the decoded events in order.
    // Shield amounts come from shield events; expiry is not in replay_v1, so the
    // HP shown between hits is presentation, while defeats are exact events.
    public sealed class BattleReplayPlayback
    {
        public sealed class Unit
        {
            public bool Enemy, Defeated;
            public int Position;
            public string Ref;
            public long X, Y, MaxHp, Hp, Shield;
            public float Hp01 => MaxHp <= 0 ? 0f : Math.Max(0f, Math.Min(1f, (float)Hp / MaxHp));
        }

        readonly BattleReplayV1 _replay;
        int _next;
        public int Tick { get; private set; }
        public readonly List<Unit> Units = new List<Unit>();
        public bool Finished => _next >= _replay.Events.Count;
        public BattleReplayV1 Replay => _replay;

        public BattleReplayPlayback(BattleReplayV1 replay)
        {
            _replay = replay ?? throw new ArgumentNullException(nameof(replay));
            Reset();
        }

        public void Reset()
        {
            // Rewind the same actors in place, including shield and defeat state.
            int count = _replay.Entities.Count;
            if (Units.Count > count) Units.RemoveRange(count, Units.Count - count);
            for (int i = 0; i < count; i++)
            {
                var e = _replay.Entities[i];
                if (i == Units.Count) Units.Add(new Unit());
                var unit = Units[i];
                unit.Enemy = e.Enemy;
                unit.Position = e.Position;
                unit.Ref = e.Ref;
                unit.X = e.X; unit.Y = e.Y;
                unit.MaxHp = unit.Hp = Math.Max(1, e.MaxHpMilli / 1000);
                unit.Shield = 0;
                unit.Defeated = false;
            }
            _next = 0; Tick = 0;
        }

        // Apply every event with tick <= target. Returns the events applied, in
        // order, for floating numbers / logs. Seeking backwards replays from 0.
        public List<BattleReplayV1.Event> AdvanceTo(int target, List<BattleReplayV1.Event> into = null)
        {
            target = Math.Max(0, Math.Min(target, _replay.Ticks));
            if (target < Tick) Reset();
            var applied = into ?? new List<BattleReplayV1.Event>();
            while (_next < _replay.Events.Count && _replay.Events[_next].Tick <= target)
            {
                var ev = _replay.Events[_next++];
                Apply(ev);
                applied.Add(ev);
            }
            Tick = target;
            return applied;
        }

        void Apply(BattleReplayV1.Event ev)
        {
            switch (ev.Kind)
            {
                case BattleReplayV1.Kind.Move:
                    Units[ev.Entity].X = ev.X; Units[ev.Entity].Y = ev.Y; break;
                case BattleReplayV1.Kind.Hit:
                {
                    var u = Units[ev.Entity];
                    long dmg = (ev.Flags & BattleReplayV1.HitMiss) != 0 ? 0 : ev.Amount;
                    if ((ev.Flags & BattleReplayV1.HitShielded) != 0)
                    {
                        long absorbed = Math.Min(u.Shield, dmg);
                        u.Shield -= absorbed; dmg -= absorbed;
                    }
                    u.Hp = Math.Max(u.Defeated ? 0 : 1, u.Hp - dmg);
                    break;
                }
                case BattleReplayV1.Kind.Heal:
                {
                    var u = Units[ev.Entity];
                    if (ev.Shield) u.Shield = ev.Amount;
                    else if (!u.Defeated) u.Hp = Math.Min(u.MaxHp, u.Hp + ev.Amount);
                    break;
                }
                case BattleReplayV1.Kind.Defeat:
                    Units[ev.Entity].Defeated = true; Units[ev.Entity].Hp = 0; Units[ev.Entity].Shield = 0; break;
            }
        }
    }
}
