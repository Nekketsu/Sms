namespace Sms.Cpu;

public class State
{
    public bool Halted { get; set; }
    public bool NMIServicing { get; set; }
    public int InterruptMode { get; set; }
    public int InterruptEnableDelay { get; set; }
    public ushort WZ { get; set; }
    // Zilog NMOS flag-history latch: F after a flag-writing operation, otherwise zero.
    public byte Q { get; set; }
    public bool FlagsModifiedLastInstruction { get; set; }
}
