using System;

namespace ArcMinimaps.Drawing;

internal readonly struct PixelBlend
{
    internal const int Count = 4;
    private const uint Rgb = 0x00FFFFFF;
    private readonly float _x;
    private readonly float _y;
    private readonly float _pixel;
    private readonly float _right;
    private readonly float _lower;

    internal PixelBlend(float x, float y, float pixel)
    {
        float column = MathF.Floor(x / pixel);
        float row = MathF.Floor(y / pixel);
        _pixel = pixel;
        _x = column * pixel;
        _y = row * pixel;
        _right = x / pixel - column;
        _lower = y / pixel - row;
    }

    internal float X(int index) => _x + (index & 1) * _pixel;

    internal float Y(int index) => _y + (index >> 1) * _pixel;

    internal uint Tint(int index)
    {
        float total = 0;
        for (int i = 0; i <= index; i++)
            total += Share(i);
        return total <= 0 ? 0 : (uint)MathF.Round(Share(index) / total * 255) << 24 | Rgb;
    }

    private float Share(int index)
    {
        return ((index & 1) == 0 ? 1 - _right : _right) * (index >> 1 == 0 ? 1 - _lower : _lower);
    }
}
