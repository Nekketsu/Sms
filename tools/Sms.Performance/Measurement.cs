using System.Diagnostics;

namespace Sms.Performance;

internal sealed record Measurement(double ElapsedMs, long AllocatedBytes, int Gen0Collections, int Gen1Collections, int Gen2Collections)
{
    public static Measurement Run(Action action)
    {
        // Warmup and setup finish before this call. Keep garbage collection outside timing.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var gen0 = GC.CollectionCount(0);
        var gen1 = GC.CollectionCount(1);
        var gen2 = GC.CollectionCount(2);
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        action();
        var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        return new Measurement(elapsed, allocated,
            GC.CollectionCount(0) - gen0, GC.CollectionCount(1) - gen1, GC.CollectionCount(2) - gen2);
    }
}
