using Arc.Api.GameRules;
using Arc.Api.Networking;
using ConsolesForever.Server;
using ConsolesForever.Server.Players;

namespace ArcMinimaps.Hosting;

internal static class MapHost
{
    internal static GameRuleKey<bool> Monsters { get; private set; }
    internal static GameRuleKey<bool> Caves { get; private set; }

    internal static void Register()
    {
        Monsters = AddRule("minimapMonsters");
        Caves = AddRule("minimapCaves");
        C2SPlayChannelEvents.Register.Register((handler, sender, server, channels) =>
        {
            if (channels.Contains(MapTerms.Channel))
                Send(server, handler.Player);
        });
    }

    private static GameRuleKey<bool> AddRule(string name)
    {
        return GameRuleRegistry.Register(name, GameRuleCategory.Player,
            GameRuleFactory.CreateBooleanRule(true, (server, allowed) => SendAll(server)));
    }

    private static void SendAll(MinecraftServer server)
    {
        foreach (ServerPlayer player in PlayerLookup.All(server))
            Send(server, player);
    }

    private static void Send(MinecraftServer server, ServerPlayer player)
    {
        if (!ServerPlayNetworking.CanSend(player, MapTerms.Channel))
            return;
        ModGameRules rules = ModGameRules.Of(server);
        ServerPlayNetworking.Send(player, MapTerms.Channel,
            MapTerms.Write(WorldName.Of(server), rules.GetBoolean(Monsters), rules.GetBoolean(Caves)));
    }
}
