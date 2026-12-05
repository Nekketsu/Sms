namespace Sms.Audio;

/// <summary>
/// Master System PSG: three square-wave tones and Sega's 16-bit noise generator.
/// Produces mono signed PCM; analogue filtering and host audio playback are separate.
/// Use this instance from the emulation thread, including DrainSamples.
/// Reference: https://www.smspower.org/Development/SN76489 (Maxim).
/// </summary>
public sealed class Sn76489 : IPortMapping
{
    private const ulong FrequencyScale = 1_000_000;
    private static readonly short[] _levels = [.. Enumerable.Range(0, 16).Select(volume => volume == 15 ? (short)0 : (short)Math.Round(8191 * Math.Pow(10, -volume / 10.0)))];

    private readonly ushort[] _tonePeriods = new ushort[3];
    private readonly int[] _toneCounters = new int[3];
    private readonly bool[] _toneOutputs = new bool[3];
    private readonly byte[] _attenuation = new byte[4];
    private readonly short[] _samples;
    private readonly ulong _clockUnits;
    private readonly ulong _sampleIncrement;
    private int _latchedRegister;
    private byte _noiseControl;
    private ushort _noiseShift;
    private int _noiseCounter;
    private bool _noiseClock;
    private int _clocksUntilTick;
    private ulong _samplePhase;
    private int _sampleHead;
    private int _sampleCount;

    public double ClockHz { get; }
    public int SampleRate { get; }
    public int BufferedSampleCount => _sampleCount;
    public int BufferCapacity => _samples.Length;
    public Dictionary<byte, Func<byte>> PortReaders { get; } = [];
    public Dictionary<byte, Action<byte>> PortWriters { get; } = [];

    public Sn76489(double clockHz = 3579545, int sampleRate = 44100)
    {
        if (!double.IsFinite(clockHz) || clockHz < 1 || clockHz > 1_000_000_000)
        {
            throw new ArgumentOutOfRangeException(nameof(clockHz));
        }

        if (sampleRate < 1 || sampleRate > 384000)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate));
        }

        ClockHz = clockHz;
        SampleRate = sampleRate;
        _clockUnits = (ulong)Math.Round(clockHz * FrequencyScale);
        _sampleIncrement = (ulong)sampleRate * FrequencyScale;
        // Keep the most recent two seconds if a debugger or host stops draining.
        _samples = new short[sampleRate * 2];
        for (var port = 0x40; port <= 0x7f; port++)
        {
            PortWriters[(byte)port] = Write;
        }

        Reset();
    }

    public void Reset()
    {
        Array.Clear(_tonePeriods);
        Array.Fill(_toneCounters, 1);
        Array.Fill(_toneOutputs, true);
        Array.Fill(_attenuation, (byte)15);
        _latchedRegister = 0;
        _noiseControl = 0;
        _noiseShift = 0x8000;
        _noiseCounter = 0x10;
        _noiseClock = false;
        _clocksUntilTick = 16;
        _samplePhase = 0;
        _sampleHead = _sampleCount = 0;
    }

    public void Write(byte value)
    {
        var latch = (value & 0x80) != 0;
        if (latch)
        {
            _latchedRegister = (value >> 4) & 7;
        }

        var channel = _latchedRegister >> 1;
        if ((_latchedRegister & 1) != 0)
        {
            // Data-only writes also update the selected volume register.
            _attenuation[channel] = (byte)(value & 0x0f);
        }
        else if (channel == 3)
        {
            _noiseControl = (byte)(value & 7);
            _noiseShift = 0x8000;
        }
        else
        {
            // The period changes on each byte; the running counter is not restarted.
            _tonePeriods[channel] = latch
                ? (ushort)((_tonePeriods[channel] & 0x3f0) | (value & 0x0f))
                : (ushort)((_tonePeriods[channel] & 0x00f) | ((value & 0x3f) << 4));
        }
    }

    public void Update(uint cpuCycles)
    {
        // Integer sample phase makes output independent of how callers split updates.
        while (cpuCycles > 0)
        {
            var untilSample = (_clockUnits - _samplePhase + _sampleIncrement - 1) / _sampleIncrement;
            var step = (uint)Math.Min((ulong)Math.Min(cpuCycles, (uint)_clocksUntilTick), untilSample);
            _clocksUntilTick -= (int)step;
            cpuCycles -= step;
            _samplePhase += _sampleIncrement * step;
            if (_clocksUntilTick == 0)
            {
                Tick();
                _clocksUntilTick = 16;
            }
            while (_samplePhase >= _clockUnits)
            {
                _samplePhase -= _clockUnits;
                PushSample(Mix());
            }
        }
    }

    public short[] DrainSamples()
    {
        if (_sampleCount == 0)
        {
            return [];
        }

        var result = new short[_sampleCount];
        var first = Math.Min(_sampleCount, _samples.Length - _sampleHead);
        Array.Copy(_samples, _sampleHead, result, 0, first);
        Array.Copy(_samples, 0, result, first, _sampleCount - first);
        _sampleHead = _sampleCount = 0;
        return result;
    }

    private void Tick()
    {
        var tone2RisingEdge = false;
        for (var channel = 0; channel < 3; channel++)
        {
            if (--_toneCounters[channel] <= 0)
            {
                _toneCounters[channel] = Math.Max(1, (int)_tonePeriods[channel]);
                _toneOutputs[channel] = !_toneOutputs[channel];
                if (channel == 2 && _toneOutputs[channel])
                {
                    tone2RisingEdge = true;
                }
            }
        }

        if ((_noiseControl & 3) == 3)
        {
            if (tone2RisingEdge)
            {
                ShiftNoise();
            }
        }
        else if (--_noiseCounter <= 0)
        {
            _noiseCounter = 0x10 << (_noiseControl & 3);
            _noiseClock = !_noiseClock;
            if (_noiseClock)
            {
                ShiftNoise();
            }
        }
    }

    private void ShiftNoise()
    {
        var feedback = (_noiseControl & 4) != 0
            ? (_noiseShift ^ (_noiseShift >> 3)) & 1
            : _noiseShift & 1;
        _noiseShift = (ushort)((_noiseShift >> 1) | (feedback << 15));
    }

    private short Mix()
    {
        var mixed = 0;
        for (var channel = 0; channel < 3; channel++)
        {
            // Sega's periods zero/one provide a constant level for PCM playback.
            var positive = _tonePeriods[channel] <= 1 || _toneOutputs[channel];
            mixed += positive ? _levels[_attenuation[channel]] : -_levels[_attenuation[channel]];
        }
        mixed += (_noiseShift & 1) != 0 ? _levels[_attenuation[3]] : -_levels[_attenuation[3]];
        return (short)mixed;
    }

    private void PushSample(short value)
    {
        if (_sampleCount == _samples.Length)
        {
            _samples[_sampleHead] = value;
            _sampleHead = (_sampleHead + 1) % _samples.Length;
        }
        else
        {
            _samples[(_sampleHead + _sampleCount) % _samples.Length] = value;
            _sampleCount++;
        }
    }
}
