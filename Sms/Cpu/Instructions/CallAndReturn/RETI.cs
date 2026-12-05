namespace Sms.Cpu.Instructions.CallAndReturn;

public class RETI(Z80 z80) : EdInstruction(z80)
{
    public override uint Cycles => 14;
    public override byte[] OpCodes { get; } = [0b01001101];

    protected override void InnerExecute(byte opCode)
    {
        var pcLow = Z80.Memory[Z80.Registers.SP++];
        var pcHigh = Z80.Memory[Z80.Registers.SP++];

        Z80.Registers.IFF1 = Z80.Registers.IFF2;

        Z80.Registers.PC = (ushort)((pcHigh << 8) | pcLow);
        Z80.State.NMIServicing = false;
        Z80.State.WZ = Z80.Registers.PC;
    }
}
