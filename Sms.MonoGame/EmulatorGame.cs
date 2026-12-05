using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using global::MonoGame.Framework.Utilities;
using XnaColor = Microsoft.Xna.Framework.Color;

namespace Sms.MonoGame;

internal sealed class EmulatorGame : Game
{
    private readonly LaunchOptions _options;
    private readonly GraphicsDeviceManager _graphics;
    private readonly ControllerInput _input;
    private SpriteBatch? _batch;
    private BitmapFont? _font;
    private Texture2D? _pixel;
    private Texture2D? _frameTexture;
    private RenderTarget2D? _launcherCapture;
    private AudioOutput? _audio;
    private MasterSystem? _machine;
    private XnaColor[] _framePixels = [];
    private KeyboardState _previousKeys;
    private string? _pendingRom;
    private string? _romPath;
    private string? _error;
    private double _frameAccumulator;
    private long _framesRun;
    private long _draws;
    private long _frameUploads;
    private bool _frameDirty;
    private bool _paused;
    private bool _menuVisible = true;
    private bool _captureSaved;
    private bool _wasActive;
    private int _windowedWidth = 1024;
    private int _windowedHeight = 820;

    public int ExitCode { get; private set; }

    public EmulatorGame(LaunchOptions options)
    {
        _options = options;
        _input = new ControllerInput(_options.Joystick1, _options.Joystick2);
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = _windowedWidth,
            PreferredBackBufferHeight = _windowedHeight,
            SynchronizeWithVerticalRetrace = true,
            HardwareModeSwitch = false
        };
        IsFixedTimeStep = false;
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "Master System - MonoGame";
        Window.FileDrop += (_, eventArgs) =>
        {
            var file = eventArgs.Files.FirstOrDefault(path =>
                string.Equals(Path.GetExtension(path), ".sms", StringComparison.OrdinalIgnoreCase));
            if (file is null)
            {
                ReportError("Drop a .sms ROM file on the window.");
            }
            else
            {
                _pendingRom = file;
            }
        };
        Deactivated += (_, _) =>
        {
            _input.Release(_machine);
            StopAudio();
            _frameAccumulator = 0;
        };
        Exiting += (_, _) => OnGameExiting();
        _pendingRom = _options.RomPath;
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _font = new BitmapFont(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData([XnaColor.White]);
        _audio = new AudioOutput(_options.AudioEnabled);
        Console.WriteLine(LaunchOptions.Help);
        Console.WriteLine($"Video: {PlatformInfo.MonoGamePlatform} / {PlatformInfo.GraphicsBackend} / {GraphicsDevice.Adapter.Description}");
        Console.WriteLine($"Audio: {(_audio.IsAvailable ? "mono PCM16, 44100 Hz" : "disabled/unavailable")}");
        Console.WriteLine($"Input: GamePad P1={GamePad.GetCapabilities(PlayerIndex.One).IsConnected}, " +
            $"P2={GamePad.GetCapabilities(PlayerIndex.Two).IsConnected}; " +
            $"raw joystick API={Joystick.IsSupported}, last index={Joystick.LastConnectedIndex}");
    }

    protected override void Update(GameTime gameTime)
    {
        if (_pendingRom is { } path)
        {
            _pendingRom = null;
            LoadRom(path);
        }
        var keys = Keyboard.GetState();
        var focused = IsActive || _options.SmokeFrames is not null;
        if (focused && !_wasActive)
        {
            _previousKeys = keys;
            _input.SynchronizePause(keys);
            _frameAccumulator = 0;
        }
        _wasActive = focused;

        if (focused)
        {
            if (Pressed(keys, Keys.Escape))
            {
                if (SaveCurrentGame())
                {
                    Exit();
                }

                return;
            }
            if (Pressed(keys, Keys.F11))
            {
                ToggleFullscreen();
            }
            if (_machine is not null && Pressed(keys, Keys.F1))
            {
                ToggleMenu();
            }

            if (Pressed(keys, Keys.F5))
            {
                _paused = !_paused;
                _error = null;
                _frameAccumulator = 0;
                StopAudio();
            }
            if (Pressed(keys, Keys.F9) && _machine is not null)
            {
                StopAudio();
                _machine.Reset();
                _frameAccumulator = 0;
                _error = null;
                _frameDirty = true;
            }
        }

        if (_machine is not null && focused)
        {
            _input.Apply(_machine, keys);
            if (Pressed(keys, Keys.F6))
            {
                _paused = true;
                StopAudio();
                RunFrame(playAudio: false);
            }
            else if (!_paused)
            {
                if (_options.SmokeFrames is { } count)
                {
                    if (_framesRun < count)
                    {
                        RunFrame(playAudio: _options.AudioEnabled);
                    }
                }
                else
                {
                    _frameAccumulator += Math.Min(gameTime.ElapsedGameTime.TotalSeconds, 0.1);
                    var frameDuration = 1 / _machine.FramesPerSecond;
                    var catchUp = 0;
                    while (_frameAccumulator >= frameDuration && catchUp++ < 5 && !_paused)
                    {
                        RunFrame(playAudio: true);
                        _frameAccumulator -= frameDuration;
                    }
                    if (_frameAccumulator >= frameDuration * 5)
                    {
                        _frameAccumulator = 0;
                    }
                }
            }
        }
        else
        {
            _input.Release(_machine);
            _frameAccumulator = 0;
        }
        _previousKeys = keys;
        UpdateTitle();
        base.Update(gameTime);
    }

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && _previousKeys.IsKeyUp(key);

    private void LoadRom(string path)
    {
        StopAudio();
        if (!SaveCurrentGame())
        {
            return;
        }

        try
        {
            path = Path.GetFullPath(path);
            var cartridge = Cartridge.FromFile(path);
            if (_options.SmokeFrames is null)
            {
                SaveRamStore.Load(cartridge, path);
            }

            _machine = new MasterSystem(cartridge, _options.IsPal);
            _romPath = path;
            _framesRun = 0;
            _paused = false;
            _error = null;
            _captureSaved = false;
            _frameAccumulator = 0;
            _frameDirty = true;
            Console.WriteLine($"Loaded: {path}; {(_options.IsPal ? "PAL" : "NTSC")}; " +
                $"mapper={(cartridge.IsCodeMasters ? "Codemasters" : "Sega")}");
        }
        catch (Exception exception)
        {
            ReportError($"Cannot open ROM: {exception.Message}");
            if (_options.SmokeFrames is not null)
            {
                ExitCode = 1;
                Exit();
            }
        }
    }

    private void RunFrame(bool playAudio)
    {
        if (_machine is null)
        {
            return;
        }

        try
        {
            _machine.Update();
            _framesRun++;
            var samples = _machine.Sound.DrainSamples();
            if (playAudio)
            {
                _audio?.Submit(samples);
            }

            _frameDirty = true;
        }
        catch (Exception exception)
        {
            ReportError($"CPU {_machine.Z80.Registers.PC:X4}: {exception.Message}");
            if (_options.SmokeFrames is not null)
            {
                ExitCode = 1;
                Exit();
            }
        }
    }

    private void UploadFrame()
    {
        if (_machine is null)
        {
            return;
        }

        var screen = _machine.Vdp.Screen;
        if (_frameTexture is null || _frameTexture.Width != screen.Width || _frameTexture.Height != screen.Height)
        {
            _frameTexture?.Dispose();
            _frameTexture = new Texture2D(GraphicsDevice, screen.Width, screen.Height, false, SurfaceFormat.Color);
            _framePixels = new XnaColor[screen.Width * screen.Height];
        }
        for (var y = 0; y < screen.Height; y++)
        {
            for (var x = 0; x < screen.Width; x++)
            {
                var color = screen[x, y];
                _framePixels[y * screen.Width + x] = new XnaColor(color.Red, color.Green, color.Blue);
            }
        }

        _frameTexture.SetData(_framePixels);
        _frameUploads++;
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_batch is null || _font is null || _pixel is null)
        {
            return;
        }

        if (_frameDirty)
        {
            UploadFrame();
            _frameDirty = false;
        }

        var captureLauncher = _frameTexture is null && _options.ScreenshotPath is not null;
        if (captureLauncher)
        {
            var size = GraphicsDevice.Viewport;
            if (_launcherCapture is null || _launcherCapture.Width != size.Width || _launcherCapture.Height != size.Height)
            {
                _launcherCapture?.Dispose();
                _launcherCapture = new RenderTarget2D(GraphicsDevice, size.Width, size.Height,
                    false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            }
            GraphicsDevice.SetRenderTarget(_launcherCapture);
        }

        GraphicsDevice.Clear(new XnaColor(15, 20, 30));
        _batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
        var viewport = GraphicsDevice.Viewport;
        if (_frameTexture is not null)
        {
            var availableHeight = Math.Max(1, viewport.Height - (_menuVisible ? 52 : 0));
            var scale = Math.Min((double)viewport.Width / _frameTexture.Width,
                (double)availableHeight / _frameTexture.Height);
            if (scale >= 1)
            {
                scale = Math.Floor(scale);
            }

            var width = Math.Max(1, (int)(_frameTexture.Width * scale));
            var height = Math.Max(1, (int)(_frameTexture.Height * scale));
            var destination = new Rectangle((viewport.Width - width) / 2, (availableHeight - height) / 2, width, height);
            _batch.Draw(_frameTexture, destination, XnaColor.White);
            if (_menuVisible)
            {
                DrawStatus(viewport.Width, viewport.Height);
            }
        }
        else
        {
            _font.Draw(_batch, "MASTER SYSTEM", new Vector2(32, 40), new XnaColor(80, 200, 255), 4);
            _font.Draw(_batch, "DROP A .SMS ROM HERE\n\n" +
                "OR PASS ITS PATH ON THE COMMAND LINE.\n\n" +
                "P1: WASD + J/K   P2: ARROWS + NUMPAD 1/2\n" +
                "GAMEPADS: D-PAD/STICK + A/B\n" +
                "ENTER OR START: CONSOLE PAUSE\n\n" +
                "F5  PAUSE EMULATION\nF6  ADVANCE ONE FRAME\n" +
                "F9  RESET\nF11 FULLSCREEN\nESC EXIT",
                new Vector2(32, 110), new XnaColor(218, 228, 240), 2);
        }
        if (_error is not null)
        {
            _batch.Draw(_pixel, new Rectangle(0, 0, viewport.Width, 64), new XnaColor(100, 20, 25, 235));
            _font.Draw(_batch, Wrap(_error, Math.Max(10, (viewport.Width - 24) / 12)),
                new Vector2(12, 10), XnaColor.White, 2);
        }
        _batch.End();
        if (captureLauncher)
        {
            GraphicsDevice.SetRenderTarget(null);
            _batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.Opaque);
            _batch.Draw(_launcherCapture!, GraphicsDevice.Viewport.Bounds, XnaColor.White);
            _batch.End();
        }
        _draws++;
        base.Draw(gameTime);

        if (_options.SmokeFrames is { } requested && _framesRun >= requested)
        {
            Console.WriteLine($"SMOKE OK: frames={_framesRun}, draws={_draws}, uploads={_frameUploads}, " +
                $"VDP={_machine?.Vdp.FrameNumber}, CPU cycles={_machine?.TotalCpuCycles}, " +
                $"pixels={_frameTexture?.Width}x{_frameTexture?.Height}, nonblack={_framePixels.Count(c => c.R != 0 || c.G != 0 || c.B != 0)}, " +
                $"audioAvailable={_audio?.IsAvailable}, audioBuffers={_audio?.SubmittedBufferCount}, audioSamples={_audio?.SubmittedSampleCount}");
            Exit();
        }
    }

    private void DrawStatus(int width, int height)
    {
        if (_batch is null || _font is null || _pixel is null)
        {
            return;
        }

        _batch.Draw(_pixel, new Rectangle(0, height - 52, width, 52), new XnaColor(23, 31, 44));
        var state = _paused ? "PAUSED" : !IsActive && _options.SmokeFrames is null ? "UNFOCUSED - PAUSED" : "RUNNING";
        var status = $"{(_options.IsPal ? "PAL" : "NTSC")}  {state}  FRAME {_machine?.Vdp.FrameNumber}";
        _font.Draw(_batch, status, new Vector2(12, height - 42), new XnaColor(80, 200, 255),
            width - 24 >= status.Length * 12 ? 2 : 1);
        const string controls = "F1 MENU   F5 PAUSE   F6 FRAME   F9 RESET   F11 FULLSCREEN   ESC EXIT";
        var wrapControls = width - 24 < controls.Length * 6;
        _font.Draw(_batch, wrapControls ? "F1 MENU  F5 PAUSE  F6 FRAME\nF9 RESET  F11 FULLSCREEN  ESC EXIT" : controls,
            new Vector2(12, height - (wrapControls ? 24 : 20)), new XnaColor(195, 207, 220),
            width - 24 >= controls.Length * 12 ? 2 : 1);
    }

    private void ToggleMenu() => _menuVisible = !_menuVisible;

    private static string Wrap(string text, int width)
    {
        // Keep _error messages readable even when the OS supplies a long file path.
        text = text.Replace('\r', ' ').Replace('\n', ' ');
        return string.Join('\n', Enumerable.Range(0, Math.Min(3, (text.Length + width - 1) / width))
            .Select(line => text.Substring(line * width, Math.Min(width, text.Length - line * width))));
    }

    private void UpdateTitle() => Window.Title = "Master System - " +
        (_romPath is null ? "drop a .sms ROM" : Path.GetFileName(_romPath)) +
        (_paused ? " [Paused]" : "");

    private void ToggleFullscreen()
    {
        if (!_graphics.IsFullScreen)
        {
            _windowedWidth = Math.Max(320, Window.ClientBounds.Width);
            _windowedHeight = Math.Max(280, Window.ClientBounds.Height);
            _graphics.PreferredBackBufferWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
            _graphics.PreferredBackBufferHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;
        }
        else
        {
            _graphics.PreferredBackBufferWidth = _windowedWidth;
            _graphics.PreferredBackBufferHeight = _windowedHeight;
        }
        _graphics.IsFullScreen = !_graphics.IsFullScreen;
        _graphics.ApplyChanges();
    }

    private void StopAudio()
    {
        _audio?.Stop();
        _machine?.Sound.DrainSamples();
    }

    private bool SaveCurrentGame()
    {
        if (_machine is null || _romPath is null || _options.SmokeFrames is not null)
        {
            return true;
        }

        try
        {
            SaveRamStore.Save(_machine.Cartridge, _romPath);
            return true;
        }
        catch (Exception exception)
        {
            ReportError($"Cannot save SRAM; previous file preserved: {exception.Message}");
            return false;
        }
    }

    private void ReportError(string message)
    {
        _error = message;
        _paused = true;
        StopAudio();
        Console.Error.WriteLine(message);
    }

    private void OnGameExiting()
    {
        StopAudio();
        if (!SaveCurrentGame())
        {
            ExitCode = 1;
        }

        if (_options.ScreenshotPath is not { } path || _captureSaved)
        {
            return;
        }

        try
        {
            // Exit can follow a ROM load or frame step before another Draw.
            if (_frameDirty)
            {
                UploadFrame();
                _frameDirty = false;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var stream = File.Create(path);
            if (_frameTexture is not null)
            {
                _frameTexture.SaveAsPng(stream, _frameTexture.Width, _frameTexture.Height);
            }
            else
            {
                // The swapchain may already point to the next frame when Exiting runs.
                var snapshot = _launcherCapture ?? throw new InvalidOperationException("No launcher frame has been drawn yet.");
                snapshot.SaveAsPng(stream, snapshot.Width, snapshot.Height);
            }
            _captureSaved = true;
            Console.WriteLine($"Screenshot: {path}");
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Screenshot failed: {exception.Message}");
            ExitCode = 1;
        }
    }

    protected override void UnloadContent()
    {
        _audio?.Dispose();
        _frameTexture?.Dispose();
        _launcherCapture?.Dispose();
        _pixel?.Dispose();
        _font?.Dispose();
        _batch?.Dispose();
        base.UnloadContent();
    }
}

