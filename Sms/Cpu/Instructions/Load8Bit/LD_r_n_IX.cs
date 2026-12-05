namespace Sms.Cpu.Instructions.Load8Bit;

public class LD_r_n_IX : DdInstruction
{
    public override uint Cycles => 11;
    public override byte[] OpCodes { get; }

    private readonly RegisterCollection<byte> _registers;

    public LD_r_n_IX(Z80 z80) : base(z80)
    {
        _registers = new RegisterCollection<byte>(z80.Registers, new()
        {
            [0x06] = r => r.B,
            [0x16] = r => r.D,
            [0x26] = r => r.IXH,
            [0x0e] = r => r.C,
            [0x1e] = r => r.E,
            [0x2e] = r => r.IXL,
            [0x3e] = r => r.A
        });

        OpCodes = [.. _registers.Indices.Select(i => (byte)i)];
    }

    protected override void InnerExecute(byte opCode)
    {
        var n = Z80.Memory[Z80.Registers.PC++];

        _registers[opCode] = n;
    }

    public override string ToString(byte opCode)
    {
        return $"ld {_registers.Names[opCode]}, n";
    }
}
