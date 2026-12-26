using Arc;
using ArcMinimaps.Hosting;

namespace ArcMinimaps;

public sealed class Minimaps : IModInitializer
{
    internal const string Id = "arcminimaps";

    public void OnInitialize()
    {
        MapHost.Register();
    }
}
