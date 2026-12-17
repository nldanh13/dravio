#if UNITY_EDITOR
using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.App
{
    // The 015 read can guide the player to an egg. It has no parent IDs,
    // breeding offer or cooldown, so a comparison never becomes a command.
    internal sealed class IslandPairCanvas : IDisposable
    {
        readonly GameContext _ctx;
        readonly Func<bool> _ownsScreen;
        readonly Action<string> _care;
        readonly IslandPairPlan _plan = new IslandPairPlan();
        readonly RectTransform _root, _portrait, _actions, _footer;
        readonly CanvasScaler _scaler;
        IslandPairStage _stage;
        SliceSnapshot _read;
        string _art;
        double _since;
        bool _sources, _noMatch;
        int _version;
        public bool Active { get; private set; }
        public Action<string> OpenHatchery, OpenBattle, OpenQuest;

        public IslandPairCanvas(GameContext context, Transform parent, Func<bool> ownsScreen, Action<string> care)
        {
            _ctx = context;
            _ownsScreen = ownsScreen;
            _care = care;
            _root = Ui.Node("IslandPairs", parent);
            UxId.Tag(_root.gameObject, "auth.pair");
            var canvas = _root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            _scaler = _root.gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.matchWidthOrHeight = 1;
            _root.gameObject.AddComponent<GraphicRaycaster>();
            Ui.Stretch(Ui.Image(_root, "Backdrop", Tokens.BgPanelOpaque, raycast: true).rectTransform);
            var safe = Ui.Stretch(Ui.Node("Safe", _root));
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var left = Ui.Node("Garden", safe);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(.50f, 1);
            left.offsetMin = new Vector2(Tokens.Space3, Tokens.Space3);
            left.offsetMax = new Vector2(-Tokens.Space1, -Tokens.Space3);
            float nav = Mathf.Max(Tokens.TouchMin, DisplaySettings.Sp(Tokens.TypeLabel) * 2 + Tokens.Space3);
            _footer = Ui.Node("Navigation", left);
            _footer.anchorMin = Vector2.zero;
            _footer.anchorMax = new Vector2(1, 0);
            _footer.offsetMin = Vector2.zero;
            _footer.offsetMax = new Vector2(0, nav);
            Ui.Row(_footer, Tokens.Space2).childForceExpandHeight = true;
            _portrait = Ui.Stretch(Ui.Node("Pair", left), bottom: nav + Tokens.Space2);
            var panel = Ui.Panel(safe, "Planner").rectTransform;
            panel.anchorMin = new Vector2(.50f, 0);
            panel.anchorMax = Vector2.one;
            panel.offsetMin = new Vector2(Tokens.Space1, Tokens.Space3);
            panel.offsetMax = new Vector2(-Tokens.Space3, -Tokens.Space3);
            _actions = Ui.Stretch(Ui.Node("Actions", panel), Tokens.Space3, Tokens.Space3, Tokens.Space3, Tokens.Space3);
            _root.gameObject.SetActive(false);
        }

        bool Ready(SliceSnapshot read) => _ownsScreen() && _ctx.Bus.LocalP1Available &&
            !_ctx.Bus.BattlePending && !_ctx.Bus.LocalBusy && _ctx.GameState.CanWrite &&
            read?.ServerReady == true && read.ConfigVersion == 1 && read.CompletedSteps?.Length == 11 && read.HqLevel > 0;

        bool SameSession(SliceSnapshot read) => read != null && _read != null &&
            read.Uid == _read.Uid && read.Epoch == _read.Epoch && read.ConfigVersion == _read.ConfigVersion;
        bool Current(SliceSnapshot read) => SameSession(read) && read.Revision == _read.Revision &&
            read.AsOfMilliseconds == _read.AsOfMilliseconds;

        public bool Open(string id)
        {
            var read = _ctx.GameState.Snapshot;
            if (Active || !Ready(read)) return false;
            _plan.Reconcile(read);
            if (id != null && !_plan.Pick(id)) return false;
            _read = read;
            _sources = _plan.Dragons.Count == 0;
            _noMatch = false;
            _scaler.referenceResolution = Tokens.CanvasDp;
            Active = true;
            _root.gameObject.SetActive(true);
            Rebuild();
            return true;
        }

        public void Update()
        {
            if (!Active) return;
            var read = _ctx.GameState.Snapshot;
            if (!SameSession(read) || !Ready(read)) { Close(); return; }
            if (!Current(read))
            {
                _plan.Reconcile(_read = read);
                _noMatch = false;
                Rebuild();
            }
            _stage?.Render((float)(Time.realtimeSinceStartupAsDouble - _since));
        }

        UiButton Button(Transform parent, string text, string id, Action action, bool primary = false)
        {
            int version = _version;
            var button = AuthoritativeIslandCanvas.Button(parent, text, "auth.pair." + id, primary);
            button.Clicked += () =>
            {
                if (!Active || _version != version || button == null || !button.gameObject.activeInHierarchy ||
                    !button.Interactable) return;
                var read = _ctx.GameState.Snapshot;
                if (Current(read) && Ready(read)) action();
            };
            return button;
        }

        static void Note(Transform parent, string value, string id = null, bool title = false) =>
            AuthoritativeIslandCanvas.Label(parent, value, id == null ? null : "auth.pair." + id, title);

        void Rebuild()
        {
            _version++;
            AuthoritativeIslandCanvas.Clear(_actions);
            AuthoritativeIslandCanvas.Clear(_footer);
            var a = _plan.A;
            var b = _plan.B;
            string next = $"{a?.SpeciesId}/{a?.Age}/{b?.SpeciesId}/{b?.Age}";
            if (_art != next)
            {
                _stage?.Dispose();
                _stage = new IslandPairStage(_portrait, a?.SpeciesId, b?.SpeciesId, ageA: a?.Age, ageB: b?.Age);
                _since = Time.realtimeSinceStartupAsDouble;
                _art = next;
            }
            Button(_footer, Loc.Get("ui.result.home"), "back", Close);
            Button(_footer, Loc.Get(_sources ? "ui.breed.pick" : "ui.pair.sources"), _sources ? "roster" : "sources",
                () => { _sources = !_sources; Rebuild(); }, true);
            var body = Ui.ScrollV(_actions, Tokens.Space2, out _);
            Note(body, Loc.Get(_sources ? "ui.pair.sources" : "ui.pair.title"), "title", true);
            if (_sources) Sources(body);
            else Roster(body);
        }

        string Name(string speciesId)
        {
            var card = _plan.Species().FirstOrDefault(c => c.SpeciesId == speciesId);
            return card?.Known == true ? card.Def.Name.Get(Loc.Current) : Loc.Get("ui.breed.unknown_species");
        }

        static string Reason(IslandPairIssue issue)
        {
            switch (issue)
            {
                case IslandPairIssue.Age: return Loc.Get("ui.breed.reason.age");
                case IslandPairIssue.Busy: return Loc.Get("ui.breed.reason.busy");
                case IslandPairIssue.Hungry: return Loc.Get("ui.breed.reason.hungry");
                case IslandPairIssue.Tired: return Loc.Get("ui.breed.reason.tired");
                case IslandPairIssue.Health: return Loc.Get("ui.breed.reason.health");
                case IslandPairIssue.Family: return Loc.Get("ui.pair.different");
                default: return Loc.Get("ui.auth_island.value_unavailable");
            }
        }

        void Roster(RectTransform body)
        {
            if (_plan.B != null)
            {
                string odds = string.Join("  ·  ", _plan.Outcomes.Select(o =>
                    Name(o.species) + " " + Fmt.Percent(o.bp / 100d, Loc.Current)));
                Note(body, Name(_plan.A.SpeciesId) + "  +  " + Name(_plan.B.SpeciesId), "parents");
                Note(body, Loc.Get("ui.breed.outcomes") + "\n" + odds, "outcomes");
            }
            else Note(body, Loc.Get(_noMatch ? "ui.pair.no_partner" : "ui.pair.hint"), "hint");
            Note(body, Loc.Get("ui.pair.read_only"));
            var tools = Ui.Node("Selection", body);
            Ui.Row(tools, Tokens.Space2);
            Button(tools, Loc.Get("ui.breed.match"), "suggest", () => { _noMatch = !_plan.Suggest(); Rebuild(); }, true);
            if (_plan.A != null)
                Button(tools, Loc.Get("ui.pair.clear"), "clear", () => { _plan.Clear(); _noMatch = false; Rebuild(); });
            foreach (var d in _plan.Dragons.OrderByDescending(row => row == _plan.A || row == _plan.B))
            {
                bool selected = d == _plan.A || d == _plan.B;
                var issue = IslandPairPlan.Check(d);
                bool different = !selected && _plan.A != null && IslandPairPlan.Check(_plan.A, d) == IslandPairIssue.Family;
                string title = Name(d.SpeciesId) + "  ·  " + Loc.Format("ui.arena.level", ("n", d.Level.ToString()));
                string status = AuthoritativeIslandPresentation.Age(d.Age, Loc.Current);
                if (different) status += "  ·  " + Reason(IslandPairIssue.Family);
                else if (issue != IslandPairIssue.None && issue != IslandPairIssue.Age) status += "  ·  " + Reason(issue);
                var pick = Button(body, title + "\n" + status, "pick:" + d.Id, () =>
                {
                    if (!_plan.Pick(d.Id)) return;
                    _noMatch = false;
                    Rebuild();
                });
                pick.SetSelected(selected);
                if (different || issue == IslandPairIssue.Unknown)
                    pick.SetEnabled(false, Reason(different ? IslandPairIssue.Family : issue));
                if (selected)
                    Button(body, Loc.Get("ui.work.care") + "  ·  " + Name(d.SpeciesId), "care:" + d.Id,
                        () => { Close(); _care(d.Id); });
            }
        }

        void Sources(RectTransform body)
        {
            var anchor = _plan.A;
            var family = SpeciesCatalog.P1.Get(anchor?.SpeciesId)?.FamilyId;
            if (family != null)
            {
                Note(body, Loc.Format("ui.pair.family", ("name", Name(anchor.SpeciesId))));
                Button(body, Loc.Get("ui.pair.clear"), "clear", () => { _plan.Clear(); _noMatch = false; Rebuild(); });
            }
            var cards = _plan.Species(family).ToArray();
            bool found = false;
            foreach (var card in cards.Where(c => c.EggId != null))
            {
                found = true;
                var go = Button(body, Loc.Get("ui.breed.to_nest") + "  ·  " + Name(card.SpeciesId),
                    "egg:" + card.EggId, () => OpenHatchery(card.EggId), true);
                if (!_ctx.GameState.CanHatch) go.SetEnabled(false, Loc.Get("ui.hatch.recover"));
            }

            foreach (var card in cards.Where(c => c.QuestVisible && !c.QuestClaimed))
            {
                found = true;
                // Published quest titles can include the name of an undiscovered species.
                string title = card.Known ? Name(card.SpeciesId) : Loc.Get("ui.breed.unknown_species");
                if (card.RequiredHq > 0)
                    title += "  ·  " + Loc.Format("ui.progress.current", ("n", card.RequiredHq.ToString()));
                string action = Loc.Get(card.QuestClaimable ? "ui.guide.reward" : "ui.local_p1.quests");
                Button(body, action + "  ·  " + title, "quest:" + card.QuestId,
                    () => OpenQuest(card.QuestId), card.QuestClaimable);
            }

            var stages = cards.Where(c => c.StageId != null).OrderBy(c => c.StageId, StringComparer.Ordinal).ToArray();
            if (stages.Length > 0) Note(body, Loc.Get("ui.pair.once"));
            foreach (var card in stages)
            {
                found = true;
                var stage = PveCatalog.P1.Get(card.StageId);
                string hint = card.Known ? Name(card.SpeciesId) : Loc.Get("ui.pair.first");
                bool locked = _read.HqLevel < card.RequiredHq;
                if (locked) hint = Loc.Format("ui.pve.locked_hq", ("n", card.RequiredHq.ToString()));
                else if (stage.Previous != null)
                    hint += "  ·  " + Loc.Format("ui.pve.locked_prev", ("m", PveCatalog.P1.Get(stage.Previous).Number.ToString()));
                string caption = stage.Number + "  ·  " + Loc.Get("ui.arena." + card.StageId);
                var go = Button(body, caption + "\n" + hint, "stage:" + card.StageId, () => OpenBattle(card.StageId));
                if (locked || !_ctx.Bus.LocalBattleAvailable)
                    go.SetEnabled(false, locked ? hint : Loc.Get("ui.arena.blocked"));
            }
            if (!found) Note(body, Loc.Get("ui.pair.no_source"));
        }

        public void Close()
        {
            if (!Active) return;
            _version++;
            Active = false;
            _root.gameObject.SetActive(false);
            _stage?.Dispose();
            _stage = null;
            _art = null;
            AuthoritativeIslandCanvas.Clear(_actions);
            AuthoritativeIslandCanvas.Clear(_footer);
            _plan.Reconcile(null);
            _read = null;
        }

        public void Dispose()
        {
            Close();
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }
    }
}
#endif
