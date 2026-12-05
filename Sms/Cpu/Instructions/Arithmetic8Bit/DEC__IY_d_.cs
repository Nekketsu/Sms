namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class DEC__IY_d_(Z80 z80) : FdInstruction(z80)
{
    public override uint Cycles => 23;
    public override byte[] OpCodes { get; } = [0b00110101];

    protected override void InnerExecute(byte opCode)
    {
        var d = (sbyte)Z80.Memory[Z80.Registers.PC++];
        Z80.State.WZ = (ushort)(Z80.Registers.IY + d);
        var value = Z80.Memory[(ushort)(Z80.Registers.IY + d)];

        Z80.Memory[(ushort)(Z80.Registers.IY + d)] = Z80.Alu.Dec(value);
    }
}
