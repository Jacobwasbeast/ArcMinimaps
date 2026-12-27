using System;
using System.Globalization;
using ArcMinimaps.Waypoints;
using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Client.Renderer.State;

namespace ArcMinimaps.Drawing;

internal sealed class MapPen
{
    private const uint White = 0xFFFFFFFF;
    private const uint Shadow = 0x50000000;
    private const float TexelInset = 0.06f;
    private const int FirstBanner = 10;
    private const int DeathIcon = 26;
    private const int IconsAcross = 16;
    private const int KilometresFrom = 10000;

    internal MapPen(MenuPainter painter, MapTheme theme)
    {
        Painter = painter;
        Theme = theme;
    }

    internal MenuPainter Painter { get; }
    internal MapTheme Theme { get; }

    internal static string Distance(double blocks)
    {
        return blocks < KilometresFrom
            ? ((int)blocks).ToString(CultureInfo.InvariantCulture) + " m"
            : ((int)(blocks / 1000)).ToString("N0", CultureInfo.InvariantCulture) + " km";
    }

    internal void Picture(string name, float x0, float y0, float x1, float y1)
    {
        MenuTexture art = MapArt.Get(name, Theme);
        if (art.Ready())
            Painter.Image(art, x0, y0, x1, y1, 0, 0, 1, 1, White);
    }

    internal void Nine(string name, float size, float edge, float x0, float y0, float x1, float y1)
    {
        MenuTexture art = MapArt.Get(name, Theme);
        if (!art.Ready())
            return;
        Piece(art, size, x0, y0, edge, edge, 0, 0);
        Piece(art, size, x1 - edge, y0, edge, edge, size - edge, 0);
        Piece(art, size, x0, y1 - edge, edge, edge, 0, size - edge);
        Piece(art, size, x1 - edge, y1 - edge, edge, edge, size - edge, size - edge);
        float run = size - 2 * edge;
        for (float x = x0 + edge; x < x1 - edge; x += run)
        {
            float width = Math.Min(run, x1 - edge - x);
            Piece(art, size, x, y0, width, edge, edge, 0);
            Piece(art, size, x, y1 - edge, width, edge, edge, size - edge);
        }

        for (float y = y0 + edge; y < y1 - edge; y += run)
        {
            float height = Math.Min(run, y1 - edge - y);
            Piece(art, size, x0, y, edge, height, 0, edge);
            Piece(art, size, x1 - edge, y, edge, height, size - edge, edge);
        }
    }

    internal void Shade(float x0, float y0, float x1, float y1)
    {
        Painter.Rect(x0, y0, x1, y1, Shadow);
    }

    internal void Marker(Waypoint waypoint, float x, float y, float size)
    {
        Icon(IconOf(waypoint), x, y, size);
    }

    internal void MovingMarker(Waypoint waypoint, float x, float y, float size)
    {
        MapArt.Icon(IconOf(waypoint))?.Draw(Painter, x, y, size);
    }

    internal void Banner(int colour, float x, float y, float size)
    {
        Icon(FirstBanner + colour, x, y, size);
    }

    internal void Pointer(float x, float y, float size, float yaw)
    {
        MovingPicture pointer = MapArt.Pointer(Theme);
        if (pointer == null)
            return;
        Turn(x, y, yaw + 180);
        pointer.Draw(Painter, 0, 0, size);
        GlStateManager.PopMatrix();
    }

    internal void Dial(float x, float y, float size, float turn)
    {
        float half = size / 2;
        Picture("dial", x - half, y - half, x + half, y + half);
        Turn(x, y, turn);
        Picture("needle", -half, -half, half, half);
        GlStateManager.PopMatrix();
    }

    internal float TagWidth(string first, string second)
    {
        return Math.Max(Painter.Width(first), second == null ? 0 : Painter.Width(second)) + 7;
    }

    internal void Tag(string first, string second, float centreX, float y, bool strong)
    {
        float width = TagWidth(first, second);
        int height = second == null ? 11 : 20;
        float x0 = MathF.Round(centreX - width / 2);
        float x1 = x0 + width;
        Shade(x0 + 1, y + 1, x1 + 1, y + height + 1);
        Painter.Rect(x0, y + 1, x1, y + height - 1, Theme.Ink);
        Painter.Rect(x0 + 1, y, x1 - 1, y + height, Theme.Ink);
        Painter.Rect(x0 + 1, y + 1, x1 - 1, y + height - 1, strong ? Theme.Highlight : Theme.Label);
        Line(first, y + 2, Theme.Text);
        if (second != null)
            Line(second, y + 11, Theme.SoftText);

        void Line(string text, float top, uint colour)
        {
            int left = (int)(x0 + (width + 1 - Painter.Width(text)) / 2);
            Painter.Text(text, left, (int)top, colour, false);
        }
    }

    private static int IconOf(Waypoint waypoint) => waypoint.Death ? DeathIcon : FirstBanner + waypoint.Colour;

    private static void Turn(float x, float y, float turn)
    {
        GlStateManager.PushMatrix();
        GlStateManager.Translatef(x, y, 0);
        GlStateManager.Rotatef(turn, 0, 0, 1);
    }

    private void Piece(MenuTexture art, float size, float x, float y, float width, float height, float u, float v)
    {
        Painter.Image(art, x, y, x + width, y + height, (u + TexelInset) / size, (v + TexelInset) / size,
            (u + width - TexelInset) / size, (v + height - TexelInset) / size, White);
    }

    private void Icon(int icon, float x, float y, float size)
    {
        MenuTexture icons = MapArt.Icons;
        if (!icons.Ready())
            return;
        const float cell = 1.0f / IconsAcross;
        float u = icon % IconsAcross * cell;
        float v = icon / IconsAcross * cell;
        float half = size / 2;
        Painter.Image(icons, x - half, y - half, x + half, y + half, u, v, u + cell, v + cell, White);
    }
}
