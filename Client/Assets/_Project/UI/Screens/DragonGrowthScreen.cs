#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.Collections.Generic;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    // The view never awards XP or changes age. A campaign uses server deadlines.
    public sealed class DragonGrowthScreen : ViewBase
    {
        ScreenChrome _chrome;
        RectTransform _portrait;
        IslandPairStage _stage;
        IslandBattleAudio _audio;
        string _id;
        Text _wallet, _title, _level, _timer, _benefit, _hint, _vitals, _loadout;
        UiButton _feed, _next, _battle, _choose;
        ProgressBar _ageBar, _xpBar;
        AgeStage? _age;
        long _deadline, _cost;
        string _parentId;
        float _lastSkip = -1;
        float _since, _lastCall = -10f;
        DragonState Active => Ctx.State.Dragon(_id);
        float Elapsed => Time.unscaledTime - _since;

        protected override void Build()
        {
            _id = Link.Arg("id");
            _chrome = ScreenChrome.Build((RectTransform)transform, "dragon_growth", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.growth.title");
            _wallet = Line(_chrome.TopRight, "food", Tokens.TypeCaption);
            Ui.Size(_wallet, 166, 44);
            var left = Ui.Node("Meadow", _chrome.Body);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(.54f, 1);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-Tokens.Space2, 0);
            var foot = Ui.Node("Gestures", left);
            foot.anchorMin = Vector2.zero;
            foot.anchorMax = new Vector2(1, 0);
            foot.offsetMin = Vector2.zero;
            float h = Mathf.Max(Tokens.TouchMin, DisplaySettings.Sp(Tokens.TypeLabel) * 2 + Tokens.Space3);
            foot.offsetMax = new Vector2(0, h);
            Ui.Row(foot, Tokens.Space2).childForceExpandHeight = true;
            Action(foot, "ui.growth.pet", "pet", () => Greet(false));
            Action(foot, "ui.growth.practice", "practice", () => Greet(true));
            _portrait = Ui.Stretch(Ui.Node("Portrait", left), bottom: h + Tokens.Space2);
            UxId.Tag(_portrait.gameObject, "growth.stage");
            var right = Ui.Node("Care", _chrome.Body);
            right.anchorMin = new Vector2(.54f, 0);
            right.anchorMax = Vector2.one;
            right.offsetMin = new Vector2(Tokens.Space2, 0);
            right.offsetMax = Vector2.zero;
            var body = Ui.ScrollV(right, Tokens.Space2, out _);
            _title = Line(body, "identity", Tokens.TypeHeading, true);
            _level = Line(body, "level", Tokens.TypeLabel);
            _xpBar = Ui.Bar(body, "XP", Tokens.BrandPrimary);
            Ui.Size(_xpBar, height: 8, flexW: 1);
            _timer = Line(body, "timer", Tokens.TypeLabel, true);
            _ageBar = Ui.Bar(body, "Age", Tokens.SuccessText);
            Ui.Size(_ageBar, height: 10, flexW: 1);
            _benefit = Line(body, "benefit", Tokens.TypeCaption);
            _next = Action(body, "ui.growth.title", "next", Skip, true);
            _vitals = Line(body, "vitals", Tokens.TypeBody);
            _feed = Action(body, "ui.btn.feed", "feed", Feed);
            _hint = Line(body, "hint", Tokens.TypeBody);
            _loadout = Line(body, "equipped", Tokens.TypeCaption);
            Action(body, "ui.growth.training", "skills", () =>
                Ctx.Root.Open(DeepLink.Destination("skills", _id) + "&from=growth"));
            if (Ctx.Campaign)
                Action(body, "ui.dprof.tab.gear", "gear", () => Ctx.Root.Open(DeepLink.Destination("gear", _id)));
            _choose = Action(body, "ui.growth.choose", "solo", () => Battle(false));
            Action(body, "ui.dpanel.profile", "profile", () =>
                Ctx.Root.Open(DeepLink.Destination("dragon_profile", _id)));
            _battle = Action(_chrome.PrimaryHost, "ui.growth.battle", "pve", () => Battle(true), true);
            Ui.FitWidth(_battle, 160);
        }

        static Text Line(Transform host, string id, int size, bool strong = false)
        {
            var line = Ui.Text(host, id, "", size, strong ? Tokens.TextPrimary : Tokens.TextSecondary,
                TextAnchor.MiddleLeft, true, strong ? FontStyle.Bold : FontStyle.Normal);
            Ui.Size(line, height: size, flexW: 1);
            UxId.Tag(line.gameObject, "growth." + id);
            return line;
        }

        UiButton Action(Transform host, string key, string id, System.Action tapped, bool primary = false)
        {
            var b = Ui.Button(host, primary ? ButtonKind.Primary : ButtonKind.Secondary, Loc.Get(key), "growth." + id);
            Ui.Size(b, height: primary ? Tokens.TouchPrimary : Tokens.TouchMin, flexW: 1);
            b.Clicked += () =>
            {
                if (this != null && isActiveAndEnabled && b != null && b.gameObject.activeInHierarchy &&
                    b.Interactable && Active != null) tapped();
            };
            return b;
        }

        void Skip()
        {
            if (Time.unscaledTime - _lastSkip < .45f) return;
            var d = Active;
            if (_deadline == 0 || d.Age != _age || Ctx.DemoGrowthDeadline(_id) != _deadline)
            { Changed(); return; }
            _lastSkip = Time.unscaledTime;
            Ctx.SkipDemoGrowth(_id, _deadline);
        }

        void Feed()
        {
            var d = Active;
            var feed = DragonPresenter.Profile(Ctx.State, d, Ctx.Now, Loc.Current, Ctx.Rules).Feed;
            if (feed == null || !feed.Enabled || feed.Pending || _age != d.Age ||
                _cost != DragonPresenter.FoodToFull(d, Ctx.Rules))
            { Changed(); return; }
            ActionBinder.Run(Ctx, feed, count =>
            {
                if (this != null && isActiveAndEnabled && count > 0 && Active != null) Greet(false);
            });
        }

        void Changed()
        {
            Ctx.Root.Toast(Loc.Get("ui.growth.stale"), ToastKind.Info);
            Refresh();
        }

        void Battle(bool includeParent)
        {
            if (PvePresenter.Ineligible(Active, Ctx.Now) != null) { Changed(); return; }
            string stage = Ctx.Campaign ? PvePresenter.NextStage(Ctx.State, Ctx.Rules.Pve).Id : "PVE_001";
            if (includeParent && _parentId != null)
            {
                if (PveSquadDraft.AvailableParent(Ctx.State, Active, Ctx.Now)?.Id != _parentId)
                { Changed(); return; }
                Ctx.Root.Open(PveSquadDraft.FamilyLink(stage, _id, _parentId));
                return;
            }
            Ctx.Root.Open(new DeepLink("pve_prep", new Dictionary<string, string>
                { { "stage", stage }, { "dragon", _id } }));
        }

        void Greet(bool flight)
        {
            if (_stage == null || Time.unscaledTime - _lastCall < 1.35f) return;
            _lastCall = Time.unscaledTime;
            _stage.Greet(Elapsed, flight);
            _audio.Chirp(Ctx.Rules.Species.Get(Active.SpeciesId)?.Size);
            if (DisplaySettings.ReducedMotion)
                Ctx.Root.Toast(Loc.Get(flight ? "ui.growth.wings" : "ui.growth.companion"), ToastKind.Info);
        }

        public override void Refresh()
        {
            if (!isActiveAndEnabled) return;
            var d = Active;
            if (d == null) { Release(); return; }
            var lang = Loc.Current;
            string name = DragonPresenter.DisplayName(d, lang);
            string age = Loc.Get(DragonPresenter.AgeKey(d.Age));
            bool grew = _age.HasValue && _age != d.Age;
            if (_stage == null || grew)
            {
                Release();
                _since = Time.unscaledTime;
                _lastCall = _since - 2;
                _age = d.Age;
                _stage = new IslandPairStage(_portrait, d.SpeciesId, null, d.ElementPrimary,
                    ageA: d.Age == AgeStage.Baby ? "baby" : d.Age == AgeStage.Juvenile ? "juvenile" : "adult",
                    genesA: d.KnownGenes);
                _audio = new IslandBattleAudio(transform);
                if (grew)
                {
                    Ctx.Root.Toast(Loc.Format("ui.growth.ready", ("name", name), ("age", age)), ToastKind.Success);
                    _stage.Greet(0, true);
                    _audio.Chirp(Ctx.Rules.Species.Get(d.SpeciesId)?.Size);
                }
            }
            _title.text = name + "  ·  " + age;
            _wallet.text = Loc.Format("ui.growth.food", ("n", Fmt.Number(Ctx.State.Balance("food"), NumberStyle.Hud, lang)));
            _level.text = Loc.Format("ui.growth.xp", ("level", Loc.Format("ui.hud.level", ("n", d.Level.ToString()))),
                ("xp", d.NextXp > 0 ? d.Exp + "/" + d.NextXp : Loc.Get("ui.dprof.level_max")));
            _xpBar.Set(d.NextXp > 0 ? Mathf.Clamp01((float)d.Exp / d.NextXp.Value) : 1);
            _vitals.text = Loc.Format("ui.work.vitals", ("satiety", d.Satiety.ToString()), ("energy", d.Energy.ToString()))
                + "  ·  " + Loc.Get("ui.bio.health") + " " + d.Health;
            long end = DemoGrowth.NextAt(d);
            bool schedule = end > 0;
            _timer.gameObject.SetActive(schedule);
            _ageBar.gameObject.SetActive(schedule);
            _benefit.gameObject.SetActive(schedule);
            _deadline = Ctx.DemoGrowthDeadline(_id);
            _next.gameObject.SetActive(schedule && Ctx.BreedingDemo);
            if (schedule)
            {
                var target = Loc.Get(d.Age == AgeStage.Baby ? "age.juvenile" : "age.adult");
                _timer.text = Loc.Format("ui.growth.until", ("age", target),
                    ("t", Fmt.Countdown(Math.Max(0, end - Ctx.Now), lang)));
                _ageBar.Set(Mathf.Clamp01((float)DemoGrowth.Elapsed(d) / Math.Max(1, DemoGrowth.Duration(d))));
                _benefit.text = Loc.Get(DemoGrowth.WellFed(d) ? "ui.growth.well_fed" : "ui.growth.normal");
                _next.SetLabel(Loc.Format("ui.growth.next", ("age", target)));
                _next.SetEnabled(_deadline > 0, Loc.Get(Ctx.State.Online ? "ui.growth.pause" : "ui.banner.offline"));
            }
            _hint.text = Loc.Get(d.Age == AgeStage.Baby ? "ui.growth.early" :
                d.Age == AgeStage.Juvenile ? "ui.growth.young" : "ui.growth.mature");
            string blocked = PvePresenter.Ineligible(d, Ctx.Now);
            var parent = PveSquadDraft.AvailableParent(Ctx.State, d, Ctx.Now);
            _parentId = parent?.Id;
            _choose.gameObject.SetActive(parent != null);
            _battle.SetLabel(parent == null ? Loc.Get("ui.growth.battle") :
                Loc.Format("ui.growth.with_parent", ("name", DragonPresenter.DisplayName(parent, lang))));
            Ui.FitWidth(_battle, 160);
            _battle.SetEnabled(blocked == null, blocked == null ? null : Loc.Get(blocked));
            _cost = DragonPresenter.FoodToFull(d, Ctx.Rules);
            var feed = DragonPresenter.Profile(Ctx.State, d, Ctx.Now, lang, Ctx.Rules).Feed;
            feed.UxId = "growth.feed";
            ActionBinder.Apply(_feed, feed);
            var skills = new List<string>();
            foreach (var skill in d.Skills)
                if (skill.Slot > 0 && Ctx.Rules.Skills.Get(skill.Id) is SkillDef def)
                    skills.Add(def.Name.Get(lang) + " · " + Loc.Format("ui.hud.level", ("n", skill.Level.ToString())));
            _loadout.text = skills.Count > 0 ? string.Join("\n", skills) : Loc.Get("ui.prep.no_skills");
        }

        void OnEnable() { if (Ctx != null && _portrait != null) Refresh(); }
        void Update() { _stage?.Render(Elapsed); }
        void OnDisable() => Release();

        void Release()
        {
            _audio?.Dispose();
            _audio = null;
            _stage?.Dispose();
            _stage = null;
        }
    }
}
#endif
