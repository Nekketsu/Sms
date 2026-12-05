namespace Sms.Cpu.Instructions.GeneralPurposeArithmeticAndCpuControl;

public class CCF(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 4;

    public override byte[] OpCodes { get; } = [0b00111111];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.H, Z80.Registers.F.HasFlag(Registers.Flags.C));
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.C, !Z80.Registers.F.HasFlag(Registers.Flags.C));
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.N, false);
        Z80.Registers.F = Z80.Registers.F.WithUndocumentedFlags((byte)(((byte)Z80.Registers.F ^ Z80.State.Q) | Z80.Registers.A));
    }

    public override string ToString(byte opCode)
    {
        return "ccf";
    }
}
