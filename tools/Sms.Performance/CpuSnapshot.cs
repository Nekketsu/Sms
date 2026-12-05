namespace Sms.Performance;

internal sealed record CpuSnapshot(
    ushort AF, ushort BC, ushort DE, ushort HL,
    ushort AFShadow, ushort BCShadow, ushort DEShadow, ushort HLShadow,
    ushort IX, ushort IY, ushort PC, ushort SP, byte I, byte R,
    bool IFF1, bool IFF2, bool NMI, bool Halted, bool NMIServicing,
    int InterruptMode, int InterruptEnableDelay, ushort WZ, byte Q, bool FlagsModifiedLastInstruction)
{
    public static CpuSnapshot Capture(Z80 cpu)
    {
        var r = cpu.Registers;
        var s = cpu.State;
        return new CpuSnapshot(r.AF, r.BC, r.DE, r.HL, r.AFShadow, r.BCShadow, r.DEShadow, r.HLShadow,
            r.IX, r.IY, r.PC, r.SP, r.I, r.R, r.IFF1, r.IFF2, r.NMI, s.Halted, s.NMIServicing,
            s.InterruptMode, s.InterruptEnableDelay, s.WZ, s.Q, s.FlagsModifiedLastInstruction);
    }
}
