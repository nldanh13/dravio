using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Keeps display 0 cleared while an overlay Canvas owns the screen and the
    /// island camera is suspended, or before the local island has been built.
    /// This camera draws no scene objects and never becomes Camera.main.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class UiDisplayCamera : MonoBehaviour
    {
        Camera _camera;
        Camera[] _cameras = new Camera[4];

        public static UiDisplayCamera Attach(Transform owner)
        {
            var go = new GameObject("UiDisplayCamera");
            go.transform.SetParent(owner, false);
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Tokens.BgPanelOpaque;
            camera.cullingMask = 0;
            camera.depth = -1000;
            camera.targetDisplay = 0;
            camera.orthographic = true;
            camera.orthographicSize = 1;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1;
            camera.useOcclusionCulling = false;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            // The child belongs to this UI owner. It has no MainCamera tag or
            // AudioListener, and cannot be adopted as the island's camera.
            return go.AddComponent<UiDisplayCamera>();
        }

        void Awake() => _camera = GetComponent<Camera>();
        void OnEnable() => Refresh();
        void LateUpdate() => Refresh();
        void OnDisable()
        {
            if (_camera != null) _camera.enabled = false;
        }

        public void Refresh()
        {
            if (_camera == null) return;
            if (!isActiveAndEnabled)
            {
                _camera.enabled = false;
                return;
            }
            int count = Camera.allCamerasCount;
            if (_cameras.Length < count) _cameras = new Camera[Mathf.NextPowerOfTwo(count)];
            count = Camera.GetAllCameras(_cameras);
            bool hasDisplayCamera = false;
            for (int i = 0; i < count; i++)
            {
                var candidate = _cameras[i];
                if (candidate != null && candidate != _camera && candidate.isActiveAndEnabled &&
                    candidate.cameraType == CameraType.Game && candidate.targetTexture == null &&
                    candidate.targetDisplay == _camera.targetDisplay)
                    hasDisplayCamera = true;
                _cameras[i] = null;
            }
            // A dragon preview can remain enabled while rendering into a
            // RenderTexture. It does not provide output to the Game display.
            _camera.enabled = !hasDisplayCamera;
        }
    }
}
