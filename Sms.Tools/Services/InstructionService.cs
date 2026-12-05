using Sms.Tools.Models;

namespace Sms.Tools.Services;

public sealed class InstructionService
{
    public Instruction[] GetInstructions<TInstruction>() where TInstruction : Cpu.Instruction =>
        GetInstructions(typeof(TInstruction), new Z80());

    public Instruction[] GetInstructions(Type instructionType, Z80 z80) =>
        [.. instructionType.Assembly.GetTypes()
            .Where(type => type.BaseType == instructionType && !type.IsAbstract)
            .Select(type => Activator.CreateInstance(type, z80) as Cpu.Instruction
                ?? throw new InvalidOperationException($"Cannot create instruction {type.FullName}."))
            .SelectMany(instruction => instruction.OpCodes.Select(opCode =>
                new Instruction(instruction.GetType().Name, opCode)))
            .OrderBy(instruction => instruction.OpCode)];

    public Type[] GetInstructionTypes() => [.. typeof(Cpu.Instruction).Assembly.GetTypes()
        .Where(type => typeof(Cpu.Instruction).IsAssignableFrom(type) && type.IsAbstract)
        .OrderBy(type => type.Name)];
}
