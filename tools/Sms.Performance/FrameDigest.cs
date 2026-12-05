namespace Sms.Performance;

internal sealed record FrameDigest(int Frame, ulong CpuCycles, int Width, int Height,
    int AudioSamples, string PixelsSha256, string AudioSha256);
