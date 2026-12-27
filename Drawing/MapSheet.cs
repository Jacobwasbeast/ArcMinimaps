using System;
using ArcMinimaps.Land;
using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Levels;

namespace ArcMinimaps.Drawing;

internal sealed class MapSheet
{
    private const int Margin = 48;
    private const int MarginSlow = 24;
    private const int RefreshFrames = 120;
    private const int BudgetMicroseconds = 4000;
    private const int EmptyBudgetMicroseconds = 14000;
    private const uint White = 0xFFFFFFFF;
    private readonly MapPlotter _plotter = new();
    private MapPicture _shown;
    private MapPicture _drawing;
    private MapTheme _shownTheme;
    private MapTheme _drawingTheme;
    private ILandSource _source;
    private int _changes;
    private int _age;

    internal void Update(ILandSource source, Level level, MapTheme theme, int left, int top, int width, int height,
        int step)
    {
        _age++;
        bool moved = source != _source;
        _source = source;
        if (_plotter.Busy && (moved || _drawingTheme != theme || _drawing.Step != step))
            _plotter.Cancel();
        bool empty = _shown == null || !Covers(_shown, left, top, width, height, _shown.Step);
        if (!_plotter.Busy)
        {
            int margin = _shown == null ? 0 : WorkBudget.SlowDevice ? MarginSlow : Margin;
            bool current = !moved && _shown != null && _shownTheme == theme &&
                           _shown.Width == width + margin * 2 && Covers(_shown, left, top, width, height, step) &&
                           (_changes == source.Changes || _age < RefreshFrames);
            if (current)
                return;
            Begin(source, level, theme, left, top, width, height, step, margin);
        }

        if (!_plotter.Advance(WorkBudget.Start(empty ? EmptyBudgetMicroseconds : BudgetMicroseconds)))
            return;
        (_shown, _drawing) = (_drawing, _shown);
        _shownTheme = theme;
    }

    internal void Draw(MenuPainter painter, float x0, float y0, int width, int height, int left, int top, int step)
    {
        if (_shown == null || !_shown.Ready)
            return;
        float scale = (float)_shown.Step / step;
        float pictureX = x0 + (_shown.OriginX - left) / (float)step;
        float pictureY = y0 + (_shown.OriginZ - top) / (float)step;
        float pictureWidth = _shown.Width * scale;
        float pictureHeight = _shown.Height * scale;
        float drawX0 = Math.Max(x0, pictureX);
        float drawY0 = Math.Max(y0, pictureY);
        float drawX1 = Math.Min(x0 + width, pictureX + pictureWidth);
        float drawY1 = Math.Min(y0 + height, pictureY + pictureHeight);
        if (drawX1 <= drawX0 || drawY1 <= drawY0)
            return;
        painter.Image(_shown.TextureId, drawX0, drawY0, drawX1, drawY1, (drawX0 - pictureX) / pictureWidth,
            (drawY0 - pictureY) / pictureHeight, (drawX1 - pictureX) / pictureWidth,
            (drawY1 - pictureY) / pictureHeight, White);
    }

    internal void Release()
    {
        _plotter.Cancel();
        _shown?.Release();
        _drawing?.Release();
        _shown = _drawing = null;
        _source = null;
    }

    private void Begin(ILandSource source, Level level, MapTheme theme, int left, int top, int width, int height,
        int step, int margin)
    {
        int fullWidth = width + margin * 2;
        int fullHeight = height + margin * 2;
        if (_drawing == null || _drawing.Width != fullWidth || _drawing.Height != fullHeight)
        {
            _drawing?.Release();
            _drawing = new MapPicture(fullWidth, fullHeight);
        }

        _drawing.OriginX = left - margin * step;
        _drawing.OriginZ = top - margin * step;
        _drawing.Step = step;
        _drawingTheme = theme;
        _changes = source.Changes;
        _age = 0;
        _plotter.Begin(_drawing, source, level, theme, _shown == null ? PlotStyle.Plain : PlotStyle.TornEdge);
    }

    private static bool Covers(MapPicture picture, int left, int top, int width, int height, int step)
    {
        return picture.Step == step && left >= picture.OriginX && top >= picture.OriginZ &&
               left + width * step <= picture.OriginX + picture.Width * step &&
               top + height * step <= picture.OriginZ + picture.Height * step;
    }
}
