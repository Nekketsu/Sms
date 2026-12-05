namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class INC__IX_d_(Z80 z80) : DdInstruction(z80)
{
    public override uint Cycles => 23;
    public override byte[] OpCodes { get; } = [0b00110100];

    protected override void InnerExecute(byte opCode)
    {
        var d = (sbyte)Z80.Memory[Z80.Registers.PC++];
        Z80.State.WZ = (ushort)(Z80.Registers.IX + d);
        var address = (ushort)(Z80.Registers.IX + d);
        var value = Z80.Memory[address];

        Z80.Memory[address] = Z80.Alu.Inc(value);
    }
}
