namespace Sms.Cpu;

public abstract class Instruction(Z80 z80)
{
    protected Z80 Z80 { get; } = z80;

    public abstract uint Cycles { get; }
    public abstract byte[] OpCodes { get; }

    public uint Execute(byte opCode)
    {
        Z80.Trace?.Report(new TraceData
        {
            PC = Z80.Registers.PC,
            OpCode = opCode,
            Instruction = ToString(opCode),
            InstructionName = GetType().Name
        });

        // The last byte of DD/FD CB instructions is not an M1 fetch.
        if (this is not DdCbInstruction && this is not FdCbInstruction)
        {
            Z80.IncrementRefreshRegister();
        }
        Z80.Registers.PC++; // In SMS it actually executes after "ExecuteOpCode",
                            // but doing it here we prevent having to control jmp instructions

        var isPrefix = this is Instructions.CB_Instruction or Instructions.ED_Instruction
            or Instructions.DD_Instruction or Instructions.FD_Instruction
            or Instructions.DD_CB_Instruction or Instructions.FD_CB_Instruction;
        if (isPrefix)
        {
            // A prefix clears the flag-history latch. In particular DD/FD
            // before SCF/CCF makes them behave as after a non-flag-writing op.
            Z80.State.Q = 0;
            Z80.State.FlagsModifiedLastInstruction = false;
        }

        InnerExecute(opCode);

        if (!isPrefix)
        {
            // Whether flags were written matters even if their value stayed
            // unchanged. POP AF and EX AF,AF' do not write the ALU flag latch.
            Z80.State.FlagsModifiedLastInstruction = WritesFlags(opCode);
            Z80.State.Q = Z80.State.FlagsModifiedLastInstruction ? (byte)Z80.Registers.F : (byte)0;
        }

        return Cycles;
    }

    private bool WritesFlags(byte opCode)
    {
        if (this is CbInstruction or DdCbInstruction or FdCbInstruction)
        {
            return opCode < 0x80; // Rotates, shifts and BIT, but not RES/SET.
        }

        if (this is EdInstruction)
        {
            return (opCode & 0xc7) == 0x40 // IN r,(C), including IN (C).
                || (opCode & 0xcf) == 0x42 // SBC HL,rr.
                || (opCode & 0xcf) == 0x4a // ADC HL,rr.
                || (opCode & 0xe4) == 0xa0 // Block transfer, compare and I/O.
                || opCode is 0x44 or 0x57 or 0x5f or 0x67 or 0x6f;
        }

        return (opCode & 0xc0) == 0x80 // Eight-bit arithmetic and logic.
            || (opCode & 0xc7) == 0xc6 // Immediate arithmetic and logic.
            || (opCode & 0xc7) is 0x04 or 0x05 // INC/DEC r or memory.
            || (opCode & 0xcf) == 0x09 // ADD HL/IX/IY,rr.
            || opCode is 0x07 or 0x0f or 0x17 or 0x1f or 0x27 or 0x2f or 0x37 or 0x3f;
    }

    protected abstract void InnerExecute(byte opCode);

    public virtual string ToString(byte opCode)
    {
        return GetType().Name;
    }
}
