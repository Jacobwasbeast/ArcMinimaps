using System;
using System.Collections.Generic;
using ArcMinimaps.Land;
using ConsolesForever.Levels;

namespace ArcMinimaps.Drawing;

internal sealed class MapViewport
{
    private const int FitRoom = 10;
    private const int FarthestEndless = 8;
    private const int FarthestEndlessSlow = 4;
    private const int EdgeRoomSmall = 12;
    private const int EdgeRoomLeft = 58;
    private const int EdgeRoomTop = 34;
    private const int EdgeRoomRight = 72;
    private const int EdgeRoomBottom = 54;
    private readonly List<int> _steps = new();
    private int _zoom;

    internal double CentreX { get; private set; }
    internal double CentreZ { get; private set; }
    internal float Left { get; private set; }
    internal float Top { get; private set; }
    internal int Width { get; private set; }
    internal int Height { get; private set; }
    internal int OriginX { get; private set; }
    internal int OriginZ { get; private set; }
    internal int Step => _steps.Count == 0 ? 1 : _steps[_zoom];
    internal bool CanZoomIn => _zoom > 0;
    internal bool CanZoomOut => _zoom < _steps.Count - 1;

    internal void Look(double x, double z)
    {
        CentreX = x;
        CentreZ = z;
    }

    internal void Move(float across, float down)
    {
        CentreX += across * Step;
        CentreZ += down * Step;
    }

    internal void Zoom(int change)
    {
        _zoom = Math.Clamp(_zoom + change, 0, Math.Max(0, _steps.Count - 1));
    }

    internal void Fit(Level level, float left, float top, int width, int height, bool small)
    {
        Left = left;
        Top = top;
        int half = WorldEdge.HalfOf(level.Dimension);
        if (width != Width || height != Height || _steps.Count == 0)
        {
            Width = width;
            Height = height;
            FindSteps(half, level.Dimension.IsInfinite());
        }

        CentreX = Keep(CentreX, width, half, small ? EdgeRoomSmall : EdgeRoomLeft,
            small ? EdgeRoomSmall : EdgeRoomRight);
        CentreZ = Keep(CentreZ, height, half, small ? EdgeRoomSmall : EdgeRoomTop,
            small ? EdgeRoomSmall : EdgeRoomBottom);
        OriginX = Snap(CentreX) - width / 2 * Step;
        OriginZ = Snap(CentreZ) - height / 2 * Step;
    }

    internal float X(double worldX) => Left + (float)((worldX - OriginX) / Step);

    internal float Y(double worldZ) => Top + (float)((worldZ - OriginZ) / Step);

    internal bool Contains(float x, float y) => x >= Left && x < Left + Width && y >= Top && y < Top + Height;

    private void FindSteps(int half, bool endless)
    {
        int farthest = endless
            ? WorkBudget.SlowDevice ? FarthestEndlessSlow : FarthestEndless
            : Math.Max(1, (half * 2 + Math.Min(Width, Height) - FitRoom - 1) / (Math.Min(Width, Height) - FitRoom));
        _steps.Clear();
        for (int step = 1; step < farthest; step *= 2)
            _steps.Add(step);
        _steps.Add(farthest);
        _zoom = Math.Min(_zoom, _steps.Count - 1);
    }

    private double Keep(double at, int span, int half, int roomBefore, int roomAfter)
    {
        double reach = span * Step * 0.5;
        if (reach >= half)
            return 0;
        return Math.Clamp(at, Math.Min(0, reach - half - roomBefore * Step),
            Math.Max(0, half + roomAfter * Step - reach));
    }

    private int Snap(double at) => (int)Math.Floor(at / Step) * Step;
}
