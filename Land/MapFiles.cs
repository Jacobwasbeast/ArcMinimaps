using System;
using System.Collections.Generic;
using ConsolesForever.Platform;

namespace ArcMinimaps.Land;

internal static class MapFiles
{
    internal static List<string> Names(string folder, string suffix)
    {
        var names = new List<string>();
        var entries = new List<FSDirEntry>();
        if (!IsFolder(folder) || !GamePlatform.FileApi.ListFolder(folder, entries))
            return names;
        for (int i = 0; i < entries.Count; i++)
        {
            string name = entries[i].Name;
            if (!entries[i].IsDirectory && name.EndsWith(suffix, StringComparison.Ordinal))
                names.Add(name.Substring(0, name.Length - suffix.Length));
        }

        return names;
    }

    private static bool IsFolder(string path)
    {
        uint attributes = GamePlatform.FileApi.GetFileAttributesA(path);
        return attributes != FileApi.InvalidFileAttributes && (attributes & FileApi.FileAttributeDirectory) != 0;
    }
}
