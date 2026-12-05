namespace Sms.Cpu.Instructions.GeneralPurposeArithmeticAndCpuControl;

public class DI(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 4;
    public override byte[] OpCodes { get; } = [0b11110011];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.IFF1 = false;
        Z80.Registers.IFF2 = false;
        Z80.State.InterruptEnableDelay = 0;
    }

    public override string ToString(byte opCode)
    {
        return "di";
    }
}
