namespace Sms.Performance;

internal static class IndexedWorkload
{
    public static RunReport Run(RunOptions options)
    {
        var memory = new WorkloadMemory();
        ushort address = 0;
        foreach (var prefix in new byte[] { 0xDD, 0xFD })
        {
            foreach (var register in new[] { 0, 1, 2, 3, 4, 5, 7 })
            {
                memory[address++] = prefix;
                memory[address++] = (byte)(0x04 | (register << 3)); // INC r
                memory[address++] = prefix;
                memory[address++] = (byte)(0x05 | (register << 3)); // DEC r
                memory[address++] = prefix;
                memory[address++] = (byte)(0x06 | (register << 3)); // LD r,n
                memory[address++] = (byte)(prefix ^ (register * 29));
            }
        }
        memory[address++] = 0xC3; // JP 0000: 42 indexed instructions and one jump per loop.
        memory[address++] = 0;
        memory[address] = 0;
        var cpu = new Z80(memory);
        cpu.Registers.SP = 0xFFFE;
        for (long i = 0; i < options.Warmup; i++)
        {
            cpu.ExecuteNextInstruction();
        }
        ulong cycles = 0;
        var measurement = Measurement.Run(() =>
        {
            for (long i = 0; i < options.Units; i++)
            {
                cycles += cpu.ExecuteNextInstruction();
            }
        });
        var state = CpuSnapshot.Capture(cpu);
        return new RunReport
        {
            Workload = options.Workload, Label = options.Label, Unit = "instructions",
            WarmupUnits = options.Warmup, Units = options.Units,
            ElapsedMs = measurement.ElapsedMs, AllocatedBytes = measurement.AllocatedBytes,
            GarbageCollections = [measurement.Gen0Collections, measurement.Gen1Collections, measurement.Gen2Collections],
            TimingScope = "ExecuteNextInstruction loop and cycle accumulation; excludes setup, warmup and final hashing.",
            CpuCycles = cycles, CpuState = state,
            Checksums = OutputChecksums.Capture(cpu, null, null, new { Cpu = state, Cycles = cycles })
        };
    }
}
