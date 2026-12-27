using System;

namespace ArcMinimaps.Waypoints;

internal static class WaypointIcons
{
    private static readonly string[] s_names =
    {
        "banner", "pin", "house", "star", "heart", "gem", "crown", "chest", "sword", "pickaxe", "skull", "flame",
        "tree", "fish", "boat", "portal",
    };

    internal static int Count => s_names.Length;
    internal static int Death => s_names.Length;

    internal static string NameOf(int icon) => s_names[icon];

    internal static int Find(string name) => Math.Max(0, Array.IndexOf(s_names, name));
}
