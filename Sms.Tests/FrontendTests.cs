using Sms.Memory;
using Sms.MonoGame;
using Xunit;

namespace Sms.Tests;

public class FrontendTests
{
    [Theory]
    [InlineData(1, 0, 0xFE, 0xFF)] // Player 1: up, down, left, right, buttons 1 and 2.
    [InlineData(1, 1, 0xFD, 0xFF)]
    [InlineData(1, 2, 0xFB, 0xFF)]
    [InlineData(1, 3, 0xF7, 0xFF)]
    [InlineData(1, 4, 0xEF, 0xFF)]
    [InlineData(1, 5, 0xDF, 0xFF)]
    [InlineData(2, 0, 0xBF, 0xFF)] // Player 2 spans both controller ports.
    [InlineData(2, 1, 0x7F, 0xFF)]
    [InlineData(2, 2, 0xFF, 0xFE)]
    [InlineData(2, 3, 0xFF, 0xFD)]
    [InlineData(2, 4, 0xFF, 0xFB)]
    [InlineData(2, 5, 0xFF, 0xF7)]
    public void EachControllerButtonPullsOnlyItsOwnPortBitLow(int player, int button, int portA, int portB)
    {
        var pressed = new ControllerInput.ButtonsState(button == 0, button == 1, button == 2,
            button == 3, button == 4, button == 5, false);
        var ports = ControllerInput.Encode(player == 1 ? pressed : default,
            player == 2 ? pressed : default, reset: false);

        Assert.Equal((byte)portA, ports.A);
        Assert.Equal((byte)portB, ports.B);
    }

    [Fact]
    public void SimultaneousButtonsCombineAndReleaseRestoresIdlePorts()
    {
        var first = new ControllerInput.ButtonsState(true, false, false, true, true, false, false);
        var second = new ControllerInput.ButtonsState(false, true, true, false, false, true, false);
        var ports = ControllerInput.Encode(first, second, reset: false);

        Assert.Equal((byte)0x66, ports.A);
        Assert.Equal((byte)0xF6, ports.B);
        Assert.Equal(((byte)0xFF, (byte)0xFF), ControllerInput.Encode(default, default, reset: false));
    }

    [Fact]
    public void ResetUsesPortBAndConsolePauseDoesNotBecomeAControllerButton()
    {
        var pause = new ControllerInput.ButtonsState(false, false, false, false, false, false, true);
        Assert.Equal(((byte)0xFF, (byte)0xFF), ControllerInput.Encode(pause, pause, reset: false));
        Assert.Equal(((byte)0xFF, (byte)0xEF), ControllerInput.Encode(pause, pause, reset: true));
    }

    [Fact]
    public void SaveFileRoundTripRestoresBothSramBanks()
    {
        using var directory = new TemporaryDirectory();
        var original = new Cartridge(new byte[0xC000], isCodeMasters: false);
        var mapper = Assert.IsType<SmsMapper>(original.Mapper);
        mapper[0xFFFC] = 8;
        mapper[0x8123] = 0x5A;
        mapper[0xFFFC] = 12;
        mapper[0x8123] = 0xA5;

        SaveRamStore.Save(original, directory.RomPath);

        Assert.False(mapper.SaveRamDirty);
        Assert.Equal(0x8000, new FileInfo(directory.SavePath).Length);
        var restored = new Cartridge(new byte[0xC000], isCodeMasters: false);
        SaveRamStore.Load(restored, directory.RomPath);
        var restoredMapper = Assert.IsType<SmsMapper>(restored.Mapper);
        restoredMapper[0xFFFC] = 8;
        Assert.Equal(0x5A, restoredMapper[0x8123]);
        restoredMapper[0xFFFC] = 12;
        Assert.Equal(0xA5, restoredMapper[0x8123]);
        Assert.False(restoredMapper.SaveRamDirty);
        Assert.Equal(mapper.ExportSaveRam(), restoredMapper.ExportSaveRam());
        Assert.Empty(Directory.GetFiles(directory.Path, "*.tmp"));
    }

    [Fact]
    public void SavingAgainReplacesTheExistingFileWithTheLatestSram()
    {
        using var directory = new TemporaryDirectory();
        var cartridge = new Cartridge(new byte[0xC000], isCodeMasters: false);
        var mapper = Assert.IsType<SmsMapper>(cartridge.Mapper);
        mapper[0xFFFC] = 8;
        mapper[0x8000] = 0x11;
        SaveRamStore.Save(cartridge, directory.RomPath);

        mapper[0x8000] = 0x22;
        mapper[0x8001] = 0x33;
        Assert.True(mapper.SaveRamDirty);
        SaveRamStore.Save(cartridge, directory.RomPath);

        Assert.False(mapper.SaveRamDirty);
        Assert.Equal(mapper.ExportSaveRam(), File.ReadAllBytes(directory.SavePath));
        Assert.Equal([directory.SavePath], Directory.GetFiles(directory.Path));
    }

    [Fact]
    public void UnchangedCartridgeDoesNotCreateASaveFile()
    {
        using var directory = new TemporaryDirectory();
        var cartridge = new Cartridge(new byte[0xC000], isCodeMasters: false);

        SaveRamStore.Load(cartridge, directory.RomPath);
        SaveRamStore.Save(cartridge, directory.RomPath);

        Assert.Empty(Directory.GetFileSystemEntries(directory.Path));
        Assert.False(Assert.IsType<SmsMapper>(cartridge.Mapper).SaveRamDirty);
    }

    [Fact]
    public void FailedSaveKeepsSramDirtyAndCleansTheTemporaryFile()
    {
        using var directory = new TemporaryDirectory();
        var cartridge = new Cartridge(new byte[0xC000], isCodeMasters: false);
        var mapper = Assert.IsType<SmsMapper>(cartridge.Mapper);
        mapper[0xFFFC] = 8;
        mapper[0x8000] = 0x42;
        // A directory at the destination forces failure on every supported OS.
        Directory.CreateDirectory(directory.SavePath);
        var existingData = System.IO.Path.Combine(directory.SavePath, "keep.txt");
        File.WriteAllText(existingData, "existing data");

        Assert.ThrowsAny<IOException>(() => SaveRamStore.Save(cartridge, directory.RomPath));

        Assert.True(mapper.SaveRamDirty);
        Assert.Equal(0x42, mapper[0x8000]);
        Assert.Equal("existing data", File.ReadAllText(existingData));
        Assert.Empty(Directory.GetFiles(directory.Path, "*.tmp"));
    }

    [Fact]
    public void LaunchOptionsAcceptRomRegionAudioJoystickAndCaptureSettingsTogether()
    {
        var options = LaunchOptions.Parse(["game.sms", "--pal", "--no-audio", "--joystick", "0",
            "--joystick2", "1", "--smoke-test", "150", "--screenshot", "frame.png"]);

        Assert.Equal(System.IO.Path.GetFullPath("game.sms"), options.RomPath);
        Assert.True(options.IsPal);
        Assert.False(options.AudioEnabled);
        Assert.Equal(0, options.Joystick1);
        Assert.Equal(1, options.Joystick2);
        Assert.Equal(150, options.SmokeFrames);
        Assert.Equal(System.IO.Path.GetFullPath("frame.png"), options.ScreenshotPath);
    }

    [Theory]
    [InlineData("--smoke-test", "0")]
    [InlineData("--smoke-test", "-1")]
    [InlineData("--joystick", "-1")]
    [InlineData("--joystick2", "-1")]
    public void LaunchOptionsRejectInvalidFrameCountsAndJoystickIndices(string option, string value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LaunchOptions.Parse(["game.sms", option, value]));
    }

    [Theory]
    [InlineData("--rom")]
    [InlineData("--smoke-test")]
    [InlineData("--screenshot")]
    [InlineData("--joystick")]
    [InlineData("--joystick2")]
    [InlineData("--unknown")]
    public void LaunchOptionsRejectMissingValuesAndUnknownOptions(string option)
    {
        Assert.Throws<ArgumentException>(() => LaunchOptions.Parse([option]));
    }

    [Fact]
    public void SmokeTestRequiresARomAndOnlyOnePositionalRomIsAccepted()
    {
        Assert.Throws<ArgumentException>(() => LaunchOptions.Parse(["--smoke-test", "150"]));
        Assert.Throws<ArgumentException>(() => LaunchOptions.Parse(["first.sms", "second.sms"]));
    }
}
