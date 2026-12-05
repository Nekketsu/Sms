namespace Sms.Cpu.Instructions.ExchangeBlockTransferSearch;

public class EX__SP__IX(Z80 z80) : DdInstruction(z80)
{
    public override uint Cycles => 23;
    public override byte[] OpCodes { get; } = [0b11100011];

    protected override void InnerExecute(byte opCode)
    {
        var value = Z80.Memory.ReadWord(Z80.Registers.SP);
        Z80.Memory.WriteWord(Z80.Registers.SP, Z80.Registers.IX);
        Z80.Registers.IX = value;
        Z80.State.WZ = value;
    }
}
