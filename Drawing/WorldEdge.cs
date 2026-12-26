using System;
using System.Globalization;
using ConsolesForever.Levels;
using ConsolesForever.Levels.Dimensions;
using ConsolesForever.Util.Text;

namespace ArcMinimaps.Drawing;

internal readonly struct WorldEdge
{
    private const int RulerPixels = 4;
    private const int SegmentBlocks = 16;
    private const int LeastSegmentPixels = 8;
    private const int StripeGap = 6;
    private readonly int _step;
    private readonly int _segment;
    private readonly MapTheme _theme;

    internal WorldEdge(Level level, MapTheme theme, int step)
    {
        Half = HalfOf(level.Dimension);
        _theme = theme;
        _step = step;
        _segment = step == 1
            ? SegmentBlocks
            : SegmentBlocks * ((step * LeastSegmentPixels + SegmentBlocks - 1) / SegmentBlocks + 1);
    }

    internal int Half { get; }

    internal static int HalfOf(Dimension dimension)
    {
        return dimension.IsInfinite() ? Dimension.InfiniteBlockExtent : dimension.GetXZSize() * 8;
    }

    internal static string SizeName(Level level)
    {
        DimensionType type = level.Dimension.GetDimensionType();
        if (type.Id != 0)
            return type.Name;
        int blocks = HalfOf(level.Dimension) * 2;
        for (int i = 0; i < WorldSizeInfo.Count; i++)
        {
            WorldSizeInfo size = WorldSizeInfo.Get(i);
            if (level.Dimension.IsInfinite() ? size.Infinite : !size.Infinite && size.Blocks == blocks)
                return L10N.GetString(size.Name);
        }

        return type.Name;
    }

    internal static string SizeText(Level level)
    {
        if (level.Dimension.IsInfinite())
            return null;
        string blocks = (HalfOf(level.Dimension) * 2).ToString(CultureInfo.InvariantCulture);
        return blocks + " x " + blocks;
    }

    internal bool Contains(int x, int z) => x >= -Half && x < Half && z >= -Half && z < Half;

    internal int Colour(int x, int z, int pixelX, int pixelY)
    {
        bool sideways = x < -Half || x >= Half;
        bool upright = z < -Half || z >= Half;
        int distance = (Math.Max(Outside(x), Outside(z)) + _step - 1) / _step;
        if (distance > RulerPixels)
            return (int)((pixelX + pixelY) % StripeGap == 0 ? _theme.BeyondStripe : _theme.Beyond);
        if (distance is 1 or RulerPixels || sideways && upright)
            return (int)_theme.Ink;
        long segment = (long)Math.Floor((sideways ? z : x) / (double)_segment);
        return (int)((segment & 1) == 0 ? _theme.Ink : _theme.Highlight);
    }

    private int Outside(int at) => at < -Half ? -Half - at : at >= Half ? at - Half + 1 : 0;
}
