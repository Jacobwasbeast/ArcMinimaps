using System.Collections.Generic;

namespace ArcMinimaps.Settings;

internal static class MapOptions
{
    internal static MapOption ShowMinimap { get; } = Switch("show_minimap");
    internal static MapOption Theme { get; } = new("theme", 0, "treasure", "star");
    internal static MapOption Shape { get; } = new("frame", 0, "square", "compass");
    internal static MapOption FrameSize { get; } = new("frame_size", 1, "wide", "slim", "thin");
    internal static MapOption MapSize { get; } = new("map_size", 1, "small", "medium", "large");
    internal static MapOption Zoom { get; } = new("zoom", 1, "close", "normal", "far", "farthest");

    internal static MapOption Corner { get; } =
        new("corner", 0, "top_left", "top_right", "bottom_left", "bottom_right");

    internal static MapOption Coordinates { get; } = Switch("coordinates");
    internal static MapOption Players { get; } = Switch("players");
    internal static MapOption Animals { get; } = Switch("animals");
    internal static MapOption Monsters { get; } = Switch("monsters");
    internal static MapOption Caves { get; } = Switch("caves");
    internal static MapOption WorldWaypoints { get; } = Switch("world_waypoints");
    internal static MapOption LastDeath { get; } = Switch("last_death");

    internal static List<MapOption> All { get; } = new()
    {
        ShowMinimap, Theme, Shape, FrameSize, MapSize, Zoom, Corner, Coordinates, Players, Animals, Monsters, Caves,
        WorldWaypoints, LastDeath,
    };

    private static MapOption Switch(string id) => new(id, 1);
}
