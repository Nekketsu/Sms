using System.Collections;

namespace Sms;

public sealed class Rom(byte[] data) : IMemory<ushort>
{
    private readonly byte[] _data = data ?? throw new ArgumentNullException(nameof(data));

    public int Length => _data.Length;
    public byte this[ushort address] => _data[address];

    public IEnumerator<byte> GetEnumerator() => ((IEnumerable<byte>)_data).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
