using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Arc;
using Arc.Api.Resource;
using Arc.Api.Util;
using ConsolesForever.Client;
using ConsolesForever.Client.Gui.Components;
using ConsolesForever.Client.Renderer.Textures;
using ConsolesForever.Entities;
using ConsolesForever.Entities.Mobs.Monsters;
using ConsolesForever.Entities.Players;
using ConsolesForever.Util.Io;

namespace ArcMinimaps.Drawing;

internal static class MobFaces
{
    private const string File = "minimap_faces.json";
    private const int PartNumbers = 8;
    private const uint White = 0xFFFFFFFF;
    private const uint Black = 0xFF000000;
    private const uint DarkEdge = 0xFF1A1208;
    private const uint MonsterEdge = 0xFFB01818;
    private const uint MonsterDot = 0xFFFF3030;
    private const uint Behind = 0xFF6F5B43;
    private const float SkinSize = 64.0f;
    private const float FaceStart = 8.0f;
    private const float FaceEnd = 16.0f;
    private const float HatOffset = 32.0f;
    private static readonly Dictionary<ulong, MobFace> s_byType = new();
    private static Dictionary<string, MobFace> s_faces;

    internal static void Forget()
    {
        if (s_faces == null)
            return;
        foreach (MobFace face in s_faces.Values)
            face.Release();
        s_faces = null;
        s_byType.Clear();
    }

    internal static void Draw(MenuPainter painter, Entity entity, float x, float y, float size)
    {
        if (entity is Player player)
        {
            DrawPlayer(painter, player, x, y, size);
            return;
        }

        bool monster = entity is IEnemy;
        MobFace face = FaceOf(entity.GetType());
        if (face == null || !face.Picture.Ready())
        {
            painter.Rect(x - 1.5f, y - 1.5f, x + 1.5f, y + 1.5f, Black);
            painter.Rect(x - 1, y - 1, x + 1, y + 1, monster ? MonsterDot : White);
            return;
        }

        float half = size / 2;
        Edge(painter, x, y, half, monster ? MonsterEdge : DarkEdge);
        painter.Image(face.Picture, x - half, y - half, x + half, y + half, 0, 0, 1, 1, White);
    }

    private static MobFace FaceOf(ulong type)
    {
        if (s_byType.TryGetValue(type, out MobFace face))
            return face;
        s_faces ??= Load();
        string kind = EntityIO.GetKey(type)?.ToString();
        if (kind != null)
            s_faces.TryGetValue(kind, out face);
        s_byType.Add(type, face);
        return face;
    }

    private static void DrawPlayer(MenuPainter painter, Player player, float x, float y, float size)
    {
        float half = size / 2;
        Edge(painter, x, y, half, White);
        int skin = Minecraft.GetInstance().Textures.LoadMemTexture(player.SkinLocation, player.GetTexture());
        if (skin < 0)
            return;
        Face(FaceStart);
        Face(FaceStart + HatOffset);

        void Face(float left)
        {
            painter.Image(skin, x - half, y - half, x + half, y + half, left / SkinSize, FaceStart / SkinSize,
                (left + FaceEnd - FaceStart) / SkinSize, FaceEnd / SkinSize, White);
        }
    }

    private static void Edge(MenuPainter painter, float x, float y, float half, uint colour)
    {
        painter.Rect(x - half - 1, y - half, x + half + 1, y + half, colour);
        painter.Rect(x - half, y - half - 1, x + half, y + half + 1, colour);
        painter.Rect(x - half, y - half, x + half, y + half, Behind);
    }

    private static Dictionary<string, MobFace> Load()
    {
        var faces = new Dictionary<string, MobFace>();
        IResourceManager resources = ResourceManagerHelper.Get(ResourceType.ClientResources).GetResourceManager();
        foreach (string space in resources.GetAllNamespaces())
        {
            var id = new Identifier(space, File);
            if (!resources.ContainsResource(id))
                continue;
            JsonValue root = JsonText.Parse(Encoding.Latin1.GetString(resources.GetResource(id).GetBytes()));
            foreach (KeyValuePair<string, JsonValue> entry in root.Members)
            {
                MobFace face = Read(entry.Value);
                if (face == null)
                    Log.Warn(Minimaps.Id, "Skipped the minimap face of " + entry.Key + " in " + id);
                else
                    faces[entry.Key] = face;
            }
        }

        return faces;
    }

    private static MobFace Read(JsonValue json)
    {
        if (!json.Members.TryGetValue("texture", out JsonValue texture) ||
            !json.Members.TryGetValue("parts", out JsonValue parts))
            return null;
        uint background = 0;
        if (json.Members.TryGetValue("background", out JsonValue shade))
        {
            if (!uint.TryParse(shade.Text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out background))
                return null;
            background |= Black;
        }

        var copies = new List<int[]>();
        foreach (JsonValue part in parts.Items)
        {
            if (part.Items.Count != PartNumbers)
                return null;
            var numbers = new int[PartNumbers];
            for (int i = 0; i < PartNumbers; i++)
            {
                if (!int.TryParse(part.Items[i].Text, NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
                    return null;
            }

            copies.Add(numbers);
        }

        var name = new Identifier(texture.Text);
        return new MobFace(name.GetNamespace() + "/" + name.GetPath(), background, copies);
    }
}
