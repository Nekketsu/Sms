using Microsoft.Xna.Framework.Input;
using Sms.MonoGame;

try
{
    var options = LaunchOptions.Parse(args);
    if (options.ShowHelp)
    {
        Console.WriteLine(LaunchOptions.Help);
        return 0;
    }
    if ((options.Joystick1 is not null || options.Joystick2 is not null) && !Joystick.IsSupported)
    {
        throw new NotSupportedException("Raw joystick input requires the OpenGL compatibility build. Standard gamepads work with all builds.");
    }
    using var game = new EmulatorGame(options);
    game.Run();
    return game.ExitCode;
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception);
    return 1;
}
