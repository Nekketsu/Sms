using Sms.Memory;

namespace Sms.Tests;

public sealed class TestMemory : Mapper
{
    public byte[] Data { get; } = new byte[0x10000];
    public TestMemory(params byte[] program) => program.CopyTo(Data, 0);
    public override int Length => Data.Length;
    public override byte this[ushort address]
    {
        get => Data[address];
        set => Data[address] = value;
    }
}
