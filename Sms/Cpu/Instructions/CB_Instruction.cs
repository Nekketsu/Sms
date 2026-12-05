namespace Sms.Cpu.Instructions;

public class CB_Instruction(Z80 z80) : Instruction(z80)
{
    private uint _cycles;
    public override uint Cycles => _cycles;
    public override byte[] OpCodes { get; } = [0xCB];

    protected override void InnerExecute(byte opCode)
    {
        var nextOpCode = Z80.Memory[Z80.Registers.PC];

        _cycles = Z80.ExecuteCbOpCodebyte(nextOpCode);
    }
}
