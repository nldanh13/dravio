#if UNITY_ANDROID && !UNITY_EDITOR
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
        public void Init(GameContext ctx) => _ctx = ctx;

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 16, Mathf.Max(100, Screen.width - 32), Mathf.Max(100, Screen.height - 32)), GUI.skin.box);
            GUILayout.Label("Dravio — Android integration");
            if (_ctx == null || _ctx.Bus == null)
                GUILayout.Label("Chưa có cấu hình backend Android và kho pending được nghiệm thu. Không thể kết nối hoặc ghi dữ liệu.");
            else
            {
                GUILayout.Label(_ctx.GameState.Status);
                GUI.enabled = !_ctx.Bus.LocalBusy;
                if (GUILayout.Button("Đồng bộ")) _ctx.Bus.LocalAction(LocalOperation.Refresh);
                GUI.enabled = true;
                GUILayout.Label("Chỉ kiểm chứng đọc dữ liệu; chưa mở thao tác P1.");
            }
            GUILayout.Label("Bản dựng không dùng fixture Editor hay dữ liệu giả.");
            GUILayout.EndArea();
        }
    }
}
#endif
