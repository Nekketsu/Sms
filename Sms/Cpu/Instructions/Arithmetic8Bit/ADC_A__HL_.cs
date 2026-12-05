namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class ADC_A__HL_(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 7;
    public override byte[] OpCodes { get; } = [0b10001110];

    protected override void InnerExecute(byte opCode)
    {
        var value = Z80.Memory[Z80.Registers.HL];
        var CY = Z80.Registers.F.HasFlag(Registers.Flags.C);

        Z80.Alu.Add(value, CY);
    }
}
