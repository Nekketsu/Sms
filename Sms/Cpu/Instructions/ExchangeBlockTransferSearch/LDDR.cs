namespace Sms.Cpu.Instructions.ExchangeBlockTransferSearch;

public class LDDR(Z80 z80) : EdInstruction(z80)
{
    private uint _cycles;
    public override uint Cycles => _cycles; // 21, 16
    public override byte[] OpCodes { get; } = [0b10111000];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Alu.Ldd();

        if (Z80.Registers.BC != 0)
        {
            _cycles = 21;
            Z80.Registers.PC -= 2;
            Z80.State.WZ = (ushort)(Z80.Registers.PC + 1);
            Z80.Registers.F = Z80.Registers.F.WithUndocumentedFlags((byte)(Z80.Registers.PC >> 8));
        }
        else
        {
            _cycles = 16;

        }
    }
}
