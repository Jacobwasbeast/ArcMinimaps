using System;
using System.Collections.Generic;
using ArcMinimaps.Settings;

namespace ArcMinimaps.Drawing;

internal sealed class MapFrame
{
    private const float ArtSize = 48.0f;
    private const float RingRadius = 37.0f;
    private const float RingMap = 72.0f;

    private static readonly List<MapFrame> s_frames = new()
    {
        new MapFrame { Border = 8, RingBorder = 9, _corner = 13, _art = "frame", _ringArt = "ring" },
        new MapFrame { Border = 4, RingBorder = 5, _corner = 8, _art = "slim", _ringArt = "ringslim" },
        new MapFrame { Border = 2, RingBorder = 3, _corner = 5, _art = "thin", _ringArt = "ringthin" },
    };

    private int _corner;
    private string _art;
    private string _ringArt;

    internal int Border { get; private init; }
    internal int RingBorder { get; private init; }

    internal static MapFrame Of(MapSettings settings, bool small)
    {
        return s_frames[Math.Min(settings.Get(MapOptions.FrameSize) + (small ? 1 : 0), s_frames.Count - 1)];
    }

    internal void Draw(MapPen pen, float x0, float y0, float x1, float y1)
    {
        pen.Nine(_art, ArtSize, _corner, x0, y0, x1, y1);
    }

    internal float RingMiddle(float size) => size * 0.5f * (1 - RingBorder / RingMap);

    internal void DrawRing(MapPen pen, float centreX, float centreY, float size)
    {
        float radius = RingRadius * size / RingMap;
        pen.Picture(_ringArt, centreX - radius, centreY - radius, centreX + radius, centreY + radius);
    }
}
