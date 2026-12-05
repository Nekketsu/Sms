using Sms.Audio;
using Sms.Cpu;
using Xunit;

namespace Sms.Tests;

public class PsgTests
{
    [Fact]
    public void ResetStartsMutedAndProducesTheRequestedNumberOfSamples()
    {
        var psg = new Sn76489();
        psg.Update(3579545);
        var samples = psg.DrainSamples();
        Assert.Equal(44100, samples.Length);
        Assert.All(samples, sample => Assert.Equal((short)0, sample));
        Assert.Empty(psg.DrainSamples());
    }

    [Fact]
    public void LatchAndDataWritesFormTheTenBitPeriodAndPreserveItsOtherBits()
    {
        var psg = new Sn76489(32000, 32000);
        psg.Write(0x85); // low nibble = 5
        psg.Write(0x12); // high six bits = 0x12: period 0x125
        psg.Write(0x87); // low nibble alone changes the period to 0x127
        psg.Write(0x90); // tone 0 at full volume
        psg.Update(30000);
        var edges = Edges(psg.DrainSamples());
        Assert.True(edges.Length >= 5);
        Assert.All(edges.Zip(edges.Skip(1), (a, b) => b - a), interval => Assert.Equal(16 * 0x127, interval));
    }

    [Fact]
    public void LatchByteChangesTheToneWithoutWaitingForAnotherDataByte()
    {
        var psg = new Sn76489(32000, 32000);
        psg.Write(0x84);
        psg.Write(0x90);
        psg.Update(640);
        var edges = Edges(psg.DrainSamples());
        Assert.True(edges.Length >= 8);
        Assert.All(edges.Zip(edges.Skip(1), (a, b) => b - a), interval => Assert.Equal(64, interval));
    }

    [Fact]
    public void DataOnlyVolumeWritesSupportMuteAndTwoDecibelAttenuation()
    {
        var psg = new Sn76489(32000, 1000);
        psg.Write(0x9f);
        psg.Update(320);
        Assert.All(psg.DrainSamples(), sample => Assert.Equal((short)0, sample));

        psg.Write(0x00); // latched volume register, full volume
        psg.Update(320);
        var full = psg.DrainSamples();
        Assert.All(full, sample => Assert.Equal((short)8191, sample));

        psg.Write(0x0a); // ten 2 dB steps: amplitude is one tenth
        psg.Update(320);
        Assert.All(psg.DrainSamples(), sample => Assert.InRange((double)sample / full[0], 0.099, 0.101));

        psg.Write(0x0f);
        psg.Update(320);
        Assert.All(psg.DrainSamples(), sample => Assert.Equal((short)0, sample));
    }

    [Fact]
    public void AllPsgPortAliasesAcceptWrites()
    {
        var psg = new Sn76489(32000, 1000);
        var ports = new Ports();
        ports.MapPorts(psg);
        Assert.Equal(64, psg.PortWriters.Count);
        Assert.Empty(psg.PortReaders);
        foreach (var port in Enumerable.Range(0x40, 0x40))
        {
            ports[(byte)port] = 0x90;
            psg.Update(32);
            Assert.Equal((short)8191, Assert.Single(psg.DrainSamples()));
            psg.Write(0x9f);
        }
    }

    [Fact]
    public void SplittingCpuUpdatesDoesNotChangePcmOrGeneratorPhase()
    {
        var whole = Configure();
        var split = Configure();
        whole.Update(100000);
        uint remaining = 100000;
        var chunks = new uint[] { 1, 7, 13, 97, 4, 228 };
        var next = 0;
        while (remaining > 0)
        {
            var count = Math.Min(remaining, chunks[next++ % chunks.Length]);
            split.Update(count);
            remaining -= count;
        }
        Assert.Equal(whole.DrainSamples(), split.DrainSamples());
        whole.Update(1000);
        split.Update(1000);
        Assert.Equal(whole.DrainSamples(), split.DrainSamples());
    }

    [Fact]
    public void UndrainedBufferKeepsAtMostTwoSecondsOfRecentAudio()
    {
        var psg = new Sn76489(32000, 1000);
        psg.Update(32000 * 5);
        Assert.Equal(2000, psg.BufferCapacity);
        Assert.Equal(psg.BufferCapacity, psg.BufferedSampleCount);
        Assert.Equal(2000, psg.DrainSamples().Length);
        Assert.Equal(0, psg.BufferedSampleCount);
        Assert.Empty(psg.DrainSamples());
    }

    [Fact]
    public void PeriodicNoiseHasOnePositiveShiftInEverySixteenShifts()
    {
        var psg = new Sn76489(32000, 1000);
        psg.Write(0xe0);
        psg.Write(0xf0);
        psg.Update(8192 * 4);
        var samples = psg.DrainSamples();
        Assert.Equal(1024, samples.Length);
        for (var period = 0; period < 4; period++)
        {
            Assert.Equal(16, samples.Skip(period * 256).Take(256).Count(sample => sample > 0));
        }
    }

    [Fact]
    public void SegaWhiteNoiseUsesSixteenBitsAndFeedbackFromBitsZeroAndThree()
    {
        var psg = new Sn76489(32000, 1000);
        psg.Write(0xe4);
        psg.Write(0xf0);
        var highShifts = new List<int>();
        for (var shift = 1; shift <= 32; shift++)
        {
            psg.Update(512); // one rising edge of the fixed-rate noise clock
            if (psg.DrainSamples()[^1] > 0)
            {
                highShifts.Add(shift);
            }
        }
        Assert.Equal(new[] { 15, 28, 31 }, highShifts);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(32)]
    public void NoiseRateThreeFollowsToneChannelTwo(int tonePeriod)
    {
        var psg = new Sn76489(32000, 32000);
        psg.Write((byte)(0xc0 | (tonePeriod & 15)));
        psg.Write((byte)(tonePeriod >> 4));
        psg.Write(0xe3);
        psg.Write(0xf0);
        psg.Update(60000);
        var samples = psg.DrainSamples();
        var rising = Enumerable.Range(1, samples.Length - 1)
            .Where(index => samples[index] > 0 && samples[index - 1] < 0).ToArray();
        Assert.True(rising.Length >= 3);
        Assert.All(rising.Zip(rising.Skip(1), (a, b) => b - a), interval => Assert.Equal(16 * 2 * tonePeriod * 16, interval));
    }

    [Fact]
    public void DataOnlyNoiseWriteChangesTheSelectedNoiseRegister()
    {
        var latch = new Sn76489(32000, 1000);
        var data = new Sn76489(32000, 1000);
        latch.Write(0xe4);
        data.Write(0xe5);
        data.Write(0x04);
        latch.Write(0xf0);
        data.Write(0xf0);
        latch.Update(20000);
        data.Update(20000);
        Assert.Equal(latch.DrainSamples(), data.DrainSamples());
    }

    [Fact]
    public void ResetClearsAudioBufferAndRestoresDeterministicGeneratorState()
    {
        var psg = Configure();
        psg.Update(5000);
        psg.Reset();
        Assert.Empty(psg.DrainSamples());
        psg.Update(1000);
        Assert.All(psg.DrainSamples(), sample => Assert.Equal((short)0, sample));
        var fresh = new Sn76489();
        psg.Reset();
        Program(psg);
        Program(fresh);
        psg.Update(10000);
        fresh.Update(10000);
        Assert.Equal(fresh.DrainSamples(), psg.DrainSamples());
    }

    private static Sn76489 Configure()
    {
        var psg = new Sn76489();
        Program(psg);
        return psg;
    }

    private static void Program(Sn76489 psg)
    {
        foreach (var value in new byte[] { 0x8e, 0x0f, 0x92, 0xa1, 0x10, 0xb6, 0xc3, 0x07, 0xd8, 0xe4, 0xf3 })
        {
            psg.Write(value);
        }
    }

    private static int[] Edges(short[] samples) => [.. Enumerable.Range(1, samples.Length - 1).Where(index => (samples[index] > 0) != (samples[index - 1] > 0))];
}
