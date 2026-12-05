using Sms.Tools.Models;
using Sms.Tools.Services;

namespace Sms.Tools.ViewModels;

public sealed class CoverageViewModel
{
    public Dictionary<Type, InstructionCollectionInfo> FullInstructionsByType { get; } = [];
    public int Total { get; }

    public CoverageViewModel(InstructionService instructionService)
    {
        var z80 = new Z80();
        foreach (var type in instructionService.GetInstructionTypes())
        {
            var instructions = new Instruction?[256];
            foreach (var instruction in instructionService.GetInstructions(type, z80))
            {
                if (instructions[instruction.OpCode] is not null)
                {
                    throw new InvalidOperationException($"Duplicate opcode {type.Name}:{instruction.OpCode:X2}.");
                }

                instructions[instruction.OpCode] = instruction;
            }

            var info = new InstructionCollectionInfo(instructions);
            FullInstructionsByType.Add(type, info);
            Total += info.ImplementedCount;
        }
    }
}
