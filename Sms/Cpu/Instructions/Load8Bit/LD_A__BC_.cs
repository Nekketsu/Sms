namespace Sms.Cpu.Instructions.Load8Bit;

public class LD_A__BC_(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 7;
    public override byte[] OpCodes { get; } = [0b00001010];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.A = Z80.Memory[Z80.Registers.BC];
        Z80.State.WZ = (ushort)(Z80.Registers.BC + 1);
    }

    public override string ToString(byte opCode)
    {
        return "ld a, (bc)";
    }
}
