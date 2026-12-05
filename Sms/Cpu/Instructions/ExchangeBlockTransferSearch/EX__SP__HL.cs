namespace Sms.Cpu.Instructions.ExchangeBlockTransferSearch;

public class EX__SP__HL(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 19;
    public override byte[] OpCodes { get; } = [0b11100011];

    protected override void InnerExecute(byte opCode)
    {
        (Z80.Registers.H, Z80.Memory[(ushort)(Z80.Registers.SP + 1)]) = (Z80.Memory[(ushort)(Z80.Registers.SP + 1)], Z80.Registers.H);
        (Z80.Registers.L, Z80.Memory[Z80.Registers.SP]) = (Z80.Memory[Z80.Registers.SP], Z80.Registers.L);
        Z80.State.WZ = Z80.Registers.HL;
    }
}
