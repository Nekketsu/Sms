namespace Sms.Tests;

internal sealed class TemporaryDirectory : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("Sms.FrontendTests-").FullName;
    public string RomPath => System.IO.Path.Combine(Path, "game.sms");
    public string SavePath => System.IO.Path.ChangeExtension(RomPath, ".sav");

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
