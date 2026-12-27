namespace ArcMinimaps.Waypoints;

internal static class WaypointColours
{
    internal const int Count = 16;
    internal const uint DeathBeam = 0xD02020;

    private static readonly uint[] s_beams =
    {
        0xF9FFFE, 0xF9801D, 0xC74EBD, 0x3AB3DA, 0xFED83D, 0x80C71F, 0xF38BAA, 0x474F52,
        0x9D9D97, 0x169C9C, 0x8932B8, 0x3C44AA, 0x835432, 0x5E7C16, 0xB02E26, 0x1D1D21,
    };

    private static readonly uint[] s_icons =
    {
        0xE8ECEE, 0xF9801D, 0xC74EBD, 0x3AB3DA, 0xFED83D, 0x80C71F, 0xF38BAA, 0x5C666A,
        0x9D9D97, 0x169C9C, 0x8932B8, 0x3C44AA, 0x835432, 0x5E7C16, 0xB02E26, 0x3A3A44,
    };

    internal static uint Beam(int colour) => s_beams[colour];

    internal static uint Icon(int colour) => s_icons[colour];
}
