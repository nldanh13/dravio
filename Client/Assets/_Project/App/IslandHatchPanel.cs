#if UNITY_EDITOR
using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.App
{
    internal sealed partial class IslandHatchCanvas
    {
        IslandHatchStage _stage;
        IslandBattleAudio _sound;
        float _previous;
        RectTransform _portrait, _controls, _footer;
        Text _timer;
        ProgressBar _progress;
        string _art;
        double _since;
        long _seconds;
        bool _reveal, _skipped, _finished, _empty;
        bool Revealing => _birth != null && !_finished;
        float Elapsed => _skipped || DisplaySettings.ReducedMotion ? 3f :
            (float)(Time.realtimeSinceStartupAsDouble - _since);

        void ReleaseStage()
        {
            _sound?.Dispose();
            _sound = null;
            _stage?.Dispose();
            _stage = null;
            _portrait = _controls = _footer = null;
            _timer = null;
            _progress = null;
            _finished = false;
        }

        void Skip()
        {
            _skipped = _finished = true;
            _sound?.Pause(true);
            Invalidate();
        }

        void Layout()
        {
            const float split = .54f;
            var nest = Ui.Node("Nest", _safe);
            nest.anchorMin = Vector2.zero;
            nest.anchorMax = new Vector2(split, 1);
            nest.offsetMin = new Vector2(Tokens.Space3, Tokens.Space3);
            nest.offsetMax = new Vector2(-Tokens.Space1, -Tokens.Space3);
            float height = Mathf.Max(Tokens.TouchMin, DisplaySettings.Sp(Tokens.TypeLabel) * 2 + Tokens.Space3);
            _footer = Ui.Node("Navigation", nest);
            _footer.anchorMin = Vector2.zero;
            _footer.anchorMax = new Vector2(1, 0);
            _footer.offsetMin = Vector2.zero;
            _footer.offsetMax = new Vector2(0, height);
            _portrait = Ui.Stretch(Ui.Node("Portrait", nest), bottom: height + Tokens.Space2);
            var panel = Ui.Panel(_safe, "Eggs").rectTransform;
            panel.anchorMin = new Vector2(split, 0);
            panel.anchorMax = Vector2.one;
            panel.offsetMin = new Vector2(Tokens.Space1, Tokens.Space3);
            panel.offsetMax = new Vector2(-Tokens.Space3, -Tokens.Space3);
            _controls = Ui.Stretch(Ui.Node("Actions", panel), Tokens.Space3, Tokens.Space3, Tokens.Space3, Tokens.Space3);
        }

        UiButton Button(Transform parent, string label, string id, Action onTap, bool primary = false)
        {
            int version = _version;
            var button = AuthoritativeIslandCanvas.Button(parent, label, "auth.hatch." + id, primary);
            button.Clicked += () =>
            {
                if (!Active || _version != version || !_ownsScreen() || _ctx.Bus.LocalBusy ||
                    button == null || !button.gameObject.activeInHierarchy || !button.Interactable ||
                    !Current(_ctx.GameState.Snapshot)) return;
                onTap();
            };
            return button;
        }

        static Text Note(Transform parent, string value, string id = null, bool title = false) =>
            AuthoritativeIslandCanvas.Label(parent, value, id == null ? null : "auth.hatch." + id, title);

        static void Traits(Transform panel, string species)
        {
            var def = SpeciesCatalog.P1.Get(species);
            if (def == null) return;
            var row = Ui.Node("Traits", panel);
            Ui.WrapRow(row, Tokens.Space2);
            Ui.ElementChip(row, def.Element, Loc.Get("element." + def.Element));
            Note(row, Loc.Get("rarity." + def.BaseRarity) + "  ·  " + Loc.Get("ui.hatch.size." + def.Size));
        }

        void Rebuild()
        {
            _dirty = false;
            if (_portrait == null) Layout();
            string species = _birth?.SpeciesId ?? _egg?.SpeciesId ?? (Known ? _knownSpecies : null);
            bool empty = _egg == null && _job == null && _birth == null;
            if (_stage == null || _art != species || _reveal != (_birth != null) || _empty != empty)
            {
                _art = species;
                _reveal = _birth != null;
                _empty = empty;
                _skipped = false;
                _finished = DisplaySettings.ReducedMotion;
                _previous = 0;
                _since = Time.realtimeSinceStartupAsDouble;
                if (_reveal && !_finished)
                {
                    _sound ??= new IslandBattleAudio(_root);
                    _sound.Pause(false);
                }
                _stage?.Dispose();
                _stage = new IslandHatchStage(_portrait, species);
            }
            AuthoritativeIslandCanvas.Clear(_controls);
            AuthoritativeIslandCanvas.Clear(_footer);
            _timer = null;
            _progress = null;
            _seconds = -1;
            var panel = Ui.ScrollV(_controls, Tokens.Space2, out _);
            if (Revealing)
            {
                Ui.Stretch((RectTransform)Button(_footer, Loc.Get("ui.replay.skip"), "skip", Skip).transform);
                Note(panel, Loc.Get("ui.hatch.cracking"), "breaking", true);
                return;
            }
            Ui.Stretch((RectTransform)Button(_footer, Loc.Get("ui.result.home"), "exit", Back).transform);
            Note(panel, Loc.Get(_birth != null ? "ui.reveal.title" : "ui.hatch.title"), "title", true);
            if (_recover)
            {
                var state = _ctx.GameState;
                Note(panel, Loc.Get(LocalConnectionPresenter.MessageKey(state, false) ?? "ui.hatch.recover"));
                if (state.StorageBlocked) return;
                if (AuthoritativeIslandView.NeedsLogin(state))
                {
                    Button(panel, Loc.Get("ui.local_diag.new_session"), "login", () =>
                    {
                        // The session challenge has its own explicit confirmation.
                        if (_ctx.Bus.LocalAction(LocalOperation.NewSession)) Close();
                    }, true);
                }
                else Button(panel, Loc.Get(state.Pending ? "ui.btn.retry" : "ui.auth_island.reconnect"), "retry", Sync, true);
                return;
            }
            if (_birth != null)
            {
                Note(panel, AuthoritativeIslandPresentation.SpeciesName(_read, species, Loc.Current), "newborn", true);
                Traits(panel, species);
                if (_birth.Destination == "active")
                {
                    var id = _birth.DragonId;
                    Note(panel, Loc.Get("ui.hatch.joined"));
                    Button(panel, Loc.Get("ui.work.care"), "care", () => { Close(); _care(id); }, true);
                }
                else Note(panel, Loc.Get("ui.hatch.sanctuary"), "preserved");
                if (_read.Eggs.Length > 0) Button(panel, Loc.Get("ui.hatch.next"), "next", () => Browse(null));
                return;
            }
            if (_notice != null)
                Note(panel, Loc.Get(Loc.Has("error." + _notice) ? "error." + _notice : "ui.hatch.recover"), "notice");
            if (_request != Request.None)
            {
                Note(panel, Loc.Get("ui.banner.syncing"), "waiting");
                return;
            }
            if (_job != null)
            {
                if (species != null) Note(panel, HatchPresenter.EggName(species, Loc.Current, SpeciesCatalog.P1));
                if (Ready)
                {
                    Note(panel, Loc.Get("ui.hatch.ready"), "ready");
                    Button(panel, Loc.Get("ui.hatch.claim"), "claim", () => Send(Request.Claim,
                        LocalP1Command.At(_read, LocalP1Action.HatchClaim, _job.Id)), true);
                }
                else
                {
                    _timer = Note(panel, "", "timer", true);
                    if (Known && _knownDuration > 0)
                    {
                        _progress = Ui.Bar(panel, "Incubation", Tokens.BrandPrimary);
                        Ui.Size(_progress, height: Tokens.Space3, flexW: 1);
                    }
                    Note(panel, Loc.Get("ui.hatch.continues"));
                    Button(panel, Loc.Get("ui.auth_island.refresh"), "refresh", Sync);
                }
            }
            else if (_egg != null) Offer(panel);
            else
            {
                Note(panel, Loc.Get("ui.hatch.first_win"));
                if (OpenBattle != null && _ctx.Bus.LocalBattleAvailable)
                    Button(panel, Loc.Get("ui.hatch.go_pve"), "pve", OpenBattle, true);
                return;
            }
            Storage(panel);
        }

        void Offer(Transform panel)
        {
            Note(panel, HatchPresenter.EggName(_egg.SpeciesId, Loc.Current, SpeciesCatalog.P1), "selected");
            Traits(panel, _egg.SpeciesId);
            if (_preview == null)
            {
                Button(panel, Loc.Get("ui.auth_island.refresh"), "refresh", Sync);
                return;
            }
            Note(panel, Loc.Format("ui.hatch.time", ("t", Fmt.Duration(_preview.DurationSeconds, Loc.Current))), "duration");
            if (!_preview.Eligible)
            {
                Note(panel, _preview.Owned + _preview.PendingHatch >= _preview.OwnedCap ?
                    Loc.Format("ui.hatch.cap_full", ("a", _preview.Owned.ToString()), ("b", _preview.OwnedCap.ToString())) :
                    Loc.Get("ui.hatch.no_slot"), "blocked");
                Button(panel, Loc.Get("ui.auth_island.refresh"), "refresh", Sync);
                return;
            }
            if (_preview.Active >= _preview.ActiveCap) Note(panel, Loc.Get("ui.hatch.active_full"), "full");
            Button(panel, Loc.Get("ui.hatch.start"), "start", Start, true);
        }

        void Storage(Transform panel)
        {
            var nest = _read.Buildings.FirstOrDefault(b => b.DefinitionId == "BLD_003");
            var rules = P1Rules.Default;
            Note(panel, Loc.Format("ui.hatch.caps", ("a", _read.OwnedCount.ToString()),
                ("b", (_preview?.OwnedCap ?? rules.OwnedCap(_read.HqLevel)).ToString()),
                ("active", _read.ActiveDragons.Length.ToString()),
                ("active_cap", (_preview?.ActiveCap ?? rules.ActiveCapAt(_read.HqLevel)).ToString()),
                ("c", _read.Eggs.Length.ToString()), ("d", SpeciesCatalog.EggCap((int)(nest?.Level ?? 0)).ToString())));
            foreach (var stored in _read.Eggs)
            {
                var label = HatchPresenter.EggName(stored.SpeciesId, Loc.Current, SpeciesCatalog.P1);
                if (_job != null) Note(panel, label);
                else Button(panel, label, "egg:" + stored.Id, () => Preview(stored)).SetSelected(stored.Id == _egg?.Id);
            }
        }

        void Tick(long? now)
        {
            if (_empty) { _stage.RenderEmpty(); return; }
            float fraction = Ready ? 1f : 0f;
            if (_job != null && now.HasValue && Known && _knownDuration > 0)
                fraction = Mathf.Clamp01(1f - (_job.EndAtMilliseconds - now.Value) / (1000f * _knownDuration));
            if (_timer != null)
            {
                long left = now.HasValue ? Math.Max(0, (_job.EndAtMilliseconds - now.Value + 999) / 1000) : 0;
                if (_seconds != left)
                {
                    _seconds = left;
                    _timer.text = left > 0 ? Fmt.Countdown(left, Loc.Current) : Loc.Get("ui.local_p1.waiting_read");
                }
                if (_progress != null) _progress.Set(fraction);
            }
            float seconds = Elapsed;
            _stage.Render(seconds, _reveal, fraction);
            if (Revealing && seconds < 2.6f)
            {
                if (_previous < 2.1f && seconds >= 2.1f) _sound?.Chirp(SpeciesCatalog.P1.Get(_art)?.Size);
                else if (_previous < 1.45f && seconds >= 1.45f) _sound?.ShellBreak();
                _previous = seconds;
            }
            if (Revealing && seconds >= 2.6f) { _finished = true; Invalidate(); }
        }
    }
}
#endif
