namespace ArcMinimaps.Settings;

internal sealed class MapOption
{
    internal MapOption(string id, int fallback, params string[] choices)
    {
        Id = id;
        Fallback = fallback;
        Choices = choices;
    }

    internal string Id { get; }
    internal int Fallback { get; }
    internal string[] Choices { get; }
    internal bool IsSwitch => Choices.Length == 0;
    internal int Highest => IsSwitch ? 1 : Choices.Length - 1;
    internal string NameKey => "gui.arcminimaps.option." + Id;

    internal string ChoiceKey(int value) => NameKey + "." + Choices[value];
}
