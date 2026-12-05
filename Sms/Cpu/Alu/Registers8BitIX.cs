namespace Sms.Cpu;

public class Registers8BitIX
{
    public string?[] Names { get; } = ["b", "c", "d", "e", "ixh", "ixl", null, "a"];
    public int[] Indices { get; } = [0b111, 0b000, 0b001, 0b010, 0b011, 0b100, 0b101];

    private readonly Registers _registers;

    public Registers8BitIX(Registers registers)
    {
        _registers = registers;
    }

    public byte this[int index]
    {
        get => index switch
        {
            0 => _registers.B,
            1 => _registers.C,
            2 => _registers.D,
            3 => _registers.E,
            4 => _registers.IXH,
            5 => _registers.IXL,
            7 => _registers.A,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        set
        {
            switch (index)
            {
                case 0: _registers.B = value; break;
                case 1: _registers.C = value; break;
                case 2: _registers.D = value; break;
                case 3: _registers.E = value; break;
                case 4: _registers.IXH = value; break;
                case 5: _registers.IXL = value; break;
                case 7: _registers.A = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
