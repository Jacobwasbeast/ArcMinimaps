using System;
using System.Collections.Generic;
using ConsolesForever.Client.Gui.Components;

namespace ArcMinimaps.Drawing;

internal sealed class FaceBadge
{
    private const int Texels = 8;
    private readonly Dictionary<int, SmoothPicture> _pictures = new();
    private readonly MenuPixels _face;
    private readonly uint _edge;
    private readonly uint _behind;

    internal FaceBadge(MenuPixels face, uint edge, uint behind)
    {
        _face = face;
        _edge = edge;
        _behind = behind;
    }

    internal void Draw(MenuPainter painter, float x, float y, int size)
    {
        int scale = SmoothPicture.ScaleFor(painter, size, Texels);
        int inner = Texels * scale;
        int border = Math.Max(1, (inner + size / 2) / size);
        int key = size * (SmoothPicture.LargestScale + 1) + scale;
        if (!_pictures.TryGetValue(key, out SmoothPicture picture))
        {
            picture = new SmoothPicture(Compose(scale, inner, border), 1);
            _pictures.Add(key, picture);
        }

        picture.Draw(painter, x, y, size * (inner + border * 2.0f) / inner);
    }

    internal void Release()
    {
        foreach (SmoothPicture picture in _pictures.Values)
            picture.Release();
        _pictures.Clear();
    }

    private MenuPixels Compose(int scale, int inner, int border)
    {
        int width = inner + border * 2;
        var pixels = new MenuPixels { Width = width, Height = width };
        for (int y = -border; y < inner + border; y++)
        {
            for (int x = -border; x < inner + border; x++)
            {
                bool beside = x < 0 || x >= inner;
                bool above = y < 0 || y >= inner;
                pixels.Argb.Add(beside && above ? 0 : beside || above ? _edge : Inside(x / scale, y / scale));
            }
        }

        return pixels;
    }

    private uint Inside(int x, int y)
    {
        uint colour = _face == null ? 0 : _face.Argb[y * Texels + x];
        return colour >> 24 == 0 ? _behind : colour;
    }
}
