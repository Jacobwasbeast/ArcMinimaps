using System;
using ArcMinimaps.Land;
using ConsolesForever.Levels;

namespace ArcMinimaps.Drawing;

internal sealed class MapPlotter
{
    private const float Diagonal = 1.4f;
    private const float Far = 99.0f;
    private const float TearDepth = 5.0f;
    private const float HatchDepth = 3.0f;
    private const float InkDepth = 1.2f;
    private const float FadeDepth = 7.0f;
    private const float DeepestTear = 4.6f;
    private const float PlainDepth = TearDepth + DeepestTear + FadeDepth;
    private const float FadeStrength = 0.55f;
    private const int RowsPerCheck = 4;
    private int[] _pixels = Array.Empty<int>();
    private float[] _depths = Array.Empty<float>();
    private MapPicture _target;
    private ILandSource _source;
    private MapTheme _theme;
    private WorldEdge _edge;
    private PlotStyle _style;
    private Pass _pass;
    private float _radius;
    private int _blank;
    private int _row;
    private int _width;
    private int _height;

    private enum Pass
    {
        Colour,
        DepthDown,
        DepthUp,
        Write,
    }

    internal bool Busy => _target != null;

    internal void Begin(MapPicture target, ILandSource source, Level level, MapTheme theme, PlotStyle style,
        float radius = 0, uint blank = 0)
    {
        _target = target;
        _source = source;
        _theme = theme;
        _style = style;
        _radius = radius;
        _blank = (int)blank;
        _edge = new WorldEdge(level, theme, target.Step);
        _width = target.Width;
        _height = target.Height;
        _pass = Pass.Colour;
        _row = 0;
        if (_pixels.Length < _width * _height)
            _pixels = new int[_width * _height];
        if (style == PlotStyle.TornEdge && _depths.Length < _width * _height)
            _depths = new float[_width * _height];
    }

    internal void Cancel()
    {
        _target = null;
    }

    internal void Finish()
    {
        while (Busy)
            Step();
    }

    internal bool Advance(WorkBudget budget)
    {
        while (Busy)
        {
            Step();
            if (_row % RowsPerCheck == 0 && budget.Spent)
                return !Busy;
        }

        return true;
    }

    private void Step()
    {
        switch (_pass)
        {
            case Pass.Colour:
                ColourRow(_row);
                break;
            case Pass.DepthDown:
                MeasureDown(_row);
                break;
            case Pass.DepthUp:
                MeasureUp(_height - 1 - _row);
                break;
            default:
                WriteRow(_row);
                break;
        }

        if (++_row < _height)
            return;
        _row = 0;
        if (_pass == Pass.Write)
        {
            _target.Show();
            _target = null;
            return;
        }

        _pass = _pass == Pass.Colour && _style != PlotStyle.TornEdge ? Pass.Write : _pass + 1;
    }

    private void ColourRow(int y)
    {
        int step = _target.Step;
        int z = _target.OriginZ + y * step;
        int index = y * _width;
        for (int x = 0; x < _width; x++, index++)
        {
            int worldX = _target.OriginX + x * step;
            if (!_edge.Contains(worldX, z))
            {
                _pixels[index] = _edge.Colour(worldX, z);
            }
            else
            {
                ushort land = _source.Get(worldX, z);
                _pixels[index] = land == LandColour.Unexplored ? 0 : LandColour.Unpack(land);
            }

            if (_style == PlotStyle.TornEdge)
                _depths[index] = _pixels[index] == 0 ? 0 : Far;
        }
    }

    private void MeasureDown(int y)
    {
        for (int x = 0; x < _width; x++)
        {
            int index = y * _width + x;
            float depth = _depths[index];
            if (x > 0)
                depth = Math.Min(depth, _depths[index - 1] + 1);
            if (y > 0)
                depth = Math.Min(depth, Above(index - _width, x));
            _depths[index] = depth;
        }
    }

    private void MeasureUp(int y)
    {
        for (int x = _width - 1; x >= 0; x--)
        {
            int index = y * _width + x;
            float depth = _depths[index];
            if (x < _width - 1)
                depth = Math.Min(depth, _depths[index + 1] + 1);
            if (y < _height - 1)
                depth = Math.Min(depth, Above(index + _width, x));
            _depths[index] = depth;
        }
    }

    private float Above(int index, int x)
    {
        float depth = _depths[index] + 1;
        if (x > 0)
            depth = Math.Min(depth, _depths[index - 1] + Diagonal);
        if (x < _width - 1)
            depth = Math.Min(depth, _depths[index + 1] + Diagonal);
        return depth;
    }

    private void WriteRow(int y)
    {
        for (int x = 0; x < _width; x++)
        {
            int colour = _style == PlotStyle.TornEdge ? Torn(x, y)
                : _style == PlotStyle.CaveWalls ? Walled(x, y)
                : _pixels[y * _width + x];
            _target.Set(x, y, _radius > 0 && OutsideRing(x, y) ? 0 : colour == 0 ? _blank : colour);
        }
    }

    private bool OutsideRing(int x, int y)
    {
        float fromCentreX = x - _width * 0.5f;
        float fromCentreY = y - _height * 0.5f;
        return fromCentreX * fromCentreX + fromCentreY * fromCentreY > _radius * _radius;
    }

    private int Walled(int x, int y)
    {
        int index = y * _width + x;
        if (_pixels[index] != 0)
            return _pixels[index];
        bool wall = x > 0 && _pixels[index - 1] != 0 || x < _width - 1 && _pixels[index + 1] != 0 ||
                    y > 0 && _pixels[index - _width] != 0 || y < _height - 1 && _pixels[index + _width] != 0;
        return wall ? (int)_theme.Ink : 0;
    }

    private int Torn(int x, int y)
    {
        int index = y * _width + x;
        int colour = _pixels[index];
        float depth = _depths[index];
        if (depth >= PlainDepth)
            return colour;
        int step = _target.Step;
        int worldX = _target.OriginX + x * step;
        int worldZ = _target.OriginZ + y * step;
        if (!_edge.Contains(worldX, worldZ))
            return colour;
        int sheetX = worldX / step;
        int sheetZ = worldZ / step;
        if (depth == 0)
            return _theme.Sky(sheetX, sheetZ);
        float past = depth - TearDepth - Tear(sheetX, sheetZ);
        if (past < 0)
            return past > -HatchDepth && (x + y & 3) == 0 ? (int)_theme.Hatch : _theme.Sky(sheetX, sheetZ);
        if (past < InkDepth)
            return (int)_theme.Ink;
        return past < FadeDepth ? Mix(colour, (int)_theme.Fade, FadeStrength * (1 - past / FadeDepth)) : colour;
    }

    private static float Tear(double x, double z)
    {
        return (float)(Math.Sin(x * 0.19 + z * 0.07) * 1.9 + Math.Sin(z * 0.23 - x * 0.05) * 1.9 +
                       Math.Sin((x + z) * 0.61) * 0.8);
    }

    private static int Mix(int from, int to, float share)
    {
        return unchecked((int)0xFF000000) | Channel(16) | Channel(8) | Channel(0);

        int Channel(int shift)
        {
            return (int)((from >> shift & 255) * (1 - share) + (to >> shift & 255) * share) << shift;
        }
    }
}
