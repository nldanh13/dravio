namespace Dravio.LocalEditorBridge
{
    // Deliberate local evidence aid only. Does not alter a request or server
    // result. A rejected/non-feed receipt leaves the next committed feed armed.
    internal sealed class EditorFeedReceiptProbe
    {
        public bool Armed { get; private set; }
        public void Arm() => Armed = true;
        public void Clear() => Armed = false;
        public bool Consume(string endpoint, string status)
        {
            if (!Armed || status != "committed" || (endpoint != "tutorial.feed" && endpoint != "dragon.feed")) return false;
            Armed = false;
            return true;
        }
    }
}
