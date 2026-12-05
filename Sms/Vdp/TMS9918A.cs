using Sms.Vdp;

namespace Sms;

/// <summary>
/// SMS II VDP, advanced in dot clocks (three dots per two Z80 T-states).
/// Pixels and interrupt requests are resolved at scanline boundaries.
/// </summary>
public class TMS9918A : IPortMapping
{
    public const int NumResHorizontal = 256;
    public const int NumResVertical = 192;
    public const int NumResVertMed = 224;
    public const int NumResVertHigh = 240;
    public const int DotsPerLine = 342;

    private static readonly Color[] _colors = [.. Enumerable.Range(0, 64)
        .Select(value => new Color((byte)((value & 3) * 85),
            (byte)(((value >> 2) & 3) * 85), (byte)(((value >> 4) & 3) * 85)))];

    private readonly Mode4Renderer _mode4Renderer;
    private readonly Mode2Renderer _legacyRenderer;
    private bool _isSecondControlWrite;
    private byte _readBuffer;
    private ushort _commandWord;
    private double _lineDots;
    private byte _lineInterruptCounter;
    private bool _lineInterruptPending;
    private bool _frameStarted;

    public Dictionary<byte, Func<byte>> PortReaders { get; } = [];
    public Dictionary<byte, Action<byte>> PortWriters { get; } = [];
    public Ram VRam { get; }
    public Ram CRam { get; }
    public Registers Registers { get; set; }
    public Screen Screen { get; private set; }
    public bool IsPal { get; }
    public int LinesPerFrame => IsPal ? 313 : 262;
    public int Scanline { get; private set; }
    public ulong FrameNumber { get; private set; }
    public event Action? FrameCompleted;
    /// <summary>
    /// Disable only for headless CPU diagnostics: timing and IRQs continue,
    /// but pixels and sprite collision/overflow evaluation are skipped.
    /// </summary>
    public bool RenderingEnabled { get; set; } = true;

    public bool IsRequestingInterrupt =>
        (FrameInterruptPending && FrameInterruptEnabled) ||
        (_lineInterruptPending && LineInterruptEnabled);

    // H is latched by a TH transition; V is a free-running, encoded counter.
    public byte HCounter { get; private set; }
    public byte VCounter
    {
        get
        {
            if (!IsPal)
            {
                var jump = Screen.Height == NumResVertical ? 218 : 234;
                return (byte)(Screen.Height == NumResVertHigh || Scanline <= jump
                    ? Scanline : Scanline - 6);
            }

            var palJump = Screen.Height switch
            {
                NumResVertical => 242,
                NumResVertMed => 258,
                _ => 266
            };
            return (byte)(Scanline <= palJump ? Scanline : Scanline - 57);
        }
    }

    public bool ShiftX => Registers[0].HasBit(3);
    public bool LineInterruptEnabled => Registers[0].HasBit(4);
    public bool MaskFirstColumn => Registers[0].HasBit(5);
    public bool LimitHScroll => Registers[0].HasBit(6);
    public bool LimitVScroll => Registers[0].HasBit(7);
    public bool IsZommed => Registers[1].HasBit(0);
    public bool Is8x16 => Registers[1].HasBit(1);
    public bool FrameInterruptEnabled => Registers[1].HasBit(5);
    public bool DisplayVisible => Registers[1].HasBit(6);
    public bool DisplayBlanked => !DisplayVisible;
    public bool IsMode4 => Registers[0].HasBit(2);
    public byte HScroll => Registers[8];
    public byte VScroll => Registers[9];
    public byte LineCounter => Registers[10];
    internal byte LatchedVScroll { get; private set; }
    internal byte LatchedHScroll { get; private set; }
    internal int LegacyMode => ((Registers[0] & 2) | ((Registers[1] >> 4) & 1) |
        ((Registers[1] >> 1) & 4));

    public ushort SpriteAttributeTableBase => (ushort)((Registers[5] & (IsMode4 ? 0x7E : 0x7F)) << 7);
    public bool UseSecondPattern => Registers[6].HasBit(2);
    public ushort SgTable => (ushort)((Registers[6] & 7) << 11);
    public ushort NameBase => !IsMode4
        ? (ushort)((Registers[2] & 15) << 10)
        : Screen.Height == NumResVertical
            ? (ushort)((Registers[2] & 14) << 10)
            : (ushort)(((Registers[2] & 12) << 10) | 0x700);

    private int RequestedHeight => !IsMode4 || !Registers[0].HasBit(1)
        ? NumResVertical
        : (Registers[1] & 0x18) switch
        {
            0x10 => NumResVertMed,
            0x08 => NumResVertHigh,
            _ => NumResVertical
        };
    private byte CodeRegister => (byte)(_commandWord >> 14);
    private ushort AddressRegister => (ushort)(_commandWord & 0x3FFF);

    public TMS9918A(bool isPal = false)
    {
        IsPal = isPal;
        VRam = new Ram(0x4000);
        CRam = new Ram(32);
        Registers = new Registers();
        Screen = new Screen(NumResHorizontal, NumResVertical);
        _mode4Renderer = new Mode4Renderer(this);
        _legacyRenderer = new Mode2Renderer(this);

        for (var port = 0x40; port <= 0x7F; port++)
        {
            PortReaders[(byte)port] = (port & 1) == 0 ? () => VCounter : () => HCounter;
        }

        for (var port = 0x80; port <= 0xBF; port++)
        {
            PortReaders[(byte)port] = (port & 1) == 0 ? () => DataPort : () => ControlPort;
            PortWriters[(byte)port] = (port & 1) == 0
                ? value => DataPort = value : value => ControlPort = value;
        }
        Reset();
    }

    public void Reset()
    {
        for (var register = 0; register < 11; register++)
        {
            Registers[register] = 0;
        }

        Registers.Status = 0;
        Scanline = 0;
        FrameNumber = 0;
        HCounter = 0;
        _lineDots = 0;
        _lineInterruptCounter = 0;
        _lineInterruptPending = false;
        _frameStarted = false;
        _isSecondControlWrite = false;
        _readBuffer = 0;
        _commandWord = 0;
        LatchedHScroll = LatchedVScroll = 0;
        if (Screen.Height != NumResVertical)
        {
            Screen = new Screen(NumResHorizontal, NumResVertical);
        }

        Screen.Clear(_colors[0]);
        Screen.Disabled = true;
    }

    private void IncrementAddress() =>
        _commandWord = (ushort)((_commandWord & 0xC000) | ((AddressRegister + 1) & 0x3FFF));

    public byte DataPort
    {
        get
        {
            _isSecondControlWrite = false;
            var value = _readBuffer;
            _readBuffer = VRam[AddressRegister];
            IncrementAddress();
            return value;
        }
        set
        {
            _isSecondControlWrite = false;
            if (CodeRegister == 3)
            {
                CRam[(ushort)(AddressRegister & 31)] = (byte)(value & 0x3F);
            }
            else
            {
                VRam[AddressRegister] = value;
            }

            _readBuffer = value;
            IncrementAddress();
        }
    }

    public byte ControlPort
    {
        get
        {
            var status = Registers.Status;
            Registers.Status &= 0x1F;
            _lineInterruptPending = false;
            _isSecondControlWrite = false;
            return status;
        }
        set
        {
            if (!_isSecondControlWrite)
            {
                _commandWord = (ushort)((_commandWord & 0xFF00) | value);
                _isSecondControlWrite = true;
                return;
            }

            _commandWord = (ushort)((value << 8) | (_commandWord & 0xFF));
            _isSecondControlWrite = false;
            if (CodeRegister == 0)
            {
                _readBuffer = VRam[AddressRegister];
                IncrementAddress();
            }
            else if (CodeRegister == 2)
            {
                var register = (value & 15);
                if (register < 11)
                {
                    Registers[register] = (byte)_commandWord;
                }
            }
        }
    }

    public void LatchHCounter()
    {
        // At the start of a scanline the encoded counter is F4; its
        // 171 positions run 00..93, E9..FF (one count per two dots).
        var position = (((int)_lineDots / 2) + 159) % 171;
        HCounter = (byte)(position < 148 ? position : position + 85);
    }

    public void Update(float nextCycle)
    {
        if (!float.IsFinite(nextCycle) || nextCycle < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(nextCycle));
        }

        if (nextCycle == 0)
        {
            return;
        }

        if (!_frameStarted)
        {
            BeginFrame();
        }

        _lineDots += nextCycle;
        while (_lineDots >= DotsPerLine)
        {
            _lineDots -= DotsPerLine;
            FinishScanline();
        }
    }

    private void BeginFrame()
    {
        if (Screen.Height != RequestedHeight)
        {
            Screen = new Screen(NumResHorizontal, RequestedHeight);
        }

        LatchedVScroll = VScroll;
        LatchedHScroll = HScroll;
        _lineInterruptCounter = LineCounter;
        _frameStarted = true;
    }

    private void FinishScanline()
    {
        if (Scanline < Screen.Height)
        {
            Render();
        }

        // The counter also ticks on the first non-visible line.
        if (Scanline <= Screen.Height)
        {
            if (_lineInterruptCounter == 0)
            {
                _lineInterruptCounter = LineCounter;
                _lineInterruptPending = true;
            }
            else
            {
                _lineInterruptCounter--;
            }
        }
        else
        {
            _lineInterruptCounter = LineCounter;
        }

        Scanline++;
        if (Scanline == Screen.Height)
        {
            FrameInterruptPending = true;
        }

        if (Scanline == LinesPerFrame)
        {
            Scanline = 0;
            FrameNumber++;
            FrameCompleted?.Invoke();
            BeginFrame();
        }
        LatchedHScroll = HScroll;
    }

    public void Render()
    {
        if (!RenderingEnabled || Scanline >= Screen.Height)
        {
            return;
        }

        Screen.Disabled = DisplayBlanked;
        if (DisplayBlanked)
        {
            Screen.ClearLine(Scanline, IsMode4
                ? GetPaletteColor(16 + (Registers[7] & 15))
                : Mode2Renderer.GetColor(Registers[7] & 15));
            return;
        }
        if (IsMode4)
        {
            _mode4Renderer.Render();
        }
        else
        {
            _legacyRenderer.Render();
        }
    }

    internal byte ReadVram(int address) => VRam[(ushort)(address & 0x3FFF)];
    internal Color GetPaletteColor(int index) => _colors[CRam[(ushort)(index & 31)] & 0x3F];

    public bool SpriteCollision
    {
        get => Registers.Status.HasBit(5);
        set => Registers.Status = Registers.Status.SetBit(5, value);
    }
    public bool SpriteOverFlow
    {
        get => Registers.Status.HasBit(6);
        set => Registers.Status = Registers.Status.SetBit(6, value);
    }
    public bool FrameInterruptPending
    {
        get => Registers.Status.HasBit(7);
        set => Registers.Status = Registers.Status.SetBit(7, value);
    }
}
