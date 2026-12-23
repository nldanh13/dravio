#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.App
{
    internal sealed partial class IslandBattleCanvas
    {
        readonly List<BattleReplayV1.Event> _events = new List<BattleReplayV1.Event>(64);
        BattleReplayPlayback _playback;
        IslandBattleArena _arena;
        UiButton _pause, _speedButton, _sound;
        Text _clock;
        string[] _clocks = Array.Empty<string>();
        ProgressBar _timeline;
        float _tick, _finishHold;
        int _speed = 1, _lastSecond;
        bool _paused, _invalid, _unavailable;
        SliceSnapshot.EggRow[] _newEggs = Array.Empty<SliceSnapshot.EggRow>();
        string _offeredEgg;

        // A skipped replay may finish loading while the report is already open.
        // Offer only an egg that is still in storage on this verified read.
        string RewardEggId() => _ctx.GameState.CanHatch && OpenHatchery != null && !_ctx.Bus.LocalBusy
            ? _newEggs.FirstOrDefault(egg => _read.Eggs.Any(e => e.Id == egg.Id))?.Id : null;

        static string Clock(long tick) => (tick / 600) + ":" + (tick / 10 % 60).ToString("00");

        void Watch()
        {
            if (_receipt == null || _receipt.ReplayBytes <= 0 || _error != null || _ctx.Bus.LocalBusy ||
                _ctx.Bus.BattlePending || !_ctx.GameState.CanWrite) return;
            _invalid = _unavailable = false;
            // Replaying cached bytes is a local operation. A new fetch is only
            // permitted for the same battle the result screen is showing.
            var last = _ctx.Bus.LastBattle;
            if (!string.IsNullOrEmpty(_receipt.ReplayBase64)) BeginPlayback(_receipt);
            else if (last?.BattleId == _receipt.BattleId && !string.IsNullOrEmpty(last.ReplayBase64))
                BeginPlayback(last);
            else if (last?.BattleId == _receipt.BattleId && _ctx.Bus.LoadReplay())
                Change(Page.Loading);
            else { _unavailable = true; ShowResult(); }
        }

        void BeginPlayback(LocalBattleFrame response)
        {
            if (response == null || string.IsNullOrEmpty(response.ReplayBase64) || !_ctx.GameState.CanWrite)
            { _unavailable = true; ShowResult(); return; }
            // Keep the original, verified ID, stage, byte count, outcome and
            // duration. A later read can supply bytes but cannot replace them.
            var copy = _receipt.Copy();
            if (response.BattleId == copy.BattleId) copy.ReplayBase64 = response.ReplayBase64;
            _playback = IslandBattlePlan.Decode(copy);
            if (_playback == null) { _invalid = true; ShowResult(); return; }
            _receipt = copy;
            _paused = false;
            _tick = _finishHold = 0;
            _lastSecond = -1;
            _audio.Pause(false);
            Change(Page.Playback);
        }

        void ReleaseArena()
        {
            _arena?.Dispose();
            _arena = null;
            _events.Clear();
            _playback = null;
            _pause = _sound = _speedButton = null;
            _clock = null;
            _timeline = null;
        }

        void ShowResult(bool finished = false)
        {
            if (finished && !_paused && !DisplaySettings.ReducedMotion) _audio.Result(_receipt.Outcome == "win");
            else _audio.Pause(true);
            Change(Page.Result);
        }

        public void Pause()
        {
            if (!Active) return;
            _audio.Pause(true);
            if (_page != Page.Playback) return;
            _paused = true;
            if (_pause != null) _pause.SetLabel(Loc.Get("ui.arena.resume"));
        }

        static string SoundLabel() => Loc.Get(IslandBattleAudio.Enabled ? "ui.arena.mute" : "ui.arena.unmute");

        void BuildPlayback()
        {
            var field = Ui.Node("Field", _safe);
            float barHeight = Mathf.Max(Tokens.TouchMin, 14 + DisplaySettings.Sp(Tokens.TypeBody) * 2);
            Ui.Stretch(field, 0, 0, 0, barHeight + Tokens.Space4);
            _arena = new IslandBattleArena(field, _playback, _read);
            var bottom = Ui.Node("Controls", _safe);
            bottom.anchorMin = Vector2.zero;
            bottom.anchorMax = Vector2.right;
            bottom.offsetMin = new Vector2(Tokens.Space2, Tokens.Space2);
            bottom.offsetMax = new Vector2(-Tokens.Space2, barHeight + Tokens.Space2);
            Ui.Row(bottom, Tokens.Space2).childForceExpandHeight = true;
            _pause = Button(bottom, Loc.Get("ui.arena.pause"), "pause", () =>
            {
                if (!_paused) { Pause(); return; }
                _paused = false;
                _audio.Pause(false);
                _pause.SetLabel(Loc.Get("ui.arena.pause"));
            });
            _speedButton = Button(bottom, _speed + "×", "speed", () =>
            {
                _speed = _speed == 4 ? 1 : _speed * 2;
                _speedButton.SetLabel(_speed + "×");
            });
            var time = Ui.Node("Time", bottom);
            Ui.Size(time, flexW: 2);
            Ui.Column(time, Tokens.Space1, TextAnchor.MiddleCenter);
            _clock = Ui.Text(time, "Elapsed", "", Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter);
            // Every second's label is ready before the first frame plays.
            string total = " / " + Clock(_playback.Replay.Ticks);
            _clocks = new string[_playback.Replay.Ticks / 10 + 1];
            for (int i = 0; i < _clocks.Length; i++) _clocks[i] = Clock(i * 10) + total;
            _audio.Warm();
            _timeline = Ui.Bar(time, "Timeline", Tokens.BrandPrimary, Tokens.Space2);
            Ui.Size(_timeline, height: Tokens.Space2, flexW: 1);
            _sound = Button(bottom, SoundLabel(), "sound", () =>
            {
                IslandBattleAudio.Enabled = !IslandBattleAudio.Enabled;
                _sound.SetLabel(SoundLabel());
            });
            Button(bottom, Loc.Get("ui.replay.skip"), "skip", () => ShowResult());
        }

        void TickPlayback()
        {
            float elapsed = _paused ? 0 : Mathf.Min(.25f, Time.unscaledDeltaTime);
            float advance = elapsed * _speed;
            _tick = Mathf.Min(_playback.Replay.Ticks, _tick + advance * 10);
            _events.Clear();
            _playback.AdvanceTo((int)_tick, _events);
            _arena.Render(_events, advance);
            if (!_paused && _events.Count > 0) _audio.Play(_events);
            if (_lastSecond != _playback.Tick / 10)
            {
                _lastSecond = _playback.Tick / 10;
                _clock.text = _clocks[_lastSecond];
            }
            _timeline.Set(_tick / _playback.Replay.Ticks);
            if (!_playback.Finished) return;
            // Leave the last strike visible even at high playback speed.
            _finishHold += elapsed;
            if (_finishHold >= .75f) ShowResult(true);
        }

        void BuildResult()
        {
            var report = Scroll(Region(_safe, "Report", 0, .57f), "Summary");
            var actions = Scroll(Region(_safe, "Actions", .57f, 1), "Next");
            var stage = IslandBattlePlan.Stages.FirstOrDefault(s => s.Id == _receipt.StageId) ?? _plan.Stage;
            var next = IslandBattlePlan.Stages.FirstOrDefault(s => s.Previous == stage.Id);
            bool win = _receipt.Outcome == "win";
            var row = Row(report, "Banner");
            Icon(row, "pve");
            string key = _error != null ? "ui.arena.blocked" : win ? "ui.result.win" : "ui.result.lose";
            var title = Heading(row, Loc.Get(key), "auth.pve.result");
            title.color = Tokens.On(Tokens.BgPanelOpaque, win ? Tokens.SuccessText : Tokens.Warning);
            Heading(report, StageTitle(stage));
            if (_error != null)
            {
                Note(report, Loc.Get(Loc.Has("error." + _error) ? "error." + _error : "ui.arena.recover"));
                if (_error == "STAGE_LOCKED" && stage.Previous != null)
                    Note(report, Loc.Format("ui.pve.locked_prev", ("m", PveCatalog.P1.Get(stage.Previous).Number.ToString())));
            }
            else
            {
                Note(report, Loc.Format("ui.result.time", ("t", Clock(_receipt.Ticks))));
                if (_loot != null)
                {
                    Heading(report, LocalRewardPresentation.Title(_loot.Endpoint, Loc.Current), "auth.pve.grants");
                    foreach (var item in LocalRewardPresentation.DisplayEntries(_loot))
                    {
                        var cell = LocalRewardPresentation.Cell(item, _read.ConfigVersion, Loc.Current);
                        var grant = Row(report, "Grant");
                        if (cell.Resource != null) Ui.Size(ResourceIcon.Create(grant, cell.Resource, 28), width: 28, height: 28);
                        else Icon(grant, "bag");
                        Note(grant, cell.Name + "   " + cell.Amount).color = Tokens.TextPrimary;
                    }
                }
                foreach (var egg in _newEggs)
                    Note(report, Loc.Format("ui.result.egg", ("species",
                        AuthoritativeIslandPresentation.SpeciesName(_read, egg.SpeciesId, Loc.Current))));
                if (_loot == null && _newEggs.Length == 0)
                    Note(report, Loc.Get(win ? "ui.arena.no_grant" : "ui.result.no_reward"));
                if (!win) Note(report, Loc.Get("ui.pve.no_loss"));
            }

            bool canContinue = win && next != null && _read.HqLevel >= next.UnlockHq;
            _offeredEgg = RewardEggId();
            if (win && _offeredEgg != null)
            {
                string eggId = _offeredEgg;
                Button(actions, Loc.Get("ui.hatch.title"), "hatch", () => OpenHatchery(eggId));
            }
            if (canContinue)
                Button(actions, Loc.Get("ui.result.next") + "  " + next.Number, "next",
                    () => Prepare(next.Id), ButtonKind.Primary);
            else if (win && next != null)
                Note(actions, Loc.Format("ui.pve.locked_hq", ("n", next.UnlockHq.ToString())));
            Button(actions, Loc.Get("ui.pve.prepare"), "prepare", () => Prepare(),
                canContinue ? ButtonKind.Secondary : ButtonKind.Primary);
            if (_invalid || _unavailable)
                Note(actions, Loc.Get(_invalid ? "ui.local_pve.replay_invalid" : "ui.arena.unavailable"));
            if (_error == null && _receipt.ReplayBytes > 0 && !_invalid)
                Button(actions, Loc.Get("ui.arena.watch"), "watch", Watch);
            if (!win && _read.ActiveDragons.Length > 0)
                CareButton(actions, _read.ActiveDragons.FirstOrDefault(d => _plan.SlotOf(d.Id) >= 0)?.Id ?? _read.ActiveDragons[0].Id);
            ExitButton(actions);
        }
    }
}
#endif
