namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class XOR_n(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 7;
    public override byte[] OpCodes { get; } = [0b11101110];

    protected override void InnerExecute(byte opCode)
    {
        var n = Z80.Memory[Z80.Registers.PC++];

        Z80.Alu.Xor(n);
    }
}
