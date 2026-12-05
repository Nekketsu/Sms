using System.Security.Cryptography;
using Sms.Memory;

namespace Sms.Performance;

internal static class RomWorkload
{
    public static RunReport Run(RunOptions options)
    {
        var romPath = options.Rom ?? throw new ArgumentException("A ROM is required.");
        var rom = File.ReadAllBytes(romPath);
        var machine = new MasterSystem(Cartridge.FromFile(romPath)) { GenerateAudio = true };
        for (var frame = 0; frame < options.Warmup; frame++)
        {
            SetInput(machine, frame);
            machine.Update();
            machine.Sound.DrainSamples();
        }

        var verify = options.Workload == "verify";
        var frames = verify ? new FrameDigest[(int)options.Units] : null;
        using var pixelHash = verify ? IncrementalHash.CreateHash(HashAlgorithmName.SHA256) : null;
        using var audioHash = verify ? IncrementalHash.CreateHash(HashAlgorithmName.SHA256) : null;
        var initialCycles = machine.TotalCpuCycles;
        long sampleCount = 0;
        short[] lastAudio = [];
        var measurement = Measurement.Run(() =>
        {
            for (var index = 0; index < options.Units; index++)
            {
                var frame = checked((int)options.Warmup + index);
                SetInput(machine, frame);
                machine.Update();
                lastAudio = machine.Sound.DrainSamples();
                sampleCount += lastAudio.Length;
                if (frames is not null && pixelHash is not null && audioHash is not null)
                {
                    var pixels = Hashing.Pixels(machine.Vdp.Screen);
                    var pcm = Hashing.Pcm(lastAudio);
                    var width = machine.Vdp.Screen.Width;
                    var height = machine.Vdp.Screen.Height;
                    Hashing.AppendFrame(pixelHash, frame, width, height, pixels);
                    Hashing.AppendFrame(audioHash, frame, 1, machine.Sound.SampleRate, pcm);
                    frames[index] = new FrameDigest(frame, machine.TotalCpuCycles, width, height,
                        lastAudio.Length, Hashing.Bytes(pixels), Hashing.Bytes(pcm));
                }
            }
        });
        var cpu = CpuSnapshot.Capture(machine.Z80);
        var video = VdpSnapshot.Capture(machine.Vdp);
        var state = new { Cpu = cpu, Video = video, machine.TotalCpuCycles, machine.MemoryControl,
            machine.Joypads.PortA, machine.Joypads.PortB, machine.Joypads.IoControl };
        var checksums = OutputChecksums.Capture(machine.Z80, machine.Vdp, lastAudio, state,
            ((SmsMapper)machine.Cartridge.Mapper).ExportSaveRam());
        if (pixelHash is not null && audioHash is not null)
        {
            checksums = checksums with
            {
                PixelsSha256 = Convert.ToHexString(pixelHash.GetHashAndReset()),
                AudioSha256 = Convert.ToHexString(audioHash.GetHashAndReset())
            };
        }
        return new RunReport
        {
            Workload = options.Workload, Label = options.Label, Unit = "frames",
            WarmupUnits = options.Warmup, Units = options.Units,
            ElapsedMs = measurement.ElapsedMs, AllocatedBytes = measurement.AllocatedBytes,
            GarbageCollections = [measurement.Gen0Collections, measurement.Gen1Collections, measurement.Gen2Collections],
            IsPerformanceMeasurement = !verify,
            TimingScope = verify
                ? "Verification with per-frame RGB/PCM copies and SHA-256; not an emulation performance measurement."
                : "Input, MasterSystem.Update and PCM drain per frame; excludes setup, warmup and final hashing.",
            CpuCycles = machine.TotalCpuCycles - initialCycles, AudioSamples = sampleCount,
            RomSha256 = Hashing.Bytes(rom), Checksums = checksums,
            CpuState = cpu, VideoState = video, Frames = frames
        };
    }

    private static void SetInput(MasterSystem machine, int frame)
    {
        byte port = 0xFF;
        if (frame is >= 400 and <= 405) { port &= 0xEF; } // Player 1 button 1.
        if (frame is >= 800 and <= 849) { port &= 0xFD; } // Down.
        if (frame is >= 850 and <= 899) { port &= 0xFE; } // Up.
        machine.Joypads.PortA = port;
        machine.Joypads.PortB = 0xFF;
    }
}
