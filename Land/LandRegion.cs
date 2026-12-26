using ConsolesForever.Nbt;

namespace ArcMinimaps.Land;

internal sealed class LandRegion
{
    internal const int Shift = 7;
    internal const int Size = 1 << Shift;
    internal const int Mask = Size - 1;
    private const int Version = 1;
    private const string VersionKey = "version";
    private const string LandKey = "land";
    private readonly ushort[] _land = new ushort[Size * Size];

    internal LandRegion(int x, int z)
    {
        X = x;
        Z = z;
    }

    internal int X { get; }
    internal int Z { get; }
    internal bool Changed { get; set; }
    internal long LastUsed { get; set; }
    internal long LastSaved { get; set; }

    internal ushort Get(int x, int z) => _land[(z & Mask) << Shift | x & Mask];

    internal bool Set(int x, int z, ushort colour)
    {
        int index = (z & Mask) << Shift | x & Mask;
        if (_land[index] == colour)
            return false;
        _land[index] = colour;
        Changed = true;
        return true;
    }

    internal CompoundTag Write()
    {
        var bytes = new byte[_land.Length * 2];
        for (int i = 0; i < _land.Length; i++)
        {
            bytes[i * 2] = (byte)(_land[i] >> 8);
            bytes[i * 2 + 1] = (byte)_land[i];
        }

        var tag = new CompoundTag();
        tag.PutInt(VersionKey, Version);
        tag.PutByteArray(LandKey, bytes);
        return tag;
    }

    internal void Read(CompoundTag tag)
    {
        byte[] bytes = tag.GetByteArray(LandKey);
        if (tag.GetInt(VersionKey) != Version || bytes.Length != _land.Length * 2)
            return;
        for (int i = 0; i < _land.Length; i++)
            _land[i] = (ushort)(bytes[i * 2] << 8 | bytes[i * 2 + 1]);
    }
}
