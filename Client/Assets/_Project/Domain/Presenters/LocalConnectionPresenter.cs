using Dravio.Core.Network;

namespace Dravio.Domain.Presenters
{
    // Presentation only: never infer a diagnosis by parsing Status, grant
    // write permission, replace a request, or consume a pending operation.
    public static class LocalConnectionPresenter
    {
        public static string MessageKey(GameState state, bool busy)
        {
            if (state == null) return "ui.local_connection.not_connected";
            if (state.StorageBlocked) return "ui.local_connection.StorageUnavailable";
            if (busy) return "ui.local_connection.working";
            if (state.TakeoverRequired || state.CanRecoverTakeover)
                return "ui.local_connection.SessionReplaced";
            if (state.ConnectionReason != LocalConnectionReason.None)
                return "ui.local_connection." + state.ConnectionReason;
            if (state.Pending) return "ui.local_connection.pending";
            if (!state.HasSnapshot) return "ui.local_connection.not_connected";
            if (!state.Snapshot.ServerReady) return "ui.local_connection.synchronizing";
            return state.CanWrite ? null : "ui.local_connection.read_required";
        }
    }
}
