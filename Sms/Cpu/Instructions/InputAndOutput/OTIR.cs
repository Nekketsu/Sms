namespace Sms.Cpu.Instructions.InputAndOutput;

public class OTIR(Z80 z80) : EdInstruction(z80)
{
    private uint _cycles;
    public override uint Cycles => _cycles;
    public override byte[] OpCodes { get; } = [0b10110011];

    protected override void InnerExecute(byte opCode)
    {
        Z80.Alu.Outi();

        if (Z80.Registers.B != 0)
        {
            Z80.Registers.PC -= 2;
            Z80.State.WZ = (ushort)(Z80.Registers.PC + 1);
            BlockIoRepeat.ApplyFlags(Z80);

            _cycles = 21;
        }
        else
        {
            _cycles = 16;
        }
    }

    public override string ToString(byte opCode)
    {
        return "otir";
    }
}
