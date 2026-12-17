#if UNITY_EDITOR
using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.App
{
    // One nest in P1. A preview selects a specific stored egg; only an accepted
    // read can move it to the nest or put a dragon on the island.
    internal sealed partial class IslandHatchCanvas : IDisposable
    {
        enum Request { None, Preview, Start, Sync, Claim }
        readonly GameContext _ctx;
        readonly Func<bool> _ownsScreen;
        readonly ReadPresentationClock _clock;
        readonly Action<string> _care;
        readonly RectTransform _root, _safe;
        readonly CanvasScaler _scaler;
        SliceSnapshot _read;
        SliceSnapshot.EggRow _egg;
        SliceSnapshot.JobRow _job;
        LocalHatchPreview _preview;
        LocalHatchResult _birth;
        Request _request;
        int _version;
        string _notice;
        bool _dirty, _checkedDue, _recover;
        double _requestedAt;
        public Action OpenBattle { get; set; }
        public bool Active { get; private set; }

        // The resumed job wire carries an egg ID and deadline only. Reuse
        // known artwork within this visit, never guess a species after relog.
        string _knownUid, _knownJob, _knownSpecies;
        long _knownEpoch, _knownDuration;
        bool Known => _job != null && _job.Id == _knownJob && _read.Uid == _knownUid && _read.Epoch == _knownEpoch;
        bool Ready => _job != null && _ctx.GameState.CanHatch &&
            _ctx.GameState.ServerTimeMilliseconds >= _job.EndAtMilliseconds;
        bool Expired => _preview != null && (Time.realtimeSinceStartupAsDouble - _requestedAt) * 1000 >=
            _preview.ExpiresAtMilliseconds - _preview.ServerTimeMilliseconds;

        public IslandHatchCanvas(GameContext context, Transform parent, Func<bool> ownsScreen,
            ReadPresentationClock clock, Action<string> care)
        {
            _ctx = context;
            _ownsScreen = ownsScreen;
            _care = care;
            _clock = clock;
            _root = Ui.Node("IslandHatchery", parent);
            UxId.Tag(_root.gameObject, "auth.hatch");
            var canvas = _root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            _scaler = _root.gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.matchWidthOrHeight = 1;
            _root.gameObject.AddComponent<GraphicRaycaster>();
            Ui.Stretch(Ui.Image(_root, "Backdrop", Tokens.BgPanelOpaque, raycast: true).rectTransform);
            _safe = Ui.Stretch(Ui.Node("Safe", _root));
            _safe.gameObject.AddComponent<SafeAreaFitter>();
            _root.gameObject.SetActive(false);
        }

        bool SameSession(SliceSnapshot s) => s != null && _read != null &&
            s.Uid == _read.Uid && s.Epoch == _read.Epoch && s.ConfigVersion == _read.ConfigVersion;
        bool Current(SliceSnapshot s) => SameSession(s) && s.Revision == _read.Revision &&
            s.AsOfMilliseconds == _read.AsOfMilliseconds;
        void Invalidate() { _version++; _dirty = true; }

        public bool Open(string eggId)
        {
            var bus = _ctx.Bus;
            var state = _ctx.GameState;
            if (Active || !_ownsScreen() || !state.CanHatch || !bus.LocalP1Available ||
                bus.BattlePending || bus.LocalBusy) return false;
            _read = state.Snapshot;
            _checkedDue = false;
            _scaler.referenceResolution = Tokens.CanvasDp;
            _root.gameObject.SetActive(true);
            Active = true;
            Browse(eggId);
            return true;
        }

        void Browse(string eggId)
        {
            _recover = false;
            _birth = null;
            _preview = null;
            _notice = null;
            _job = _read.Jobs.FirstOrDefault(j => LocalHatchPreview.IsHatchJob(_read, j));
            _egg = _job == null ? _read.Eggs.FirstOrDefault(e => e.Id == eggId) ?? _read.Eggs.FirstOrDefault() : null;
            if (_egg != null) Preview(_egg);
            else Invalidate();
        }

        void Preview(SliceSnapshot.EggRow egg)
        {
            _egg = egg;
            _preview = null;
            _notice = null;
            _requestedAt = Time.realtimeSinceStartupAsDouble;
            Send(Request.Preview, LocalP1Command.At(_read, LocalP1Action.HatchPreview, egg.Id));
        }

        void Start()
        {
            if (_preview?.Eligible != true || _preview.EggId != _egg?.Id) return;
            // Refresh an expired offer, but never start a new one on the old tap.
            if (Expired) { Preview(_egg); return; }
            var command = LocalP1Command.At(_read, LocalP1Action.HatchStart, _egg.Id);
            command.SlotId = _preview.SlotIds[0];
            command.PreviewId = _preview.PreviewId;
            Send(Request.Start, command);
        }

        void Send(Request request, LocalP1Command command)
        {
            if (_request != Request.None || _ctx.Bus.LocalBusy) return;
            Invalidate();
            if (_ctx.Bus.SendLocalP1(command)) _request = request;
            else _recover = true;
        }

        void Sync()
        {
            if (_ctx.Bus.LocalBusy) return;
            var state = _ctx.GameState;
            bool retry = state.Pending && (_request == Request.Start || _request == Request.Claim);
            if (!_ctx.Bus.LocalAction(retry ? LocalOperation.RetryPending :
                state.CanWrite ? LocalOperation.Refresh : LocalOperation.Reconnect)) return;
            if (!retry) _request = Request.Sync;
            _recover = false;
            Invalidate();
        }

        void AcceptedRead()
        {
            var state = _ctx.GameState;
            var sent = _request;
            _request = Request.None;
            Invalidate();
            if (sent == Request.Sync) { Browse(_egg?.Id); return; }
            if (sent == Request.Preview)
            {
                var offer = state.HatchPreview;
                if (offer != null && offer.EggId == _egg.Id && offer.Matches(_read, state.ServerTimeMilliseconds) &&
                    string.IsNullOrEmpty(offer.ErrorCode)) _preview = offer;
                else _notice = offer?.ErrorCode ?? "refresh";
                return;
            }

            var receipt = state.LastAction;
            string expected = sent == Request.Start ? "egg.hatch_start" : "egg.hatch_claim";
            if (receipt == null || receipt.Endpoint != expected || !receipt.Matches(_read))
            { _recover = true; return; }
            if (!receipt.Committed)
            {
                if (sent == Request.Start && receipt.ErrorCode == "PREVIEW_EXPIRED") Browse(_egg.Id);
                else _preview = null;
                _notice = receipt.ErrorCode;
                return;
            }
            var result = receipt.Hatch;
            if (sent == Request.Start && result.EggId == _egg?.Id)
            {
                _knownUid = _read.Uid;
                _knownEpoch = _read.Epoch;
                _knownJob = result.JobId;
                _knownSpecies = _egg.SpeciesId;
                _knownDuration = _preview.DurationSeconds;
                _checkedDue = false;
                Browse(null);
            }
            else if (sent == Request.Claim && result.JobId == _job?.Id)
            {
                _job = null;
                _birth = result;
                _notice = null;
            }
            else _recover = true;
        }

        public void Update()
        {
            if (!Active) return;
            var state = _ctx.GameState;
            var s = state.Snapshot;
            if (!SameSession(s) || state.TakeoverRequired || state.CanRecoverTakeover || _ctx.Startup.BootChallenge)
            { Close(); return; }
            if (!_ownsScreen())
            {
                _root.gameObject.SetActive(false);
                _stage?.Render(Elapsed, _reveal, 0);
                return;
            }
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
            if (!_ctx.Bus.LocalBusy)
            {
                bool changed = !Current(s);
                _read = s;
                if (!state.CanHatch || _ctx.Bus.BattlePending)
                {
                    if (!_recover) { _recover = true; Invalidate(); }
                }
                else if (_request != Request.None && !_recover) AcceptedRead();
                else if (!_recover && (changed || (_preview != null && state.HatchPreview == null)))
                { _request = Request.None; Browse(_egg?.Id); }
            }
            // The clock can schedule one read. Only a fresh server sample can
            // authorize the claim, and the player always taps to receive it.
            long? now = _clock.TryNow(state, out long t) ? t : (long?)null;
            if (!_recover && _request == Request.None && !_ctx.Bus.LocalBusy && _job != null &&
                !Ready && !_checkedDue && now >= _job.EndAtMilliseconds)
            { _checkedDue = true; Sync(); }
            if (_dirty) Rebuild();
            Tick(now);
        }

        public void Back()
        {
            if (Revealing) { Skip(); return; }
            if (!_ctx.Bus.LocalBusy && (_request == Request.None || _recover)) Close();
        }

        public void Close()
        {
            if (!Active) return;
            Active = false;
            _version++;
            ReleaseStage();
            _root.gameObject.SetActive(false);
            AuthoritativeIslandCanvas.Clear(_safe);
            _read = null;
            _job = null;
            _egg = null;
            _preview = null;
            _birth = null;
            _request = Request.None;
        }

        public void Dispose()
        {
            Close();
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }
    }
}
#endif
