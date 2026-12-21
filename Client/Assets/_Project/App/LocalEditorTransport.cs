#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.Domain.Fixtures;
using UnityEngine;

namespace Dravio.App
{
    /// <summary>Direct loopback adapter loaded only by the Editor. No DLL or
    /// credential is imported into Assets or distributed with a player.</summary>
    public sealed class LocalEditorTransport : ILocalBattleCommandTransport
    {
        const string Connection = "DRAVIO_EDITOR_CONNECTION";
        static string _library;
        static bool _resolverInstalled;
        readonly object _controller;
        readonly Type _type;
        readonly Stopwatch _clock = Stopwatch.StartNew();
        bool _disposed, _battleServed;
        LocalBattleFrame _battle;
        SliceSnapshot _shown;
        long _retryAt;

        LocalEditorTransport(object controller)
        {
            _controller = controller;
            _type = controller.GetType();
        }

        public static LocalEditorTransport Create()
        {
            string path = Environment.GetEnvironmentVariable(Connection);
            if (EditorLaunchPolicy.Select(Environment.GetEnvironmentVariable("DRAVIO_EDITOR_MODE"), path) != EditorLaunchMode.Local)
                throw new InvalidOperationException("Explicit local descriptor required");
            var client = Directory.GetParent(Application.dataPath);
            if (client == null || client.Parent == null) throw new InvalidOperationException("Repository unavailable");
            _library = Path.Combine(client.FullName, "Library", "DravioEditorBridge");
            if (!_resolverInstalled)
            {
                AppDomain.CurrentDomain.AssemblyResolve += Resolve;
                _resolverInstalled = true;
            }
            var asm = UnityEngine.Assemblies.CurrentAssemblies.LoadFromPath(Path.Combine(_library, "Dravio.LocalEditorBridge.dll"));
            var type = asm.GetType("Dravio.LocalEditorBridge.EditorBridgeController", true);
            // Descriptor validation and authentication happen inside the
            // existing strict adapter. Do not log reflection exceptions.
            return new LocalEditorTransport(Activator.CreateInstance(type, path, client.Parent.FullName));
        }

        static Assembly Resolve(object sender, ResolveEventArgs e)
        {
            var name = new AssemblyName(e.Name).Name;
            if (string.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                name.Contains("/") || name.Contains("\\") || name.Contains("..")) return null;
            string file = Path.Combine(_library, name + ".dll");
            return File.Exists(file) ? UnityEngine.Assemblies.CurrentAssemblies.LoadFromPath(file) : null;
        }

        async Task<LocalTransportFrame> Invoke(string method, object[] args)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(LocalEditorTransport));
            var call = _type.GetMethod(method, BindingFlags.Public | BindingFlags.Instance);
            if (call == null) throw new InvalidOperationException("Adapter must be rebuilt");
            await (Task<string>)call.Invoke(_controller, args);
            if (_disposed) throw new ObjectDisposedException(nameof(LocalEditorTransport));
            var raw = (string)_type.GetMethod("ExportFrame").Invoke(_controller, null);
            // Only plain field DTOs cross the assembly boundary, not tokens,
            // pending payloads or a second session implementation.
            var frame = JsonUtility.FromJson<LocalTransportFrame>(raw);
            Observe(frame);
            return frame;
        }

        static string Text(string s) => string.IsNullOrEmpty(s) ? null : s;

        // JsonUtility turns null strings into "": restore nulls for receipt facts.
        void Observe(LocalTransportFrame frame)
        {
            if (frame == null) return;
            if (frame.ActionReceipt != null)
            {
                var receipt = frame.ActionReceipt;
                receipt.ErrorCode = Text(receipt.ErrorCode);
                // Inline serialization can materialize empty nested objects.
                if (string.IsNullOrEmpty(receipt.Hatch?.JobId)) receipt.Hatch = null;
                if (string.IsNullOrEmpty(receipt.Feed?.DragonId)) receipt.Feed = null;
            }
            if (string.IsNullOrEmpty(frame.HatchPreview?.EggId)) frame.HatchPreview = null;
            else frame.HatchPreview.ErrorCode = Text(frame.HatchPreview.ErrorCode);
            if (frame.HasSnapshot && frame.Snapshot != null) _shown = frame.Snapshot;
            if (!frame.HasBattle || frame.Battle == null) { _battleServed = false; _battle = null; return; }
            var b = frame.Battle.Copy();
            b.Phase = Text(b.Phase); b.BattleId = Text(b.BattleId); b.Outcome = Text(b.Outcome);
            b.ErrorCode = Text(b.ErrorCode); b.Reason = Text(b.Reason); b.StageId = Text(b.StageId);
            b.ReplayBase64 = Text(b.ReplayBase64);
            _battle = b; _battleServed = true;
            _retryAt = _clock.ElapsedMilliseconds + Math.Max(0, b.RetryRemainingMs);
        }

        public bool BattleServed => !_disposed && _battleServed;
        public LocalBattleFrame LastBattle => _battle?.Copy();
        public BattlePhase Phase => _battle != null && Enum.TryParse(_battle.Phase, out BattlePhase p) ? p : BattlePhase.Idle;
        public string BattleId => _battle?.BattleId;
        public string Outcome => _battle?.Outcome;
        public string ErrorCode => _battle?.ErrorCode;
        public bool BattlePending => _battle?.Pending == true;
        public bool CanStartBattle => BattleServed && _battle.CanStart && _shown != null;
        public long RetryRemainingMs => Math.Max(0, _retryAt - _clock.ElapsedMilliseconds);

        // Named selection against the displayed checkpoint; the bridge seals it
        // in the shared gate, then polls the same request_id to a receipt.
        public Task<LocalTransportFrame> SubmitBattle(BattleSelection selection)
        {
            if (selection?.Team == null || _shown == null) throw new ArgumentException("Battle selection unavailable");
            var s = _shown;
            return Invoke("StartBattle", new object[] { s.Uid, s.Epoch, s.ConfigVersion, s.Revision, selection.StageId,
                selection.Team.Select(m => m.DragonId).ToArray(), selection.Team.Select(m => m.Position).ToArray(),
                selection.Team.Select(m => m.TargetPriority).ToArray() });
        }
        public Task<LocalTransportFrame> RetryBattle() => Invoke("RetryBattle", null);
        public Task<LocalTransportFrame> LoadReplay() => Invoke("LoadReplay", null);
        // The bus blocks writes on pause; the bridge's next read re-fences.
        public void Suspend() { }

        public Task<LocalTransportFrame> Submit(string endpoint) => Invoke("SendStep", new object[] { endpoint });
        public Task<LocalTransportFrame> SubmitLocalP1(LocalP1Command command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            // Named bridge methods accept a displayed checkpoint and explicit
            // selection, never an arbitrary endpoint or caller-authored payload.
            switch (command.Action)
            {
                case LocalP1Action.HatchPreview:
                case LocalP1Action.HatchClaim:
                    return Invoke(command.Action == LocalP1Action.HatchPreview ? "HatchPreview" : "HatchClaim",
                        new object[] { command.Uid, command.Epoch, command.ConfigVersion, command.Revision,
                            command.AsOfMilliseconds, command.TargetId });
                case LocalP1Action.HatchStart:
                    return Invoke("HatchStart", new object[] { command.Uid, command.Epoch, command.ConfigVersion,
                        command.Revision, command.AsOfMilliseconds, command.TargetId, command.SlotId, command.PreviewId });
                case LocalP1Action.CollectAll:
                    return Invoke("CollectAll", new object[] { command.Uid, command.Epoch, command.ConfigVersion,
                        command.Revision, command.AsOfMilliseconds });
                case LocalP1Action.CollectBuilding:
                case LocalP1Action.UpgradeBuilding:
                    return Invoke(command.Action == LocalP1Action.CollectBuilding ? "CollectBuilding" : "UpgradeBuilding",
                        new object[] { command.Uid, command.Epoch, command.ConfigVersion, command.Revision,
                            command.AsOfMilliseconds, command.TargetId });
                case LocalP1Action.CreateBuilding:
                    return Invoke("CreateBuilding", new object[] { command.Uid, command.Epoch, command.ConfigVersion, command.Revision,
                        command.AsOfMilliseconds, command.DefinitionId, command.X, command.Y, command.Rotation });
                case LocalP1Action.ClaimQuest:
                    return Invoke("ClaimQuest", new object[] { command.Uid, command.Epoch, command.ConfigVersion, command.Revision,
                        command.AsOfMilliseconds, command.TargetId, command.PeriodId });
                case LocalP1Action.FeedDragon:
                    return Invoke("FeedDragon", new object[] { command.Uid, command.Epoch, command.ConfigVersion, command.Revision,
                        command.AsOfMilliseconds, command.TargetId, command.FoodQuantity });
                default: throw new ArgumentOutOfRangeException(nameof(command));
            }
        }
        public Task<LocalTransportFrame> Operate(LocalOperation operation)
        {
            if (!Enum.IsDefined(typeof(LocalOperation), operation)) throw new ArgumentOutOfRangeException(nameof(operation));
            return Invoke(operation.ToString(), null);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            (_controller as IDisposable)?.Dispose();
        }
    }
}
#endif
