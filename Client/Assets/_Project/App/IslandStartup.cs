#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.IO;
using System.Threading.Tasks;
using Dravio.Core.Text;
using Dravio.Core.Net;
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
        CampaignPending _pending;
        IslandRequest _acknowledgement;
        string _ackScope;
        bool _superseded;
        bool _configured, _awaitInvite;
        static bool AlphaP1
        {
            get
            {
#if DRAVIO_ALPHA_P1 && !UNITY_EDITOR
                return true;
#elif UNITY_EDITOR
                return Environment.GetEnvironmentVariable("DRAVIO_ALPHA_P1") == "1";
#else
                return false;
#endif
            }
        }
        string _realmUrl, _socialUrl, _activeToken, _typedCode = "", _realmLabel;
        Vector2 _inviteScroll;


        async Task<IslandReply> OpenIsland(IslandConnection connection, CampaignPending pending, IslandRequest acknowledgement)
        {
            var first = await connection.Exchange(new IslandRequest());
#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
            if (_startupPaused || _startupInterrupted) return new IslandReply { Error = "DISCONNECTED" };
            if (connection.StagingP1 && first?.Error == null && first?.State?.Account != null)
            {
                try
                {
                    var storage = new AndroidCampaignPending(
                        Dravio.Core.Network.AndroidTransportConfiguration.ForCampaignP1(connection.PendingScope),
                        first.State.Account.Uid);
                    _pending = pending = new CampaignPending(connection.PendingScope, storage, storage);
                }
                catch (Exception) { return new IslandReply { Error = "PENDING_STORAGE" }; }
            }
#endif
            return pending == null ? first : await pending.Recover(first, connection.Exchange, acknowledgement);
        }

        internal void Begin()
        {
            if (_request != null) return;
            if (!_configured)
            {
#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
                // Only non-secret, operator-supplied origins are in the APK.
                _realmUrl = Resources.Load<TextAsset>("AndroidAlphaOrigins")?.text.Trim();
                try { RealmInvitePolicy.StagingEndpoints(_realmUrl); }
                catch (Exception) { Failed("REALTIME_UNAVAILABLE"); return; }
#else
                if (!AlphaP1)
                {
                    _realmUrl = Environment.GetEnvironmentVariable("DRAVIO_REALTIME_URL");
                    _socialUrl = Environment.GetEnvironmentVariable("DRAVIO_REALM_SOCIAL_URL");
                    _activeToken = Environment.GetEnvironmentVariable("DRAVIO_REALTIME_TOKEN");
                }
#endif
                _configured = true;
            }
            var mode = RealmInvitePolicy.Select(_realmUrl, _activeToken);
            if (mode == RealmLaunchMode.Invalid)
            {
                Failed("REALTIME_UNAVAILABLE");
                return;
            }
            if (mode == RealmLaunchMode.Prompt)
            {
                _awaitInvite = true;
                _activeToken = null;
                // These are validated, operator-configured origins, not an
                // editable destination into which a player could leak an invite.
                var origins = new System.Collections.Generic.List<string>();
                foreach (var origin in RealmInvitePolicy.Endpoints(_realmUrl).Ordered())
                    origins.Add(origin.AbsoluteUri);
                _realmLabel = string.Join(" · ", origins);
                return;
            }
            _awaitInvite = false;
            _typedCode = "";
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
            _superseded = false;
            try
            {
#if UNITY_EDITOR
                string realtime = Path.Combine(Application.dataPath, "..", "Library", "DravioRealtime");
#else
                string realtime = Path.Combine(folder, "Realtime");
#endif
    #if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
                if (mode != RealmLaunchMode.Ready) { Failed("AUTH_REQUIRED"); return; }
                _connection = IslandConnection.ForStagingP1(_realmUrl, _activeToken);
#else
                _connection = AlphaP1
                    ? new IslandConnection(Path.Combine(folder, executable),
                        Path.Combine(Application.persistentDataPath, "AlphaP1", "Island"), p1Only: true)
                    : mode == RealmLaunchMode.Ready
                    ? IslandConnection.ForRealm(_realmUrl, _activeToken, _socialUrl)
                    : IslandConnection.ForLocal(Path.Combine(folder, executable),
                        Path.Combine(Application.persistentDataPath, "Island"), Path.GetFullPath(realtime));
#endif
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                _pending = new CampaignPending(Path.Combine(Application.persistentDataPath, "PendingCampaign"),
                    _connection.PendingScope, new WindowsCampaignPendingProtector());
#endif
                // A conflict confirmation applies to that exact envelope and realm only.
                var ack = _ackScope == _connection.PendingScope ? _acknowledgement : null;
                _acknowledgement = null;
                _ackScope = null;
                _request = OpenIsland(_connection, _pending, ack);
            }
            catch (System.ArgumentException) { Failed("REALTIME_UNAVAILABLE"); }
            catch (System.Exception) { Failed("SAVE_UNAVAILABLE"); }
        }

#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
        bool _startupPaused, _startupInterrupted;
        readonly Dravio.Domain.Presenters.CampaignReconnect _startupRetry = new Dravio.Domain.Presenters.CampaignReconnect();
        void OnApplicationPause(bool paused)
        {
            _startupPaused = paused;
            if (paused && _request != null)
            {
                _startupInterrupted = true;
                _connection?.Disconnect();
            }
        }
#endif
        void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
            if (_startupPaused) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (_request == null && !_awaitInvite && _startupRetry.CanRetry(now)) { Begin(); return; }
            if (_startupRetry.Expired(now)) _startupRetry.Reset();
            if (_startupInterrupted && _request?.IsCompleted == true)
            {
                _startupInterrupted = false;
                _request = null;
                Failed("DISCONNECTED");
                Begin();
                return;
            }
#endif
            if (_request == null || !_request.IsCompleted) return;
            var first = _request.Status == TaskStatus.RanToCompletion ? _request.Result : null;
            _request = null;
            if (first?.State == null || first.Error != null || first.Receipt != null) { Failed(first?.Error); return; }
            Bootstrap.EnterIsland(gameObject, _connection, first, _pending);
            _connection = null; // CommandBus owns the live connection.
            _activeToken = null;
            _typedCode = "";
            enabled = false;
            Destroy(this);
        }

        void Failed(string code)
        {
#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
            if (Dravio.Domain.Presenters.CampaignReconnect.Transient(code) && RealmInvitePolicy.ValidToken(_activeToken))
                _startupRetry.Failed(Time.realtimeSinceStartupAsDouble, .5, stagingP1: true);
            else _startupRetry.Reset();
#endif
            _superseded = code == "PENDING_SUPERSEDED" && _pending?.Superseded != null;
            if (_superseded)
            {
                _acknowledgement = _pending.Superseded;
                _ackScope = _connection.PendingScope;
            }
            bool realtime = _connection?.Realtime == true;
            _connection?.Dispose();
            _connection = null;
            if (code == "AUTH_REQUIRED" && !string.IsNullOrEmpty(_realmUrl))
            {
                // Do not retry a rejected bearer automatically. The player can
                // enter a replacement without changing the configured Realm.
                _activeToken = null;
                _typedCode = "";
                Begin();
            }
            _error = code switch
            {
                "SAVE_INVALID" => "ui.campaign.damaged",
                "SAVE_UNAVAILABLE" => "ui.campaign.locked",
                "CLIENT_UPDATE_REQUIRED" => "ui.realm.update_required",
                "SESSION_IN_USE" => "ui.sys.session_in_use_body",
                "AUTH_REQUIRED" => "ui.sys.auth_required_body",
                "SERVER_BUSY" => "ui.campaign.server_busy",
                "PENDING_SUPERSEDED" => "ui.campaign.pending_superseded",
                "PENDING_STORAGE" => "ui.campaign.pending_storage",
                "SYNC_BLOCKED" => "ui.sys.sync_blocked_body",
                "SERVER_MISSING" => "ui.campaign.missing",
                "REALTIME_UNAVAILABLE" => "ui.campaign.realtime_failed",
                _ when realtime => "ui.campaign.realtime_failed",
                _ => "ui.campaign.failed",
            };
        }

        void OnDisable()
        {
            _connection?.Dispose();
            _activeToken = null;
            _typedCode = "";
        }

        void SubmitInvite()
        {
            if (!_awaitInvite || !RealmInvitePolicy.ValidToken(_typedCode)) return;
            _activeToken = _typedCode;
            _typedCode = "";
            Begin();
        }

#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
        TouchScreenKeyboard _inviteKeyboard;
#endif
        void InviteGui()
        {
            float width = Mathf.Min(620f, Screen.width - 32f);
            float height = Mathf.Min(350f, Screen.height - 16f);
            var rect = new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height);
            GUILayout.BeginArea(rect, GUI.skin.box);
            _inviteScroll = GUILayout.BeginScrollView(_inviteScroll);
            try
            {
                var title = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = true,
                };
                var body = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 15 };
                GUILayout.Label(Loc.Get("ui.campaign.invite_title"), title);
                GUILayout.Label(Loc.Get("ui.campaign.invite_body"), body);
                GUILayout.Label(_realmLabel, body);
                if (_error != null) GUILayout.Label(Loc.Get(_error), body);
                GUILayout.Label(Loc.Get("ui.campaign.invite_code"), body);
#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
                if (GUILayout.Button(new string('*', _typedCode.Length), GUILayout.Height(36)))
                    _inviteKeyboard = TouchScreenKeyboard.Open("", TouchScreenKeyboardType.ASCIICapable, false, false, true, false, "", 64);
                if (_inviteKeyboard != null)
                {
                    if (_inviteKeyboard.status == TouchScreenKeyboard.Status.Done)
                    {
                        _typedCode = _inviteKeyboard.text;
                        _inviteKeyboard = null;
                    }
                    else if (_inviteKeyboard.status == TouchScreenKeyboard.Status.Canceled ||
                        _inviteKeyboard.status == TouchScreenKeyboard.Status.LostFocus)
                    { _typedCode = ""; _inviteKeyboard = null; }
                }
#else
                GUI.SetNextControlName("RealmInvite");
                _typedCode = GUILayout.PasswordField(_typedCode, '*', 64, GUILayout.Height(36));
#endif
                GUILayout.Space(8);
                bool previous = GUI.enabled;
                GUI.enabled = previous && RealmInvitePolicy.ValidToken(_typedCode);
                try
                {
                    if (GUILayout.Button(Loc.Get("ui.campaign.invite_connect"), GUILayout.Height(42)))
                        SubmitInvite();
                }
                finally { GUI.enabled = previous; }
            }
            finally { GUILayout.EndScrollView(); GUILayout.EndArea(); }
        }

        void OnGUI()
        {
            if (_awaitInvite) { InviteGui(); return; }
            float width = Mathf.Min(520f, Screen.width - 32f);
            var rect = new Rect((Screen.width - width) / 2, (Screen.height - 210f) / 2, width, 210f);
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
            GUI.Label(new Rect(rect.x + 12, rect.y + 44, width - 24, 112),
                Loc.Get(_error ?? "ui.campaign.start"), body);
            if (_error != null && GUI.Button(new Rect(rect.center.x - Mathf.Min(140, width / 2 - 8), rect.y + 156, Mathf.Min(280, width - 16), 42),
                    Loc.Get(_superseded ? "ui.campaign.use_server" : "ui.campaign.retry"))) Begin();
        }
    }
}
#endif
