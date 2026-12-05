namespace Sms.Cpu.Instructions.ExchangeBlockTransferSearch;

public class LDIR(Z80 z80) : EdInstruction(z80)
{
    private uint _cycles;
    public override uint Cycles => _cycles; // 21, 16
    public override byte[] OpCodes { get; } = [0b10110000];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Alu.Ldi();

        if (Z80.Registers.BC != 0)
        {
            Z80.Registers.PC -= 2;
            Z80.State.WZ = (ushort)(Z80.Registers.PC + 1);
            Z80.Registers.F = Z80.Registers.F.WithUndocumentedFlags((byte)(Z80.Registers.PC >> 8));
            _cycles = 21;
        }
        else
        {
            _cycles = 16;

        }
    }

    public override string ToString(byte opCode)
    {
        return "ldir";
    }
}
