namespace Sms.Cpu.Instructions.Jump;

public class JP__IX_(Z80 z80) : DdInstruction(z80)
{
    public override uint Cycles => 8;
    public override byte[] OpCodes { get; } = [0b11101001];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.PC = Z80.Registers.IX;
    }

    public override string ToString(byte opCode)
    {
        return "jp (ix)";
    }
}
