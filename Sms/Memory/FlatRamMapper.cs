namespace Sms.Memory;

internal sealed class FlatRamMapper : Mapper
{
    private readonly byte[] _data = new byte[0x10000];

    public override int Length => _data.Length;

    public override byte this[ushort address]
    {
        get => _data[address];
        set => _data[address] = value;
    }
}
