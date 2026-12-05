using Xunit;

namespace Sms.Tests;

public class Mode4RenderingTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    public void FineHorizontalScrollWrapsFlippedTilesAndPreservesTheirPalette(bool flipX, bool flipY, bool secondPalette)
    {
        var vdp = CreateMode4();
        byte[] firstTop = [1, 2, 4, 8, 3, 5, 9, 6];
        byte[] firstBottom = [6, 9, 5, 3, 8, 4, 2, 1];
        byte[] secondTop = [10, 11, 12, 13, 14, 15, 0, 7];
        byte[] secondBottom = [7, 0, 15, 14, 13, 12, 11, 10];
        SetPatternRow(vdp, 1, 0, firstTop);
        SetPatternRow(vdp, 1, 7, firstBottom);
        SetPatternRow(vdp, 2, 0, secondTop);
        SetPatternRow(vdp, 2, 7, secondBottom);
        var attributes = (flipX ? 0x200 : 0) | (flipY ? 0x400 : 0) | (secondPalette ? 0x800 : 0);
        SetNameEntry(vdp, 0, 31, 1 | attributes);
        SetNameEntry(vdp, 0, 0, 2 | attributes);
        vdp.Registers[8] = 3;

        vdp.Update(TMS9918A.DotsPerLine);

        var first = flipY ? firstBottom : firstTop;
        var second = flipY ? secondBottom : secondTop;
        if (flipX)
        {
            first = [.. first.Reverse()];
            second = [.. second.Reverse()];
        }
        var palette = secondPalette ? 16 : 0;
        var expectedLeft = first.TakeLast(3).Concat(second).ToArray();
        for (var x = 0; x < expectedLeft.Length; x++)
        {
            Assert.Equal(PaletteColor(palette + expectedLeft[x]), vdp.Screen[x, 0]);
        }
        for (var x = 253; x < 256; x++)
        {
            Assert.Equal(PaletteColor(palette + first[x - 251]), vdp.Screen[x, 0]);
        }
    }

    [Theory]
    [InlineData(1, 7, 15, 8)]
    [InlineData(3, 5, 13, 14)]
    [InlineData(7, 1, 9, 10)]
    public void VerticalScrollLockSplitsAPartiallyScrolledTile(int scrollX, int lastLeft, int firstRight, int secondRight)
    {
        var vdp = CreateMode4();
        SetPatternRow(vdp, 1, 0, [1, 2, 3, 4, 5, 6, 7, 8]);
        SetPatternRow(vdp, 2, 0, [8, 9, 10, 11, 12, 13, 14, 15]);
        for (var column = 0; column < 32; column++)
        {
            SetNameEntry(vdp, 0, column, 2);
            SetNameEntry(vdp, 1, column, 1);
        }
        vdp.Registers[0] |= 0x80;
        vdp.Registers[8] = (byte)scrollX;
        vdp.Registers[9] = 8;

        vdp.Update(TMS9918A.DotsPerLine);

        Assert.Equal(PaletteColor(lastLeft), vdp.Screen[191, 0]);
        Assert.Equal(PaletteColor(firstRight), vdp.Screen[192, 0]);
        Assert.Equal(PaletteColor(secondRight), vdp.Screen[193, 0]);
    }

    [Theory]
    [InlineData(0, 223, 27, 0x3800)]
    [InlineData(0x10, 255, 31, 0x3700)]
    [InlineData(0x08, 255, 31, 0x3700)]
    public void VerticalScrollWrapsAtTheModeTilemapHeight(int mode, int scrollY, int lastRow, int nameBase)
    {
        var vdp = CreateMode4();
        vdp.Registers[1] |= (byte)mode;
        vdp.Registers[9] = (byte)scrollY;
        SetPatternRow(vdp, 1, 7, [4, 4, 4, 4, 4, 4, 4, 4]);
        SetPatternRow(vdp, 2, 0, [8, 8, 8, 8, 8, 8, 8, 8]);
        SetNameEntry(vdp, lastRow, 0, 1, nameBase);
        SetNameEntry(vdp, 0, 0, 2, nameBase);

        vdp.Update(TMS9918A.DotsPerLine * 2);

        Assert.Equal(PaletteColor(4), vdp.Screen[0, 0]);
        Assert.Equal(PaletteColor(8), vdp.Screen[0, 1]);
    }

    [Fact]
    public void PatternMapAndPaletteWritesAreVisibleOnTheNextScanline()
    {
        var vdp = CreateMode4();
        byte[] original = [1, 2, 3, 4, 5, 6, 7, 8];
        byte[] changed = [8, 7, 6, 5, 4, 3, 2, 1];
        byte[] replacement = [9, 10, 11, 12, 13, 14, 15, 0];
        SetPatternRow(vdp, 0, 0, original);
        SetPatternRow(vdp, 0, 1, original);
        SetPatternRow(vdp, 1, 1, replacement);
        vdp.Update(TMS9918A.DotsPerLine);

        SetPatternRow(vdp, 0, 1, changed);
        SetNameEntry(vdp, 0, 1, 1 | 0x800);
        vdp.CRam[8] = 63;
        vdp.Update(TMS9918A.DotsPerLine);

        for (var x = 0; x < 8; x++)
        {
            Assert.Equal(PaletteColor(original[x]), vdp.Screen[x, 0]);
            Assert.Equal(PaletteColor(changed[x] == 8 ? 63 : changed[x]), vdp.Screen[x, 1]);
            Assert.Equal(PaletteColor(16 + replacement[x]), vdp.Screen[x + 8, 1]);
        }
    }

    [Fact]
    public void ZoomedSpriteRowsPreserveClippingTransparencyAndCollisionAfterWrites()
    {
        var vdp = CreateMode4();
        vdp.Registers[1] |= 1;
        SetPatternRow(vdp, 1, 0, [0, 1, 2, 4, 8, 3, 5, 15]);
        SetPatternRow(vdp, 2, 0, [0, 4, 0, 0, 0, 0, 0, 0]);
        vdp.VRam[0x3F00] = vdp.VRam[0x3F01] = 0xFF;
        vdp.VRam[0x3F02] = 0xD0;
        vdp.VRam[0x3F80] = 250;
        vdp.VRam[0x3F81] = 1;
        vdp.VRam[0x3F82] = 252;
        vdp.VRam[0x3F83] = 2;

        vdp.Update(TMS9918A.DotsPerLine);

        Assert.True(vdp.SpriteCollision);
        Assert.False(vdp.SpriteOverFlow);
        Assert.Equal(PaletteColor(0), vdp.Screen[250, 0]);
        Assert.Equal(PaletteColor(0), vdp.Screen[251, 0]);
        Assert.Equal(PaletteColor(17), vdp.Screen[252, 0]);
        Assert.Equal(PaletteColor(17), vdp.Screen[253, 0]);
        Assert.Equal(PaletteColor(18), vdp.Screen[254, 0]);
        Assert.Equal(PaletteColor(18), vdp.Screen[255, 0]);

        _ = vdp.ControlPort;
        SetPatternRow(vdp, 1, 0, [0, 8, 4, 2, 1, 3, 5, 15]);
        SetPatternRow(vdp, 2, 0, [0, 0, 0, 0, 0, 0, 0, 0]);
        vdp.Update(TMS9918A.DotsPerLine);

        Assert.False(vdp.SpriteCollision);
        Assert.False(vdp.SpriteOverFlow);
        Assert.Equal(PaletteColor(24), vdp.Screen[252, 1]);
        Assert.Equal(PaletteColor(24), vdp.Screen[253, 1]);
        Assert.Equal(PaletteColor(20), vdp.Screen[254, 1]);
        Assert.Equal(PaletteColor(20), vdp.Screen[255, 1]);
    }

    private static TMS9918A CreateMode4()
    {
        var vdp = new TMS9918A();
        vdp.Registers[0] = 6;
        vdp.Registers[1] = 0x40;
        vdp.Registers[2] = 0x0E;
        vdp.Registers[5] = 0x7E;
        vdp.Registers[10] = 0xFF;
        vdp.VRam[0x3F00] = 0xD0;
        for (var index = 0; index < 32; index++)
        {
            vdp.CRam[(ushort)index] = (byte)index;
        }
        return vdp;
    }

    private static void SetNameEntry(TMS9918A vdp, int row, int column, int entry, int nameBase = 0x3800)
    {
        var address = nameBase + row * 64 + column * 2;
        vdp.VRam[(ushort)address] = (byte)entry;
        vdp.VRam[(ushort)(address + 1)] = (byte)(entry >> 8);
    }

    private static void SetPatternRow(TMS9918A vdp, int tile, int row, ReadOnlySpan<byte> colors)
    {
        for (var plane = 0; plane < 4; plane++)
        {
            var bits = 0;
            for (var column = 0; column < 8; column++)
            {
                bits |= ((colors[column] >> plane) & 1) << (7 - column);
            }
            vdp.VRam[(ushort)(tile * 32 + row * 4 + plane)] = (byte)bits;
        }
    }

    private static Color PaletteColor(int value) =>
        new((byte)((value & 3) * 85), (byte)(((value >> 2) & 3) * 85), (byte)(((value >> 4) & 3) * 85));
}
