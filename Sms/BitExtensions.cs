using System.Numerics;
using static Sms.Cpu.Registers;

namespace Sms;

public static class BitExtensions
{
    extension(byte value)
    {
        public bool HasBit(int bitPosition) => (value & (1 << bitPosition)) != 0;

        public byte SetBit(int bitPosition, bool on = true) =>
            on ? (byte)(value | (1 << bitPosition)) : (byte)(value & ~(1 << bitPosition));

        public byte ResetBit(int bitPosition) => (byte)(value & ~(1 << bitPosition));

        public bool HasEvenParity => (BitOperations.PopCount((uint)value) & 1) == 0;
    }

    extension(ushort value)
    {
        public bool HasBit(int bitPosition) => (value & (1 << bitPosition)) != 0;

        public ushort SetBit(int bitPosition, bool on = true) =>
            on ? (ushort)(value | (1 << bitPosition)) : (ushort)(value & ~(1 << bitPosition));

        public ushort ResetBit(int bitPosition) => (ushort)(value & ~(1 << bitPosition));

        public bool HasEvenParity => (BitOperations.PopCount((uint)value) & 1) == 0;
    }

    extension(Flags flags)
    {
        public Flags WithUndocumentedFlags(byte value) =>
            (Flags)(((byte)flags & ~0x28) | (value & 0x28));
    }

    extension(Flags value)
    {
        public Flags SetFlags(Flags flags, bool on) =>
            on ? value | flags : value & ~flags;
    }
}
