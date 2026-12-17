#if UNITY_EDITOR
using System;
using System.Linq;
using Dravio.Core.Navigation;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio.App
{
    // The local integration's boot, session and receipt surfaces share the
    // game UI kit without requiring the demo's full IslandState/UiRoot.
    internal sealed partial class AuthoritativeSystemCanvas : IDisposable
    {
        readonly GameContext _ctx;
        readonly AuthoritativeExperience _experience;
        readonly Func<AuthoritativeSurface> _surfaceNow;
        readonly Func<string, string, bool> _openSelection;
        readonly CanvasScaler _scaler;
        readonly RectTransform _safe, _panel;
        RectTransform _area, _body;
        string _key;
        bool _confirmTakeover;
        AuthoritativeSurface _surface;

        public RectTransform Root { get; }

        public AuthoritativeSystemCanvas(GameContext context, AuthoritativeExperience experience,
            Transform parent, Func<AuthoritativeSurface> surfaceNow, Func<string, string, bool> openSelection)
        {
            _ctx = context;
            _experience = experience;
            _surfaceNow = surfaceNow;
            _openSelection = openSelection;
            Root = Ui.Node("AuthoritativeSystemCanvas", parent);
            var canvas = Root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            _scaler = Root.gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = Tokens.CanvasDp;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.matchWidthOrHeight = 1f;
            Root.gameObject.AddComponent<GraphicRaycaster>();
            var scrim = Ui.Image(Root, "Scrim", Tokens.BgScrim, raycast: true);
            Ui.Stretch(scrim.rectTransform);
            UxId.Tag(scrim.gameObject, "local.system.scrim");
            _safe = Ui.Node("Safe", Root);
            Ui.Stretch(_safe);
            _safe.gameObject.AddComponent<SafeAreaFitter>();
            _panel = Ui.Panel(_safe, "SystemPanel").rectTransform;
            Root.gameObject.SetActive(false);
        }

        public void CancelTakeover()
        {
            _confirmTakeover = false;
            _key = null;
        }

        public void Update(AuthoritativeSurface surface, bool presentationReady)
        {
            bool shown = surface != AuthoritativeSurface.Island && surface != AuthoritativeSurface.Diagnostics;
            Root.gameObject.SetActive(shown);
            if (!shown) { _key = null; _confirmTakeover = false; return; }
            if (surface != AuthoritativeSurface.SessionChallenge) _confirmTakeover = false;
            _surface = surface;
            _scaler.referenceResolution = Tokens.CanvasDp;
            var available = _safe.rect.size;
            bool reward = surface == AuthoritativeSurface.Modal && _experience.DialogId == "reward_popup";
            bool challenge = surface == AuthoritativeSurface.SessionChallenge;
            float width = Mathf.Max(48, Mathf.Min(reward ? 472 : challenge ? 480 : 640, available.x - Tokens.Space5 * 2));
            float height = Mathf.Max(48, available.y - Tokens.Space4 * 2);
            bool compact = reward || challenge;
            bool resized = !Mathf.Approximately(_panel.rect.width, width);
            if (resized || !compact)
                Ui.Place(_panel, Ui.Center, Vector2.zero, new Vector2(width, height));
            var snapshot = _ctx.GameState.Snapshot;
            string key = string.Join("|", surface, Loc.Current, DisplaySettings.TextScale,
                DisplaySettings.UiScale, DisplaySettings.HighContrast, _confirmTakeover,
                _ctx.Bus.LocalBusy, _ctx.GameState.Pending, _ctx.GameState.CanWrite, _ctx.GameState.ConnectionReason,
                _ctx.GameState.StorageBlocked, _ctx.Startup?.ShowBootRetry,
                _experience.CanvasBootProgress(presentationReady), _experience.DialogVersion,
                snapshot?.Uid, snapshot?.Epoch, snapshot?.Revision, snapshot?.AsOfMilliseconds, snapshot?.ServerReady);
            // A focus queued behind a receipt does not change that receipt.
            // Keep its controls and scroll position alive until the modal is
            // dismissed; the queued target matters only on the Focus surface.
            if (surface == AuthoritativeSurface.Focus)
            {
                _experience.TryGetFocus(out var kind, out var id);
                key += "|" + kind + "|" + id;
            }
            if (reward) key += "|" + RewardColumns(width);
            bool rebuild = _key != key;
            if (rebuild)
            {
                _key = key;
                Build(surface, presentationReady);
            }
            if (compact)
            {
                // Measure the new content at its actual width before the first
                // paint. Keep the existing scroll area for oversized grants.
                if (rebuild || resized) LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
                float preferred = LayoutUtility.GetPreferredHeight(_body) + Tokens.Space4 * 2 + Tokens.Space2;
                float fit = Mathf.Min(height, Mathf.Max(208, preferred));
                Ui.Place(_panel, Ui.Center, Vector2.zero, new Vector2(width, fit));
            }
            if (reward) AnimateRewardIcons();
            if (surface == AuthoritativeSurface.Boot) _experience.CanvasBootPresented(presentationReady);
        }

        void Build(AuthoritativeSurface surface, bool presentationReady)
        {
            _rewardIcons.Clear();
            var background = _panel.GetComponent<Image>();
            background.color = DisplaySettings.HighContrast ? Tokens.BgPanelOpaque : Tokens.BgPanel;
            Skin.Apply(background, "frame.panel");
            if (_area != null)
            {
                // Retire raycasts and callbacks immediately, before deferred destruction.
                _area.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_area.gameObject);
            }
            _area = Ui.Node("Scroll", _panel);
            Ui.Stretch(_area, Tokens.Space4, Tokens.Space4, Tokens.Space4, Tokens.Space4);
            _body = Ui.ScrollV(_area, Tokens.Space3, out _);
            switch (surface)
            {
                case AuthoritativeSurface.SessionChallenge: BuildChallenge(); break;
                case AuthoritativeSurface.Boot: BuildBoot(presentationReady); break;
                case AuthoritativeSurface.Modal: BuildModal(); break;
                case AuthoritativeSurface.Focus: BuildFocus(); break;
            }
            if (surface != AuthoritativeSurface.SessionChallenge &&
                (surface != AuthoritativeSurface.Modal || _experience.DialogId != "reward_popup")) BuildIdentity();
        }

        void Label(string text, bool title = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            var label = Ui.Text(_body, title ? "Title" : "Text", text,
                title ? Tokens.TypeTitle : Tokens.TypeBody,
                title ? Tokens.TextPrimary : Tokens.TextSecondary,
                TextAnchor.UpperLeft, true, title ? FontStyle.Bold : FontStyle.Normal);
            Ui.Size(label, height: title ? Tokens.TypeTitle : Tokens.TypeBody);
        }

        UiButton Button(string text, string id, Action action, bool enabled = true, bool primary = false)
        {
            var expectedSurface = _surface;
            var button = Ui.Button(_body, primary ? ButtonKind.Primary : ButtonKind.Secondary, text, id,
                new Vector2(120, primary ? Tokens.TouchPrimary : Tokens.TouchMin));
            button.SetEnabled(enabled, enabled ? null : Loc.Get("ui.local_connection.working"));
            Ui.Size(button, flexW: 1);
            button.Clicked += () =>
            {
                if (button == null || !button.gameObject.activeInHierarchy || _surfaceNow() != expectedSurface) return;
                action();
                _key = null;
            };
            return button;
        }

        void ConnectionNotice()
        {
            var key = LocalConnectionPresenter.MessageKey(_ctx.GameState, _ctx.Bus.LocalBusy);
            if (key == null) return;
            Label(Loc.Get("ui.local_connection.title"));
            Label(Loc.Get(key));
            if (_ctx.GameState.Pending && key != "ui.local_connection.pending")
                Label(Loc.Get("ui.local_connection.pending_retained"));
        }

        void BuildBoot(bool presentationReady)
        {
            if (Skin.Sprite("logo.dravio") != null)
            {
                var logo = Ui.Skinned(_body, "Logo", "logo.dravio", Color.white);
                Ui.Size(logo, height: 96).preferredHeight = 96;
            }
            else Label("DRAVIO", true);
            float progress = _experience.CanvasBootProgress(presentationReady);
            var bar = Ui.Bar(_body, "BootProgress", Tokens.BrandPrimary, 18);
            Ui.Size(bar, height: 18);
            bar.Set(progress);
            Label(Fmt.Percent(progress * 100, Loc.Current));
            Label(BootPresenter.Tip(0, Loc.Current));
            ConnectionNotice();
            if (_ctx.Startup?.ShowBootRetry == true)
                Button(Loc.Get("ui.btn.retry"), "local.system.boot.retry", () => _ctx.Startup.RetryBoot(), !_ctx.Bus.LocalBusy, true);
        }

        void BuildChallenge()
        {
            var vm = SystemPresenter.View(SystemKind.TakeoverRequired, 0, Loc.Current, _ => "", _ctx.Bus.LocalBusy);
            Label(Loc.Get("ui.local_connection.takeover_required_title"), true);
            Label(Loc.Get("ui.local_connection.takeover_required_body"));
            if (_ctx.Bus.LocalBusy || _ctx.GameState.Pending || _ctx.GameState.StorageBlocked ||
                _ctx.GameState.ConnectionReason != LocalConnectionReason.None) ConnectionNotice();
            bool idle = !_ctx.Bus.LocalBusy;
            if (!_confirmTakeover)
            {
                Button(vm.Primary.LabelText, "local.system.takeover.begin", () => _confirmTakeover = true, idle, true);
                Button(vm.Secondary.LabelText, "local.system.takeover.quit", Exit, idle);
            }
            else
            {
                Button(Loc.Get("ui.btn.confirm"), "local.system.takeover.confirm", () =>
                {
                    if (_confirmTakeover && !_ctx.Bus.LocalBusy && _ctx.Startup?.BootChallenge == true)
                    {
                        _confirmTakeover = false;
                        _ctx.Bus.LocalAction(LocalOperation.ConfirmTakeover);
                    }
                }, idle, true);
                Button(Loc.Get("ui.btn.cancel"), "local.system.takeover.cancel", CancelTakeover, idle);
            }
        }

        void BuildModal()
        {
            string expected = _experience.DialogId;
            long version = _experience.DialogVersion;
            if (expected == "welcome_back")
            {
                Label(Loc.Get("ui.wb.title"), true);
                Label(_experience.WelcomeBody);
                Button(Loc.Get("ui.wb.home"), "local.system.welcome.home", () =>
                {
                    if (_experience.CloseModal(expected, version)) _experience.Home();
                }, primary: true);
            }
            else if (expected == "reward_popup")
            {
                BuildReward(_experience.DisplayReward);
                Button(Loc.Get("ui.btn.close"), "local.system.reward.dismiss",
                    () => _experience.CloseModal(expected, version), primary: true);
            }
            else if (expected == "exit_confirm")
            {
                Label(Loc.Get("ui.exit.title"), true);
                Label(Loc.Get("ui.exit.body"));
                Button(Loc.Get("ui.btn.stay"), "local.system.exit.stay",
                    () => _experience.CloseModal(expected, version), primary: true);
                Button(Loc.Get("ui.btn.quit"), "local.system.exit.quit", () =>
                {
                    if (_experience.CloseModal(expected, version)) Exit();
                });
            }
            ConnectionNotice();
        }

        void BuildFocus()
        {
            if (_experience.TryGetFocus(out var kind, out var id))
            {
                var snapshot = _ctx.GameState.Snapshot;
                if (kind == "building")
                {
                    var row = snapshot.Buildings.First(x => x.Id == id);
                    Label(Loc.Get("ui.auth_island.selected_building"), true);
                    Label(Loc.Format("ui.bld.title", ("name", AuthoritativeIslandPresentation.BuildingName(snapshot, row, Loc.Current)),
                        ("n", Fmt.Number(row.Level, NumberStyle.Full, Loc.Current))));
                }
                else if (kind == "dragon")
                {
                    var row = snapshot.ActiveDragons.First(x => x.Id == id);
                    Label(Loc.Get("ui.auth_island.selected_dragon"), true);
                    Label(AuthoritativeIslandPresentation.SpeciesName(snapshot, row.SpeciesId, Loc.Current));
                    Label(AuthoritativeIslandPresentation.Age(row.Age, Loc.Current) + " · " +
                        AuthoritativeIslandPresentation.Activity(row.Activity, Loc.Current));
                }
                else
                {
                    var row = snapshot.Jobs.First(x => x.Id == id);
                    Label(Loc.Get("ui.auth_island.selected_job"), true);
                    Label(AuthoritativeIslandPresentation.JobKind(row.Kind, Loc.Current));
                    Label(AuthoritativeIslandPresentation.JobTarget(snapshot, row, Loc.Current));
                    Label(AuthoritativeIslandPresentation.JobState(row.State, Loc.Current));
                }
                Button(Loc.Get("ui.btn.view"), "local.system.focus.open", () => _openSelection(kind, id), primary: true);
            }
            else Label(Loc.Get("ui.toast.focus_missing"), true);
            Button(Loc.Get("ui.wb.home"), "local.system.focus.home", _experience.Home);
        }

        void BuildIdentity()
        {
            string uid = _ctx.GameState.Snapshot?.Uid;
            var button = Ui.Button(_body, ButtonKind.Flat, Loc.Format("ui.boot.version",
                ("v", Application.version), ("id", LeaderPresenter.ShortUid(uid))), "local.system.identity");
            Ui.Size(button, flexW: 1);
            var hold = button.gameObject.AddComponent<AuthoritativeIdentityHold>();
            hold.Init(button, uid, () => _ctx.GameState.Snapshot?.Uid);
        }

        void Exit()
        {
            _experience.Quit();
            UnityEditor.EditorApplication.isPlaying = false;
        }

        public void Dispose()
        {
            if (Root == null) return;
            Root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(Root.gameObject);
        }
    }

    internal sealed class AuthoritativeIdentityHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        UiButton _button;
        string _uid;
        Func<string> _currentUid;
        double _since = -1;
        public void Init(UiButton button, string uid, Func<string> currentUid)
        { _button = button; _uid = uid; _currentUid = currentUid; }
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && !string.IsNullOrEmpty(_uid) && _currentUid() == _uid)
                _since = Time.realtimeSinceStartupAsDouble;
        }
        public void OnPointerUp(PointerEventData data) => _since = -1;
        public void OnPointerExit(PointerEventData data) => _since = -1;
        void OnDisable() => _since = -1;
        void OnApplicationFocus(bool focus) { if (!focus) _since = -1; }
        void Update()
        {
            if (_since < 0) return;
            if (_currentUid() != _uid) { _since = -1; return; }
            if (Time.realtimeSinceStartupAsDouble - _since < BootPresenter.HoldToCopySeconds) return;
            GUIUtility.systemCopyBuffer = _uid;
            _button.SetLabel(Loc.Get("ui.boot.copied"));
            _since = -1;
        }
    }
}
#endif
