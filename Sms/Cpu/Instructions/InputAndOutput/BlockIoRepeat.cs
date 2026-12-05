namespace Sms.Cpu.Instructions.InputAndOutput;

internal static class BlockIoRepeat
{
    // The extra five T states of INxR/OTxR change flags before the next
    // iteration, so an interrupt observes a different state than after INx/OUTx.
    internal static void ApplyFlags(Z80 z80)
    {
        var flags = z80.Registers.F.WithUndocumentedFlags((byte)(z80.Registers.PC >> 8));
        var parityOperand = z80.Registers.B & 7;

        if (flags.HasFlag(Registers.Flags.C))
        {
            // N already contains bit 7 of the transferred byte. This avoids a
            // second port/memory read, which could have hardware side effects.
            if (flags.HasFlag(Registers.Flags.N))
            {
                parityOperand = (z80.Registers.B - 1) & 7;
                flags = flags.SetFlags(Registers.Flags.H, (z80.Registers.B & 15) == 0);
            }
            else
            {
                parityOperand = (z80.Registers.B + 1) & 7;
                flags = flags.SetFlags(Registers.Flags.H, (z80.Registers.B & 15) == 15);
            }
        }

        var parity = flags.HasFlag(Registers.Flags.PV) ^ ((byte)parityOperand).HasEvenParity ^ true;
        z80.Registers.F = flags.SetFlags(Registers.Flags.PV, parity);
    }
}
