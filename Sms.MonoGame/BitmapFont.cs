using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using XnaColor = Microsoft.Xna.Framework.Color;

namespace Sms.MonoGame;

/// <summary>A tiny original 5x7 font; no Content pipeline or installed system font required.</summary>
internal sealed class BitmapFont : IDisposable
{
    private readonly Texture2D _texture;
    private static readonly Dictionary<char, string> _glyphs = new()
    {
        ['A'] = "0E,11,11,1F,11,11,11",
        ['B'] = "1E,11,11,1E,11,11,1E",
        ['C'] = "0E,11,10,10,10,11,0E",
        ['D'] = "1E,11,11,11,11,11,1E",
        ['E'] = "1F,10,10,1E,10,10,1F",
        ['F'] = "1F,10,10,1E,10,10,10",
        ['G'] = "0E,11,10,17,11,11,0F",
        ['H'] = "11,11,11,1F,11,11,11",
        ['I'] = "0E,04,04,04,04,04,0E",
        ['J'] = "07,02,02,02,12,12,0C",
        ['K'] = "11,12,14,18,14,12,11",
        ['L'] = "10,10,10,10,10,10,1F",
        ['M'] = "11,1B,15,15,11,11,11",
        ['N'] = "11,19,15,13,11,11,11",
        ['O'] = "0E,11,11,11,11,11,0E",
        ['P'] = "1E,11,11,1E,10,10,10",
        ['Q'] = "0E,11,11,11,15,12,0D",
        ['R'] = "1E,11,11,1E,14,12,11",
        ['S'] = "0F,10,10,0E,01,01,1E",
        ['T'] = "1F,04,04,04,04,04,04",
        ['U'] = "11,11,11,11,11,11,0E",
        ['V'] = "11,11,11,11,11,0A,04",
        ['W'] = "11,11,11,15,15,15,0A",
        ['X'] = "11,11,0A,04,0A,11,11",
        ['Y'] = "11,11,0A,04,04,04,04",
        ['Z'] = "1F,01,02,04,08,10,1F",
        ['0'] = "0E,11,13,15,19,11,0E",
        ['1'] = "04,0C,04,04,04,04,0E",
        ['2'] = "0E,11,01,02,04,08,1F",
        ['3'] = "1E,01,01,0E,01,01,1E",
        ['4'] = "02,06,0A,12,1F,02,02",
        ['5'] = "1F,10,10,1E,01,01,1E",
        ['6'] = "0E,10,10,1E,11,11,0E",
        ['7'] = "1F,01,02,04,08,08,08",
        ['8'] = "0E,11,11,0E,11,11,0E",
        ['9'] = "0E,11,11,0F,01,01,0E",
        ['.'] = "00,00,00,00,00,0C,0C",
        [':'] = "00,0C,0C,00,0C,0C,00",
        ['-'] = "00,00,00,1F,00,00,00",
        ['/'] = "01,01,02,04,08,10,10",
        ['\\'] = "10,10,08,04,02,01,01",
        ['+'] = "00,04,04,1F,04,04,00",
        ['('] = "02,04,08,08,08,04,02",
        [')'] = "08,04,02,02,02,04,08",
        ['['] = "0E,08,08,08,08,08,0E",
        [']'] = "0E,02,02,02,02,02,0E",
        ['>'] = "10,08,04,02,04,08,10",
        ['_'] = "00,00,00,00,00,00,1F",
        ['!'] = "04,04,04,04,04,00,04",
        ['?'] = "0E,11,01,02,04,00,04",
        ['='] = "00,00,1F,00,1F,00,00",
        [','] = "00,00,00,00,0C,0C,08"
    };

    public BitmapFont(GraphicsDevice device)
    {
        const int Width = 16 * 6;
        var pixels = new XnaColor[Width * 8 * 8];
        foreach (var (character, pattern) in _glyphs)
        {
            var rows = pattern.Split(',');
            for (var row = 0; row < 7; row++)
            {
                var bits = Convert.ToInt32(rows[row], 16);
                for (var column = 0; column < 5; column++)
                {
                    if ((bits & (1 << (4 - column))) != 0)
                    {
                        pixels[((character / 16) * 8 + row) * Width + (character % 16) * 6 + column] = XnaColor.White;
                    }
                }
            }
        }
        _texture = new Texture2D(device, Width, 8 * 8);
        _texture.SetData(pixels);
    }

    public void Draw(SpriteBatch batch, string text, Vector2 position, XnaColor color, int scale = 2)
    {
        var origin = position.X;
        foreach (var value in text)
        {
            if (value == '\n') { position.X = origin; position.Y += 10 * scale; continue; }
            var character = char.ToUpperInvariant(value);
            if (character != ' ')
            {
                if (!_glyphs.ContainsKey(character))
                {
                    character = '?';
                }

                var source = new Rectangle((character % 16) * 6, (character / 16) * 8, 5, 7);
                batch.Draw(_texture, position, source, color, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
            }
            position.X += 6 * scale;
        }
    }

    public void Dispose() => _texture.Dispose();
}

