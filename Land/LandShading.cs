using System;

namespace ArcMinimaps.Land;

internal static class LandShading
{
    private const float Saturation = 1.22f;
    private const float Brightest = 0.84f;
    private const float Exposure = 1.045f;
    private const float PaperShare = 0.05f;
    private const float PaperRed = 0.84f;
    private const float PaperGreen = 0.75f;
    private const float PaperBlue = 0.59f;
    private const int SeaLevel = 66;

    internal static float Light(int height, int west, int north, int northWest, int southEast, int farNorthWest)
    {
        float slope = (height - west) * 0.55f + (height - north) * 0.7f - (southEast - northWest) * 0.12f;
        float rise = (height - farNorthWest) * 0.035f;
        return 1.0f + MathF.Tanh(slope * 0.42f) * 0.22f + MathF.Tanh(rise) * 0.16f +
               Math.Clamp((height - SeaLevel) * 0.0035f, -0.06f, 0.14f);
    }

    internal static ushort Finish(SurfaceColours surface, float light)
    {
        float grey = (surface.Red + surface.Green + surface.Blue) / 3.0f;
        float strongest = MathF.Max(surface.Red, MathF.Max(surface.Green, surface.Blue));
        float peak = MathF.Max(0.01f, grey + (strongest - grey) * Saturation);
        float scale = MathF.Min(1.0f, Brightest / peak) * light * Exposure;
        return LandColour.Pack(Channel(surface.Red, grey, scale, PaperRed),
            Channel(surface.Green, grey, scale, PaperGreen), Channel(surface.Blue, grey, scale, PaperBlue));
    }

    private static int Channel(float value, float grey, float scale, float paper)
    {
        float shown = (grey + (value - grey) * Saturation) * scale + paper * PaperShare;
        return (int)Math.Clamp(shown * 255.0f, 0.0f, 255.0f);
    }
}
