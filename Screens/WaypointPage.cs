using System;
using System.Collections.Generic;
using ArcMinimaps.Drawing;
using ArcMinimaps.Waypoints;
using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Client.Players;
using ConsolesForever.Util.Text;

namespace ArcMinimaps.Screens;

internal sealed class WaypointPage
{
    private const int PictureBlocks = 40;
    private const int PicturesKept = 24;
    private const int RefreshFrames = 30;
    private const uint White = 0xFFFFFFFF;
    private readonly Dictionary<Waypoint, MapPicture> _pictures = new();
    private readonly MapPlotter _plotter = new();
    private MapTheme _theme;
    private float _left;
    private float _top;
    private float _right;
    private float _bottom;
    private float _rowsTop;
    private float _rowHeight = 1;
    private int _first;
    private int _shown = 1;
    private int _count;
    private int _reveal = -1;
    private int _frames;
    private int _refreshed;

    internal void Release()
    {
        foreach (MapPicture picture in _pictures.Values)
            picture.Release();
        _pictures.Clear();
    }

    internal bool Contains(float x, float y) => x >= _left && x < _right && y >= _top && y < _bottom;

    internal int RowAt(float x, float y)
    {
        if (!Contains(x, y) || y < _rowsTop)
            return -1;
        int row = (int)((y - _rowsTop) / _rowHeight);
        return row < _shown && _first + row < _count ? _first + row : -1;
    }

    internal void Scroll(int rows)
    {
        _first = Math.Clamp(_first + rows, 0, Math.Max(0, _count - _shown));
    }

    internal void Reveal(int row)
    {
        _reveal = row;
    }

    internal void Draw(MapPen pen, MapFrame frame, LocalPlayer player, MapSession session, List<Waypoint> waypoints,
        int focus, float left, float top, float right, float bottom, bool small, bool cramped)
    {
        MenuPainter painter = pen.Painter;
        _left = left;
        _top = top;
        _right = right;
        _bottom = bottom;
        _count = waypoints.Count;
        if (_theme != pen.Theme)
        {
            Release();
            _theme = pen.Theme;
        }

        float edge = frame.Border + 1;
        pen.Shade(left + 3, bottom, right - 1, bottom + 2);
        painter.Rect(left + 1, top + 1, right - 1, bottom - 1, pen.Theme.Page);
        float titleTop = top + edge + (small ? 2 : 5);
        DrawTitle(pen, left + edge, right - edge, titleTop);
        float x0 = left + edge + (small ? 0 : 1);
        float x1 = right - edge - (small ? 0 : 1);
        _rowsTop = titleTop + (small ? 11 : 15);
        float room = bottom - edge - _rowsTop;
        float middle = (left + right) / 2;
        if (_count == 0)
        {
            DrawEmpty(pen, x0 + 4, x1 - 4, _rowsTop + 6, middle);
            frame.Draw(pen, left, top, right, bottom);
            return;
        }

        _rowHeight = cramped ? 25 : small ? 31 : 41;
        _shown = Math.Max(1, (int)(room / _rowHeight));
        if (_count > _shown)
            _rowHeight = (room - 6) / _shown;
        if (_reveal >= 0)
        {
            _first = Math.Clamp(_first, _reveal - _shown + 1, _reveal);
            _reveal = -1;
        }

        Scroll(0);
        RefreshOne(player, session, waypoints);
        for (int row = 0; row < _shown && _first + row < _count; row++)
        {
            int index = _first + row;
            bool dashes = row + 1 < _shown && index + 1 < _count && index + 1 != focus;
            DrawRow(pen, player, session, waypoints[index], index == focus, dashes, x0, x1,
                _rowsTop + row * _rowHeight, small);
        }

        if (_first + _shown < _count)
            DrawArrow(pen, middle, bottom - edge - 5, 1);
        if (_first > 0)
            DrawArrow(pen, middle, _rowsTop - 1, -1);
        frame.Draw(pen, left, top, right, bottom);
    }

    private static void DrawTitle(MapPen pen, float left, float right, float y)
    {
        string title = L10N.GetString("gui.arcminimaps.waypoints");
        float half = pen.Painter.Width(title) / 2.0f;
        float middle = (left + right) / 2;
        pen.Painter.Text(title, (int)(middle - half), (int)y, pen.Theme.Text, false);
        Flourish(pen, left + 5, middle - half - 7, y + 4);
        Flourish(pen, middle + half + 6, right - 5, y + 4);
    }

    private static void Flourish(MapPen pen, float x0, float x1, float y)
    {
        if (x1 - x0 < 6)
            return;
        MenuPainter painter = pen.Painter;
        painter.Rect(x0, y, x1, y + 1, pen.Theme.Ink);
        for (int end = 0; end < 2; end++)
        {
            float x = end == 0 ? x0 : x1;
            painter.Rect(x - 1, y - 1, x + 1, y + 2, pen.Theme.Ink);
            painter.Rect(x - 2, y, x + 2, y + 1, pen.Theme.Ink);
        }
    }

    private static void DrawEmpty(MapPen pen, float left, float right, float y, float middle)
    {
        foreach (string line in pen.Painter.Wrap(L10N.GetString("gui.arcminimaps.empty"), (int)(right - left)))
        {
            pen.Painter.Text(line, (int)(middle - pen.Painter.Width(line) / 2.0f), (int)y, pen.Theme.SoftText, false);
            y += 10;
        }
    }

    private static void DrawArrow(MapPen pen, float x, float y, int down)
    {
        for (int i = 0; i < 4; i++)
            pen.Painter.Rect(x - 4 + i, y + i * down, x + 4 - i, y + i * down + 1, pen.Theme.Ink);
    }

    private void DrawRow(MapPen pen, LocalPlayer player, MapSession session, Waypoint waypoint, bool focused,
        bool dashes, float x0, float x1, float y, bool small)
    {
        MenuPainter painter = pen.Painter;
        float bottom = y + _rowHeight - 1;
        if (focused)
        {
            pen.Nine("select", 30, 7, x0, y, x1, bottom);
            painter.Rect(x0 + 7, y + 7, x1 - 7, bottom - 7, pen.Theme.Highlight);
        }
        else if (dashes)
        {
            for (float x = x0 + 5; x < x1 - 6; x += 6)
                painter.Rect(x, bottom, x + 3, bottom + 1, pen.Theme.Dashes);
        }

        float size = MathF.Floor(_rowHeight - (small ? 9 : 13));
        float pictureX = x0 + (small ? 5 : 6);
        float pictureY = MathF.Round(y + (_rowHeight - 1 - size) / 2);
        painter.Rect(pictureX - 1, pictureY - 1, pictureX + size + 1, pictureY + size + 1, pen.Theme.Ink);
        painter.Rect(pictureX, pictureY, pictureX + size, pictureY + size, pen.Theme.Sheet);
        painter.Image(Picture(waypoint, player, session).TextureId, pictureX, pictureY, pictureX + size,
            pictureY + size, 0, 0, 1, 1, White);
        pen.Marker(waypoint, pictureX + size / 2, pictureY + size / 2, small ? 11 : 16.5f);

        double offsetX = waypoint.X + 0.5 - player.X;
        double offsetZ = waypoint.Z + 0.5 - player.Z;
        float dial = small ? 13 : 17;
        float dialX = x1 - dial / 2 - (small ? 4 : 7);
        int textX = (int)(pictureX + size + (small ? 5 : 7));
        int textY = (int)(y + (_rowHeight - 1) / 2 - 9);
        int room = (int)(dialX - dial / 2 - 2) - textX;
        string name = painter.Width(waypoint.Name) > room ? painter.Trim(waypoint.Name, room) : waypoint.Name;
        painter.Text(name, textX, textY, waypoint.Death ? pen.Theme.Alert : pen.Theme.Text, false);
        painter.Text(MapPen.Distance(Math.Sqrt(offsetX * offsetX + offsetZ * offsetZ)), textX, textY + 10,
            pen.Theme.SoftText, false);
        pen.Dial(dialX, y + (_rowHeight - 1) / 2, dial, (float)(Math.Atan2(offsetX, -offsetZ) * 180 / Math.PI));
    }

    private MapPicture Picture(Waypoint waypoint, LocalPlayer player, MapSession session)
    {
        if (_pictures.TryGetValue(waypoint, out MapPicture picture))
            return picture;
        if (_pictures.Count >= PicturesKept)
            Release();
        picture = new MapPicture(PictureBlocks, PictureBlocks)
        {
            OriginX = waypoint.X - PictureBlocks / 2,
            OriginZ = waypoint.Z - PictureBlocks / 2,
        };
        Paint(picture, player, session);
        _pictures.Add(waypoint, picture);
        return picture;
    }

    private void RefreshOne(LocalPlayer player, MapSession session, List<Waypoint> waypoints)
    {
        if (++_frames % RefreshFrames != 0)
            return;
        Waypoint waypoint = waypoints[_first + _refreshed++ % Math.Min(_shown, _count - _first)];
        if (_pictures.TryGetValue(waypoint, out MapPicture picture))
            Paint(picture, player, session);
    }

    private void Paint(MapPicture picture, LocalPlayer player, MapSession session)
    {
        _plotter.Begin(picture, session.Land(player.Level), player.Level, _theme, PlotStyle.Plain);
        _plotter.Finish();
    }
}
