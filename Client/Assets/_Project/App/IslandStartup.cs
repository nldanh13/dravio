#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.IO;
using System.Threading.Tasks;
using Dravio.Core.Text;
using Dravio.Core.Net;
using Dravio.Domain.State;
using Dravio.Domain.Presenters;
using Dravio.UI.Navigation;
using Dravio.UI.Screens;
using UnityEngine;

namespace Dravio.App
{
    // Visible only until the first confirmed island snapshot. A storage failure
    // stays here with Retry; no empty/fake wallet is shown behind the error.
    // LaunchScreen draws everything; this class only owns the connection.
    public sealed class IslandStartup : MonoBehaviour
    {
        IslandConnection _connection;
        Task<IslandReply> _request;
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
        string _realmUrl, _socialUrl, _activeToken, _inviteError;
        LaunchScreen _launch;
        IslandReply _ready;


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

        /// <summary>Điều khoản trước, mạng sau: chưa đồng ý thì không gửi gì tới máy chủ.</summary>
        internal void Open()
        {
            _launch = LaunchScreen.Create();
            DontDestroyOnLoad(_launch.transform.root.gameObject);
            if (LegalConsentStore.Needed) _launch.Legal(Begin);
            else Begin();
        }

        void Begin()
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
                // The destination is a validated, operator-configured origin. It is
                // not editable and never shown: players only see "Dravio".
                _launch.Invite(_inviteError, SubmitInvite);
                _inviteError = null;
                return;
            }
            _awaitInvite = false;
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
            _superseded = false;
            _launch.Progress(BootStep.Session, Retrying);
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
        readonly CampaignReconnect _startupRetry = new CampaignReconnect();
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
            if (_request == null && _startupRetry.Expired(now))
            {
                // Hết 30 giây tự thử: giờ mới đưa hộp lỗi có nút.
                _startupRetry.Reset();
                ShowError("DISCONNECTED");
            }
            if (_startupInterrupted && _request?.IsCompleted == true)
            {
                _startupInterrupted = false;
                _request = null;
                Failed("DISCONNECTED");
                Begin();
                return;
            }
#endif
            if (_ready != null)
            {
                // Khung trước đã vẽ "Đang dựng đảo…"; phần dựng nặng chạy dưới đúng hình đó.
                var island = _ready;
                _ready = null;
                Bootstrap.EnterIsland(gameObject, _connection, island, _pending);
                _connection = null; // CommandBus owns the live connection.
                _activeToken = null;
                enabled = false;
                Destroy(this);
                return;
            }
            if (_request == null || !_request.IsCompleted) return;
            var first = _request.Status == TaskStatus.RanToCompletion ? _request.Result : null;
            _request = null;
            if (first?.State == null || first.Error != null || first.Receipt != null) { Failed(first?.Error); return; }
            _ready = first;
            _launch.Progress(BootStep.Island);
        }

        void Failed(string code)
        {
#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
            if (CampaignReconnect.Transient(code) && RealmInvitePolicy.ValidToken(_activeToken))
                _startupRetry.Failed(Time.realtimeSinceStartupAsDouble, .5, stagingP1: true);
            else _startupRetry.Reset();
#endif
            _superseded = code == "PENDING_SUPERSEDED" && _pending?.Superseded != null;
            if (_superseded)
            {
                _acknowledgement = _pending.Superseded;
                _ackScope = _connection.PendingScope;
            }
            _connection?.Dispose();
            _connection = null;
            if (code == "AUTH_REQUIRED" && !string.IsNullOrEmpty(_realmUrl))
            {
                // Do not retry a rejected bearer automatically. The player can
                // enter a replacement without changing the configured Realm.
                _activeToken = null;
                _inviteError = PlayerError.Key(code);
                Begin();
                return;
            }
            if (Retrying) _launch.Progress(BootStep.Session, true, Begin);
            else ShowError(code);
        }

        /// <summary>Đang trong 30 giây tự nối lại (chỉ bản Android thử).</summary>
        bool Retrying
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
                return _startupRetry.InGrace(Time.realtimeSinceStartupAsDouble);
#else
                return false;
#endif
            }
        }

        void ShowError(string code) => _launch.Error(PlayerError.TitleKey(code),
            string.IsNullOrEmpty(code) ? "ui.campaign.failed" : PlayerError.Key(code),
            _superseded ? "ui.campaign.use_server" : "ui.btn.retry", Begin);

        void OnDisable()
        {
            _connection?.Dispose();
            _activeToken = null;
        }

        void OnDestroy()
        {
            if (_launch != null) _launch.Close();
        }

        void SubmitInvite(string code)
        {
            if (!_awaitInvite || !RealmInvitePolicy.ValidToken(code)) return;
            _activeToken = code;
            Begin();
        }
    }
}
#endif
