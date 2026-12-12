using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Navigation;
using UnityEngine;

namespace Dravio.App
{
    internal static class LocalConnectionNotice
    {
        static GUIStyle _fallbackLabel;

        public static void Draw(GameContext context, GUIStyle labelStyle = null)
        {
            if (context == null) return;
            var key = LocalConnectionPresenter.MessageKey(context.GameState, context.Bus?.LocalBusy == true);
            if (key == null) return;
            if (labelStyle == null)
            {
                if (_fallbackLabel == null) _fallbackLabel = new GUIStyle(GUI.skin.label) { wordWrap = true };
                labelStyle = _fallbackLabel;
            }
            GUILayout.Label(Loc.Get("ui.local_connection.title"), labelStyle);
            GUILayout.Label(Loc.Get(key), labelStyle);
            if (context.GameState.Pending && key != "ui.local_connection.pending")
                GUILayout.Label(Loc.Get("ui.local_connection.pending_retained"), labelStyle);
        }
    }
}
