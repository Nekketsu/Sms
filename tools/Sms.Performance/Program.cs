using System.Text.Json;
using Sms.Performance;

if (args.Length == 0 || args.Contains("--help"))
{
    Console.WriteLine(RunOptions.Help);
    return args.Length == 0 ? 2 : 0;
}

try
{
    var options = RunOptions.Parse(args);
    var report = options.Workload switch
    {
        "indexed" => IndexedWorkload.Run(options),
        "video" => VideoWorkload.Run(options),
        "rom" or "verify" => RomWorkload.Run(options),
        _ => throw new ArgumentException("Unknown workload.")
    };
    Console.WriteLine(JsonSerializer.Serialize(report, JsonFormat.Options));
    return 0;
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
