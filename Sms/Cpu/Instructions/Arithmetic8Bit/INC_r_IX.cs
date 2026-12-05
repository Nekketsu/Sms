namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class INC_r_IX : DdInstruction
{
    public override uint Cycles => 8;
    public override byte[] OpCodes { get; }

    private readonly RegisterCollection<byte> _registers;

    public INC_r_IX(Z80 z80) : base(z80)
    {
        _registers = new RegisterCollection<byte>(z80.Registers, new()
        {
            [0x04] = r => r.B,
            [0x14] = r => r.D,
            [0x24] = r => r.IXH,
            [0x0c] = r => r.C,
            [0x1c] = r => r.E,
            [0x2c] = r => r.IXL,
            [0x3c] = r => r.A
        });

        OpCodes = [.. _registers.Indices.Select(i => (byte)i)];
    }

    protected override void InnerExecute(byte opCode)
    {
        _registers[opCode] = Z80.Alu.Inc(_registers[opCode]);
    }

    public override string ToString(byte opCode)
    {
        return $"inc {_registers.Names[opCode]}";
    }
}
