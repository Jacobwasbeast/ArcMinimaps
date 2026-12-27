using System.Collections.Generic;
using ConsolesForever.Client.Gui.Components;

namespace ArcMinimaps.Drawing;

internal static class MapArt
{
    private const string Folder = "arcminimaps/textures/gui/";
    private const string IconsKey = "minecraft/textures/map/map_icons.png";
    private const int IconsAcross = 16;
    private static readonly Dictionary<string, MenuTexture> s_loaded = new();
    private static readonly Dictionary<string, MovingPicture> s_pointers = new();
    private static readonly Dictionary<int, MovingPicture> s_icons = new();

    internal static MenuTexture Icons => Load(IconsKey);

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

    internal static MovingPicture Icon(int icon)
    {
        if (s_icons.TryGetValue(icon, out MovingPicture picture))
            return picture;
        var sheet = new MenuPixels();
        if (UIMenuArt.MenuLoadJavaImage(IconsKey, sheet))
            picture = new MovingPicture(Cut(sheet, icon));
        s_icons.Add(icon, picture);
        return picture;
    }

    internal static void Release()
    {
        foreach (MovingPicture pointer in s_pointers.Values)
            pointer?.Release();
        foreach (MovingPicture icon in s_icons.Values)
            icon?.Release();
        s_pointers.Clear();
        s_icons.Clear();
        foreach (MenuTexture texture in s_loaded.Values)
            texture.Release();
        s_loaded.Clear();
    }

    private static MenuPixels Cut(MenuPixels sheet, int icon)
    {
        int size = sheet.Width / IconsAcross;
        int left = icon % IconsAcross * size;
        int top = icon / IconsAcross * size;
        var pixels = new MenuPixels { Width = size, Height = size };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
                pixels.Argb.Add(sheet.Argb[(top + y) * sheet.Width + left + x]);
        }

        return pixels;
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
