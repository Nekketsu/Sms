namespace Sms.Cpu.Instructions.Load8Bit;

public class LD__DE__A(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 7;
    public override byte[] OpCodes { get; } = [0b00010010];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Memory[Z80.Registers.DE] = Z80.Registers.A;
        Z80.State.WZ = (ushort)((Z80.Registers.A << 8) | ((Z80.Registers.DE + 1) & 0xff));
    }
}
