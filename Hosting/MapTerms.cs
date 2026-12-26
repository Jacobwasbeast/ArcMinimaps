using Arc.Api.Networking;
using Arc.Api.Util;

namespace ArcMinimaps.Hosting;

internal sealed class MapTerms
{
    internal static readonly Identifier Channel = new("arcminimaps:terms");

    internal MapTerms(string world, bool monsters, bool caves)
    {
        World = world;
        Monsters = monsters;
        Caves = caves;
    }

    internal string World { get; }
    internal bool Monsters { get; }
    internal bool Caves { get; }

    internal static MapTerms Read(PacketByteBuf buffer)
    {
        return new MapTerms(buffer.ReadUuid().ToString("N"), buffer.ReadBoolean(), buffer.ReadBoolean());
    }

    internal static PacketByteBuf Write(System.Guid world, bool monsters, bool caves)
    {
        PacketByteBuf buffer = PacketByteBufs.Create();
        buffer.WriteUuid(world);
        buffer.WriteBoolean(monsters);
        buffer.WriteBoolean(caves);
        return buffer;
    }
}
