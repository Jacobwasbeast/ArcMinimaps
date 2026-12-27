using System.Collections.Generic;
using ConsolesForever.Client.Gui.Components;

namespace ArcMinimaps.Drawing;

internal static class MapArt
{
    private const string Folder = "arcminimaps/textures/gui/";
    private static readonly Dictionary<string, MenuTexture> s_loaded = new();
    private static readonly Dictionary<string, MovingPicture> s_pointers = new();

    internal static MenuTexture Get(string name, MapTheme theme) => Load(Folder + name + theme.ArtSuffix + ".png");

    internal static MovingPicture Pointer(MapTheme theme)
    {
        if (s_pointers.TryGetValue(theme.ArtSuffix, out MovingPicture pointer))
            return pointer;
        var pixels = new MenuPixels();
        if (UIMenuArt.MenuLoadJavaImage(Folder + "pointer" + theme.ArtSuffix + ".png", pixels))
            pointer = new MovingPicture(pixels);
        s_pointers.Add(theme.ArtSuffix, pointer);
        return pointer;
    }

    internal static void Release()
    {
        foreach (MovingPicture pointer in s_pointers.Values)
            pointer?.Release();
        s_pointers.Clear();
        MarkerArt.Release();
        foreach (MenuTexture texture in s_loaded.Values)
            texture.Release();
        s_loaded.Clear();
    }

    private static MenuTexture Load(string key)
    {
        if (s_loaded.TryGetValue(key, out MenuTexture texture))
            return texture;
        texture = new MenuTexture();
        var pixels = new MenuPixels();
        if (UIMenuArt.MenuLoadJavaImage(key, pixels))
            texture.Upload(pixels, false, false);
        s_loaded.Add(key, texture);
        return texture;
    }
}
