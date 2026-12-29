using Arc.Api.Configuration;

namespace ArcMinimaps.Settings;

internal sealed class MapSettings
{
    private static readonly PlayerSettings<MapSettings> s_players = new(Minimaps.Id, file => new MapSettings(file));
    private readonly ModSettings _file;
    private readonly int[] _values = new int[MapOptions.All.Count];

    private MapSettings(ModSettings file)
    {
        _file = file;
        for (int i = 0; i < _values.Length; i++)
        {
            MapOption option = MapOptions.All[i];
            _values[i] = option.IsSwitch ? file.GetBoolean(option.Id, option.Fallback != 0) ? 1 : 0
                : file.GetInt(option.Id, option.Fallback, 0, option.Highest);
        }
    }

    internal int Changes { get; private set; }

    internal static MapSettings Of(int pad) => s_players.Get(pad);

    internal int Get(MapOption option) => _values[MapOptions.All.IndexOf(option)];

    internal bool Has(MapOption option) => Get(option) != 0;

    internal void Set(MapOption option, int value)
    {
        int index = MapOptions.All.IndexOf(option);
        if (_values[index] == value)
            return;
        _values[index] = value;
        Changes++;
        if (option.IsSwitch)
            _file.Set(option.Id, value != 0);
        else
            _file.Set(option.Id, value);
    }

    internal void Save()
    {
        _file.Save();
    }
}
