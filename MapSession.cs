using System.Collections.Generic;
using System.Globalization;
using Arc;
using ArcMinimaps.Hosting;
using ArcMinimaps.Land;
using ArcMinimaps.Settings;
using ArcMinimaps.Waypoints;
using ConsolesForever.Client;
using ConsolesForever.Client.Players;
using ConsolesForever.Entities.Players;
using ConsolesForever.Levels;
using ConsolesForever.Minigames;
using ConsolesForever.Network;
using ConsolesForever.Platform;
using ConsolesForever.Util.Text;

namespace ArcMinimaps;

internal sealed class MapSession
{
    private const int Players = GameNetworkManager.MaxLocalPlayers;
    private const int TermsWaitTicks = 60;
    private const int SaveTicks = 40;
    private static MapTerms s_terms;
    private static int s_waited;
    private readonly string _folder;
    private readonly Dictionary<string, LandLayer> _layers = new();
    private readonly LandSurveyor[] _surveyors = new LandSurveyor[Players];
    private readonly CaveSurvey[] _caves = new CaveSurvey[Players];
    private readonly WaypointBook[] _books = new WaypointBook[Players];
    private readonly PlayerUID[] _owners = new PlayerUID[Players];
    private readonly bool[] _alive = new bool[Players];
    private readonly string _world;
    private int _ticks;

    private MapSession(string world)
    {
        _world = world;
        _folder = ArcLoader.Instance.ConfigDir + "/" + Minimaps.Id + "/worlds/" + world;
        for (int pad = 0; pad < Players; pad++)
        {
            _surveyors[pad] = new LandSurveyor();
            _caves[pad] = new CaveSurvey();
        }
    }

    internal static MapSession Current { get; private set; }
    internal static bool MonstersAllowed => s_terms?.Monsters ?? true;
    internal static bool CavesAllowed => s_terms?.Caves ?? true;

    internal static void Receive(MapTerms terms)
    {
        s_terms = terms;
    }

    internal static void Connecting()
    {
        if (Current == null)
            s_terms = null;
    }

    internal static void Close()
    {
        Current?.Save();
        Current = null;
        s_waited = 0;
    }

    internal static void Tick(Minecraft client)
    {
        if (client.Level == null || Minecraft.InMiniGame(MiniGameId.Any, true))
        {
            if (Current != null)
                Close();
            return;
        }

        if (s_terms != null && Current != null && Current._world != s_terms.World)
            Close();
        if (Current == null)
        {
            if (s_terms == null && ++s_waited < TermsWaitTicks)
                return;
            Current = new MapSession(s_terms?.World ?? GuessWorld(client.Level));
        }

        Current.TickPlayers(client);
    }

    internal static string Place(Level level) => "land" + level.Dimension.GetDimensionType().FileSuffix;

    internal LandLayer Land(Level level)
    {
        string place = Place(level);
        if (_layers.TryGetValue(place, out LandLayer layer))
            return layer;
        ForgetUnused();
        layer = new LandLayer(_folder + "/" + place);
        _layers.Add(place, layer);
        return layer;
    }

    internal CaveSurvey Caves(int pad) => _caves[pad];

    internal WaypointBook Waypoints(int pad)
    {
        PlayerUID owner = C4JProfile.GetPlayerUID(pad, false);
        if (_books[pad] == null || _owners[pad] != owner)
        {
            _owners[pad] = owner;
            _books[pad] = new WaypointBook(_folder + "/waypoints/" + owner + ".dat");
        }

        return _books[pad];
    }

    private static string GuessWorld(Level level)
    {
        return "seed-" + level.GetSeed().ToString("x16", CultureInfo.InvariantCulture) + "-" +
               level.GetLevelData().GetXZSize().ToString(CultureInfo.InvariantCulture);
    }

    private void TickPlayers(Minecraft client)
    {
        for (int pad = 0; pad < Players; pad++)
        {
            LocalPlayer player = client.LocalPlayers[pad];
            if (player?.Level == null)
            {
                _alive[pad] = false;
                continue;
            }

            _surveyors[pad].Tick(player, Land(player.Level));
            if (CavesAllowed && MapSettings.Of(pad).Has(MapOptions.Caves))
                _caves[pad].Tick(player);
            else
                _caves[pad].Stop();
            WatchDeath(pad, player);
        }

        if (++_ticks % SaveTicks != 0)
            return;
        foreach (LandLayer layer in _layers.Values)
            layer.SaveOne();
    }

    private void WatchDeath(int pad, LocalPlayer player)
    {
        bool alive = player.IsAlive();
        if (_alive[pad] && !alive)
        {
            Waypoints(pad).Add(new Waypoint(Place(player.Level), (int)System.Math.Floor(player.X),
                (int)System.Math.Floor(player.Y), (int)System.Math.Floor(player.Z)) {
                Death = true,
                Name = L10N.GetString("gui.arcminimaps.last_death"),
            });
        }

        _alive[pad] = alive;
    }

    private void ForgetUnused()
    {
        Minecraft client = Minecraft.GetInstance();
        var used = new HashSet<string>();
        foreach (LocalPlayer player in client.LocalPlayers)
        {
            if (player?.Level != null)
                used.Add(Place(player.Level));
        }

        var unused = new List<string>();
        foreach (string place in _layers.Keys)
        {
            if (!used.Contains(place))
                unused.Add(place);
        }

        foreach (string place in unused)
        {
            _layers[place].SaveAll();
            _layers.Remove(place);
        }
    }

    private void Save()
    {
        foreach (LandLayer layer in _layers.Values)
            layer.SaveAll();
    }
}
