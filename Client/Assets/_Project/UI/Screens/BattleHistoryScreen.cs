#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    // History reads committed results only. A replay does not occupy LastBattle,
    // and "reuse" always goes through the regular editable preparation screen.
    public sealed class BattleHistoryScreen : ViewBase
    {
        readonly Dictionary<long, UiButton> _rows = new Dictionary<long, UiButton>();
        RectTransform _list, _detail;
        ScrollRect _listScroll, _detailScroll;
        UiButton _play, _prepare;
        Text _score;
        long _selected, _latest = -1;

        public override DeepLink RebuildLink => _selected > 0
            ? DeepLink.Parse("battle_history?record=" + Key(_selected)) : Link;

        static string Key(long sequence) => sequence.ToString(CultureInfo.InvariantCulture);

        protected override void Build()
        {
            var chrome = ScreenChrome.Build((RectTransform)transform, "battle_history", Ctx.Root);
            chrome.Title.text = Loc.Get("ui.pve.history");
            long.TryParse(Link.Arg("record"), NumberStyles.None, CultureInfo.InvariantCulture, out _selected);
            _score = Line(chrome.TopRight, "score", "", Tokens.TextPrimary, Tokens.TypeBody);
            _list = Column(chrome.Body, true, out _listScroll);
            _detail = Column(chrome.Body, false, out _detailScroll);
            _prepare = ActionButton(chrome.PrimaryHost, "prepare", "ui.history.prepare", false);
            _play = ActionButton(chrome.PrimaryHost, "play", "ui.history.play", true);
        }

        static RectTransform Column(RectTransform parent, bool left, out ScrollRect scroll)
        {
            var box = Ui.Node(left ? "Battles" : "Report", parent);
            box.anchorMin = new Vector2(left ? 0 : .36f, 0);
            box.anchorMax = new Vector2(left ? .36f : 1, 1);
            box.offsetMin = new Vector2(left ? 0 : Tokens.Space2, 0);
            box.offsetMax = new Vector2(left ? -Tokens.Space2 : 0, 0);
            return Ui.ScrollV(box, Tokens.Space2, out scroll);
        }

        static RectTransform Card(RectTransform parent, string name)
        {
            var card = Ui.Image(parent, name, Tokens.BgRaised, Tokens.RadiusM);
            Ui.Column(card.rectTransform, Tokens.Space2).padding = new RectOffset(14, 14, 12, 12);
            return card.rectTransform;
        }

        static Text Line(RectTransform parent, string id, string value, Color color, int size, bool bold = false)
        {
            var text = Ui.Text(parent, id, value, size, color, TextAnchor.MiddleLeft, true,
                bold ? FontStyle.Bold : FontStyle.Normal);
            UxId.Tag(text.gameObject, "history." + id);
            return text;
        }

        UiButton ActionButton(RectTransform host, string id, string label, bool replay)
        {
            var button = Ui.Button(host, replay ? ButtonKind.Primary : ButtonKind.Secondary, Loc.Get(label), "history." + id);
            Ui.FitWidth(button, 140);
            button.Clicked += () =>
            {
                if (!button.Interactable || !SharedIslandHud.AllowsNavigation(button)) return;
                var record = Ctx.State.Pve.History.Find(r => r.Sequence == _selected);
                if (record == null) { Refresh(); return; }
                var stage = Ctx.Rules.Pve.Get(record.Outcome.StageId);
                if (stage == null) return;
                string target = replay ? "battle_replay?" : "pve_prep?stage=" + stage.Id + "&";
                Ctx.Root.Open(target + "record=" + Key(record.Sequence));
            };
            return button;
        }

        void OnEnable() { if (_list != null) Refresh(); }

        public override void Refresh()
        {
            if (!isActiveAndEnabled) return;
            var history = Ctx.State.Pve.History;
            long latest = history.Count > 0 ? history[0].Sequence : 0;
            if (_latest == latest) return;
            _latest = latest;
            _rows.Clear();
            Pve.Clear(_list);
            Line(_list, "limit", Loc.Format("ui.history.limit", ("n", BattleRecord.Limit.ToString())),
                Tokens.TextSecondary, Tokens.TypeCaption);
            _score.gameObject.SetActive(history.Count != 0);
            if (history.Count == 0)
            {
                _selected = 0;
                Pve.Clear(_detail);
                Line(_detail, "empty", Loc.Get("ui.history.empty"), Tokens.TextPrimary, Tokens.TypeBody);
                _play.gameObject.SetActive(false);
                _prepare.gameObject.SetActive(false);
                var map = Ui.Button(_detail, ButtonKind.Primary, Loc.Get("ui.pve.title"), "history.map");
                map.Clicked += () => Ctx.Root.Open("pve");
                return;
            }

            int wins = 0;
            foreach (var record in history)
            {
                var outcome = record.Outcome;
                if (outcome.Win) wins++;
                string stage = StageName(outcome);
                string stamp = DateTimeOffset.FromUnixTimeSeconds(record.PlayedAt).LocalDateTime
                    .ToString("dd/MM  HH:mm:ss", CultureInfo.InvariantCulture);
                string result = Loc.Get(outcome.Win ? "ui.result.win" : "ui.result.lose");
                long sequence = record.Sequence;
                var row = Ui.Button(_list, ButtonKind.Flat, stage + "  ·  " + result + "\n" + stamp, "history.record." + Key(sequence));
                Ui.Size(row, height: Tokens.TouchPrimary);
                row.Clicked += () =>
                {
                    if (SharedIslandHud.AllowsNavigation(row) && _selected != sequence) Select(sequence);
                };
                _rows.Add(sequence, row);
            }
            _score.text = Loc.Format("ui.history.score", ("wins", wins.ToString()), ("losses", (history.Count - wins).ToString()));
            Select(_rows.ContainsKey(_selected) ? _selected : latest);
            // Returning from the arena may recreate this view under the two-screen limit.
            int index = history.FindIndex(r => r.Sequence == _selected);
            _listScroll.verticalNormalizedPosition = 1f - index / (float)Math.Max(1, history.Count - 1);
        }

        string StageName(BattleOutcome outcome)
        {
            var stage = Ctx.Rules.Pve.Get(outcome.StageId);
            return stage == null ? outcome.StageId : Loc.Get("ui.local_pve.stage") + " " + stage.Number;
        }

        void Select(long sequence)
        {
            var history = Ctx.State.Pve.History;
            var record = history.Find(b => b.Sequence == sequence);
            if (record == null) return;
            _selected = sequence;
            foreach (var row in _rows) row.Value.SetSelected(row.Key == sequence);
            Pve.Clear(_detail);
            _detailScroll.StopMovement();
            _detail.anchoredPosition = Vector2.zero;
            var b = record.Outcome;
            var stage = Ctx.Rules.Pve.Get(b.StageId);
            bool watch = b.Log.Count > 0 && DemoReplay.Playback(b, Ctx.Rules) != null;
            _play.gameObject.SetActive(watch);
            _prepare.gameObject.SetActive(stage != null);
            if (stage != null)
            {
                string locked = PvePresenter.LockReason(Ctx.State, stage, Loc.Current);
                _prepare.SetEnabled(locked == null, locked);
            }
            var top = Card(_detail, "Summary");
            string status = Loc.Get(b.FirstWin ? "ui.history.first" : b.Win ? "ui.result.win" :
                b.Timeout ? "ui.history.timeout" : "ui.result.lose");
            Line(top, "title", StageName(b) + "  ·  " + status + "  ·  " +
                ReplayPresenter.Clock(b.Seconds * ReplayPresenter.TicksPerSecond),
                b.Win ? Tokens.SuccessText : Tokens.Warning, Tokens.TypeHeading, true);
            Line(top, "tactics", Loc.Format("ui.prep.tactics", ("t", Loc.Get("ui.prep.tactic." + record.Tactics))),
                Tokens.TextPrimary, Tokens.TypeBody);
            if (b.Win)
            {
                var prior = history.Find(r => r.Sequence < sequence && r.Outcome.Win && r.Outcome.StageId == b.StageId);
                if (prior != null && prior.Outcome.Seconds != b.Seconds)
                {
                    int diff = prior.Outcome.Seconds - b.Seconds;
                    Line(top, "time_delta", Loc.Format(diff > 0 ? "ui.history.faster" : "ui.history.slower",
                        ("t", Fmt.Duration(Math.Abs(diff), Loc.Current))), Tokens.Info, Tokens.TypeBody);
                }
            }
            string rewards = b.Rewards == null || b.Rewards.Length == 0
                ? Loc.Get(b.Win ? "ui.history.capped" : "ui.result.no_reward")
                : Loc.Format("ui.history.earned", ("rewards", QuestPresenter.RewardSummary(b.Rewards, Loc.Current, Ctx.Rules.Quests)));
            Line(top, "earned", rewards, Tokens.TextSecondary, Tokens.TypeBody);

            ReplayFrameVM frame = null;
            if (!watch)
                Line(top, "summary", Loc.Get("ui.history.summary"), Tokens.Warning, Tokens.TypeBody);
            else
            {
                int end = ReplayPresenter.EndTick(b);
                frame = ReplayPresenter.Frame(Ctx.State, b, end, end, Loc.Current, Ctx.Rules);
                if (!b.Win)
                {
                    Line(top, "foes", Loc.Format("ui.history.foes", ("n", Percent(frame.EnemyHp01))), Tokens.Warning, Tokens.TypeBody);
                    Health(top, frame.EnemyHp01, Tokens.Warning);
                }
            }
            Line(_detail, "roster", Loc.Get("ui.history.roster"), Tokens.Info, Tokens.TypeBody, true);
            foreach (string id in b.Team)
                Member(b, id, frame?.Cards.Find(c => c.DragonId == id));
        }

        static string Percent(float remaining)
        {
            if (remaining <= 0) return "0";
            if (remaining >= 1) return "100";
            return Mathf.Clamp(Mathf.RoundToInt(remaining * 100), 1, 99).ToString();
        }

        static void Health(RectTransform parent, float remaining, Color tint)
        {
            var bar = Ui.Bar(parent, "HP", tint);
            Ui.Size(bar, height: 8);
            bar.Set(Mathf.Clamp01(remaining));
        }

        void Member(BattleOutcome battle, string id, ReplayCardVM card)
        {
            var snapshot = battle.Portraits.Get(id);
            string slot = (snapshot.Slot + 1).ToString();
            var box = Card(_detail, "Dragon" + slot);
            var row = Ui.Node("Identity", box);
            Ui.Row(row, Tokens.Space3, TextAnchor.MiddleLeft);
            var art = Ui.Image(row, "Portrait", Color.clear);
            Ui.Size(art, 56, 56);
            art.type = Image.Type.Simple;
            art.preserveAspect = true;
            Ctx.Portraits?.Request(new PortraitRecipe
            {
                SpeciesId = snapshot.SpeciesId, Element = snapshot.Element, SizePx = 160,
            }, art);
            var labels = Ui.Node("Labels", row);
            Ui.Column(labels, Tokens.Space1);
            Ui.Size(labels, width: 1, flexW: 1);
            string name = Loc.Format("ui.history.slot", ("n", slot), ("name", snapshot.Name.Get(Loc.Current)));
            Line(labels, "slot." + slot, name, Tokens.TextPrimary, Tokens.TypeLabel, true);
            string age = Loc.Get(DragonPresenter.AgeKey(snapshot.Age));
            if (battle.Progress.TryGetValue(id, out var progress))
            {
                string level = Loc.Format("ui.hud.level", ("n", progress.before.ToString()));
                if (progress.after != progress.before) level += " → " + progress.after;
                age += "  ·  " + level + "  ·  +" + progress.xp + " XP";
            }
            Line(labels, "level." + slot, age, Tokens.TextSecondary, Tokens.TypeCaption);
            if (card == null) return;
            Color color = card.Defeated ? Tokens.Warning : Tokens.SuccessText;
            Line(box, "hp." + slot, card.Defeated ? Loc.Get("ui.replay.defeated") :
                Loc.Format("ui.history.hp", ("n", Percent(card.Hp01))), color, Tokens.TypeCaption);
            Health(box, card.Hp01, color);
        }
    }
}
#endif
