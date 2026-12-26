using System;
using Arc;
using ArcMinimaps.Screens;
using ConsolesForever.Client;
using ConsolesForever.Client.Gui.Components.Touch;
using ConsolesForever.Client.Players;

namespace ArcMinimaps.Hud;

[Mixin(typeof(TouchControls))]
public static class MinimapTapHooks
{
    private const float TapTravel = 10.0f;
    private const long TapMilliseconds = 300;

    [Inject("End", At.Head)]
    public static void OpenMap(Minecraft minecraft, TouchFinger finger, long now, ref CallbackInfo ci)
    {
        if (finger.Role is not (TouchRole.Look or TouchRole.Stick) || finger.Holding || finger.Travel > TapTravel ||
            now - finger.Start > TapMilliseconds)
            return;
        LocalPlayer player = minecraft.Player as LocalPlayer;
        if (player == null || !MinimapHud.Contains(player.UserIndex, finger.ScreenX, finger.ScreenY))
            return;
        finger.Role = TouchRole.None;
        MapScreens.OpenMap(player.UserIndex);
    }
}
