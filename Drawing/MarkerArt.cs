using ArcMinimaps.Waypoints;
using ConsolesForever.Client.Gui.Components;

namespace ArcMinimaps.Drawing;

internal static class MarkerArt
{
    private const string Sheet = "arcminimaps/textures/gui/markers.png";
    private const uint Opaque = 0xFF000000;
    private const uint White = 0xFFFFFF;
    private const uint Black = 0;
    private const uint LightestFrom = 200;
    private const uint DarkestBelow = 128;
    private const float Lighten = 0.42f;
    private const float Darken = 0.34f;
    private static readonly MarkerPicture[] s_pictures =
        new MarkerPicture[(WaypointIcons.Count + 1) * WaypointColours.Count];
    private static MenuPixels s_sheet;

    internal static MarkerPicture Get(int icon, int colour)
    {
        return s_pictures[icon * WaypointColours.Count + colour] ??= new MarkerPicture(Dye(icon, colour));
    }

    internal static void Release()
    {
        for (int i = 0; i < s_pictures.Length; i++)
        {
            s_pictures[i]?.Release();
            s_pictures[i] = null;
        }

        s_sheet = null;
    }

    private static MenuPixels Dye(int icon, int colour)
    {
        const int texels = MarkerPicture.Texels;
        MenuPixels sheet = s_sheet ??= LoadSheet();
        uint plain = Opaque | WaypointColours.Icon(colour);
        uint light = Opaque | Mix(plain, White, Lighten);
        uint dark = Opaque | Mix(plain, Black, Darken);
        var pixels = new MenuPixels { Width = texels, Height = texels };
        for (int y = 0; y < texels; y++)
        {
            for (int x = 0; x < texels; x++)
            {
                int at = y * sheet.Width + icon * texels + x;
                uint shade = sheet.Argb[at + texels * sheet.Width];
                uint level = shade & 255;
                pixels.Argb.Add(shade >> 24 == 0 ? sheet.Argb[at] :
                    level >= LightestFrom ? light :
                    level < DarkestBelow ? dark : plain);
            }
        }

        return pixels;
    }

    private static MenuPixels LoadSheet()
    {
        const int width = MarkerPicture.Texels;
        var sheet = new MenuPixels();
        if (UIMenuArt.MenuLoadJavaImage(Sheet, sheet) && sheet.Width == width * (WaypointIcons.Count + 1) &&
            sheet.Height == width * 2)
            return sheet;
        sheet = new MenuPixels { Width = width * (WaypointIcons.Count + 1), Height = width * 2 };
        for (int i = 0; i < sheet.Width * sheet.Height; i++)
            sheet.Argb.Add(0);
        return sheet;
    }

    private static uint Mix(uint from, uint to, float share)
    {
        uint mixed = 0;
        for (int shift = 0; shift < 24; shift += 8)
        {
            uint start = from >> shift & 255;
            uint end = to >> shift & 255;
            mixed |= (uint)(start * (1 - share) + end * share + 0.5f) << shift;
        }

        return mixed;
    }
}
