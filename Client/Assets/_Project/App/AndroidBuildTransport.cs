#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.Fixtures;
using Dravio.UI.Navigation;
using UnityEngine;

namespace Dravio.App
{
    // No approved non-fixture server/Auth provider exists in CURRENT.
    // Keep this build profile empty until reviewed; never read Editor settings,
    // a disposable descriptor or synthetic credentials.
    internal static class AndroidBuildTransport
    {
        static readonly AndroidTransportConfiguration ApprovedConfiguration = null;
        static readonly IAndroidAuthoritativeTransportFactory ApprovedFactory = null;

        public static IAuthoritativeCommandTransport Create() =>
            AndroidTransportSelection.Create(ApprovedConfiguration, ApprovedFactory,
                configuration => new AndroidKeystorePendingVault(configuration));
    }

    internal sealed class AndroidConnectionBlockedView : MonoBehaviour
    {
        [System.NonSerialized] GameContext _ctx;
        readonly string[] _stages = { "PVE_001", "PVE_002", "PVE_003", "PVE_004" };
        readonly string[] _priorities = { "nearest", "lowest_hp", "strongest", "protect_ally" };
        readonly string[] _team = new string[5];
        readonly int[] _priority = new int[5];
        int _stage, _slot;
        Vector2 _scroll;
        bool _confirmTakeover;
        AuthoritativeExperience _experience;
        public void Init(GameContext ctx) { _ctx = ctx; _experience = new AuthoritativeExperience(ctx); }
        void Update()
        {
            if (_ctx?.Bus == null) return;
            _experience.Observe();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_ctx.Startup?.BootChallenge == true) _confirmTakeover = false;
                else _experience.Back(_ctx.Startup?.BootCompleted != true, _confirmTakeover, () => _confirmTakeover = false);
            }
        }

        void OnApplicationPause(bool paused) => _experience?.Pause(paused);
        void OnApplicationFocus(bool focused) { if (!focused) _experience?.LostFocus(); }
        void OnApplicationQuit() => _experience?.Quit();

        void Pve()
        {
            var bus = _ctx.Bus;
            var state = _ctx.GameState;
            GUILayout.Label("PvE — vertical slice PVE_001–004");
            GUILayout.Label(bus.BattleStatus);
            if (!bus.BattleAvailable) return;
            GUI.enabled = !bus.LocalBusy;
            if (state.TakeoverRequired || state.CanRecoverTakeover)
            {
                if (!_confirmTakeover && GUILayout.Button("Xem xác nhận chuyển phiên")) _confirmTakeover = true;
                if (_confirmTakeover && GUILayout.Button("Đồng ý chuyển phiên / thử lại xác nhận"))
                { _confirmTakeover = false; bus.LocalAction(LocalOperation.ConfirmTakeover); }
                if (_confirmTakeover && GUILayout.Button("Hủy")) _confirmTakeover = false;
            }
            if (bus.BattlePending)
            {
                GUI.enabled = !bus.LocalBusy && bus.BattleRetryRemainingMs == 0 && !state.TakeoverRequired && !state.CanRecoverTakeover;
                if (GUILayout.Button("Thử lại trận đang chờ (cùng request_id)")) bus.RetryBattle();
                GUI.enabled = true;
                GUILayout.Label("Chờ server: " + bus.BattleRetryRemainingMs + " ms");
                return;
            }
            var snapshot = state.Snapshot;
            if (snapshot == null) { GUI.enabled = true; return; }
            GUI.enabled = bus.CanStartBattle;
            _stage = GUILayout.SelectionGrid(_stage, _stages, 4);
            _slot = GUILayout.SelectionGrid(_slot, Enumerable.Range(0, 5).Select(i => "Ô " + (i + 1)).ToArray(), 5);
            for (int i = 0; i < _team.Length; i++)
                if (_team[i] != null && !snapshot.ActiveDragons.Any(d => d.Id == _team[i] && BattleSelection.Eligible(d))) _team[i] = null;
            foreach (var dragon in snapshot.ActiveDragons)
            {
                GUI.enabled = bus.CanStartBattle && BattleSelection.Eligible(dragon);
                if (GUILayout.Button(dragon.Id + " · " + dragon.Age + " · HP " + dragon.HealthMilli))
                {
                    for (int i = 0; i < 5; i++) if (_team[i] == dragon.Id) _team[i] = null;
                    _team[_slot] = dragon.Id;
                }
            }
            GUI.enabled = bus.CanStartBattle;
            GUILayout.Label("Ô chọn: " + (_team[_slot] ?? "Trống"));
            if (GUILayout.Button("Bỏ rồng khỏi ô")) _team[_slot] = null;
            _priority[_slot] = GUILayout.SelectionGrid(_priority[_slot], _priorities, 2);
            GUILayout.Label("Thứ tự kỹ năng: để trống (không đặt ưu tiên thủ công). Server kiểm HQ, tiến độ và điều kiện.");
            GUI.enabled = bus.CanStartBattle && _team.Any(id => id != null);
            if (GUILayout.Button("Đánh"))
                _ctx.Startup?.Battle(new BattleSelection { StageId = _stages[_stage],
                    Team = Enumerable.Range(0, 5).Where(i => _team[i] != null)
                        .Select(i => new BattleSelection.Member { DragonId = _team[i], Position = i,
                            TargetPriority = _priorities[_priority[i]], SkillOrder = Array.Empty<string>() }).ToArray() });
            GUI.enabled = true;
        }

        void OnGUI()
        {
            GUILayout.BeginArea(Dravio.UI.Kit.IntegrationSafeArea.Current(), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label("Dravio — Android integration");
            if (_ctx == null || _ctx.Bus == null)
                GUILayout.Label("Chưa có cấu hình backend Android và kho pending được nghiệm thu. Không thể kết nối hoặc ghi dữ liệu.");
            else
            {
                if (_experience.DrawBoot() || _experience.DrawModal() || _experience.DrawFocus())
                { GUILayout.EndScrollView(); GUILayout.EndArea(); return; }
                _experience.DrawIdentity();
                _experience.DrawFocusLinks();
                GUILayout.Label(_ctx.GameState.Status);
                GUI.enabled = !_ctx.Bus.LocalBusy;
                if (GUILayout.Button("Đồng bộ")) _ctx.Bus.LocalAction(LocalOperation.Refresh);
                GUI.enabled = true;
                var screen = _ctx.Startup?.Screen ?? StartupScreen.Blocked;
                GUILayout.Label(screen.ToString());
                if (screen == StartupScreen.Tutorial)
                {
                    GUI.enabled = !_ctx.Bus.LocalBusy && _ctx.Bus.TutorialAvailable && _ctx.GameState.CanWrite;
                    if (GUILayout.Button(_ctx.GameState.NextEndpoint ?? "Tutorial")) _ctx.Startup.NextTutorial();
                    GUI.enabled = true;
                    if (!_ctx.Bus.TutorialAvailable) GUILayout.Label("Tutorial transport not approved");
                }
                else if (screen == StartupScreen.Pve || _ctx.GameState.TakeoverRequired ||
                    _ctx.GameState.CanRecoverTakeover || _ctx.Bus.BattlePending) Pve();
            }
            GUILayout.Label("Bản dựng không dùng fixture Editor hay dữ liệu giả.");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
#endif
