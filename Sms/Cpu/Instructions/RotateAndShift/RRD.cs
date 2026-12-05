namespace Sms.Cpu.Instructions.RotateAndShift;

public class RRD(Z80 z80) : EdInstruction(z80)
{
    public override uint Cycles => 18;
    public override byte[] OpCodes { get; } = [0b01100111];

    protected override void InnerExecute(byte opCode)
    {
        Z80.State.WZ = (ushort)(Z80.Registers.HL + 1);
        var value = Z80.Memory[Z80.Registers.HL];

        Z80.Memory[Z80.Registers.HL] = (byte)(((Z80.Registers.A & 0b00001111) << 4) | ((value & 0b11110000) >> 4));
        Z80.Registers.A = (byte)((Z80.Registers.A & 0b11110000) | (value & 0b00001111));

        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.S, Z80.Registers.A.HasBit(7));
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.Z, Z80.Registers.A == 0);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.H, false);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.PV, Z80.Registers.A.HasEvenParity);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.N, false);
        Z80.Registers.F = Z80.Registers.F.WithUndocumentedFlags(Z80.Registers.A);
    }
}
