using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// PvE P1 · bản đồ màn (S40), chuẩn bị (S41) và kết quả (S43).
    /// ReplayPresenter dựng S42 từ biên nhận hoặc lịch sử trên đảo.
    /// </summary>
    public static class PvePresenter
    {
        public const string ResolveEndpoint = "UI_pve_resolve";
        /// <summary>Fights a stage TrialRuns times without prizes, costs or records and only tells how many were won (i-cd-thao-luyen).</summary>
        public const string TrialEndpoint = "pve.trial";
        internal const string TrialStat = "formation_practice";
        internal const int TrialRuns = 20;
        public static readonly string[] Tactics = { "nearest", "lowest_hp", "strongest", "protect_ally" };

        // ── Khóa màn ────────────────────────────────────────────────────────────

        /// <summary>Lý do khóa (null nếu mở): Nhà chính trước, rồi màn trước (S40 §2).</summary>
        public static string LockReason(IslandState s, PveStageDef st, Lang lang)
        {
            if (s.Account.HqLevel < st.UnlockHq) return Loc.Format("ui.pve.locked_hq", lang, ("n", st.UnlockHq.ToString()));
            if (st.Previous != null && !s.Pve.FirstWins.Contains(st.Previous))
                return Loc.Format("ui.pve.locked_prev", lang, ("m", int.Parse(st.Previous.Substring(4)).ToString()));
            return null;
        }

        /// <summary>Màn kế tiếp: màn mở đầu tiên chưa thắng; hết thì màn mở cuối.</summary>
        public static PveStageDef NextStage(IslandState s, PveCatalog cat)
        {
            PveStageDef lastOpen = null;
            foreach (var st in cat.Stages)
            {
                if (LockReason(s, st, Lang.Vi) != null) continue;
                lastOpen = st;
                if (!s.Pve.FirstWins.Contains(st.Id)) return st;
            }
            return lastOpen ?? cat.Stages[0];
        }

        internal static EnemyDef MainEnemy(PveStageDef st, PveCatalog cat)
        {
            EnemyDef best = null;
            int bestLv = -1;
            foreach (var (id, lv) in st.Enemies)
            {
                var e = cat.Enemies[id];
                if (e.Boss || lv > bestLv) { best = e; bestLv = e.Boss ? int.MaxValue : lv; }
            }
            return best;
        }

        static List<EnemyChipVM> EnemyChips(PveStageDef st, PveCatalog cat, Lang lang)
        {
            var list = new List<EnemyChipVM>();
            foreach (var (id, lv) in st.Enemies)
            {
                var e = cat.Enemies[id];
                list.Add(new EnemyChipVM
                {
                    EnemyId = e.Id, NameText = Loc.Get("ui.arena." + e.Id, lang), ElementId = e.Element, ElementText = Loc.Get("element." + e.Element, lang),
                    LevelText = Loc.Format("ui.hud.level", lang, ("n", lv.ToString())), Boss = e.Boss,
                });
            }
            return list;
        }

        static RewardVM Reward(QuestReward r, Lang lang, P1Rules rules)
        {
            var vm = QuestPresenter.Reward(r, lang, rules.Quests);
            if (r.Type == QuestReward.Kind.Item && rules.Items.Get(r.Id) is ItemDef d)
            {
                vm.NameText = d.Name.Get(lang);
                vm.Initial = vm.NameText.Substring(0, 1);
            }
            if (r.Type == QuestReward.Kind.Egg && rules.Pve.Species.TryGetValue(r.Id, out var sp))
            {
                vm.NameText = Loc.Format("ui.quest.egg", lang, ("species", sp.Get(lang)));
                vm.Initial = sp.Get(lang).Substring(0, 1);
            }
            return vm;
        }

        // ── Bản đồ ──────────────────────────────────────────────────────────────

        public static PveMapVM Map(IslandState s, string selectedId, long now, Lang lang, P1Rules rules)
        {
            var cat = rules.Pve;
            var next = NextStage(s, cat);
            var selected = cat.Get(selectedId) ?? next;
            var vm = new PveMapVM();
            foreach (var st in cat.Stages)
            {
                string lockText = LockReason(s, st, lang);
                var state = s.Pve.FirstWins.Contains(st.Id) ? PveNodeState.Won
                    : lockText != null ? PveNodeState.Locked
                    : st == next ? PveNodeState.Next : PveNodeState.Open;
                vm.Nodes.Add(new PveNodeVM
                {
                    StageId = st.Id, NumberText = st.Number.ToString(), State = state, Boss = st.BossPhases > 0, Selected = st == selected,
                    LockText = state == PveNodeState.Locked && s.Account.HqLevel < st.UnlockHq
                        ? Loc.Format("ui.pve.locked_hq_short", lang, ("n", st.UnlockHq.ToString())) : null,
                });
            }
            vm.Card = Card(s, selected, now, lang, rules);
            return vm;
        }

        public static PveCardVM Card(IslandState s, PveStageDef st, long now, Lang lang, P1Rules rules)
        {
            var cat = rules.Pve;
            var vm = new PveCardVM
            {
                StageId = st.Id,
                TitleText = st.Number + ". " + Loc.Get("ui.arena." + st.Id, lang),
                DescText = Loc.Get("ui.arena.desc." + st.Id, lang),
                BossText = st.BossPhases > 0 ? Loc.Format("ui.pve.boss", lang, ("n", st.BossPhases.ToString())) : null,
                SuggestText = Loc.Format("ui.pve.suggest", lang, ("lv", st.RecLevel.ToString()), ("n", st.RecTeam.ToString())),
                WinText = Loc.Format("ui.pve.win", lang, ("t", Fmt.Duration(PveCatalog.TimeoutSeconds, lang))),
                FirstWinClaimed = s.Pve.FirstWins.Contains(st.Id),
                RepeatLeftText = Loc.Format("ui.pve.repeat_left", lang, ("n", s.Pve.RepeatLeft(now).ToString())),
                LockText = LockReason(s, st, lang),
            };
            vm.Enemies.AddRange(EnemyChips(st, cat, lang));
            foreach (var r in st.FirstWin) vm.FirstWin.Add(Reward(r, lang, rules));
            foreach (var r in st.RepeatWin) vm.Repeat.Add(Reward(r, lang, rules));

            vm.Prepare = new ActionVM
            {
                UxId = "pve.prepare", LabelText = Loc.Get("ui.pve.prepare", lang), Target = "pve_prep?stage=" + st.Id,
                Enabled = vm.LockText == null, DisabledReasonText = vm.LockText,
            };
            // Đánh nhanh: chỉ khi màn đã từng đánh với đội cũ (S40 §3, §5.3).
            if (vm.LockText == null && s.Pve.LastStage != null && (s.Pve.FirstWins.Contains(st.Id) || s.Pve.LastStage == st.Id))
            {
                int missing = 0, have = 0;
                foreach (var id in s.Pve.LastLineup)
                {
                    if (id == null) continue;
                    var d = s.Dragon(id);
                    if (d == null || Ineligible(d, now) != null) missing++;
                    else have++;
                }
                if (have + missing > 0)
                {
                    vm.Quick = DragonPresenter.WriteAction(s, lang, "pve.quick", ResolveEndpoint,
                        missing == 0 ? Loc.Get("ui.pve.quick", lang) : Loc.Format("ui.pve.quick_missing", lang, ("n", missing.ToString())),
                        pendingKey: "battle", blockedReasonKey: null);
                    vm.Quick.TargetId = st.Id;
                    if (missing > 0)
                    {
                        // Đội cũ không còn hợp lệ: nút mở chuẩn bị thay vì gửi.
                        vm.Quick.Endpoint = null;
                        vm.Quick.Target = "pve_prep?stage=" + st.Id;
                    }
                    else vm.Quick.Payload = Payload(st.Id, s.Pve.LastLineup, s.Pve.Tactics, rules);
                }
            }
            return vm;
        }

        // ── Chuẩn bị ────────────────────────────────────────────────────────────

        /// <summary>Một lý do theo thứ tự S41 §4: tiến hóa · bận · tuổi · sức khỏe.</summary>
        public static string Ineligible(DragonState d, long now)
        {
            if (d.Evolving) return "ui.prep.reason.evolving";
            if (d.Task != null && d.Task.EndAt > now) return "ui.prep.reason.busy";
            if (d.Age == AgeStage.Baby) return "ui.prep.reason.age";
            if (d.Health < PveCatalog.MinHealth) return "ui.prep.reason.health";
            return null;
        }

        public static int Match(DragonState d, EnemyDef main, PveCatalog cat)
        {
            float f = cat.Factor(d.ElementPrimary, main.Element);
            return f > 1f ? 1 : f < 1f ? -1 : 0;
        }

        static PrepDragonVM PrepDragon(DragonState d, EnemyDef main, bool inTeam, long now, Lang lang, P1Rules rules)
        {
            string reason = Ineligible(d, now);
            int match = Match(d, main, rules.Pve);
            return new PrepDragonVM
            {
                DragonId = d.Id,
                NameText = DragonPresenter.DisplayName(d, lang),
                LevelText = Loc.Format("ui.hud.level", lang, ("n", d.Level.ToString())),
                ElementId = d.ElementPrimary,
                ElementText = Loc.Get("element." + d.ElementPrimary, lang),
                HpText = d.Health + "%",
                Eligible = reason == null && !inTeam,
                ReasonText = reason != null ? Loc.Get(reason, lang) : inTeam ? Loc.Get("ui.prep.reason.in_team", lang) : null,
                InTeam = inTeam,
                Match = match,
                MatchText = Loc.Get(match > 0 ? "ui.prep.match.up" : match < 0 ? "ui.prep.match.down" : "ui.prep.match.even", lang),
            };
        }

        public static PrepScreenVM Prep(IslandState s, string stageId, string[] lineup, string tactics, long now, Lang lang, P1Rules rules)
        {
            var cat = rules.Pve;
            var st = cat.Get(stageId) ?? NextStage(s, cat);
            var main = MainEnemy(st, cat);
            if (Array.IndexOf(Tactics, tactics) < 0) tactics = Tactics[0];
            var vm = new PrepScreenVM
            {
                StageId = st.Id,
                TitleText = st.Number + ". " + Loc.Get("ui.arena." + st.Id, lang),
                TacticsText = Loc.Format("ui.prep.tactics", lang, ("t", Loc.Get("ui.prep.tactic." + tactics, lang))),
                TacticsDesc = Loc.Get("ui.prep.tactic." + tactics + ".desc", lang),
            };
            vm.Enemies.AddRange(EnemyChips(st, cat, lang));
            var inTeam = new HashSet<string>();
            int count = 0;
            for (int i = 0; i < PveCatalog.TeamMax; i++)
            {
                var d = lineup != null && i < lineup.Length && lineup[i] != null ? s.Dragon(lineup[i]) : null;
                if (d == null) continue;
                inTeam.Add(d.Id);
                count++;
                var slot = PrepDragon(d, main, false, now, lang, rules);
                slot.InTeam = true;
                vm.Slots[i] = slot;
            }
            // Hàng chọn: sức mạnh (cấp) giảm dần, rồng không dùng được mờ kèm một lý do.
            var roster = new List<DragonState>(s.Dragons);
            roster.Sort((a, b) => b.Level.CompareTo(a.Level));
            foreach (var d in roster) vm.Roster.Add(PrepDragon(d, main, inTeam.Contains(d.Id), now, lang, rules));

            if (count > 0 && count < st.RecTeam) vm.FewerText = Loc.Format("ui.prep.fewer", lang, ("n", st.RecTeam.ToString()));
            bool anyBad = false;
            foreach (var slot in vm.Slots) if (slot != null && slot.ReasonText != null) anyBad = true;
            vm.Fight = DragonPresenter.WriteAction(s, lang, "prep.fight", ResolveEndpoint, Loc.Get("ui.prep.fight", lang),
                pendingKey: "battle", blockedReasonKey: count == 0 ? "ui.prep.need_one" : anyBad ? "error.DRAGON_INELIGIBLE" : null);
            vm.Fight.TargetId = st.Id;
            vm.Fight.Payload = Payload(st.Id, lineup, tactics, rules);

            // Điền đội lần trước: ẩn khi đội hiện tại đã là đội cũ.
            bool same = true;
            for (int i = 0; i < PveCatalog.TeamMax; i++)
            {
                string a = lineup != null && i < lineup.Length ? lineup[i] : null;
                if (a != s.Pve.LastLineup[i]) same = false;
            }
            bool hasLast = Array.Exists(s.Pve.LastLineup, x => x != null);
            Reactions(vm, lang, rules);
            if (!same && hasLast) vm.AutoFill = new ActionVM { UxId = "prep.auto_fill", LabelText = Loc.Get("ui.prep.auto_fill", lang) };
            return vm;
        }

        public const int ReactionHintMax = 2;

        /// <summary>
        /// Gợi ý phản ứng cho đội đang xếp (S41, EMOTIONAL_REWARD_V1 §3). Chỉ tính rồng hợp lệ trong ô; nguồn nguyên tố là
        /// đòn đánh thường (basic_attacks.element_component = true, mang nguyên tố chính của rồng), không suy từ gen ẩn
        /// hay kỹ năng chưa trang bị. Mỗi phản ứng hiện một lần, theo thứ tự REA, tối đa 2.
        /// </summary>
        public static void Reactions(PrepScreenVM vm, Lang lang, P1Rules rules)
        {
            var cat = rules.Pve;
            int found = 0;
            foreach (var r in cat.Reactions)
            {
                int from = -1, to = -1;
                for (int i = 0; i < PveCatalog.TeamMax && from < 0; i++)
                {
                    var a = vm.Slots[i];
                    if (a == null || a.ReasonText != null || a.ElementId != r.Applier) continue;
                    for (int j = 0; j < PveCatalog.TeamMax; j++)
                    {
                        var b = vm.Slots[j];
                        if (j == i || b == null || b.ReasonText != null || b.ElementId != r.Trigger) continue;
                        from = i;
                        to = j;
                        break;
                    }
                }
                if (from < 0) continue;
                found++;
                if (vm.Reactions.Count >= ReactionHintMax) continue;
                vm.Reactions.Add(new ReactionHintVM
                {
                    ReactionId = r.Id,
                    FromSlot = from,
                    ToSlot = to,
                    FromElementId = r.Applier,
                    ToElementId = r.Trigger,
                    TitleText = Loc.Get("ui.battle.reaction." + r.Id, lang),
                    EffectText = ReactionEffect(r, lang),
                    ConditionText = Loc.Format("ui.prep.reaction.condition", lang,
                        ("a", Loc.Get("element." + r.Applier, lang)),
                        ("status", Loc.Get("status." + r.TargetStatus, lang)),
                        ("b", Loc.Get("element." + r.Trigger, lang))),
                    TagText = Loc.Get("ui.prep.reaction.maybe", lang),
                });
            }
            if (found == 0) return;
            vm.ReactionsHeader = Loc.Get("ui.battle.combo_possible", lang);
            vm.ReactionsNote = Loc.Get("ui.battle.combo_condition", lang);
            if (found > vm.Reactions.Count)
                vm.MoreReactionsText = Loc.Format("ui.prep.reaction.more", lang, ("n", (found - vm.Reactions.Count).ToString()));
            if (!cat.ReactionsSupported) vm.ReactionsUnsupportedText = Loc.Get("ui.battle.combo_unsupported", lang);
        }

        static string Decimal(float v, Lang lang)
        {
            string s = v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return lang == Lang.Vi ? s.Replace('.', ',') : s;
        }

        public static string ReactionEffect(ReactionDef r, Lang lang)
        {
            string status = Loc.Get("status." + r.TargetStatus, lang);
            string text;
            switch (r.Effect)
            {
                case "freeze":
                    text = Loc.Format("ui.prep.reaction.effect.freeze", lang, ("s", Decimal(r.Value, lang)));
                    break;
                case "spread_burn":
                    text = Loc.Format("ui.prep.reaction.effect.spread", lang, ("status", status), ("n", Decimal(r.Value, lang)));
                    break;
                case "extend_status":
                    text = Loc.Format("ui.prep.reaction.effect.extend", lang, ("status", status), ("s", Decimal(r.Value, lang)));
                    break;
                default:
                    text = Loc.Format("ui.prep.reaction.effect.multiplier", lang, ("v", Decimal(r.Value, lang)));
                    break;
            }
            // Đóng băng đã tự nói trạng thái bị dùng hết; các phản ứng khác ghi thêm khi gỡ trạng thái.
            if (r.Consume && r.Effect != "freeze") text += Loc.Format("ui.prep.reaction.consume", lang, ("status", status));
            return text;
        }

        public static string Payload(string stageId, string[] lineup, string tactics, P1Rules rules)
        {
            var ids = new string[PveCatalog.TeamMax];
            for (int i = 0; i < ids.Length; i++) ids[i] = lineup != null && i < lineup.Length ? lineup[i] ?? "" : "";
            return "stage_id=" + stageId + "&lineup=" + string.Join(",", ids) + "&tactics=" + tactics + "&config_version=" + rules.DataVersion;
        }

        // ── Kết quả ─────────────────────────────────────────────────────────────

        public static PveResultVM Result(IslandState s, BattleOutcome o, long now, Lang lang, P1Rules rules)
        {
            var cat = rules.Pve;
            var st = cat.Get(o.StageId);
            var vm = new PveResultVM
            {
                Win = o.Win,
                TitleText = Loc.Get(o.Win ? "ui.result.win" : "ui.result.lose", lang),
                TimeText = Loc.Format("ui.result.time", lang, ("t", Fmt.Duration(o.Seconds, lang))),
            };
            if (TryBattleContributions(o, lang, out var contributions))
                vm.Contributions.AddRange(contributions);
            else
                vm.ContributionLogUnavailable = o.Team.Count > 0;
            if (o.Win)
            {
                if (o.Rewards != null)
                    foreach (var r in o.Rewards)
                    {
                        if (r.Type == QuestReward.Kind.Egg)
                            vm.EggText = Loc.Format("ui.result.egg", lang, ("species", cat.Species.TryGetValue(r.Id, out var sp) ? sp.Get(lang) : r.Id));
                        else vm.Rewards.Add(Reward(r, lang, rules));
                    }
                if (o.Xp > 0)
                    foreach (var id in o.Team)
                    {
                        var d = s.Dragon(id);
                        int earned = o.Progress.TryGetValue(id, out var progress) ? progress.xp : o.Xp;
                        if (d != null) vm.Xp.Add((DragonPresenter.DisplayName(d, lang), "+" + Fmt.Number(earned, NumberStyle.Full, lang) + " XP"));
                    }
                if (!o.FirstWin)
                    vm.LeftText = o.Rewards == null ? Loc.Get("ui.result.no_repeat", lang)
                        : Loc.Format("ui.result.left", lang, ("n", s.Pve.RepeatLeft(now).ToString()));
            }
            else
            {
                vm.NoRewardText = Loc.Get("ui.result.no_reward", lang);
                vm.TipText = Tip(s, st, o.Team, rules, lang);
            }

            var next = st != null ? cat.Stages.Find(x => x.Previous == st.Id) : null;
            var retry = new ActionVM { UxId = "result.retry", LabelText = Loc.Get("ui.result.retry", lang), Target = "pve_prep?stage=" + o.StageId };
            var home = new ActionVM { UxId = "result.home", LabelText = Loc.Get("ui.result.home", lang), Target = "island" };
            if (o.Win && o.FirstWin && next != null && LockReason(s, next, lang) == null)
            {
                vm.Primary = new ActionVM { UxId = "result.next", LabelText = Loc.Get("ui.result.next", lang), Target = "pve_prep?stage=" + next.Id };
                vm.Secondary.Add(retry);
                vm.Secondary.Add(home);
            }
            else if (o.Win && o.Rewards == null)
            {
                vm.Primary = home;
                vm.Secondary.Add(retry);
            }
            else if (o.Win)
            {
                vm.Primary = retry;
                vm.Secondary.Add(home);
            }
            else
            {
                vm.Primary = retry;
                vm.Secondary.Add(new ActionVM { UxId = "result.change", LabelText = Loc.Get("ui.result.change", lang), Target = "pve_prep?stage=" + o.StageId });
                vm.Secondary.Add(home);
            }
            return vm;
        }

        // Read the settled HP deltas. No damage formula, reward, or live roster lookup here.
        static bool TryBattleContributions(BattleOutcome outcome, Lang lang, out PveContributionVM[] rows)
        {
            rows = null;
            if (outcome.Log.Count == 0 || outcome.Team.Count == 0 || outcome.Team.Count > PveCatalog.TeamMax)
                return false;

            var lineup = new PveContributionVM[outcome.Team.Count];
            var members = new Dictionary<string, PveContributionVM>(StringComparer.Ordinal);
            for (int i = 0; i < lineup.Length; ++i)
            {
                string id = outcome.Team[i];
                if (string.IsNullOrEmpty(id) || id == "enemy" || members.ContainsKey(id)) return false;
                var portrait = outcome.Portraits?.Get(id);
                int slot = portrait?.Slot ?? i;
                string number = Fmt.Number(slot + 1L, NumberStyle.Full, lang);
                string label = Loc.Format("ui.result.report.slot", lang, ("n", number));
                string name = portrait?.Name.Get(lang);
                if (!string.IsNullOrEmpty(name)) label += " · " + name;
                var row = new PveContributionVM
                {
                    Label = label, NameText = string.IsNullOrEmpty(name) ? null : name, ElementId = portrait?.Element,
                };
                members.Add(id, row);
                lineup[i] = row;
            }

            int previousTick = 0;
            foreach (var e in outcome.Log)
            {
                if (e == null || e.Amount < 0 || e.Tick < previousTick ||
                    string.IsNullOrEmpty(e.Actor) || string.IsNullOrEmpty(e.Target)) return false;
                previousTick = e.Tick;
                bool enemySource = e.Actor == "enemy", enemyTarget = e.Target == "enemy";
                members.TryGetValue(e.Actor, out var source);
                members.TryGetValue(e.Target, out var target);
                if ((!enemySource && source == null) || (!enemyTarget && target == null)) return false;
                if (e.Cast) continue; // Buff/shield casts are not HP deltas.
                if (e.Heal)
                {
                    if (source != null && target != null) source.HealingDone += e.Amount;
                }
                else
                {
                    if (source != null && enemyTarget) source.DamageDealt += e.Amount;
                    if (enemySource && target != null) target.DamageTaken += e.Amount;
                }
            }
            string Number(long value) => Fmt.Number(value, NumberStyle.Full, lang);
            foreach (var row in lineup)
                row.MetricsText = Loc.Format("ui.result.report.metrics", lang,
                    ("dealt", Number(row.DamageDealt)), ("taken", Number(row.DamageTaken)),
                    ("heal", Number(row.HealingDone)));
            rows = lineup;
            return true;
        }

        /// <summary>Gợi ý khách quan khi thua (S43 §2): khắc chế nguyên tố, nếu không thì cấp. Không nhắc mua.</summary>
        static string Tip(IslandState s, PveStageDef st, IEnumerable<string> team, P1Rules rules, Lang lang)
        {
            if (st == null) return null;
            var main = MainEnemy(st, rules.Pve);
            int total = 0, n = 0;
            string weak = null;
            foreach (var id in team)
            {
                var d = s.Dragon(id);
                if (d == null) continue;
                total += d.Level;
                n++;
                if (rules.Pve.Factor(main.Element, d.ElementPrimary) > 1f) weak = d.ElementPrimary;
            }
            if (weak != null)
                return Loc.Format("ui.result.tip_element", lang, ("a", Loc.Get("element." + main.Element, lang)), ("b", Loc.Get("element." + weak, lang)));
            return Loc.Format("ui.result.tip_level", lang, ("n", st.RecLevel.ToString()), ("m", (n > 0 ? total / n : 0).ToString()));
        }
    }

    /// <summary>Kết quả trận trong biên nhận battle.resolve (giả).</summary>
    public sealed class BattleOutcome
    {
        public string StageId;
        public bool Win;
        public bool FirstWin;
        public int Seconds;
        /// <summary>Thưởng đã cộng; null khi không có thưởng (thua hoặc hết lượt lặp).</summary>
        public QuestReward[] Rewards;
        public int Xp;
        public readonly List<string> Team = new List<string>();
        public DemoReplay Portraits;
        public readonly List<int> EnemyMaxima = new List<int>();
        public readonly Dictionary<string, (int before, int after, int xp)> Progress =
            new Dictionary<string, (int, int, int)>(StringComparer.Ordinal);
        /// <summary>Nhật ký trận (H05 §3: t, actor, target, damage, flags) — chỉ để phát lại, không tính lại.</summary>
        public readonly List<BattleEvent> Log = new List<BattleEvent>();
        public string EnemyId;
        public int EnemyHpMax;
        public readonly Dictionary<string, int> HpMax = new Dictionary<string, int>();
        /// <summary>Thua do hết giờ (còn rồng đứng) hay do toàn đội gục.</summary>
        public bool Timeout;
    }

    /// <summary>Một sự kiện trong nhật ký; Tick tính 10 bước/giây.</summary>
    public sealed class BattleEvent
    {
        public int Tick;
        public int EnemyIndex, EnemyActorIndex = -1;
        public string SkillId;
        /// <summary>"enemy" hoặc dragon_id.</summary>
        public string Actor, Target;
        /// <summary>Sát thương (hoặc lượng hồi khi Heal).</summary>
        public int Amount;
        public bool Crit, Counter, Heal, Defeat, Cast;

        // The skill that decided the event is already in the saved log, so these
        // need no new snapshot field and older reports still decode.
        const string DodgeSkill = "SKL_036", ReflectSkill = "SKL_005";
        /// <summary>Đòn trượt vì mục tiêu né (SkillId là kỹ năng né của mục tiêu).</summary>
        public bool Dodged => !Heal && !Cast && SkillId == DodgeSkill;
        /// <summary>Sát thương phản lại (Actor là rồng phản đòn).</summary>
        public bool Reflected => !Heal && !Cast && SkillId == ReflectSkill;
    }
}
