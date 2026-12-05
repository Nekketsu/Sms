namespace Sms.Tools.Models;

public sealed class InstructionCollectionInfo(Instruction?[] instructions)
{
    public Instruction?[] Instructions { get; } = instructions;
    public int ImplementedCount { get; } = instructions.Count(instruction => instruction is not null);
}
