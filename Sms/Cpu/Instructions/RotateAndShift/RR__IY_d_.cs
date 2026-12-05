namespace Sms.Cpu.Instructions.RotateAndShift;

public class RR__IY_d_(Z80 z80) : FdCbInstruction(z80)
{
    public override uint Cycles => 23;
    public override byte[] OpCodes { get; } = [0b00011110];

    protected override void InnerExecute(byte opCode)
    {
        var d = (sbyte)Z80.Memory[(ushort)(Z80.Registers.PC - 2)];
        Z80.State.WZ = (ushort)(Z80.Registers.IY + d);

        var value = Z80.Memory[(ushort)(Z80.Registers.IY + d)];
        var cy = value.HasBit(0);

        value = (byte)((value >> 1) | (Z80.Registers.F.HasFlag(Registers.Flags.C) ? 0b10000000 : 0));
        Z80.Memory[(ushort)(Z80.Registers.IY + d)] = value;

        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.S, value.HasBit(7));
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.Z, value == 0);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.H, false);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.PV, value.HasEvenParity);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.N, false);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.C, cy);
        Z80.Registers.F = Z80.Registers.F.WithUndocumentedFlags(value);
    }
}
