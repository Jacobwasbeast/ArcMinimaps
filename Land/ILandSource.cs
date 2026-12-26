namespace ArcMinimaps.Land;

internal interface ILandSource
{
    int Changes { get; }

    ushort Get(int x, int z);
}
