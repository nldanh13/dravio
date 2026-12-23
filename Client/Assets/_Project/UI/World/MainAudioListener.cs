using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>One listener, on the actual main camera, including when its
    /// Camera component is temporarily disabled behind a full-screen UI.</summary>
    public static class MainAudioListener
    {
        static Camera _main;
        static AudioListener _listener;

        static Camera FindMain()
        {
            var cam = Camera.main;
            if (cam != null && cam.targetTexture == null) return cam;
            if (_main != null && _main.gameObject.activeInHierarchy && _main.CompareTag("MainCamera"))
                return _main;
            // Camera.main excludes a disabled Camera component. AudioListener
            // still works on that active object.
            foreach (var candidate in Object.FindObjectsByType<Camera>())
                if (candidate.CompareTag("MainCamera") && candidate.targetTexture == null) return candidate;
            return null;
        }

        // Used only by boot and the isolated playtest stage, not audio cues.
        public static Camera GetOrCreate() => GetOrCreate(out _);
        public static Camera GetOrCreate(out bool created)
        {
            var cam = FindMain();
            created = cam == null;
            if (created)
            {
                cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
                cam.tag = "MainCamera";
                cam.clearFlags = CameraClearFlags.SolidColor;
            }
            Bind(cam);
            return cam;
        }

        public static AudioListener Bind(Camera cam)
        {
            if (cam == null || !cam.CompareTag("MainCamera") || cam.targetTexture != null ||
                !cam.gameObject.activeInHierarchy) return null;
            var listener = cam.GetComponent<AudioListener>();
            // Disable before adding/enabling so the handoff cannot emit a
            // transient two-listener warning. Never attach to a preview or UI camera.
            foreach (var other in Object.FindObjectsByType<AudioListener>())
                if (other != listener && other.enabled) other.enabled = false;
            if (listener == null) listener = cam.gameObject.AddComponent<AudioListener>();
            listener.enabled = true;
            _main = cam;
            _listener = listener;
            return listener;
        }

        public static bool Ready()
        {
            // No scene-wide scan on the hot audio path; boot / world setup
            // explicitly rebind and retire a previous listener.
            if (_main != null && _listener != null && _listener.isActiveAndEnabled &&
                _main.CompareTag("MainCamera") && _main.targetTexture == null) return true;
            return Bind(FindMain()) != null;
        }
    }
}
