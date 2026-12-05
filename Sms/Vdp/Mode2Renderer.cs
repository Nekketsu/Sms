namespace Sms.Vdp;

/// <summary>The original TMS9918 graphics, text and multicolor modes.</summary>
public sealed class Mode2Renderer(TMS9918A vdp) : IVdpRenderer
{
    private readonly TMS9918A _vdp = vdp ?? throw new ArgumentNullException(nameof(vdp));
    private readonly bool[] _spritePixels = new bool[TMS9918A.NumResHorizontal];
    // SMS color ROM, measured by Charles MacDonald on SMS hardware:
    // https://www.smspower.org/forums/8224-TMS9918ColorsForSMSVDP
    // These differ from the colors produced by a stand-alone TMS9918.
    private static readonly Color[] _colors = [.. new byte[]
    {
        0x00, 0x00, 0x08, 0x0C, 0x10, 0x30, 0x01, 0x3C,
        0x02, 0x03, 0x05, 0x0F, 0x04, 0x33, 0x15, 0x3F
    }.Select(value => new Color((byte)((value & 3) * 85),
        (byte)(((value >> 2) & 3) * 85), (byte)(((value >> 4) & 3) * 85)))];

    internal static Color GetColor(int index) => _colors[index & 15];

    public void Render()
    {
        RenderBackgroundMode2();
        // Text mode has no sprites.
        if ((_vdp.LegacyMode & 1) == 0)
        {
            RenderSpritesMode2();
        }
    }

    public void RenderBackgroundMode2()
    {
        var y = _vdp.Scanline;
        var backdrop = _vdp.Registers[7] & 15;
        var text = (_vdp.LegacyMode & 1) != 0;
        var graphics2 = (_vdp.LegacyMode & 2) != 0;
        var multicolor = (_vdp.LegacyMode & 4) != 0;
        var patternBase = (_vdp.Registers[4] & 7) << 11;

        for (var x = 0; x < TMS9918A.NumResHorizontal; x++)
        {
            var color = backdrop;
            if (text)
            {
                if (x >= 8 && x < 248)
                {
                    var characterX = x - 8;
                    var pattern = _vdp.ReadVram(_vdp.NameBase + (y / 8) * 40 + characterX / 6);
                    var bits = _vdp.ReadVram(patternBase + pattern * 8 + (y & 7));
                    if ((bits & (0x80 >> (characterX % 6))) != 0)
                    {
                        color = _vdp.Registers[7] >> 4;
                    }
                }
            }
            else
            {
                var pattern = _vdp.ReadVram(_vdp.NameBase + (y / 8) * 32 + x / 8);
                if (multicolor)
                {
                    var colors = _vdp.ReadVram(patternBase + pattern * 8 + ((y & 31) / 4));
                    color = (x & 7) < 4 ? colors >> 4 : colors & 15;
                }
                else
                {
                    int bits;
                    int colors;
                    if (graphics2)
                    {
                        var offset = ((y & 0xC0) << 5) | (pattern << 3) | (y & 7);
                        var patternMask = ((_vdp.Registers[4] & 3) << 11) | 0x7FF;
                        var colorMask = ((_vdp.Registers[3] & 0x7F) << 6) | 0x3F;
                        bits = _vdp.ReadVram(((_vdp.Registers[4] & 4) << 11) | (offset & patternMask));
                        colors = _vdp.ReadVram(((_vdp.Registers[3] & 0x80) << 6) | (offset & colorMask));
                    }
                    else
                    {
                        bits = _vdp.ReadVram(patternBase + pattern * 8 + (y & 7));
                        colors = _vdp.ReadVram((_vdp.Registers[3] << 6) + pattern / 8);
                    }
                    color = (bits & (0x80 >> (x & 7))) != 0 ? colors >> 4 : colors & 15;
                }
            }
            _vdp.Screen[x, y] = _colors[color == 0 ? backdrop : color];
        }
    }

    public void RenderSpritesMode2()
    {
        Array.Clear(_spritePixels);
        var zoom = _vdp.IsZommed ? 2 : 1;
        var size = _vdp.Is8x16 ? 16 : 8;
        var count = 0;
        var table = _vdp.SpriteAttributeTableBase;
        var lastSprite = 31;

        for (var sprite = 0; sprite < 32; sprite++)
        {
            var address = table + sprite * 4;
            var rawY = _vdp.ReadVram(address);
            if (rawY == 0xD0)
            {
                lastSprite = sprite;
                break;
            }
            var row = (_vdp.Scanline - rawY - 1) & 255;
            if (row >= size * zoom)
            {
                continue;
            }

            if (++count > 4)
            {
                if (!_vdp.SpriteOverFlow)
                {
                    _vdp.Registers.Status = (byte)((_vdp.Registers.Status & 0xE0) | sprite);
                }

                _vdp.SpriteOverFlow = true;
                break;
            }
            var x = (int)_vdp.ReadVram(address + 1);
            var pattern = (int)_vdp.ReadVram(address + 2);
            var attribute = _vdp.ReadVram(address + 3);
            if ((attribute & 0x80) != 0)
            {
                x -= 32;
            }

            var color = attribute & 15;
            if (color == 0)
            {
                continue;
            }

            if (size == 16)
            {
                pattern &= 0xFC;
            }

            row /= zoom;

            for (var column = 0; column < size; column++)
            {
                // In 16x16 sprites the left 16 rows precede the right 16.
                var patternAddress = _vdp.SgTable + pattern * 8 + row + (column / 8) * 16;
                if ((_vdp.ReadVram(patternAddress) & (0x80 >> (column & 7))) == 0)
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

                    if (_spritePixels[targetX])
                    {
                        _vdp.SpriteCollision = true;
                        continue;
                    }
                    _spritePixels[targetX] = true;
                    _vdp.Screen[targetX, _vdp.Scanline] = _colors[color];
                }
            }
        }
        if (!_vdp.SpriteOverFlow)
        {
            _vdp.Registers.Status = (byte)((_vdp.Registers.Status & 0xE0) | lastSprite);
        }
    }
}
