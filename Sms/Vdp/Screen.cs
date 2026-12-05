namespace Sms;

public class Screen
{
    public int Width { get; }
    public int Height { get; }
    private readonly Color[] _data;
    public bool Disabled { get; set; }

    public Screen(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException();
        }

        Width = width;
        Height = height;
        _data = new Color[checked(width * height)];
    }

    public Color this[int x, int y]
    {
        get => _data[GetIndex(x, y)];
        set => _data[GetIndex(x, y)] = value;
    }

    private int GetIndex(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            throw new IndexOutOfRangeException();
        }

        return y * Width + x;
    }

    public void Clear(Color color) => Array.Fill(_data, color);
    public void ClearLine(int y, Color color) => Array.Fill(_data, color, y * Width, Width);
}
