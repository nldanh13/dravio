#if UNITY_ANDROID && !UNITY_EDITOR
using Dravio.Core.Network;
using Dravio.Domain.Fixtures;
using UnityEngine;

namespace Dravio.App
{
    // No approved non-fixture server, Auth provider or device-tested vault
    // exists in CURRENT. Keep this build profile empty until reviewed; never
    // read the Editor environment, descriptor, DLL or synthetic credentials.
    internal static class AndroidBuildTransport
    {
        static readonly AndroidTransportConfiguration ApprovedConfiguration = null;
        static readonly IAndroidAuthoritativeTransportFactory ApprovedFactory = null;

        public static IAuthoritativeCommandTransport Create() =>
            AndroidTransportSelection.Create(ApprovedConfiguration, ApprovedFactory);
    }

    internal sealed class AndroidConnectionBlockedView : MonoBehaviour
    {
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 16, Mathf.Max(100, Screen.width - 32), Mathf.Max(100, Screen.height - 32)), GUI.skin.box);
            GUILayout.Label("Dravio — Android integration");
            GUILayout.Label("Chưa có cấu hình backend Android và kho pending được nghiệm thu. Không thể kết nối hoặc ghi dữ liệu.");
            GUILayout.Label("Bản dựng không dùng fixture Editor hay dữ liệu giả.");
            GUILayout.EndArea();
        }
    }
}
#endif
