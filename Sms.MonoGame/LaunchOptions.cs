namespace Sms.MonoGame;

internal sealed record LaunchOptions(
    string? RomPath = null,
    bool IsPal = false,
    bool AudioEnabled = true,
    int? SmokeFrames = null,
    string? ScreenshotPath = null,
    int? Joystick1 = null,
    int? Joystick2 = null,
    bool ShowHelp = false)
{
    public const string Help = """
        Sms.MonoGame [rom.sms] [--rom rom.sms] [--pal] [--no-audio]
          [--joystick index] [--joystick2 index]
          [--smoke-test frames] [--screenshot image.png]

        Drop a .sms file on the window to open or change games.
        P1: WASD, J/K. P2: arrows, numeric keypad 1/2. Gamepads: D-pad/stick, A/B.
        Enter or gamepad Start: console Pause (NMI). R: console Reset button.
        F5: pause emulation. F6: one frame. F9: restart. F11: fullscreen. Esc: exit.
        F1: hide or show the controls bar.
        Raw joysticks require the OpenGL compatibility build. They use axes 0/1
        or hat 0, buttons 0/1, and button 7 for Pause.
        SRAM is stored in a .sav beside the ROM. Smoke tests never write SRAM.
        --smoke-test requires a ROM, runs exactly N frames, captures if requested,
        then exits. --screenshot also captures the last frame on normal exit.
        """;

    public static LaunchOptions Parse(string[] args)
    {
        var options = new LaunchOptions();
        for (var i = 0; i < args.Length; i++)
        {
            string Value()
            {
                if (++i >= args.Length)
                {
                    throw new ArgumentException($"Missing value after {args[i - 1]}.");
                }

                return args[i];
            }

            options = args[i] switch
            {
                "--help" or "-h" => options with { ShowHelp = true },
                "--pal" => options with { IsPal = true },
                "--no-audio" => options with { AudioEnabled = false },
                "--rom" => options with { RomPath = Path.GetFullPath(Value()) },
                "--smoke-test" => options with { SmokeFrames = int.Parse(Value()) },
                "--screenshot" => options with { ScreenshotPath = Path.GetFullPath(Value()) },
                "--joystick" => options with { Joystick1 = int.Parse(Value()) },
                "--joystick2" => options with { Joystick2 = int.Parse(Value()) },
                _ when args[i].StartsWith('-') => throw new ArgumentException($"Unknown option {args[i]}."),
                _ when options.RomPath is null => options with { RomPath = Path.GetFullPath(args[i]) },
                _ => throw new ArgumentException("Only one initial ROM may be specified.")
            };
        }
        if (options.SmokeFrames <= 0 || options.Joystick1 < 0 || options.Joystick2 < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(args), "Frame count must be positive and joystick indices non-negative.");
        }

        if (options.SmokeFrames is not null && options.RomPath is null && !options.ShowHelp)
        {
            throw new ArgumentException("--smoke-test requires a ROM path.");
        }

        return options;
    }
}
