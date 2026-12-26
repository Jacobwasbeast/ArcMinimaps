using ArcMinimaps.Waypoints;

namespace ArcMinimaps.Screens;

internal sealed class WaypointDraft
{
    internal WaypointDraft(Waypoint waypoint, bool isNew)
    {
        Waypoint = waypoint;
        IsNew = isNew;
        Name = waypoint.Name;
        Colour = waypoint.Colour;
    }

    internal Waypoint Waypoint { get; }
    internal bool IsNew { get; }
    internal string Name { get; set; }
    internal int Colour { get; set; }
}
