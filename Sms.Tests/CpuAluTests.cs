using System.Numerics;
using Sms.Cpu.Instructions.GeneralPurposeArithmeticAndCpuControl;
using Xunit;
using Flags = Sms.Cpu.Registers.Flags;

namespace Sms.Tests;

public class CpuAluTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void EightBitArithmeticMatchesSignedAndUnsignedArithmetic(bool subtract, bool carry)
    {
        var cpu = new Z80(new TestMemory());
        for (var a = 0; a < 256; a++)
        {
            for (var b = 0; b < 256; b++)
            {
                cpu.Registers.A = (byte)a;
                cpu.Registers.F = (Flags)0xff;
                if (subtract)
                {
                    cpu.Alu.Sub((byte)b, carry);
                }
                else
                {
                    cpu.Alu.Add((byte)b, carry);
                }

                var expected = Arithmetic(a, b, subtract, carry);
                Assert.Equal(expected.Result, cpu.Registers.A);
                Assert.Equal(expected.Flags, (byte)cpu.Registers.F);
            }
        }
    }

    [Fact]
    public void ComparePreservesAccumulatorAndTakesUndocumentedFlagsFromOperand()
    {
        var cpu = new Z80(new TestMemory());
        for (var a = 0; a < 256; a++)
        {
            for (var b = 0; b < 256; b++)
            {
                cpu.Registers.A = (byte)a;
                cpu.Registers.F = (Flags)0xff;
                cpu.Alu.Compare((byte)b);
                var expected = Arithmetic(a, b, true, false);
                Assert.Equal((byte)a, cpu.Registers.A);
                Assert.Equal((byte)((expected.Flags & ~0x28) | (b & 0x28)), (byte)cpu.Registers.F);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IncrementAndDecrementPreserveCarry(bool carry)
    {
        var cpu = new Z80(new TestMemory());
        for (var value = 0; value < 256; value++)
        {
            foreach (var subtract in new[] { false, true })
            {
                cpu.Registers.F = (Flags)(carry ? 0xff : 0xfe);
                var actual = subtract ? cpu.Alu.Dec((byte)value) : cpu.Alu.Inc((byte)value);
                var expected = Arithmetic(value, 1, subtract, false);
                Assert.Equal(expected.Result, actual);
                Assert.Equal((byte)((expected.Flags & ~1) | (carry ? 1 : 0)), (byte)cpu.Registers.F);
            }
        }
    }

    [Fact]
    public void LogicalOperationsComputeParityAndAllResultFlags()
    {
        var cpu = new Z80(new TestMemory());
        for (var a = 0; a < 256; a++)
        {
            for (var b = 0; b < 256; b++)
            {
                for (var operation = 0; operation < 3; operation++)
                {
                    cpu.Registers.A = (byte)a;
                    cpu.Registers.F = (Flags)0xff;
                    byte expected;
                    switch (operation)
                    {
                        case 0: cpu.Alu.And((byte)b); expected = (byte)(a & b); break;
                        case 1: cpu.Alu.Or((byte)b); expected = (byte)(a | b); break;
                        default: cpu.Alu.Xor((byte)b); expected = (byte)(a ^ b); break;
                    }
                    Assert.Equal(expected, cpu.Registers.A);
                    Assert.Equal((byte)(ResultFlags(expected) | (operation == 0 ? 0x10 : 0)), (byte)cpu.Registers.F);
                }
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DecimalAdjustProducesCorrectPackedBcdForEveryDecimalOperand(bool subtract)
    {
        var cpu = new Z80(new TestMemory());
        var daa = new DAA(cpu);
        for (var a = 0; a < 100; a++)
        {
            for (var b = 0; b < 100; b++)
            {
                for (var carry = 0; carry < 2; carry++)
                {
                    cpu.Registers.A = PackedBcd(a);
                    cpu.Registers.F = 0;
                    if (subtract)
                    {
                        cpu.Alu.Sub(PackedBcd(b), carry != 0);
                    }
                    else
                    {
                        cpu.Alu.Add(PackedBcd(b), carry != 0);
                    }

                    var before = cpu.Registers.A;
                    daa.Execute(0x27);
                    var decimalResult = subtract ? a - b - carry : a + b + carry;
                    var expected = PackedBcd((decimalResult + 100) % 100);
                    var expectedFlags = ResultFlags(expected)
                        | ((before ^ expected) & 0x10)
                        | (subtract ? 2 : 0)
                        | (decimalResult < 0 || decimalResult >= 100 ? 1 : 0);
                    Assert.Equal(expected, cpu.Registers.A);
                    Assert.Equal((byte)expectedFlags, (byte)cpu.Registers.F);
                }
            }
        }
    }

    [Fact]
    public void LddCopiesExactlyOneByteAndSetsTransferFlags()
    {
        var memory = new TestMemory(0xed, 0xa8);
        var cpu = new Z80(memory);
        cpu.Registers.HL = 0xc100;
        cpu.Registers.DE = 0xc200;
        cpu.Registers.BC = 1;
        cpu.Registers.A = 0;
        cpu.Registers.F = (Flags)0xff;
        memory.Data[0xc100] = 0x0a;
        memory.Data[0xc101] = 0x34;
        memory.Data[0xc201] = 0x99;

        Assert.Equal(16u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0x0a, memory.Data[0xc200]);
        Assert.Equal((byte)0x99, memory.Data[0xc201]);
        Assert.Equal((ushort)0xc0ff, cpu.Registers.HL);
        Assert.Equal((ushort)0xc1ff, cpu.Registers.DE);
        Assert.Equal((ushort)0, cpu.Registers.BC);
        Assert.Equal((byte)0xe9, (byte)cpu.Registers.F);
    }

    [Theory]
    [InlineData(0xa2, 0, 0xc0ff, 0xc100)]
    [InlineData(0xaa, 2, 0xc001, 0xc000)]
    public void BlockInputFlagsDependOnInputByteRatherThanMemoryAddress(int opcode, int port, int address, int after)
    {
        var memory = new TestMemory(0xed, (byte)opcode);
        var cpu = new Z80(memory);
        cpu.Registers.B = 2;
        cpu.Registers.C = (byte)port;
        cpu.Registers.HL = (ushort)address;
        cpu.Registers.F = (Flags)0xff;
        cpu.Ports.PortReaders[(byte)port] = () => 0xff;

        Assert.Equal(16u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0xff, memory.Data[address]);
        Assert.Equal((ushort)after, cpu.Registers.HL);
        Assert.Equal((byte)1, cpu.Registers.B);
        Assert.Equal((byte)0x13, (byte)cpu.Registers.F);
    }

    [Theory]
    [InlineData(0xdd, 0x84, 8)]
    [InlineData(0xfd, 0x84, 8)]
    [InlineData(0xdd, 0x24, 8)]
    [InlineData(0xfd, 0x2d, 8)]
    [InlineData(0xdd, 0x34, 23)]
    [InlineData(0xfd, 0x34, 23)]
    [InlineData(0xdd, 0x35, 23)]
    [InlineData(0xfd, 0x35, 23)]
    [InlineData(0xdd, 0x29, 15)]
    [InlineData(0xfd, 0x29, 15)]
    public void IndexedArithmeticReturnsFullInstructionTiming(int prefix, int opcode, int cycles)
    {
        var cpu = new Z80(new TestMemory((byte)prefix, (byte)opcode, 0xff));
        cpu.Registers.IX = cpu.Registers.IY = 0xc101;
        Assert.Equal((uint)cycles, cpu.ExecuteNextInstruction());
    }

    [Theory]
    [InlineData(0xdd)]
    [InlineData(0xfd)]
    public void IndexedRotateCopiesResultToMemoryAndRegisterWithCorrectFlagsAndTiming(int prefix)
    {
        var memory = new TestMemory((byte)prefix, 0xcb, 0xff, 0x00); // RLC (IX/IY-1),B
        var cpu = new Z80(memory);
        cpu.Registers.IX = cpu.Registers.IY = 0xc101;
        memory.Data[0xc100] = 0x94;
        Assert.Equal(23u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0x29, cpu.Registers.B);
        Assert.Equal((byte)0x29, memory.Data[0xc100]);
        Assert.Equal((byte)0x29, (byte)cpu.Registers.F);
        Assert.Equal((ushort)0xc100, cpu.State.WZ);
    }

    [Fact]
    public void IndexedBitUsesAddressHighByteForUndocumentedFlags()
    {
        var memory = new TestMemory(0xfd, 0xcb, 0xff, 0x46); // BIT 0,(IY-1)
        var cpu = new Z80(memory);
        cpu.Registers.IY = 0x2801;
        cpu.Registers.F = Flags.C;
        memory.Data[0x2800] = 0;
        Assert.Equal(20u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0x7d, (byte)cpu.Registers.F);
        Assert.Equal((ushort)0x2800, cpu.State.WZ);
    }

    [Fact]
    public void BitAtHlUsesMemoryPointerWithoutChangingIt()
    {
        var memory = new TestMemory(0xcb, 0x46);
        var cpu = new Z80(memory);
        cpu.Registers.HL = 0xc000;
        cpu.State.WZ = 0x2800;
        Assert.Equal(12u, cpu.ExecuteNextInstruction());
        Assert.Equal((byte)0x7c, (byte)cpu.Registers.F);
        Assert.Equal((ushort)0x2800, cpu.State.WZ);
    }

    [Fact]
    public void SixteenBitAddPreservesSignZeroParityAndUsesHighResultByteForUndocumentedFlags()
    {
        var cpu = new Z80(new TestMemory());
        cpu.Registers.F = (Flags)0xc4;
        var result = cpu.Alu.Add((ushort)0x1fff, (ushort)0x0801);
        Assert.Equal((ushort)0x2800, result);
        Assert.Equal((byte)0xfc, (byte)cpu.Registers.F);
        Assert.Equal((ushort)0x2000, cpu.State.WZ);
    }

    [Fact]
    public void SixteenBitBitOperationsPreserveTheHighByte()
    {
        Assert.Equal((ushort)0xabcd, ((ushort)0x2bcd).SetBit(15));
        Assert.Equal((ushort)0x2bcd, ((ushort)0xabcd).ResetBit(15));
        Assert.Equal((ushort)0xabcc, ((ushort)0xabcd).SetBit(0, false));
    }

    [Fact]
    public void RegisterCollectionsPreserveAliasingBetweenPairsAndByteHalves()
    {
        var cpu = new Z80(new TestMemory(0xdd, 0x24));
        cpu.Alu.Registers16Bit[2] = 0x1234;
        Assert.Equal((byte)0x12, cpu.Alu.Registers8Bit[4]);
        Assert.Equal((byte)0x34, cpu.Alu.Registers8Bit[5]);
        cpu.Alu.Registers8BitIX[4] = 0x28;
        cpu.Alu.Registers8BitIX[5] = 0xff;
        Assert.Equal((ushort)0x28ff, cpu.Registers.IX);
        cpu.ExecuteNextInstruction(); // exercises bound RegisterCollection delegates
        Assert.Equal((ushort)0x29ff, cpu.Registers.IX);
        Assert.Equal((byte)0x29, cpu.Alu.Registers8BitIX[4]);
    }

    private static (byte Result, byte Flags) Arithmetic(int a, int b, bool subtract, bool carry)
    {
        var c = carry ? 1 : 0;
        var unsigned = subtract ? a - b - c : a + b + c;
        var signed = subtract ? (sbyte)a - (sbyte)b - c : (sbyte)a + (sbyte)b + c;
        var result = (byte)unsigned;
        var halfCarry = subtract ? (a % 16) - (b % 16) - c < 0 : (a % 16) + (b % 16) + c >= 16;
        var flags = (result & 0xa8) | (result == 0 ? 0x40 : 0)
            | (halfCarry ? 0x10 : 0) | (signed < -128 || signed > 127 ? 4 : 0)
            | (subtract ? 2 : 0) | (unsigned < 0 || unsigned > 255 ? 1 : 0);
        return (result, (byte)flags);
    }

    private static int ResultFlags(byte value) => (value & 0xa8)
        | (value == 0 ? 0x40 : 0)
        | (BitOperations.PopCount(value) % 2 == 0 ? 4 : 0);

    private static byte PackedBcd(int value) => (byte)((value / 10 << 4) | value % 10);
}
