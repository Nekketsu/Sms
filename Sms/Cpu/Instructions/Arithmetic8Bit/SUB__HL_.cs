namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class SUB__HL(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 7;
    public override byte[] OpCodes { get; } = [0b10010110];

    protected override void InnerExecute(byte opCode)
    {
        var value = Z80.Memory[Z80.Registers.HL];

        Z80.Alu.Sub(value);
    }
}
