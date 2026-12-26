using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using ConsolesForever.Nbt;
using ConsolesForever.Platform;
using ConsolesForever.Util.Io;

namespace ArcMinimaps.Land;

internal static class MapFiles
{
    private const string CopySuffix = ".copy";
    private const int HeaderSize = 4;
    private const uint LargestFile = 1 << 24;
    internal static CompoundTag Read(string path)
    {
        return Unpack(ReadBytes(path)) ?? Unpack(ReadBytes(path + CopySuffix));
    }

    internal static bool Write(string path, CompoundTag tag)
    {
        byte[] bytes = Pack(tag);
        return bytes != null && WriteBytes(path + CopySuffix, bytes) && WriteBytes(path, bytes) &&
               WriteBytes(path + CopySuffix, Array.Empty<byte>());
    }

    private static CompoundTag Unpack(byte[] file)
    {
        if (file == null || file.Length <= HeaderSize)
            return null;
        uint size = BinaryPrimitives.ReadUInt32BigEndian(file);
        if (size > LargestFile)
            return null;
        var bytes = new byte[size];
        uint length = size;
        return Zlib.Uncompress(bytes, ref length, file.AsSpan(HeaderSize)) == Zlib.ZOk && length == size
            ? NbtIo.Decompress(bytes)
            : null;
    }

    private static byte[] Pack(CompoundTag tag)
    {
        byte[] bytes = NbtIo.Compress(tag);
        uint length = Zlib.CompressBound((uint)bytes.Length);
        var file = new byte[HeaderSize + length];
        BinaryPrimitives.WriteUInt32BigEndian(file, (uint)bytes.Length);
        if (Zlib.Compress(file.AsSpan(HeaderSize), ref length, bytes) != Zlib.ZOk)
            return null;
        Array.Resize(ref file, HeaderSize + (int)length);
        return file;
    }

    private static byte[] ReadBytes(string path)
    {
        FileApi files = GamePlatform.FileApi;
        int file = files.CreateFileA(path, FileApi.GenericRead, 0, null, FileApi.OpenExisting,
            FileApi.FileAttributeNormal, 0);
        if (file == FileApi.InvalidHandleValue)
            return null;
        uint size = files.GetFileSize(file);
        var bytes = new byte[size];
        bool complete = files.ReadFile(file, bytes, size, out uint read) != 0 && read == size;
        files.CloseHandle(file);
        return complete ? bytes : null;
    }

    private static bool WriteBytes(string path, byte[] bytes)
    {
        FileApi files = GamePlatform.FileApi;
        int slash = path.LastIndexOf('/');
        if (slash > 0)
            CreateFolder(path.Substring(0, slash));
        int file = files.CreateFileA(path, FileApi.GenericWrite, 0, null, FileApi.CreateAlways,
            FileApi.FileAttributeNormal, 0);
        if (file == FileApi.InvalidHandleValue)
            return false;
        bool complete = bytes.Length == 0 ||
                        files.WriteFile(file, bytes, (uint)bytes.Length, out uint written) != 0 &&
                        written == bytes.Length;
        files.CloseHandle(file);
        return complete;
    }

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

    private static void CreateFolder(string folder)
    {
        if (IsFolder(folder))
            return;
        int slash = folder.LastIndexOf('/');
        if (slash > 0)
            CreateFolder(folder.Substring(0, slash));
        GamePlatform.FileApi.CreateDirectoryA(folder, null);
    }
}
