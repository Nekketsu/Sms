using System.Diagnostics;
using System.Text;
using Sms;

// SMS ROMs need the real mapper and advancing VDP, even when console output is used.
var romPath = Path.Combine(AppContext.BaseDirectory, "Roms", "zexall.sms");
long maxInstructions = long.MaxValue;
var timeout = double.PositiveInfinity;
var rendering = true;
string? framePath = null;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--max-instructions": maxInstructions = long.Parse(args[++i]); break;
        case "--timeout": timeout = double.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
        case "--no-render": rendering = false; break;
        case "--frame": framePath = args[++i]; break;
        case "--help":
            Console.WriteLine("Sms.Zexall [rom.sms] [--timeout seconds] [--max-instructions count] [--no-render] [--frame image.ppm]");
            Console.WriteLine("--no-render is a CPU diagnostic mode: skips pixels and sprite flags, keeps VDP clocks and interrupts.");
            return 0;
        default:
            if (args[i].StartsWith("--"))
            {
                throw new ArgumentException($"Unknown argument: {args[i]}");
            }

            romPath = Path.GetFullPath(args[i]);
            break;
    }
}
if (maxInstructions <= 0 || timeout <= 0)
{
    throw new ArgumentOutOfRangeException("Limits must be positive.");
}

var machine = new MasterSystem(Cartridge.FromFile(romPath));
machine.GenerateAudio = false; // This diagnostic executable has no audio output device.
// Keep sprite evaluation during ZEXALL's VDP autodetection.
machine.Vdp.RenderingEnabled = true;
var output = new StringBuilder();
var completed = false;
var failed = false;
var cancelled = false;
var stopwatch = Stopwatch.StartNew();
long instructions = 0;
// SDSC debug output is synchronous, so the transcript and completion signal cannot race the CPU.
machine.Z80.Ports.PortWriters[0xFC] = _ => { };
machine.Z80.Ports.PortWriters[0xFD] = value =>
{
    var character = (char)value;
    if (character == '\r')
    {
        character = '\n';
    }

    Console.Write(character);
    output.Append(character);
    if (output.Length > 2048)
    {
        output.Remove(0, 1024);
    }

    if (character == '\n')
    {
        var text = output.ToString();
        failed |= text.Contains("ERROR", StringComparison.OrdinalIgnoreCase)
               || text.Contains("FAIL", StringComparison.OrdinalIgnoreCase);
    }
    completed = output.ToString().Contains("Tests complete", StringComparison.OrdinalIgnoreCase);
    if (!rendering && output.ToString().Contains("* SRAM"))
    {
        machine.Vdp.RenderingEnabled = false;
    }
};
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancelled = true; };
Console.WriteLine($"ROM: {Path.GetFullPath(romPath)}");
try
{
    while (!completed && !cancelled && instructions < maxInstructions)
    {
        machine.Step();
        instructions++;
        if ((instructions & 0xFFFF) == 0 && stopwatch.Elapsed.TotalSeconds >= timeout)
        {
            break;
        }
    }
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Execution failed at PC={machine.Z80.Registers.PC:X4}: {exception}");
    return 1;
}
if (framePath is not null)
{
    var screen = machine.Vdp.Screen;
    using var stream = File.Create(framePath);
    stream.Write(Encoding.ASCII.GetBytes($"P6\n{screen.Width} {screen.Height}\n255\n"));
    for (var y = 0; y < screen.Height; y++)
    {
        for (var x = 0; x < screen.Width; x++)
        {
            var color = screen[x, y];
            stream.WriteByte(color.Red);
            stream.WriteByte(color.Green);
            stream.WriteByte(color.Blue);
        }
    }
}
Console.WriteLine($"\n{instructions:N0} instructions, {machine.TotalCpuCycles:N0} T-states, {machine.Vdp.FrameNumber:N0} frames, {stopwatch.Elapsed.TotalSeconds:F2}s; PC={machine.Z80.Registers.PC:X4}.");
Console.WriteLine(completed ? failed ? "FAILED" : "COMPLETED" : "INCOMPLETE (cancelled or limit reached)");
return completed ? failed ? 1 : 0 : 2;
