using Sms.Memory;

namespace Sms.Performance;

internal sealed class WorkloadMemory : Mapper
{
    private readonly byte[] _data = new byte[0x10000];
    public override int Length => _data.Length;
    public override byte this[ushort address]
    {
        get => _data[address];
        set => _data[address] = value;
    }
}
