using ConsolesForever.Nbt;

namespace ArcMinimaps.Waypoints;

internal sealed class Waypoint
{
    internal const int Colours = 16;
    private const string NameTag = "name";
    private const string PlaceTag = "dimension";
    private const string XTag = "x";
    private const string YTag = "y";
    private const string ZTag = "z";
    private const string ColourTag = "color";
    private const string DeathTag = "death";

    private static readonly uint[] s_beams =
    {
        0xF9FFFE, 0xF9801D, 0xC74EBD, 0x3AB3DA, 0xFED83D, 0x80C71F, 0xF38BAA, 0x474F52,
        0x9D9D97, 0x169C9C, 0x8932B8, 0x3C44AA, 0x835432, 0x5E7C16, 0xB02E26, 0x1D1D21,
    };

    private const uint DeathBeam = 0xD02020;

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
    internal bool Death { get; init; }
    internal uint Beam => Death ? DeathBeam : s_beams[Colour];

    internal static Waypoint Read(CompoundTag tag)
    {
        int colour = tag.GetInt(ColourTag);
        return new Waypoint(tag.GetString(PlaceTag), tag.GetInt(XTag), tag.GetInt(YTag), tag.GetInt(ZTag))
        {
            Name = tag.GetString(NameTag),
            Colour = (uint)colour < Colours ? colour : 0,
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
        tag.PutBoolean(DeathTag, Death);
        return tag;
    }
}
