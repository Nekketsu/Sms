namespace Sms.Cpu.Instructions.GeneralPurposeArithmeticAndCpuControl;

public class HALT(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 4;
    public override byte[] OpCodes { get; } = [0b01110110];

    protected override void InnerExecute(byte opCode)
    {
        Z80.State.Halted = true;
    }
}
