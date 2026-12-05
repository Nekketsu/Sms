using Sms.Cpu;
using Xunit;

namespace Sms.Tests;

public class CpuFlagHistoryTests
{
    [Fact]
    public void FlagWriteHistoryDistinguishesAnAluResultOfZeroFromNoFlagWrite()
    {
        var cpu = new Z80(new TestMemory(0x04, 0x00)); // INC B; NOP

        cpu.ExecuteNextInstruction(); // B=1, F=0, but INC did write the flags.
        Assert.Equal((byte)0, cpu.State.Q);
        Assert.True(cpu.State.FlagsModifiedLastInstruction);
        cpu.ExecuteNextInstruction();
        Assert.Equal((byte)0, cpu.State.Q);
        Assert.False(cpu.State.FlagsModifiedLastInstruction);
    }

    [Theory]
    [InlineData(0x37)]
    [InlineData(0x3f)]
    public void CarryInstructionsKeepOldUndocumentedBitsAfterNop(int opcode)
    {
        var cpu = new Z80(new TestMemory(0x00, (byte)opcode));
        cpu.Registers.F = (Registers.Flags)0x28;
        cpu.State.Q = 0x28;

        cpu.ExecuteNextInstruction();
        Assert.Equal((byte)0, cpu.State.Q);
        cpu.ExecuteNextInstruction();

        Assert.Equal((byte)0x29, (byte)cpu.Registers.F);
        Assert.Equal((byte)0x29, cpu.State.Q);
    }

    [Theory]
    [InlineData(0x37)]
    [InlineData(0x3f)]
    public void WritingTheSameFlagValueStillChangesCarryInstructionBehavior(int opcode)
    {
        // INC B from 27h to 28h writes F=28h, identical to the initial flags.
        var cpu = new Z80(new TestMemory(0x04, (byte)opcode));
        cpu.Registers.B = 0x27;
        cpu.Registers.F = (Registers.Flags)0x28;

        cpu.ExecuteNextInstruction();
        Assert.Equal((byte)0x28, (byte)cpu.Registers.F);
        Assert.Equal((byte)0x28, cpu.State.Q);
        cpu.ExecuteNextInstruction();

        Assert.Equal((byte)0x01, (byte)cpu.Registers.F);
    }

    [Theory]
    [InlineData(0x37)]
    [InlineData(0x3f)]
    public void PopAfDoesNotCountAsWritingTheAluFlagLatch(int opcode)
    {
        var memory = new TestMemory(0xf1, (byte)opcode);
        memory[0x100] = 0x28;
        memory[0x101] = 0;
        var cpu = new Z80(memory);
        cpu.Registers.SP = 0x100;
        cpu.State.Q = 0x28;

        cpu.ExecuteNextInstruction();
        Assert.Equal((byte)0, cpu.State.Q);
        cpu.ExecuteNextInstruction();

        Assert.Equal((byte)0x29, (byte)cpu.Registers.F);
    }

    [Theory]
    [InlineData(0x37)]
    [InlineData(0x3f)]
    public void ExchangeAfDoesNotCountAsWritingTheAluFlagLatch(int opcode)
    {
        var cpu = new Z80(new TestMemory(0x08, (byte)opcode));
        cpu.Registers.AFShadow = 0x0028;
        cpu.State.Q = 0x28;

        cpu.ExecuteNextInstruction();
        Assert.Equal((byte)0, cpu.State.Q);
        cpu.ExecuteNextInstruction();

        Assert.Equal((byte)0x29, (byte)cpu.Registers.F);
    }

    [Theory]
    [InlineData(0xdd, 0x37)]
    [InlineData(0xfd, 0x37)]
    [InlineData(0xdd, 0x3f)]
    [InlineData(0xfd, 0x3f)]
    public void IgnoredIndexPrefixClearsFlagHistoryBeforeCarryInstruction(int prefix, int opcode)
    {
        var cpu = new Z80(new TestMemory(0x04, (byte)prefix, (byte)opcode));
        cpu.Registers.B = 0x27;

        cpu.ExecuteNextInstruction();
        Assert.Equal((byte)0x28, cpu.State.Q);
        Assert.Equal(8u, cpu.ExecuteNextInstruction());

        Assert.Equal((byte)0x29, (byte)cpu.Registers.F);
        Assert.Equal((byte)0x29, cpu.State.Q);
    }

    [Theory]
    [InlineData(0xcb, 0x00)] // RLC B
    [InlineData(0xcb, 0x40)] // BIT 0,B
    [InlineData(0xed, 0x44)] // NEG
    [InlineData(0xed, 0x57)] // LD A,I
    [InlineData(0xed, 0x42)] // SBC HL,BC
    [InlineData(0xed, 0x4a)] // ADC HL,BC
    [InlineData(0xed, 0xa1)] // CPI
    public void FlagWritingPrefixedInstructionsPreserveTheFinalLatch(int prefix, int opcode)
    {
        var cpu = new Z80(new TestMemory((byte)prefix, (byte)opcode, 0x37));
        cpu.Registers.B = 0x28;
        cpu.Registers.A = 0x28;
        cpu.Registers.I = 0x28;
        cpu.Registers.HL = 0x2000;

        cpu.ExecuteNextInstruction();
        Assert.Equal((byte)cpu.Registers.F, cpu.State.Q);
        cpu.ExecuteNextInstruction();

        Assert.Equal((byte)(cpu.Registers.A & 0x28), (byte)((byte)cpu.Registers.F & 0x28));
    }

    [Theory]
    [InlineData(0xcb, 0xc0)] // SET 0,B
    [InlineData(0xcb, 0x80)] // RES 0,B
    [InlineData(0xed, 0x4f)] // LD R,A
    [InlineData(0xed, 0x00)] // Unassigned ED NOP
    public void NonFlagWritingPrefixedInstructionsClearTheLatch(int prefix, int opcode)
    {
        var cpu = new Z80(new TestMemory((byte)prefix, (byte)opcode, 0x37));
        cpu.Registers.F = (Registers.Flags)0x28;
        cpu.State.Q = 0x28;

        cpu.ExecuteNextInstruction();
        Assert.Equal((byte)0, cpu.State.Q);
        cpu.ExecuteNextInstruction();

        Assert.Equal((byte)0x29, (byte)cpu.Registers.F);
    }

    [Fact]
    public void ConsecutiveCarryInstructionsUseTheUpdatedLatch()
    {
        var cpu = new Z80(new TestMemory(0x3f, 0x3f));
        cpu.Registers.F = (Registers.Flags)0x29;

        cpu.ExecuteNextInstruction();
        Assert.Equal((byte)0x38, (byte)cpu.Registers.F);
        Assert.Equal((byte)0x38, cpu.State.Q);
        cpu.ExecuteNextInstruction();

        Assert.Equal((byte)0x01, (byte)cpu.Registers.F);
        Assert.Equal((byte)0x01, cpu.State.Q);
    }
}
