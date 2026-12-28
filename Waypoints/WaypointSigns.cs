using System;
using System.Collections.Generic;
using Arc.Api.Client.Rendering;
using ArcMinimaps.Drawing;
using ArcMinimaps.Hud;
using ArcMinimaps.Settings;
using ConsolesForever.Client;
using ConsolesForever.Client.Players;
using ConsolesForever.Client.Renderer.BlockEntities;
using ConsolesForever.Client.Renderer.State;
using ConsolesForever.Network;
using ConsolesForever.Core;

namespace ArcMinimaps.Waypoints;

internal static class WaypointSigns
{
    private const double Nearest = 6.0;
    private const double FarthestBeam = 190.0;
    private const double BeamGrowth = 45.0;
    private const int BeamBottom = 40;
    private const int BeamHeight = 216;
    private const float ScreenMargin = 10.0f;
    private const float HotbarRoom = 40.0f;
    private static readonly WorldLens[] s_lenses = new WorldLens[GameNetworkManager.MaxLocalPlayers];
    private static readonly List<Waypoint> s_waypoints = new();
    private static readonly float[] s_colour = new float[3];

    internal static void DrawBeams(WorldRenderContext context)
    {
        int pad = context.PlayerId;
        LocalPlayer player = Minecraft.GetInstance().LocalPlayers[pad];
        MapSettings settings = MapSettings.Of(pad);
        if (player == null || !settings.Has(MapOptions.WorldWaypoints) || !Collect(player, settings))
            return;
        WorldLens lens = s_lenses[pad] ??= new WorldLens();
        lens.Follow(context);
        Vec3 eye = context.CameraPosition();
        Minecraft.GetInstance().Textures.BindTexture(BeaconRendererLocal.BeamLocation);
        GlStateManager.DisableFog();
        foreach (Waypoint waypoint in s_waypoints)
        {
            double x = waypoint.X + 0.5 - eye.X;
            double z = waypoint.Z + 0.5 - eye.Z;
            double distance = Math.Sqrt(x * x + z * z);
            if (distance is < Nearest or > FarthestBeam)
                continue;
            float width = (float)Math.Max(1, distance / BeamGrowth);
            uint colour = waypoint.Beam;
            s_colour[0] = (colour >> 16 & 255) / 255.0f;
            s_colour[1] = (colour >> 8 & 255) / 255.0f;
            s_colour[2] = (colour & 255) / 255.0f;
            GlStateManager.PushMatrix();
            GlStateManager.Translatef((float)x, (float)-eye.Y, (float)z);
            GlStateManager.Scalef(width, 1, width);
            BeaconRenderer.RenderBeaconBeam(-0.5, 0, -0.5, context.TickDelta(), 1, context.World().GetGameTime(),
                BeamBottom, BeamHeight, s_colour);
            GlStateManager.PopMatrix();
        }

        GlStateManager.EnableFog();
    }

    internal static void Draw(HudDrawContext context, LocalPlayer player, MapSettings settings, bool small)
    {
        WorldLens lens = s_lenses[context.PlayerId];
        if (lens == null || !Collect(player, settings))
            return;
        float reach = small ? 6 : 9;
        Waypoint aimed = null;
        foreach (Waypoint waypoint in s_waypoints)
        {
            if (!Place(context, lens, waypoint, small, out float x, out _, out _))
                continue;
            float aside = Math.Abs(x - context.ScaledWidth * 0.5f);
            if (aside >= reach)
                continue;
            reach = aside;
            aimed = waypoint;
        }

        var pen = new MapPen(context.GetPainter(), MapTheme.Of(settings));
        foreach (Waypoint waypoint in s_waypoints)
        {
            if (waypoint != aimed && Place(context, lens, waypoint, small, out float x, out float y, out _))
                pen.Marker(waypoint, x, y, 11);
        }

        if (aimed == null || !Place(context, lens, aimed, small, out float aimedX, out float aimedY,
                out double distance))
            return;
        aimedX = pen.Snap(aimedX);
        aimedY = pen.Snap(aimedY);
        pen.Marker(aimed, aimedX, aimedY, small ? 11 : 16.5f);
        pen.Tag(aimed.Name, MapPen.Distance(distance), aimedX, aimedY + (small ? 6 : 11), true);
    }

    private static bool Collect(LocalPlayer player, MapSettings settings)
    {
        s_waypoints.Clear();
        MapSession.Current?.Waypoints(player.UserIndex)
            .Collect(MapSession.Place(player.Level), settings.Has(MapOptions.LastDeath), s_waypoints);
        return s_waypoints.Count > 0;
    }

    private static bool Place(HudDrawContext context, WorldLens lens, Waypoint waypoint, bool small, out float x,
        out float y, out double distance)
    {
        double offsetX = waypoint.X + 0.5 - lens.EyeX;
        double offsetZ = waypoint.Z + 0.5 - lens.EyeZ;
        distance = Math.Sqrt(offsetX * offsetX + offsetZ * offsetZ);
        y = 0;
        x = 0;
        if (distance < Nearest || !lens.Project((float)offsetX, (float)offsetZ, out float acrossScreen,
                out float downScreen))
            return false;
        x = acrossScreen * context.ScaledWidth;
        y = downScreen * context.ScaledHeight - (small ? 12 : 30);
        return x >= ScreenMargin && x <= context.ScaledWidth - ScreenMargin && y >= ScreenMargin &&
               y <= context.HotbarTop - HotbarRoom && !MinimapHud.Covers(context.PlayerId, x, y);
    }
}
