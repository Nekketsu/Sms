namespace Sms.Cpu.Instructions.Load16Bit;

public class PUSH_IX(Z80 z80) : DdInstruction(z80)
{
    public override uint Cycles => 15;
    public override byte[] OpCodes { get; } = [0b11100101];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.SP -= 2;
        Z80.Memory.WriteWord(Z80.Registers.SP, Z80.Registers.IX);
    }

    public override string ToString(byte opCode)
    {
        return $"push ix";
    }
}
