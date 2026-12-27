using System;
using System.Collections.Generic;
using System.Globalization;
using ArcMinimaps.Drawing;
using ArcMinimaps.Settings;
using ArcMinimaps.Waypoints;
using ConsolesForever.Client;
using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Client.Gui.Scenes;
using ConsolesForever.Client.Players;
using ConsolesForever.Core;
using ConsolesForever.Entities;
using ConsolesForever.Entities.Players;
using ConsolesForever.Platform;
using ConsolesForever.Util.Text;

namespace ArcMinimaps.Screens;

internal sealed class MapScene : UILegacyScene
{
    private const float WideFrom = 520.0f;
    private const float ShortFrame = 220.0f;
    private const float PromptRoom = 34.0f;
    private const float TallPageHeight = 98.0f;
    private const float StickPixelsPerSecond = 260.0f;
    private const float StickRest = 0.2f;
    private const float ClickTravel = 5.0f;
    private const float MarkerReach = 8.0f;
    private const float MarkerRoom = 5.5f;
    private const float ListStep = 20.0f;
    private readonly MapViewport _view = new();
    private readonly MapSheet _sheet = new();
    private readonly WaypointPage _page = new();
    private readonly List<Waypoint> _waypoints = new();
    private readonly List<MenuRect> _taken = new();
    private int _seenChanges = -1;
    private int _seenSettings;
    private Waypoint _shown;
    private int _seenStep;
    private bool _following = true;
    private bool _stickReleased;
    private bool _pressedMap;
    private bool _pressedPage;
    private float _pressX;
    private float _pressY;
    private float _lastX;
    private float _lastY;
    private float _travel;
    private float _scrolled;

    internal MapScene(int pad, UILayer layer) : base(pad, layer)
    {
        if (Viewer is { } player)
            _view.Look(player.X, player.Z);
        Refresh();
    }

    private LocalPlayer Viewer => Minecraft.GetInstance().LocalPlayers[PlayerId];

    public override int GetSceneType() => MapScreens.MapId;

    public override void Destroy()
    {
        _sheet.Release();
        _page.Release();
        base.Destroy();
    }

    public override void Tick()
    {
        base.Tick();
        if (HasFocus(PlayerId) && MapSession.Current != null && Viewer?.Level != null &&
            (MapSession.Current.Waypoints(PlayerId).Changes != _seenChanges ||
             MapSettings.Of(PlayerId).Changes != _seenSettings))
            Refresh();
    }

    public override void UpdateTooltips()
    {
        string choose = _waypoints.Count == 0 ? null
            : L10N.GetString(ShowsFocused() ? "gui.arcminimaps.edit" : "gui.arcminimaps.goto");
        ConsoleUIController.Instance.SetTooltips((uint)PlayerId, choose, StringId.TooltipsBack,
            L10N.GetString("gui.arcminimaps.options"), L10N.GetString("gui.arcminimaps.add"), null, null,
            _view.CanZoomOut ? L10N.GetString("gui.arcminimaps.zoom_out") : null,
            _view.CanZoomIn ? L10N.GetString("gui.arcminimaps.zoom_in") : null, null,
            _following ? null : L10N.GetString("gui.arcminimaps.find_me"), null, null, null, null, null, null, false,
            false);
    }

    public override bool HandleAction(int action, bool repeat, bool pressed, ref bool handled)
    {
        switch ((ControllerActionId)action)
        {
            case ControllerActionId.MenuLeftScroll:
                if (pressed)
                    Zoom(1);
                break;
            case ControllerActionId.MenuRightScroll:
                if (pressed)
                    Zoom(-1);
                break;
            case ControllerActionId.MenuX:
                if (pressed && !repeat)
                    MapScreens.OpenOptions(PlayerId);
                break;
            case ControllerActionId.MenuY:
                if (pressed && !repeat)
                    AddWaypoint();
                break;
            case ControllerActionId.MenuOtherStickPress:
                if (pressed && !repeat)
                    Follow();
                break;
            default:
                return false;
        }

        handled = true;
        return true;
    }

    public override void OnListFocus(int id)
    {
        _page.Reveal(List.Focus);
        base.OnListFocus(id);
    }

    public override void OnListPress(int id)
    {
        Waypoint waypoint = _waypoints[id];
        if (ShowsFocused())
        {
            MapScreens.OpenWaypoint(PlayerId, waypoint, false);
            return;
        }

        _shown = waypoint;
        _following = false;
        _view.Look(waypoint.X + 0.5, waypoint.Z + 0.5);
        UpdateTooltips();
    }

    public override bool HandlesTouchGestures() => true;

    public override bool PointerOnControl(float x, float y) => _page.RowAt(x, y) >= 0;

    public override void PointerMoved(float x, float y)
    {
        int row = _page.RowAt(x, y);
        if (row >= 0 && !_pressedMap && !_pressedPage)
            List.SetFocus(row, true);
    }

    public override void PointerPressed(float x, float y)
    {
        _pressedMap = _view.Contains(x, y);
        _pressedPage = !_pressedMap && _page.Contains(x, y);
        _pressX = _lastX = x;
        _pressY = _lastY = y;
        _travel = 0;
        _scrolled = 0;
    }

    public override void PointerHeld(float x, float y)
    {
        _travel = Math.Max(_travel, Math.Max(Math.Abs(x - _pressX), Math.Abs(y - _pressY)));
        if (_travel >= ClickTravel)
        {
            if (_pressedMap)
                Pan(_lastX - x, _lastY - y);
            else if (_pressedPage)
                DragPage(_lastY - y);
        }
        else
        {
            return;
        }

        _lastX = x;
        _lastY = y;
    }

    public override void PointerReleased()
    {
        if (_travel < ClickTravel)
        {
            int row = _pressedPage ? _page.RowAt(_pressX, _pressY) : _pressedMap ? MarkerAt(_pressX, _pressY) : -1;
            if (row >= 0)
            {
                List.SetFocus(row, false);
                if (_pressedPage)
                    List.Input((int)ControllerActionId.MenuOk, false, true);
            }
        }

        _pressedMap = _pressedPage = false;
    }

    public override void PointerWheel(int steps)
    {
        if (_page.Contains(Pointer().X0, Pointer().Y0))
            _page.Scroll(-steps);
        else
            Zoom(-steps);
    }

    public override void Draw(MenuPainter painter)
    {
        LocalPlayer player = Viewer;
        MapSession session = MapSession.Current;
        if (player?.Level == null || session == null)
            return;
        MapSettings settings = MapSettings.Of(PlayerId);
        var pen = new MapPen(painter, MapTheme.Of(settings));
        bool small = Frame.Compact() || Frame.Width < WideFrom;
        bool tall = small && Frame.Height > Frame.Width;
        MapFrame frame = MapFrame.Of(settings, small);
        MenuRect safe = Frame.SafeArea();
        float left = small ? safe.X0 + 4 : 36;
        float right = small ? safe.X1 - 4 : Frame.Width - 36;
        float top = small ? 8 : 20;
        float bottom = Math.Min(Frame.Bottom, Frame.Height - PromptRoom);
        float pageWidth = tall ? 0 : small ? 132 : 158;
        float mapRight = tall ? right : right - pageWidth - 6;
        float mapBottom = tall ? bottom - TallPageHeight : bottom;

        PanWithStick();
        if (_following)
            _view.Look(player.X, player.Z);
        int border = frame.Border;
        _view.Fit(player.Level, left + border, top + border, (int)(mapRight - left - border * 2),
            (int)(mapBottom - top - border * 2), small);
        if (_view.Step != _seenStep)
        {
            _seenStep = _view.Step;
            UpdateTooltips();
        }

        pen.Shade(left + 3, mapBottom, mapRight - 1, mapBottom + 2);
        painter.Rect(left + 1, top + 1, mapRight - 1, mapBottom - 1, pen.Theme.Sheet);
        _sheet.Update(session.Land(player.Level), player.Level, pen.Theme, _view.OriginX, _view.OriginZ, _view.Width,
            _view.Height, _view.Step);
        _sheet.Draw(painter, _view.Left, _view.Top, _view.Width, _view.Height, _view.OriginX, _view.OriginZ,
            _view.Step);
        Frame.Clip((int)_view.Left, (int)_view.Top, (int)_view.Left + _view.Width, (int)_view.Top + _view.Height);
        DrawContents(pen, player, settings, small);
        Frame.Unclip();
        frame.Draw(pen, left, top, mapRight, mapBottom);
        _page.Draw(pen, frame, player, session, _waypoints, List.Focus, tall ? left : mapRight + 6,
            tall ? mapBottom + 4 : top, right, bottom, small, tall || Frame.Height < ShortFrame);
    }

    private void DrawContents(MapPen pen, LocalPlayer player, MapSettings settings, bool small)
    {
        DrawMarkers(pen, player, small);
        if (settings.Has(MapOptions.Players))
        {
            List<Entity> entities = player.Level.GetAllEntities();
            for (int i = 0; i < entities.Count; i++)
            {
                if (entities[i] is Player other && other != player && !other.IsInvisible() && !other.IsSneaking())
                    MobFaces.Draw(pen.Painter, other, _view.X(other.X), _view.Y(other.Z), 8);
            }
        }

        pen.Pointer(_view.X(player.X), _view.Y(player.Z), 12, player.YRot);
        if (!_following && _shown == null)
            DrawCross(pen);
        if (small)
            return;
        DrawSize(pen, player);
        float bottom = _view.Top + _view.Height;
        pen.Picture("rose", _view.Left + 4, bottom - 48, _view.Left + 49, bottom - 3);
        DrawScale(pen);
    }

    private void DrawMarkers(MapPen pen, LocalPlayer player, bool small)
    {
        _taken.Clear();
        ReserveMarker(player.X, player.Z);
        for (int i = 0; i < _waypoints.Count; i++)
            ReserveMarker(_waypoints[i].X + 0.5, _waypoints[i].Z + 0.5);
        int focus = List.Focus;
        for (int k = 0; k < _waypoints.Count; k++)
        {
            int index = k == 0 ? focus : k <= focus ? k - 1 : k;
            if ((uint)index >= (uint)_waypoints.Count)
                continue;
            Waypoint waypoint = _waypoints[index];
            float x = _view.X(waypoint.X + 0.5);
            float y = _view.Y(waypoint.Z + 0.5);
            if (!_view.Contains(x, y))
                continue;
            bool focused = index == focus;
            pen.Marker(waypoint, x, y, focused ? 22 : 11);
            if (!focused && small)
                continue;
            float half = pen.TagWidth(waypoint.Name, null) * 0.5f;
            float middle = Math.Max(_view.Left + half + 1, Math.Min(_view.Left + _view.Width - half - 1, x));
            float top = Math.Min(y + (focused ? 12 : 7), _view.Top + _view.Height - 12);
            if (!focused && Covered(middle - half, top, middle + half, top + 11))
                continue;
            Reserve(middle - half, top, middle + half, top + 11);
            pen.Tag(waypoint.Name, null, middle, top, focused);
        }
    }

    private void ReserveMarker(double worldX, double worldZ)
    {
        float x = _view.X(worldX);
        float y = _view.Y(worldZ);
        Reserve(x - MarkerRoom, y - MarkerRoom, x + MarkerRoom, y + MarkerRoom);
    }

    private void Reserve(float x0, float y0, float x1, float y1)
    {
        _taken.Add(new MenuRect { X0 = (int)x0, Y0 = (int)y0, X1 = (int)x1, Y1 = (int)y1 });
    }

    private bool Covered(float x0, float y0, float x1, float y1)
    {
        foreach (MenuRect other in _taken)
        {
            if (x0 < other.X1 && x1 > other.X0 && y0 < other.Y1 && y1 > other.Y0)
                return true;
        }

        return false;
    }

    private void DrawCross(MapPen pen)
    {
        float x = _view.Left + _view.Width / 2;
        float y = _view.Top + _view.Height / 2;
        pen.Painter.Rect(x - 5, y - 1, x + 6, y + 2, pen.Theme.Label);
        pen.Painter.Rect(x - 1, y - 5, x + 2, y + 6, pen.Theme.Label);
        pen.Painter.Rect(x - 4, y, x + 5, y + 1, pen.Theme.Text);
        pen.Painter.Rect(x, y - 4, x + 1, y + 5, pen.Theme.Text);
    }

    private void DrawSize(MapPen pen, LocalPlayer player)
    {
        string name = WorldEdge.SizeName(player.Level);
        string size = WorldEdge.SizeText(player.Level);
        pen.Tag(name, size, _view.Left + 6 + pen.TagWidth(name, size) * 0.5f, _view.Top + 6, false);
    }

    private void DrawScale(MapPen pen)
    {
        const int blocks = 50;
        const int part = 10;
        MenuPainter painter = pen.Painter;
        float x = _view.Left + _view.Width - 62;
        float y = _view.Top + _view.Height - 8;
        painter.Rect(x - 4, y - 13, x + blocks + 4, y + 5, pen.Theme.ScaleBack);
        painter.Rect(x, y - 1, x + blocks, y + 3, pen.Theme.Ink);
        for (int i = 1; i < blocks / part; i += 2)
            painter.Rect(x + i * part, y, x + (i + 1) * part, y + 2, pen.Theme.ScaleLight);
        string length = (blocks * _view.Step).ToString(CultureInfo.InvariantCulture) + " m";
        painter.Text(length, (int)(x + (blocks - painter.Width(length)) / 2), (int)y - 11, pen.Theme.Text, false);
    }

    private void PanWithStick()
    {
        if (!HasFocus(PlayerId) || C4JInput.Instance.UsesKeyboard(PlayerId) || C4JInput.Instance.UsesTouch(PlayerId))
            return;
        float across = Lean(C4JInput.Instance.GetJoypadStickRX(PlayerId, false));
        float down = -Lean(C4JInput.Instance.GetJoypadStickRY(PlayerId, false));
        if (across == 0 && down == 0)
        {
            _stickReleased = true;
            return;
        }

        if (!_stickReleased)
            return;
        float reach = StickPixelsPerSecond * Elapsed * 0.001f;
        Pan(across * reach, down * reach);
    }

    private static float Lean(float value) => Math.Abs(value) < StickRest ? 0 : value;

    private void Pan(float across, float down)
    {
        bool changed = _following || _shown != null;
        _following = false;
        _shown = null;
        _view.Move(across, down);
        if (changed)
            UpdateTooltips();
    }

    private void DragPage(float moved)
    {
        _scrolled += moved;
        int steps = (int)(_scrolled / ListStep);
        if (steps == 0)
            return;
        _scrolled -= steps * ListStep;
        _page.Scroll(steps);
    }

    private void Zoom(int change)
    {
        _view.Zoom(change);
    }

    private void Follow()
    {
        _following = true;
        _shown = null;
        UpdateTooltips();
    }

    private bool ShowsFocused()
    {
        return _shown != null && (uint)List.Focus < (uint)_waypoints.Count && _waypoints[List.Focus] == _shown;
    }

    private int MarkerAt(float x, float y)
    {
        for (int i = 0; i < _waypoints.Count; i++)
        {
            if (Math.Abs(_view.X(_waypoints[i].X + 0.5) - x) <= MarkerReach &&
                Math.Abs(_view.Y(_waypoints[i].Z + 0.5) - y) <= MarkerReach)
                return i;
        }

        return -1;
    }

    private MenuRect Pointer()
    {
        float x = -1;
        float y = -1;
        Frame.Pointer(PointerPad(), ref x, ref y);
        return new MenuRect { X0 = (int)x, Y0 = (int)y };
    }

    private void AddWaypoint()
    {
        LocalPlayer player = Viewer;
        if (player?.Level == null || MapSession.Current == null)
            return;
        bool here = _following || _shown != null;
        int x = (int)Math.Floor(here ? player.X : _view.CentreX);
        int z = (int)Math.Floor(here ? player.Z : _view.CentreZ);
        int half = WorldEdge.HalfOf(player.Level.Dimension);
        x = Math.Clamp(x, -half, half - 1);
        z = Math.Clamp(z, -half, half - 1);
        int number = MapSession.Current.Waypoints(PlayerId).CountNamed() + 1;
        var waypoint = new Waypoint(MapSession.Place(player.Level), x, (int)Math.Floor(player.Y), z)
        {
            Name = string.Format(CultureInfo.InvariantCulture, L10N.GetString("gui.arcminimaps.new_name"), number),
            Colour = (WaypointColours.Count - 2 + (number - 1) * 5) % WaypointColours.Count,
        };
        MapScreens.OpenWaypoint(PlayerId, waypoint, true);
    }

    private void Refresh()
    {
        LocalPlayer player = Viewer;
        if (player?.Level == null || MapSession.Current == null)
            return;
        WaypointBook book = MapSession.Current.Waypoints(PlayerId);
        Waypoint focused = (uint)List.Focus < (uint)_waypoints.Count ? _waypoints[List.Focus] : null;
        _seenChanges = book.Changes;
        _seenSettings = MapSettings.Of(PlayerId).Changes;
        book.Collect(MapSession.Place(player.Level), MapSettings.Of(PlayerId).Has(MapOptions.LastDeath), _waypoints);
        List.Clear();
        for (int i = 0; i < _waypoints.Count; i++)
            List.AddButton(i, _waypoints[i].Name);
        List.Place(0, 0, float.MaxValue);
        int focus = _waypoints.IndexOf(focused);
        if (focus >= 0)
            List.SetFocus(focus, false);
        if (_shown != null && !_waypoints.Contains(_shown))
            _shown = null;
        UpdateTooltips();
    }
}
