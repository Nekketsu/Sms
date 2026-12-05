namespace Sms.Cpu.Instructions.ExchangeBlockTransferSearch;

public class LDD(Z80 z80) : EdInstruction(z80)
{
    public override uint Cycles => 16;
    public override byte[] OpCodes { get; } = [0b10101000];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Alu.Ldd();
    }
}
