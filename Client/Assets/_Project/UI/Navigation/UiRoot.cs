using System;
using System.Collections;
using System.Collections.Generic;
using Dravio.Core.Audio;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Screens;
using Dravio.UI.World;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio.UI.Navigation
{
    public enum ToastKind { Info, Success, Error }

    /// <summary>
    /// Canvas gốc với 6 lớp hiển thị H01 §1 và router: ScreenStack cho L3 (tối đa 2 lớp, màn thứ ba thay màn
    /// trên cùng), một panel L2, DialogQueue cho L4 (một hộp mỗi lúc), toast tối đa 2, banner mạng L5.
    /// </summary>
    public sealed class UiRoot : MonoBehaviour
    {
        public enum Layer { Scene = 0, Hud = 1, Panel = 2, Screen = 3, Dialog = 4, System = 5 }

        static readonly Dictionary<string, Type> Screens = new Dictionary<string, Type>
        {
            { "dragon_list", typeof(DragonListScreen) },
            { "dragon_profile", typeof(DragonProfileScreen) },
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            { "dragon_growth", typeof(DragonGrowthScreen) },
            { "campaign", typeof(CampaignScreen) },
            { "battle_history", typeof(BattleHistoryScreen) },
            { "island_core", typeof(IslandCoreScreen) },
#endif
            { "build_catalog", typeof(BuildCatalogScreen) },
            { "quest", typeof(QuestScreen) },
            { "mail", typeof(MailScreen) },
            { "bag", typeof(BagScreen) },
            { "settings", typeof(SettingsScreen) },
            { "pve", typeof(PveScreen) },
            { "pve_prep", typeof(PvePrepScreen) },
            { "hatch", typeof(HatchScreen) },
            { "breed", typeof(BreedScreen) },
            { "skills", typeof(SkillsScreen) },
            { "gear", typeof(GearScreen) },
            // Mã màn theo ui_screens.json; "gear" giữ cho deeplink cũ.
            { "gear_view", typeof(GearScreen) },
            { "genetics_view", typeof(PedigreeScreen) },
            { "craft", typeof(CraftScreen) },
            { "story", typeof(StoryScreen) },
            { "leader_profile", typeof(LeaderProfileScreen) },
            { "account_view", typeof(AccountScreen) },
            { "account_delete", typeof(AccountDeleteScreen) },
            { "legal", typeof(LegalScreen) },
            { "leader_create", typeof(LeaderCreateScreen) },
            { "battle_replay", typeof(BattleReplayScreen) },
            { "codex", typeof(CodexScreen) },
            { "progress", typeof(ProgressScreen) },
            { "world_map", typeof(WorldMapScreen) },
        };

        static readonly Dictionary<string, Type> Panels = new Dictionary<string, Type>
        {
            { "todo", typeof(TodoPanel) },
            { "building", typeof(BuildingPanel) },
            { "placement", typeof(PlacementView) },
            { "dragon_panel", typeof(DragonPanel) },
        };

        static readonly Dictionary<string, Func<GameContext, DialogSpec>> Dialogs = new Dictionary<string, Func<GameContext, DialogSpec>>
        {
            { "resource_ledger", ResourceLedger.Spec },
        };

        readonly RectTransform[] _layers = new RectTransform[6];
        readonly ScreenStack _stack = new ScreenStack();
        readonly Dictionary<DeepLink, ViewBase> _screenViews = new Dictionary<DeepLink, ViewBase>();
        readonly DialogQueue<DialogSpec> _dialogs = new DialogQueue<DialogSpec>();
        readonly ToastSlots<GameObject> _toasts = new ToastSlots<GameObject>();

        GameContext _ctx;
        IslandHud _hud;
        IslandScene _scene;
        RectTransform _sceneOverlay;
        BootScreen _boot;
        IslandWorld _world;
        ViewBase _panel;
        DialogView _dialogView;
        NetworkBanner _banner;
        ScreenBackdrop _backdrop;
        SystemOverlay _system;
        TutorialOverlay _tutorial;
        Coroutine _worldZoom;
        bool _openingWorld, _worldReturn;
        Vector3 _returnFocus;
        float _returnDistance;
        public bool WorldZooming => _worldZoom != null;
        float _tickTimer;
        /// <summary>Mốc mất mạng theo đồng hồ máy (không phải giờ máy chủ), cùng thang với NetworkBanner; -1 khi có mạng.</summary>
        float _offlineAt = -1;
        /// <summary>Người chơi đã đóng popup mạng: giữ dải mảnh, không bật popup lại cho tới khi có mạng hoặc họ chạm dải.</summary>
        bool _networkDismissed;
        float _dismissedRetry;
        int _dismissedAttempt;
        float _lastSeenTimer;
        /// <summary>S13 §3: welcome_back không hiện quá 1 lần mỗi lần mở app.</summary>
        static bool _welcomeChecked;
        const string LastSeenKey = "dravio.last_seen.";

        public RectTransform LayerRoot(Layer l) => _layers[(int)l];

        static readonly List<RaycastResult> CoverHits = new List<RaycastResult>();
        PointerEventData _coverProbe;

        /// <summary>
        /// Điểm màn hình đang nằm dưới một khối HUD (L1) hay panel (L2) nhận chạm: nhãn cảnh ở đó bị ẩn để không
        /// lấp ló sau ô tài nguyên, thẻ hành trình, thanh thợ…
        /// </summary>
        public bool CoversScene(Vector2 screenPoint)
        {
            if (_coverProbe == null) _coverProbe = new PointerEventData(EventSystem.current);
            _coverProbe.position = screenPoint;
            for (int i = (int)Layer.Hud; i <= (int)Layer.Panel; i++)
            {
                var layer = _layers[i];
                if (layer == null || !layer.gameObject.activeInHierarchy) continue;
                // Chạy mỗi khung cho từng nhãn; GetComponent hụt thì Editor cấp phát, TryGetComponent thì không.
                if (!layer.TryGetComponent<GraphicRaycaster>(out var ray)) continue;
                CoverHits.Clear();
                ray.Raycast(_coverProbe, CoverHits);
                if (CoverHits.Count > 0) return true;
            }
            return false;
        }
        public int StackDepth => _stack.Count;
        public IReadOnlyList<DeepLink> Stack => _stack.Items;
        public string OpenPanelId => _panel != null ? _panel.Link.ScreenId : null;
        public DeepLink OpenPanelLink => _panel != null ? _panel.Link : null;
        public IslandWorld World => _world;
        public DialogSpec CurrentDialog => _dialogs.Current;
        /// <summary>Màn hệ thống L5 đang phủ (null nếu không có).</summary>
        public SystemKind? SystemShown => _system != null ? _system.Kind : (SystemKind?)null;

        public static UiRoot Create(GameContext ctx)
        {
            var go = new GameObject("UiRoot", typeof(RectTransform));
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            // Khung tham chiếu 768 × 432 dp (H01), ngang khóa; Expand theo tỷ lệ màn thật (CanvasFit).
            CanvasFit.Apply(scaler);
            go.AddComponent<GraphicRaycaster>();
            var root = go.AddComponent<UiRoot>();
            root._ctx = ctx;
            ctx.Root = root;
            UiButton.ShowDisabledReason = reason =>
            {
                if (!string.IsNullOrEmpty(reason)) root.Toast(reason, ToastKind.Info);
            };
            root.BuildLayers();
            root.BuildScene();
            root.BuildHud();
            root._tutorial = TutorialOverlay.Create(root._layers[(int)Layer.Dialog], ctx);
            UiDisplayCamera.Attach(root.transform);
            ctx.State.Changed += root.OnStateChanged;
            Loc.Changed += root.OnLangChanged;
            return root;
        }

        void OnDestroy()
        {
            AudioDirector.Track = MusicTrack.None;
            if (_world != null) Destroy(_world.gameObject);
            if (_ctx != null) _ctx.State.Changed -= OnStateChanged;
            Loc.Changed -= OnLangChanged;
        }

        void BuildLayers()
        {
            var rt = (RectTransform)transform;
            for (int i = 0; i < _layers.Length; i++)
            {
                var layer = Ui.Node("Layer" + i + "_" + (Layer)i, rt);
                Ui.Stretch(layer);
                // Canvas độc lập: thay đổi HUD/toast không rebuild batch của các lớp khác.
                // Thứ tự vẽ và raycast đồng nhất với L0–L5, không phụ thuộc sibling.
                var canvas = layer.gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 10 + i;
                layer.gameObject.AddComponent<GraphicRaycaster>();
                _layers[i] = layer;
            }
            _sceneOverlay = SceneBackdrop.Build(_layers[(int)Layer.Scene]);
            _backdrop = ScreenBackdrop.Create(_layers[(int)Layer.Panel]);
            _banner = NetworkBanner.Create(_layers[(int)Layer.System]);
            _banner.Tapped += ReopenNetwork;
        }

        void BuildScene()
        {
            _world = IslandWorld.Create();
            _world.DayNight.Bind(_ctx.Rules.DayNight, () => _ctx.Now);
            _world.Camera.Tapped += OnSceneTap;
            _world.Camera.CanEnterWorld = CanZoomToWorld;
            _world.Camera.WorldZoomRequested += () => Open("world_map");
            _scene = _sceneOverlay.gameObject.AddComponent<IslandScene>();
            _scene.Attach(_world);
            _scene.Init(_ctx, DeepLink.Parse("island"));
            if (_ctx.Campaign) IslandCoreEffects.Attach(_world, _ctx);
        }

        /// <summary>
        /// Chạm cảnh (UX10 §2, H03 §1, H04 §2): chạm rồng mở panel rồng (không xét ở mức toàn đảo); chạm công trình
        /// mở panel công trình (không gọi mạng); chạm nền ở mức toàn đảo thì zoom vào vùng đó; chạm nền ở mức vừa/gần
        /// thì đóng panel L2 (H01 §1). Đang đặt công trình thì cảnh thuộc về chế độ đặt.
        /// </summary>
        void OnSceneTap(Vector2 screen)
        {
            if (_stack.Count > 0 || _dialogs.Current != null || WorldZooming || _system != null || _boot != null) return;
            if (OpenPanelId == "placement") return;
            if (!_world.Camera.Overview)
            {
                // Chạm thủ lĩnh: quay mặt về camera, vẫy tay và mở hồ sơ (AN06 §2.1, UX03 §10).
                if (_world.PickLeader(screen))
                {
                    _world.Leader.Wave();
                    Open("leader_profile");
                    return;
                }
                string dragon = _world.PickDragon(screen);
                if (dragon != null)
                {
                    _world.Greet(dragon);
                    Open("dragon_panel?id=" + dragon);
                    return;
                }
            }
            string id = _world.Pick(screen);
            if (id != null)
            {
                Open("building?id=" + id);
                return;
            }
            if (_world.Camera.Overview && _world.Camera.Ground(screen, out var p))
            {
                _world.Camera.MoveTo(p, IslandCamera.MidDistance);
                return;
            }
            ClosePanel();
        }

        void BuildHud()
        {
            var safe = SafeLayer(Layer.Hud, "Safe");
            _hud = safe.gameObject.AddComponent<IslandHud>();
            _hud.Init(_ctx, DeepLink.Parse("island"));
        }

        /// <summary>Vùng an toàn bên trong một lớp: nút và chữ nằm trong, nền vẫn tràn viền.</summary>
        public RectTransform SafeLayer(Layer layer, string name)
        {
            var safe = Ui.Node(name, _layers[(int)layer]);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return safe;
        }

        // ── Điều hướng ─────────────────────────────────────────────────────────────

        public void Open(string link)
        {
            DeepLink parsed;
            try { parsed = DeepLink.Parse(link); }
            catch (ArgumentException) { Toast(Loc.Get("ui.toast.focus_missing"), ToastKind.Info); return; }
            catch (FormatException) { Toast(Loc.Get("ui.toast.focus_missing"), ToastKind.Info); return; }
            Open(parsed);
        }

        bool WorldAvailable => _ctx.Campaign
            ? _ctx.GameState == null && WorldMapPresenter.Available(_ctx.State)
            : WorldCatalog.PreviewEnabled && _ctx.State.Account.TutorialDone;
        bool CanZoomToWorld() => WorldAvailable && _stack.Count == 0 && !WorldZooming &&
            _dialogs.Current == null && _system == null && _boot == null && OpenPanelId != "placement";

        void BeginWorldZoom(DeepLink link)
        {
            if (!CanZoomToWorld()) return;
            ClosePanel();
            var camera = _world.Camera;
            _returnFocus = camera.Focus;
            _returnDistance = Mathf.Min(camera.Distance, IslandCamera.MidDistance);
            _worldReturn = true;
            camera.InputEnabled = false;
            float half = BuildingCatalog.IslandSize * 0.5f;
            camera.MoveTo(new Vector3(half, 0, half), IslandCamera.FarDistance, DisplaySettings.ReducedMotion);
            // Reduced-motion route does not wait for a camera animation.
            if (!camera.IsAnimating) { CompleteWorldZoom(link); return; }
            _worldZoom = StartCoroutine(FinishWorldZoom(link));
        }

        IEnumerator FinishWorldZoom(DeepLink link)
        {
            // Yield first so _worldZoom has been assigned before completion.
            yield return null;
            while (_world.Camera.IsAnimating && WorldAvailable && _dialogs.Current == null &&
                _system == null && _boot == null && _stack.Count == 0) yield return null;
            _worldZoom = null;
            if (!CanZoomToWorld()) { RestoreIslandCamera(); yield break; }
            CompleteWorldZoom(link);
        }

        void CompleteWorldZoom(DeepLink link)
        {
            _openingWorld = true;
            try { Open(link); }
            finally { _openingWorld = false; }
        }

        void RestoreIslandCamera()
        {
            if (_world == null || _world.Camera == null) return;
            if (_worldReturn)
            {
                _worldReturn = false;
                _world.Camera.MoveTo(_returnFocus, _returnDistance, DisplaySettings.ReducedMotion);
            }
            // System/boot overlays consume input themselves; do not strand
            // the island camera disabled after those overlays close.
            _world.Camera.InputEnabled = _stack.Count == 0;
        }

        void CancelWorldZoom()
        {
            if (_worldZoom == null) return;
            StopCoroutine(_worldZoom);
            _worldZoom = null;
            RestoreIslandCamera();
        }

        public void Open(DeepLink link)
        {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            bool storm = link.ScreenId == "battle_replay" && link.Args.ContainsKey("storm");
            if (link.ScreenId == "island_core" || storm)
            {
                if (!_ctx.Campaign || _ctx.GameState != null || _ctx.State?.Account?.TutorialDone != true ||
                    !_ctx.State.Core.Enabled) return;
                if (storm && (link.Args.ContainsKey("flight") || link.Args.ContainsKey("record") ||
                    _ctx.State.Core.LastBattle == null || link.Arg("storm") != _ctx.State.Core.LastId)) return;
            }
            if (link.ScreenId == "battle_replay" && link.Args.ContainsKey("flight") &&
                (!_ctx.Campaign || !WorldAvailable || link.Args.ContainsKey("record"))) return;
            if ((link.ScreenId == "campaign" || link.ScreenId == "battle_history" ||
                ((link.ScreenId == "battle_replay" || link.ScreenId == "pve_prep") && link.Arg("record") != null)) &&
                (!_ctx.Campaign || _ctx.GameState != null ||
                _ctx.State?.Account?.TutorialDone != true)) return;
            if (_ctx.Campaign && (link.ScreenId == "account_view" ||
                link.ScreenId == "system" || link.ScreenId == "boot")) return;
            if (link.ScreenId == "dragon_growth" && (_ctx.GameState != null ||
                _ctx.State?.Dragon(link.Arg("id")) == null || !_ctx.State.Account.TutorialDone))
            {
                Toast(Loc.Get("ui.toast.focus_missing"), ToastKind.Info);
                return;
            }
#endif
            if (link.ScreenId == "world_map")
            {
                // Only the server can open expeditions in a campaign, including via deep links.
                if (!WorldAvailable) return;
                if (!_openingWorld && _stack.Count == 0)
                {
                    BeginWorldZoom(link);
                    return;
                }
            }
            else CancelWorldZoom();
            // Mở thử màn hệ thống từ deeplink dev: system?kind=maintenance&end=<giây unix>.
            if (link.ScreenId == "system")
            {
                if (link.Arg("kind") != null && SystemPresenter.Ids.TryGetValue(link.Arg("kind"), out var kind))
                    ShowSystem(kind, long.TryParse(link.Arg("end"), out var end) ? end : 0);
                return;
            }
            // Dev: chạy lại màn khởi động S01 (bước giả; tắt mạng giả để thấy Thử lại).
            if (link.ScreenId == "boot")
            {
                ShowBoot(null);
                return;
            }
            // Dev: hộp lỗi trận sync_error?code=BATTLE_ABORTED | BATTLE_BUSY.
            if (link.ScreenId == "sync_error")
            {
                if (SystemPresenter.IsSyncModal(link.Arg("code"))) ShowSyncError(link.Arg("code"));
                return;
            }
            // island?focus=building:BLD_008 | job:<id> | dragon:<id>: về đảo rồi mở panel của đích (H01 §6).
            if (link.ScreenId == "island")
            {
                if (_system != null || _boot != null) return;
                CloseAllScreens();
                ClosePanel();
                string target = IslandPresenter.FocusLink(_ctx.State, link.Arg("focus"));
                if (target == null) Toast(Loc.Get("ui.toast.focus_missing"), ToastKind.Info);
                else if (target.Length > 0) Open(target);
                return;
            }
            if (Dialogs.TryGetValue(link.ScreenId, out var dialog))
            {
                ShowDialog(dialog(_ctx));
                return;
            }
            if (Panels.TryGetValue(link.ScreenId, out var panelType))
            {
                OpenPanel(link, panelType);
                return;
            }
            if (!Screens.TryGetValue(link.ScreenId, out var screenType))
            {
                // H01 §6 luật 1: đích chưa có/tắt → giữ màn hiện tại + toast lý do, không mở màn trống.
                Toast(Loc.Get("ui.toast.not_built"), ToastKind.Info);
                return;
            }
            // Chạm liên tiếp cùng đích không dựng lại màn hoặc làm mất vị trí cuộn.
            if (SameDestination(_stack.Top, link)) return;
            ClosePanel(); // H01 §6 luật 3: mở màn L3 từ đảo thì đóng panel L2.
            var change = _stack.Open(link);
            foreach (var removed in change.Removed) DestroyScreen(removed);
            CreateScreen(change.Top, screenType);
            ShowOnlyTopScreen();
            Sound(SfxCue.PanelOpen);
            FadeIn(_screenViews[change.Top].gameObject, Tokens.MotionScreen, 0.75f);
        }

        static bool SameDestination(DeepLink a, DeepLink b)
        {
            if (a == null || b == null || a.ScreenId != b.ScreenId || a.Args.Count != b.Args.Count) return false;
            foreach (var arg in a.Args)
                if (!b.Args.TryGetValue(arg.Key, out var value) || value != arg.Value) return false;
            return true;
        }

        // Fade không giữ input, không đổi vùng chạm và dùng thời gian thực (kể cả khi game pause).
        void FadeIn(GameObject host, float duration, float initialAlpha = 0f)
        {
            if (host == null || !host.activeInHierarchy || duration <= 0f) return;
            if (DisplaySettings.ReducedMotion && duration <= Tokens.MotionPanel) return;
            var group = host.GetComponent<CanvasGroup>();
            if (group == null) group = host.AddComponent<CanvasGroup>();
            // Run screen/panel fades on their own view so hiding a view cancels its old fade.
            var view = host.GetComponent<ViewBase>();
            if (view != null) view.StartCoroutine(Fade(group, initialAlpha, 1f, duration));
            else StartCoroutine(Fade(group, initialAlpha, 1f, duration));
        }

        IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            group.alpha = from;
            bool longMotion = duration > Tokens.MotionPanel;
            if (DisplaySettings.ReducedMotion && longMotion) duration = 0.1f;
            float elapsed = 0f;
            while (group != null && group.gameObject.activeInHierarchy && elapsed < duration)
            {
                yield return null;
                if (group == null || !group.gameObject.activeInHierarchy) yield break;
                if (DisplaySettings.ReducedMotion)
                {
                    if (!longMotion) break;
                    duration = Mathf.Min(duration, 0.1f);
                }
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Lerp(from, to, t * (2f - t));
            }
            if (group != null) group.alpha = to;
        }

        void CreateScreen(DeepLink link, Type type)
        {
            var host = Ui.Node("Screen_" + link.ScreenId, _layers[(int)Layer.Screen]);
            Ui.Stretch(host);
            var view = (ViewBase)host.gameObject.AddComponent(type);
            _screenViews[link] = view;
            view.Init(_ctx, link);
        }

        void DestroyScreen(DeepLink link)
        {
            if (_screenViews.TryGetValue(link, out var v) && v != null)
            {
                v.gameObject.SetActive(false); // Destroy cuối frame: không để màn cũ nhận chạm.
                Destroy(v.gameObject);
            }
            _screenViews.Remove(link);
        }

        void ShowOnlyTopScreen()
        {
            foreach (var kv in _screenViews)
            {
                bool show = kv.Key == _stack.Top;
                bool wasActive = kv.Value.gameObject.activeSelf;
                kv.Value.gameObject.SetActive(show);
                if (show && !wasActive) FadeIn(kv.Value.gameObject, Tokens.MotionScreen, 0.75f);
            }
            // Camera 3D/HUD phía sau màn toàn phần không cần vẽ (C-06). Nhãn cảnh (L0) cũng ẩn: ngoài đảo chỉ còn màn.
            // Trước khi tắt cảnh thì chụp đảo một khung làm nền mờ sau cửa sổ.
            if (_stack.Count == 0) _backdrop.Release();
            else if (_world != null && _world.Camera != null && _world.SceneVisible) _backdrop.Capture(_world.Camera.Cam);
            _backdrop.gameObject.SetActive(_stack.Count > 0);
            _layers[(int)Layer.Hud].gameObject.SetActive(_stack.Count == 0);
            bool returning = _stack.Count == 0 && !_layers[(int)Layer.Scene].gameObject.activeSelf;
            _layers[(int)Layer.Scene].gameObject.SetActive(_stack.Count == 0);
            if (_world != null && _world.Camera != null)
            {
                _world.SetSceneVisible(_stack.Count == 0);
                if (_stack.Count == 0) RestoreIslandCamera();
                else _world.Camera.InputEnabled = false;
            }
            if (returning && _scene != null) _scene.Refresh();
        }

        void OpenPanel(DeepLink link, Type type)
        {
            if (_stack.Count > 0) return; // Panel L2 chỉ mở từ đảo.
            if (link.ScreenId != "placement" && SameDestination(OpenPanelLink, link)) return;
            ClosePanel();
            var host = SafeLayer(Layer.Panel, "Panel_" + link.ScreenId);
            // Chế độ đặt đè lên L1: ẩn HUD (S24 §2.1).
            if (link.ScreenId == "placement") _layers[(int)Layer.Hud].gameObject.SetActive(false);
            _panel = (ViewBase)host.gameObject.AddComponent(type);
            _panel.Init(_ctx, link);
            if (_panel == null) return; // Invalid target can close itself during Refresh.
            Sound(SfxCue.PanelOpen);
            if (_hud != null) _hud.SetDetailFocus(link.ScreenId == "building" || link.ScreenId == "dragon_panel" || link.ScreenId == "todo");
            FadeIn(host.gameObject, Tokens.MotionPanel, 0.55f);
            if (_scene != null) _scene.Refresh(); // viền chọn công trình đang mở
            if (link.ScreenId == "building" && _world != null) _world.Focus(link.Arg("id"));
            if (link.ScreenId == "dragon_panel" && _world != null) _world.FocusDragon(link.Arg("id"));
        }

        public void ClosePanel()
        {
            if (_panel == null) return;
            _panel.gameObject.SetActive(false);
            Destroy(_panel.gameObject);
            _panel = null;
            Sound(SfxCue.PanelClose);
            if (_hud != null) _hud.SetDetailFocus(false);
            if (_stack.Count == 0) _layers[(int)Layer.Hud].gameObject.SetActive(true);
            if (_scene != null) _scene.Refresh();
        }

        /// <summary>Back hệ thống theo H01 §1: L5 không làm gì; L4 đóng hộp; L3 pop; L2 đóng; L1 hỏi thoát.</summary>
        public void Back()
        {
            var target = BackPolicy.Decide(_system != null || _boot != null,
                _dialogs.Current != null, _dialogs.Current?.Closable == true, _stack.Count, _panel != null);
            if (target == BackTarget.Blocked)
            {
                // Popup mạng có nút Đóng nên Back đóng nó; các màn hệ thống khác vẫn chặn Back.
                if (_boot == null && _system != null && SystemPresenter.IsNetwork(_system.Kind)) DismissSystem();
                return;
            }
            if (target == BackTarget.Dialog)
            {
                if (_dialogs.Current.OnBack == null || !_dialogs.Current.OnBack()) CloseDialog();
                return;
            }
            if (WorldZooming) { CancelWorldZoom(); return; }
            if (target == BackTarget.Screen)
            {
                var top = _screenViews.TryGetValue(_stack.Top, out var v) ? v : null;
                if (top != null && top.OnBack()) return;
                DestroyScreen(_stack.Pop());
                Sound(SfxCue.PanelClose);
                ShowOnlyTopScreen();
                return;
            }
            if (target == BackTarget.Panel)
            {
                ClosePanel();
                return;
            }
            ShowDialog(new DialogSpec
            {
                Id = "exit_confirm",
                Title = Loc.Get("ui.exit.title"),
                Body = Loc.Get("ui.exit.body"),
                // S63: Ở lại là nút chính (64), Thoát là nút phụ (48).
                PrimaryLabel = Loc.Get("ui.btn.stay"),
                SecondaryLabel = Loc.Get("ui.btn.quit"),
                OnSecondary = Application.Quit,
            });
        }

        public void CloseAllScreens()
        {
            CancelWorldZoom();
            if (_stack.Count > 0) Sound(SfxCue.PanelClose);
            foreach (var l in _stack.Clear()) DestroyScreen(l);
            ShowOnlyTopScreen();
        }

        // ── Màn hệ thống và welcome_back ──────────────────────────────────────────

        /// <summary>Màn khởi động S01 trên lớp hệ thống; xong thì mờ đi rồi gọi <paramref name="onDone"/>.</summary>
        public void ShowBoot(Action onDone)
        {
            if (_boot != null) return;
            // S01 xử lý lỗi mạng ngay trên màn; S11 chỉ dành cho phiên đã vào game.
            if (_system != null && SystemPresenter.IsNetwork(_system.Kind)) HideSystem();
            _offlineAt = -1;
            _boot = BootScreen.Create(_layers[(int)Layer.System], _ctx, () =>
            {
                _boot = null;
                onDone?.Invoke();
            });
            var dev = _layers[(int)Layer.System].Find("DevSafe");
            if (dev != null) dev.SetAsLastSibling();
        }

        public bool Booting => _boot != null;

        public void ShowSystem(SystemKind kind, long maintenanceEndAt = 0)
        {
            // Lượt thử nền thất bại không bật lại popup mà người chơi vừa đóng.
            if (_networkDismissed && !_ctx.State.Online && SystemPresenter.Dismissible(kind)) return;
            if (_system != null)
            {
                if (_system.Kind == kind) return;
                Destroy(_system.gameObject);
            }
            _system = SystemOverlay.Create(_layers[(int)Layer.System], _ctx, kind, maintenanceEndAt);
            // Thanh dev (bật/tắt mạng giả) phải nổi trên màn hệ thống, nếu không sẽ kẹt ở màn mất kết nối.
            var dev = _layers[(int)Layer.System].Find("DevSafe");
            if (dev != null) dev.SetAsLastSibling();
            _banner.Suppressed = true;
            FadeIn(_system.gameObject, Tokens.MotionPanel, 0.55f);
        }

        /// <summary>Đang nối lại chưa phải lỗi cuối: CommandBus vẫn được tự thử như khi không có màn nào.</summary>
        public bool AwaitingReconnect => _system == null || _system.Kind == SystemKind.Reconnecting;

        /// <summary>Nút Đóng của popup mạng và bảo trì: về đảo, dải mảnh ở mép trên giữ trạng thái, game vẫn tự thử lại.</summary>
        public void DismissSystem()
        {
            if (_system == null || !SystemPresenter.Dismissible(_system.Kind)) return;
            RemoveSystem();
            _networkDismissed = !_ctx.State.Online;
            _dismissedRetry = 0;
            _dismissedAttempt = 0;
        }

        void ReopenNetwork()
        {
            if (_ctx.State.Online || _system != null || _boot != null) return;
            _networkDismissed = false;
            TrackNetwork();
        }

        void RemoveSystem()
        {
            _system.gameObject.SetActive(false);
            Destroy(_system.gameObject);
            _system = null;
            _banner.Suppressed = false;
        }

        /// <summary>BATTLE_BUSY / BATTLE_ABORTED (error_catalog modal_confirm): hộp một nút "Đồng bộ lại", khác hộp thua trận.</summary>
        public void ShowSyncError(string code)
        {
            var ctx = _ctx;
            ShowDialog(new DialogSpec
            {
                Id = "sync_error",
                Priority = DialogPriority.Critical,
                Title = Loc.Get("ui.sync_error.title." + code),
                Body = PlayerError.Text(code),
                PrimaryLabel = Loc.Get("error." + code + ".cta"),
                OnPrimary = () => ctx.Bus.Resync(),
                Closable = false,
            });
        }

        public void HideSystem()
        {
            if (_system == null) return;
            RemoveSystem();
            if (!_ctx.State.Online) _offlineAt = Time.unscaledTime; // Gỡ khi vẫn mất mạng: đếm lại từ đầu.
        }

        long LastSeen
        {
            get => long.TryParse(PlayerPrefs.GetString(LastSeenKey + _ctx.Uid, ""), out var v) ? v : 0;
            set
            {
                if (_ctx.Campaign) return; // The campaign server supplies the previous visit.
                // Only stage the value. PlayerPrefs.Save() writes the whole prefs file
                // synchronously; on slow eMMC phones a save every 30 s during play is a
                // visible hitch and counts toward ANR. Persist on pause/quit instead.
                PlayerPrefs.SetString(LastSeenKey + _ctx.Uid, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        /// <summary>Gọi một lần sau khi đảo dựng xong (Bootstrap), trước thẻ nhắc liên kết.</summary>
        public void CheckWelcomeBack()
        {
            if (_welcomeChecked) return;
            _welcomeChecked = true;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_ctx.Campaign)
            {
                if (_ctx.State.Account.TutorialDone && _ctx.LastVisitAt > 0) ShowWelcomeBack(_ctx.LastVisitAt);
                return;
            }
#endif
            long last = LastSeen;
            LastSeen = _ctx.Now;
            ShowWelcomeBack(last);
        }

        /// <summary>S13: hộp L4 rộng 520 dp; trả false khi vắng chưa đủ 4 giờ hoặc không có dòng nào.</summary>
        public bool ShowWelcomeBack(long lastSeen)
        {
            string summary = null;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_ctx.Campaign) summary = CampaignScreen.SinceLastVisit(_ctx);
#endif
            var vm = SystemPresenter.WelcomeBack(_ctx.State, _ctx.Now, lastSeen, Loc.Current, _ctx.Rules, summary);
            if (vm == null) return false;
            var ctx = _ctx;
            ShowDialog(new DialogSpec
            {
                Id = "welcome_back",
                Priority = DialogPriority.Notice,
                Title = vm.TitleText,
                Width = 520,
                PrimaryLabel = vm.Primary.LabelText,
                OnPrimary = () => ActionBinder.Run(ctx, vm.Primary),
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                SecondaryLabel = ctx.Campaign ? Loc.Get("ui.campaign.home") : null,
                OnSecondary = () => ctx.Root.Open("campaign"),
#endif
                BuildBody = (body, c) =>
                {
                    foreach (var line in vm.Lines)
                    {
                        var row = Ui.Panel(body, line.UxId, Tokens.RadiusM);
                        row.color = Tokens.BgRaised;
                        Ui.Size(row, null, 72);
                        UxId.Tag(row.gameObject, line.UxId);
                        var t = Ui.Text(row.rectTransform, "Text", line.Text, Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                        Ui.Stretch(t.rectTransform, 16, 16, 0, 0);
                    }
                },
            });
            return true;
        }

        /// <summary>
        /// Hai tầng: mất mạng dưới 3 giây chỉ có chấm nhỏ ở góc (NetworkBanner); từ 3 giây hiện Đang nối lại; từ 30 giây đổi
        /// thành Mất kết nối. Mạng về thì popup tự đóng.
        /// </summary>
        void TrackNetwork()
        {
            if (_ctx.State.Online)
            {
                _offlineAt = -1;
                _networkDismissed = false;
                if (_system != null && SystemPresenter.IsNetwork(_system.Kind)) HideSystem();
                return;
            }
            if (Booting)
            {
                _offlineAt = -1;
                return;
            }
            if (_offlineAt < 0) _offlineAt = Time.unscaledTime;
            if (_networkDismissed)
            {
                if (!_ctx.Campaign || _ctx.CampaignBusy) return;
                _dismissedRetry += 1f;
                if (_dismissedRetry < SystemPresenter.RetryDelay(_dismissedAttempt)) return;
                _dismissedRetry = 0;
                _dismissedAttempt++;
                _ctx.Bus.Resync();
                return;
            }
            var popup = SystemPresenter.NetworkPopup(false, (long)(Time.unscaledTime - _offlineAt));
            if (popup != null && AwaitingReconnect) ShowSystem(popup.Value);
        }

        void TrackSystem()
        {
            TrackNetwork();
            _lastSeenTimer += 1f;
            if (_lastSeenTimer >= 30f)
            {
                _lastSeenTimer = 0;
                LastSeen = _ctx.Now;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused || _ctx == null) return;
            LastSeen = _ctx.Now;
            PlayerPrefs.Save();
        }

        void OnApplicationQuit()
        {
            if (_ctx == null) return;
            LastSeen = _ctx.Now;
            PlayerPrefs.Save();
        }

        // ── Hộp thoại và toast ────────────────────────────────────────────────────

        public void ShowDialog(DialogSpec spec)
        {
            if (_dialogs.Enqueue(spec, spec.Priority)) PresentDialog(spec);
        }

        // A callback from a retired dialog must not dismiss the next queued dialog.
        public bool CloseDialog(DialogSpec expected)
        {
            if (!ReferenceEquals(expected, _dialogs.Current)) return false;
            CloseDialog();
            return true;
        }

        public void CloseDialog()
        {
            if (_dialogView != null)
            {
                Sound(SfxCue.PanelClose);
                _dialogView.gameObject.SetActive(false);
                Destroy(_dialogView.gameObject);
            }
            _dialogView = null;
            var next = _dialogs.CloseCurrent();
            if (next != null) PresentDialog(next);
        }

        void PresentDialog(DialogSpec spec)
        {
            Sound(SfxCue.PanelOpen);
            _dialogView = DialogView.Create(_layers[(int)Layer.Dialog], spec, this, _ctx);
            FadeIn(_dialogView.gameObject, Tokens.MotionPanel, 0.55f);
        }

        /// <summary>Visual feedback only, invoked after the authoritative collection receipt is applied.</summary>
        public void PlayHarvest(string buildingId, string resourceId, long amount)
        {
            if (_hud == null || !_hud.isActiveAndEnabled || _world == null || _system != null || _boot != null ||
                DisplaySettings.ReducedMotion || _world.Camera == null || _world.Camera.Cam == null) return;
            if (amount <= 0) return;
            var top = _world.TopOf(buildingId);
            if (!top.HasValue) { _hud.PulseResource(resourceId); return; }
            var point = _world.Camera.Cam.WorldToScreenPoint(top.Value);
            if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height)
            {
                _hud.PulseResource(resourceId);
                return;
            }
            _hud.PlayHarvest(point, resourceId, amount);
        }

        /// <summary>Tim và rồng vui trên đảo, chỉ sau receipt cho ăn đã xác nhận. Trả về số rồng có hiệu ứng.</summary>
        public int PlayFed(System.Collections.Generic.IEnumerable<string> dragonIds)
        {
            if (_world == null || _system != null || _boot != null || DisplaySettings.ReducedMotion || dragonIds == null) return 0;
            int n = 0;
            foreach (var id in dragonIds)
                if (id != null && _world.Fed(id)) n++;
            return n;
        }

        public void Toast(string text, ToastKind kind)
        {
            // Toast trên L5 phải nổi trên cả màn boot (vd. sao chép mã người chơi) và màn hệ thống.
            var go = ToastView.Create(_layers[(int)(_system != null || Booting ? Layer.System : Layer.Dialog)], text, kind);
            var evicted = _toasts.Add(go);
            if (evicted != null)
            {
                evicted.SetActive(false);
                Destroy(evicted);
            }
            FadeIn(go, Tokens.ToastIn);
            LayoutToasts();
            StartCoroutine(ExpireToast(go));
        }

        IEnumerator ExpireToast(GameObject go)
        {
            yield return new WaitForSecondsRealtime(Tokens.ToastIn + Tokens.ToastHold);
            if (go == null || !go.activeInHierarchy) yield break;
            var group = go.GetComponent<CanvasGroup>();
            if (!DisplaySettings.ReducedMotion && group != null)
                yield return Fade(group, group.alpha, 0f, Tokens.ToastOut);
            if (go == null || !go.activeInHierarchy) yield break;
            _toasts.Remove(go);
            Destroy(go);
            LayoutToasts();
        }

        void LayoutToasts()
        {
            // Toast mới ở dưới, toast cũ bị đẩy lên (C-17).
            var visible = _toasts.Visible;
            for (int i = 0; i < visible.Count; i++)
            {
                var rt = (RectTransform)visible[i].transform;
                int fromNewest = visible.Count - 1 - i;
                rt.anchoredPosition = new Vector2(0, -Tokens.HudMargin - fromNewest * (rt.sizeDelta.y + Tokens.Space2));
            }
        }

        // ── Cập nhật ──────────────────────────────────────────────────────────────

        void Update()
        {
            if (_ctx == null) return; // Domain vừa nạp lại khi đang Play; BootstrapHost sẽ dựng lại UI.
            if (Input.GetKeyDown(KeyCode.Escape) && !RealmPanel.DismissInput()) Back(); // Nút Back Android = Escape.

            _tickTimer += Time.unscaledDeltaTime;
            if (_tickTimer < 1f) return;
            _tickTimer = 0f;
            PickMusic();
            TrackSystem();
            if (_banner != null) _banner.Tick();
            if (_system != null) _system.Refresh();
            // Màn toàn phần (trận đấu…) che kín đảo: khỏi dựng lại nhãn và công trình mỗi giây, lúc về đảo mới làm mới.
            if (_scene != null && _scene.isActiveAndEnabled) _scene.Tick();
            if (_hud != null && _hud.isActiveAndEnabled) _hud.Tick();
            if (_panel != null) _panel.Tick();
            if (_stack.Top != null && _screenViews.TryGetValue(_stack.Top, out var top)) top.Tick();
        }

        void OnStateChanged()
        {
            _banner.Set(_ctx.State.Online, _ctx.State.Syncing);
            // Bắt mốc ngay lúc rớt mạng để popup và chấm góc tính cùng một đồng hồ.
            if (_ctx.State.Online)
            {
                _offlineAt = -1;
                _networkDismissed = false;
            }
            else if (_offlineAt < 0 && !Booting) _offlineAt = Time.unscaledTime;
            if (_scene != null) _scene.Refresh();
            if (_hud != null) _hud.Refresh();
            if (_panel != null) _panel.Refresh();
            foreach (var v in _screenViews.Values) v.Refresh();
            if (_dialogView != null) _dialogView.Refresh(_ctx);
        }

        void OnLangChanged(Lang _)
        {
            RebuildAll();
            if (_system != null) _system.Refresh();
        }

        /// <summary>Dựng lại toàn bộ (đổi ngôn ngữ, phóng chữ, tương phản cao); giữ ngăn xếp màn đang mở.</summary>
        public void RebuildAll()
        {
            _rebuilding = true;
            try { Rebuild(); }
            finally { _rebuilding = false; }
        }

        bool _rebuilding;

        /// <summary>Dựng lại do đổi cài đặt không phải là người chơi mở hay đóng bảng nên không kêu.</summary>
        void Sound(SfxCue cue)
        {
            if (!_rebuilding) Sfx.Play(cue);
        }

        void PickMusic()
        {
            bool battle = _stack.Top?.ScreenId == "battle_replay";
            bool night = _world != null && _world.DayNight != null && _world.DayNight.Level > 0.5f;
            AudioDirector.Track = battle ? MusicTrack.Battle : night ? MusicTrack.IslandNight : MusicTrack.IslandDay;
        }

        void Rebuild()
        {
            // Cỡ giao diện có thể vừa đổi: khung canvas theo trước khi dựng lại.
            var scaler = GetComponent<CanvasScaler>();
            if (scaler != null) scaler.referenceResolution = Tokens.CanvasDp;
            // A player may change the selected pair or egg after opening a link.
            var links = new List<DeepLink>(_stack.Count);
            foreach (var item in _stack.Items)
                links.Add(_screenViews.TryGetValue(item, out var view) && view != null ? view.RebuildLink : item);
            var panel = _panel != null ? _panel.RebuildLink : null;
            CloseAllScreens();
            ClosePanel();
            while (_dialogs.Current != null) CloseDialog();
            if (_hud != null)
            {
                _hud.gameObject.SetActive(false);
                Destroy(_hud.gameObject);
            }
            if (_scene != null) _scene.Rebuild();
            BuildHud();
            // Câu hướng dẫn cũng theo cỡ chữ và ngôn ngữ mới.
            if (_tutorial != null) _tutorial = _tutorial.Recreate(_layers[(int)Layer.Dialog]);
            if (panel != null) Open(panel);
            foreach (var l in links) Open(l);
        }

        /// <summary>Gốc để kiểm tra tràn chữ và tìm UxId.</summary>
        public Transform ContentRoot => transform;
    }
}
