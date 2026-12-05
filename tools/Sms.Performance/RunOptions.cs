using System.Globalization;

namespace Sms.Performance;

internal sealed record RunOptions(string Workload, long Warmup, long Units, string? Rom, string? Label)
{
    public const string Help = """
        Sms.Performance indexed [--warmup 1000000] [--iterations 10000000] [--label name]
        Sms.Performance video [--warmup 240] [--frames 1200] [--label name]
        Sms.Performance rom --rom game.sms [--warmup 300] [--frames 1200] [--label name]
        Sms.Performance verify --rom game.sms [--frames 1200] [--label name]
        One JSON report is written to stdout; errors go to stderr. All machines use NTSC.
        Verify starts from reset without warmup and includes hashing in its reported elapsedMs.
        """;

    public static RunOptions Parse(string[] args)
    {
        var workload = args[0].ToLowerInvariant();
        var warmup = workload switch
        {
            "indexed" => 1_000_000L,
            "video" => 240,
            "rom" => 300,
            "verify" => 0,
            _ => throw new ArgumentException($"Unknown workload: {args[0]}")
        };
        var units = workload == "indexed" ? 10_000_000L : 1_200;
        string? rom = null;
        string? label = null;
        for (var i = 1; i < args.Length; i++)
        {
            var option = args[i];
            if (++i >= args.Length)
            {
                throw new ArgumentException($"Missing value for {option}.");
            }
            var value = args[i];
            switch (option)
            {
                case "--warmup" when workload != "verify":
                    warmup = ParseCount(value, true);
                    break;
                case "--iterations" when workload == "indexed":
                case "--frames" when workload != "indexed":
                    units = ParseCount(value, false);
                    break;
                case "--rom" when workload is "rom" or "verify":
                    rom = Path.GetFullPath(value);
                    break;
                case "--label":
                    label = value;
                    break;
                default:
                    throw new ArgumentException($"Unsupported option for {workload}: {option}");
            }
        }
        if ((workload is "rom" or "verify") && (rom is null || !File.Exists(rom)))
        {
            throw new ArgumentException("Provide an existing ROM with --rom.");
        }
        if (workload != "indexed" && (units > int.MaxValue || warmup > int.MaxValue - units))
        {
            throw new ArgumentOutOfRangeException(nameof(args), "The combined frame count must fit an Int32.");
        }
        return new RunOptions(workload, warmup, units, rom, label);
    }

    private static long ParseCount(string value, bool allowZero)
    {
        if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            || count < (allowZero ? 0 : 1))
        {
            throw new ArgumentException($"Invalid count: {value}");
        }
        return count;
    }
}
