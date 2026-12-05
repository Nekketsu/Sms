namespace Sms.Cpu.Instructions.ExchangeBlockTransferSearch;

public class LDI(Z80 z80) : EdInstruction(z80)
{
    public override uint Cycles => 16;
    public override byte[] OpCodes { get; } = [0b10100000];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Alu.Ldi();
    }
}
