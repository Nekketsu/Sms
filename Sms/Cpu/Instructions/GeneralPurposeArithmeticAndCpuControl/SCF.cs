namespace Sms.Cpu.Instructions.GeneralPurposeArithmeticAndCpuControl;

public class SC(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 4;

    public override byte[] OpCodes { get; } = [0b00110111];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.H, false);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.N, false);
        Z80.Registers.F = Z80.Registers.F.SetFlags(Registers.Flags.C, true);
        Z80.Registers.F = Z80.Registers.F.WithUndocumentedFlags((byte)(((byte)Z80.Registers.F ^ Z80.State.Q) | Z80.Registers.A));
    }
}
