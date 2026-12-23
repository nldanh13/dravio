#if UNITY_EDITOR || DEBUG || DRAVIO_QA
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Dravio.Core.Network;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Profiling;

namespace Dravio.App
{
    /// <summary>
    /// Nút báo lỗi 1 chạm cho bản thử nghiệm nội bộ và Closed Beta. Chỉ biên dịch trong Editor, bản
    /// Development hoặc khi build có define <c>DRAVIO_QA</c> (AndroidTrialBuild <c>-dravioQa</c>); bản phát hành
    /// không có lớp này. Chạm nút BUG hoặc lắc máy: chụp màn hình, 200 dòng log đã che bí mật, UID, mã lệnh
    /// gần nhất, RAM, FPS và thông tin máy. Lưu vào <c>persistentDataPath/qa-reports</c> rồi gửi tới webhook
    /// Discord nếu bản build có <c>Resources/QaReportEndpoint</c> (không commit, xem Client/tools/QA-BUG-REPORTER.md).
    /// </summary>
    internal sealed class QaBugReporter : MonoBehaviour
    {
        const int LogLines = 200;
        const float ShakeG = 2.6f, Cooldown = 5f;
        readonly Queue<string> _log = new Queue<string>(LogLines);
        readonly object _gate = new object();
        string _endpoint, _status;
        float _fps = 60, _last = -Cooldown, _statusUntil;
        bool _busy;
        // Tạo một lần: OnGUI chạy ít nhất hai lượt mỗi khung trên mọi màn.
        [NonSerialized] GUIStyle _button, _box;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("InitTestScene")) return;
            if (FindAnyObjectByType<QaBugReporter>() != null) return;
            var go = new GameObject("QaBugReporter");
            DontDestroyOnLoad(go);
            go.AddComponent<QaBugReporter>();
        }

        void Awake()
        {
            useGUILayout = false; // Chỉ dùng GUI.* với Rect cố định: bỏ lượt Layout và bộ đệm GUILayout mỗi khung.
            var endpoint = Resources.Load<TextAsset>("QaReportEndpoint");
            _endpoint = endpoint != null ? endpoint.text.Trim() : null;
            if (endpoint != null) Resources.UnloadAsset(endpoint);
            if (_endpoint != null && !_endpoint.StartsWith("https://", StringComparison.Ordinal)) _endpoint = null;
            Application.logMessageReceivedThreaded += OnLog;
        }

        void OnDestroy() => Application.logMessageReceivedThreaded -= OnLog;

        void OnLog(string message, string stack, LogType type)
        {
            string line = $"{DateTime.UtcNow:HH:mm:ss.fff} {type}: {QaContext.Redact(message)}";
            if (type == LogType.Exception || type == LogType.Error)
                line += "\n" + QaContext.Redact(stack).TrimEnd();
            lock (_gate)
            {
                while (_log.Count >= LogLines) _log.Dequeue();
                _log.Enqueue(line);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0) _fps = Mathf.Lerp(_fps, 1f / dt, 0.05f);
            if (Input.acceleration.sqrMagnitude > ShakeG * ShakeG) Trigger();
        }

        void OnGUI()
        {
            float size = Mathf.Max(48, Screen.dpi > 0 ? Screen.dpi * 0.3f : 48);
            var safe = Screen.safeArea;
            // Giữa mép dưới vùng an toàn: không đè cột biểu tượng bên phải hay mép màn, và đủ rộng cho chữ.
            float width = size * 1.5f;
            var rect = new Rect(safe.center.x - width / 2f, Screen.height - safe.yMin - size - 8, width, size);
            GUI.depth = -1000;
            if (_button == null) _button = new GUIStyle(GUI.skin.button) { clipping = TextClipping.Overflow };
            _button.fontSize = Mathf.RoundToInt(size * 0.32f);
            GUI.enabled = !_busy;
            if (GUI.Button(rect, "BUG", _button)) Trigger();
            GUI.enabled = true;
            if (_status != null && Time.unscaledTime < _statusUntil)
            {
                if (_box == null) _box = new GUIStyle(GUI.skin.box) { wordWrap = true };
                _box.fontSize = Mathf.RoundToInt(size * 0.3f);
                GUI.Box(new Rect(safe.center.x - size * 3.5f, rect.yMin - size * 1.2f - 8, size * 7, size * 1.2f), _status, _box);
            }
        }

        void Trigger()
        {
            if (_busy || Time.unscaledTime - _last < Cooldown) return;
            _last = Time.unscaledTime;
            StartCoroutine(Capture());
        }

        IEnumerator Capture()
        {
            _busy = true;
            yield return new WaitForEndOfFrame(); // Ảnh chụp không có nút BUG vì OnGUI vẽ sau.
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            byte[] jpg = shot.EncodeToJPG(70);
            Destroy(shot);

            string id = Guid.NewGuid().ToString("N").Substring(0, 12);
            string log;
            lock (_gate) log = string.Join("\n", _log);
            string meta = Describe(id);
            string dir = Path.Combine(Application.persistentDataPath, "qa-reports", id);
            try
            {
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, "screen.jpg"), jpg);
                File.WriteAllText(Path.Combine(dir, "log.txt"), log);
                File.WriteAllText(Path.Combine(dir, "report.txt"), meta);
            }
            catch (IOException e) { Debug.LogWarning("[QA] Không lưu được báo lỗi: " + e.Message); }

            if (_endpoint == null) Show("Đã lưu báo lỗi " + id + " trên máy (bản này chưa cấu hình nơi gửi).");
            else yield return Send(id, meta, log, jpg);
            _busy = false;
        }

        IEnumerator Send(string id, string meta, string log, byte[] jpg)
        {
            Show("Đang gửi báo lỗi " + id + "…");
            var payload = "{\"content\":" + Json("**Báo lỗi QA " + id + "**\n```\n" + Truncate(meta, 1700) + "\n```") + "}";
            var form = new List<IMultipartFormSection>
            {
                new MultipartFormDataSection("payload_json", payload, "application/json"),
                new MultipartFormFileSection("files[0]", jpg, "screen-" + id + ".jpg", "image/jpeg"),
                new MultipartFormFileSection("files[1]", Encoding.UTF8.GetBytes(meta + "\n\n" + log), "log-" + id + ".txt", "text/plain"),
            };
            using var request = UnityWebRequest.Post(_endpoint, form);
            request.timeout = 20;
            yield return request.SendWebRequest();
            Show(request.result == UnityWebRequest.Result.Success
                ? "Đã gửi báo lỗi " + id + ". Cảm ơn bạn!"
                : "Chưa gửi được (" + request.responseCode + "). Báo lỗi " + id + " vẫn lưu trên máy.");
        }

        string Describe(string id)
        {
            const long MB = 1024 * 1024;
            var b = new StringBuilder();
            b.AppendLine("report_id: " + id);
            b.AppendLine("time_utc: " + DateTime.UtcNow.ToString("u"));
            b.AppendLine("player_id: " + (QaContext.PlayerId ?? "chưa có"));
            b.AppendLine("last_request_id: " + (QaContext.LastRequestId ?? "chưa có"));
            b.AppendLine("version: " + Application.version + " (" + Application.unityVersion + ")");
            b.AppendLine("scene: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            b.AppendLine("device: " + SystemInfo.deviceModel + " · " + SystemInfo.operatingSystem);
            b.AppendLine("gpu: " + SystemInfo.graphicsDeviceName + " · " + SystemInfo.graphicsDeviceType);
            b.AppendLine("screen: " + Screen.width + "x" + Screen.height + " @" + Screen.dpi + "dpi");
            b.AppendLine("fps: " + _fps.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            b.AppendLine("ram_device_mb: " + SystemInfo.systemMemorySize);
            b.AppendLine("ram_allocated_mb: " + Profiler.GetTotalAllocatedMemoryLong() / MB);
            b.AppendLine("ram_reserved_mb: " + Profiler.GetTotalReservedMemoryLong() / MB);
            b.AppendLine("mono_heap_mb: " + Profiler.GetMonoUsedSizeLong() / MB + "/" + Profiler.GetMonoHeapSizeLong() / MB);
            b.Append("graphics_mb: " + Profiler.GetAllocatedMemoryForGraphicsDriver() / MB);
            return b.ToString();
        }

        void Show(string text)
        {
            _status = text;
            _statusUntil = Time.unscaledTime + 6;
            Debug.Log("[QA] " + text);
        }

        static string Truncate(string s, int max) => s.Length <= max ? s : s.Substring(0, max);

        static string Json(string s)
        {
            var b = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c == '\n') b.Append("\\n");
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
                else b.Append(c);
            }
            return b.Append('"').ToString();
        }
    }
}
#endif
