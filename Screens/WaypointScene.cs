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
    private const int ColourRow = 1;
    private const int SaveRow = 2;
    private const int DeleteRow = 3;
    private const int NameLimit = 24;
    private const int ColoursAcross = 8;
    private const float PanelWidth = 208.0f;
    private const float Inset = 9.0f;
    private const float LeastMargin = 6.0f;
    private const float PromptRoom = 34.0f;
    private const float SlotSize = 22.0f;
    private const float SlotStep = 23.9f;
    private const float ButtonHeight = 20.0f;
    private const uint ChosenMark = 0xFF383838;
    private const uint FocusedMark = 0xFFFFFF00;
    private readonly MenuLegacyArt _art = new();
    private readonly WaypointDraft _draft;
    private float _left;
    private float _top;
    private float _nameTop;
    private float _coloursTop;
    private float _placeTop;
    private float _buttonsTop;
    private bool _typing;

    internal WaypointScene(int pad, UILayer layer, WaypointDraft draft) : base(pad, layer)
    {
        _draft = draft;
        List.AddTextInput(NameRow, "", draft.Name);
        if (!draft.Waypoint.Death)
            List.AddButton(ColourRow, "");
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
        if (List.FocusId() != ColourRow)
            return MoveAcross((ControllerActionId)action, ref handled);
        int across = _draft.Colour % ColoursAcross;
        int down = _draft.Colour / ColoursAcross;
        switch ((ControllerActionId)action)
        {
            case ControllerActionId.MenuLeft:
                across = (across + ColoursAcross - 1) % ColoursAcross;
                break;
            case ControllerActionId.MenuRight:
                across = (across + 1) % ColoursAcross;
                break;
            case ControllerActionId.MenuUp when down > 0:
                down--;
                break;
            case ControllerActionId.MenuDown when down == 0:
                down++;
                break;
            default:
                return false;
        }

        Pick(down * ColoursAcross + across);
        handled = true;
        return true;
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

    public override void OnListPress(int id)
    {
        if (id == NameRow)
            RequestName();
        else if (id == ColourRow)
            List.SetFocusId(SaveRow);
        else if (id == SaveRow)
            Save();
        else
            ConfirmDelete();
    }

    public override bool PointerOnControl(float x, float y) => RowAt(x, y) >= 0;

    public override void PointerMoved(float x, float y)
    {
        int row = InputBlocked() ? -1 : RowAt(x, y);
        if (row >= 0 && row != ColourRow && List.FocusId() != row)
            List.SetFocusId(row);
    }

    public override void PointerPressed(float x, float y)
    {
        int row = InputBlocked() ? -1 : RowAt(x, y);
        if (row < 0)
            return;
        List.SetFocusId(row);
        if (row == ColourRow)
            Pick(ColourAt(x, y));
        else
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
        float right = _left + PanelWidth;
        float height = _buttonsTop + ButtonHeight + Inset - _top;
        int textLeft = (int)(_left + Inset);
        int focus = List.FocusId();
        MenuLegacyArt.Panel(painter, _left, _top, right, _top + height, 1);
        painter.Text(L10N.GetString("gui.arcminimaps.name"), textLeft, (int)(_top + Inset),
            MenuLegacyArt.DefaultLabel, false);
        MenuLegacyList.TextField(painter, _left + Inset, _nameTop, right - Inset, _nameTop + 18, _draft.Name,
            focus == NameRow, 1);
        if (!_draft.Waypoint.Death)
            DrawColours(painter, textLeft, focus == ColourRow);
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

    private void DrawColours(MenuPainter painter, int textLeft, bool focused)
    {
        painter.Text(L10N.GetString("gui.arcminimaps.color"), textLeft, (int)(_coloursTop - 11),
            MenuLegacyArt.DefaultLabel, false);
        var pen = new MapPen(painter, MapTheme.Of(MapSettings.Of(PlayerId)));
        for (int i = 0; i < Waypoint.Colours; i++)
        {
            float x = _left + Inset + i % ColoursAcross * SlotStep;
            float y = _coloursTop + i / ColoursAcross * SlotStep;
            bool chosen = i == _draft.Colour;
            MenuLegacyArt.Slot(painter, x, y, SlotSize, chosen, 1);
            pen.Banner(i, x + SlotSize / 2, y + SlotSize / 2, 16);
            if (chosen)
                Mark(painter, x, y, focused ? FocusedMark : ChosenMark);
        }
    }

    private static void Mark(MenuPainter painter, float x, float y, uint colour)
    {
        painter.Rect(x - 1, y - 1, x + SlotSize + 1, y + 1, colour);
        painter.Rect(x - 1, y + SlotSize - 1, x + SlotSize + 1, y + SlotSize + 1, colour);
        painter.Rect(x - 1, y + 1, x + 1, y + SlotSize - 1, colour);
        painter.Rect(x + SlotSize - 1, y + 1, x + SlotSize + 1, y + SlotSize - 1, colour);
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
        x1 = _left + PanelWidth - Inset;
        if (_draft.IsNew)
            return;
        float middle = (x0 + x1) / 2;
        if (row == SaveRow)
            x1 = middle - 2;
        else
            x0 = middle + 2;
    }

    private void Arrange()
    {
        bool colours = !_draft.Waypoint.Death;
        float height = (colours ? 60 : 0) + 86;
        float bottom = Math.Min(Frame.Bottom, Frame.Height - PromptRoom);
        _left = MathF.Floor((Frame.Width - PanelWidth) / 2);
        _top = MathF.Floor(Math.Max(LeastMargin, (bottom + LeastMargin - height) / 2));
        _nameTop = _top + 20;
        _coloursTop = _nameTop + 36;
        _placeTop = _nameTop + (colours ? 87 : 24);
        _buttonsTop = _placeTop + 13;
    }

    private int RowAt(float x, float y)
    {
        if (x < _left + Inset || x >= _left + PanelWidth - Inset)
            return -1;
        if (y >= _nameTop && y < _nameTop + 18)
            return NameRow;
        if (!_draft.Waypoint.Death && ColourAt(x, y) >= 0)
            return ColourRow;
        if (y < _buttonsTop || y >= _buttonsTop + ButtonHeight)
            return -1;
        ButtonSpan(SaveRow, out _, out float saveRight);
        return x < saveRight + 2 ? SaveRow : DeleteRow;
    }

    private int ColourAt(float x, float y)
    {
        int across = (int)((x - _left - Inset) / SlotStep);
        float below = y - _coloursTop;
        return below < 0 || below >= SlotStep * 2 || across >= ColoursAcross
            ? -1
            : (int)(below / SlotStep) * ColoursAcross + across;
    }

    private string PlaceText()
    {
        Waypoint place = _draft.Waypoint;
        return string.Format(CultureInfo.InvariantCulture, L10N.GetString("gui.arcminimaps.place"),
            place.X.ToString(CultureInfo.InvariantCulture), place.Y.ToString(CultureInfo.InvariantCulture),
            place.Z.ToString(CultureInfo.InvariantCulture));
    }

    private void Pick(int colour)
    {
        if (_draft.Colour == colour)
            return;
        _draft.Colour = colour;
        ConsoleUIController.Instance.PlayUISFX(SoundEvents.UIFocus);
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
