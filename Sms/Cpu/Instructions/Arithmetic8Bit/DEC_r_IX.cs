namespace Sms.Cpu.Instructions.Arithmetic8Bit;

public class DEC_r_IX : DdInstruction
{
    public override uint Cycles => 8;
    public override byte[] OpCodes { get; }

    private readonly RegisterCollection<byte> _registers;

    public DEC_r_IX(Z80 z80) : base(z80)
    {
        _registers = new RegisterCollection<byte>(z80.Registers, new()
        {
            [0x05] = r => r.B,
            [0x15] = r => r.D,
            [0x25] = r => r.IXH,
            [0x0d] = r => r.C,
            [0x1d] = r => r.E,
            [0x2d] = r => r.IXL,
            [0x3d] = r => r.A
        });

        OpCodes = [.. _registers.Indices.Select(i => (byte)i)];
    }

    protected override void InnerExecute(byte opCode)
    {
        _registers[opCode] = Z80.Alu.Dec(_registers[opCode]);
    }

    public override string ToString(byte opCode)
    {
        return $"dec {_registers.Names[opCode]}";
    }
}
