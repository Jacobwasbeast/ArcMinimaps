using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using ArcMinimaps.Drawing;
using ArcMinimaps.Land;
using ArcMinimaps.Settings;
using ArcMinimaps.Waypoints;
using ConsolesForever.Client;
using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Client.Players;
using ConsolesForever.Core;
using ConsolesForever.Entities;
using ConsolesForever.Entities.Mobs;
using ConsolesForever.Entities.Mobs.Monsters;
using ConsolesForever.Entities.Players;
using ConsolesForever.Levels;

namespace ArcMinimaps.Hud;

internal sealed class MinimapView
{
    internal const int PlateRoom = 24;
    private const int RepaintTicks = 8;
    private const int EntityReach = 24;
    private const float EntityInset = 5.0f;
    private const int EdgeTries = 3;
    private const float NearlyApart = 0.9f;
    private const int SpareColumns = 4;
    private static readonly int[] s_sizes = { 56, 72, 96 };
    private readonly MapPlotter _plotter = new();
    private readonly List<Waypoint> _waypoints = new();
    private readonly List<Vector2> _placed = new();
    private readonly List<Entity> _nearby = new();
    private MapPicture _picture;
    private Level _level;
    private MapTheme _theme;
    private ILandSource _source;
    private float _radius;
    private int _painted;
    private int _changes;
    private int _gathered = -1;
    private double _viewerX;
    private double _viewerZ;
    private int _cornerX;
    private int _cornerZ;
    private float _unitsPerBlock;

    internal static int SizeOf(MapSettings settings, bool small)
    {
        int size = s_sizes[settings.Get(MapOptions.MapSize)];
        return small ? size * 2 / 3 : size;
    }

    internal void Release()
    {
        _picture?.Release();
        _picture = null;
    }

    internal void Draw(MenuPainter painter, LocalPlayer player, float delta, MapSettings settings, float x, float y,
        bool small, float plateLeft, float plateRight)
    {
        MapSession session = MapSession.Current;
        if (session == null)
            return;
        var pen = new MapPen(painter, MapTheme.Of(settings));
        MapFrame frame = MapFrame.Of(settings, small);
        bool round = settings.Get(MapOptions.Shape) != 0;
        int full = SizeOf(settings, small);
        int border = frame.Border;
        int size = full - border * 2;
        float left = x + border;
        float top = y + border;
        float centreX = left + size * 0.5f;
        float centreY = top + size * 0.5f;
        int zoom = settings.Get(MapOptions.Zoom);
        int step = zoom <= 1 ? 1 : 1 << zoom - 1;
        int unitsPerPixel = zoom == 0 ? 2 : 1;
        float radius = round ? frame.RingMiddle(full) / unitsPerPixel : 0;
        int width = round ? (int)MathF.Ceiling(radius) * 2 + 2 : size / unitsPerPixel + SpareColumns;
        _unitsPerBlock = (float)unitsPerPixel / step;
        _viewerX = player.XOld + (player.X - player.XOld) * delta;
        _viewerZ = player.ZOld + (player.Z - player.ZOld) * delta;
        _cornerX = Snap((int)Math.Floor(_viewerX), step);
        _cornerZ = Snap((int)Math.Floor(_viewerZ), step);

        Repaint(session, player, pen.Theme, radius, width, step);
        DrawLand(pen, left, top, size, unitsPerPixel, round);
        DrawEntities(painter, player, delta, settings, centreX, centreY, size, round, small);
        if (round)
            frame.DrawRing(pen, centreX, centreY, full);
        else
            frame.Draw(pen, x, y, x + full, y + full);
        DrawWaypoints(pen, session, player, settings, centreX, centreY, size, round ? frame : null, border, small);
        pen.Pointer(centreX, centreY, small ? 9 : 12,
            player.YRotO + (player.YRot - player.YRotO) * delta);
        if (!small && settings.Has(MapOptions.Coordinates))
            DrawPlate(pen, player, centreX, y + full + 3, plateLeft, plateRight);
    }

    private void Repaint(MapSession session, LocalPlayer player, MapTheme theme, float radius, int width, int step)
    {
        CaveSurvey caves = session.Caves(player.UserIndex);
        ILandSource source = caves.Active ? caves : session.Land(player.Level);
        int originX = _cornerX - width / 2 * step;
        int originZ = _cornerZ - width / 2 * step;
        int now = Minecraft.GetInstance().Ticks;
        bool same = _picture != null && _picture.Width == width && _picture.Step == step && _theme == theme &&
                    _radius == radius && _source == source && _level == player.Level;
        if (same && _picture.OriginX == originX && _picture.OriginZ == originZ &&
            (_changes == source.Changes || now - _painted < RepaintTicks))
            return;
        if (_picture == null || _picture.Width != width)
        {
            _picture?.Release();
            _picture = new MapPicture(width, width);
        }

        _picture.OriginX = originX;
        _picture.OriginZ = originZ;
        _picture.Step = step;
        _theme = theme;
        _radius = radius;
        _source = source;
        _changes = source.Changes;
        _level = player.Level;
        _painted = now;
        _plotter.Begin(_picture, source, _level, theme, caves.Active ? PlotStyle.CaveWalls : PlotStyle.Plain, radius,
            theme.Sheet);
        _plotter.Finish();
    }

    private void DrawLand(MapPen pen, float left, float top, int size, int unitsPerPixel, bool round)
    {
        MenuPainter painter = pen.Painter;
        int texture = _picture.TextureId;
        float width = _picture.Width * unitsPerPixel;
        float toCentre = _picture.Width / 2 * unitsPerPixel - size * 0.5f;
        float across = toCentre + (float)((_viewerX - _cornerX) * _unitsPerBlock);
        float down = toCentre + (float)((_viewerZ - _cornerZ) * _unitsPerBlock);
        if (round)
        {
            float middle = size * 0.5f;
            float reach = _radius * unitsPerPixel;
            painter.Rounded(left + middle - reach, top + middle - reach, left + middle + reach, top + middle + reach,
                reach, pen.Theme.Ink);
            var moved = new PixelBlend(left - across, top - down, painter.Pixel);
            for (int i = 0; i < PixelBlend.Count; i++)
            {
                painter.Image(texture, moved.X(i), moved.Y(i), moved.X(i) + width, moved.Y(i) + width, 0, 0, 1, 1,
                    moved.Tint(i));
            }

            return;
        }

        var window = new PixelBlend(across, down, painter.Pixel);
        for (int i = 0; i < PixelBlend.Count; i++)
        {
            painter.Image(texture, left, top, left + size, top + size, window.X(i) / width, window.Y(i) / width,
                (window.X(i) + size) / width, (window.Y(i) + size) / width, window.Tint(i));
        }
    }

    private void DrawEntities(MenuPainter painter, LocalPlayer player, float delta, MapSettings settings,
        float centreX, float centreY, int size, bool round, bool small)
    {
        Gather(player, settings, size / _unitsPerBlock);
        float limit = size * 0.5f - EntityInset;
        for (int i = 0; i < _nearby.Count; i++)
        {
            Entity entity = _nearby[i];
            float x = Across(entity.XOld + (entity.X - entity.XOld) * delta);
            float y = Down(entity.ZOld + (entity.Z - entity.ZOld) * delta);
            if (round ? x * x + y * y > limit * limit : Math.Max(Math.Abs(x), Math.Abs(y)) > limit)
                continue;
            MobFaces.Draw(painter, entity, centreX + x, centreY + y, small ? 4 : 6);
        }
    }

    private void Gather(LocalPlayer player, MapSettings settings, float reach)
    {
        int now = Minecraft.GetInstance().Ticks;
        if (_gathered == now)
            return;
        _gathered = now;
        _nearby.Clear();
        bool players = settings.Has(MapOptions.Players);
        bool animals = settings.Has(MapOptions.Animals);
        bool monsters = settings.Has(MapOptions.Monsters) && MapSession.MonstersAllowed;
        if (!players && !animals && !monsters)
            return;
        List<Entity> entities = player.Level.GetAllEntities();
        for (int i = 0; i < entities.Count; i++)
        {
            Entity entity = entities[i];
            bool wanted = entity is Player ? players : entity is Mob && (entity is IEnemy ? monsters : animals);
            if (wanted && entity != player && !entity.IsInvisible() && !(entity is Player && entity.IsSneaking()) &&
                Math.Abs(entity.Y - player.Y) <= EntityReach && Math.Abs(entity.X - player.X) <= reach &&
                Math.Abs(entity.Z - player.Z) <= reach)
                _nearby.Add(entity);
        }
    }

    private void DrawWaypoints(MapPen pen, MapSession session, LocalPlayer player, MapSettings settings,
        float centreX, float centreY, int size, MapFrame ring, int border, bool small)
    {
        session.Waypoints(player.UserIndex)
            .Collect(MapSession.Place(player.Level), settings.Has(MapOptions.LastDeath), _waypoints);
        float limit = size * 0.5f + (ring != null ? -4 - Math.Max(0, 7 - ring.RingBorder) : border > 4 ? 2 : 0);
        float room = small ? 4 : 7;
        float iconSize = small ? 5.5f : 11;
        _placed.Clear();
        for (int i = 0; i < _waypoints.Count; i++)
        {
            float x = Across(_waypoints[i].X + 0.5);
            float y = Down(_waypoints[i].Z + 0.5);
            if (Reach(x, y, ring != null) <= limit)
                _placed.Add(new Vector2(x, y));
        }

        for (int i = _waypoints.Count - 1; i >= 0; i--)
        {
            float x = Across(_waypoints[i].X + 0.5);
            float y = Down(_waypoints[i].Z + 0.5);
            if (Reach(x, y, ring != null) > limit)
                PlaceOnEdge(ref x, ref y, limit, ring != null, room);
            pen.MovingMarker(_waypoints[i], centreX + x, centreY + y, iconSize);
        }
    }

    private void PlaceOnEdge(ref float x, ref float y, float limit, bool round, float room)
    {
        float angle = MathF.Atan2(y, x);
        for (int i = 0; i <= EdgeTries; i++)
        {
            int steps = i == EdgeTries ? 0 : ((i & 1) == 0 ? -1 : 1) * ((i + 1) / 2);
            float turned = angle + steps * room / limit;
            x = MathF.Cos(turned);
            y = MathF.Sin(turned);
            float scale = limit / Reach(x, y, round);
            x *= scale;
            y *= scale;
            if (!Crowded(x, y, room))
                break;
        }

        _placed.Add(new Vector2(x, y));
    }

    private bool Crowded(float x, float y, float room)
    {
        for (int i = 0; i < _placed.Count; i++)
        {
            float offsetX = _placed[i].X - x;
            float offsetY = _placed[i].Y - y;
            if (offsetX * offsetX + offsetY * offsetY < room * room * NearlyApart)
                return true;
        }

        return false;
    }

    private float Across(double worldX) => (float)((worldX - _viewerX) * _unitsPerBlock);

    private float Down(double worldZ) => (float)((worldZ - _viewerZ) * _unitsPerBlock);

    private static float Reach(float x, float y, bool round)
    {
        return round ? MathF.Sqrt(x * x + y * y) : Math.Max(Math.Abs(x), Math.Abs(y));
    }

    private static void DrawPlate(MapPen pen, LocalPlayer player, float centreX, float y, float left, float right)
    {
        int blockX = (int)Math.Floor(player.X);
        int blockY = (int)Math.Floor(player.Y);
        int blockZ = (int)Math.Floor(player.Z);
        string biome = player.Level.GetBiome(new BlockPos(blockX, blockY, blockZ)).GetName(false);
        string place = Number(blockX) + ", " + Number(blockY) + ", " + Number(blockZ);
        int room = (int)(right - left) - 7;
        if (pen.Painter.Width(biome) > room)
            biome = pen.Painter.Trim(biome, room);
        float half = pen.TagWidth(biome, place) * 0.5f;
        pen.Tag(biome, place, Math.Max(left + half, Math.Min(right - half, centreX)), y, false);
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static int Snap(int value, int step) => value & ~(step - 1);
}
