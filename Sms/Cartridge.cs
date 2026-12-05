using System.Collections;
using Sms.Memory;

namespace Sms;

public class Cartridge : IMemory<uint>
{
    private readonly byte[] _data;
    public bool IsOneMegCartridge { get; }
    public bool IsCodeMasters { get; }
    public int Length => _data.Length;
    public Mapper Mapper { get; }

    public byte this[uint address] => _data[address];

    public Cartridge(byte[] data, bool? isCodeMasters = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length == 0)
        {
            throw new ArgumentException("The cartridge must contain ROM data.", nameof(data));
        }

        _data = [.. data];

        IsOneMegCartridge = Length > 0x80000;
        IsCodeMasters = isCodeMasters ?? GetIsCodeMasters();

        Mapper = new SmsMapper(this);
    }

    public static Cartridge FromFile(string fileName)
    {
        const int HeaderLength = 512;

        var file = File.ReadAllBytes(fileName);

        var data = (file.Length % MasterSystem.PageLength == HeaderLength)
            ? file[HeaderLength..] // Has header
            : file;

        return new Cartridge(data);
    }

    private bool GetIsCodeMasters()
    {
        if (Length < 0x8000)
        {
            return false;
        }

        var checksum = (ushort)(this[0x7fe7] << 8);
        checksum |= this[0x7fe6];

        if (checksum == 0x0)
        {
            return false;
        }

        var compute = 0xffff - checksum + 1;

        var answer = (ushort)(this[0x7fe9] << 8);
        answer |= this[0x7fe8];

        return compute == answer;
    }

    public IEnumerator<byte> GetEnumerator()
    {
        return ((IEnumerable<byte>)_data).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
