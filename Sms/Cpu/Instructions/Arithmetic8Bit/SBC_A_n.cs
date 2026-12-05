namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class SBC_A_n(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 7;
    public override byte[] OpCodes { get; } = [0b11011110];

    protected override void InnerExecute(byte opCode)
    {
        var n = Z80.Memory[Z80.Registers.PC++];
        var CY = Z80.Registers.F.HasFlag(Registers.Flags.C);

        Z80.Alu.Sub(n, CY);
    }
}
