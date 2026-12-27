using System;
using ArcMinimaps.Hud;
using ArcMinimaps.Settings;
using ConsolesForever.Client;
using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Client.Gui.Scenes;
using ConsolesForever.Client.Players;
using ConsolesForever.Client.Renderer.State;
using ConsolesForever.Platform;
using ConsolesForever.Util.Text;

namespace ArcMinimaps.Screens;

internal sealed class MapOptionsScene : UILegacyScene
{
    private const float ListWidth = 220.0f;
    private const float PanelWidth = 238.0f;
    private const float PreviewWidth = 132.0f;
    private const float PreviewHeight = 180.0f;
    private const float PreviewScale = 1.2f;
    private const float Gap = 6.0f;
    private const float Inset = 9.0f;
    private const float TitleRoom = 23.0f;
    private const float PanelRoom = 34.0f;
    private const float PromptRoom = 34.0f;
    private const float LeastMargin = 6.0f;
    private readonly MinimapView _preview = new();
    private readonly MapSettings _settings;

    internal MapOptionsScene(int pad, UILayer layer) : base(pad, layer)
    {
        _settings = MapSettings.Of(pad);
        for (int i = 0; i < MapOptions.All.Count; i++)
        {
            MapOption option = MapOptions.All[i];
            if (option.IsSwitch)
                List.AddCheckbox(i, Label(option), _settings.Has(option) && Allowed(option));
            else
                List.AddSlider(i, Label(option), 0, option.Highest, _settings.Get(option), false);
            List.SetEnabled(i, Allowed(option));
        }

        List.SetWidth(ListWidth);
    }

    public override int GetSceneType() => MapScreens.OptionsId;

    public override void Destroy()
    {
        _settings.Save();
        _preview.Release();
        base.Destroy();
    }

    public override void OnListToggle(int id, bool @checked)
    {
        _settings.Set(MapOptions.All[id], @checked ? 1 : 0);
    }

    public override void OnListSlide(int id, int value)
    {
        MapOption option = MapOptions.All[id];
        _settings.Set(option, value);
        List.SetLabel(id, Label(option));
    }

    public override void Draw(MenuPainter painter)
    {
        LocalPlayer player = Minecraft.GetInstance().LocalPlayers[PlayerId];
        bool preview = player?.Level != null && !Frame.Compact() &&
                       Frame.Width >= PanelWidth + Gap + PreviewWidth + LeastMargin * 2;
        float bottom = Math.Min(Frame.Bottom, Frame.Height - PromptRoom);
        float height = Math.Min(List.ContentHeight(), bottom - LeastMargin - PanelRoom);
        float width = preview ? PanelWidth + Gap + PreviewWidth : PanelWidth;
        float x = MathF.Floor((Frame.Width - width) / 2);
        float y = MathF.Floor(Math.Max(LeastMargin, (bottom + LeastMargin - height - PanelRoom) / 2));
        MenuLegacyArt.Panel(painter, x, y, x + PanelWidth, y + height + PanelRoom, 1);
        painter.Text(L10N.GetString("gui.arcminimaps.options"), (int)(x + Inset), (int)(y + Inset),
            MenuLegacyArt.DefaultLabel, false);
        List.Place(x + Inset, y + TitleRoom, height);
        List.Draw(painter, 1);
        if (preview)
            DrawPreview(painter, player, x + PanelWidth + Gap, y);
    }

    private void DrawPreview(MenuPainter painter, LocalPlayer player, float x, float y)
    {
        MenuLegacyArt.Panel(painter, x, y, x + PreviewWidth, y + PreviewHeight, 1);
        painter.Text(L10N.GetString("gui.arcminimaps.preview"), (int)(x + Inset), (int)(y + Inset),
            MenuLegacyArt.DefaultLabel, false);
        if (!_settings.Has(MapOptions.ShowMinimap))
        {
            float line = y + TitleRoom + 4;
            foreach (string text in painter.Wrap(L10N.GetString("gui.arcminimaps.preview_off"),
                         (int)(PreviewWidth - Inset * 2)))
            {
                painter.Text(text, (int)(x + Inset), (int)line, MenuLegacyArt.DefaultLabel, false);
                line += 10;
            }

            return;
        }

        int size = MinimapView.SizeOf(_settings, false);
        float half = (PreviewWidth / 2 - 5) / PreviewScale;
        GlStateManager.PushMatrix();
        GlStateManager.Translatef(x + PreviewWidth / 2, y + TitleRoom, 0);
        GlStateManager.Scalef(PreviewScale, PreviewScale, 1);
        _preview.Draw(painter, player, Minecraft.GetInstance().Timer.RenderPartialTicks, _settings, -size / 2, 0, false,
            -half, half);
        GlStateManager.PopMatrix();
    }

    private string Label(MapOption option)
    {
        string name = L10N.GetString(option.NameKey);
        if (!Allowed(option))
            return name + ": " + L10N.GetString("gui.arcminimaps.host_off");
        return option.IsSwitch ? name : name + ": " + L10N.GetString(option.ChoiceKey(_settings.Get(option)));
    }

    private bool Allowed(MapOption option)
    {
        if (option == MapOptions.Monsters)
            return MapSession.MonstersAllowed;
        if (option == MapOptions.Caves)
            return MapSession.CavesAllowed;
        return option != MapOptions.Corner || !C4JInput.Instance.UsesTouch(PlayerId);
    }
}
