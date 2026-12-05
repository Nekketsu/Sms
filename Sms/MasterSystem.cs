using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Sms.Audio;
using Sms.Memory;

namespace Sms;

/// <summary>One machine clock shared by the CPU and its peripherals (SMS2, without a BIOS).</summary>
public class MasterSystem
{
    public const ushort PageLength = 0x4000;
    private Cartridge _cartridge;
    private readonly bool _isPal;

    public Z80 Z80 { get; private set; }
    public TMS9918A Vdp { get; private set; }
    public Joypads Joypads { get; private set; }
    public Sn76489 Sound { get; private set; }
    public bool GenerateAudio { get; set; } = true;
    public ulong TotalCpuCycles { get; private set; }
    public byte MemoryControl { get; private set; }
    public double CpuClockHz => _isPal ? 3546893 : 3579545;
    public double FramesPerSecond => CpuClockHz / (228 * Vdp.LinesPerFrame);

    public Cartridge Cartridge
    {
        get => _cartridge;
        set
        {
            _cartridge = value ?? throw new ArgumentNullException(nameof(value));
            Reset();
        }
    }

    public MasterSystem(bool isPal = false)
        : this(new Cartridge(new byte[PageLength]), isPal) { }

    public MasterSystem(Cartridge cartridge, bool isPal = false)
    {
        this._isPal = isPal;
        this._cartridge = cartridge ?? throw new ArgumentNullException(nameof(cartridge));
        Reset();
    }

    [MemberNotNull(nameof(Z80), nameof(Vdp), nameof(Joypads), nameof(Sound))]
    public void Reset()
    {
        var mapper = (SmsMapper)_cartridge.Mapper;
        mapper.Reset();
        Z80 = new Z80(mapper);
        Z80.Registers.SP = 0xDFF0;
        Vdp = new TMS9918A(_isPal);
        Joypads = new Joypads();
        Sound = new Sn76489(CpuClockHz);
        Joypads.THRisingEdge += Vdp.LatchHCounter;
        Z80.Ports.MapPorts(Vdp);
        Z80.Ports.MapPorts(Joypads);
        Z80.Ports.MapPorts(Sound);
        for (var port = 0; port < 0x40; port += 2)
        {
            Z80.Ports.PortWriters[(byte)port] = WriteMemoryControl;
        }

        WriteMemoryControl(0xAB); // Cartridge and work RAM on; BIOS/card/expansion off.
        TotalCpuCycles = 0;
    }

    private void WriteMemoryControl(byte value)
    {
        MemoryControl = value;
        var mapper = (SmsMapper)_cartridge.Mapper;
        mapper.CartridgeEnabled = (value & 0x40) == 0;
        mapper.WorkRamEnabled = (value & 0x10) == 0;
        Joypads.Enabled = (value & 4) == 0;
    }

    public void PressPause() => Z80.Registers.NMI = true;

    public uint Step()
    {
        var cycles = Z80.ServiceInterrupts(Vdp.IsRequestingInterrupt);
        if (cycles == 0)
        {
            cycles = Z80.ExecuteNextInstruction();
        }

        if (cycles == 0)
        {
            throw new InvalidOperationException("A CPU step must advance the clock.");
        }

        TotalCpuCycles += cycles;
        Vdp.Update(cycles * 1.5f);
        if (GenerateAudio)
        {
            Sound.Update(cycles);
        }

        return cycles;
    }

    /// <summary>Run to the next frame boundary, preserving fractional instruction overshoot.</summary>
    public void Update()
    {
        var frame = Vdp.FrameNumber;
        while (Vdp.FrameNumber == frame)
        {
            Step();
        }
    }

    public void MainLoop(CancellationToken cancellationToken = default)
    {
        var clock = Stopwatch.StartNew();
        var nextFrame = clock.Elapsed.TotalSeconds;
        while (!cancellationToken.IsCancellationRequested)
        {
            Update();
            nextFrame += 1 / FramesPerSecond;
            var remaining = nextFrame - clock.Elapsed.TotalSeconds;
            if (remaining > 0)
            {
                cancellationToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(remaining));
            }
            else if (remaining < -0.25)
            {
                nextFrame = clock.Elapsed.TotalSeconds;
            }
        }
    }
}
