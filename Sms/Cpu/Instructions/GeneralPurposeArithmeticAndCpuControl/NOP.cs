namespace Sms.Cpu.Instructions.GeneralPurposeArithmeticAndCpuControl;

public class NOP(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 4;
    public override byte[] OpCodes { get; } = [0b00000000];

    protected override void InnerExecute(byte opCode)
    {
        // The CPU performs no operation during this machine cycle.
    }

    public override string ToString(byte opCode)
    {
        return "nop";
    }
}
