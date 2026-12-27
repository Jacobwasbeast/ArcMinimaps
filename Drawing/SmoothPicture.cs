using System;
using ConsolesForever.Client.Gui.Components;

namespace ArcMinimaps.Drawing;

internal sealed class SmoothPicture
{
    internal const int LargestScale = 8;
    private const int Margin = 1;
    private const uint Rgb = 0x00FFFFFF;
    private const uint White = 0xFFFFFFFF;
    private readonly MenuTexture _texture = new();
    private readonly float _spread;

    internal SmoothPicture(MenuPixels source, int scale)
    {
        int width = source.Width * scale;
        int height = source.Height * scale;
        var pixels = new MenuPixels { Width = width + Margin * 2, Height = height + Margin * 2 };
        for (int y = -Margin; y < height + Margin; y++)
        {
            for (int x = -Margin; x < width + Margin; x++)
            {
                int column = Math.Clamp(x, 0, width - 1) / scale;
                int row = Math.Clamp(y, 0, height - 1) / scale;
                uint colour = source.Argb[row * source.Width + column];
                if (colour >> 24 == 0)
                    colour = Beside(source, column, row);
                else if (x < 0 || y < 0 || x >= width || y >= height)
                    colour &= Rgb;
                pixels.Argb.Add(colour);
            }
        }

        _spread = (float)pixels.Width / width;
        _texture.Upload(pixels, true, false);
    }

    internal static int ScaleFor(MenuPainter painter, float size, int texels)
    {
        return Math.Clamp((int)MathF.Round(size / painter.Pixel / texels), 1, LargestScale);
    }

    internal void Draw(MenuPainter painter, float x, float y, float size)
    {
        float half = size * 0.5f * _spread;
        painter.Image(_texture, x - half, y - half, x + half, y + half, 0, 0, 1, 1, White);
    }

    internal void Release()
    {
        _texture.Release();
    }

    private static uint Beside(MenuPixels source, int column, int row)
    {
        for (int y = Math.Max(0, row - 1); y <= Math.Min(source.Height - 1, row + 1); y++)
        {
            for (int x = Math.Max(0, column - 1); x <= Math.Min(source.Width - 1, column + 1); x++)
            {
                uint colour = source.Argb[y * source.Width + x];
                if (colour >> 24 != 0)
                    return colour & Rgb;
            }
        }

        return 0;
    }
}
