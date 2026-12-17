#if UNITY_EDITOR
using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.App
{
    internal sealed partial class IslandBattleCanvas
    {
        static RectTransform Region(RectTransform parent, string name, float left, float right,
            float top = Tokens.Space3, float bottom = Tokens.Space3)
        {
            var node = Ui.Node(name, parent);
            node.anchorMin = new Vector2(left, 0);
            node.anchorMax = new Vector2(right, 1);
            node.offsetMin = new Vector2(left == 0 ? Tokens.Space3 : Tokens.Space1, bottom);
            node.offsetMax = new Vector2(right == 1 ? -Tokens.Space3 : -Tokens.Space1, -top);
            return node;
        }

        static RectTransform Scroll(RectTransform parent, string name, out ScrollRect scroll)
        {
            var panel = Ui.Panel(parent, name).rectTransform;
            Ui.Stretch(panel);
            var viewport = Ui.Stretch(Ui.Node("Scroll", panel), Tokens.Space3, Tokens.Space3, Tokens.Space3, Tokens.Space3);
            return Ui.ScrollV(viewport, Tokens.Space2, out scroll);
        }

        static RectTransform Scroll(RectTransform parent, string name) => Scroll(parent, name, out _);

        static RectTransform Row(Transform parent, string name, bool wrap = false)
        {
            var node = Ui.Node(name, parent);
            if (wrap) Ui.WrapRow(node, Tokens.Space2);
            else Ui.Row(node, Tokens.Space2);
            return node;
        }

        static Text Heading(Transform parent, string label, string id = null)
        {
            var text = Ui.Text(parent, "Heading", label, Tokens.TypeHeading, Tokens.TextPrimary,
                TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Size(text, height: Tokens.TypeHeading, flexW: 1);
            if (id != null) UxId.Tag(text.gameObject, id);
            return text;
        }

        static Text Note(Transform parent, string label)
            => AuthoritativeIslandCanvas.Label(parent, label);

        static void Icon(Transform parent, string id)
        {
            var image = Ui.Image(parent, "Icon", Color.white);
            image.sprite = Skin.Sprite("icon.hud." + id) ?? SpriteFactory.HudIcon(id);
            image.preserveAspect = true;
            Ui.Size(image, width: Tokens.Space6, height: Tokens.Space6);
        }

        UiButton Button(Transform parent, string value, string key, Action click, ButtonKind kind = ButtonKind.Secondary)
        {
            int version = _generation;
            var button = Ui.Button(parent, kind, value, "auth.pve." + key,
                new Vector2(Tokens.TouchMin, kind == ButtonKind.Primary ? Tokens.TouchPrimary : Tokens.TouchMin));
            Ui.Size(button, flexW: 1);
            button.Clicked += () =>
            {
                if (version != _generation || !Active || button == null || !button.gameObject.activeInHierarchy ||
                    !button.Interactable || !_ownsScreen() || !_ctx.Bus.LocalBattleAvailable ||
                    !Current(_ctx.GameState.Snapshot)) return;
                click();
            };
            return button;
        }

        void ExitButton(Transform parent) => Button(parent, Loc.Get("ui.result.home"), "exit", Close);

        // Stage names and enemy names use the same catalog as the server.
        static string StageTitle(PveStageDef stage) => stage.Number.ToString("00") + "  " +
            (Loc.Current == Lang.Vi ? stage.Name : Loc.Get("ui.arena." + stage.Id));

        string DragonLabel(SliceSnapshot.DragonRow dragon) =>
            AuthoritativeIslandPresentation.SpeciesName(_read, dragon.SpeciesId, Loc.Current) +
            "  ·  " + Loc.Format("ui.arena.level", ("n", dragon.Level.ToString()));

        ScrollRect _rosterScroll;
        void BuildTeam()
        {
            _teamCanStart = _ctx.Bus.CanStartBattle;
            // Preserve the viewport when a player changes a tactic at the bottom
            // of a long roster. A stage change never silently alters the lineup.
            float scrollY = _rosterScroll == null ? 0 : _rosterScroll.content.anchoredPosition.y;
            const float split = .43f;
            float footer = Mathf.Max(Tokens.TouchPrimary, DisplaySettings.Sp(Tokens.TypeLabel) * 2 + 12);
            var stages = Scroll(Region(_safe, "Stages", 0, split, bottom: footer + Tokens.Space5), "Chapter");
            var right = Scroll(Region(_safe, "Roster", split, 1, bottom: footer + Tokens.Space5), "Team", out _rosterScroll);
            var left = Ui.Node("Return", _safe);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(split, 0);
            left.offsetMin = new Vector2(Tokens.Space3, Tokens.Space3);
            left.offsetMax = new Vector2(-Tokens.Space1, footer + Tokens.Space3);
            var buttons = Ui.Node("Launch", _safe);
            buttons.anchorMin = new Vector2(split, 0);
            buttons.anchorMax = Vector2.right;
            buttons.offsetMin = new Vector2(Tokens.Space1, Tokens.Space3);
            buttons.offsetMax = new Vector2(-Tokens.Space3, footer + Tokens.Space3);
            Ui.Row(left, Tokens.Space2).childForceExpandHeight = true;
            Ui.Row(buttons, Tokens.Space2).childForceExpandHeight = true;
            ExitButton(left);
            BuildStage(stages);
            BuildRoster(right);
            var launch = Button(buttons, _plan.Count == 0 ? Loc.Get("ui.prep.need_one") :
                Loc.Format("ui.arena.launch", ("n", _plan.Stage.Number.ToString())), "fight", Fight, ButtonKind.Primary);
            if (_replacement != null) launch.SetEnabled(false, Loc.Get("ui.growth.full"));
            else if (_plan.Count == 0 || !_teamCanStart)
                launch.SetEnabled(false, Loc.Get(_plan.Count == 0 ? "ui.prep.need_one" :
                    _ctx.Bus.LocalBusy ? "ui.arena.loading" : "ui.arena.recover"));
            if (scrollY > 0)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_rosterScroll.content);
                float limit = Mathf.Max(0, _rosterScroll.content.rect.height - _rosterScroll.viewport.rect.height);
                _rosterScroll.content.anchoredPosition = new Vector2(0, Mathf.Min(limit, scrollY));
            }
        }

        void BuildStage(RectTransform body)
        {
            var stage = _plan.Stage;
            var header = Row(body, "StageName");
            Icon(header, "pve");
            Heading(header, StageTitle(stage));
            var route = Row(body, "Route", true);
            foreach (var option in IslandBattlePlan.Stages)
            {
                string number = option.Number.ToString("00");
                bool gated = option.UnlockHq > _read.HqLevel;
                if (gated) number += "\n" + Loc.Format("ui.pve.locked_hq_short", ("n", option.UnlockHq.ToString()));
                var pick = Button(route, number, "stage:" + option.Id, () =>
                {
                    if (_plan.Choose(option.Id)) Invalidate();
                }, ButtonKind.Flat);
                if (gated) pick.SetEnabled(false, Loc.Format("ui.pve.locked_hq", ("n", option.UnlockHq.ToString())));
                pick.SetSelected(option == stage);
                if (option == stage) Ui.Ring((RectTransform)pick.transform, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 3);
            }

            var banner = Row(body, "Encounter");
            var map = Ui.Image(banner, "StageArt", Color.white);
            map.preserveAspect = true;
            map.sprite = SpriteFactory.MapIsland(stage.Number < 3 ? "res.wood" : stage.Number == 3 ? "res.stone" : "boss");
            Ui.Size(map, width: 80, height: 80);
            var info = Ui.Node("Enemies", banner);
            Ui.Column(info, Tokens.Space1);
            Ui.Size(info, flexW: 1);
            Note(info, Loc.Get("ui.prep.enemies"));
            foreach (var (enemyId, level) in stage.Enemies)
            {
                var enemy = PveCatalog.P1.Enemies[enemyId];
                string name = Loc.Current == Lang.Vi ? enemy.Name : Loc.Get("ui.arena." + enemyId);
                Heading(info, name + " · " + Loc.Format("ui.arena.level", ("n", level.ToString())));
            }
            Note(body, Loc.Get("ui.arena.tip." + stage.Id));
            if (stage.Previous != null)
                Note(body, Loc.Format("ui.arena.requires", ("n", PveCatalog.P1.Get(stage.Previous).Number.ToString())));
            Note(body, Loc.Format("ui.arena.suggest", ("n", stage.RecLevel.ToString()), ("count", stage.RecTeam.ToString())));
            Note(body, Loc.Format("ui.pve.win", ("t", Clock(PveCatalog.TimeoutSeconds * 10))));
        }

        void BuildRoster(RectTransform body)
        {
            var title = Row(body, "TeamTitle");
            Icon(title, "dragons");
            Heading(title, Loc.Format("ui.arena.team", ("n", _plan.Count.ToString()), ("limit", IslandBattlePlan.MaxTeam.ToString())));
            if (_replacement != null)
            {
                Heading(body, DragonLabel(_read.ActiveDragons.First(d => d.Id == _replacement)));
                Note(body, Loc.Get("ui.growth.full"));
                for (int i = 0; i < IslandBattlePlan.MaxTeam; i++)
                {
                    int slot = i;
                    string member = _plan.DragonAt(slot);
                    var occupant = _read.ActiveDragons.First(d => d.Id == member);
                    Button(body, (slot + 1) + "   " + DragonLabel(occupant), "replace:" + slot, () =>
                    {
                        if (_ctx.Bus.LocalBusy || _ctx.Bus.BattlePending || !_ctx.GameState.CanWrite ||
                            !_plan.Include(_replacement, slot)) return;
                        _selected = _replacement;
                        _replacement = null;
                        _rosterScroll = null;
                        Invalidate();
                    });
                }
                return;
            }
            if (_plan.SlotOf(_selected) < 0)
                _selected = Enumerable.Range(0, IslandBattlePlan.MaxTeam).Select(_plan.DragonAt).FirstOrDefault(id => id != null);
            if (!_read.ActiveDragons.Any(IslandBattlePlan.Eligible))
                Note(body, Loc.Get("ui.local_pve.no_eligible"));
            foreach (var d in _read.ActiveDragons)
            {
                int slot = _plan.SlotOf(d.Id);
                bool eligible = IslandBattlePlan.Eligible(d);
                string label = DragonLabel(d);
                if (slot >= 0) label = (slot + 1) + "   " + label;
                else if (eligible) label = "+  " + label;
                string reason = !eligible ? Loc.Get(IslandBattlePlan.IneligibleKey(d)) :
                    slot < 0 && _plan.Count >= IslandBattlePlan.MaxTeam ? Loc.Get("ui.arena.full") : null;
                if (reason != null) label += "\n" + reason;
                var pick = Button(body, label, "dragon:" + d.Id, () =>
                {
                    if (!_plan.Toggle(d.Id)) return;
                    _selected = _plan.SlotOf(d.Id) >= 0 ? d.Id : null;
                    Invalidate();
                }, ButtonKind.Flat);
                pick.SetSelected(slot >= 0);
                if (reason != null) pick.SetEnabled(false, reason);
                if (!eligible) CareButton(body, d.Id);
            }
            if (_selected == null) return;
            int from = _plan.SlotOf(_selected);
            var current = _read.ActiveDragons.First(d => d.Id == _selected);
            string position = Loc.Get(from < 3 ? "ui.prep.front" : "ui.prep.back");
            Heading(body, DragonLabel(current) + "  ·  " + position + " " + (from + 1));
            Note(body, Loc.Get("ui.arena.move"));
            var slots = Row(body, "Formation", true);
            for (int i = 0; i < IslandBattlePlan.MaxTeam; i++)
            {
                int slot = i;
                string id = _plan.DragonAt(slot);
                var pick = Button(slots, (id == null ? "+ " : "") + (slot + 1), "slot:" + slot, () =>
                {
                    if (id != null) _selected = id;
                    else _plan.Move(from, slot);
                    Invalidate();
                }, ButtonKind.Flat);
                pick.SetSelected(from == slot);
                if (from == slot) Ui.Ring((RectTransform)pick.transform, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 3);
            }
            string priority = _plan.PriorityAt(from);
            var targets = Row(body, "Priorities", true);
            foreach (string p in IslandBattlePlan.Priorities)
            {
                var choice = Button(targets, Loc.Get("ui.prep.tactic." + p), "priority:" + p, () =>
                {
                    if (_plan.SetPriority(from, p)) Invalidate();
                }, p == priority ? ButtonKind.Secondary : ButtonKind.Flat);
                choice.SetSelected(p == priority);
                if (p == priority) Ui.Ring((RectTransform)choice.transform, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 3);
            }
            Note(body, Loc.Get("ui.prep.tactic." + priority + ".desc"));
        }

        void CareButton(RectTransform parent, string id)
        {
            Button(parent, Loc.Get("ui.work.care"), "care:" + id, () =>
            {
                Close();
                _care(id);
            });
        }
    }
}
#endif
