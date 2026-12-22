#if UNITY_EDITOR || UNITY_STANDALONE
using System.IO;
using System.Threading.Tasks;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.UI.Navigation;
using UnityEngine;

namespace Dravio.App
{
    // Visible only until the first confirmed island snapshot. A storage failure
    // stays here with Retry; no empty/fake wallet is shown behind the error.
    public sealed class IslandStartup : MonoBehaviour
    {
        IslandConnection _connection;
        Task<IslandReply> _request;
        string _error;

        internal void Begin()
        {
            if (_request != null) return;
#if UNITY_EDITOR
            string folder = Path.Combine(Application.dataPath, "..", "Library", "DravioServer");
#else
            string folder = Path.Combine(Application.dataPath, "DravioServer");
#endif
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            const string executable = "Dravio.IslandServer.exe";
#else
            const string executable = "Dravio.IslandServer";
#endif
            _error = null;
            try
            {
#if UNITY_EDITOR
                string realtime = Path.Combine(Application.dataPath, "..", "Library", "DravioRealtime");
#else
                string realtime = Path.Combine(folder, "Realtime");
#endif
                _connection = IslandConnection.ForGame(Path.Combine(folder, executable),
                    Path.Combine(Application.persistentDataPath, "Island"), Path.GetFullPath(realtime));
                _request = _connection.Exchange(new IslandRequest());
            }
            catch (System.ArgumentException) { Failed("REALTIME_UNAVAILABLE"); }
            catch (System.Exception) { Failed("SAVE_UNAVAILABLE"); }
        }

        void Update()
        {
            if (_request == null || !_request.IsCompleted) return;
            var first = _request.Status == TaskStatus.RanToCompletion ? _request.Result : null;
            _request = null;
            if (first?.State == null) { Failed(first?.Error); return; }
            Bootstrap.EnterIsland(gameObject, _connection, first);
            _connection = null; // CommandBus owns the live connection.
            enabled = false;
            Destroy(this);
        }

        void Failed(string code)
        {
            bool realtime = _connection?.Realtime == true;
            _connection?.Dispose();
            _connection = null;
            _error = code switch
            {
                "SAVE_INVALID" => "ui.campaign.damaged",
                "SAVE_UNAVAILABLE" => "ui.campaign.locked",
                "CLIENT_UPDATE_REQUIRED" => "ui.realm.update_required",
                "SESSION_IN_USE" => "ui.sys.session_in_use_body",
                "AUTH_REQUIRED" => "ui.sys.auth_required_body",
                "SERVER_BUSY" => "ui.campaign.server_busy",
                "SYNC_BLOCKED" => "ui.sys.sync_blocked_body",
                "SERVER_MISSING" => "ui.campaign.missing",
                "REALTIME_UNAVAILABLE" => "ui.campaign.realtime_failed",
                _ when realtime => "ui.campaign.realtime_failed",
                _ => "ui.campaign.failed",
            };
        }

        void OnDisable() => _connection?.Dispose();

        void OnGUI()
        {
            float width = Mathf.Min(520f, Screen.width - 32f);
            var rect = new Rect((Screen.width - width) / 2, (Screen.height - 170f) / 2, width, 170f);
            GUI.Box(rect, "");
            var title = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 28,
            };
            GUI.Label(new Rect(rect.x, rect.y + 8, width, 40), "Dravio", title);
            var body = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 16, wordWrap = true,
            };
            GUI.Label(new Rect(rect.x + 12, rect.y + 44, width - 24, 72),
                Loc.Get(_error ?? "ui.campaign.start"), body);
            if (_error != null && GUI.Button(new Rect(rect.center.x - 92, rect.y + 116, 184, 42),
                    Loc.Get("ui.campaign.retry"))) Begin();
        }
    }
}
#endif
