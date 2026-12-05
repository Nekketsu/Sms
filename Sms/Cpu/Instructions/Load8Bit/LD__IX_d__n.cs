namespace Sms.Cpu.Instructions.Load8Bit;

public class LD__IX_d__n(Z80 z80) : DdInstruction(z80)
{
    public override uint Cycles => 19;
    public override byte[] OpCodes { get; } = [0b00110110];

    protected override void InnerExecute(byte opCode)
    {
        var d = (sbyte)Z80.Memory[Z80.Registers.PC++];
        var n = Z80.Memory[Z80.Registers.PC++];

        Z80.Memory[(ushort)(Z80.Registers.IX + d)] = n;
        Z80.State.WZ = (ushort)(Z80.Registers.IX + d);
    }
}
