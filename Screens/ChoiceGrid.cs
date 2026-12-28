using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Core;

namespace ArcMinimaps.Screens;

internal sealed class ChoiceGrid
{
    internal const int Across = 8;
    internal const int Down = 2;
    internal const int Count = Across * Down;
    private const float IconMargin = 5.5f;
    private const uint ChosenMark = 0xFF383838;
    private const uint HighlightMark = 0xFFFFFF00;
    private float _left;
    private float _top;
    private float _slot;
    private float _step;

    internal int Highlighted { get; set; }

    internal float IconSize => _slot - IconMargin;

    internal bool OnTop => Highlighted < Across;

    internal bool OnFirst => Highlighted % Across == 0;

    internal bool OnLast => Highlighted % Across == Across - 1;

    internal static float HeightOf(float width, float slot) => Step(width, slot) + slot;

    internal void Place(float left, float top, float width, float slot)
    {
        _left = left;
        _top = top;
        _slot = slot;
        _step = Step(width, slot);
    }

    internal int At(float x, float y)
    {
        float across = (x - _left) / _step;
        float down = (y - _top) / _step;
        return across < 0 || down < 0 || across >= Across || down >= Down ? -1 : (int)down * Across + (int)across;
    }

    internal bool Move(ControllerActionId action)
    {
        int across = Highlighted % Across;
        int row = Highlighted - across;
        int next = action switch
        {
            ControllerActionId.MenuLeft => row + (across + Across - 1) % Across,
            ControllerActionId.MenuRight => row + (across + 1) % Across,
            ControllerActionId.MenuUp when row > 0 => across,
            ControllerActionId.MenuDown when row == 0 => Across + across,
            _ => -1,
        };
        if (next < 0)
            return false;
        Highlighted = next;
        return true;
    }

    internal float CentreX(int choice) => _left + choice % Across * _step + _slot / 2;

    internal float CentreY(int choice) => _top + choice / Across * _step + _slot / 2;

    internal void DrawSlots(MenuPainter painter, int chosen)
    {
        for (int i = 0; i < Count; i++)
            MenuLegacyArt.Slot(painter, _left + i % Across * _step, _top + i / Across * _step, _slot, i == chosen, 1);
    }

    internal void DrawMarks(MenuPainter painter, int chosen, bool focused)
    {
        DrawMark(painter, chosen, ChosenMark);
        if (focused)
            DrawMark(painter, Highlighted, HighlightMark);
    }

    private void DrawMark(MenuPainter painter, int choice, uint colour)
    {
        float x = _left + choice % Across * _step;
        float y = _top + choice / Across * _step;
        painter.Rect(x - 1, y - 1, x + _slot + 1, y + 1, colour);
        painter.Rect(x - 1, y + _slot - 1, x + _slot + 1, y + _slot + 1, colour);
        painter.Rect(x - 1, y + 1, x + 1, y + _slot - 1, colour);
        painter.Rect(x + _slot - 1, y + 1, x + _slot + 1, y + _slot - 1, colour);
    }

    private static float Step(float width, float slot) => (width - slot) / (Across - 1);
}
