using Sms.Cpu;
using Xunit;

namespace Sms.Tests;

public class CpuBlockTests
{
    [Theory]
    [InlineData(0xb0)]
    [InlineData(0xb8)]
    [InlineData(0xb1)]
    [InlineData(0xb9)]
    public void RepeatingMemoryBlocksExposePcBitsUntilTheirFinalIteration(int opcode)
    {
        var memory = new TestMemory();
        memory[0x2800] = 0xed;
        memory[0x2801] = (byte)opcode;
        var cpu = new Z80(memory);
        cpu.Registers.PC = 0x2800;
        cpu.Registers.HL = 0x4000;
        cpu.Registers.DE = 0x5000;
        cpu.Registers.BC = 2;
        cpu.Registers.A = 1;

        Assert.Equal(21u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0x28, (byte)((byte)cpu.Registers.F & 0x28));
        Assert.Equal((ushort)0x2801, cpu.State.WZ);
        Assert.Equal(16u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0, (byte)((byte)cpu.Registers.F & 0x28));
        Assert.Equal((ushort)0x2802, cpu.Registers.PC);
    }

    [Theory]
    [InlineData(0xb2, 0x02, 0x01, 0x01, 0x2c)] // No carry, parity is adjusted.
    [InlineData(0xb2, 0x11, 0x80, 0x80, 0x3b)] // Carry, negative input, B crosses nibble.
    [InlineData(0xb2, 0x10, 0x81, 0x7f, 0x39)] // Carry, positive input, B ends in F.
    [InlineData(0xba, 0x02, 0x03, 0x01, 0x2c)]
    [InlineData(0xba, 0x11, 0x82, 0x80, 0x3b)]
    [InlineData(0xba, 0x10, 0x83, 0x7f, 0x39)]
    public void RepeatingInputUpdatesHalfCarryAndParityDuringItsExtraCycles(int opcode, int b, int c, int data, int expectedFlags)
    {
        var memory = new TestMemory();
        memory[0x2800] = 0xed;
        memory[0x2801] = (byte)opcode;
        var cpu = new Z80(memory);
        cpu.Registers.PC = 0x2800;
        cpu.Registers.HL = 0x4000;
        cpu.Registers.BC = (ushort)((b << 8) | c);
        var reads = 0;
        cpu.Ports.PortReaders[(byte)c] = () => { reads++; return (byte)data; };

        Assert.Equal(21u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)expectedFlags, (byte)cpu.Registers.F);
        Assert.Equal((byte)expectedFlags, cpu.State.Q);
        Assert.Equal(1, reads);
        Assert.Equal((byte)data, memory[0x4000]);
        Assert.Equal((ushort)0x2801, cpu.State.WZ);
    }

    [Theory]
    [InlineData(0xb3, 0x02, 0x4001, 0x01, 0x2c)]
    [InlineData(0xb3, 0x11, 0x4080, 0x80, 0x3b)]
    [InlineData(0xb3, 0x10, 0x4081, 0x7f, 0x39)]
    [InlineData(0xbb, 0x02, 0x4003, 0x01, 0x2c)]
    [InlineData(0xbb, 0x11, 0x4082, 0x80, 0x3b)]
    [InlineData(0xbb, 0x10, 0x4083, 0x7f, 0x39)]
    public void RepeatingOutputUsesTheTransferredByteForItsExtraFlagChanges(int opcode, int b, int hl, int data, int expectedFlags)
    {
        var memory = new TestMemory();
        memory[0x2800] = 0xed;
        memory[0x2801] = (byte)opcode;
        memory[(ushort)hl] = (byte)data;
        var cpu = new Z80(memory);
        cpu.Registers.PC = 0x2800;
        cpu.Registers.HL = (ushort)hl;
        cpu.Registers.BC = (ushort)((b << 8) | 0xbe);
        var written = new List<byte>();
        cpu.Ports.PortWriters[0xbe] = value => written.Add(value);

        Assert.Equal(21u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)expectedFlags, (byte)cpu.Registers.F);
        Assert.Equal(new byte[] { (byte)data }, written);
        Assert.Equal((ushort)0x2801, cpu.State.WZ);
    }

    [Fact]
    public void FinalInputIterationKeepsOrdinaryIniFlagsAndPortMemptr()
    {
        var memory = new TestMemory(0xed, 0xb2);
        var cpu = new Z80(memory);
        cpu.Registers.HL = 0x4000;
        cpu.Registers.BC = 0x0101;
        cpu.Ports.PortReaders[1] = () => 1;

        Assert.Equal(16u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0x44, (byte)cpu.Registers.F);
        Assert.Equal((ushort)0x0102, cpu.State.WZ);
    }

    [Fact]
    public void CpirComparesOneByteAndStopsAtTheFirstMatch()
    {
        var memory = new TestMemory(0xed, 0xb1);
        memory[0x100] = 0x42;
        memory[0x101] = 1;
        var cpu = new Z80(memory);
        cpu.Registers.A = 0x42;
        cpu.Registers.HL = 0x100;
        cpu.Registers.BC = 2;

        Assert.Equal(16u, cpu.ExecuteNextInstruction());
        Assert.True(cpu.Registers.F.HasFlag(Registers.Flags.Z));
        Assert.Equal((ushort)2, cpu.Registers.PC);
        Assert.Equal((ushort)0x101, cpu.Registers.HL);
        Assert.Equal((ushort)1, cpu.Registers.BC);
    }

    [Fact]
    public void CpdrUsesRepeatTimingUntilItsFinalIteration()
    {
        var memory = new TestMemory(0xed, 0xb9);
        memory[0x100] = 1;
        memory[0xff] = 2;
        var cpu = new Z80(memory);
        cpu.Registers.A = 3;
        cpu.Registers.HL = 0x100;
        cpu.Registers.BC = 2;

        Assert.Equal(21u, cpu.ExecuteNextInstruction());
        Assert.Equal((ushort)0, cpu.Registers.PC);
        Assert.Equal(16u, cpu.ExecuteNextInstruction());
        Assert.Equal((ushort)2, cpu.Registers.PC);
        Assert.Equal((ushort)0, cpu.Registers.BC);
    }

    [Fact]
    public void LdirTransfersTheRequestedBytesAndClearsParityOverflowOnCompletion()
    {
        var memory = new TestMemory(0xed, 0xb0);
        memory[0x100] = 0x12;
        memory[0x101] = 0x34;
        memory[0x202] = 0xaa;
        var cpu = new Z80(memory);
        cpu.Registers.HL = 0x100;
        cpu.Registers.DE = 0x200;
        cpu.Registers.BC = 2;
        cpu.Registers.F = Registers.Flags.C | Registers.Flags.Z;

        Assert.Equal(21u, cpu.ExecuteNextInstruction());
        Assert.True(cpu.Registers.F.HasFlag(Registers.Flags.PV));
        Assert.Equal(16u, cpu.ExecuteNextInstruction());
        Assert.False(cpu.Registers.F.HasFlag(Registers.Flags.PV));
        Assert.True(cpu.Registers.F.HasFlag(Registers.Flags.C | Registers.Flags.Z));
        Assert.Equal((byte)0x12, memory[0x200]);
        Assert.Equal((byte)0x34, memory[0x201]);
        Assert.Equal((byte)0xaa, memory[0x202]);
    }

    [Theory]
    [InlineData(0xa8)]
    [InlineData(0xb8)]
    public void LddAndLddrDoNotOverwriteTheByteAfterTheDestination(int opcode)
    {
        var memory = new TestMemory(0xed, (byte)opcode);
        memory[0x100] = 0x12;
        memory[0x101] = 0x34;
        memory[0x201] = 0xaa;
        var cpu = new Z80(memory);
        cpu.Registers.HL = 0x100;
        cpu.Registers.DE = 0x200;
        cpu.Registers.BC = 1;

        Assert.Equal(16u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0x12, memory[0x200]);
        Assert.Equal((byte)0xaa, memory[0x201]);
        Assert.Equal((ushort)0xff, cpu.Registers.HL);
        Assert.Equal((ushort)0x1ff, cpu.Registers.DE);
    }

    [Fact]
    public void OtdrWritesEveryByteAndReturnsSixteenCyclesForTheLastByte()
    {
        var memory = new TestMemory(0xed, 0xbb);
        memory[0x100] = 0x34;
        memory[0xff] = 0x12;
        var cpu = new Z80(memory);
        cpu.Registers.HL = 0x100;
        cpu.Registers.BC = 0x02be;
        var written = new List<byte>();
        cpu.Ports.PortWriters[0xbe] = value => written.Add(value);

        Assert.Equal(21u, cpu.ExecuteNextInstruction());
        Assert.Equal(16u, cpu.ExecuteNextInstruction());
        Assert.Equal(new byte[] { 0x34, 0x12 }, written);
        Assert.Equal((byte)0, cpu.Registers.B);
    }

    [Theory]
    [InlineData(0xdd)]
    [InlineData(0xfd)]
    public void IndexHalfImmediateLoadsHaveElevenCycles(int prefix)
    {
        var cpu = new Z80(new TestMemory((byte)prefix, 0x26, 0x42));

        Assert.Equal(11u, cpu.ExecuteNextInstruction());
        Assert.Equal((ushort)3, cpu.Registers.PC);
        Assert.Equal((byte)0x42, prefix == 0xdd ? cpu.Registers.IXH : cpu.Registers.IYH);
    }

    [Fact]
    public void UnconditionalRelativeJumpHasTwelveCycles()
    {
        var cpu = new Z80(new TestMemory(0x18, 0xfe));

        Assert.Equal(12u, cpu.ExecuteNextInstruction());
        Assert.Equal((ushort)0, cpu.Registers.PC);
    }
}
