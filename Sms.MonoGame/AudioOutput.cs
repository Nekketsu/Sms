using Microsoft.Xna.Framework.Audio;

namespace Sms.MonoGame;

internal sealed class AudioOutput : IDisposable
{
    private DynamicSoundEffectInstance? _output;
    private byte[] _pcm = [];
    public bool IsAvailable => _output is not null;
    public long SubmittedBufferCount { get; private set; }
    public long SubmittedSampleCount { get; private set; }

    public AudioOutput(bool enabled)
    {
        if (!enabled)
        {
            return;
        }

        try
        {
            _output = new DynamicSoundEffectInstance(44100, AudioChannels.Mono);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Audio unavailable; continuing silently: {exception.Message}");
        }
    }

    public void Submit(short[] samples)
    {
        if (_output is null || samples.Length == 0)
        {
            return;
        }

        try
        {
            // Keep latency below five video frames after stalls or slow hosts.
            if (_output.PendingBufferCount >= 4)
            {
                _output.Stop();
            }

            var length = samples.Length * sizeof(short);
            if (_pcm.Length < length)
            {
                _pcm = new byte[length];
            }

            Buffer.BlockCopy(samples, 0, _pcm, 0, length);
            _output.SubmitBuffer(_pcm, 0, length);
            SubmittedBufferCount++;
            SubmittedSampleCount += samples.Length;
            if (_output.State == SoundState.Stopped && _output.PendingBufferCount >= 2)
            {
                _output.Play();
            }
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Audio stopped: {exception.Message}");
            Dispose();
        }
    }

    public void Stop()
    {
        try { _output?.Stop(); }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Audio device unavailable: {exception.Message}");
            Dispose();
        }
    }

    public void Dispose()
    {
        var instance = _output;
        _output = null;
        try { instance?.Dispose(); }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Audio cleanup: {exception.Message}");
        }
    }
}
