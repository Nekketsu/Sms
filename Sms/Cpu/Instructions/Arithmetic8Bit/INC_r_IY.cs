namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class INC_r_IY(Z80 z80) : FdInstruction(z80)
{
    public override uint Cycles => 8;
    public override byte[] OpCodes { get; } = [0x04, 0x14, 0x24, 0x0c, 0x1c, 0x2c, 0x3c];

    protected override void InnerExecute(byte opCode)
    {
        var r = (opCode >> 3) & 7;
        var registers = Z80.Alu.Registers8BitIY;
        registers[r] = Z80.Alu.Inc(registers[r]);
    }

    public override string ToString(byte opCode)
    {
        var r = (opCode >> 3) & 7;
        return $"inc {Z80.Alu.Registers8BitIY.Names[r]}";
    }
}
