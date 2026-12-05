using Sms.Cpu;
using Sms.Memory;

namespace Sms;

public class Z80
{
    public IProgress<TraceData>? Trace { get; set; }

    public Alu Alu { get; }
    public Mapper Memory { get; }
    public Registers Registers { get; }
    public Ports Ports { get; }
    public State State { get; }

    private readonly Instruction?[] _instructions;
    private readonly CbInstruction?[] _cbInstructions;
    private readonly DdInstruction?[] _ddInstructions;
    private readonly EdInstruction?[] _edInstructions;
    private readonly FdInstruction?[] _fdInstructions;
    private readonly DdCbInstruction?[] _ddCbInstructions;
    private readonly FdCbInstruction?[] _fdCbInstructions;

    public Z80() : this(new FlatRamMapper())
    {
    }

    public Z80(Mapper memory)
    {
        ArgumentNullException.ThrowIfNull(memory);
        Memory = memory;
        Registers = new Registers();
        Alu = new Alu(this);
        Ports = new Ports();
        State = new State();

        _instructions = GetInstructions<Instruction>();
        _cbInstructions = GetInstructions<CbInstruction>();
        _ddInstructions = GetInstructions<DdInstruction>();
        _edInstructions = GetInstructions<EdInstruction>();
        _fdInstructions = GetInstructions<FdInstruction>();
        _ddCbInstructions = GetInstructions<DdCbInstruction>();
        _fdCbInstructions = GetInstructions<FdCbInstruction>();
    }

    public uint ExecuteNextInstruction()
    {
        if (State.Halted)
        {
            State.Q = 0;
            State.FlagsModifiedLastInstruction = false;
            IncrementRefreshRegister();
            return 4;
        }

        byte opCode = Memory[Registers.PC];

        var cycles = ExecuteOpCode(opCode);
        if (State.InterruptEnableDelay > 0)
        {
            State.InterruptEnableDelay--;
        }
        return cycles;
    }

    internal void IncrementRefreshRegister()
    {
        Registers.R = (byte)((Registers.R & 0x80) | ((Registers.R + 1) & 0x7f));
    }

    /// <summary>Accepts a pending interrupt between complete instructions.</summary>
    public uint ServiceInterrupts(bool interruptRequested, byte dataBus = 0xff)
    {
        if (Registers.NMI)
        {
            Registers.NMI = false;
            State.NMIServicing = true;
            State.Halted = false;
            State.Q = 0;
            State.FlagsModifiedLastInstruction = false;
            Registers.IFF1 = false;
            IncrementRefreshRegister();
            Alu.PushWordOnStack(Registers.PC);
            Registers.PC = State.WZ = 0x66;
            return 11;
        }

        if (!interruptRequested || !Registers.IFF1 || State.InterruptEnableDelay != 0)
        {
            return 0;
        }

        State.Halted = false;
        State.Q = 0;
        State.FlagsModifiedLastInstruction = false;
        Registers.IFF1 = Registers.IFF2 = false;

        if (State.InterruptMode == 0)
        {
            // IM0 executes the opcode supplied on the data bus. Its fetch does
            // not consume a byte at PC and takes two extra T states.
            Registers.PC--;
            var cycles = ExecuteOpCode(dataBus) + 2;
            if (State.InterruptEnableDelay > 0)
            {
                State.InterruptEnableDelay--;
            }
            return cycles;
        }

        IncrementRefreshRegister();
        Alu.PushWordOnStack(Registers.PC);
        if (State.InterruptMode == 2)
        {
            Registers.PC = State.WZ = Memory.ReadWord((ushort)((Registers.I << 8) | dataBus));
            return 19;
        }

        Registers.PC = State.WZ = 0x38;
        return 13;
    }

    private uint ExecuteOpCode(byte opCode)
    {
        if (_instructions[opCode] is { } instruction)
        {
            return instruction.Execute(opCode);
        }

        throw new NotImplementedException($"{opCode}");
    }

    public uint ExecuteCbOpCodebyte(byte opCode)
    {
        if (_cbInstructions[opCode] is { } instruction)
        {
            return instruction.Execute(opCode);
        }

        throw new NotImplementedException($"{opCode}");
    }

    public uint ExecuteDdOpCodebyte(byte opCode)
    {
        return ExecuteIndexedOpCode(opCode, false);
    }

    public uint ExecuteEdOpCodebyte(byte opCode)
    {
        // The original Z80 has aliases here, not the later Z180 extensions.
        opCode = opCode switch
        {
            0x4c or 0x54 or 0x5c or 0x64 or 0x6c or 0x74 or 0x7c => 0x44,
            0x55 or 0x5d or 0x65 or 0x6d or 0x75 or 0x7d => 0x45,
            0x4e or 0x66 or 0x6e => 0x46,
            0x76 => 0x56,
            0x7e => 0x5e,
            _ => opCode
        };
        if (_edInstructions[opCode] is { } instruction)
        {
            return instruction.Execute(opCode);
        }

        // Unassigned ED opcodes are two-byte NOPs on the Z80.
        Registers.PC++;
        IncrementRefreshRegister();
        return 8;
    }

    public uint ExecuteFdOpCodebyte(byte opCode)
    {
        return ExecuteIndexedOpCode(opCode, true);
    }

    private uint ExecuteIndexedOpCode(byte opCode, bool useIY)
    {
        uint extraCycles = 0;
        // Only the last DD/FD prefix selects the index register. Consume
        // repeated prefixes iteratively, so they cannot exhaust the stack.
        while (opCode == 0xdd || opCode == 0xfd)
        {
            useIY = opCode == 0xfd;
            Registers.PC++;
            IncrementRefreshRegister();
            extraCycles += 4;
            opCode = Memory[Registers.PC];
        }

        if (useIY && _fdInstructions[opCode] is { } fdInstruction)
        {
            return extraCycles + fdInstruction.Execute(opCode);
        }
        if (!useIY && _ddInstructions[opCode] is { } ddInstruction)
        {
            return extraCycles + ddInstruction.Execute(opCode);
        }

        // Opcodes unaffected by DD/FD retain their ordinary behavior.
        return extraCycles + 4 + ExecuteOpCode(opCode);
    }

    public uint ExecuteDdCbOpCodebyte(byte opCode)
    {
        if (_ddCbInstructions[opCode] is { } instruction)
        {
            return instruction.Execute(opCode);
        }

        throw new NotImplementedException($"{opCode}");
    }

    public uint ExecuteFdCbOpCodebyte(byte opCode)
    {
        if (_fdCbInstructions[opCode] is { } instruction)
        {
            return instruction.Execute(opCode);
        }

        throw new NotImplementedException($"{opCode}");
    }

    private TInstruction?[] GetInstructions<TInstruction>() where TInstruction : Instruction
    {
        var instructionType = typeof(TInstruction);
        var table = new TInstruction?[256];
        foreach (var type in instructionType.Assembly.GetTypes())
        {
            if (type.BaseType != instructionType || type.IsAbstract)
            {
                continue;
            }

            if (Activator.CreateInstance(type, this) is not TInstruction instruction)
            {
                throw new InvalidOperationException($"Could not create instruction {type.FullName}.");
            }

            foreach (var opCode in instruction.OpCodes)
            {
                if (table[opCode] is not null)
                {
                    throw new InvalidOperationException($"Duplicate opcode {opCode:X2} in {instructionType.Name}.");
                }
                table[opCode] = instruction;
            }
        }
        return table;
    }
}
