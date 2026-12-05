namespace Sms.Cpu.Instructions.InputAndOutput;

public class IN_A__n_(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 11;
    public override byte[] OpCodes { get; } = [0b11011011];

    protected override void InnerExecute(byte opCode)
    {
        var n = Z80.Memory[Z80.Registers.PC++];
        Z80.State.WZ = (ushort)(((Z80.Registers.A << 8) | n) + 1);

        Z80.Registers.A = Z80.Ports[n];
    }

    public override string ToString(byte opCode)
    {
        var n = Z80.Memory[(ushort)(Z80.Registers.PC + 1)];

        return $"in a, (0x{n:x})";
    }
}
