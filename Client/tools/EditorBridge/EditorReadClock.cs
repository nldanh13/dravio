using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    // Presentation clock only. A sample belongs to an accepted read checkpoint,
    // not an ExportFrame call, receipt, local wall clock or snapshot watermark.
    public sealed class EditorReadClock
    {
        ReadCheckpoint? last;
        long sample;

        public void Attach(LocalTransportFrame frame, ReadCheckpoint? checkpoint, bool synchronized)
        {
            frame.HasServerTime = false;
            frame.ServerTimeMilliseconds = 0;
            frame.ServerTimeSample = 0;
            if (!synchronized || checkpoint == null || !checkpoint.Ready) return;
            if (!ReferenceEquals(last, checkpoint))
            {
                sample = checked(sample + 1);
                last = checkpoint;
            }
            frame.HasServerTime = true;
            frame.ServerTimeMilliseconds = checkpoint.ServerTimeMilliseconds;
            frame.ServerTimeSample = sample;
        }
    }
}
