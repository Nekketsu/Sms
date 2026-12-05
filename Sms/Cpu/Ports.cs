namespace Sms.Cpu;

public class Ports : IPortMapping
{
    public Dictionary<byte, Func<byte>> PortReaders { get; } = [];

    public Dictionary<byte, Action<byte>> PortWriters { get; } = [];

    public void MapPorts(IPortMapping portMapping)
    {
        foreach (var portReader in portMapping.PortReaders)
        {
            PortReaders[portReader.Key] = portReader.Value;
        }

        foreach (var portWriter in portMapping.PortWriters)
        {
            PortWriters[portWriter.Key] = portWriter.Value;
        }
    }

    public byte this[byte port]
    {
        get => PortReaders.TryGetValue(port, out var reader) ? reader() : (byte)0xFF;
        set => PortWriters.GetValueOrDefault(port)?.Invoke(value);
    }
}
