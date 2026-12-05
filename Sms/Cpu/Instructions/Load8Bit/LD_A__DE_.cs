namespace Sms.Cpu.Instructions.Load8Bit;

public class LD_A__DE_(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 7;
    public override byte[] OpCodes { get; } = [0b00011010];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.A = Z80.Memory[Z80.Registers.DE];
        Z80.State.WZ = (ushort)(Z80.Registers.DE + 1);
    }

    public override string ToString(byte opCode)
    {
        return "ld a, (de)";
    }
}
