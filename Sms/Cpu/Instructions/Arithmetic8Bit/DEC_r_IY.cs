namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class DEC_r_IY(Z80 z80) : FdInstruction(z80)
{
    public override uint Cycles => 8;
    public override byte[] OpCodes { get; } = [0x05, 0x15, 0x25, 0x0d, 0x1d, 0x2d, 0x3d];

    protected override void InnerExecute(byte opCode)
    {
        var r = (opCode >> 3) & 7;
        var registers = Z80.Alu.Registers8BitIY;
        registers[r] = Z80.Alu.Dec(registers[r]);
    }

    public override string ToString(byte opCode)
    {
        var r = (opCode >> 3) & 7;
        return $"dec {Z80.Alu.Registers8BitIY.Names[r]}";
    }
}
