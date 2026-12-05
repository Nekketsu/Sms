namespace Sms.Performance;

internal static class VideoWorkload
{
    public static RunReport Run(RunOptions options)
    {
        var vdp = CreateScene();
        var dotsPerFrame = TMS9918A.DotsPerLine * vdp.LinesPerFrame;
        for (long frame = 0; frame < options.Warmup; frame++)
        {
            vdp.Update(dotsPerFrame);
        }
        var measurement = Measurement.Run(() =>
        {
            for (long frame = 0; frame < options.Units; frame++)
            {
                vdp.Update(dotsPerFrame);
            }
        });
        var state = VdpSnapshot.Capture(vdp);
        return new RunReport
        {
            Workload = options.Workload, Label = options.Label, Unit = "frames",
            WarmupUnits = options.Warmup, Units = options.Units,
            ElapsedMs = measurement.ElapsedMs, AllocatedBytes = measurement.AllocatedBytes,
            GarbageCollections = [measurement.Gen0Collections, measurement.Gen1Collections, measurement.Gen2Collections],
            TimingScope = "VDP.Update on a fixed Mode 4 scene; no CPU, audio, frame upload, presentation or hashing.",
            VideoState = state, Checksums = OutputChecksums.Capture(null, vdp, null, state)
        };
    }

    private static TMS9918A CreateScene()
    {
        var vdp = new TMS9918A();
        vdp.Registers[0] = 0xC4; // Mode 4; horizontal and vertical scroll locks.
        vdp.Registers[1] = 0x40; // Visible 192-line screen, 8x8 sprites.
        vdp.Registers[2] = 0x0E; // Name table at 3800.
        vdp.Registers[5] = 0x7E; // Sprite attribute table at 3F00.
        vdp.Registers[7] = 5;
        vdp.Registers[8] = 13;
        vdp.Registers[9] = 37;
        for (var color = 0; color < 32; color++)
        {
            vdp.CRam[(ushort)color] = (byte)((color * 13 + 7) & 63);
        }
        for (var tile = 0; tile < 256; tile++)
        {
            for (var row = 0; row < 8; row++)
            {
                for (var plane = 0; plane < 4; plane++)
                {
                    vdp.VRam[(ushort)(tile * 32 + row * 4 + plane)] = (byte)(tile * 17 + row * 29 + plane * 53);
                }
            }
        }
        for (var index = 0; index < 32 * 28; index++)
        {
            var descriptor = ((index * 11) & 255) | ((index & 1) << 9) | ((index & 2) << 9)
                | ((index & 4) << 9) | ((index & 8) << 9); // H/V flip, palette and priority.
            vdp.VRam[(ushort)(0x3800 + index * 2)] = (byte)descriptor;
            vdp.VRam[(ushort)(0x3801 + index * 2)] = (byte)(descriptor >> 8);
        }
        for (var sprite = 0; sprite < 48; sprite++)
        {
            vdp.VRam[(ushort)(0x3F00 + sprite)] = (byte)((sprite * 13) % 191);
            vdp.VRam[(ushort)(0x3F80 + sprite * 2)] = (byte)(sprite * 29);
            vdp.VRam[(ushort)(0x3F81 + sprite * 2)] = (byte)(sprite * 7);
        }
        vdp.VRam[0x3F30] = 0xD0;
        return vdp;
    }
}
