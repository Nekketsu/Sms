using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;

namespace Sms.Performance;

internal sealed record RunReport
{
    public int SchemaVersion => 1;
    public required string Workload { get; init; }
    public string? Label { get; init; }
    public required string Unit { get; init; }
    public required long WarmupUnits { get; init; }
    public required long Units { get; init; }
    public required double ElapsedMs { get; init; }
    public required long AllocatedBytes { get; init; }
    public required string TimingScope { get; init; }
    public bool IsPerformanceMeasurement { get; init; } = true;
    public int[] GarbageCollections { get; init; } = [];
    public ulong CpuCycles { get; init; }
    public long AudioSamples { get; init; }
    public string? RomSha256 { get; init; }
    public required OutputChecksums Checksums { get; init; }
    public CpuSnapshot? CpuState { get; init; }
    public VdpSnapshot? VideoState { get; init; }
    public FrameDigest[]? Frames { get; init; }
    public string Framework => RuntimeInformation.FrameworkDescription;
    public string Architecture => RuntimeInformation.ProcessArchitecture.ToString();
    public string OperatingSystem => RuntimeInformation.OSDescription;
    public int ProcessorCount => Environment.ProcessorCount;
    public bool ServerGc => GCSettings.IsServerGC;
    public string? SmsRoot => typeof(RunReport).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(attribute => attribute.Key == "SmsRoot")?.Value;
}
