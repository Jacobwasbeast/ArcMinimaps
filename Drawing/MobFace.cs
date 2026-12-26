using System.Collections.Generic;
using ConsolesForever.Client.Gui.Components;

namespace ArcMinimaps.Drawing;

internal sealed class MobFace
{
    private const int Size = 8;
    private const uint Opaque = 0xFF000000;
    private readonly string _texture;
    private readonly uint _background;
    private readonly List<int[]> _parts;
    private MenuTexture _picture;

    internal MobFace(string texture, uint background, List<int[]> parts)
    {
        _texture = texture;
        _background = background;
        _parts = parts;
    }

    internal MenuTexture Picture => _picture ??= Load();

    internal void Release()
    {
        _picture?.Release();
        _picture = null;
    }

    private MenuTexture Load()
    {
        var picture = new MenuTexture();
        var source = new MenuPixels();
        if (!UIMenuArt.MenuLoadJavaImage(_texture, source))
            return picture;
        var face = new MenuPixels { Width = Size, Height = Size };
        face.Argb.Clear();
        for (int i = 0; i < Size * Size; i++)
            face.Argb.Add(_background);
        foreach (int[] part in _parts)
            Copy(source, face, part);
        picture.Upload(face, false, false);
        return picture;
    }

    private static void Copy(MenuPixels source, MenuPixels face, int[] part)
    {
        for (int y = 0; y < part[7]; y++)
        {
            for (int x = 0; x < part[6]; x++)
            {
                int fromX = part[0] + x * part[2] / part[6];
                int fromY = part[1] + y * part[3] / part[7];
                int toX = part[4] + x;
                int toY = part[5] + y;
                if (fromX >= source.Width || fromY >= source.Height || toX >= Size || toY >= Size)
                    continue;
                uint colour = source.Argb[fromY * source.Width + fromX];
                if (colour >> 24 != 0)
                    face.Argb[toY * Size + toX] = colour | Opaque;
            }
        }
    }
}
