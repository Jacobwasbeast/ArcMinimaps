using System;
using ConsolesForever.Client.Gui.Components;

namespace ArcMinimaps.Drawing;

internal sealed class MarkerPicture
{
    internal const int Texels = 11;
    private const uint White = 0xFFFFFFFF;
    private readonly MenuPixels _pixels;
    private readonly MovingPicture _moving;
    private readonly MenuTexture _still = new();

    internal MarkerPicture(MenuPixels pixels)
    {
        _pixels = pixels;
        _moving = new MovingPicture(pixels);
    }

    internal void DrawMoving(MenuPainter painter, float x, float y, float size)
    {
        _moving.Draw(painter, x, y, WholePixels(painter, size));
    }

    internal void DrawStill(MenuPainter painter, float x, float y, float size)
    {
        if (!_still.Ready())
            _still.Upload(_pixels, false, false);
        size = WholePixels(painter, size);
        float left = MathF.Round((x - size / 2) / painter.Pixel) * painter.Pixel;
        float top = MathF.Round((y - size / 2) / painter.Pixel) * painter.Pixel;
        painter.Image(_still, left, top, left + size, top + size, 0, 0, 1, 1, White);
    }

    internal void Release()
    {
        _moving.Release();
        _still.Release();
    }

    private static float WholePixels(MenuPainter painter, float size)
    {
        float least = Texels * painter.Pixel;
        return least * Math.Max(1, MathF.Round(size / least));
    }
}
