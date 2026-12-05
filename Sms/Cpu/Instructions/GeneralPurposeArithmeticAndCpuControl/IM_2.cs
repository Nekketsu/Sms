namespace Sms.Cpu.Instructions.GeneralPurposeArithmeticAndCpuControl;

public class IM_2(Z80 z80) : EdInstruction(z80)
{
    public override uint Cycles => 8;
    public override byte[] OpCodes { get; } = [0b01011110];

    protected override void InnerExecute(byte opCode)
    {
        Z80.State.InterruptMode = 2;
    }
}
