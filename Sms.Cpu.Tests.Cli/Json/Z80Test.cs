namespace Sms.Cpu.Tests.Cli.Json;

public class Z80Test
{
    public string Name { get; set; } = string.Empty;
    public Initial Initial { get; set; } = new();
    public Final Final { get; set; } = new();
    public object[][] Cycles { get; set; } = [];
    public System.Text.Json.JsonElement[][]? Ports { get; set; }
}
