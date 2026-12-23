#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.UI.Navigation;
using UnityEngine;

namespace Dravio.App
{
    // Editor-only PvE surface for the disposable ENGINE_V1 loopback stack
    // (run-local.sh --serve-pve). The server admits, simulates and grants; this
    // panel only picks a stage and team, sends one sealed request and plays back
    // the stored replay_v1. Shown inside the explicitly opened diagnostics.
    internal sealed class LocalPvePanel
    {
        static readonly string[] Stages = { "PVE_001", "PVE_002", "PVE_003", "PVE_004" };
        static readonly string[] Priorities = { "nearest", "lowest_hp", "strongest", "protect_ally" };
        static readonly int[] Speeds = { 1, 2, 4 };
        readonly GameContext _ctx;
        readonly List<string> _team = new List<string>();
        int _stage, _priority, _speed;
        string _decodedFor;
        BattleReplayPlayback _playback;
        string _replayError;
        float _tick;
        bool _playing;
        readonly List<string> _log = new List<string>();

        public LocalPvePanel(GameContext ctx) { _ctx = ctx; }

        public void Draw()
        {
            var bus = _ctx.Bus;
            if (bus == null || !bus.BattleAvailable)
            {
                GUILayout.Label(Loc.Get("ui.local_pve.unavailable"));
                return;
            }
            GUILayout.Label(Loc.Get("ui.local_pve.title"));
            GUILayout.Label(bus.BattleStatus);
            var state = _ctx.GameState;
            if (bus.BattlePending)
            {
                GUI.enabled = !bus.LocalBusy && bus.BattleRetryRemainingMs == 0 && !state.TakeoverRequired && !state.CanRecoverTakeover;
                if (GUILayout.Button(Loc.Get("ui.local_pve.retry"), GUILayout.MinHeight(40))) bus.RetryBattle();
                GUI.enabled = true;
                GUILayout.Label(Loc.Format("ui.local_pve.wait", ("ms", bus.BattleRetryRemainingMs.ToString())));
            }
            else DrawSetup(bus, state.Snapshot);
            DrawResult(bus);
            DrawReplay();
        }

        void DrawSetup(CommandBus bus, SliceSnapshot s)
        {
            if (s == null) return;
            if (s.CompletedSteps.Length != 11) { GUILayout.Label(Loc.Get("ui.local_pve.tutorial_first")); return; }
            GUI.enabled = bus.CanStartBattle;
            GUILayout.Label(Loc.Get("ui.local_pve.stage"));
            _stage = GUILayout.SelectionGrid(_stage, Stages, Stages.Length);
            GUILayout.Label(Loc.Get("ui.local_pve.team"));
            _team.RemoveAll(id => !s.ActiveDragons.Any(d => d.Id == id && BattleSelection.Eligible(d)));
            foreach (var d in s.ActiveDragons)
            {
                bool eligible = BattleSelection.Eligible(d);
                GUI.enabled = bus.CanStartBattle && eligible && (_team.Contains(d.Id) || _team.Count < 5);
                bool on = _team.Contains(d.Id);
                string label = d.SpeciesId + " · " + Loc.Get("ui.local_pve.age." + d.Age) + " · HP " + (d.HealthMilli / 1000) +
                    (eligible ? "" : " · " + Loc.Get("ui.local_pve.ineligible"));
                bool next = GUILayout.Toggle(on, label);
                if (next && !on) _team.Add(d.Id);
                else if (!next && on) _team.Remove(d.Id);
            }
            if (!s.ActiveDragons.Any(BattleSelection.Eligible)) GUILayout.Label(Loc.Get("ui.local_pve.no_eligible"));
            GUI.enabled = bus.CanStartBattle;
            GUILayout.Label(Loc.Get("ui.local_pve.tactic"));
            _priority = GUILayout.SelectionGrid(_priority, Priorities.Select(p => Loc.Get("ui.local_pve.priority." + p)).ToArray(), 2);
            GUI.enabled = bus.CanStartBattle && _team.Count > 0;
            if (GUILayout.Button(Loc.Format("ui.local_pve.fight", ("stage", Stages[_stage])), GUILayout.MinHeight(48)))
            {
                var selection = new BattleSelection
                {
                    StageId = Stages[_stage],
                    Team = _team.Select((id, i) => new BattleSelection.Member { DragonId = id, Position = i,
                        TargetPriority = Priorities[_priority], SkillOrder = Array.Empty<string>() }).ToArray()
                };
                if (_ctx.Startup?.Battle(selection) == true) { _playback = null; _decodedFor = null; _log.Clear(); }
            }
            GUI.enabled = true;
        }

        void DrawResult(CommandBus bus)
        {
            var b = bus.LastBattle;
            if (b == null || (b.Outcome == null && b.ErrorCode == null)) return;
            if (b.ErrorCode != null)
            {
                GUILayout.Label(Loc.Format("ui.local_pve.rejected", ("stage", b.StageId ?? "-"), ("reason", PlayerError.Text(b.ErrorCode))));
                return;
            }
            GUILayout.Label(Loc.Format(b.Outcome == "win" ? "ui.local_pve.result_win" : "ui.local_pve.result_loss",
                ("stage", b.StageId ?? "-"), ("time", Clock((int)b.Ticks)), ("reason", b.Reason ?? "-")));
            if (b.ReplayBase64 == null)
            {
                GUI.enabled = !bus.LocalBusy && b.ReplayBytes > 0;
                if (GUILayout.Button(Loc.Format("ui.local_pve.load_replay", ("bytes", b.ReplayBytes.ToString())), GUILayout.MinHeight(40)))
                    bus.LoadReplay();
                GUI.enabled = true;
            }
            else if (_decodedFor != b.BattleId)
            {
                _decodedFor = b.BattleId; _replayError = null; _log.Clear();
                try
                {
                    var replay = BattleReplayV1.FromBase64(b.ReplayBase64);
                    if (replay.BattleId != b.BattleId || replay.Ticks != b.Ticks || replay.Win != (b.Outcome == "win"))
                        throw new FormatException("Replay does not match its receipt");
                    _playback = new BattleReplayPlayback(replay);
                    _tick = 0; _playing = true;
                }
                catch (FormatException) { _playback = null; _replayError = Loc.Get("ui.local_pve.replay_invalid"); }
            }
        }

        // Player refs are dragon IDs: show the species from the verified checkpoint.
        string Display(string id) => _ctx.GameState.Snapshot?.ActiveDragons.FirstOrDefault(d => d.Id == id)?.SpeciesId ?? id;

        static string Clock(int tick) => (tick / 600) + ":" + (tick / 10 % 60).ToString("00");

        void DrawReplay()
        {
            if (_replayError != null) GUILayout.Label(_replayError);
            var p = _playback;
            if (p == null) return;
            if (_playing && Event.current.type == EventType.Repaint)
            {
                _tick = Mathf.Min(p.Replay.Ticks, _tick + Time.unscaledDeltaTime * 10f * Speeds[_speed]);
                foreach (var ev in p.AdvanceTo((int)_tick)) Log(p, ev);
                if (p.Finished && _tick >= p.Replay.Ticks) _playing = false;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(Clock(p.Tick) + " / " + Clock(p.Replay.Ticks), GUILayout.Width(110));
            if (GUILayout.Button(_playing ? "❚❚" : "▶", GUILayout.Width(48)))
            {
                if (!_playing && p.Finished) { p.Reset(); _tick = 0; _log.Clear(); }
                _playing = !_playing;
            }
            _speed = GUILayout.SelectionGrid(_speed, Speeds.Select(x => x + "×").ToArray(), Speeds.Length, GUILayout.Width(150));
            if (GUILayout.Button(Loc.Get("ui.replay.skip"), GUILayout.Width(90)))
            { _tick = p.Replay.Ticks; foreach (var ev in p.AdvanceTo(p.Replay.Ticks)) Log(p, ev); _playing = false; }
            if (GUILayout.Button(Loc.Get("ui.replay.again"), GUILayout.Width(110))) { p.Reset(); _tick = 0; _log.Clear(); _playing = true; }
            GUILayout.EndHorizontal();
            DrawField(p);
            foreach (var u in p.Units)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label((u.Enemy ? "⚔ " : "🐉 ") + Display(u.Ref), GUILayout.Width(170));
                var bar = GUILayoutUtility.GetRect(160, 14, GUILayout.Width(160));
                GUI.Box(bar, GUIContent.none);
                var old = GUI.color;
                GUI.color = u.Defeated ? Color.gray : u.Enemy ? new Color(0.9f, 0.35f, 0.3f) : new Color(0.35f, 0.8f, 0.4f);
                GUI.DrawTexture(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * u.Hp01, bar.height - 2), Texture2D.whiteTexture);
                if (u.Shield > 0)
                {
                    GUI.color = new Color(0.5f, 0.75f, 1f);
                    GUI.DrawTexture(new Rect(bar.x + 1, bar.yMax - 4, Mathf.Min(bar.width - 2, (bar.width - 2) * u.Shield / (float)u.MaxHp), 3), Texture2D.whiteTexture);
                }
                GUI.color = old;
                GUILayout.Label(u.Defeated ? Loc.Get("ui.replay.defeated") : u.Hp + "/" + u.MaxHp);
                GUILayout.EndHorizontal();
            }
            foreach (var line in _log.Skip(Math.Max(0, _log.Count - 8))) GUILayout.Label(line);
        }

        // Top-down positions in milli-tiles, fitted to the box.
        static void DrawField(BattleReplayPlayback p)
        {
            var area = GUILayoutUtility.GetRect(360, 150, GUILayout.ExpandWidth(true));
            GUI.Box(area, GUIContent.none);
            long minX = long.MaxValue, maxX = long.MinValue, minY = long.MaxValue, maxY = long.MinValue;
            foreach (var e in p.Replay.Entities) { minX = Math.Min(minX, e.X); maxX = Math.Max(maxX, e.X); minY = Math.Min(minY, e.Y); maxY = Math.Max(maxY, e.Y); }
            foreach (var ev in p.Replay.Events)
                if (ev.Kind == BattleReplayV1.Kind.Move) { minX = Math.Min(minX, ev.X); maxX = Math.Max(maxX, ev.X); minY = Math.Min(minY, ev.Y); maxY = Math.Max(maxY, ev.Y); }
            float w = Math.Max(1, maxX - minX), h = Math.Max(1, maxY - minY);
            var old = GUI.color;
            foreach (var u in p.Units)
            {
                float x = area.x + 12 + (area.width - 24) * (u.X - minX) / w;
                float y = area.y + 12 + (area.height - 24) * (u.Y - minY) / h;
                GUI.color = u.Defeated ? Color.gray : u.Enemy ? new Color(0.9f, 0.35f, 0.3f) : new Color(0.35f, 0.8f, 0.4f);
                GUI.DrawTexture(new Rect(x - 7, y - 7, 14, 14), Texture2D.whiteTexture);
            }
            GUI.color = old;
        }

        void Log(BattleReplayPlayback p, BattleReplayV1.Event ev)
        {
            string Name(int i) => Display(p.Units[i].Ref);
            string line = null;
            switch (ev.Kind)
            {
                case BattleReplayV1.Kind.Hit:
                    line = (ev.Flags & BattleReplayV1.HitMiss) != 0 ? Name(ev.Source) + " → " + Name(ev.Entity) + ": miss" :
                        Name(ev.Source) + " → " + Name(ev.Entity) + ": -" + ev.Amount +
                        ((ev.Flags & BattleReplayV1.HitCrit) != 0 ? " (" + Loc.Get("ui.replay.crit") + ")" : "");
                    break;
                case BattleReplayV1.Kind.Heal:
                    line = Name(ev.Source) + " → " + Name(ev.Entity) + (ev.Shield ? ": 🛡 " : ": +") + ev.Amount; break;
                case BattleReplayV1.Kind.Reaction: line = Name(ev.Entity) + ": REA_" + ev.StatusId.ToString("000"); break;
                case BattleReplayV1.Kind.Defeat: line = Name(ev.Entity) + ": " + Loc.Get("ui.replay.defeated"); break;
                case BattleReplayV1.Kind.End: line = ev.Win ? "WIN" : "LOSS"; break;
            }
            if (line != null) _log.Add(Clock(ev.Tick) + "  " + line);
        }
    }
}
#endif
