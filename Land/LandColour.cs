namespace ArcMinimaps.Land;

internal static class LandColour
{
    internal const ushort Unexplored = 0;
    private const ushort Darkest = 0x0841;

    internal static ushort Pack(int red, int green, int blue)
    {
        ushort packed = (ushort)((red >> 3) << 11 | (green >> 2) << 5 | blue >> 3);
        return packed == Unexplored ? Darkest : packed;
    }

    internal static int Unpack(ushort packed)
    {
        int red = packed >> 11;
        int green = packed >> 5 & 63;
        int blue = packed & 31;
        return unchecked((int)0xFF000000) | (red << 3 | red >> 2) << 16 | (green << 2 | green >> 4) << 8 |
               (blue << 3 | blue >> 2);
    }
}
