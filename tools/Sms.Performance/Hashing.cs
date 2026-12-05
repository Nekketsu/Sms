using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;

namespace Sms.Performance;

internal static class Hashing
{
    public static string Bytes(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    public static string State<T>(T state) => Bytes(JsonSerializer.SerializeToUtf8Bytes(state, JsonFormat.Options));

    public static byte[] Pixels(Screen screen)
    {
        var bytes = new byte[checked(screen.Width * screen.Height * 3)];
        var offset = 0;
        for (var y = 0; y < screen.Height; y++)
        {
            for (var x = 0; x < screen.Width; x++)
            {
                var color = screen[x, y];
                bytes[offset++] = color.Red;
                bytes[offset++] = color.Green;
                bytes[offset++] = color.Blue;
            }
        }
        return bytes;
    }

    public static byte[] Pcm(ReadOnlySpan<short> samples)
    {
        var bytes = new byte[checked(samples.Length * 2)];
        for (var i = 0; i < samples.Length; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2, 2), samples[i]);
        }
        return bytes;
    }

    public static string Memory(IMemory<ushort> memory)
    {
        var bytes = new byte[memory.Length];
        for (var address = 0; address < bytes.Length; address++)
        {
            bytes[address] = memory[(ushort)address];
        }
        return Bytes(bytes);
    }

    public static void AppendFrame(IncrementalHash hash, int frame, int width, int height, ReadOnlySpan<byte> bytes)
    {
        Span<byte> header = stackalloc byte[16];
        BinaryPrimitives.WriteInt32LittleEndian(header, frame);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], width);
        BinaryPrimitives.WriteInt32LittleEndian(header[8..], height);
        BinaryPrimitives.WriteInt32LittleEndian(header[12..], bytes.Length);
        hash.AppendData(header);
        hash.AppendData(bytes);
    }
}
