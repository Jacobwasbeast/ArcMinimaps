# ArcMinimaps

A minimap, a full map and waypoints for Consoles Forever.

- The **minimap** shows the land around you, nearby mobs and players, your biome and your coordinates.
  In a cave it shows the tunnels connected to you.
- The **full map** remembers everywhere you have been. Open it from the Map tab in the inventory, with M, or by
  tapping the minimap.
- **Waypoints** have a name, an icon and a color, and show as a beam of light in the world. The place you last died is
  marked with a red X.
- **Map Options** changes the theme, frame, size, zoom and corner, and what is shown. Open it from the full map, from
  the mod's card in Mods/Packs, or from Help & Options > Mod Options.

It works on any server. If the server has the mod, the host and moderators can turn monsters and caves off for everyone
in Mod Options, or with `/gamerule minimapMonsters false` and `/gamerule minimapCaves false`.

## Adding mob faces

A mod can give its mobs a face in `assets/<namespace>/minimap_faces.json`:

```json
{
  "mymod:beetle": {
    "texture": "mymod:textures/entity/beetle.png",
    "background": "6f5b43",
    "parts": [[8, 8, 8, 8, 0, 0, 8, 8]]
  }
}
```

Each part copies `[x, y, width, height]` from the texture to `[x, y, width, height]` on the 8 x 8 face.
Mobs without a face show as a dot.

## Building

```
dotnet build -c Release
```

Put this folder inside another one, such as `ArcMods`, with `ArcLoader`, `ArcLoaderAPI` and `ConsolesForever` beside that
one. If they are somewhere else, set `ArcLoaderDir`, `ArcApiDir` and `ArcGameDir`.

ArcMinimaps needs ArcLoader and Arc API 0.72 or later.

## License

GPL 3.0 or later. See [LICENSE](LICENSE).
