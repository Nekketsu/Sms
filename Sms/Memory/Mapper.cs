using System.Collections;

namespace Sms.Memory;

public abstract class Mapper : IMemory<ushort>
{
    public abstract byte this[ushort address] { get; set; }

    public abstract int Length { get; }
    public ushort ReadWord(ushort address)
    {
        var value2 = this[address];
        var value1 = this[(ushort)(address + 1)];

        var value = (ushort)((value1 << 8) | value2);

        return value;
    }

    public void WriteWord(ushort address, ushort value)
    {
        this[address] = (byte)value;
        this[(ushort)(address + 1)] = (byte)(value >> 8);
    }

    public IEnumerator<byte> GetEnumerator()
    {
        for (var i = 0; i < Length; i++)
        {
            yield return this[(ushort)i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
