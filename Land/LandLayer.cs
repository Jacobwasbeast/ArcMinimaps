using System.Collections.Generic;
using System.Globalization;
using Arc.Api.Saving;
using ConsolesForever.Nbt;

namespace ArcMinimaps.Land;

internal sealed class LandLayer : ILandSource
{
    private const string Suffix = ".land";
    private const int RegionsKept = 1024;
    private const int RegionsKeptSlow = 96;
    private readonly string _folder;
    private readonly Dictionary<long, LandRegion> _regions = new();
    private readonly HashSet<long> _saved = new();
    private LandRegion _last;
    private long? _missing;
    private long _uses;
    private long _saves;

    internal LandLayer(string folder)
    {
        _folder = folder;
        foreach (string name in MapFiles.Names(folder, Suffix))
        {
            int split = name.IndexOf('_');
            if (split > 0 && TryNumber(name.Substring(0, split), out int x) &&
                TryNumber(name.Substring(split + 1), out int z))
                _saved.Add(Key(x, z));
        }
    }

    public int Changes { get; private set; }

    public ushort Get(int x, int z)
    {
        return Find(x >> LandRegion.Shift, z >> LandRegion.Shift, false)?.Get(x, z) ?? LandColour.Unexplored;
    }

    internal void Set(int x, int z, ushort colour)
    {
        if (Find(x >> LandRegion.Shift, z >> LandRegion.Shift, true).Set(x, z, colour))
            Changes++;
    }

    internal void SaveOne()
    {
        LandRegion next = null;
        foreach (LandRegion region in _regions.Values)
        {
            if (region.Changed && (next == null || region.LastSaved < next.LastSaved))
                next = region;
        }

        if (next != null)
            Save(next);
    }

    internal void SaveAll()
    {
        foreach (LandRegion region in _regions.Values)
        {
            if (region.Changed)
                Save(region);
        }
    }

    private LandRegion Find(int x, int z, bool create)
    {
        if (_last != null && _last.X == x && _last.Z == z)
            return _last;
        long key = Key(x, z);
        if (!create && _missing == key)
            return null;
        if (!_regions.TryGetValue(key, out LandRegion region))
        {
            if (!create && !_saved.Contains(key))
            {
                _missing = key;
                return null;
            }

            _missing = null;
            MakeRoom();
            region = new LandRegion(x, z);
            CompoundTag tag = SavedFiles.ReadTag(Path(x, z));
            if (tag != null)
                region.Read(tag);
            _regions.Add(key, region);
        }

        region.LastUsed = ++_uses;
        _last = region;
        return region;
    }

    private void MakeRoom()
    {
        if (_regions.Count < (WorkBudget.SlowDevice ? RegionsKeptSlow : RegionsKept))
            return;
        LandRegion oldest = null;
        foreach (LandRegion region in _regions.Values)
        {
            if (oldest == null || region.LastUsed < oldest.LastUsed)
                oldest = region;
        }

        if (oldest!.Changed)
            Save(oldest);
        _regions.Remove(Key(oldest.X, oldest.Z));
        if (_last == oldest)
            _last = null;
    }

    private void Save(LandRegion region)
    {
        region.LastSaved = ++_saves;
        SavedFiles.Write(Path(region.X, region.Z), region.Write());
        region.Changed = false;
        _saved.Add(Key(region.X, region.Z));
    }

    private string Path(int x, int z)
    {
        return _folder + "/" + x.ToString(CultureInfo.InvariantCulture) + "_" +
               z.ToString(CultureInfo.InvariantCulture) + Suffix;
    }

    private static bool TryNumber(string text, out int number)
    {
        return int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);
    }

    private static long Key(int x, int z) => (long)x << 32 | (uint)z;
}
