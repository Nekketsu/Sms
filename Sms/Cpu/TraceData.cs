namespace Sms.Cpu;

public class TraceData
{
    public ushort PC { get; set; }
    public byte OpCode { get; set; }
    public string Instruction { get; set; } = string.Empty;
    public string InstructionName { get; set; } = string.Empty;
}
