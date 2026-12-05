namespace Sms;

public interface IPortMapping
{
    Dictionary<byte, Func<byte>> PortReaders { get; }
    Dictionary<byte, Action<byte>> PortWriters { get; }
}
