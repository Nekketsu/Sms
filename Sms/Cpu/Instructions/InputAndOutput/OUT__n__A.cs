namespace Sms.Cpu.Instructions.InputAndOutput;

public class OUT__n__A(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 11;
    public override byte[] OpCodes { get; } = [0b11010011];

    protected override void InnerExecute(byte opCode)
    {
        var n = Z80.Memory[Z80.Registers.PC++];
        Z80.State.WZ = (ushort)((Z80.Registers.A << 8) | ((n + 1) & 0xff));

        Z80.Ports[n] = Z80.Registers.A;
    }

    public override string ToString(byte opCode)
    {
        var n = Z80.Memory[(ushort)(Z80.Registers.PC + 1)];

        return $"out (0x{n:x}), a";
    }
}
