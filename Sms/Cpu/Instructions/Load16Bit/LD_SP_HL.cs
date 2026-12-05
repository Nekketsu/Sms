namespace Sms.Cpu.Instructions.Load16Bit;

public class LD_SP_HL(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 6;
    public override byte[] OpCodes { get; } = [0b11111001];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.SP = Z80.Registers.HL;
    }

    public override string ToString(byte opCode)
    {
        return "ld sp, hl";
    }
}
