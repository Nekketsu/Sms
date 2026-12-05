using System.Text.Json;
using Sms;
using Sms.Cpu;
using Sms.Cpu.Tests.Cli;
using Sms.Cpu.Tests.Cli.Json;

if (args.Length == 0 || args[0] == "--help")
{
    Console.WriteLine("Sms.Cpu.Tests.Cli <vectors-directory> [file-pattern.json] [--documented-flags]");
    return args.Length == 0 ? 2 : 0;
}
var folder = Path.GetFullPath(args[0]);
if (!Directory.Exists(folder)) { Console.Error.WriteLine($"Vector directory not found: {folder}"); return 2; }
var pattern = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--")) ?? "*.json";
var documentedFlagsOnly = args.Contains("--documented-flags");
var files = Directory.GetFiles(folder, pattern).Order().ToArray();
if (files.Length == 0) { Console.Error.WriteLine("No matching test vectors."); return 2; }
var mapper = new TestMapper(65536);
var z80 = new Z80(mapper);
var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
var totalOkCount = 0;
var totalKoCount = 0;
// The SMS only decodes the low eight address bits. Install these callbacks once;
// each vector supplies a fresh queue of the expected bus transactions.
var ports = new Queue<JsonElement[]>();
for (var port = 0; port < 256; port++)
{
    var address = (byte)port;
    z80.Ports.PortReaders[address] = () =>
    {
        var entry = ports.Dequeue();
        if ((byte)entry[0].GetInt32() != address || entry[2].GetString() != "r")
        {
            throw new InvalidOperationException("Unexpected I/O read.");
        }

        return (byte)entry[1].GetInt32();
    };
    z80.Ports.PortWriters[address] = value =>
    {
        var entry = ports.Dequeue();
        if ((byte)entry[0].GetInt32() != address || entry[1].GetInt32() != value || entry[2].GetString() != "w")
        {
            throw new InvalidOperationException("Unexpected I/O write.");
        }
    };
}
foreach (var file in files)
{
    var failures = 0;
    using var input = File.OpenRead(file);
    var tests = JsonSerializer.Deserialize<Z80Test[]>(input, options)
        ?? throw new InvalidDataException($"No vectors in {file}.");
    foreach (var test in tests)
    {
        try
        {
            SetInitialState(z80, test.Initial);
            ports = new Queue<JsonElement[]>(test.Ports ?? []);
            var cycles = z80.ExecuteNextInstruction();
            var correct = CheckFinalState(z80, test.Final) && cycles == test.Cycles.Length && ports.Count == 0;
            if (correct)
            {
                totalOkCount++;
            }
            else
            {
                totalKoCount++;
                if (failures++ < 3)
                {
                    Console.WriteLine($"FAIL {test.Name}: cycles={cycles}/{test.Cycles.Length}, PC={z80.Registers.PC:X4}/{test.Final.PC:X4}, F={(byte)z80.Registers.F:X2}/{test.Final.F:X2}, WZ={z80.State.WZ:X4}/{test.Final.WZ:X4}, Q={z80.State.Q:X2}/{test.Final.Q:X2}");
                }
            }
        }
        catch (Exception exception)
        {
            totalKoCount++;
            if (failures++ < 3)
            {
                Console.WriteLine($"FAIL {test.Name}: {exception.Message}");
            }
        }
    }
    Console.WriteLine($"{Path.GetFileName(file)}: {tests.Length - failures} passed, {failures} failed");
}
Console.WriteLine($"Total: {totalOkCount} passed, {totalKoCount} failed. Flags: {(documentedFlagsOnly ? "documented only" : "all eight")}. Cycles and low-byte SMS I/O checked.");
return totalKoCount == 0 ? 0 : 1;
void SetInitialState(Z80 z80, Initial initial)
{
    SetInitialCpuState(z80, initial);
    SetInitialRamState(z80, initial);
}

bool CheckFinalState(Z80 z80, Final final)
{
    var ramCheck = CheckFinalRamState(z80, final);
    var cpuCheck = CheckFinalCpuState(z80, final);

    return ramCheck && cpuCheck;
}

void SetInitialCpuState(Z80 z80, Initial initial)
{
    z80.State.Halted = false;
    z80.State.NMIServicing = false;
    z80.State.InterruptEnableDelay = initial.EI;
    z80.State.InterruptMode = initial.IM;
    z80.State.WZ = initial.WZ;
    z80.State.FlagsModifiedLastInstruction = initial.Q != 0;
    z80.State.Q = initial.Q;
    z80.Registers.NMI = false;
    z80.Registers.PC = initial.PC;
    z80.Registers.SP = initial.SP;
    z80.Registers.A = initial.A;
    z80.Registers.B = initial.B;
    z80.Registers.C = initial.C;
    z80.Registers.D = initial.D;
    z80.Registers.E = initial.E;
    z80.Registers.F = (Registers.Flags)initial.F;
    z80.Registers.H = initial.H;
    z80.Registers.L = initial.L;
    z80.Registers.I = initial.I;
    z80.Registers.R = initial.R;

    z80.Registers.IX = initial.IX;
    z80.Registers.IY = initial.IY;

    z80.Registers.AFShadow = initial.AF_;
    z80.Registers.BCShadow = initial.BC_;
    z80.Registers.DEShadow = initial.DE_;
    z80.Registers.HLShadow = initial.HL_;
    z80.Registers.IFF1 = initial.IFF1 == 1;
    z80.Registers.IFF2 = initial.IFF2 == 1;
}

void SetInitialRamState(Z80 z80, Initial initial)
{
    mapper.Reset();

    foreach (var entry in initial.Ram)
    {
        var address = (ushort)entry[0];
        var value = (byte)entry[1];

        z80.Memory[address] = value;
    }
}

bool CheckFinalRamState(Z80 z80, Final final)
{
    foreach (var entry in final.Ram)
    {
        var address = (ushort)entry[0];
        var value = (byte)entry[1];

        if (z80.Memory[address] != value)
        {
            return false;
        }
    }

    return true;
}

bool CheckFinalCpuState(Z80 z80, Final final)
{
    var unusedFlags = documentedFlagsOnly ? Registers.Flags.X1 | Registers.Flags.X2 : (Registers.Flags)0;

    var conditions = new bool[]
    {
        z80.Registers.A == final.A,
        z80.Registers.B == final.B,
        z80.Registers.C == final.C,
        z80.Registers.D == final.D,
        z80.Registers.E == final.E,
        (z80.Registers.F & ~unusedFlags) == (((Registers.Flags)final.F) & ~unusedFlags),
        z80.Registers.H == final.H,
        z80.Registers.L == final.L,
        z80.Registers.I == final.I,
        z80.Registers.R == final.R,

        z80.Registers.AFShadow == final.AF_,
        z80.Registers.BCShadow == final.BC_,
        z80.Registers.DEShadow == final.DE_,
        z80.Registers.HLShadow == final.HL_,

        z80.Registers.IX == final.IX,
        z80.Registers.IY == final.IY,
        z80.Registers.PC == final.PC,
        z80.Registers.SP == final.SP,

        z80.Registers.IFF1 == (final.IFF1 == 1),
        z80.Registers.IFF2 == (final.IFF2 == 1),
        final.IM is null || z80.State.InterruptMode == final.IM,
        final.EI is null || z80.State.InterruptEnableDelay == final.EI,
        final.WZ is null || z80.State.WZ == final.WZ,
        final.Q is null || z80.State.Q == final.Q
    };

    return conditions.All(c => c);
}
