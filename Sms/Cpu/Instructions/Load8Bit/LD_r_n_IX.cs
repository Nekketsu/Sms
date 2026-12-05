namespace Sms.Cpu.Instructions.Load8Bit;

public class LD_r_n_IX(Z80 z80) : DdInstruction(z80)
{
    public override uint Cycles => 11;
    public override byte[] OpCodes { get; } = [0x06, 0x16, 0x26, 0x0e, 0x1e, 0x2e, 0x3e];

    protected override void InnerExecute(byte opCode)
    {
        var n = Z80.Memory[Z80.Registers.PC++];
        var r = (opCode >> 3) & 7;

        Z80.Alu.Registers8BitIX[r] = n;
    }

    public override string ToString(byte opCode)
    {
        var r = (opCode >> 3) & 7;
        return $"ld {Z80.Alu.Registers8BitIX.Names[r]}, n";
    }
}
