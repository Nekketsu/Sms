namespace Sms.Cpu.Instructions.Load16Bit;

public class POP_IY(Z80 z80) : FdInstruction(z80)
{
    public override uint Cycles => 14;
    public override byte[] OpCodes { get; } = [0b11100001];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.IY = Z80.Memory.ReadWord(Z80.Registers.SP);
        Z80.Registers.SP += 2;
    }

    public override string ToString(byte opCode)
    {
        return "pop iy";
    }
}
