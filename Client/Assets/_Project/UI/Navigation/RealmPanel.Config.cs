#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEngine;
using Dravio.Core.Text;
using Dravio.Domain.State;

namespace Dravio.UI.Navigation
{
    // Balance config hand-off and operator mail on the realm socket.
    // Downloads run off the Unity loop; a verified bundle takes effect only at
    // the next scene transition (opening the realm view), or at once when the
    // server's 15-minute grace window has ended (CONFIG_UPDATE_REQUIRED).
    public sealed partial class RealmPanel
    {
        [Serializable] sealed class ConfigRequest : ActionRequest { public int version; }
#pragma warning disable 0649 // JsonUtility reads server-owned projections.
        [Serializable] sealed class ConfigBeat
        {
            public int config_version, config_bytes, config_previous;
            public string config_sha256, config_url;
            public long config_grace_until;
        }
        [Serializable] sealed class Mail { public string id, template, restoredTo; public long at; public bool read; }
#pragma warning restore 0649

        static readonly ConfigHandoff Configs = new ConfigHandoff();
        static readonly ConcurrentQueue<(int version, byte[] data)> Fetched = new ConcurrentQueue<(int, byte[])>();
        static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        int _reportedConfig;

        static long Seconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        static void ConfigTransition() => Configs.ApplyAtTransition();

        static void ObserveConfig(ConfigBeat beat)
        {
            if (beat == null || beat.config_version <= 0) return;
            string url = Configs.Observe(beat.config_version, beat.config_sha256, beat.config_bytes, beat.config_url, Seconds);
            if (url == null) return;
            int version = beat.config_version, limit = beat.config_bytes;
            _ = Task.Run(async () =>
            {
                byte[] data = null;
                try
                {
                    using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
                    if (response.IsSuccessStatusCode && response.Content.Headers.ContentLength is long n && n == limit)
                        data = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                }
                catch (Exception) { /* Retried with backoff; no URL or body is logged. */ }
                Fetched.Enqueue((version, data));
            });
        }

        void PumpConfig()
        {
            while (Fetched.TryDequeue(out var item))
                if (item.data == null) Configs.Failed(item.version, Seconds);
                else Configs.Deliver(item.version, item.data, Seconds);
            // Report the version this session actually runs once the socket is idle.
            if (_frame != null && _pending == null && _reportedConfig != Configs.Applied &&
                Send(new ConfigRequest { op = "config", version = Configs.Applied }))
                _reportedConfig = Configs.Applied;
        }

        // Grace window over: switch now if the bundle is ready, then reconnect.
        void ForceConfig()
        {
            // Report again only if the version changed; never loop on a refusal.
            if (Configs.ApplyAtTransition()) _reportedConfig = 0;
        }

        void MailLines()
        {
            if (_frame.mail == null || _frame.mail.Length == 0) return;
            Line(_list, Loc.Get("ui.realm.mail.title"), true);
            foreach (var mail in _frame.mail)
            {
                var row = Card(_list, false);
                string body = mail.template == "restore_notice"
                    ? Loc.Format("ui.realm.mail.restore", Loc.Current, ("time", mail.restoredTo))
                    : Loc.Get("ui.realm.mail.maintenance");
                Line(row, DateStamp(mail.at) + (mail.read ? "" : " •"), true);
                Line(row, body);
                if (!mail.read)
                {
                    string id = mail.id;
                    Button(row, Loc.Get("ui.realm.mail.read"), "mail.read." + id,
                        () => Send(new TargetRequest { op = "mail_read", id = id }), false);
                }
            }
        }
    }
}
#endif
