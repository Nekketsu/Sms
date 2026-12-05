namespace Sms.Cpu.Instructions.Arithmetic16Bit;

public class DEC_IX(Z80 z80) : DdInstruction(z80)
{
    public override uint Cycles => 10;
    public override byte[] OpCodes { get; } = [0b00101011];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.IX = Z80.Alu.Dec(Z80.Registers.IX);
    }
}
