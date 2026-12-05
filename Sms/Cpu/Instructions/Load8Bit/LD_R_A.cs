namespace Sms.Cpu.Instructions.Load8Bit;

public class LD_R_A(Z80 z80) : EdInstruction(z80)
{
    public override uint Cycles => 9;
    public override byte[] OpCodes { get; } = [0b01001111];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.R = Z80.Registers.A;
    }
}
