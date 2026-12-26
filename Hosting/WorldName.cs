using System;
using Arc.Api.Saving;
using Arc.Api.World;
using ConsolesForever.Nbt;
using ConsolesForever.Server;

namespace ArcMinimaps.Hosting;

internal sealed class WorldName : VersionedSavedData
{
    private const string File = "arcminimaps_world";
    private const string Key = "world";

    private WorldName(string id) : base(id)
    {
    }

    protected override int Version => 1;

    private Guid Value { get; set; }

    internal static Guid Of(MinecraftServer server)
    {
        WorldName name = PersistentStateManager.GetOrCreate(server.GetLevel(0), File, id => new WorldName(id));
        if (name.Value == Guid.Empty)
        {
            name.Value = Guid.NewGuid();
            name.SetDirty();
        }

        return name.Value;
    }

    protected override void Read(CompoundTag tag)
    {
        Value = Guid.TryParse(tag.GetString(Key), out Guid value) ? value : Guid.Empty;
    }

    protected override void Write(CompoundTag tag)
    {
        tag.PutString(Key, Value.ToString("N"));
    }
}
