using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    // Public reflection facade contains only strings/tasks, not Unity objects or
    // credentials. One operation at a time; Editor reads Status after completion.
    public sealed class EditorBridgeController : IDisposable
    {
        const string Version = "unity-editor-local";
        readonly EditorConnection descriptor;
        readonly SliceCodec codec;
        readonly LocalPasswordAuth auth;
        readonly LocalSliceHttp http;
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        WindowsPendingStore? store;
        TutorialClientSession? session;
        LocalPasswordAuth.VerifiedLogin? login, boundLogin, staleLogin;
        LocalSessionHandshake? handshake;
        LocalSessionHandshake.Probe? challenge;
        LocalSessionHandshake.Confirmation? confirmation;
        LocalSessionHandshake.TakeoverReceipt? takeoverReceipt;
        LocalTutorialTransport? driver;
        long staleEpoch, staleConfig, staleRevision;
        PendingCommand? lostCommand;
        string? lostReceipt;
        RewardReceipt? collection;
        bool drop, disposed;
        int busy;
        string audit = "Local Editor bridge: not connected.";

        public EditorBridgeController(string descriptorPath, string repositoryRoot)
        {
            descriptor = EditorConnection.Load(descriptorPath, repositoryRoot);
            codec = new SliceCodec(File.ReadAllBytes(Path.Combine(repositoryRoot, "GameData",
                "contracts", "vertical-slice-v1", "schema.json")));
            auth = new LocalPasswordAuth(descriptor.Auth, descriptor.Key);
            http = new LocalSliceHttp(descriptor.Api, codec);
        }

        CancellationToken Ct => lifetime.Token;
        public string Status
        {
            get
            {
                var v = session?.View;
                string snapshot = v == null ? "No published checkpoint." :
                    $"TUT {v.CompletedSteps.Count}/11 | epoch {v.Epoch} | revision {v.Revision} | food {v.ResourceById("food").Amount} | dragons {v.ActiveDragons.Count}";
                return audit + "\n" + snapshot +
                    $"\nReady to start: {session?.CanStart == true}; pending: {session?.HasPending == true}; storage blocked: {session?.StorageBlocked == true}" +
                    $"\nTakeover challenge: {challenge?.ExpectedPreviousEpoch?.ToString() ?? "-"}; confirmation pending: {confirmation != null}; read after takeover: {takeoverReceipt != null}";
            }
        }

        // Called only after the awaited operation has finished, from the
        // owning main thread. No raw receipt or secret crosses the boundary.
        public string ExportFrame()
        {
            if (disposed || Volatile.Read(ref busy) != 0) throw new InvalidOperationException("Bridge busy");
            var v = session?.View;
            var display = collection != null && v != null && v.Revision >= collection.Revision && session?.IsSynchronized == true && challenge == null && confirmation == null && takeoverReceipt == null ? collection : null;
            var raw = EditorSnapshotMapper.Serialize(new LocalTransportFrame
            {
                HasSnapshot = v != null, Snapshot = v == null ? null : EditorSnapshotMapper.Map(v),
                CanStart = session?.CanStart == true && driver != null && challenge == null &&
                    confirmation == null && takeoverReceipt == null,
                Pending = session?.HasPending == true, StorageBlocked = session?.StorageBlocked == true,
                TakeoverRequired = challenge != null,
                CanRecoverTakeover = confirmation != null || takeoverReceipt != null,
                Status = Status, Rewards = display
            });
            if (display != null) collection = null;
            return raw;
        }

        public Task<string> SendStep(string endpoint) => Run(async () =>
        {
            if (session?.CanStart != true || session.View == null || driver == null)
                throw new InvalidOperationException("No coherent writable checkpoint");
            var next = EditorTutorialPlan.Next(session.View, descriptor.ApprovedName);
            if (endpoint != next.Endpoint) throw new InvalidOperationException("Unexpected tutorial endpoint");
            await Submit(false);
        });

        async Task<string> Run(Func<Task> operation)
        {
            if (disposed || Interlocked.CompareExchange(ref busy, 1, 0) != 0)
                return "Unavailable or operation in progress.";
            try { await operation(); }
            catch (Exception e)
            {
                // Never emit exception.Message, request body, URL, path, JWT,
                // credentials or SQL. Failure is not a terminal game receipt.
                audit = e is LocalStatusException status ? "HTTP " + (int)status.Code + "; writes blocked pending recovery." :
                    e.GetType().Name + "; operation did not complete.";
            }
            finally
            {
                Volatile.Write(ref busy, 0);
                if (disposed) Release();
            }
            return disposed ? "Closed." : Status;
        }

        public Task<string> Connect() => Run(async () =>
        {
            if (login != null || confirmation != null || takeoverReceipt != null)
                throw new InvalidOperationException("Already connected; use recovery");
            await NewLogin();
        });

        public Task<string> NewSession() => Run(async () =>
        {
            if (confirmation != null || takeoverReceipt != null)
                throw new InvalidOperationException("Resolve takeover first");
            await NewLogin();
        });

        async Task NewLogin()
        {
            // Even if password login fails, old callbacks/permission are fenced.
            session?.InvalidateTransport(); driver = null;
            challenge = null; handshake = null;
            var next = await auth.Login(descriptor.Email, descriptor.Password, Ct);
            Ct.ThrowIfCancellationRequested();
            if (login != null && login.Uid != next.Uid) throw new InvalidOperationException("UID changed");
            if (boundLogin != null && session?.Checkpoint != null)
            {
                staleLogin = boundLogin; staleEpoch = session.Checkpoint.Epoch;
                staleConfig = session.Checkpoint.Config; staleRevision = session.Checkpoint.Revision;
            }
            login = next;
            if (store == null) store = new WindowsPendingStore(next.Uid, codec);
            if (session == null) session = new TutorialClientSession(codec, store);
            handshake = new LocalSessionHandshake(codec, http, next, Version);
            var p = await handshake.Bootstrap(Ct);
            if (p.Checkpoint != null) await Bind(p.Checkpoint);
            else if (p.ExpectedPreviousEpoch.HasValue)
            {
                challenge = p;
                audit = "takeover_required: no new binding. Confirm explicitly.";
            }
            else audit = "Bootstrap rejected; no binding.";
        }

        async Task Bind(ReadCheckpoint checkpoint)
        {
            if (login == null || session == null || checkpoint.Uid != login.Uid || checkpoint.Config != descriptor.Config)
                throw new FormatException("Verified local config mismatch");
            session.InstallVerifiedBinding(login.Uid, checkpoint.Epoch, checkpoint.Config);
            var bound = login;
            var epoch = checkpoint.Epoch;
            driver = new LocalTutorialTransport(session, bound.Uid, epoch, Version,
                (ticket, ct) => http.Send(ticket.Endpoint, ticket.CopyRequest(), bound.AccessToken, ct),
                async (ticket, ct) =>
                {
                    var receipt = await http.SendMutation(ticket, bound.AccessToken, ct);
                    if (drop && ticket.Command.Endpoint == "tutorial.feed" && receipt.GetProperty("status").GetString() == "committed")
                    {
                        drop = false;
                        lostCommand = ticket.Command;
                        lostReceipt = receipt.GetRawText();
                        throw new IOException("Deliberate lost receipt after real HTTP commit");
                    }
                    if (lostCommand != null && ticket.Command.RequestId == lostCommand.RequestId)
                    {
                        if (ticket.Command.Endpoint != lostCommand.Endpoint ||
                            ticket.Command.ConfigVersion != lostCommand.ConfigVersion ||
                            ticket.Command.ExpectedRevision != lostCommand.ExpectedRevision ||
                            !ticket.Command.CopyPayload().SequenceEqual(lostCommand.CopyPayload()) ||
                            receipt.GetRawText() != lostReceipt)
                            throw new FormatException("Exact retry evidence mismatch");
                        audit = "Exact retry: same request identity and receipt.";
                        lostCommand = null; lostReceipt = null;
                    }
                    return receipt;
                });
            boundLogin = bound;
            await Read(true);
        }

        async Task Read(bool full)
        {
            if (driver == null || session == null) throw new InvalidOperationException("No verified binding");
            var r = await driver.Refresh(full, Ct);
            audit = "Read " + r.Status + (full ? " (bootstrap)" : " (delta)");
        }
        public Task<string> Refresh() => Run(() => Read(false));
        public Task<string> Reconnect() => Run(async () =>
        {
            if (session == null || driver == null) throw new InvalidOperationException("No binding");
            session.InvalidateTransport(); // same token, no automatic takeover
            await Read(true);
        });

        public Task<string> ConfirmTakeover() => Run(async () =>
        {
            if (handshake == null) throw new InvalidOperationException("No challenge");
            if (takeoverReceipt == null)
            {
                if (confirmation == null)
                {
                    if (challenge == null) throw new InvalidOperationException("No current challenge");
                    confirmation = handshake.Confirm(challenge);
                }
                try { takeoverReceipt = await handshake.Execute(confirmation, Ct); }
                catch (InvalidOperationException)
                {
                    // Handshake rejected this confirmation; require a fresh,
                    // explicit login/challenge rather than issuing a new ID.
                    confirmation = null; challenge = null;
                    throw;
                }
                confirmation = null; challenge = null;
            }
            var checkpoint = await handshake.ReadAfterTakeover(takeoverReceipt, Ct);
            await Bind(checkpoint);
            takeoverReceipt = null;
        });

        // Called only after the strict tutorial transport accepted a terminal
        // receipt. Project actual collected rows; no wallet-delta arithmetic.
        void CaptureCollection(string endpoint, JsonElement receipt)
        {
            if (endpoint != "building.collect" || receipt.GetProperty("status").GetString() != "committed") return;
            var entries = receipt.GetProperty("result").GetProperty("entries").EnumerateArray()
                .Select(e => new RewardReceipt.Entry
                { Kind = "resource", Id = e.GetProperty("resource_id").GetString(), Amount = e.GetProperty("collected").GetInt64() })
                .Where(e => e.Amount > 0).ToArray();
            if (entries.Length == 0) return;
            collection = new RewardReceipt { RequestId = receipt.GetProperty("request_id").GetString(), Endpoint = endpoint,
                Revision = receipt.GetProperty("revision").GetInt64(), Entries = entries };
        }

        async Task Submit(bool loseFeed)
        {
            if (session?.CanStart != true || session.View == null || driver == null)
                throw new InvalidOperationException("No coherent writable checkpoint");
            var next = EditorTutorialPlan.Next(session.View, descriptor.ApprovedName);
            if (loseFeed && next.Endpoint != "tutorial.feed") throw new InvalidOperationException("Fault probe is feed only");
            drop = loseFeed;
            try
            {
                var result = await driver.Submit(next.Endpoint, next.Payload, Ct);
                if (result.Status == LocalTutorialTransport.Outcome.Terminal)
                {
                    var receipt = result.Receipt!.Value;
                    string status = receipt.GetProperty("status").GetString()!;
                    string id = receipt.GetProperty("request_id").GetString()!;
                    CaptureCollection(next.Endpoint, receipt);
                    await Read(false);
                    audit = next.Endpoint + " " + status + "; request_id=" + id + "; " + audit;
                }
                else if (loseFeed && lostCommand != null)
                    audit = "Deliberate lost feed receipt; sealed pending " + lostCommand.RequestId + ". Refresh/reconnect then retry; no new ID.";
                else audit = next.Endpoint + " " + result.Status + "; resolve pending before another write.";
            }
            finally { drop = false; }
        }
        public Task<string> Next() => Run(() => Submit(false));
        public Task<string> LoseFeedReceipt() => Run(() => Submit(true));
        public Task<string> RetryPending() => Run(async () =>
        {
            if (session == null || driver == null || !session.HasPending)
                throw new InvalidOperationException("No unresolved mutation");
            await Read(false);
            if (!session.IsSynchronized) return;
            if (!session.HasPending) { audit = "Known terminal reconciled; no resend."; return; }
            var saved = store!.Load(login!.Uid);
            if (saved == null) throw new InvalidOperationException("Sealed identity absent");
            bool probe = lostCommand != null;
            var r = await driver.RetryPending(Ct);
            if (r.Status == LocalTutorialTransport.Outcome.Terminal)
            {
                var receipt = r.Receipt!.Value;
                if (receipt.GetProperty("request_id").GetString() != saved.RequestId)
                    throw new FormatException("Retry ID changed");
                bool matched = probe && lostCommand == null;
                CaptureCollection(saved.Endpoint, receipt);
                await Read(false);
                audit = (matched ? "Exact lost-receipt replay verified. " : "Pending retry returned matching request_id. ") +
                    saved.RequestId + "; " + audit;
            }
            else audit = "Retry " + r.Status + "; pending retained.";
        });
        public Task<string> CheckStaleSession() => Run(async () =>
        {
            if (staleLogin == null || session?.View == null || session.View.Epoch <= staleEpoch)
                throw new InvalidOperationException("Explicit takeover required first");
            try
            {
                await http.Send("session.delta", JsonSerializer.SerializeToUtf8Bytes(new
                {
                    session_epoch = staleEpoch, config_version = staleConfig, since_revision = staleRevision
                }), staleLogin.AccessToken, Ct);
                session.InvalidateTransport();
                audit = "FAIL: old session was not denied; writes blocked.";
            }
            catch (LocalStatusException e) when (e.Code == HttpStatusCode.Conflict)
            { audit = "PASS stale-session denial: old binding HTTP 409."; }
        });

        void Release()
        {
            store?.Dispose(); http.Dispose(); auth.Dispose(); lifetime.Dispose();
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; lifetime.Cancel();
            if (Volatile.Read(ref busy) == 0) Release();
        }
    }
}
