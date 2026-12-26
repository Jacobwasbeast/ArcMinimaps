using System;
using ConsolesForever.Blocks;
using ConsolesForever.Client.Players;
using ConsolesForever.Core;
using ConsolesForever.Levels;
using ConsolesForever.Levels.Chunks;

namespace ArcMinimaps.Land;

internal sealed class CaveSurvey : ILandSource
{
    private const int Reach = 48;
    private const int Size = Reach * 2 + 1;
    private const int LeastCover = 8;
    private const int SettleTicks = 10;
    private const int RestartTicks = 10;
    private const int HighestStep = 2;
    private const int DeepestDrop = 16;
    private const int BudgetMicroseconds = 1500;
    private const int CellsPerCheck = 16;
    private const short Unvisited = short.MinValue;
    private readonly SurfaceColours _colours = new();
    private readonly MutableBlockPos _pos = new(0, 0, 0);
    private readonly short[] _floors = new short[Size * Size];
    private readonly int[] _queue = new int[Size * Size];
    private ushort[] _working = new ushort[Size * Size];
    private ushort[] _shown = new ushort[Size * Size];
    private LevelChunk _chunk;
    private Level _level;
    private int _head;
    private int _tail;
    private int _workingX;
    private int _workingZ;
    private int _feet;
    private int _shownX;
    private int _shownZ;
    private int _settled;
    private int _wait;
    private bool _drawn;

    internal bool Active => _drawn && _settled >= SettleTicks;
    public int Changes { get; private set; }

    public ushort Get(int x, int z)
    {
        x -= _shownX;
        z -= _shownZ;
        return (uint)x < Size && (uint)z < Size ? _shown[z * Size + x] : LandColour.Unexplored;
    }

    internal void Stop()
    {
        _settled = 0;
        _head = _tail = 0;
        _drawn = false;
        _chunk = null;
    }

    internal void Tick(LocalPlayer player)
    {
        if (player.Level != _level)
        {
            Stop();
            _level = player.Level;
        }

        _settled = Math.Clamp(_settled + (Covered(player) ? 1 : -1), 0, SettleTicks * 2);
        if (_settled == 0)
        {
            Stop();
            return;
        }

        if (_head == _tail)
        {
            if (--_wait > 0)
                return;
            Begin(player);
        }

        WorkBudget budget = WorkBudget.Start(BudgetMicroseconds);
        while (_head < _tail)
        {
            Spread(_queue[_head++]);
            if (_head % CellsPerCheck == 0 && budget.Spent)
                return;
        }

        Finish();
    }

    private bool Covered(LocalPlayer player)
    {
        if (_level.Dimension.IsHasCeiling() || !_level.Dimension.IsHasSkyLight())
            return false;
        int x = (int)Math.Floor(player.X);
        int z = (int)Math.Floor(player.Z);
        int y = (int)Math.Floor(player.Y) + 1;
        _pos.Set(x, y, z);
        return y > 0 && _level.GetBrightness(LightLayerVariety.Sky, _pos) == 0 &&
               _level.GetHeightmap(x, z) >= y + LeastCover;
    }

    private void Begin(LocalPlayer player)
    {
        _workingX = (int)Math.Floor(player.X) - Reach;
        _workingZ = (int)Math.Floor(player.Z) - Reach;
        _feet = (int)Math.Floor(player.Y + 0.5);
        _chunk = null;
        _colours.StartChunk();
        Array.Fill(_floors, Unvisited);
        Array.Clear(_working);
        _head = _tail = 0;
        Visit(Reach, Reach, _feet);
    }

    private void Finish()
    {
        (_working, _shown) = (_shown, _working);
        _shownX = _workingX;
        _shownZ = _workingZ;
        _head = _tail = 0;
        _wait = RestartTicks;
        _drawn = true;
        Changes++;
    }

    private void Spread(int cell)
    {
        int x = cell % Size;
        int z = cell / Size;
        Paint(x, z, _floors[cell]);
        if (x > 0)
            Step(x, z, x - 1, z);
        if (x < Size - 1)
            Step(x, z, x + 1, z);
        if (z > 0)
            Step(x, z, x, z - 1);
        if (z < Size - 1)
            Step(x, z, x, z + 1);
    }

    private void Step(int fromX, int fromZ, int x, int z)
    {
        if (_floors[z * Size + x] != Unvisited)
            return;
        int y = _floors[fromZ * Size + fromX] + 1;
        for (int step = 0; step <= HighestStep && Open(fromX, y + step, fromZ); step++)
        {
            if (!Open(x, y + step, z))
                continue;
            Visit(x, z, y + step);
            return;
        }
    }

    private void Visit(int x, int z, int y)
    {
        int lowest = Math.Max(1, y - DeepestDrop);
        while (y > lowest && Open(x, y - 1, z))
            y--;
        _floors[z * Size + x] = (short)(y - 1);
        _queue[_tail++] = z * Size + x;
    }

    private void Paint(int x, int z, int floor)
    {
        LevelChunk chunk = ChunkAt(x, z);
        if (chunk == null || floor < 0)
            return;
        _pos.Set(_workingX + x, floor, _workingZ + z);
        _colours.StartChunk();
        _colours.Read(chunk, _pos);
        bool glows = chunk.GetBlockState(_pos).GetMaterial() == Material.Lava;
        float light = glows ? 1 : Math.Clamp(0.8f + (floor + 1 - _feet) * 0.035f, 0.5f, 1.05f);
        _working[z * Size + x] = LandShading.Finish(_colours, light);
    }

    private bool Open(int x, int y, int z)
    {
        LevelChunk chunk = ChunkAt(x, z);
        if (chunk == null || (uint)y > 255)
            return false;
        Material material = chunk.GetBlockState(_workingX + x & 15, y, _workingZ + z & 15).GetMaterial();
        return !material.BlocksMotion() && !material.IsLiquid();
    }

    private LevelChunk ChunkAt(int x, int z)
    {
        int chunkX = _workingX + x >> 4;
        int chunkZ = _workingZ + z >> 4;
        if (_chunk == null || _chunk.X != chunkX || _chunk.Z != chunkZ)
            _chunk = _level.ChunkSource.GetChunkIfLoaded(chunkX, chunkZ);
        return _chunk == null || _chunk.IsEmpty() ? null : _chunk;
    }
}
