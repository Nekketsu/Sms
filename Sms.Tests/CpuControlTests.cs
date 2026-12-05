using Sms.Cpu;
using Xunit;

namespace Sms.Tests;

public class CpuControlTests
{
    [Fact]
    public void EveryOpcodeDecodesInEveryZ80PrefixSpace()
    {
        for (var opcode = 0; opcode <= 0xff; opcode++)
        {
            var programs = new[]
            {
                new byte[] { (byte)opcode, 0, 0, 0, 0 },
                [0xcb, (byte)opcode, 0, 0, 0],
                [0xed, (byte)opcode, 0, 0, 0],
                [0xdd, (byte)opcode, 0, 0, 0],
                [0xfd, (byte)opcode, 0, 0, 0],
                [0xdd, 0xcb, 0, (byte)opcode, 0],
                [0xfd, 0xcb, 0, (byte)opcode, 0]
            };
            foreach (var program in programs)
            {
                var cpu = new Z80(new TestMemory(program));
                cpu.Registers.SP = 0x9000;
                cpu.Registers.HL = cpu.Registers.IX = cpu.Registers.IY = 0x8000;

                Assert.True(cpu.ExecuteNextInstruction() > 0,
                    $"Opcode sequence {Convert.ToHexString(program)} consumed no cycles.");
            }
        }
    }

    [Theory]
    [InlineData(0xcb, 0x00, 8)]
    [InlineData(0xed, 0x44, 8)]
    [InlineData(0xdd, 0x00, 8)]
    [InlineData(0xfd, 0x00, 8)]
    [InlineData(0xed, 0x00, 8)]
    [InlineData(0xdd, 0x44, 8)]
    [InlineData(0xfd, 0x44, 8)]
    public void PrefixesReturnCompleteTimingAndPreserveRefreshHighBit(int prefix, int opcode, int cycles)
    {
        var cpu = new Z80(new TestMemory((byte)prefix, (byte)opcode));
        cpu.Registers.R = 0xff;

        Assert.Equal((uint)cycles, cpu.ExecuteNextInstruction());
        Assert.Equal((ushort)2, cpu.Registers.PC);
        Assert.Equal((byte)0x81, cpu.Registers.R);
    }

    [Fact]
    public void LastIndexPrefixWinsAndEveryPrefixConsumesTime()
    {
        var cpu = new Z80(new TestMemory(0xdd, 0xfd, 0x21, 0x34, 0x12));

        Assert.Equal(18u, cpu.ExecuteNextInstruction());
        Assert.Equal((ushort)0x1234, cpu.Registers.IY);
        Assert.Equal((ushort)0, cpu.Registers.IX);
        Assert.Equal((ushort)5, cpu.Registers.PC);
        Assert.Equal((byte)3, cpu.Registers.R);
    }

    [Fact]
    public void IgnoredIndexPrefixDoesNotSkipJumpOperands()
    {
        var cpu = new Z80(new TestMemory(0xdd, 0xc3, 0x34, 0x12));

        Assert.Equal(14u, cpu.ExecuteNextInstruction());
        Assert.Equal((ushort)0x1234, cpu.Registers.PC);
    }

    [Fact]
    public void IndexPrefixBeforeEdIsIgnored()
    {
        var cpu = new Z80(new TestMemory(0xfd, 0xed, 0x44));
        cpu.Registers.A = 1;

        Assert.Equal(12u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0xff, cpu.Registers.A);
        Assert.Equal((ushort)3, cpu.Registers.PC);
        Assert.Equal((byte)3, cpu.Registers.R);
    }

    [Fact]
    public void IndexedCbDisplacementAndFinalOpcodeDoNotIncrementRefresh()
    {
        var memory = new TestMemory(0xfd, 0xcb, 0xfe, 0x46);
        var cpu = new Z80(memory);
        cpu.Registers.IY = 0x102;
        cpu.Registers.R = 0x80;
        memory[0x100] = 1;

        Assert.Equal(20u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0x82, cpu.Registers.R);
        Assert.Equal((ushort)4, cpu.Registers.PC);
        Assert.False(cpu.Registers.F.HasFlag(Registers.Flags.Z));
    }

    [Theory]
    [InlineData(0x44)]
    [InlineData(0x4c)]
    [InlineData(0x54)]
    [InlineData(0x5c)]
    [InlineData(0x64)]
    [InlineData(0x6c)]
    [InlineData(0x74)]
    [InlineData(0x7c)]
    public void EdNegAliasesDoNotExecuteZ180Extensions(int opcode)
    {
        var cpu = new Z80(new TestMemory(0xed, (byte)opcode, 0x42));
        cpu.Registers.A = 1;
        cpu.Registers.BC = 0x1234;

        Assert.Equal(8u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0xff, cpu.Registers.A);
        Assert.Equal((ushort)0x1234, cpu.Registers.BC);
        Assert.Equal((ushort)2, cpu.Registers.PC);
    }

    [Theory]
    [InlineData(0x4e, 0)]
    [InlineData(0x66, 0)]
    [InlineData(0x6e, 0)]
    [InlineData(0x76, 1)]
    [InlineData(0x7e, 2)]
    public void InterruptModeAliasesSelectTheZ80Mode(int opcode, int mode)
    {
        var cpu = new Z80(new TestMemory(0xed, (byte)opcode));

        Assert.Equal(8u, cpu.ExecuteNextInstruction());
        Assert.Equal(mode, cpu.State.InterruptMode);
    }

    [Fact]
    public void EiDefersPendingInterruptUntilTheFollowingInstructionCompletes()
    {
        var cpu = new Z80(new TestMemory(0xfb, 0x00));
        cpu.Registers.SP = 0x2000;
        cpu.State.InterruptMode = 1;

        Assert.Equal(4u, cpu.ExecuteNextInstruction());
        Assert.Equal(0u, cpu.ServiceInterrupts(true));
        Assert.Equal(4u, cpu.ExecuteNextInstruction());
        Assert.Equal(13u, cpu.ServiceInterrupts(true));
        Assert.Equal((ushort)0x38, cpu.Registers.PC);
        Assert.Equal((ushort)2, cpu.Memory.ReadWord(cpu.Registers.SP));
        Assert.False(cpu.Registers.IFF1);
        Assert.False(cpu.Registers.IFF2);
    }

    [Fact]
    public void HaltWaitsAndInterruptReturnsToTheFollowingByte()
    {
        var memory = new TestMemory(0xfb, 0x76, 0x06, 0x42);
        memory[0x38] = 0xed;
        memory[0x39] = 0x4d;
        var cpu = new Z80(memory);
        cpu.Registers.SP = 0x2000;
        cpu.State.InterruptMode = 1;

        cpu.ExecuteNextInstruction();
        Assert.Equal(0u, cpu.ServiceInterrupts(true));
        cpu.ExecuteNextInstruction();
        Assert.True(cpu.State.Halted);
        Assert.Equal((ushort)2, cpu.Registers.PC);
        Assert.Equal(4u, cpu.ExecuteNextInstruction());
        Assert.Equal((ushort)2, cpu.Registers.PC);
        Assert.Equal((byte)0, cpu.Registers.B);
        Assert.Equal(13u, cpu.ServiceInterrupts(true));
        Assert.False(cpu.State.Halted);
        Assert.Equal(14u, cpu.ExecuteNextInstruction());
        Assert.Equal((ushort)2, cpu.Registers.PC);
        Assert.Equal(7u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0x42, cpu.Registers.B);
    }

    [Fact]
    public void NmiCanBeServicedAgainAfterRetn()
    {
        var memory = new TestMemory();
        memory[0x66] = 0xed;
        memory[0x67] = 0x45;
        var cpu = new Z80(memory);
        cpu.Registers.PC = 0x1234;
        cpu.Registers.SP = 0x2000;
        cpu.Registers.IFF1 = cpu.Registers.IFF2 = true;

        for (var i = 0; i < 2; i++)
        {
            cpu.Registers.NMI = true;
            Assert.Equal(11u, cpu.ServiceInterrupts(false));
            Assert.False(cpu.Registers.IFF1);
            Assert.True(cpu.Registers.IFF2);
            Assert.Equal(14u, cpu.ExecuteNextInstruction());
            Assert.True(cpu.Registers.IFF1);
            Assert.Equal((ushort)0x1234, cpu.Registers.PC);
            Assert.Equal((ushort)0x2000, cpu.Registers.SP);
        }
    }

    [Fact]
    public void Im0ExecutesTheSuppliedRestartWithoutConsumingMemory()
    {
        var cpu = new Z80(new TestMemory());
        cpu.Registers.PC = 0x1234;
        cpu.Registers.SP = 0x2000;
        cpu.Registers.IFF1 = true;

        Assert.Equal(13u, cpu.ServiceInterrupts(true, 0xef));
        Assert.Equal((ushort)0x28, cpu.Registers.PC);
        Assert.Equal((ushort)0x1234, cpu.Memory.ReadWord(cpu.Registers.SP));
        Assert.Equal((byte)1, cpu.Registers.R);
    }

    [Fact]
    public void Im2ReadsTheVectorWithAddressWraparound()
    {
        var memory = new TestMemory(0x12);
        memory[0xffff] = 0x34;
        var cpu = new Z80(memory);
        cpu.Registers.PC = 0x4567;
        cpu.Registers.SP = 0x2000;
        cpu.Registers.I = 0xff;
        cpu.Registers.IFF1 = true;
        cpu.State.InterruptMode = 2;

        Assert.Equal(19u, cpu.ServiceInterrupts(true));
        Assert.Equal((ushort)0x1234, cpu.Registers.PC);
        Assert.Equal((ushort)0x4567, memory.ReadWord(cpu.Registers.SP));
    }
}
