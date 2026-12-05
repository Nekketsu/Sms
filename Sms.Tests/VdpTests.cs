using Xunit;

namespace Sms.Tests;

public class VdpTests
{
    [Fact]
    public void VdpStartsWithAnInitializedFramebufferAndRunsAFrame()
    {
        var vdp = new TMS9918A { RenderingEnabled = false };
        var screen = vdp.Screen;
        var frames = 0;
        vdp.FrameCompleted += () => frames++;
        vdp.Update(342 * 262);
        Assert.Equal((ulong)1, vdp.FrameNumber);
        Assert.Equal(1, frames);
        Assert.Equal(0, vdp.Scanline);
        Assert.Same(screen, vdp.Screen);
    }

    [Fact]
    public void FractionalCyclesAreConsumedExactlyOnce()
    {
        var vdp = new TMS9918A { RenderingEnabled = false };
        vdp.Update(340);
        vdp.Update(1.5f);
        Assert.Equal(0, vdp.Scanline);
        vdp.Update(0.5f);
        Assert.Equal(1, vdp.Scanline);
        vdp.Update(342 * 4 + 1);
        Assert.Equal(5, vdp.Scanline);
        vdp.Update(341);
        Assert.Equal(6, vdp.Scanline);
    }

    [Theory]
    [InlineData(false, 262)]
    [InlineData(true, 313)]
    public void FrameTimingMatchesRegion(bool pal, int lines)
    {
        var vdp = new TMS9918A(pal) { RenderingEnabled = false };
        vdp.Update(342 * (lines - 1));
        Assert.Equal((ulong)0, vdp.FrameNumber);
        vdp.Update(342);
        Assert.Equal((ulong)1, vdp.FrameNumber);
        Assert.Equal(0, vdp.VCounter);
    }

    [Theory]
    [InlineData(false, 0x40, 218, 0xDA, 0xD5)]
    [InlineData(false, 0x50, 234, 0xEA, 0xE5)]
    [InlineData(true, 0x40, 242, 0xF2, 0xBA)]
    [InlineData(true, 0x50, 258, 0x02, 0xCA)]
    [InlineData(true, 0x48, 266, 0x0A, 0xD2)]
    public void VCounterEncodesPhysicalScanlines(bool pal, byte mode, int beforeJump, byte before, byte after)
    {
        var vdp = CreateMode4(pal);
        vdp.RenderingEnabled = false;
        vdp.Registers[1] = mode;
        vdp.Update(342 * beforeJump);
        Assert.Equal(before, vdp.VCounter);
        vdp.Update(342);
        Assert.Equal(after, vdp.VCounter);
    }

    [Fact]
    public void HCounterStaysLatchedUntilAnotherThTransition()
    {
        var vdp = new TMS9918A { RenderingEnabled = false };
        vdp.LatchHCounter();
        var first = vdp.HCounter;
        vdp.Update(40);
        Assert.Equal(first, vdp.HCounter);
        vdp.LatchHCounter();
        Assert.NotEqual(first, vdp.HCounter);
    }

    [Fact]
    public void VramReadPrefetchAndAddressWrappingWork()
    {
        var vdp = new TMS9918A();
        vdp.ControlPort = 0xFF;
        vdp.ControlPort = 0x7F;
        vdp.DataPort = 0xA5;
        vdp.DataPort = 0x5A;
        Assert.Equal(0xA5, vdp.VRam[0x3FFF]);
        Assert.Equal(0x5A, vdp.VRam[0]);
        vdp.ControlPort = 0xFF;
        vdp.ControlPort = 0x3F;
        Assert.Equal(0xA5, vdp.DataPort);
        Assert.Equal(0x5A, vdp.DataPort);
    }

    [Fact]
    public void ColorRamWrapsAt32AndIgnoresUnusedColorBits()
    {
        var vdp = new TMS9918A();
        vdp.ControlPort = 31;
        vdp.ControlPort = 0xC0;
        vdp.DataPort = 0xFF;
        vdp.DataPort = 0x12;
        Assert.Equal(0x3F, vdp.CRam[31]);
        Assert.Equal(0x12, vdp.CRam[0]);
        Assert.Equal(0x12, vdp.DataPort); // Writes update the VRAM read buffer too.
    }

    [Fact]
    public void ReadingStatusResetsTheControlWriteLatchAndClearsFlags()
    {
        var vdp = new TMS9918A();
        vdp.Registers.Status = 0xE5;
        vdp.ControlPort = 0x34;
        Assert.Equal(0xE5, vdp.ControlPort);
        Assert.Equal(5, vdp.ControlPort);
        vdp.ControlPort = 0x78;
        vdp.ControlPort = 0x40;
        vdp.DataPort = 0xAB;
        Assert.Equal(0xAB, vdp.VRam[0x78]);
    }

    [Fact]
    public void NonexistentVdpRegistersAreIgnored()
    {
        var vdp = new TMS9918A();
        for (var register = 11; register < 16; register++)
        {
            vdp.ControlPort = 0xFF;
            vdp.ControlPort = (byte)(0x80 | register);
        }
        Assert.Equal(0, vdp.Registers[0]);
    }

    [Fact]
    public void MirroredVdpPortsAccessTheSameState()
    {
        var vdp = new TMS9918A();
        vdp.PortWriters[0x81](0x23);
        vdp.PortWriters[0x9F](0x40);
        vdp.PortWriters[0x80](0x56);
        Assert.Equal(0x56, vdp.VRam[0x23]);
        vdp.Registers.Status = 0x80;
        Assert.Equal(0x80, vdp.PortReaders[0xA1]());
        Assert.Equal(0, vdp.PortReaders[0xBF]());
        Assert.Equal(vdp.VCounter, vdp.PortReaders[0x40]());
        Assert.Equal(vdp.HCounter, vdp.PortReaders[0x41]());
    }

    [Fact]
    public void LineInterruptStaysPendingUntilStatusIsRead()
    {
        var vdp = CreateMode4();
        vdp.RenderingEnabled = false;
        vdp.Registers[0] |= 0x10;
        vdp.Registers[10] = 1;
        vdp.Update(342);
        Assert.False(vdp.IsRequestingInterrupt);
        vdp.Update(342);
        Assert.True(vdp.IsRequestingInterrupt);
        vdp.Update(20);
        Assert.True(vdp.IsRequestingInterrupt);
        _ = vdp.ControlPort;
        Assert.False(vdp.IsRequestingInterrupt);
    }

    [Fact]
    public void MaskedLineInterruptIsRememberedAndRegisterWriteControlsIrq()
    {
        var vdp = CreateMode4();
        vdp.RenderingEnabled = false;
        vdp.Registers[10] = 0;
        vdp.Update(342);
        Assert.False(vdp.IsRequestingInterrupt);
        vdp.ControlPort = 0x16;
        vdp.ControlPort = 0x80;
        Assert.True(vdp.IsRequestingInterrupt);
        vdp.ControlPort = 0x06;
        vdp.ControlPort = 0x80;
        Assert.False(vdp.IsRequestingInterrupt);
        vdp.Registers[0] |= 0x10;
        Assert.True(vdp.IsRequestingInterrupt);
        _ = vdp.ControlPort;
        Assert.False(vdp.IsRequestingInterrupt);
    }

    [Fact]
    public void FrameInterruptIsLatchedThroughBlankingAndCanBeEnabledLate()
    {
        var vdp = CreateMode4();
        vdp.RenderingEnabled = false;
        vdp.Update(342 * 192);
        Assert.True(vdp.FrameInterruptPending);
        Assert.False(vdp.IsRequestingInterrupt);
        vdp.Registers[1] |= 0x20;
        Assert.True(vdp.IsRequestingInterrupt);
        vdp.Update(342 * 30);
        Assert.True(vdp.IsRequestingInterrupt);
        Assert.Equal(0x80, vdp.ControlPort & 0x80);
        Assert.False(vdp.IsRequestingInterrupt);
    }

    [Fact]
    public void CompletedImageSurvivesVerticalBlanking()
    {
        var vdp = CreateMode4();
        SetSolidTile(vdp, 0, 1);
        var screen = vdp.Screen;
        vdp.Update(342 * 192);
        AssertColor(vdp.Screen[20, 20], 255, 0, 0);
        vdp.Update(342 * 70);
        Assert.Same(screen, vdp.Screen);
        AssertColor(vdp.Screen[20, 20], 255, 0, 0);
    }

    [Fact]
    public void EveryTileRowUsesItsOwnPatternData()
    {
        var vdp = CreateMode4();
        for (var row = 0; row < 8; row++)
        {
            SetPatternRow(vdp, 0, row, row % 3 + 1);
        }

        vdp.Update(342 * 8);
        for (var row = 0; row < 8; row++)
        {
            var color = vdp.Screen[0, row];
            AssertColor(color, row % 3 == 0 ? 255 : 0,
                row % 3 == 1 ? 255 : 0, row % 3 == 2 ? 255 : 0);
        }
    }

    [Fact]
    public void TileFlippingUsesTheOppositeRowAndColumn()
    {
        var vdp = CreateMode4();
        vdp.VRam[28] = 0x01; // Pattern 0: last row, last pixel, palette color 1.
        vdp.VRam[0x3801] = 0x06; // H + V flip.
        vdp.Update(342);
        AssertColor(vdp.Screen[0, 0], 255, 0, 0);
        AssertColor(vdp.Screen[7, 0], 0, 0, 0);
    }

    [Fact]
    public void HorizontalScrollMovesTheWholeTilemapAndRespectsTopLock()
    {
        var vdp = CreateMode4();
        SetSolidTile(vdp, 1, 1);
        vdp.VRam[0x3800] = 1;
        vdp.Registers[8] = 8;
        vdp.Update(342);
        AssertColor(vdp.Screen[0, 0], 0, 0, 0);
        AssertColor(vdp.Screen[8, 0], 255, 0, 0);

        var locked = CreateMode4();
        SetSolidTile(locked, 1, 1);
        locked.VRam[0x3800] = 1;
        locked.Registers[8] = 8;
        locked.Registers[0] |= 0x40;
        locked.Update(342);
        AssertColor(locked.Screen[0, 0], 255, 0, 0);
        AssertColor(locked.Screen[8, 0], 0, 0, 0);
    }

    [Fact]
    public void VerticalScrollIsLatchedForTheFrameAndRightColumnsCanBeLocked()
    {
        var vdp = CreateMode4();
        SetSolidTile(vdp, 1, 1);
        for (var column = 0; column < 32; column++)
        {
            vdp.VRam[(ushort)(0x3840 + column * 2)] = 1;
        }

        vdp.Registers[9] = 8;
        vdp.Registers[0] |= 0x80;
        vdp.Update(342);
        AssertColor(vdp.Screen[0, 0], 255, 0, 0);
        AssertColor(vdp.Screen[192, 0], 0, 0, 0);
        vdp.Registers[9] = 0;
        vdp.Update(342);
        AssertColor(vdp.Screen[0, 1], 255, 0, 0);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(255)]
    public void SingleSolidSpriteDrawsWithoutSelfCollisionOrEdgeCrash(int x)
    {
        var vdp = CreateMode4();
        SetSolidTile(vdp, 1, 1);
        SetSprite(vdp, 0, 0xFF, x, 1);
        vdp.Update(342);
        for (var pixel = x; pixel < Math.Min(x + 8, 256); pixel++)
        {
            AssertColor(vdp.Screen[pixel, 0], 255, 0, 0);
        }

        Assert.False(vdp.SpriteCollision);
        Assert.False(vdp.SpriteOverFlow);
    }

    [Fact]
    public void SpritesWrapVerticallyAndClipAtTheLeftWithoutWrappingRight()
    {
        var vdp = CreateMode4();
        SetSolidTile(vdp, 1, 1);
        SetSprite(vdp, 0, 0xFC, 4, 1);
        vdp.Registers[0] |= 8; // x=4 becomes -4, y=FC becomes -3.
        vdp.Update(342);
        AssertColor(vdp.Screen[0, 0], 255, 0, 0);
        AssertColor(vdp.Screen[3, 0], 255, 0, 0);
        AssertColor(vdp.Screen[4, 0], 0, 0, 0);
        AssertColor(vdp.Screen[252, 0], 0, 0, 0);
    }

    [Fact]
    public void OnlyOverlappingOpaqueSpritePixelsCollideAndEarlierSpritesWin()
    {
        var vdp = CreateMode4();
        SetSolidTile(vdp, 1, 1);
        SetSolidTile(vdp, 2, 2);
        SetSprite(vdp, 0, 0xFF, 20, 1);
        SetSprite(vdp, 1, 0xFF, 24, 2);
        vdp.Update(342);
        Assert.True(vdp.SpriteCollision);
        AssertColor(vdp.Screen[24, 0], 255, 0, 0);
        AssertColor(vdp.Screen[28, 0], 0, 255, 0);

        var transparent = CreateMode4();
        SetSolidTile(transparent, 1, 1);
        SetSprite(transparent, 0, 0xFF, 20, 1);
        SetSprite(transparent, 1, 0xFF, 20, 0);
        transparent.Update(342);
        Assert.False(transparent.SpriteCollision);
    }

    [Fact]
    public void FiveOverlappingSpritesIdentifyAnSmsVdpWithoutTmsOverflow()
    {
        // ZEXALL-SMS autodetection: five solid sprites at Y=0, X=208.
        // A real SMS reports collision without the TMS9918 fifth-sprite flag.
        var vdp = CreateMode4();
        SetSolidTile(vdp, 1, 15);
        for (var sprite = 0; sprite < 5; sprite++)
        {
            SetSprite(vdp, sprite, 0, 208, 1);
        }

        _ = vdp.ControlPort;
        vdp.Update(342 * 2);
        Assert.Equal(0x20, vdp.ControlPort & 0xE0);
    }

    [Fact]
    public void NinthSpriteSetsOverflowEvenIfItsPatternIsTransparent()
    {
        var vdp = CreateMode4();
        for (var sprite = 0; sprite < 9; sprite++)
        {
            SetSprite(vdp, sprite, 0xFF, sprite * 16, 0);
        }

        vdp.Update(342);
        Assert.True(vdp.SpriteOverFlow);
        Assert.False(vdp.SpriteCollision);
        Assert.Equal(0x40, vdp.ControlPort & 0x40);
        Assert.False(vdp.SpriteOverFlow);
    }

    [Fact]
    public void BackgroundPriorityOnlyHidesSpritesForNonzeroBackgroundPixels()
    {
        var vdp = CreateMode4();
        SetSolidTile(vdp, 1, 1);
        SetSolidTile(vdp, 2, 2);
        vdp.VRam[0x3800] = 1;
        vdp.VRam[0x3801] = 0x10;
        vdp.VRam[0x3803] = 0x10; // Tile zero also has priority, but is transparent.
        SetSprite(vdp, 0, 0xFF, 4, 2);
        vdp.Update(342);
        AssertColor(vdp.Screen[4, 0], 255, 0, 0);
        AssertColor(vdp.Screen[8, 0], 0, 255, 0);
    }

    [Fact]
    public void ZoomedTallSpritesDoublePixelsAndUseBothPatterns()
    {
        var vdp = CreateMode4();
        SetSolidTile(vdp, 2, 1);
        SetSolidTile(vdp, 3, 2);
        SetSprite(vdp, 0, 0xFF, 20, 3); // Low pattern bit ignored for tall sprites.
        vdp.Registers[1] |= 3;
        vdp.Update(342 * 32);
        AssertColor(vdp.Screen[35, 0], 255, 0, 0);
        AssertColor(vdp.Screen[35, 15], 255, 0, 0);
        AssertColor(vdp.Screen[35, 16], 0, 255, 0);
        AssertColor(vdp.Screen[35, 31], 0, 255, 0);
        AssertColor(vdp.Screen[36, 0], 0, 0, 0);
        Assert.False(vdp.SpriteCollision);
    }

    [Fact]
    public void LeftColumnMaskSuppressesSpriteCollisionsOnSms2()
    {
        var vdp = CreateMode4();
        vdp.Registers[0] |= 0x20;
        SetSolidTile(vdp, 1, 1);
        SetSprite(vdp, 0, 0xFF, 0, 1);
        SetSprite(vdp, 1, 0xFF, 0, 1);
        vdp.Update(342);
        Assert.False(vdp.SpriteCollision);
        vdp.Registers[0] &= 0xDF;
        vdp.Update(342);
        Assert.True(vdp.SpriteCollision);
    }

    [Fact]
    public void LeftColumnMaskAndBlankingUseTheBackdropColor()
    {
        var vdp = CreateMode4();
        vdp.CRam[18] = 12;
        vdp.Registers[7] = 2;
        vdp.Registers[0] |= 0x20;
        SetSolidTile(vdp, 0, 1);
        vdp.Update(342);
        AssertColor(vdp.Screen[0, 0], 0, 255, 0);
        AssertColor(vdp.Screen[8, 0], 255, 0, 0);
        vdp.Registers[1] &= 0xBF;
        vdp.Update(342);
        AssertColor(vdp.Screen[8, 1], 0, 255, 0);
    }

    [Theory]
    [InlineData(0x50, 224)]
    [InlineData(0x48, 240)]
    public void ExtendedModesSelectTheCorrectHeightAndNameTable(byte mode, int height)
    {
        var vdp = CreateMode4(true);
        vdp.Registers[1] = mode;
        vdp.Update(342);
        Assert.Equal(height, vdp.Screen.Height);
        Assert.Equal(0x3700, vdp.NameBase);
    }

    [Fact]
    public void GraphicsTwoUsesCharacterIndicesAndEightLineCharacterRows()
    {
        var vdp = new TMS9918A();
        vdp.Registers[0] = 2;
        vdp.Registers[1] = 0x40;
        vdp.Registers[2] = 6; // Name table at 1800.
        vdp.Registers[3] = 0xFF; // Color table at 2000, all address bits enabled.
        vdp.Registers[4] = 3; // Pattern table at 0000, all thirds enabled.
        vdp.Registers[5] = 0x76; // Sprite table at 3B00.
        vdp.VRam[0x3B00] = 0xD0;
        vdp.VRam[0x1800] = 1;
        vdp.VRam[0x1801] = 2;
        vdp.VRam[8] = 0xFF;
        vdp.VRam[16] = 0;
        vdp.VRam[0x2008] = 0xF1;
        vdp.VRam[0x2010] = 0xF2;
        vdp.Update(342);
        AssertColor(vdp.Screen[0, 0], 255, 255, 255);
        AssertColor(vdp.Screen[8, 0], 0, 170, 0);
        Assert.False(vdp.SpriteOverFlow);
    }

    private static TMS9918A CreateMode4(bool pal = false)
    {
        var vdp = new TMS9918A(pal);
        vdp.Registers[0] = 6;
        vdp.Registers[1] = 0x40;
        vdp.Registers[2] = 0x0E;
        vdp.Registers[5] = 0x7E;
        vdp.Registers[10] = 0xFF;
        vdp.VRam[0x3F00] = 0xD0;
        vdp.CRam[1] = vdp.CRam[17] = 3;
        vdp.CRam[2] = vdp.CRam[18] = 12;
        vdp.CRam[3] = vdp.CRam[19] = 48;
        return vdp;
    }

    private static void SetSolidTile(TMS9918A vdp, int tile, int color)
    {
        for (var row = 0; row < 8; row++)
        {
            SetPatternRow(vdp, tile, row, color);
        }
    }

    private static void SetPatternRow(TMS9918A vdp, int tile, int row, int color)
    {
        for (var plane = 0; plane < 4; plane++)
        {
            vdp.VRam[(ushort)(tile * 32 + row * 4 + plane)] = (byte)((color & (1 << plane)) != 0 ? 0xFF : 0);
        }
    }

    private static void SetSprite(TMS9918A vdp, int index, byte y, int x, byte tile)
    {
        vdp.VRam[(ushort)(0x3F00 + index)] = y;
        vdp.VRam[(ushort)(0x3F80 + index * 2)] = (byte)x;
        vdp.VRam[(ushort)(0x3F81 + index * 2)] = tile;
        if (index < 63)
        {
            vdp.VRam[(ushort)(0x3F00 + index + 1)] = 0xD0;
        }
    }

    private static void AssertColor(Color color, int red, int green, int blue)
    {
        Assert.Equal(red, color.Red);
        Assert.Equal(green, color.Green);
        Assert.Equal(blue, color.Blue);
    }
}
