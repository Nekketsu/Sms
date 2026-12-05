namespace Sms.Cpu.Instructions.Load16Bit;

public class LD_HL__nn_(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 16;
    public override byte[] OpCodes { get; } = [0b00101010];

    protected override void InnerExecute(byte opCode)
    {
        var nn = Z80.Memory.ReadWord(Z80.Registers.PC);
        Z80.Registers.PC += 2;

        Z80.Registers.HL = Z80.Memory.ReadWord(nn);
        Z80.State.WZ = (ushort)(nn + 1);
    }

    public override string ToString(byte opCode)
    {
        var nn = Z80.Memory.ReadWord((ushort)(Z80.Registers.PC + 1));

        return $"ld hl, (0x{nn:x})";
    }
}
