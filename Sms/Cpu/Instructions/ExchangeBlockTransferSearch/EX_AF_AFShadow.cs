namespace Sms.Cpu.Instructions.ExchangeBlockTransferSearch;

public class EX_AF_AFShadow(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 4;
    public override byte[] OpCodes { get; } = [0b00001000];

    protected override void InnerExecute(byte opCode)
    {
        (Z80.Registers.AF, Z80.Registers.AFShadow) = (Z80.Registers.AFShadow, Z80.Registers.AF);
    }

    public override string ToString(byte opCode)
    {
        return "ex af, af'";
    }
}
