using System.Collections;

namespace Sms;

public sealed class Ram(int length) : IMemory<ushort>
{
    private readonly byte[] _data = new byte[length];

    public int Length => _data.Length;

    public byte this[ushort address]
    {
        get => _data[address];
        set => _data[address] = value;
    }

    public IEnumerator<byte> GetEnumerator() => ((IEnumerable<byte>)_data).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
