namespace Sms.Vdp;

public sealed class Mode4Renderer(TMS9918A vdp) : IVdpRenderer
{
    private readonly TMS9918A _vdp = vdp ?? throw new ArgumentNullException(nameof(vdp));
    private readonly bool[] _backgroundPriority = new bool[TMS9918A.NumResHorizontal];
    private readonly bool[] _spritePixels = new bool[TMS9918A.NumResHorizontal];


    public void Render()
    {
        Array.Clear(_backgroundPriority);
        Array.Clear(_spritePixels);
        RenderBackground();
        RenderSprites();
        if (_vdp.MaskFirstColumn)
        {
            var backdrop = _vdp.GetPaletteColor(16 + (_vdp.Registers[7] & 15));
            for (var x = 0; x < 8; x++)
            {
                _vdp.Screen[x, _vdp.Scanline] = backdrop;
            }
        }
    }

    private void RenderBackground()
    {
        var y = _vdp.Scanline;
        var scrollX = _vdp.LimitHScroll && y < 16 ? 0 : _vdp.LatchedHScroll;
        var tilemapHeight = _vdp.Screen.Height == TMS9918A.NumResVertical ? 224 : 256;

        for (var x = 0; x < TMS9918A.NumResHorizontal; x++)
        {
            var sourceX = (x - scrollX) & 255;
            var scrollY = _vdp.LimitVScroll && x >= 192 ? 0 : _vdp.LatchedVScroll;
            var sourceY = (y + scrollY) % tilemapHeight;
            var entryAddress = _vdp.NameBase + (sourceY / 8) * 64 + (sourceX / 8) * 2;
            var entry = _vdp.ReadVram(entryAddress) | (_vdp.ReadVram(entryAddress + 1) << 8);
            var row = sourceY & 7;
            var column = sourceX & 7;
            if ((entry & 0x400) != 0)
            {
                row = 7 - row;
            }

            if ((entry & 0x200) != 0)
            {
                column = 7 - column;
            }

            var color = ReadPatternPixel((entry & 0x1FF) * 32 + row * 4, column);
            _backgroundPriority[x] = (entry & 0x1000) != 0 && color != 0;
            _vdp.Screen[x, y] = _vdp.GetPaletteColor(color + ((entry & 0x800) != 0 ? 16 : 0));
        }
    }

    private void RenderSprites()
    {
        var line = _vdp.Scanline;
        var zoom = _vdp.IsZommed ? 2 : 1;
        var height = (_vdp.Is8x16 ? 16 : 8) * zoom;
        var count = 0;
        var table = _vdp.SpriteAttributeTableBase;

        for (var sprite = 0; sprite < 64; sprite++)
        {
            var rawY = _vdp.ReadVram(table + sprite);
            if (_vdp.Screen.Height == TMS9918A.NumResVertical && rawY == 0xD0)
            {
                break;
            }

            var spriteRow = (line - rawY - 1) & 255;
            if (spriteRow >= height)
            {
                continue;
            }

            if (++count > 8)
            {
                _vdp.SpriteOverFlow = true;
                break;
            }

            var x = (int)_vdp.ReadVram(table + 128 + sprite * 2);
            if (_vdp.ShiftX)
            {
                x -= 8;
            }

            var pattern = (int)_vdp.ReadVram(table + 129 + sprite * 2);
            if (_vdp.Is8x16)
            {
                pattern &= ~1;
            }

            if (_vdp.UseSecondPattern)
            {
                pattern |= 0x100;
            }

            var rowAddress = pattern * 32 + (spriteRow / zoom) * 4;

            for (var column = 0; column < 8; column++)
            {
                var color = ReadPatternPixel(rowAddress, column);
                if (color == 0)
                {
                    continue;
                }

                for (var repeat = 0; repeat < zoom; repeat++)
                {
                    var targetX = x + column * zoom + repeat;
                    if (targetX < 0 || targetX >= TMS9918A.NumResHorizontal)
                    {
                        continue;
                    }
                    // The SMS2's left-column mask also suppresses collisions.
                    if (_vdp.MaskFirstColumn && targetX < 8)
                    {
                        continue;
                    }

                    if (_spritePixels[targetX])
                    {
                        _vdp.SpriteCollision = true;
                        continue;
                    }
                    _spritePixels[targetX] = true;
                    if (!_backgroundPriority[targetX])
                    {
                        _vdp.Screen[targetX, line] = _vdp.GetPaletteColor(16 + color);
                    }
                }
            }
        }
    }

    private int ReadPatternPixel(int rowAddress, int column)
    {
        var bit = 7 - column;
        return ((_vdp.ReadVram(rowAddress) >> bit) & 1) |
            (((_vdp.ReadVram(rowAddress + 1) >> bit) & 1) << 1) |
            (((_vdp.ReadVram(rowAddress + 2) >> bit) & 1) << 2) |
            (((_vdp.ReadVram(rowAddress + 3) >> bit) & 1) << 3);
    }
}
