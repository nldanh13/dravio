using System;
using System.Globalization;
using Dravio.Core.Navigation;
using UnityEngine;

namespace Dravio.App.Invites
{
    /// <summary>
    /// Adapter for a platform or vendor that can hand over a link after install
    /// (STOREFRONT-CPP-CSL.md §3). Swap or add sources without touching game code.
    /// </summary>
    public interface IDeferredLinkSource
    {
        /// <summary>Report at most one raw value (URL, referrer string or code), or null. May call back on any thread.</summary>
        void Request(Action<string> found);
    }

    public static class InviteConfiguration
    {
        // No reviewed invite domain (Universal Links / App Links association files) exists yet.
        // Until one does, only dravio://invite?code= and Play Install Referrer are accepted.
        public static readonly string ApprovedHost = null;
    }

    /// <summary>
    /// Collects a friend invite from a launch URL, a link opened while running, or the Play
    /// Install Referrer on first launch, then keeps it until account creation consumes it.
    /// The code only routes to a realm. It never signs in or grants anything on the client.
    /// </summary>
    public sealed class DeferredInviteIntake : MonoBehaviour
    {
        const string PendingKey = "dravio.invite.pending", SeenKey = "dravio.invite.pending_at", CheckedKey = "dravio.invite.referrer_checked";
        public const long PendingDays = 7;
        string _fromSource;
        readonly object _gate = new object();

        public static InviteLink Pending
        {
            get
            {
                if (!InviteLink.TryCode(PlayerPrefs.GetString(PendingKey, ""), out var invite)) return null;
                if (!long.TryParse(PlayerPrefs.GetString(SeenKey, "0"), NumberStyles.None, CultureInfo.InvariantCulture, out var at) ||
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds() - at > PendingDays * 86400)
                {
                    Consume();
                    return null;
                }
                return invite;
            }
        }

        public static event Action<InviteLink> Received;

        /// <summary>Call after the server accepted (or definitively refused) the code.</summary>
        public static void Consume()
        {
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.DeleteKey(SeenKey);
            PlayerPrefs.Save();
        }

        public static DeferredInviteIntake Attach(GameObject host) => host.AddComponent<DeferredInviteIntake>();

        void Start()
        {
            Accept(Application.absoluteURL);
            Application.deepLinkActivated += Accept;
            if (PlayerPrefs.GetInt(CheckedKey, 0) == 0)
            {
                PlayerPrefs.SetInt(CheckedKey, 1);
                PlayerPrefs.Save();
                foreach (var source in Sources())
                    source.Request(raw => { lock (_gate) _fromSource ??= raw; });
            }
        }

        void OnDestroy() => Application.deepLinkActivated -= Accept;

        // Vendor callbacks may arrive on a Java or native thread; PlayerPrefs is main-thread only.
        void Update()
        {
            string raw;
            lock (_gate) { raw = _fromSource; _fromSource = null; }
            if (raw != null) Accept(raw);
        }

        static IDeferredLinkSource[] Sources()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new IDeferredLinkSource[] { new PlayInstallReferrer() };
#else
            // iOS has no first-party deferred deep link. The invite page tells the player to tap
            // "Nhập mã mời" after install; a vendor SDK can be added here behind this interface.
            return Array.Empty<IDeferredLinkSource>();
#endif
        }

        void Accept(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return;
            if (!InviteLink.TryUrl(raw, InviteConfiguration.ApprovedHost, out var invite) &&
                !InviteLink.TryReferrer(raw, out invite) &&
                !InviteLink.TryCode(raw, out invite)) return;
            // First valid invite wins; a later link must not silently re-route a pending one.
            if (Pending != null) return;
            PlayerPrefs.SetString(PendingKey, invite.Value);
            PlayerPrefs.SetString(SeenKey, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            Received?.Invoke(invite);
        }

        /// <summary>Manual "Nhập mã mời" entry or paste. Same validation as links.</summary>
        public static bool Enter(string code, out InviteLink invite)
        {
            if (!InviteLink.TryCode(code, out invite)) return false;
            PlayerPrefs.SetString(PendingKey, invite.Value);
            PlayerPrefs.SetString(SeenKey, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            Received?.Invoke(invite);
            return true;
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>
    /// Google Play Install Referrer. Needs the com.android.installreferrer:installreferrer
    /// Gradle dependency; without it the class lookup fails and this source reports nothing.
    /// </summary>
    sealed class PlayInstallReferrer : IDeferredLinkSource
    {
        public void Request(Action<string> found)
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var api = new AndroidJavaClass("com.android.installreferrer.api.InstallReferrerClient");
                var client = api.CallStatic<AndroidJavaObject>("newBuilder", activity).Call<AndroidJavaObject>("build");
                client.Call("startConnection", new Listener(client, found));
            }
            catch (Exception) { found(null); }
        }

        sealed class Listener : AndroidJavaProxy
        {
            readonly AndroidJavaObject _client;
            readonly Action<string> _found;
            public Listener(AndroidJavaObject client, Action<string> found)
                : base("com.android.installreferrer.api.InstallReferrerStateListener") { _client = client; _found = found; }

            // Called on a Java thread.
            public void onInstallReferrerSetupFinished(int code)
            {
                string referrer = null;
                try
                {
                    if (code == 0) // InstallReferrerResponse.OK
                        using (var details = _client.Call<AndroidJavaObject>("getInstallReferrer"))
                            referrer = details.Call<string>("getInstallReferrer");
                }
                catch (Exception) { }
                finally
                {
                    try { _client.Call("endConnection"); } catch (Exception) { }
                }
                _found(referrer);
            }

            public void onInstallReferrerServiceDisconnected() { }
        }
    }
#endif
}
