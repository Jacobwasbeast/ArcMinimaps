using Arc.Api.Client.Screen;
using Arc.Api.Util;
using ArcMinimaps.Waypoints;
using ConsolesForever.Client;
using ConsolesForever.Client.Players;

namespace ArcMinimaps.Screens;

internal static class MapScreens
{
    private static ClientScreenType s_map;
    private static ClientScreenType s_options;
    private static ClientScreenType s_waypoint;

    internal static int MapId => s_map.SceneId;
    internal static int OptionsId => s_options.SceneId;
    internal static int WaypointId => s_waypoint.SceneId;

    internal static void Register()
    {
        s_map = ClientScreenType.Register(new Identifier(Minimaps.Id, "map"),
            (pad, data, layer) => new MapScene(pad, layer));
        s_options = ClientScreenType.Register(new Identifier(Minimaps.Id, "options"),
            (pad, data, layer) => new MapOptionsScene(pad, layer));
        s_waypoint = ClientScreenType.Register(new Identifier(Minimaps.Id, "waypoint"),
            (pad, data, layer) => new WaypointScene(pad, layer, (WaypointDraft)data));
    }

    internal static void OpenMap(int pad)
    {
        LocalPlayer player = Minecraft.GetInstance().LocalPlayers[pad];
        if (MapSession.Current != null && player?.Level != null)
            s_map.Open(pad);
    }

    internal static void OpenOptions(int pad)
    {
        s_options.Open(pad);
    }

    internal static void OpenWaypoint(int pad, Waypoint waypoint, bool isNew)
    {
        s_waypoint.Open(pad, new WaypointDraft(waypoint, isNew));
    }
}
