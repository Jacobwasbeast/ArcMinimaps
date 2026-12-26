using System;
using System.Collections.Generic;
using ConsolesForever.Blocks;
using ConsolesForever.Blocks.States;
using ConsolesForever.Client;
using ConsolesForever.Client.Renderer;
using ConsolesForever.Client.Renderer.Textures;
using ConsolesForever.Core;
using ConsolesForever.Levels;
using ConsolesForever.Levels.Chunks;
using ConsolesForever.Util.Io;

namespace ArcMinimaps.Land;

internal sealed class SurfaceColours
{
    private const int CellShift = 2;
    private const int CellsAcross = 4;
    private const int OpaqueAlpha = 128;
    private const int DeepestWater = 24;
    private static readonly Dictionary<TextureAtlasSprite, uint> s_averages = new();
    private readonly Block[] _tintBlocks = new Block[CellsAcross * CellsAcross];
    private readonly uint[] _tints = new uint[CellsAcross * CellsAcross];

    internal float Red { get; private set; }
    internal float Green { get; private set; }
    internal float Blue { get; private set; }

    internal static void Forget()
    {
        s_averages.Clear();
    }

    internal void StartChunk()
    {
        Array.Clear(_tintBlocks);
    }

    internal void Read(LevelChunk chunk, MutableBlockPos pos)
    {
        BlockState state = chunk.GetBlockState(pos);
        if (state.GetMaterial() == Material.Water)
            ReadWater(chunk, pos);
        else
            ReadBlock(chunk, state, pos);
    }

    private void ReadWater(LevelChunk chunk, MutableBlockPos pos)
    {
        int surface = pos.Y;
        uint water = chunk.Level.GetBiome(pos).GetWaterColor();
        int depth = 0;
        BlockState bed = chunk.GetBlockState(pos);
        while (depth < DeepestWater && pos.Y > 0 && bed.GetMaterial().IsLiquid())
        {
            pos.Set(pos.X, surface - ++depth, pos.Z);
            bed = chunk.GetBlockState(pos);
        }

        ReadBlock(chunk, bed, pos);
        pos.Set(pos.X, surface, pos.Z);
        float clear = MathF.Exp(-depth * 0.28f) * 0.55f;
        float light = (0.62f + 0.38f * MathF.Exp(-depth * 0.09f)) * (1.0f - clear);
        Red = Channel(water, 16) * light + Red * clear;
        Green = Channel(water, 8) * light + Green * clear;
        Blue = Channel(water, 0) * light + Blue * clear;
    }

    private void ReadBlock(LevelChunk chunk, BlockState state, MutableBlockPos pos)
    {
        Minecraft client = Minecraft.GetInstance();
        TextureAtlasSprite sprite = client.BlockRenderer.BlockRenderer.GetTexture(state, Direction.UP);
        uint colour = sprite == null ? 0 : Average(sprite);
        if (colour == 0)
            colour = client.GetColourTable().GetColour(state.GetMapColor(chunk.Level, pos).Col);
        uint tint = Tint(client, chunk, state, pos);
        Red = Channel(colour, 16) * Channel(tint, 16);
        Green = Channel(colour, 8) * Channel(tint, 8);
        Blue = Channel(colour, 0) * Channel(tint, 0);
    }

    private uint Tint(Minecraft client, LevelChunk chunk, BlockState state, MutableBlockPos pos)
    {
        Block block = state.GetBlock();
        int cell = ((pos.Z & 15) >> CellShift) * CellsAcross + ((pos.X & 15) >> CellShift);
        if (_tintBlocks[cell] != block)
        {
            _tintBlocks[cell] = block;
            _tints[cell] = (uint)client.BlockColors.GetColor(state, chunk.Level, pos, 0);
        }

        return _tints[cell];
    }

    private static uint Average(TextureAtlasSprite sprite)
    {
        if (s_averages.TryGetValue(sprite, out uint known))
            return known;
        uint average = ReadAverage(sprite);
        s_averages.Add(sprite, average);
        return average;
    }

    private static uint ReadAverage(TextureAtlasSprite sprite)
    {
        Texture source = sprite.Source;
        ByteBuffer pixels = source?.GetData(0);
        if (pixels == null)
            return 0;
        byte[] data = pixels.Buffer;
        long red = 0;
        long green = 0;
        long blue = 0;
        long count = 0;
        for (int y = 0; y < sprite.Height; y++)
        {
            int offset = ((sprite.Y + y) * source.Width + sprite.X) * 4;
            for (int x = 0; x < sprite.Width; x++, offset += 4)
            {
                if (offset + 3 >= data.Length || data[offset + 3] < OpaqueAlpha)
                    continue;
                red += data[offset];
                green += data[offset + 1];
                blue += data[offset + 2];
                count++;
            }
        }

        return count == 0
            ? 0
            : 0xFF000000 | (uint)(red / count) << 16 | (uint)(green / count) << 8 | (uint)(blue / count);
    }

    private static float Channel(uint colour, int shift) => (colour >> shift & 255) / 255.0f;
}
