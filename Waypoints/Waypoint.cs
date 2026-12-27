using ConsolesForever.Nbt;

namespace ArcMinimaps.Waypoints;

internal sealed class Waypoint
{
    private const string NameTag = "name";
    private const string PlaceTag = "dimension";
    private const string XTag = "x";
    private const string YTag = "y";
    private const string ZTag = "z";
    private const string ColourTag = "color";
    private const string IconTag = "icon";
    private const string DeathTag = "death";

    internal Waypoint(string place, int x, int y, int z)
    {
        Place = place;
        X = x;
        Y = y;
        Z = z;
    }

    internal string Name { get; set; } = "";
    internal string Place { get; }
    internal int X { get; }
    internal int Y { get; }
    internal int Z { get; }
    internal int Colour { get; set; }
    internal int Icon { get; set; }
    internal bool Death { get; init; }
    internal uint Beam => Death ? WaypointColours.DeathBeam : WaypointColours.Beam(Colour);

    internal static Waypoint Read(CompoundTag tag)
    {
        int colour = tag.GetInt(ColourTag);
        return new Waypoint(tag.GetString(PlaceTag), tag.GetInt(XTag), tag.GetInt(YTag), tag.GetInt(ZTag))
        {
            Name = tag.GetString(NameTag),
            Colour = (uint)colour < WaypointColours.Count ? colour : 0,
            Icon = WaypointIcons.Find(tag.GetString(IconTag)),
            Death = tag.GetBoolean(DeathTag),
        };
    }

    internal CompoundTag Write()
    {
        var tag = new CompoundTag();
        tag.PutString(NameTag, Name);
        tag.PutString(PlaceTag, Place);
        tag.PutInt(XTag, X);
        tag.PutInt(YTag, Y);
        tag.PutInt(ZTag, Z);
        tag.PutInt(ColourTag, Colour);
        tag.PutString(IconTag, WaypointIcons.NameOf(Icon));
        tag.PutBoolean(DeathTag, Death);
        return tag;
    }
}
