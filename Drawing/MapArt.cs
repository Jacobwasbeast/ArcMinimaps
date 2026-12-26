using System.Collections.Generic;
using ConsolesForever.Client.Gui.Components;

namespace ArcMinimaps.Drawing;

internal static class MapArt
{
    private const string Folder = "arcminimaps/textures/gui/";
    private const string IconsKey = "minecraft/textures/map/map_icons.png";
    private static readonly Dictionary<string, MenuTexture> s_loaded = new();

    internal static MenuTexture Icons => Load(IconsKey);

    internal static MenuTexture Get(string name, MapTheme theme) => Load(Folder + name + theme.ArtSuffix + ".png");

    internal static void Release()
    {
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
