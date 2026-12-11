#if UNITY_EDITOR
using System.Linq;
using Dravio.Core.Network;
using Dravio.UI.Navigation;
using UnityEngine;

namespace Dravio.App
{
    // Restricted Play Mode surface for the actual slice. Do not mount the
    // legacy full island HUD until all its required fields are available.
    public sealed class LocalTutorialGameView : MonoBehaviour
    {
        [System.NonSerialized] GameContext _ctx;
        [System.NonSerialized] bool _confirm;
        Vector2 _scroll;
        string _blocked;
        bool _showP1;
        bool _diagnostics;
        AuthoritativeIslandView _island;
        int _screenIndex;
        static readonly string[] P1Screens = P1ActionRouter.All.Where(r => r.Feature == "P1")
            .Select(r => r.Screen).Distinct().ToArray();
        static readonly string[] Steps = { "Xác nhận khu vực", "Bỏ qua cảnh cập đảo", "Tạo thủ lĩnh (tên fixture)",
            "Tìm trứng", "Đặt trứng", "Nhận rồng nở", "Xem rồng", "Xây nông trại", "Thu hoạch", "Cho ăn", "Hoàn thành" };

        public void Init(GameContext context, string blocked = null)
        {
            _ctx = context; _blocked = blocked;
            if (blocked == null && context.Bus != null) _island = new AuthoritativeIslandView(context, transform);
        }

        void Update()
        {
            if (_island == null) return;
            _island.Update(!_diagnostics);
            if (Input.GetKeyDown(KeyCode.Escape) && !_diagnostics) _island.ClearSelection();
        }

        void OnDestroy() { _island?.Dispose(); }

        void OnGUI()
        {
            if (_ctx == null) return;
            var state = _ctx.GameState;
            var bus = _ctx.Bus;
            if (!_diagnostics && _island != null && _island.Draw(() => { _diagnostics = true; _island.Update(false); })) return;
            GUILayout.BeginArea(Dravio.UI.Kit.IntegrationSafeArea.Current(), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label("DRAVIO — LOCAL TUTORIAL (Editor / disposable)");
            GUILayout.Label(_blocked ?? state.Status);
            GUILayout.Label(_ctx.Startup?.Screen.ToString() ?? "Blocked");
            if (_blocked != null)
            {
                GUILayout.Label("Để dùng backend local, dừng Play và chọn Dravio → Local Tutorial Bridge.");
                if (GUILayout.Button("Chọn demo dữ liệu giả và dừng Play"))
                {
                    System.Environment.SetEnvironmentVariable("DRAVIO_EDITOR_CONNECTION", null);
                    System.Environment.SetEnvironmentVariable("DRAVIO_EDITOR_MODE", "demo");
                    UnityEditor.EditorApplication.isPlaying = false;
                }
                GUILayout.Label("Sau khi chọn demo, nhấn Play lần nữa để mở đảo.");
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return;
            }
            var s = state.Snapshot;
            if (_diagnostics && _island != null && GUILayout.Button(Dravio.Core.Text.Loc.Get("ui.auth_island.return"), GUILayout.MinHeight(48))) _diagnostics = false;
            if (s != null)
            {
                GUILayout.Label($"TUT {s.CompletedSteps.Length}/11 · Epoch {s.Epoch} · Revision {s.Revision} · HQ {s.HqLevel}");
                GUILayout.Label(string.Join("   ", s.Wallet.Select(w => $"{w.Id}: {w.Amount} (reserved {w.Reserved})")));
                GUILayout.Label($"Rồng hoạt động: {s.ActiveDragons.Length} / sở hữu {s.OwnedCount} · trứng {s.Eggs.Length} · jobs {s.Jobs.Length}");
                foreach (var b in s.Buildings)
                    GUILayout.Label($"{b.DefinitionId} · {b.Id} · ({b.X}, {b.Y}) · Lv{b.Level} · buffer {b.BufferAmount}");
                foreach (var d in s.ActiveDragons)
                    GUILayout.Label($"{d.SpeciesId} · Lv{d.Level} · {d.Age} · no {d.SatietyMilli} milli");
                foreach (var j in s.Jobs)
                    GUILayout.Label($"{j.Kind} · {j.State} · {j.Id}");
            }
            if (bus != null)
            {
                GUI.enabled = !bus.LocalBusy;
                if (GUILayout.Button("Refresh (delta)")) bus.LocalAction(LocalOperation.Refresh);
                if (GUILayout.Button("Reconnect (full read)")) bus.LocalAction(LocalOperation.Reconnect);
                if (GUILayout.Button("Đăng nhập phiên mới")) { _confirm = false; bus.LocalAction(LocalOperation.NewSession); }
                if (state.TakeoverRequired || state.CanRecoverTakeover)
                {
                    if (!_confirm && GUILayout.Button("Xem xác nhận takeover")) _confirm = true;
                    if (_confirm)
                    {
                        GUILayout.Label("Thay thế phiên trước? Chỉ gửi sau khi xác nhận.");
                        if (GUILayout.Button("Đồng ý takeover / retry xác nhận"))
                        { _confirm = false; bus.LocalAction(LocalOperation.ConfirmTakeover); }
                        if (GUILayout.Button("Hủy")) _confirm = false;
                    }
                }
                if (GUILayout.Button("Kiểm tra phiên cũ")) bus.LocalAction(LocalOperation.CheckStaleSession);
                if (state.Pending && GUILayout.Button("Retry đúng request_id")) bus.LocalAction(LocalOperation.RetryPending);
                GUI.enabled = !bus.LocalBusy && state.CanWrite && state.NextEndpoint != null;
                if (state.StepCount < Steps.Length && GUILayout.Button("TUT_" + (state.StepCount + 1).ToString("D3") + " · " + Steps[state.StepCount]))
                    _ctx.Startup?.NextTutorial();
                if (state.NextEndpoint == "tutorial.feed" && GUILayout.Button("Thử mất receipt feed đã commit"))
                    bus.LocalAction(LocalOperation.LoseFeedReceipt);
                GUI.enabled = true;
            }
            _showP1 = GUILayout.Toggle(_showP1, "Action P1 — trạng thái hợp đồng / backend");
            if (_showP1)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Trước")) _screenIndex = (_screenIndex + P1Screens.Length - 1) % P1Screens.Length;
                GUILayout.Label(P1Screens[_screenIndex]);
                if (GUILayout.Button("Sau")) _screenIndex = (_screenIndex + 1) % P1Screens.Length;
                GUILayout.EndHorizontal();
                foreach (var route in P1ActionRouter.All.Where(r => r.Feature == "P1" && r.Screen == P1Screens[_screenIndex]))
                {
                    var target = route.Id == "UI_building_collect" ? s?.TutorialState.StarterFarmId : null;
                    var block = bus != null ? bus.P1Block(route.Id, target) :
                        P1ActionRouter.Check(route.Id, state, false, target);
                    GUI.enabled = bus != null && !bus.LocalBusy && block == P1ActionBlock.None;
                    if (GUILayout.Button(route.Label + (route.Endpoint == null ? "" : " · " + route.Endpoint)))
                        bus.SendP1(route.Id, target);
                    GUI.enabled = true;
                    if (block != P1ActionBlock.None) GUILayout.Label(P1ActionRouter.Reason(block));
                }
            }
            GUILayout.Label("Dữ liệu server tuyệt đối. Không phải HUD P1 đầy đủ. Chờ timer server (3s intro, 7s hatch).");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
#endif
