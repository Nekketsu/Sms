using Sms.Memory;

namespace Sms.Cpu.Tests.Cli;

public sealed class TestMapper(int size) : Mapper
{
    private readonly byte[] _data = new byte[size];
    private readonly HashSet<ushort> _dirtyAddresses = [];

    public override byte this[ushort address]
    {
        get => _data[address];
        set
        {
            _data[address] = value;
            _dirtyAddresses.Add(address);
        }
    }

    public override int Length => _data.Length;

    public void Reset()
    {
        foreach (var address in _dirtyAddresses)
        {
            _data[address] = 0;
        }
        _dirtyAddresses.Clear();
    }
}
