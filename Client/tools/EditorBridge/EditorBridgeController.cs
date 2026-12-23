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
    // Public reflection facade exposes redacted state and tasks, not Unity objects
    // or credentials. One operation at a time; Editor reads state after completion.
    public sealed partial class EditorBridgeController : IDisposable
    {
        const string Version = "unity-editor-local";
        readonly EditorConnection descriptor;
        readonly SliceCodec codec;
        readonly LocalPasswordAuth auth;
        readonly LocalSliceHttp http;
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        IPendingCommandStore? store;
        readonly Func<string, SliceCodec, IPendingCommandStore> storeFactory;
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
        readonly EditorReceiptOutbox receipts = new EditorReceiptOutbox();
        readonly EditorReadClock readClock = new EditorReadClock();
        readonly EditorFeedReceiptProbe feedProbe = new EditorFeedReceiptProbe();
        bool disposed;
        int busy;
        long failureVersion;
        LocalConnectionReason connectionReason;
        string audit = "Local Editor bridge: not connected.";

        public EditorBridgeController(string descriptorPath, string repositoryRoot)
            : this(descriptorPath, repositoryRoot, (uid, c) => new WindowsPendingStore(uid, c)) { }

        // DotnetTests can use an in-memory pending store. The public Editor
        // constructor always uses Windows DPAPI.
        internal EditorBridgeController(string descriptorPath, string repositoryRoot,
            Func<string, SliceCodec, IPendingCommandStore> storeFactory)
        {
            this.storeFactory = storeFactory;
            descriptor = EditorConnection.Load(descriptorPath, repositoryRoot);
            codec = new SliceCodec(File.ReadAllBytes(Path.Combine(repositoryRoot, "GameData",
                "contracts", "vertical-slice-v1", "schema.json")), allowLocalP1: true, allowLocalBattle: descriptor.PveEngine,
                allowCollectAll: descriptor.SupportsCollectAll, allowHatch: descriptor.SupportsHatch);
            auth = new LocalPasswordAuth(descriptor.Auth, descriptor.Key);
            http = new LocalSliceHttp(descriptor.Api, codec);
        }

        CancellationToken Ct => lifetime.Token;
        LocalConnectionReason Reason => session?.StorageBlocked == true ? LocalConnectionReason.StorageUnavailable : connectionReason;
        bool HasReadyCheckpoint => session?.CanStart == true && session.View != null && driver != null &&
            challenge == null && confirmation == null && takeoverReceipt == null && Reason == LocalConnectionReason.None;
        public bool TutorialCompleted => session?.View?.TutorialDone == true;
        public bool CanAdvanceTutorial => !disposed && Volatile.Read(ref busy) == 0 &&
            HasReadyCheckpoint && !TutorialCompleted;
        public string Status
        {
            get
            {
                var v = session?.View;
                string snapshot = v == null ? "No published checkpoint." :
                    $"TUT {v.CompletedSteps.Count}/11 | epoch {v.Epoch} | revision {v.Revision} | food {v.ResourceById("food").Amount} | dragons {v.ActiveDragons.Count}";
                return audit + "\n" + snapshot +
                    $"\nReady to start: {session?.CanStart == true}; pending: {session?.HasPending == true}; storage blocked: {session?.StorageBlocked == true}" +
                    $"\nTakeover challenge: {challenge?.ExpectedPreviousEpoch?.ToString() ?? "-"}; confirmation pending: {confirmation != null}; read after takeover: {takeoverReceipt != null}" +
                    $"\nNext committed feed receipt probe armed: {feedProbe.Armed}";
            }
        }

        // Called only after the awaited operation has finished, from the
        // owning main thread. No raw receipt or secret crosses the boundary.
        public string ExportFrame()
        {
            if (disposed || Volatile.Read(ref busy) != 0) throw new InvalidOperationException("Bridge busy");
            var v = session?.View;
            var frame = new LocalTransportFrame
            {
                HasSnapshot = v != null, Snapshot = v == null ? null : EditorSnapshotMapper.Map(v),
                CanStart = HasReadyCheckpoint, SupportsCollectAll = descriptor.SupportsCollectAll,
                SupportsHatch = descriptor.SupportsHatch, HatchPreview = HasReadyCheckpoint ? hatchPreview : null,
                Pending = session?.HasPending == true, StorageBlocked = session?.StorageBlocked == true,
                TakeoverRequired = challenge != null,
                CanRecoverTakeover = confirmation != null || takeoverReceipt != null,
                Status = Status, ConnectionReason = Reason
            };
            readClock.Attach(frame, session?.Checkpoint, session?.IsSynchronized == true);
            AttachBattle(frame);
            return receipts.Export(frame);
        }

        public Task<string> SendStep(string endpoint) => Run(() => AdvanceTutorial(endpoint, requireEndpoint: true));

        LocalP1Command Selection(LocalP1Action action, string uid, long epoch, long config, long revision,
            long asOf, string? target = null, string? period = null, string? definition = null, int x = 0, int y = 0, int rotation = 0)
            => new LocalP1Command { Action = action, Uid = uid, Epoch = epoch, ConfigVersion = config,
                Revision = revision, AsOfMilliseconds = asOf, TargetId = target!, PeriodId = period!,
                DefinitionId = definition!, X = x, Y = y, Rotation = rotation };

        public Task<string> CollectBuilding(string uid, long epoch, long config, long revision, long asOf, string id) =>
            Run(() => SubmitP1(Selection(LocalP1Action.CollectBuilding, uid, epoch, config, revision, asOf, target: id)));
        public Task<string> CollectAll(string uid, long epoch, long config, long revision, long asOf) =>
            Run(() => SubmitP1(Selection(LocalP1Action.CollectAll, uid, epoch, config, revision, asOf)));
        public Task<string> CreateBuilding(string uid, long epoch, long config, long revision, long asOf,
            string definition, int x, int y, int rotation) =>
            Run(() => SubmitP1(Selection(LocalP1Action.CreateBuilding, uid, epoch, config, revision, asOf,
                definition: definition, x: x, y: y, rotation: rotation)));
        public Task<string> UpgradeBuilding(string uid, long epoch, long config, long revision, long asOf, string id) =>
            Run(() => SubmitP1(Selection(LocalP1Action.UpgradeBuilding, uid, epoch, config, revision, asOf, target: id)));
        public Task<string> ClaimQuest(string uid, long epoch, long config, long revision, long asOf, string id, string period) =>
            Run(() => SubmitP1(Selection(LocalP1Action.ClaimQuest, uid, epoch, config, revision, asOf, target: id, period: period)));
        public Task<string> FeedDragon(string uid, long epoch, long config, long revision, long asOf, string id, long foodQuantity) =>
            Run(() =>
            {
                var command = Selection(LocalP1Action.FeedDragon, uid, epoch, config, revision, asOf, target: id);
                command.FoodQuantity = foodQuantity;
                return SubmitP1(command);
            });

        async Task SubmitP1(LocalP1Command selection, LocalHatchPreview? preview = null)
        {
            if (session?.CanStart != true || session.View == null || driver == null)
                throw new InvalidOperationException("No coherent writable checkpoint");
            if (selection.Action == LocalP1Action.CollectAll && !descriptor.SupportsCollectAll)
                throw new InvalidOperationException("This fixture does not support bulk harvest");
            if (selection.IsHatch && (!descriptor.SupportsHatch || !HasReadyCheckpoint))
                throw new InvalidOperationException("Hatching unavailable");
            var plan = EditorP1Plan.Build(session.View, selection, preview);
            if (selection.Action == LocalP1Action.HatchPreview)
            {
                await ReadHatchPreview(session.View, selection.TargetId, plan.Payload);
                return;
            }
            long observed = failureVersion;
            var result = await driver.Submit(plan.Endpoint, plan.Payload, Ct);
            ObserveOutcome(result.Status, observed);
            if (result.Status == LocalTutorialTransport.Outcome.Terminal)
            {
                CaptureReceipt(plan.Endpoint, result.Receipt!.Value, plan.Payload, selection.ConfigVersion);
                await Read(false);
            }
            audit = plan.Endpoint + " " + result.Status + "; " + audit;
        }

        async Task<string> Run(Func<Task> operation)
        {
            if (disposed || Interlocked.CompareExchange(ref busy, 1, 0) != 0)
                return "Unavailable or operation in progress.";
            // A preview can only confirm the immediately following operation.
            hatchPreview = null;
            long observed = failureVersion;
            try { await operation(); }
            catch (Exception e)
            {
                // Never emit exception.Message, request body, URL, path, JWT,
                // credentials or SQL. Failure is not a terminal game receipt.
                if (failureVersion == observed) RecordFailure(e);
                audit = Reason + "; writes blocked pending recovery.";
            }
            finally
            {
                if (Reason != LocalConnectionReason.None) session?.InvalidateTransport();
                Volatile.Write(ref busy, 0);
                if (disposed) Release();
            }
            return disposed ? "Closed." : Status;
        }

        void RecordFailure(Exception error, LocalConnectionReason? known = null)
        {
            connectionReason = known ?? LocalFailure.Classify(error, Ct.IsCancellationRequested);
            failureVersion++;
        }

        // The transport deliberately turns expected I/O exceptions into an
        // Unknown/ReadFailed outcome. Capture only the typed redacted reason
        // before it does so, without consuming or changing its sealed command.
        async Task<T> Observe<T>(Func<Task<T>> operation)
        {
            try { return await operation(); }
            catch (Exception error) { RecordFailure(error); throw; }
        }

        void ObserveOutcome(LocalTutorialTransport.Outcome outcome, long observed)
        {
            if (outcome == LocalTutorialTransport.Outcome.Ready || outcome == LocalTutorialTransport.Outcome.Syncing)
                connectionReason = LocalConnectionReason.None;
            else if ((outcome == LocalTutorialTransport.Outcome.ReadFailed || outcome == LocalTutorialTransport.Outcome.Unknown) &&
                     failureVersion == observed)
                RecordFailure(new FormatException("Unaccepted local response"));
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
            if (store == null)
            {
                try { store = storeFactory(next.Uid, codec); }
                catch (Exception error) { RecordFailure(error, LocalConnectionReason.StorageUnavailable); throw; }
            }
            if (session == null) session = new TutorialClientSession(codec, store);
            handshake = new LocalSessionHandshake(codec, http, next, Version);
            var p = await handshake.Bootstrap(Ct);
            if (p.Checkpoint != null) await Bind(p.Checkpoint);
            else if (p.ExpectedPreviousEpoch.HasValue)
            {
                challenge = p;
                connectionReason = LocalConnectionReason.None;
                audit = "takeover_required: no new binding. Confirm explicitly.";
            }
            else { connectionReason = LocalConnectionReason.FixtureDenied; audit = "Bootstrap rejected; no binding."; }
        }

        async Task Bind(ReadCheckpoint checkpoint)
        {
            if (login == null || session == null || checkpoint.Uid != login.Uid || checkpoint.Config != descriptor.Config)
                throw new FormatException("Verified local config mismatch");
            feedProbe.Clear(); // A new binding must not inherit an armed diagnostic.
            session.InstallVerifiedBinding(login.Uid, checkpoint.Epoch, checkpoint.Config);
            var bound = login;
            var epoch = checkpoint.Epoch;
            driver = new LocalTutorialTransport(session, bound.Uid, epoch, Version,
                (ticket, ct) => Observe(() => http.Send(ticket.Endpoint, ticket.CopyRequest(), bound.AccessToken, ct)),
                (ticket, ct) => Observe(async () =>
                {
                    var receipt = await http.SendMutation(ticket, bound.AccessToken, ct);
                    if (feedProbe.Consume(ticket.Command.Endpoint, receipt.GetProperty("status").GetString()!))
                    {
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
                }));
            boundLogin = bound;
            await Read(true);
        }

        async Task Read(bool full)
        {
            if (driver == null || session == null) throw new InvalidOperationException("No verified binding");
            long observed = failureVersion;
            var r = await driver.Refresh(full, Ct);
            ObserveOutcome(r.Status, observed);
            battle?.ObserveRead();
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
        void CaptureReceipt(string endpoint, JsonElement receipt, byte[]? payload = null, long? requestConfigVersion = null)
        {
            bool committed = receipt.GetProperty("status").GetString() == "committed";
            var action = EditorActionReceipt.Project(session!.View!, endpoint, receipt, payload, requestConfigVersion);
            receipts.RecordAction(action);
            bool harvest = endpoint == "building.collect" || endpoint == "building.collect_all";
            if (!committed || (!harvest && endpoint != "quest.claim" && endpoint != "battle.resolve")) return;
            var result = receipt.GetProperty("result");
            RewardReceipt.Entry[] entries;
            if (harvest)
                entries = EditorActionReceipt.Collected(result);
            else
            {
                var grants = result.GetProperty("grants");
                entries = grants.GetProperty("resources").EnumerateArray()
                    .Select(e => new RewardReceipt.Entry { Kind = "resource", Id = e.GetProperty("resource_id").GetString()!, Amount = e.GetProperty("amount").GetInt64() })
                    .Concat(grants.GetProperty("items").EnumerateArray()
                        .Select(e => new RewardReceipt.Entry { Kind = "item", Id = e.GetProperty("item_id").GetString()!, Amount = e.GetProperty("quantity").GetInt64() }))
                    .Concat(grants.GetProperty("gear_instance_ids").EnumerateArray()
                        .Select(e => new RewardReceipt.Entry { Kind = "gear", Id = e.GetString()!, Amount = 1 }))
                    .Concat(grants.GetProperty("entitlement_ids").EnumerateArray()
                        .Select(e => new RewardReceipt.Entry { Kind = "entitlement", Id = e.GetString()!, Amount = 1 })).ToArray();
            }
            if (entries.Length == 0) return;
            receipts.RecordReward(new RewardReceipt { RequestId = receipt.GetProperty("request_id").GetString()!, Endpoint = endpoint,
                Revision = receipt.GetProperty("revision").GetInt64(), Entries = entries }, action);
        }

        async Task Submit(bool loseFeed, string? endpoint = null, bool requireEndpoint = false)
        {
            if (session?.CanStart != true || session.View == null || driver == null)
                throw new InvalidOperationException("No coherent writable checkpoint");
            var next = EditorTutorialPlan.Next(session.View, descriptor.ApprovedName);
            if (requireEndpoint && endpoint != next.Endpoint)
                throw new InvalidOperationException("Unexpected tutorial endpoint");
            if (loseFeed && next.Endpoint != "tutorial.feed") throw new InvalidOperationException("Fault probe is feed only");
            if (loseFeed) feedProbe.Arm();
            try
            {
                long observed = failureVersion;
                var result = await driver.Submit(next.Endpoint, next.Payload, Ct);
                ObserveOutcome(result.Status, observed);
                if (result.Status == LocalTutorialTransport.Outcome.Terminal)
                {
                    var receipt = result.Receipt!.Value;
                    string status = receipt.GetProperty("status").GetString()!;
                    string id = receipt.GetProperty("request_id").GetString()!;
                    CaptureReceipt(next.Endpoint, receipt);
                    await Read(false);
                    audit = next.Endpoint + " " + status + "; request_id=" + id + "; " + audit;
                }
                else if (loseFeed && lostCommand != null)
                    audit = "Deliberate lost feed receipt; sealed pending " + lostCommand.RequestId + ". Refresh/reconnect then retry; no new ID.";
                else audit = next.Endpoint + " " + result.Status + "; resolve pending before another write.";
            }
            finally { if (loseFeed) feedProbe.Clear(); }
        }
        public Task<string> Next() => Run(() => AdvanceTutorial(null, requireEndpoint: false));

        async Task AdvanceTutorial(string? endpoint, bool requireEndpoint)
        {
            // The island callback and the diagnostic button share the same
            // checkpoint guard. Completion must not plan a new write, and a
            // stale tap cannot discard pending or replace a recovery reason.
            if (!HasReadyCheckpoint) return;
            if (TutorialCompleted)
            {
                audit = "Tutorial complete (11/11).";
                return;
            }
            await Submit(false, endpoint, requireEndpoint);
        }
        public Task<string> LoseFeedReceipt() => Run(async () =>
        {
            if (session?.CanStart != true || session.View == null || driver == null)
                throw new InvalidOperationException("No coherent writable checkpoint");
            if (session.View.CompletedSteps.Count == 11)
            {
                feedProbe.Arm();
                audit = "Manual feed receipt probe armed. Return to the island, select a dragon and confirm a quantity. The next committed feeding receipt is withheld once.";
                return;
            }
            await Submit(true);
        });
        public Task<string> RetryPending() => Run(async () =>
        {
            if (session == null || driver == null || !session.HasPending)
                throw new InvalidOperationException("No unresolved mutation");
            // A sealed battle is recovered by its own flow (pending/poll aware),
            // never by the tutorial driver's terminal-only dispatch.
            if (session.Gate.HasBattlePending) { await ResumeBattle(); return; }
            await Read(false);
            if (!session.IsSynchronized) return;
            if (!session.HasPending) { audit = "Known terminal reconciled; no resend."; return; }
            var saved = store!.Load(login!.Uid);
            if (saved == null) throw new InvalidOperationException("Sealed identity absent");
            bool probe = lostCommand != null;
            long observed = failureVersion;
            var r = await driver.RetryPending(Ct);
            ObserveOutcome(r.Status, observed);
            if (r.Status == LocalTutorialTransport.Outcome.Terminal)
            {
                var receipt = r.Receipt!.Value;
                if (receipt.GetProperty("request_id").GetString() != saved.RequestId)
                    throw new FormatException("Retry ID changed");
                bool matched = probe && lostCommand == null;
                CaptureReceipt(saved.Endpoint, receipt, saved.CopyPayload(), saved.ConfigVersion);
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
            (store as IDisposable)?.Dispose(); http.Dispose(); auth.Dispose(); lifetime.Dispose();
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; lifetime.Cancel();
            if (Volatile.Read(ref busy) == 0) Release();
        }
    }
}
