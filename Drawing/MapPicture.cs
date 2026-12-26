using System.Globalization;
using Arc.Api.Client.Rendering;
using Arc.Api.Util;
using ConsolesForever.Client;
using ConsolesForever.Client.Renderer.Textures;
using ConsolesForever.Core;

namespace ArcMinimaps.Drawing;

internal sealed class MapPicture
{
    private static int s_made;
    private readonly DynamicTexture _texture;
    private readonly Identifier _id;
    private readonly string _name;

    internal MapPicture(int width, int height)
    {
        _texture = new DynamicTexture(new DynamicImage(width, height));
        string path = "picture/" + (++s_made).ToString(CultureInfo.InvariantCulture);
        _id = new Identifier(Minimaps.Id, path);
        _name = Minimaps.Id + ":" + path;
        DynamicTextures.Register(_id, _texture);
    }

    internal int Width => _texture.Image.Width;
    internal int Height => _texture.Image.Height;
    internal int OriginX { get; set; }
    internal int OriginZ { get; set; }
    internal int Step { get; set; } = 1;
    internal bool Ready { get; private set; }
    internal int TextureId => Minecraft.GetInstance().Textures.LoadTexture(TextureName.Unindexed, _name);

    internal void Set(int x, int y, int colour)
    {
        _texture.Image.SetPixel(x, y, colour);
    }

    internal void Show()
    {
        _texture.Upload();
        Ready = true;
    }

    internal void Release()
    {
        DynamicTextures.Destroy(_id);
    }
}
