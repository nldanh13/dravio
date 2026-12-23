#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    // One island, one roster. Store only IDs in the view: a sync can replace
    // every dragon or job while this screen is open below a detail screen.
    public sealed class CampaignScreen : ViewBase
    {
        Text _player, _save, _previous, _away, _wins, _roster, _dragon, _vitals;
        UiButton _sync, _resume, _previousDragon, _nextDragon, _pve, _codex;
        UiButton _chart, _core;
        Text _chartUnlock;
        ProgressBar _progress, _health;
        RectTransform _jobs, _selected, _storage;
        readonly List<(string id, UiButton view)> _rows = new List<(string, UiButton)>();
        string _dragonId, _resumeTarget;

        public override DeepLink RebuildLink => _dragonId == null ? Link :
            DeepLink.Parse(DeepLink.Destination("campaign", _dragonId));

        static string When(long seconds, bool compact)
        {
            var t = DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime;
            return compact ? Fmt.ClockTime(t) : t.ToString("dd/MM/yyyy  HH:mm", CultureInfo.InvariantCulture);
        }

        internal static string SaveStatus(GameContext ctx, bool compact)
        {
            if (!ctx.State.Online) return Loc.Get("ui.campaign.disconnected");
            if (ctx.State.Pending.Count > 0) return Loc.Get("ui.campaign.saving");
            if (ctx.State.Syncing || ctx.SavedAt <= 0) return Loc.Get("ui.campaign.waiting");
            return Loc.Format("ui.campaign.saved", ("time", When(ctx.SavedAt, compact)));
        }

        internal static string SinceLastVisit(GameContext ctx)
        {
            int jobs = ctx.FinishedWhileAway, dragons = ctx.GrownWhileAway;
            if (jobs == 0 && dragons == 0) return null;
            if (jobs == 0) return Loc.Format("ui.campaign.older", ("n", dragons.ToString()));
            if (dragons == 0) return Loc.Format("ui.campaign.done", ("n", jobs.ToString()));
            return Loc.Format("ui.campaign.away", ("jobs", jobs.ToString()), ("dragons", dragons.ToString()));
        }

        protected override void Build()
        {
            var chrome = ScreenChrome.Build((RectTransform)transform, "campaign", Ctx.Root);
            chrome.Title.text = Loc.Get("ui.campaign.home");
            _dragonId = Link.Arg("id");
            _sync = Button(chrome.TopRight, "sync", Loc.Get("ui.campaign.sync"), () =>
            {
                if (!Ctx.CampaignBusy) Ctx.Bus.Resync();
            });
            Ui.FitWidth(_sync, 136);
            var left = Column(chrome.Body, true);
            var right = Column(chrome.Body, false);

            var island = Card(left, "Home");
            _player = Line(island, "leader", Tokens.TypeHeading, Tokens.TextPrimary, true);
            _save = Line(island, "save", Tokens.TypeBody, Tokens.SuccessText, true);
            _previous = Line(island, "last_visit", Tokens.TypeCaption, Tokens.TextSecondary);
            _away = Line(island, "while_away", Tokens.TypeBody, Tokens.Info, true);
            Line(island, "storage", Tokens.TypeCaption, Tokens.TextSecondary).text =
                Loc.Get(Ctx.CampaignRemoteRealm ? "ui.campaign.realm" :
                    Ctx.CampaignRealtime ? "ui.campaign.realtime" : "ui.campaign.local");
            _core = Button(island, "island_core", "", () =>
            {
                if (Ctx.GameState != null || !Ctx.State.Core.Enabled) return;
                // Keep the second slot free for viewing a defence.
                var root = Ctx.Root;
                root.CloseAllScreens();
                root.Open("island_core");
            });
            _chart = Button(island, "world_map", Loc.Get("ui.world.title"), () =>
            {
                if (!WorldMapPresenter.Available(Ctx.State)) return;
                // Leave room for the map and its battle replay on the two-view stack.
                var root = Ctx.Root;
                root.CloseAllScreens();
                root.Open("world_map");
            });
            _chartUnlock = Line(island, "chart_unlock", Tokens.TypeCaption, Tokens.TextSecondary);
            _chartUnlock.text = Loc.Get("ui.campaign.chart");

            var journey = Card(left, "Journey");
            _wins = Line(journey, "wins", Tokens.TypeBody, Tokens.TextPrimary, true);
            _progress = Ui.Bar(journey, "PveProgress", Tokens.BrandPrimary);
            Ui.Size(_progress, height: 10);
            _resume = Button(journey, "resume", "", Resume, ButtonKind.Primary);
            Go(journey, "battle_history", Loc.Get("ui.pve.history"));
            _jobs = Card(left, "Jobs");
            Line(_jobs, "jobs", Tokens.TypeBody, Tokens.Info, true).text = Loc.Get("ui.campaign.working");

            _selected = Card(right, "Companion");
            _roster = Line(_selected, "roster", Tokens.TypeCaption, Tokens.Info, true);
            var selector = Row(_selected);
            _previousDragon = Arrow(selector, -1);
            _dragon = Line(selector, "dragon", Tokens.TypeLabel, Tokens.TextPrimary, true);
            _dragon.alignment = TextAnchor.MiddleCenter;
            Ui.Size(_dragon, width: 1, flexW: 1);
            _nextDragon = Arrow(selector, 1);
            _vitals = Line(_selected, "vitals", Tokens.TypeBody, Tokens.TextSecondary);
            _health = Ui.Bar(_selected, "Health", Tokens.SuccessText);
            Ui.Size(_health, height: 8);
            var care = Row(_selected);
            Button(care, "growth", Loc.Get("ui.growth.title"), () => OpenDragon("dragon_growth"));
            Button(care, "skills", Loc.Get("ui.dprof.tab.skills"), () => OpenDragon("skills"));
            var equip = Row(_selected);
            Button(equip, "gear", Loc.Get("ui.dprof.tab.gear"), () => OpenDragon("gear"));
            Go(equip, "dragon_list", Loc.Get("ui.hud.main.dragons"));

            Line(right, "manage", Tokens.TypeBody, Tokens.Info, true).text = Loc.Get("ui.campaign.manage");
            var family = Row(right);
            Go(family, "breed", Loc.Get("ui.breed.title"));
            Go(family, "hatch", Loc.Get("ui.hatch.title"));
            var battle = Row(right);
            _pve = Button(battle, "pve", Loc.Get("ui.hud.main.pve"), () => Ctx.Root.Open("pve"));
            Go(battle, "quest", Loc.Get("ui.hud.side.quest"));
            var build = Row(right);
            Go(build, "build_catalog", Loc.Get("ui.campaign.build"));
            Go(build, "craft", Loc.Get("ui.craft.title"));
            var resources = Row(right);
            Go(resources, "progress", Loc.Get("ui.progress.title"));
            Button(resources, "todo", Loc.Get("ui.hud.main.todo"), () =>
            {
                // Panels are only available after returning to the island.
                Ctx.Root.Open("island");
                Ctx.Root.Open("todo");
            });
            _storage = Row(right);
            Go(_storage, "mail", Loc.Get("ui.hud.side.mail"));
            Go(_storage, "bag", Loc.Get("ui.bag.title"));
            var other = Row(right);
            _codex = Button(other, "codex", Loc.Get("ui.hud.side.codex"), () => Ctx.Root.Open("codex"));
            Go(other, "settings", Loc.Get("ui.hud.side.settings"));
            Go(chrome.PrimaryHost, "island", Loc.Get("ui.campaign.to_island"));
        }

        static RectTransform Column(RectTransform body, bool left)
        {
            var area = Ui.Node(left ? "Island" : "Actions", body);
            area.anchorMin = new Vector2(left ? 0 : .46f, 0);
            area.anchorMax = new Vector2(left ? .46f : 1, 1);
            area.offsetMin = new Vector2(left ? 0 : Tokens.Space2, 0);
            area.offsetMax = new Vector2(left ? -Tokens.Space2 : 0, 0);
            return Ui.ScrollV(area, Tokens.Space3, out _);
        }

        static RectTransform Card(RectTransform parent, string name)
        {
            var bg = Ui.Image(parent, name, Tokens.BgRaised, Tokens.RadiusL);
            Ui.Column(bg.rectTransform, Tokens.Space2).padding = new RectOffset(14, 14, 12, 12);
            return bg.rectTransform;
        }

        static RectTransform Row(RectTransform parent)
        {
            var row = Ui.Node("Row", parent);
            Ui.Row(row, Tokens.TouchGap).childForceExpandHeight = true;
            return row;
        }

        static Text Line(RectTransform parent, string id, int size, Color color, bool bold = false)
        {
            var label = Ui.Text(parent, id, "", size, color, TextAnchor.MiddleLeft, true,
                bold ? FontStyle.Bold : FontStyle.Normal);
            UxId.Tag(label.gameObject, "campaign." + id);
            return label;
        }

        UiButton Button(RectTransform host, string id, string label, Action action, ButtonKind kind = ButtonKind.Secondary)
        {
            var button = Ui.Button(host, kind, label, "campaign." + id);
            Ui.Size(button, height: kind == ButtonKind.Primary ? Tokens.TouchPrimary : Tokens.TouchMin, flexW: 1);
            button.Clicked += () =>
            {
                if (this != null && isActiveAndEnabled && button != null && button.Interactable &&
                    SharedIslandHud.AllowsNavigation(button) && Ctx.Campaign && Ctx.State.Account.TutorialDone)
                    action();
            };
            return button;
        }

        void Go(RectTransform parent, string target, string label) =>
            Button(parent, target, label, () => Ctx.Root.Open(target));

        UiButton Arrow(RectTransform row, int step)
        {
            var b = Button(row, step < 0 ? "prev" : "next", step < 0 ? "‹" : "›", () =>
            {
                var dragons = Ctx.State.Dragons;
                if (dragons.Count == 0) return;
                int i = dragons.FindIndex(d => d.Id == _dragonId);
                _dragonId = dragons[(Math.Max(0, i) + step + dragons.Count) % dragons.Count].Id;
                Refresh();
            }, ButtonKind.Icon);
            Ui.Size(b, Tokens.TouchMin, Tokens.TouchMin, 0);
            return b;
        }

        void OpenDragon(string screen)
        {
            if (Ctx.State.Dragon(_dragonId) == null) { Refresh(); return; }
            Ctx.Root.Open(DeepLink.Destination(screen, _dragonId));
        }

        void OnEnable() { if (_save != null) Refresh(); }

        public override void Refresh()
        {
            if (!isActiveAndEnabled) return;
            var s = Ctx.State;
            var a = s.Account;
            bool core = Ctx.Campaign && Ctx.GameState == null && a.TutorialDone && s.Core.Enabled;
            _core.gameObject.SetActive(core);
            if (core)
            {
                var phase = s.Core.Phase(s, Ctx.Now);
                long remaining = IslandCorePresenter.Remaining(s.Core, phase, Ctx.Now);
                _core.SetLabel(IslandCorePresenter.Title(Loc.Current) + " · " +
                    IslandCorePresenter.PhaseText(phase, Loc.Current) +
                    (remaining > 0 ? "  " + Fmt.Countdown(remaining, Loc.Current) : ""));
            }
            bool chart = WorldMapPresenter.Available(s);
            _chart.gameObject.SetActive(chart);
            _chartUnlock.gameObject.SetActive(s.World.Enabled && !chart);
            _player.text = Loc.Format("ui.campaign.greeting", ("name", a.LeaderName), ("hq", a.HqLevel.ToString()));
            _save.text = SaveStatus(Ctx, false);
            _save.color = !s.Online ? Tokens.Warning : s.Pending.Count > 0 || s.Syncing ? Tokens.Info : Tokens.SuccessText;
            _previous.gameObject.SetActive(Ctx.LastVisitAt > 0);
            if (Ctx.LastVisitAt > 0) _previous.text = Loc.Format("ui.campaign.previous", ("time", When(Ctx.LastVisitAt, false)));
            string away = SinceLastVisit(Ctx);
            _away.gameObject.SetActive(away != null);
            if (away != null) _away.text = away;
            _sync.SetLabel(Loc.Get(s.Online ? "ui.campaign.sync" : "ui.campaign.retry"));
            _sync.SetEnabled(!Ctx.CampaignBusy, Loc.Get("ui.campaign.waiting"));
            int total = Ctx.Rules.Pve.Stages.Count;
            _wins.text = Loc.Format("ui.campaign.pve", ("n", s.Pve.FirstWins.Count.ToString()), ("total", total.ToString()));
            _progress.Set((float)s.Pve.FirstWins.Count / Math.Max(1, total));
            _pve.SetLabel(StageLabel());
            _storage.gameObject.SetActive(a.HqLevel >= Ctx.Rules.MailBagVisibleFromHq);
            _codex.gameObject.SetActive(a.HqLevel >= Ctx.Rules.CodexVisibleFromHq);
            RefreshCompanion();
            RefreshJobs();
            var resume = Next();
            _resumeTarget = resume.target;
            _resume.SetLabel(Loc.Get("ui.campaign.resume") + " · " + resume.label);
        }

        void RefreshCompanion()
        {
            var dragons = Ctx.State.Dragons;
            _selected.gameObject.SetActive(dragons.Count > 0);
            if (dragons.Count == 0) { _dragonId = null; return; }
            int i = dragons.FindIndex(d => d.Id == _dragonId);
            if (i < 0)
            {
                i = 0;
                for (int n = 1; n < dragons.Count; n++)
                    if (dragons[n].BornAt > dragons[i].BornAt) i = n;
            }
            var d = dragons[i];
            _dragonId = d.Id;
            _previousDragon.gameObject.SetActive(dragons.Count > 1);
            _nextDragon.gameObject.SetActive(dragons.Count > 1);
            _roster.text = Loc.Format("ui.campaign.active", ("n", (i + 1).ToString()), ("total", dragons.Count.ToString()));
            _dragon.text = Loc.Format("ui.campaign.dragon", ("name", DragonPresenter.DisplayName(d, Loc.Current)),
                ("age", Loc.Get(DragonPresenter.AgeKey(d.Age))), ("lv", d.Level.ToString()));
            _vitals.text = Loc.Format("ui.work.vitals", ("satiety", d.Satiety.ToString()), ("energy", d.Energy.ToString()))
                + "  ·  " + Loc.Get("ui.bio.health") + " " + d.Health;
            _health.Set(Mathf.Clamp01(d.Health / 100f));
        }

        string StageLabel() => Loc.Format("ui.campaign.battle",
            ("n", PvePresenter.NextStage(Ctx.State, Ctx.Rules.Pve).Number.ToString()));

        (string label, string target) Next()
        {
            var state = Ctx.State;
            if (state.Jobs.Exists(j => j.Kind == JobKind.Incubate && j.EndAt <= Ctx.Now))
                return (Loc.Get("ui.hatch.claim"), "hatch");
            if (state.FreeNests > 0 && state.StoredEggs > 0)
                return (Loc.Format("ui.campaign.egg", ("n", state.StoredEggs.ToString())), "hatch");
            if (state.Pve.FirstWins.Count == 0 && state.Dragons.Exists(d => PvePresenter.Ineligible(d, Ctx.Now) == null))
                return (StageLabel(), "pve");
            var young = state.Dragons.Find(d => d.Age == AgeStage.Baby);
            if (young != null) return (Loc.Get("ui.growth.title") + " · " + DragonPresenter.DisplayName(young, Loc.Current),
                DeepLink.Destination("dragon_growth", young.Id));
            var resting = state.Dragons.Find(d => d.Health < PveCatalog.MinHealth && d.Satiety < 50);
            if (resting != null) return (Loc.Get("ui.btn.feed") + " · " + DragonPresenter.DisplayName(resting, Loc.Current),
                DeepLink.Destination("dragon_growth", resting.Id));
            int rewards = QuestPresenter.ClaimableCount(state, Ctx.Rules.Quests);
            if (rewards > 0) return (Loc.Format("ui.campaign.quests", ("n", rewards.ToString())), "quest");
            return (StageLabel(), "pve");
        }

        void Resume()
        {
            if (Next().target != _resumeTarget) { Refresh(); return; }
            Ctx.Root.Open(_resumeTarget);
        }

        void RefreshJobs()
        {
            var jobs = Ctx.State.Jobs;
            _jobs.gameObject.SetActive(jobs.Count > 0);
            int same = 0;
            while (same < jobs.Count && same < _rows.Count && _rows[same].id == jobs[same].Id) same++;
            for (int i = _rows.Count - 1; i >= same; i--)
            {
                _rows[i].view.gameObject.SetActive(false);
                Destroy(_rows[i].view.gameObject);
                _rows.RemoveAt(i);
            }
            for (int i = 0; i < jobs.Count; i++)
            {
                var job = jobs[i];
                if (i == _rows.Count)
                {
                    string id = job.Id;
                    var button = Button(_jobs, "job." + i, "", () =>
                    {
                        if (Ctx.State.Jobs.Exists(j => j.Id == id)) Ctx.Root.Open(DeepLink.IslandFocus("job", id));
                    });
                    _rows.Add((id, button));
                }
                string title = job.Kind == JobKind.Incubate ? Loc.Get("ui.hatch.title") :
                    job.Kind == JobKind.Breed ? Loc.Get("ui.breed.title") : job.BuildingName.Get(Loc.Current);
                string time = job.EndAt <= Ctx.Now ? Loc.Get("ui.campaign.finished") : Fmt.Countdown(job.EndAt - Ctx.Now, Loc.Current);
                _rows[i].view.SetLabel(title + " · " + time);
            }
        }
    }
}
#endif
