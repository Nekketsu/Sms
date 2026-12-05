namespace Sms.Cpu.Instructions.CallAndReturn;

public class RET(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 10;
    public override byte[] OpCodes { get; } = [0b11001001];

    protected override void InnerExecute(byte opCode)
    {
        var pcLow = Z80.Memory[Z80.Registers.SP++];
        var pcHigh = Z80.Memory[Z80.Registers.SP++];

        Z80.Registers.PC = (ushort)((pcHigh << 8) | pcLow);
        Z80.State.WZ = Z80.Registers.PC;
    }

    public override string ToString(byte opCode)
    {
        return "ret";
    }
}
