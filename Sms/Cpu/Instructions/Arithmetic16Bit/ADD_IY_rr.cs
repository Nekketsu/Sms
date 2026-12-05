namespace Sms.Cpu.Instructions.Arithmetic16Bit;

public class ADD_IY_rr : FdInstruction
{
    public override uint Cycles => 15;

    public override byte[] OpCodes { get; }

    public ADD_IY_rr(Z80 z80) : base(z80)
    {
        var opCodeBase = (byte)0b00001001;

        OpCodes = [.. Z80.Alu.Registers16Bit.Indices.Select(r => (byte)(opCodeBase | (r << 4)))];
    }

    protected override void InnerExecute(byte opCode)
    {
        var r = (opCode & 0b00110000) >> 4;
        var value = r == 2 ? Z80.Registers.IY : Z80.Alu.Registers16Bit[r];

        Z80.Registers.IY = Z80.Alu.Add(Z80.Registers.IY, value);
    }
}
