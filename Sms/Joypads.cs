namespace Sms;

public class Joypads : IPortMapping
{
    // Controller switches are active low.
    public byte PortA { get; set; } = 0xFF;
    public byte PortB { get; set; } = 0xFF;
    public byte IoControl { get; private set; } = 0xFF;
    public bool Enabled { get; set; } = true;
    public event Action? THRisingEdge;

    public Dictionary<byte, Func<byte>> PortReaders { get; } = [];
    public Dictionary<byte, Action<byte>> PortWriters { get; } = [];

    public Joypads()
    {
        for (var port = 0xC0; port <= 0xFF; port++)
        {
            PortReaders[(byte)port] = (port & 1) == 0 ? ReadA : ReadB;
        }

        for (var port = 1; port < 0x40; port += 2)
        {
            PortWriters[(byte)port] = WriteControl;
        }
    }

    private byte ReadA()
    {
        if (!Enabled)
        {
            return 0xFF;
        }

        var result = PortA;
        if ((IoControl & 1) == 0)
        {
            result = result.SetBit(5, (IoControl & 0x10) != 0);
        }

        return result;
    }

    private byte ReadB()
    {
        if (!Enabled)
        {
            return 0xFF;
        }

        var result = PortB;
        if ((IoControl & 4) == 0)
        {
            result = result.SetBit(3, (IoControl & 0x40) != 0);
        }

        if ((IoControl & 2) == 0)
        {
            result = result.SetBit(6, (IoControl & 0x20) != 0);
        }

        if ((IoControl & 8) == 0)
        {
            result = result.SetBit(7, (IoControl & 0x80) != 0);
        }

        return result;
    }

    public void WriteControl(byte value)
    {
        var before = ReadB();
        IoControl = value;
        if (((~before & ReadB()) & 0xC0) != 0)
        {
            THRisingEdge?.Invoke();
        }
    }
}
