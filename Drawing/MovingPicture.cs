using ConsolesForever.Client.Gui.Components;

namespace ArcMinimaps.Drawing;

internal sealed class MovingPicture
{
    private readonly MenuPixels _source;
    private readonly SmoothPicture[] _byScale = new SmoothPicture[SmoothPicture.LargestScale + 1];

    internal MovingPicture(MenuPixels source)
    {
        _source = source;
    }

    internal void Draw(MenuPainter painter, float x, float y, float size)
    {
        int scale = SmoothPicture.ScaleFor(painter, size, _source.Width);
        SmoothPicture picture = _byScale[scale] ??= new SmoothPicture(_source, scale);
        picture.Draw(painter, x, y, size);
    }

    internal void Release()
    {
        foreach (SmoothPicture picture in _byScale)
            picture?.Release();
    }
}
