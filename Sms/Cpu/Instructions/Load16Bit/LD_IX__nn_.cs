namespace Sms.Cpu.Instructions.Load16Bit;

public class LD_IX__nn_(Z80 z80) : DdInstruction(z80)
{
    public override uint Cycles => 20;
    public override byte[] OpCodes { get; } = [0b00101010];

    protected override void InnerExecute(byte opCode)
    {
        var nn = Z80.Memory.ReadWord(Z80.Registers.PC);
        Z80.Registers.PC += 2;

        Z80.Registers.IX = Z80.Memory.ReadWord(nn);
        Z80.State.WZ = (ushort)(nn + 1);
    }
}
