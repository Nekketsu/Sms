namespace Sms.Cpu.Instructions.Jump;

public class JP_nn(Z80 z80) : Instruction(z80)
{
    public override uint Cycles => 10;
    public override byte[] OpCodes { get; } = [0b11000011];

    protected override void InnerExecute(byte opCode)
    {
        var nn = Z80.Memory.ReadWord(Z80.Registers.PC);

        Z80.Registers.PC = nn;
        Z80.State.WZ = nn;
    }

    public override string ToString(byte opCode)
    {
        var nn = Z80.Memory.ReadWord((ushort)(Z80.Registers.PC + 1));

        return $"jp 0x{nn:x}";
    }
}
