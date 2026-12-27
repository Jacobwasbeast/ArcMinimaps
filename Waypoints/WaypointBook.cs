using System.Collections.Generic;
using Arc.Api.Saving;
using ConsolesForever.Nbt;

namespace ArcMinimaps.Waypoints;

internal sealed class WaypointBook
{
    private const int Version = 1;
    private const string VersionTag = "version";
    private const string ListTag = "waypoints";
    private readonly string _path;
    private readonly List<Waypoint> _waypoints = new();

    internal WaypointBook(string path)
    {
        _path = path;
        CompoundTag tag = SavedFiles.ReadTag(path);
        if (tag == null || tag.GetInt(VersionTag) != Version)
            return;
        ListTag saved = tag.GetList(ListTag, Tag.TagCompound);
        for (int i = 0; i < saved.Size(); i++)
            _waypoints.Add(Waypoint.Read(saved.GetCompound(i)));
    }

    internal int Changes { get; private set; }

    internal void Collect(string place, bool deaths, List<Waypoint> found)
    {
        found.Clear();
        for (int i = 0; i < _waypoints.Count; i++)
        {
            Waypoint waypoint = _waypoints[i];
            if (waypoint.Place == place && (deaths || !waypoint.Death))
                found.Add(waypoint);
        }
    }

    internal int CountNamed()
    {
        int count = 0;
        for (int i = 0; i < _waypoints.Count; i++)
        {
            if (!_waypoints[i].Death)
                count++;
        }

        return count;
    }

    internal void Add(Waypoint waypoint)
    {
        if (waypoint.Death)
        {
            _waypoints.RemoveAll(other => other.Death);
            _waypoints.Add(waypoint);
        }
        else
        {
            int end = _waypoints.Count;
            while (end > 0 && _waypoints[end - 1].Death)
                end--;
            _waypoints.Insert(end, waypoint);
        }

        Save();
    }

    internal void Remove(Waypoint waypoint)
    {
        _waypoints.Remove(waypoint);
        Save();
    }

    internal void Save()
    {
        Changes++;
        var saved = new ListTag();
        for (int i = 0; i < _waypoints.Count; i++)
            saved.Add(_waypoints[i].Write());
        var tag = new CompoundTag();
        tag.PutInt(VersionTag, Version);
        tag.Put(ListTag, saved);
        SavedFiles.Write(_path, tag);
    }
}
