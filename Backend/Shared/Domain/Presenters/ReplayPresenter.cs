using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;

namespace WingsToLight.Domain.Presenters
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
        public int EnemyIndex;
        public string Skill;
        public string Text;
        public bool Crit, Heal;
        /// <summary>Nhãn kèm (Chí mạng, Khắc chế); null nếu không.</summary>
        public string Tag;
        /// <summary>Cả dòng chữ nổi đã ghép sẵn: kỹ năng, số và nhãn kèm.</summary>
        public string Label;
    }

    public sealed class ReplayFrameVM
    {
        public string TimerText;
        /// <summary>Phần nối sau đồng hồ (ví dụ " / 1:30" khi xem lại). Đặt trước khung đầu tiên.</summary>
        public string ClockSuffix = "";
        public string EnemyText;
        public float EnemyHp01;
        public readonly List<ReplayCardVM> Cards = new List<ReplayCardVM>();
        /// <summary>Sự kiện mới trong khoảng (tick trước, tick này].</summary>
        public readonly List<ReplayFloatVM> Floats = new List<ReplayFloatVM>(32);
        public bool Finished;
        internal readonly Dictionary<string, int> Hp = new Dictionary<string, int>();
        internal readonly HashSet<string> Dead = new HashSet<string>();
        internal int[] Foes = Array.Empty<int>();
        internal int FoldedTick = -1, NextEvent;
        internal int ClockSecond = -1, Standing = -1;
        internal string EnemyKey;
        internal BattleOutcome Source;
        // Chữ của cả trận, mỗi dòng chỉ ghép một lần rồi dùng lại (kể cả khi tua).
        internal ReplayFloatVM[] Lines = Array.Empty<ReplayFloatVM>();
        internal string[] Clocks = Array.Empty<string>(), EnemyTexts = Array.Empty<string>();
        internal Lang Language;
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

        /// <summary>
        /// Ghép sẵn mọi dòng chữ của trận vào <paramref name="vm"/> lúc mở màn, để <see cref="Frame"/> không cấp phát khi đang phát.
        /// Không đọc hay đổi gì ngoài chữ hiển thị.
        /// </summary>
        public static void Warm(IslandState s, BattleOutcome o, Lang lang, P1Rules rules, ReplayFrameVM vm)
        {
            Frame(s, o, 0, 0, lang, rules, vm);
            int burst = 0, peak = 0;
            for (int i = 0; i < vm.Lines.Length; i++)
            {
                vm.Lines[i] ??= Line(o.Log[i], lang, rules);
                burst = i > 0 && o.Log[i - 1].Tick == o.Log[i].Tick ? burst + 1 : 1;
                peak = Math.Max(peak, burst);
            }
            if (vm.Floats.Capacity < peak) vm.Floats.Capacity = peak;
            for (int i = 0; i < vm.Clocks.Length; i++) vm.Clocks[i] ??= Clock(i * TicksPerSecond) + vm.ClockSuffix;
            for (int i = 0; i < vm.EnemyTexts.Length; i++) vm.EnemyTexts[i] ??= EnemyLine(o, vm, i, lang, rules);
            vm.Floats.Clear();
        }

        static ReplayFloatVM Line(BattleEvent ev, Lang lang, P1Rules rules)
        {
            string skill = rules.Skills.Get(ev.SkillId)?.Name.Get(lang);
            string text = ev.Cast ? (skill == null ? Loc.Get("ui.replay.phase", lang) : "") :
                ev.Dodged ? Loc.Get("ui.replay.dodged", lang) :
                ev.Amount == 0 && !ev.Heal ? Loc.Get("ui.replay.blocked", lang) :
                (ev.Heal ? "+" : "-") + Fmt.Number(ev.Amount, NumberStyle.Full, lang);
            string tag = ev.Crit ? Loc.Get("ui.replay.crit", lang) : ev.Counter ? Loc.Get("ui.replay.counter", lang) : null;
            string label = tag != null ? text + " " + tag : text;
            if (skill != null) label = string.IsNullOrEmpty(label) ? skill : skill + "  " + label;
            return new ReplayFloatVM
            {
                Target = ev.Target, EnemyIndex = ev.EnemyIndex, Skill = skill, Text = text,
                Crit = ev.Crit, Heal = ev.Heal, Tag = tag, Label = label,
            };
        }

        static string EnemyLine(BattleOutcome o, ReplayFrameVM vm, int standing, Lang lang, P1Rules rules) =>
            vm.Foes.Length == 1 && Loc.Has(vm.EnemyKey) ? Loc.Get(vm.EnemyKey, lang) :
            vm.Foes.Length == 1 && lang == Lang.Vi && rules.Pve.Enemies.TryGetValue(o.EnemyId ?? "", out var enemy)
                ? enemy.Name : $"{Loc.Get("ui.prep.enemies", lang)}  {standing}/{vm.Foes.Length}";

        public static ReplayFrameVM Frame(IslandState s, BattleOutcome o, int prevTick, int tick, Lang lang, P1Rules rules, ReplayFrameVM reuse = null)
        {
            int end = EndTick(o);
            tick = Math.Min(tick, end);
            var vm = reuse ?? new ReplayFrameVM();
            bool rebuildCards = vm.Source != o || vm.Language != lang;
            int count = Math.Max(1, o.EnemyMaxima.Count);
            if (rebuildCards)
            {
                vm.Cards.Clear(); vm.Source = o; vm.Language = lang; vm.Standing = -1; vm.EnemyKey = "ui.arena." + o.EnemyId;
                vm.ClockSecond = -1;
                vm.Lines = new ReplayFloatVM[o.Log.Count];
                vm.Clocks = new string[end / TicksPerSecond + 1];
                vm.EnemyTexts = new string[count + 1];
            }
            int second = tick / TicksPerSecond;
            if (vm.ClockSecond != second)
            {
                vm.ClockSecond = second;
                vm.TimerText = vm.Clocks[second] ??= Clock(tick) + vm.ClockSuffix;
            }
            vm.Finished = tick >= end;
            vm.Floats.Clear();
            var hp = vm.Hp;
            var dead = vm.Dead;
            // A normal 4x frame only consumes the new interval. A seek, overlapping
            // interval or different replay must reconstruct the requested state.
            if (rebuildCards || prevTick != vm.FoldedTick || tick < vm.FoldedTick || vm.Foes.Length != count)
            {
                hp.Clear();
                foreach (var pair in o.HpMax) hp.Add(pair.Key, pair.Value);
                dead.Clear();
                if (vm.Foes.Length != count) vm.Foes = new int[count];
                if (o.EnemyMaxima.Count == 0) vm.Foes[0] = o.EnemyHpMax;
                else o.EnemyMaxima.CopyTo(vm.Foes);
                vm.NextEvent = 0;
            }
            vm.FoldedTick = tick;
            var foes = vm.Foes;
            while (vm.NextEvent < o.Log.Count)
            {
                int n = vm.NextEvent;
                var ev = o.Log[n];
                if (ev.Tick > tick) break;
                vm.NextEvent++;
                if (ev.Target == "enemy")
                {
                    int i = ev.EnemyIndex;
                    if (i < 0 || i >= foes.Length || foes[i] == 0) continue;
                    int max = o.EnemyMaxima.Count == 0 ? o.EnemyHpMax : o.EnemyMaxima[i];
                    foes[i] = ev.Defeat ? 0 : ev.Heal ? Math.Min(max, foes[i] + ev.Amount) : Math.Max(0, foes[i] - ev.Amount);
                }
                else
                {
                    if (dead.Contains(ev.Target) || !hp.TryGetValue(ev.Target, out int previous)) continue;
                    hp[ev.Target] = ev.Defeat ? 0 : ev.Heal ? Math.Min(o.HpMax[ev.Target], previous + ev.Amount) :
                        Math.Max(0, previous - ev.Amount);
                    if (ev.Defeat) dead.Add(ev.Target);
                }
                if (ev.Tick <= prevTick) continue;
                vm.Floats.Add(vm.Lines[n] ??= Line(ev, lang, rules));
            }
            int enemyHp = 0, standing = 0;
            foreach (int remaining in foes)
            {
                enemyHp += remaining;
                if (remaining > 0) ++standing;
            }
            if (vm.Standing != standing)
            {
                vm.Standing = standing;
                vm.EnemyText = vm.EnemyTexts[standing] ??= EnemyLine(o, vm, standing, lang, rules);
            }
            vm.EnemyHp01 = o.EnemyHpMax > 0 ? enemyHp / (float)o.EnemyHpMax : 0;
            for (int i = 0; i < o.Team.Count && i < MaxTeam; i++)
            {
                string id = o.Team[i];
                if (rebuildCards)
                {
                    var d = s.Dragon(id);
                    var portrait = o.Portraits?.Get(id);
                    vm.Cards.Add(new ReplayCardVM
                    {
                        UxId = $"replay.card[{i + 1}]", DragonId = id,
                        NameText = portrait?.Name.Get(lang) ?? (d != null ? DragonPresenter.DisplayName(d, lang) : id),
                        ElementId = portrait?.Element ?? d?.ElementPrimary,
                    });
                }
                var card = vm.Cards[i];
                card.Hp01 = Math.Max(0, hp[id]) / (float)Math.Max(1, o.HpMax[id]);
                card.Defeated = dead.Contains(id);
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
