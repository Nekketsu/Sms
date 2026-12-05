namespace Sms.Cpu.Instructions.InputAndOutput;

public class OUTI(Z80 z80) : EdInstruction(z80)
{
    public override uint Cycles => 16;
    public override byte[] OpCodes { get; } = [0b10100011];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Alu.Outi();
    }
}
