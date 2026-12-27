using Arc;
using Arc.Api.Client.Event.Lifecycle;
using Arc.Api.Client.Hints;
using Arc.Api.Client.KeyBindings;
using Arc.Api.Client.Networking;
using Arc.Api.Client.Options;
using Arc.Api.Client.Rendering;
using Arc.Api.Client.Screen;
using Arc.Api.Resource;
using Arc.Api.Util;
using ArcMinimaps.Drawing;
using ArcMinimaps.Hosting;
using ArcMinimaps.Hud;
using ArcMinimaps.Land;
using ArcMinimaps.Screens;
using ArcMinimaps.Waypoints;
using ConsolesForever.Client;
using ConsolesForever.Client.Gui.Scenes;
using ConsolesForever.Client.Gui.Scenes.Containers;
using ConsolesForever.Items;
using ScreenTabs = Arc.Api.Client.Screen.Screens;

namespace ArcMinimaps;

public sealed class MinimapsClient : IClientModInitializer
{
    private const int ScancodeM = 16;
    private KeyBinding _open;

    public void OnInitializeClient()
    {
        MapScreens.Register();
        ModOptions.Register(new ScreenOption(new Identifier(Minimaps.Id, "map"), MapScreens.OpenOptions));
        ModOptions.RegisterRule(Minimaps.Id, MapHost.Monsters);
        ModOptions.RegisterRule(Minimaps.Id, MapHost.Caves);
        _open = KeyBindingHelper.RegisterKeyBinding(new KeyBinding("key.arcminimaps.open", ScancodeM,
            "category.arcminimaps"));
        HudLayerRegistry.AttachBefore(VanillaHudLayers.StatusEffects, new Identifier(Minimaps.Id, "minimap"),
            MinimapHud.Draw);
        WorldRenderEvents.AfterEntities.Register(WaypointSigns.DrawBeams);
        ScreenEvents.AfterInit.Register((client, screen, width, height) =>
        {
            if (screen is InventoryMenuScene && MapSession.Current != null)
                ScreenTabs.AddTab(screen, new Identifier(Minimaps.Id, "map"), "gui.arcminimaps.map",
                    new ItemInstance(Items.FilledMap), MapScreens.OpenMap);
        });
        ClientPlayNetworking.RegisterGlobalReceiver(MapTerms.Channel,
            (client, handler, buffer, sender) => MapSession.Receive(MapTerms.Read(buffer)));
        ClientPlayConnectionEvents.Init.Register((handler, client) => MapSession.Connecting());
        ClientTickEvents.EndClientTick.Register(Tick);
        ClientLifecycleEvents.ClientStopping.Register(client => MapSession.Close());
        ResourceManagerHelper.Get(ResourceType.ClientResources).AfterReload.Register((manager, success) =>
        {
            SurfaceColours.Forget();
            MobFaces.Forget();
            MapArt.Release();
        });
        LoadingTips.Add("tip.arcminimaps.open");
        LoadingTips.Add("tip.arcminimaps.waypoints");
        LoadingTips.Add("tip.arcminimaps.death");
    }

    private void Tick(Minecraft client)
    {
        bool playing = MapSession.Current != null;
        MapSession.Tick(client);
        if (playing && MapSession.Current == null)
            MinimapHud.Release();
        for (int pad = 0; pad < client.LocalPlayers.Length; pad++)
        {
            bool pressed = false;
            while (_open.WasPressed(pad))
                pressed = true;
            if (pressed && client.LocalPlayers[pad] != null && !ConsoleUIController.Instance.GetMenuDisplayed(pad))
                MapScreens.OpenMap(pad);
        }
    }
}
