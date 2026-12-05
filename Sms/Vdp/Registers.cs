namespace Sms.Vdp;

public sealed class Registers
{
    private readonly byte[] _registers = new byte[11];

    public byte Status { get; set; }

    public byte this[int register]
    {
        get => _registers[register];
        set => _registers[register] = value;
    }
}
