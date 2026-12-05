namespace Sms.Cpu.Instructions.Jump;

public class JR_NZ_e(Z80 z80) : Instruction(z80)
{
    private uint _cycles;
    public override uint Cycles => _cycles;
    public override byte[] OpCodes { get; } = [0b00100000];

    protected override void InnerExecute(byte opCode)
    {
        var condition = !Z80.Registers.F.HasFlag(Registers.Flags.Z);

        if (condition)
        {
            var e = (sbyte)Z80.Memory[Z80.Registers.PC++];

            Z80.Registers.PC += (ushort)e;
            Z80.State.WZ = Z80.Registers.PC;

            _cycles = 12;
        }
        else
        {
            Z80.Registers.PC++;

            _cycles = 7;
        }
    }

    public override string ToString(byte opCode)
    {
        var e = (sbyte)Z80.Memory[(ushort)(Z80.Registers.PC + 1)] + 2;

        return $"jr nz, 0x{e + Z80.Registers.PC:x}";
    }
}
