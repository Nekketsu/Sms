namespace Sms.Performance;

internal sealed record VdpSnapshot(int Width, int Height, bool Disabled, ulong FrameNumber,
    int Scanline, byte HCounter, byte VCounter, byte Status, bool InterruptRequested, byte[] Registers)
{
    public static VdpSnapshot Capture(TMS9918A vdp) => new(vdp.Screen.Width, vdp.Screen.Height,
        vdp.Screen.Disabled, vdp.FrameNumber, vdp.Scanline, vdp.HCounter, vdp.VCounter,
        vdp.Registers.Status, vdp.IsRequestingInterrupt,
        [.. Enumerable.Range(0, 11).Select(index => vdp.Registers[index])]);
}
