using Xunit;

namespace Sms.Tests;

public class MachineTests
{
    [Fact]
    public void AFrameAdvancesCpuVdpAndSoundTogether()
    {
        var machine = new MasterSystem(new Cartridge([0x76]));
        machine.Update();
        Assert.Equal(1UL, machine.Vdp.FrameNumber);
        Assert.Equal(228UL * 262, machine.TotalCpuCycles);
        Assert.Equal(1, machine.Z80.Registers.PC);
        Assert.True(machine.Z80.State.Halted);
        Assert.InRange(machine.Sound.DrainSamples().Length, 735, 737);
    }

    [Fact]
    public void FrameInterruptResumesAfterHaltAndReturnsToFollowingInstruction()
    {
        var rom = new byte[0x4000];
        // LD SP,DFF0; IM 1; EI; HALT; LD A,42; DI; HALT
        new byte[] { 0x31, 0xF0, 0xDF, 0xED, 0x56, 0xFB, 0x76, 0x3E, 0x42, 0xF3, 0x76 }.CopyTo(rom, 0);
        // IN A,(BF) acknowledges VDP; RETI
        new byte[] { 0xDB, 0xBF, 0xED, 0x4D }.CopyTo(rom, 0x38);
        var machine = new MasterSystem(new Cartridge(rom));
        machine.Vdp.ControlPort = 0x20;
        machine.Vdp.ControlPort = 0x81;
        machine.Update();
        Assert.Equal(0x42, machine.Z80.Registers.A);
        Assert.Equal(11, machine.Z80.Registers.PC);
        Assert.True(machine.Z80.State.Halted);
        Assert.Equal(0xDFF0, machine.Z80.Registers.SP);
    }

    [Fact]
    public void UnmappedPortsAreOpenBusAndControllerAliasesAreActiveLow()
    {
        var machine = new MasterSystem();
        Assert.Equal(0xFF, machine.Z80.Ports[0]);
        Assert.Equal(0xFF, machine.Z80.Ports[0xDC]);
        machine.Joypads.PortA = 0xEE;
        Assert.Equal(0xEE, machine.Z80.Ports[0xC0]);
        Assert.Equal(0xEE, machine.Z80.Ports[0xFE]);
        machine.Z80.Ports[0x3E] = 0xAF;
        Assert.Equal(0xFF, machine.Z80.Ports[0xDC]);
    }

    [Fact]
    public void MemoryControlDisablesOnlyRequestedDevices()
    {
        var machine = new MasterSystem(new Cartridge([0x76]));
        machine.Z80.Memory[0xC000] = 0x42;
        machine.Z80.Ports[0x3E] = 0xBB;
        Assert.Equal(0xFF, machine.Z80.Memory[0xC000]);
        Assert.Equal(0x76, machine.Z80.Memory[0]);
        machine.Z80.Ports[0x3E] = 0xEB;
        Assert.Equal(0x42, machine.Z80.Memory[0xE000]);
        Assert.Equal(0xFF, machine.Z80.Memory[0]);
    }
}
