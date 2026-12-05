namespace Sms.Cpu.Instructions.RotateAndShift;

public class RR__IX_d__r : DdCbInstruction
{
    public override uint Cycles => 23;
    public override byte[] OpCodes { get; }

    public RR__IX_d__r(Z80 z80) : base(z80)
    {
        var opCodeBase = 0b00011000;

        OpCodes = [.. Z80.Alu.Registers8Bit.Indices.Select(r => (byte)(opCodeBase | r))];
    }

    protected override void InnerExecute(byte opCode)
    {
        var r = opCode & 0b00000111;
        var d = (sbyte)Z80.Memory[(ushort)(Z80.Registers.PC - 2)];
        Z80.State.WZ = (ushort)(Z80.Registers.IX + d);

        var value = Z80.Memory[(ushort)(Z80.Registers.IX + d)];
        var cy = value.HasBit(0);

        value = (byte)((value >> 1) | (Z80.Registers.F.HasFlag(Registers.Flags.C) ? 0b10000000 : 0));

        Z80.Memory[(ushort)(Z80.Registers.IX + d)] = value;
        Z80.Alu.Registers8Bit[r] = value;

        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.S, value.HasBit(7));
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.Z, value == 0);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.H, false);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.PV, value.HasEvenParity);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.N, false);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.C, cy);
        Z80.Registers.F = Z80.Registers.F.WithUndocumentedFlags(value);
    }
}
