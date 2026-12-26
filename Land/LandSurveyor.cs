using System;
using System.Collections.Generic;
using ConsolesForever.Client.Players;
using ConsolesForever.Blocks;
using ConsolesForever.Core;
using ConsolesForever.Levels;
using ConsolesForever.Levels.Chunks;

namespace ArcMinimaps.Land;

internal sealed class LandSurveyor
{
    private const int ChunkSize = 16;
    private const int Reach = 12;
    private const int ReachSlow = 8;
    private const int NearChunks = 9;
    private const int FreshPerNear = 2;
    private const int LookAgainTicks = 20;
    private const int RefreshTicks = 2;
    private const int BudgetMicroseconds = 1500;
    private const int SeenLimit = 4096;
    private const int Before = 4;
    private const int Span = Before + ChunkSize + 1;
    private const int RowsPerStep = 4;
    private const int CeilingRoom = 6;
    private const int HighestFloor = 124;
    private const int Highest = 255;
    private const int LandSample = 4;
    private static readonly List<ChunkPos> s_order = Order();
    private readonly SurfaceColours _colours = new();
    private readonly MutableBlockPos _pos = new(0, 0, 0);
    private readonly int[] _heights = new int[Span * Span];
    private readonly HashSet<long> _seen = new();
    private readonly HashSet<long> _partial = new();
    private Level _level;
    private LevelChunk _chunk;
    private int _row;
    private int _centreX;
    private int _centreZ;
    private int _fresh;
    private int _sinceNear;
    private int _near;
    private int _far;
    private int _ticks;
    private int _refreshed;
    private int _refreshes;
    private int _ceiling;

    internal void Tick(LocalPlayer player, LandLayer layer)
    {
        if (_level != player.Level)
            Restart(player.Level);
        int x = (int)Math.Floor(player.X) >> 4;
        int z = (int)Math.Floor(player.Z) >> 4;
        _ticks++;
        if (x != _centreX || z != _centreZ || _ticks % LookAgainTicks == 0)
            _fresh = 0;
        _centreX = x;
        _centreZ = z;
        _ceiling = _level.Dimension.IsHasCeiling() ? Math.Min((int)player.Y + CeilingRoom, HighestFloor) : 0;
        WorkBudget budget = WorkBudget.Start(BudgetMicroseconds);
        do
        {
            if (_chunk == null && !Begin(Next()))
                return;
            Survey(layer);
        } while (!WorkBudget.SlowDevice && !budget.Spent);
    }

    private void Restart(Level level)
    {
        _level = level;
        _chunk = null;
        _seen.Clear();
        _partial.Clear();
        _fresh = 0;
    }

    private LevelChunk Next()
    {
        if (_sinceNear >= FreshPerNear)
        {
            _sinceNear = 0;
            return NextNear();
        }

        LevelChunk fresh = NextFresh();
        if (fresh == null)
            return NextRefresh();
        _sinceNear++;
        return fresh;
    }

    private LevelChunk NextNear() => Around(_near++ % NearChunks);

    private LevelChunk NextFresh()
    {
        int reach = WorkBudget.SlowDevice ? ReachSlow : Reach;
        for (; _fresh < s_order.Count; _fresh++)
        {
            ChunkPos offset = s_order[_fresh];
            if (Math.Max(Math.Abs(offset.X), Math.Abs(offset.Z)) > reach)
                continue;
            int x = _centreX + offset.X;
            int z = _centreZ + offset.Z;
            if (_seen.Contains(Key(x, z)))
                continue;
            LevelChunk chunk = Arrived(x, z);
            if (chunk == null)
                continue;
            HashSet<long> done = NeighboursArrived(x, z) ? _seen : _partial;
            if (done.Count >= SeenLimit)
                done.Clear();
            if (done.Add(Key(x, z)))
                return chunk;
        }

        return null;
    }

    private LevelChunk NextRefresh()
    {
        if (_ticks - _refreshed < RefreshTicks)
            return null;
        _refreshed = _ticks;
        return (_refreshes++ & 1) == 0 ? NextNear() : Around(NearChunks + _far++ % (s_order.Count - NearChunks));
    }

    private LevelChunk Around(int index)
    {
        return Loaded(_centreX + s_order[index].X, _centreZ + s_order[index].Z);
    }

    private LevelChunk Loaded(int x, int z)
    {
        if (!_level.Dimension.ContainsChunk(x, z))
            return null;
        LevelChunk chunk = _level.ChunkSource.GetChunkIfLoaded(x, z);
        return chunk == null || chunk.IsEmpty() || !chunk.Loaded ? null : chunk;
    }

    private LevelChunk Arrived(int x, int z)
    {
        LevelChunk chunk = Loaded(x, z);
        return chunk != null && HasLand(chunk) ? chunk : null;
    }

    private bool NeighboursArrived(int x, int z)
    {
        return Settled(x - 1, z) && Settled(x, z - 1) && Settled(x - 1, z - 1) && Settled(x + 1, z) &&
               Settled(x, z + 1) && Settled(x + 1, z + 1);
    }

    private bool Settled(int x, int z) => !_level.Dimension.ContainsChunk(x, z) || Arrived(x, z) != null;

    private static bool HasLand(LevelChunk chunk)
    {
        for (int z = LandSample / 2; z < ChunkSize; z += LandSample)
        {
            for (int x = LandSample / 2; x < ChunkSize; x += LandSample)
            {
                if (Surface(chunk, x, z) > 0)
                    return true;
            }
        }

        return false;
    }

    private static int Surface(LevelChunk chunk, int x, int z)
    {
        int height = chunk.GetHeightmap(x, z);
        return height > 0 || chunk.GetBlockState(x, Highest, z).GetMaterial() == Material.Air ? height : Highest + 1;
    }

    private bool Begin(LevelChunk chunk)
    {
        if (chunk == null)
            return false;
        _chunk = chunk;
        _row = 0;
        _colours.StartChunk();
        LevelChunk west = Arrived(chunk.X - 1, chunk.Z) ?? chunk;
        LevelChunk north = Arrived(chunk.X, chunk.Z - 1) ?? chunk;
        LevelChunk northWest = Arrived(chunk.X - 1, chunk.Z - 1) ?? chunk;
        LevelChunk southEast = Arrived(chunk.X + 1, chunk.Z + 1) ?? chunk;
        LevelChunk east = Arrived(chunk.X + 1, chunk.Z) ?? chunk;
        LevelChunk south = Arrived(chunk.X, chunk.Z + 1) ?? chunk;
        for (int z = -Before; z <= ChunkSize; z++)
        {
            for (int x = -Before; x <= ChunkSize; x++)
            {
                LevelChunk source = z < 0 ? x < 0 ? northWest : north
                    : x < 0 ? west
                    : x < ChunkSize ? z < ChunkSize ? chunk : south
                    : z < ChunkSize ? east : southEast;
                _heights[Index(x, z)] = source == chunk
                    ? Height(chunk, Math.Clamp(x, 0, ChunkSize - 1), Math.Clamp(z, 0, ChunkSize - 1))
                    : Height(source, x & 15, z & 15);
            }
        }

        return true;
    }

    private void Survey(LandLayer layer)
    {
        int end = _row + RowsPerStep;
        for (int z = _row; z < end; z++)
        {
            for (int x = 0; x < ChunkSize; x++)
            {
                if (!FindTop(x, z))
                    continue;
                _colours.Read(_chunk, _pos);
                int height = _heights[Index(x, z)];
                float light = LandShading.Light(height, _heights[Index(x - 1, z)], _heights[Index(x, z - 1)],
                    _heights[Index(x - 1, z - 1)], _heights[Index(x + 1, z + 1)],
                    _heights[Index(x - Before, z - Before)]);
                layer.Set(_pos.X, _pos.Z, LandShading.Finish(_colours, light));
            }
        }

        _row = end;
        if (_row >= ChunkSize)
            _chunk = null;
    }

    private bool FindTop(int x, int z)
    {
        int y = _ceiling > 0 ? _heights[Index(x, z)] : Math.Min(Surface(_chunk, x, z) + 1, Highest);
        int worldX = _chunk.X * ChunkSize + x;
        int worldZ = _chunk.Z * ChunkSize + z;
        for (; y > 0; y--)
        {
            _pos.Set(worldX, y, worldZ);
            if (_chunk.GetBlockState(_pos).GetMapColor(_level, _pos).Id != 0)
                return true;
        }

        return false;
    }

    private int Height(LevelChunk chunk, int x, int z)
    {
        if (_ceiling == 0)
            return Surface(chunk, x, z);
        int y = _ceiling;
        while (y > 0 && Solid(chunk, x, y, z))
            y--;
        while (y > 0 && !Solid(chunk, x, y, z))
            y--;
        return y;
    }

    private static bool Solid(LevelChunk chunk, int x, int y, int z)
    {
        Material material = chunk.GetBlockState(x, y, z).GetMaterial();
        return material.BlocksMotion() || material.IsLiquid();
    }

    private static int Index(int x, int z) => (z + Before) * Span + x + Before;

    private static long Key(int x, int z) => (long)x << 32 | (uint)z;

    private static List<ChunkPos> Order()
    {
        var order = new List<ChunkPos>();
        for (int z = -Reach; z <= Reach; z++)
        {
            for (int x = -Reach; x <= Reach; x++)
                order.Add(new ChunkPos(x, z));
        }

        order.Sort((a, b) =>
        {
            int byDistance = (a.X * a.X + a.Z * a.Z).CompareTo(b.X * b.X + b.Z * b.Z);
            if (byDistance != 0)
                return byDistance;
            return a.X != b.X ? a.X.CompareTo(b.X) : a.Z.CompareTo(b.Z);
        });
        return order;
    }
}
