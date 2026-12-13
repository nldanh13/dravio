#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.Domain.Fixtures;
using UnityEngine;

namespace Dravio.App
{
    /// <summary>Direct loopback adapter loaded only by the Editor. No DLL or
    /// credential is imported into Assets or distributed with a player.</summary>
    public sealed class LocalEditorTransport : ILocalP1CommandTransport
    {
        const string Connection = "DRAVIO_EDITOR_CONNECTION";
        static string _library;
        static bool _resolverInstalled;
        readonly object _controller;
        readonly Type _type;
        bool _disposed;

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
            var asm = Assembly.LoadFrom(Path.Combine(_library, "Dravio.LocalEditorBridge.dll"));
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
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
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
            return JsonUtility.FromJson<LocalTransportFrame>(raw);
        }

        public Task<LocalTransportFrame> Submit(string endpoint) => Invoke("SendStep", new object[] { endpoint });
        public Task<LocalTransportFrame> SubmitLocalP1(LocalP1Command command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            // Named bridge methods accept a displayed checkpoint and explicit
            // selection, never an arbitrary endpoint or caller-authored payload.
            switch (command.Action)
            {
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
