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
        static readonly string[] Steps = { "Xác nhận khu vực", "Bỏ qua cảnh cập đảo", "Tạo thủ lĩnh (tên fixture)",
            "Tìm trứng", "Đặt trứng", "Nhận rồng nở", "Xem rồng", "Xây nông trại", "Thu hoạch", "Cho ăn", "Hoàn thành" };

        public void Init(GameContext context, string blocked = null)
        { _ctx = context; _blocked = blocked; }

        void OnGUI()
        {
            if (_ctx == null) return;
            var state = _ctx.GameState;
            var bus = _ctx.Bus;
            GUILayout.BeginArea(new Rect(16, 16, Mathf.Max(100, Screen.width - 32), Mathf.Max(100, Screen.height - 32)), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label("DRAVIO — LOCAL TUTORIAL (Editor / disposable)");
            GUILayout.Label(_blocked ?? state.Status);
            var s = state.Snapshot;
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
                    bus.Send(state.NextEndpoint, null, "tutorial");
                if (state.NextEndpoint == "tutorial.feed" && GUILayout.Button("Thử mất receipt feed đã commit"))
                    bus.LocalAction(LocalOperation.LoseFeedReceipt);
                GUI.enabled = true;
            }
            GUILayout.Label("Dữ liệu server tuyệt đối. Không phải HUD P1 đầy đủ. Chờ timer server (3s intro, 7s hatch).");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
#endif
