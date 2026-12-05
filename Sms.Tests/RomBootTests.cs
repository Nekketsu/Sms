using System.Text;
using Xunit;

namespace Sms.Tests;

public class RomBootTests
{
    [Theory]
    [InlineData("zexdoc.sms")]
    [InlineData("zexall.sms")]
    public void BundledRomBootsInSmsModeAndPassesInitialGroups(string name)
    {
        var machine = new MasterSystem(Cartridge.FromFile(Path.Combine(AppContext.BaseDirectory, "Roms", name)));
        machine.GenerateAudio = false;
        var output = new StringBuilder();
        machine.Z80.Ports.PortWriters[0xFC] = _ => { };
        machine.Z80.Ports.PortWriters[0xFD] = value => output.Append((char)value);
        for (var step = 0; step < 350000; step++)
        {
            machine.Step();
        }

        var text = output.ToString();
        Assert.Contains("SMS Mode 4", text);
        Assert.Contains("ld hl, (nnnn) OK", text);
        Assert.DoesNotContain("ERROR", text);
        Assert.True(machine.Vdp.FrameNumber > 0);
        Assert.Contains(Enumerable.Range(0, machine.Vdp.Screen.Height),
            y => Enumerable.Range(0, machine.Vdp.Screen.Width)
                .Any(x => machine.Vdp.Screen[x, y].Red != 0));
    }
}
