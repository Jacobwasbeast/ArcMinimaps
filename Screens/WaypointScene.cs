using System;
using System.Globalization;
using ArcMinimaps.Drawing;
using ArcMinimaps.Settings;
using ArcMinimaps.Waypoints;
using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Client.Gui.Components.Keyboard;
using ConsolesForever.Client.Gui.Scenes;
using ConsolesForever.Core;
using ConsolesForever.Platform;
using ConsolesForever.Sounds;
using ConsolesForever.Util.Text;

namespace ArcMinimaps.Screens;

internal sealed class WaypointScene : UILegacyScene
{
    private const int NameRow = 0;
    private const int IconRow = 1;
    private const int ColourRow = 2;
    private const int SaveRow = 3;
    private const int DeleteRow = 4;
    private const int NameLimit = 24;
    private const float ColumnWidth = 190.0f;
    private const float ColumnGap = 10.0f;
    private const float Inset = 9.0f;
    private const float LeastMargin = 6.0f;
    private const float PromptRoom = 34.0f;
    private const float SlotSize = 22.0f;
    private const float LeastSlot = 16.0f;
    private const float GridTitle = 11.0f;
    private const float GridGap = 5.0f;
    private const float NameHeight = 24.0f;
    private const float FixedHeight = 86.0f;
    private const float ButtonHeight = 20.0f;
    private readonly MenuLegacyArt _art = new();
    private readonly WaypointDraft _draft;
    private readonly ChoiceGrid _icons = new();
    private readonly ChoiceGrid _colours = new();
    private float _left;
    private float _width;
    private float _top;
    private float _nameTop;
    private float _iconsTop;
    private float _coloursLeft;
    private float _coloursTop;
    private float _placeTop;
    private float _buttonsTop;
    private bool _beside;
    private bool _typing;

    internal WaypointScene(int pad, UILayer layer, WaypointDraft draft) : base(pad, layer)
    {
        _draft = draft;
        List.AddTextInput(NameRow, "", draft.Name);
        if (!draft.Waypoint.Death)
        {
            List.AddButton(IconRow, "");
            List.AddButton(ColourRow, "");
        }

        List.AddButton(SaveRow, L10N.GetString("gui.arcminimaps.save"));
        if (!draft.IsNew)
            List.AddButton(DeleteRow, L10N.GetString("gui.arcminimaps.delete"));
        List.Place(0, 0, float.MaxValue);
    }

    public override int GetSceneType() => MapScreens.WaypointId;

    public override void Destroy()
    {
        _art.Destroy();
        base.Destroy();
    }

    public override void HandleDestroy()
    {
        KeyboardDock.Destroy(GetCallbackUniqueId());
    }

    public override bool InputBlocked() => _typing;

    public override bool HandleAction(int action, bool repeat, bool pressed, ref bool handled)
    {
        if (!pressed)
            return false;
        int row = List.FocusId();
        ChoiceGrid grid = GridOf(row);
        if (grid == null)
            return MoveAcross((ControllerActionId)action, ref handled);
        int next = _beside ? BesideRow((ControllerActionId)action, row == IconRow, grid) : -1;
        if (next >= 0)
            FocusRow(next);
        else if (!grid.Move((ControllerActionId)action))
            return false;
        ConsoleUIController.Instance.PlayUISFX(SoundEvents.UIFocus);
        handled = true;
        return true;
    }

    private static int BesideRow(ControllerActionId action, bool icons, ChoiceGrid grid)
    {
        return action switch
        {
            ControllerActionId.MenuRight when icons && grid.OnLast => ColourRow,
            ControllerActionId.MenuLeft when !icons && grid.OnFirst => IconRow,
            ControllerActionId.MenuUp when grid.OnTop => NameRow,
            ControllerActionId.MenuDown when !grid.OnTop => SaveRow,
            _ => -1,
        };
    }

    private bool MoveAcross(ControllerActionId action, ref bool handled)
    {
        int row = List.FocusId();
        bool sideways = action is ControllerActionId.MenuLeft or ControllerActionId.MenuRight;
        if (_draft.IsNew || row == NameRow || !sideways)
            return false;
        List.SetFocusId(row == SaveRow ? DeleteRow : SaveRow);
        handled = true;
        return true;
    }

    public override void OnListFocus(int id)
    {
        base.OnListFocus(id);
        HighlightChosen();
    }

    public override void OnListPress(int id)
    {
        if (id == NameRow)
            RequestName();
        else if (id == IconRow)
            _draft.Icon = _icons.Highlighted;
        else if (id == ColourRow)
            _draft.Colour = _colours.Highlighted;
        else if (id == SaveRow)
            Save();
        else
            ConfirmDelete();
    }

    public override bool PointerOnControl(float x, float y) => RowAt(x, y) >= 0;

    public override void PointerMoved(float x, float y)
    {
        int row = InputBlocked() ? -1 : RowAt(x, y);
        if (row >= 0)
            FocusAt(row, x, y);
    }

    public override void PointerPressed(float x, float y)
    {
        int row = InputBlocked() ? -1 : RowAt(x, y);
        if (row < 0)
            return;
        FocusAt(row, x, y);
        List.Input((int)ControllerActionId.MenuOk, false, true);
    }

    public override void PointerHeld(float x, float y)
    {
    }

    public override void PointerReleased()
    {
    }

    public override void Draw(MenuPainter painter)
    {
        Arrange();
        float right = _left + _width;
        float height = _buttonsTop + ButtonHeight + Inset - _top;
        int textLeft = (int)(_left + Inset);
        int focus = List.FocusId();
        MenuLegacyArt.Panel(painter, _left, _top, right, _top + height, 1);
        painter.Text(L10N.GetString("gui.arcminimaps.name"), textLeft, (int)(_top + Inset),
            MenuLegacyArt.DefaultLabel, false);
        MenuLegacyList.TextField(painter, _left + Inset, _nameTop, right - Inset, _nameTop + 18, _draft.Name,
            focus == NameRow, 1);
        if (!_draft.Waypoint.Death)
            DrawChoices(painter, focus);
        painter.Text(PlaceText(), textLeft, (int)_placeTop, MenuLegacyArt.DefaultLabel, false);
        DrawButton(painter, SaveRow, focus);
        if (!_draft.IsNew)
            DrawButton(painter, DeleteRow, focus);
    }

    private static int NameReturned(object context, bool accepted)
    {
        ConsoleUIController.Instance.EnterCallbackIdCriticalSection();
        if (ConsoleUIController.Instance.GetSceneFromCallbackId((uint)context) is WaypointScene scene)
        {
            scene._typing = false;
            if (accepted)
            {
                var text = new char[NameLimit + 1];
                KeyboardDock.GetText(text, NameLimit);
                int length = Array.IndexOf(text, '\0');
                string name = new string(text, 0, length < 0 ? text.Length : length).Trim();
                if (name.Length > 0)
                    scene._draft.Name = name;
            }
        }

        ConsoleUIController.Instance.LeaveCallbackIdCriticalSection();
        return 0;
    }

    private static int DeleteReturned(object context, int pad, MessageResult result)
    {
        if (result != MessageResult.Decline)
            return 0;
        ConsoleUIController.Instance.EnterCallbackIdCriticalSection();
        if (ConsoleUIController.Instance.GetSceneFromCallbackId((uint)context) is WaypointScene scene)
        {
            MapSession.Current?.Waypoints(scene.PlayerId).Remove(scene._draft.Waypoint);
            scene.NavigateBack();
        }

        ConsoleUIController.Instance.LeaveCallbackIdCriticalSection();
        return 0;
    }

    private void DrawChoices(MenuPainter painter, int focus)
    {
        var pen = new MapPen(painter, MapTheme.Of(MapSettings.Of(PlayerId)));
        painter.Text(L10N.GetString("gui.arcminimaps.icon"), (int)(_left + Inset), (int)(_iconsTop - GridTitle),
            MenuLegacyArt.DefaultLabel, false);
        painter.Text(L10N.GetString("gui.arcminimaps.color"), (int)_coloursLeft, (int)(_coloursTop - GridTitle),
            MenuLegacyArt.DefaultLabel, false);
        _icons.DrawSlots(painter, _draft.Icon);
        _colours.DrawSlots(painter, _draft.Colour);
        for (int i = 0; i < ChoiceGrid.Count; i++)
        {
            pen.Marker(i, _draft.Colour, _icons.CentreX(i), _icons.CentreY(i), _icons.IconSize);
            pen.Marker(_draft.Icon, i, _colours.CentreX(i), _colours.CentreY(i), _colours.IconSize);
        }

        _icons.DrawMarks(painter, _draft.Icon, focus == IconRow);
        _colours.DrawMarks(painter, _draft.Colour, focus == ColourRow);
    }

    private void DrawButton(MenuPainter painter, int row, int focus)
    {
        ButtonSpan(row, out float x0, out float x1);
        _art.Button(painter, x0, _buttonsTop, x1, _buttonsTop + ButtonHeight, focus == row, true,
            List.Find(row).Label, 1);
    }

    private void ButtonSpan(int row, out float x0, out float x1)
    {
        x0 = _left + Inset;
        x1 = _left + _width - Inset;
        if (_draft.IsNew)
            return;
        float middle = (x0 + x1) / 2;
        float gap = _beside ? ColumnGap / 2 : 2;
        if (row == SaveRow)
            x1 = middle - gap;
        else
            x0 = middle + gap;
    }

    private void Arrange()
    {
        float bottom = Math.Min(Frame.Bottom, Frame.Height - PromptRoom);
        float grid = _draft.Waypoint.Death ? 0 : GridTitle + ChoiceGrid.HeightOf(ColumnWidth, SlotSize) + GridGap;
        _beside = grid > 0 && FixedHeight + 2 * grid > bottom;
        float column = ColumnWidth;
        float slot = SlotSize;
        if (_beside)
        {
            float room = (Frame.Width - 2 * LeastMargin - 2 * Inset - ColumnGap) / 2;
            column = MathF.Floor(Math.Min(room, ColumnWidth));
            slot = column < ColumnWidth ? LeastSlot : SlotSize;
            grid = GridTitle + ChoiceGrid.HeightOf(column, slot) + GridGap;
        }

        float grids = _beside ? grid : 2 * grid;
        _width = column + 2 * Inset + (_beside ? column + ColumnGap : 0);
        _left = MathF.Floor((Frame.Width - _width) / 2);
        _top = MathF.Floor(Math.Max(LeastMargin, (bottom + LeastMargin - FixedHeight - grids) / 2));
        _nameTop = _top + 20;
        _iconsTop = _nameTop + NameHeight + GridTitle;
        _coloursLeft = _left + Inset + (_beside ? column + ColumnGap : 0);
        _coloursTop = _iconsTop + (_beside ? 0 : grid);
        _icons.Place(_left + Inset, _iconsTop, column, slot);
        _colours.Place(_coloursLeft, _coloursTop, column, slot);
        _placeTop = _nameTop + NameHeight + grids;
        _buttonsTop = _placeTop + 13;
    }

    private int RowAt(float x, float y)
    {
        if (x < _left + Inset || x >= _left + _width - Inset)
            return -1;
        if (y >= _nameTop && y < _nameTop + 18)
            return NameRow;
        if (!_draft.Waypoint.Death && _icons.At(x, y) >= 0)
            return IconRow;
        if (!_draft.Waypoint.Death && _colours.At(x, y) >= 0)
            return ColourRow;
        if (y < _buttonsTop || y >= _buttonsTop + ButtonHeight)
            return -1;
        ButtonSpan(SaveRow, out _, out float saveRight);
        return x < saveRight + 2 ? SaveRow : DeleteRow;
    }

    private string PlaceText()
    {
        Waypoint place = _draft.Waypoint;
        return string.Format(CultureInfo.InvariantCulture, L10N.GetString("gui.arcminimaps.place"),
            place.X.ToString(CultureInfo.InvariantCulture), place.Y.ToString(CultureInfo.InvariantCulture),
            place.Z.ToString(CultureInfo.InvariantCulture));
    }

    private ChoiceGrid GridOf(int row)
    {
        return row switch
        {
            IconRow => _icons,
            ColourRow => _colours,
            _ => null,
        };
    }

    private void FocusRow(int row)
    {
        List.SetFocusId(row);
        HighlightChosen();
    }

    private void FocusAt(int row, float x, float y)
    {
        if (List.FocusId() != row)
            FocusRow(row);
        if (GridOf(row) is { } grid)
            grid.Highlighted = grid.At(x, y);
    }

    private void HighlightChosen()
    {
        _icons.Highlighted = _draft.Icon;
        _colours.Highlighted = _draft.Colour;
    }

    private void RequestName()
    {
        _typing = true;
        uint busy = KeyboardDock.RequestKeyboard(L10N.GetString("gui.arcminimaps.name"), _draft.Name, (uint)PlayerId,
            NameLimit, NameReturned, GetCallbackUniqueId(), KeyboardMode.KeyboardMode0);
        if (busy != 0)
            _typing = false;
    }

    private void Save()
    {
        Waypoint waypoint = _draft.Waypoint;
        waypoint.Name = _draft.Name;
        waypoint.Colour = _draft.Colour;
        waypoint.Icon = _draft.Icon;
        WaypointBook book = MapSession.Current?.Waypoints(PlayerId);
        if (_draft.IsNew)
            book?.Add(waypoint);
        else
            book?.Save();
        NavigateBack();
    }

    private void ConfirmDelete()
    {
        string[] choices = { StringId.ConfirmCancel, StringId.ConfirmOk };
        ConsoleUIController.Instance.RequestAlertMessage("gui.arcminimaps.delete_title",
            "gui.arcminimaps.delete_text", choices, 2, (uint)PlayerId, DeleteReturned, GetCallbackUniqueId(), null,
            true);
    }
}
