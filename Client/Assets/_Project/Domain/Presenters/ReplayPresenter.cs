using System;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    public sealed class ReplayCardVM
    {
        public string UxId, DragonId, NameText, ElementId;
        public float Hp01;
        public bool Defeated;
    }

    public sealed class ReplayFloatVM
    {
        /// <summary>"enemy" hoặc dragon_id.</summary>
        public string Target;
        public string Text;
        public bool Crit, Heal;
        /// <summary>Nhãn kèm (Chí mạng, Khắc chế); null nếu không.</summary>
        public string Tag;
    }

    public sealed class ReplayFrameVM
    {
        public string TimerText;
        public string EnemyText;
        public float EnemyHp01;
        public readonly List<ReplayCardVM> Cards = new List<ReplayCardVM>();
        /// <summary>Sự kiện mới trong khoảng (tick trước, tick này].</summary>
        public readonly List<ReplayFloatVM> Floats = new List<ReplayFloatVM>();
        public bool Finished;
    }

    /// <summary>
    /// S42 <c>battle_replay</c> (H05 §3): phát lại nhật ký đã có, 10 bước/giây, tốc độ 1×/2×/4×; không tính lại trận.
    /// Bỏ qua → <c>pve_result</c> ngay với kết quả đã có.
    /// </summary>
    public static class ReplayPresenter
    {
        public const int TicksPerSecond = 10;
        public static readonly int[] Speeds = { 1, 2, 4 };
        public const int MaxTeam = 5;

        /// <summary>Tick kết thúc: thắng hoặc hết giờ là hết trận; toàn đội gục thì dừng ở cú gục cuối.</summary>
        public static int EndTick(BattleOutcome o)
        {
            int end = o.Seconds * TicksPerSecond;
            if (!o.Win && !o.Timeout && o.Log.Count > 0) end = Math.Min(end, o.Log[o.Log.Count - 1].Tick + TicksPerSecond);
            return end;
        }

        public static string Clock(int tick) => $"{tick / TicksPerSecond / 60}:{tick / TicksPerSecond % 60:00}";

        public static ReplayFrameVM Frame(IslandState s, BattleOutcome o, int prevTick, int tick, Lang lang, P1Rules rules)
        {
            int end = EndTick(o);
            tick = Math.Min(tick, end);
            var vm = new ReplayFrameVM { TimerText = Clock(tick), Finished = tick >= end };
            var enemy = rules.Pve.Enemies.TryGetValue(o.EnemyId ?? "", out var e) ? e : null;
            vm.EnemyText = enemy?.Name ?? "";
            var hp = new Dictionary<string, int>(o.HpMax);
            var dead = new HashSet<string>();
            int enemyHp = o.EnemyHpMax;
            foreach (var ev in o.Log)
            {
                if (ev.Tick > tick) break;
                if (ev.Target == "enemy") enemyHp -= ev.Amount;
                else if (ev.Heal) hp[ev.Target] = Math.Min(o.HpMax[ev.Target], hp[ev.Target] + ev.Amount);
                else hp[ev.Target] -= ev.Amount;
                if (ev.Defeat && ev.Target != "enemy") dead.Add(ev.Target);
                if (ev.Tick <= prevTick) continue;
                vm.Floats.Add(new ReplayFloatVM
                {
                    Target = ev.Target,
                    Text = (ev.Heal ? "+" : "-") + Fmt.Number(ev.Amount, NumberStyle.Full, lang),
                    Crit = ev.Crit, Heal = ev.Heal,
                    Tag = ev.Crit ? Loc.Get("ui.replay.crit", lang) : ev.Counter ? Loc.Get("ui.replay.counter", lang) : null,
                });
            }
            vm.EnemyHp01 = o.EnemyHpMax > 0 ? Math.Max(0, enemyHp) / (float)o.EnemyHpMax : 0;
            for (int i = 0; i < o.Team.Count && i < MaxTeam; i++)
            {
                string id = o.Team[i];
                var d = s.Dragon(id);
                vm.Cards.Add(new ReplayCardVM
                {
                    UxId = $"replay.card[{i + 1}]", DragonId = id,
                    NameText = d != null ? DragonPresenter.DisplayName(d, lang) : id,
                    ElementId = d?.ElementPrimary,
                    Hp01 = Math.Max(0, hp[id]) / (float)Math.Max(1, o.HpMax[id]),
                    Defeated = dead.Contains(id),
                });
            }
            return vm;
        }

        public static int NextSpeed(int current)
        {
            int i = Array.IndexOf(Speeds, current);
            return Speeds[(i + 1) % Speeds.Length];
        }
    }
}
