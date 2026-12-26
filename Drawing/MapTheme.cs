using System.Collections.Generic;
using ArcMinimaps.Settings;

namespace ArcMinimaps.Drawing;

internal sealed class MapTheme
{
    private static readonly List<MapTheme> s_themes = new()
    {
        new MapTheme
        {
            ArtSuffix = "",
            Sheet = 0xFFDDC79C,
            Page = 0xFFE4CD9C,
            Ink = 0xFF5A4128,
            Text = 0xFF3A2613,
            SoftText = 0xFF7A5C38,
            Alert = 0xFFA02B1C,
            Label = 0xFFE6CFA0,
            Highlight = 0xFFFFF0C8,
            ScaleBack = 0xB0E6CFA0,
            ScaleLight = 0xFFF3E2BC,
            Dashes = 0x905A4128,
            Hatch = 0x70705030,
            Fade = 0xFFB49362,
            Beyond = 0xFFBFA677,
            BeyondStripe = 0xFFA98E60,
        },
        new MapTheme
        {
            ArtSuffix = "_star",
            Stars = true,
            Sheet = 0xFF141832,
            Page = 0xFF1A1F3D,
            Ink = 0xFF8B9AD0,
            Text = 0xFFE6EDFF,
            SoftText = 0xFF9FAEDC,
            Alert = 0xFFFF7A6B,
            Label = 0xFF20264A,
            Highlight = 0xFF36407A,
            ScaleBack = 0xB0141832,
            ScaleLight = 0xFFE6EDFF,
            Dashes = 0x908B9AD0,
            Hatch = 0x506F7FC0,
            Fade = 0xFF3A4886,
            Beyond = 0xFF090B18,
            BeyondStripe = 0xFF1C2142,
        },
    };

    internal string ArtSuffix { get; private init; }
    internal bool Stars { get; private init; }
    internal uint Sheet { get; private init; }
    internal uint Page { get; private init; }
    internal uint Ink { get; private init; }
    internal uint Text { get; private init; }
    internal uint SoftText { get; private init; }
    internal uint Alert { get; private init; }
    internal uint Label { get; private init; }
    internal uint Highlight { get; private init; }
    internal uint ScaleBack { get; private init; }
    internal uint ScaleLight { get; private init; }
    internal uint Dashes { get; private init; }
    internal uint Hatch { get; private init; }
    internal uint Fade { get; private init; }
    internal uint Beyond { get; private init; }
    internal uint BeyondStripe { get; private init; }

    internal static MapTheme Of(MapSettings settings) => s_themes[settings.Get(MapOptions.Theme)];

    internal int Sky(int x, int z)
    {
        if (!Stars)
            return 0;
        uint hash = unchecked((uint)(x * 374761393 + z * 668265263));
        hash = unchecked((hash ^ hash >> 13) * 1274126177);
        uint pick = (hash ^ hash >> 16) % 900;
        return pick == 0 ? unchecked((int)0xFFE6EDFF)
            : pick < 4 ? unchecked((int)0xFF7F8FD0)
            : pick < 9 ? unchecked((int)0xFF3C4678) : 0;
    }
}
