using System;
using Arc.Api.Client.Rendering;
using ArcMinimaps.Settings;
using ArcMinimaps.Waypoints;
using ConsolesForever.Client;
using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Client.Gui.Hud;
using ConsolesForever.Client.Gui.Scenes;
using ConsolesForever.Client.Gui.Screens;
using ConsolesForever.Client.Players;
using ConsolesForever.Client.Renderer.State;
using ConsolesForever.Network;
using ConsolesForever.Platform;

namespace ArcMinimaps.Hud;

internal static class MinimapHud
{
    private const float LeastMargin = 4.0f;
    private const float EffectsGap = 3.0f;
    private const float NameHeight = 13.0f;
    private const float SignRoom = 8.0f;
    private const int HiddenAfterTicks = 2;
    private static readonly MinimapView[] s_views = new MinimapView[GameNetworkManager.MaxLocalPlayers];
    private static readonly MenuRect[] s_places = new MenuRect[GameNetworkManager.MaxLocalPlayers];
    private static readonly int[] s_drawn = new int[GameNetworkManager.MaxLocalPlayers];

    internal static void Draw(HudDrawContext context, float delta)
    {
        Minecraft client = Minecraft.GetInstance();
        int pad = context.PlayerId;
        LocalPlayer player = client.LocalPlayers[pad];
        if (player?.Level == null || MapSession.Current == null)
            return;
        MapSettings settings = MapSettings.Of(pad);
        MenuPainter painter = context.GetPainter();
        bool small = player.Viewport != (int)ViewportType.FullScreen;
        if (settings.Has(MapOptions.WorldWaypoints))
            WaypointSigns.Draw(context, player, settings, small);
        if (!settings.Has(MapOptions.ShowMinimap) || ChatScreen.IsOpen(pad))
            return;

        HUDScene hud = ConsoleUIController.Instance.Groups[(int)ConsoleUIController.Instance.GetGroup(pad)].Hud;
        HudArea area = hud.Area;
        int size = MinimapView.SizeOf(settings, small);
        float left = Math.Max(area.Left, LeastMargin);
        float right = context.ScaledWidth - Math.Max(area.Right, LeastMargin);
        int corner = C4JInput.Instance.UsesTouch(pad) ? 0 : settings.Get(MapOptions.Corner);
        bool onRight = (corner & 1) != 0;
        bool atBottom = (corner & 2) != 0;
        float plate = !small && settings.Has(MapOptions.Coordinates) ? MinimapView.PlateRoom : 0;
        float x = MathF.Round(onRight ? right - size : left);
        float top = Math.Max(area.Top, LeastMargin);
        if (onRight && hud.State.DisplayName.Length > 0)
            top = Math.Max(top, area.Top + NameHeight);
        if (onRight && hud.State.Effects.Count > 0)
            top = Math.Max(top, hud.Painter.EffectsBottom(hud.State, area) + EffectsGap);
        float y = MathF.Round(atBottom
            ? context.ScaledHeight - Math.Max(area.Bottom, LeastMargin) - size - plate
            : top);
        s_places[pad] = new MenuRect { X0 = (int)x, Y0 = (int)y, X1 = (int)x + size, Y1 = (int)y + size };
        s_drawn[pad] = client.Ticks;
        View(pad).Draw(painter, player, delta, settings, x, y, small, onRight ? LeastMargin : x - 1,
            onRight ? x + size + 1 : context.ScaledWidth - LeastMargin);
    }

    internal static MinimapView View(int pad) => s_views[pad] ??= new MinimapView();

    internal static bool Contains(int pad, float screenX, float screenY)
    {
        if (!Shown(pad))
            return false;
        MenuFrame frame = ConsoleUIController.Instance.Groups[(int)ConsoleUIController.Instance.GetGroup(pad)].Hud
            .HudFrame;
        return Inside(s_places[pad], (screenX - frame.OriginX) / frame.Unit, (screenY - frame.OriginY) / frame.Unit, 0);
    }

    internal static bool Covers(int pad, float x, float y) => Shown(pad) && Inside(s_places[pad], x, y, SignRoom);

    private static bool Shown(int pad) => Minecraft.GetInstance().Ticks - s_drawn[pad] <= HiddenAfterTicks;

    private static bool Inside(MenuRect place, float x, float y, float room)
    {
        return x >= place.X0 - room && x < place.X1 + room && y >= place.Y0 - room && y < place.Y1 + room;
    }

    internal static void Release()
    {
        for (int pad = 0; pad < s_views.Length; pad++)
        {
            s_views[pad]?.Release();
            s_views[pad] = null;
        }
    }
}
