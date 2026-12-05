namespace Sms.Cpu.Instructions.ExchangeBlockTransferSearch;

public class CPIR(Z80 z80) : EdInstruction(z80)
{
    private uint _cycles;
    public override uint Cycles => _cycles; // 21, 16
    public override byte[] OpCodes { get; } = [0b10110001];

    protected override void InnerExecute(byte opCode)
    {
        var value = Z80.Memory[Z80.Registers.HL];
        var result = Z80.Registers.A - value;
        Z80.Registers.HL++;
        Z80.Registers.BC--;

        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.S, (result & (1 << 7)) != 0);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.Z, result == 0);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.H, ((Z80.Registers.A ^ result ^ value) & (1 << 4)) != 0);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.PV, Z80.Registers.BC != 0);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.N, true);
        var adjusted = result - (Z80.Registers.F.HasFlag(Registers.Flags.H) ? 1 : 0);
        Z80.Registers.F = Z80.Registers.F.WithUndocumentedFlags((byte)((adjusted & 8) | ((adjusted & 2) << 4)));
        Z80.State.WZ++;

        if (Z80.Registers.BC != 0 && result != 0)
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
}
