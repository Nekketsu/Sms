namespace Sms.Performance;

internal sealed record OutputChecksums(string? PixelsSha256, string? AudioSha256, string? MemorySha256,
    string? VramSha256, string? CramSha256, string? SaveRamSha256, string StateSha256)
{
    public string Checksum => Hashing.State(new[]
    {
        PixelsSha256, AudioSha256, MemorySha256, VramSha256, CramSha256, SaveRamSha256, StateSha256
    });

    public static OutputChecksums Capture(Z80? cpu, TMS9918A? vdp, short[]? audio, object state, byte[]? saveRam = null) => new(
        vdp is null ? null : Hashing.Bytes(Hashing.Pixels(vdp.Screen)),
        audio is null ? null : Hashing.Bytes(Hashing.Pcm(audio)),
        cpu is null ? null : Hashing.Memory(cpu.Memory),
        vdp is null ? null : Hashing.Memory(vdp.VRam),
        vdp is null ? null : Hashing.Memory(vdp.CRam),
        saveRam is null ? null : Hashing.Bytes(saveRam), Hashing.State(state));
}
