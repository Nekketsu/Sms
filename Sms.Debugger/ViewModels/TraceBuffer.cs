using Sms.Cpu;

namespace Sms.Debugger.ViewModels;

// Report runs synchronously on the emulation/UI thread: no dispatcher post per instruction.
// Publish only once after a command; retain at most 2000 trace records between commands.
internal sealed class TraceBuffer : IProgress<TraceData>
{
    private const int Capacity = 2000;
    private readonly Queue<TraceData> _entries = new(Capacity);

    public void Report(TraceData value)
    {
        if (_entries.Count == Capacity)
        {
            _entries.Dequeue();
        }
        _entries.Enqueue(value);
    }

    public void Clear() => _entries.Clear();
    public TraceData[] Snapshot() => [.. _entries];
}
