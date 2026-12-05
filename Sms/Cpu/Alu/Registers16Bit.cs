namespace Sms.Cpu;

public class Registers16Bit
{
    public string[] Names { get; } = ["bc", "de", "hl", "sp"];
    public int[] Indices { get; } = [0b00, 0b01, 0b10, 0b11];

    private readonly Registers _registers;

    public Registers16Bit(Registers registers)
    {
        _registers = registers;
    }

    public ushort this[int index]
    {
        get => index switch
        {
            0 => _registers.BC,
            1 => _registers.DE,
            2 => _registers.HL,
            3 => _registers.SP,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        set
        {
            switch (index)
            {
                case 0: _registers.BC = value; break;
                case 1: _registers.DE = value; break;
                case 2: _registers.HL = value; break;
                case 3: _registers.SP = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
