namespace Sms.Cpu.Instructions.Jump;

public class JR_e(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 12;
    public override byte[] OpCodes { get; } = [0b00011000];

    protected override void InnerExecute(byte opCode)
    {
        var e = (sbyte)Z80.Memory[Z80.Registers.PC++];

        Z80.Registers.PC += (ushort)e;
        Z80.State.WZ = Z80.Registers.PC;
    }

    public override string ToString(byte opCode)
    {
        var e = (sbyte)Z80.Memory[(ushort)(Z80.Registers.PC + 1)] + 2;

        return $"jr 0x{e + Z80.Registers.PC:x}";
    }
}
