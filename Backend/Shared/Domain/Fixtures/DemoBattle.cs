using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Catalog = Dravio.Domain.Fixtures.DemoCombatCatalog;

namespace Dravio.Domain.Fixtures
{
    // Actors occupy ordered formation slots. This compact model does not
    // infer paths, range, movement speed, reactions, crowd control or status procs.
    internal sealed class DemoBattle
    {
        sealed class Move
        {
            public SkillDef Def;
            public int Rank, Ready;
            public int Value => (int)Math.Round(Def.Values[Rank] * 100);
        }

        sealed class Unit
        {
            public string Id, Element, Priority;
            public int Slot, Health, Max, Power, Armor, Windup, Interval;
            public int Shield, ShieldEnd, AttackPct, AttackEnd, DefensePct, DefenseEnd;
            public int Next, Phase, PhaseAt;
            public int DefenseHigh, DefenseLow, DodgePct, HastePct, Accuracy, Critical = 5; // ENGINE_V1 §5
            public string DodgeSkill;
            public Move Reflect;
            public bool Boss;
            public (int hp, int atk, int def) Body, Geared; // where a dragon's numbers come from, shown in its profile
            public int Affinity; // D09 mastery and synergy, percent on the elemental share
            public int Resist; // D12 research, against every element
            public Unit Target;
            // D09-Detail §6. Each status until its last tick, and when the unit may cause or suffer the next one.
            public readonly Dictionary<string, int> Marks = new Dictionary<string, int>(StringComparer.Ordinal);
            public Unit Burner;
            public int BurnAt, FrozenEnd, NextMark, NextReaction, ControlEnd, Controlled;
            public bool Has(string status, int t) => Marks.TryGetValue(status, out int end) && t < end;
            public readonly List<Move> Moves = new List<Move>();
            public bool Enemy => Id == "enemy";
            public int Attack(int t) => checked((int)((long)Power * (10000 + (t < AttackEnd ? AttackPct : 0) - (Has(Weak, t) ? 100 * SizeOf(Weak) : 0)) / 10000));
            public int Defense(int t)
            {
                int passive = (long)Health * 2 > Max ? DefenseHigh : DefenseLow;
                return (int)((long)Armor * (10000 + passive) * (10000 + (t < DefenseEnd ? DefensePct : 0)) / 100000000);
            }
            public int Fraction => (int)((long)Health * 10000 / Max);
        }

        readonly List<Unit> friends = new List<Unit>(), foes = new List<Unit>();
        readonly P1Rules rules;
        readonly BattleOutcome outcome;
        uint seed;
        int tick;
        const int Hz = ReplayPresenter.TicksPerSecond;
        const int MaxResist = 60; // D24.34
        const string Burn = "STS_001", Stun = "STS_004", Chill = "STS_006", Blind = "STS_008", Weak = "STS_009";
        const int MarkRest = 3 * Hz, ReactionRest = 2 * Hz, ControlWindow = 10 * Hz; // D09-Detail §6
        bool statuses;

        static int SizeOf(string status) => Catalog.Statuses.Values.First(s => s.id == status).value;

        public DemoBattle(BattleOutcome result, P1Rules rules, uint battleSeed)
        {
            outcome = result;
            this.rules = rules;
            seed = battleSeed;
        }

        // A fresh seed for each authorized battle. Replay injects its recorded seed.
        internal static uint NewSeed()
        {
            using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
            var bytes = new byte[4];
            rng.GetBytes(bytes);
            return BitConverter.ToUInt32(bytes, 0);
        }

        // Uniform sampling shared by offline previews and the server engine.
        internal static int Draw(int bound)
        {
            if (bound <= 0) throw new ArgumentOutOfRangeException(nameof(bound));
            uint limit = uint.MaxValue - uint.MaxValue % (uint)bound;
            uint value;
            do value = NewSeed(); while (value >= limit);
            return (int)(value % (uint)bound);
        }

        bool Critical(Unit u)
        {
            seed = unchecked(1664525 * seed + 1013904223);
            return seed % 100 < u.Critical;
        }

        // Drawn only by a dragon that has the skill, so every other battle keeps
        // its exact sequence and stored inputs still replay byte for byte.
        bool Chance(int basisPoints)
        {
            seed = unchecked(1664525 * seed + 1013904223);
            return (long)((ulong)seed * 10000 >> 32) < basisPoints;
        }

        // Use precisely the same base stats, equipped gear and passives when
        // projecting an eligible formation for a friendly realm duel.
        internal (int hp, int atk, int def) FormationStats(IslandState island, DragonState d)
        {
            var unit = Create(island, d.SpeciesId, d.Level, d.ElementPrimary, 0, null, d);
            return (unit.Max, unit.Attack(0), unit.Defense(0));
        }

        /// <summary>
        /// Writes what each grown dragon would bring to a battle right now, read by the same
        /// code that fights it. Babies do not fight, so they have no numbers.
        /// </summary>
        internal static void Describe(IslandState island, P1Rules rules)
        {
            var battle = new DemoBattle(new BattleOutcome(), rules, 0u);
            foreach (var d in island.Dragons) d.Stats = battle.Describe(island, d);
            foreach (var d in island.Preserved) d.Stats = battle.Describe(island, d);
        }

        CombatStats Describe(IslandState island, DragonState d)
        {
            if (d.Age == AgeStage.Baby || !Catalog.Stats.ContainsKey(d.SpeciesId)) return null;
            var unit = Create(island, d.SpeciesId, d.Level, d.ElementPrimary, 0, null, d);
            return new CombatStats
            {
                Hp = unit.Max, Atk = unit.Attack(0), Def = unit.Defense(0),
                Spd = (60 * Hz + unit.Interval / 2) / unit.Interval,
                Crit = unit.Critical, Res = unit.Resist,
                HpBody = unit.Body.hp, AtkBody = unit.Body.atk, DefBody = unit.Body.def,
                HpGear = unit.Geared.hp, AtkGear = unit.Geared.atk, DefGear = unit.Geared.def,
            };
        }

        Unit Create(IslandState island, string species, int level, string element, int slot, string priority, DragonState d = null)
        {
            var row = Catalog.Stats[species];
            int rarity = d == null ? 100 : Catalog.Rarity[SpeciesCatalog.RarityIndex(d.Rarity)];
            int age = d?.Age == AgeStage.Juvenile ? Catalog.Juvenile : 100;
            long scale = (100L + (level - 1) * Catalog.BaseGrowth) * rarity * age;
            int Stat(int basis, int gene) => (int)Math.Max(1, (basis * scale * gene + 50000000) / 100000000);
            // A bred dragon fights with its own potentials (D07-Detail §2), any other with those of its species.
            int Gene(string id, int common) => d == null ? common : 90 + 2 * Genome.Of(d, id);
            var u = new Unit
            {
                Id = d?.Id ?? "enemy", Element = element, Slot = slot, Priority = priority,
                Max = Stat(row.hp, Gene("hp", row.hpGene)), Power = Stat(row.atk, Gene("atk", row.atkGene)), Armor = Stat(row.def, Gene("def", row.defGene)),
                Windup = row.windup, Interval = row.interval,
            };
            void Equip(string id, int rank)
            {
                var def = rules.Skills.Get(id);
                if (def == null || rank < 1 || rank > def.MaxLevel) return;
                int bp = (int)Math.Round(def.Values[rank - 1] * 100);
                switch (def.Effect)
                {
                    case "attack": case "heal_max_hp_pct": case "shield_max_hp_pct":
                    case "atk_buff_pct": case "def_buff_pct":
                        u.Moves.Add(new Move { Def = def, Rank = rank - 1 });
                        break;
                    case "hp_pct": u.Max += u.Max * bp / 10000; break;
                    case "attack_pct": u.Power += u.Power * bp / 10000; break;
                    case "dodge_pct": u.DodgePct += bp; u.DodgeSkill = id; break;
                    case "attack_speed_pct": u.HastePct += bp; break;
                    case "reflect_damage_pct": u.Reflect = new Move { Def = def, Rank = rank - 1 }; break;
                    case "defense_pct":
                        var condition = Catalog.DefenseGuards[id];
                        if (condition != "while_hp_at_or_below_50") u.DefenseHigh += bp;
                        if (condition != "while_hp_above_50") u.DefenseLow += bp;
                        break;
                }
            }
            if (d == null)
            {
                u.Boss = rules.Pve.Enemies[species].Boss;
                foreach (string id in Catalog.Foes[species].skills) Equip(id, 1);
            }
            else
            {
                // D08-Detail §4.1: the form is part of the body, so it comes before gear.
                var form = Evolution.Of(d.Form);
                if (form != null)
                {
                    u.Max += u.Max * form.Hp / 100;
                    u.Power += u.Power * form.Atk / 100;
                    u.Armor += u.Armor * form.Def / 100;
                }
                // D13 §5. Add a worn item's flat bonus once, after age and before
                // skill multipliers. Stored presets, tools and movement speed do
                // not modify a unit's attack rate or its combat stats here.
                u.Body = (u.Max, u.Power, u.Armor);
                foreach (string gearSlot in GearCatalog.Slots)
                {
                    var item = GearPresenter.Worn(island, d.Id, gearSlot, rules.Gear);
                    if (item == null) continue;
                    var def = rules.Gear.Get(item.DefId);
                    if (def.Percent || GearPresenter.EquipBlock(d, def, Core.Text.Lang.Vi) != null) continue;
                    int amount = (int)Math.Floor(GearCatalog.Value(def, item.Enhance) + .5);
                    switch (def.Stat)
                    {
                        case "atk": u.Power += amount; break;
                        case "def": u.Armor += amount; break;
                        case "hp": u.Max += amount; break;
                    }
                }
                u.Geared = (u.Max - u.Body.hp, u.Power - u.Body.atk, u.Armor - u.Body.def);
                // P2 lines and gems add up, then count once over body and flat gear.
                var forge = island.Forge;
                u.Max += u.Max * forge.Total(island, d, "hp_pct") / 100;
                u.Power += u.Power * forge.Total(island, d, "atk_pct") / 100;
                u.Armor += u.Armor * forge.Total(island, d, "def_pct") / 100;
                u.Critical = Math.Min(Forge.MaxCritical, u.Critical + forge.Total(island, d, "crit_chance_pct"));
                u.Accuracy = 100 * forge.Total(island, d, "accuracy_pct");
                u.HastePct += 100 * forge.Total(island, d, "attack_speed_pct");
                // D12 combat research, before skill multipliers.
                u.Power += (int)((long)u.Power * island.Research.Total("dragon_attack") / 100);
                u.Armor += (int)((long)u.Armor * island.Research.Total("dragon_defense") / 100);
                u.Resist = island.Research.Total("element_resistance") + forge.Total(island, d, "resist_all_pct");
                for (int i = 1; i <= SkillCatalog.SlotsAt(level); i++)
                {
                    var sk = d.Skills.Find(k => k.Slot == i);
                    if (sk != null) Equip(sk.Id, sk.Level);
                }
            }
            // Shortens the basic attack cycle only; skill cooldowns stay as authored.
            if (u.HastePct > 0)
                u.Interval = Math.Max(u.Windup, (u.Interval * 10000 + 9999 + u.HastePct) / (10000 + u.HastePct));
            u.Health = u.Max;
            u.Next = u.Windup;
            return u;
        }

        public bool Run(IslandState state, PveStageDef stage, string[] slots, string tactics)
        {
            statuses = state.StatusesEnabled;
            outcome.Portraits = DemoReplay.Capture(state, outcome, slots);
            foreach (string id in outcome.Team)
            {
                var d = state.Dragon(id);
                if (!Catalog.Stats.ContainsKey(d.SpeciesId)) return false;
                var unit = Create(state, d.SpeciesId, d.Level, d.ElementPrimary, Array.IndexOf(slots, id), tactics, d);
                friends.Add(unit);
                outcome.HpMax.Add(id, unit.Max);
            }
            foreach (string id in outcome.Team)
            {
                var unit = friends.Find(u => u.Id == id);
                unit.Affinity = state.Mastery.Bonus(state.Dragon(id)) + state.Mastery.Synergy(friends.FindAll(u => u.Element == unit.Element).Count);
            }
            foreach (var (id, level) in stage.Enemies)
            {
                var en = rules.Pve.Enemies[id];
                var unit = Create(state, id, level, en.Element, foes.Count, Catalog.Foes[id].priority);
                foes.Add(unit);
                outcome.EnemyMaxima.Add(unit.Max);
                if (unit.Boss || outcome.EnemyId == null) outcome.EnemyId = id;
                outcome.EnemyHpMax += unit.Max;
            }

            const int limit = PveCatalog.TimeoutSeconds * Hz;
            for (tick = 1; tick <= limit; tick++)
            {
                if (statuses) Burning();
                foreach (var u in friends) Act(u, friends, foes);
                if (!foes.Exists(x => x.Health > 0)) { outcome.Win = true; break; }
                foreach (var u in foes) Act(u, foes, friends);
                // A reflected hit can defeat the last enemy during its own turn.
                if (!foes.Exists(x => x.Health > 0)) { outcome.Win = true; break; }
                if (!friends.Exists(x => x.Health > 0)) break;
            }
            outcome.Timeout = tick > limit;
            outcome.Seconds = Math.Min(PveCatalog.TimeoutSeconds, (tick + Hz - 1) / Hz);
            return true;
        }

        Unit Pick(Unit source, IEnumerable<Unit> targets, string target, List<Unit> allies)
        {
            switch (target)
            {
                case "self": return source;
                case "lowest_hp": case "lowest_hp_ally": case "lowest_hp_other_ally": case "lowest_hp_enemy":
                    return targets.OrderBy(u => u.Fraction).FirstOrDefault();
                case "strongest": case "highest_atk": case "highest_atk_ally": case "highest_atk_enemy_in_range":
                    return targets.OrderByDescending(u => u.Attack(tick)).FirstOrDefault();
                case "highest_missing_hp_ally": return targets.OrderByDescending(u => u.Max - u.Health).FirstOrDefault();
                case "lowest_def_enemy_in_range": return targets.OrderBy(u => u.Defense(tick)).FirstOrDefault();
                case "highest_def_enemy_in_range": return targets.OrderByDescending(u => u.Defense(tick)).FirstOrDefault();
                case "highest_hp_fraction_enemy": return targets.OrderByDescending(u => u.Fraction).FirstOrDefault();
                case "highest_max_hp_enemy": return targets.OrderByDescending(u => u.Max).FirstOrDefault();
                case "furthest_enemy_in_range": return targets.LastOrDefault();
                case "protect_ally":
                    var weak = allies.Where(x => x != source && x.Health > 0).OrderBy(x => x.Fraction).FirstOrDefault();
                    if (weak != null) return targets.FirstOrDefault(x => x.Target == weak) ?? targets.FirstOrDefault();
                    break;
            }
            return targets.FirstOrDefault();
        }

        /// <summary>Whom this move would reach now, its main target first. Null when it has no use yet.</summary>
        List<Unit> Aim(Unit u, Move move, List<Unit> allies, List<Unit> opponents)
        {
            var shape = Catalog.Moves[move.Def.Id];
            bool other = shape.target.Contains("other_ally");
            var available = (move.Def.Effect == "attack" ? opponents : allies).Where(x => x.Health > 0 && (!other || x != u)).ToList();
            if (available.Count < shape.min) return null;
            var lead = Pick(u, available, shape.target, allies);
            if (lead == null || lead.Fraction > shape.hpGate * 100) return null;
            if (move.Def.Effect == "heal_max_hp_pct" && available.Count(x => x.Health < x.Max) < shape.min) return null;
            available.Remove(lead);
            available.Insert(0, lead);
            return available;
        }

        void Act(Unit u, List<Unit> allies, List<Unit> opponents)
        {
            if (u.Health <= 0 || !opponents.Exists(x => x.Health > 0)) return;
            if (u.Boss)
            {
                Phase(u);
                if (u.PhaseAt != 0) return;
            }
            if (tick < u.Next || tick < u.FrozenEnd) return;
            foreach (var move in u.Moves)
            {
                if (tick - u.Windup < move.Ready) continue;
                var targets = Aim(u, move, allies, opponents);
                if (targets == null) continue;
                bool attack = move.Def.Effect == "attack";
                var shape = Catalog.Moves[move.Def.Id];
                // Resolve the prepared move at its commit tick. The next action
                // starts only after recovery and never bypasses skill cooldown.
                if (tick < u.Next + shape.windup - u.Windup) return;
                int end = tick + shape.cycle - shape.windup;
                move.Ready = end + (int)Math.Round(move.Def.Cooldowns[move.Rank] * Hz);
                u.Next = end + u.Windup;
                foreach (var target in targets.Take(shape.limit))
                {
                    if (u.Health <= 0) break; // defeated by a reflected hit
                    if (attack) Hit(u, target, move);
                    else Assist(u, target, move.Def.Effect, move.Value, shape.duration, move.Def.Id);
                }
                return;
            }
            Hit(u, Pick(u, opponents.Where(x => x.Health > 0), u.Priority, allies), null);
            u.Next = tick + (u.Has(Chill, tick) ? (u.Interval * 100 + 99 - SizeOf(Chill)) / (100 - SizeOf(Chill)) : u.Interval);
        }

        void Phase(Unit u)
        {
            if (!Catalog.Phases.TryGetValue(outcome.StageId, out var phases) || u.Phase >= phases.Length) return;
            var phase = phases[u.Phase];
            if (u.Fraction > phase.threshold * 100 && u.PhaseAt == 0) return;
            if (u.PhaseAt == 0) u.PhaseAt = tick + phase.delay;
            if (tick < u.PhaseAt) return;
            Assist(u, u, phase.action, phase.pct * 100, phase.duration, null);
            u.Phase++;
            u.PhaseAt = 0;
        }

        BattleEvent Record(Unit from, Unit to, string skill)
        {
            var ev = new BattleEvent
            {
                Tick = tick, Actor = from.Id, Target = to.Id, SkillId = skill,
                EnemyActorIndex = from.Enemy ? from.Slot : -1, EnemyIndex = to.Enemy ? to.Slot : from.Enemy ? from.Slot : -1
            };
            outcome.Log.Add(ev);
            return ev;
        }

        void Hit(Unit u, Unit target, Move skill)
        {
            u.Target = target;
            if (target.DodgePct > u.Accuracy && Chance(target.DodgePct - u.Accuracy))
            {
                // No damage, crit or reflect. The dodge skill names the event.
                Record(u, target, target.DodgeSkill);
                return;
            }
            if (u.Has(Blind, tick) && Chance(100 * SizeOf(Blind)))
            {
                Record(u, target, Blind); // missed
                return;
            }
            var reaction = Reaction(u, target);
            var hit = Record(u, target, skill?.Def.Id);
            int multiplier = rules.Pve.FactorPercent(u.Element, target.Element);
            int resistance = Math.Min(MaxResist, (u.Element == target.Element ? Catalog.PrimaryResist : 0) + target.Resist);
            int elemental = (100 - Catalog.ElementShare) * 10000 + Catalog.ElementShare * multiplier * (100 - resistance) * (100 + u.Affinity) / 100;
            if (reaction.effect == "element_component_multiplier")
                elemental += Catalog.ElementShare * multiplier * (100 - resistance) * (100 + u.Affinity) / 100 * (reaction.value - 100) / 100;
            hit.Counter = multiplier > 100;
            hit.Crit = Critical(u);
            // Round the D13 base hit first, then the neutral + primary split and crit.
            long denom = 100L + target.Defense(tick);
            long basis = Math.Max(1, ((long)u.Attack(tick) * (skill?.Value ?? 100) + denom / 2) / denom);
            long scaled = checked(basis * elemental * (hit.Crit ? 3 : 2));
            long damage = Math.Max(1, checked(scaled + 1000000) / 2000000);
            Damage(hit, target, damage);
            if (reaction.id != null) React(u, target, reaction);
            if (statuses && target.Health > 0) Mark(u, target);
            // Direct hits only: a reflected hit never dodges, crits or reflects again.
            var reflect = target.Reflect;
            if (reflect == null || target.Health == 0 || tick < reflect.Ready || !Chance(Catalog.Triggers[reflect.Def.Id] * 100)) return;
            reflect.Ready = tick + (int)Math.Round(reflect.Def.Cooldowns[reflect.Rank] * Hz);
            Damage(Record(target, u, reflect.Def.Id), u, Math.Max(1, damage * reflect.Value / 10000));
        }

        /// <summary>D13-Detail §5: burning comes before anyone acts, and can defeat.</summary>
        void Burning()
        {
            foreach (var u in friends.Concat(foes))
            {
                if (u.Health == 0 || u.Burner == null || tick < u.BurnAt) continue;
                if (u.BurnAt > u.Marks[Burn]) { u.Burner = null; continue; }
                Damage(Record(u.Burner, u, Burn), u, Math.Max(1, (long)u.Max * SizeOf(Burn) / 100));
                u.BurnAt += Hz;
            }
        }

        /// <summary>The reaction this hit sets off: the lowest number that fits, one on a target every two seconds.</summary>
        (string id, string element, string status, string effect, int value, bool consume) Reaction(Unit u, Unit target) =>
            statuses && tick >= target.NextReaction
                ? Array.Find(Catalog.Reactions, r => r.element == u.Element && target.Has(r.status, tick) &&
                    (r.effect != "freeze" || Holdable(target) > 0)) : default;

        /// <summary>How long the target can still be held in its current ten seconds.</summary>
        int Holdable(Unit target) => tick >= target.ControlEnd ? Catalog.HardControl : Catalog.HardControl - target.Controlled;

        void React(Unit u, Unit target, (string id, string element, string status, string effect, int value, bool consume) reaction)
        {
            target.NextReaction = tick + ReactionRest;
            Tell(u, target, reaction.id);
            if (reaction.effect == "spread_burn")
            {
                var near = (target.Enemy ? foes : friends).Where(x => x != target && x.Health > 0 && !x.Has(Burn, tick)).Take(reaction.value);
                foreach (var next in near) Ignite(u, next, target.Marks[Burn]);
            }
            else if (reaction.effect == "freeze" && target.Health > 0)
            {
                if (tick >= target.ControlEnd) { target.ControlEnd = tick + ControlWindow; target.Controlled = 0; }
                int held = Math.Min(reaction.value, Holdable(target));
                target.Controlled += held;
                target.FrozenEnd = tick + held;
            }
            if (reaction.consume) target.Marks.Remove(reaction.status);
        }

        /// <summary>An elemental hit may leave the mark of its element, one from each attacker every three seconds. Again only renews the time.</summary>
        void Mark(Unit u, Unit target)
        {
            if (tick < u.NextMark || !Catalog.Statuses.TryGetValue(u.Element, out var mark) || !Chance(100 * mark.chance)) return;
            if (mark.id == Stun)
            {
                // D10-Detail: the skill being cast stops and half its cooldown counts.
                var (own, others) = target.Enemy ? (foes, friends) : (friends, foes);
                int began = target.Next - target.Windup;
                var cast = tick < began ? null : target.Moves.Find(m => m.Ready <= Math.Max(began, tick - target.Windup) && Aim(target, m, own, others) != null);
                if (cast == null) return;
                cast.Ready = tick + (int)Math.Round(cast.Def.Cooldowns[cast.Rank] * Hz / 2);
                target.Next = tick + target.Windup;
                Tell(u, target, mark.id);
            }
            else if (mark.id == Burn) Ignite(u, target, tick + mark.ticks);
            else
            {
                target.Marks[mark.id] = tick + mark.ticks;
                Tell(u, target, mark.id);
            }
            u.NextMark = tick + MarkRest;
        }

        void Ignite(Unit u, Unit target, int end)
        {
            if (target.Burner == null) target.BurnAt = tick + Hz;
            target.Burner = u;
            target.Marks[Burn] = end;
            Tell(u, target, Burn);
        }

        void Tell(Unit u, Unit target, string id) => Record(u, target, id).Cast = true;

        static void Damage(BattleEvent hit, Unit target, long damage)
        {
            if (target.Health == 0) return;
            if (target.ShieldEnd > hit.Tick)
            {
                int block = (int)Math.Min(damage, target.Shield);
                damage -= block;
                target.Shield -= block;
            }
            hit.Amount = (int)Math.Min(target.Health, damage);
            target.Health -= hit.Amount;
            hit.Defeat = target.Health == 0;
        }

        void Assist(Unit u, Unit dst, string effect, int bp, int duration, string id)
        {
            var ev = Record(u, dst, id);
            ev.Cast = effect != "self_heal" && effect != "heal_max_hp_pct";
            long amount = (long)dst.Max * bp / 10000;
            switch (effect)
            {
                case "self_heal": case "heal_max_hp_pct":
                    ev.Heal = true;
                    ev.Amount = (int)Math.Min(((long)dst.Max * bp + 5000) / 10000, dst.Max - dst.Health);
                    dst.Health += ev.Amount;
                    break;
                case "self_shield": case "shield_max_hp_pct":
                    dst.Shield = (int)Math.Min((long)dst.Max * Catalog.ShieldCap / 100, Math.Max(amount, tick < dst.ShieldEnd ? dst.Shield : 0));
                    dst.ShieldEnd = tick + duration;
                    break;
                case "self_atk_buff": case "atk_buff_pct":
                    dst.AttackPct = Math.Max(bp, tick < dst.AttackEnd ? dst.AttackPct : 0);
                    dst.AttackEnd = tick + duration;
                    break;
                case "def_buff_pct":
                    dst.DefensePct = Math.Max(bp, tick < dst.DefenseEnd ? dst.DefensePct : 0);
                    dst.DefenseEnd = tick + duration;
                    break;
            }
        }
    }
}
