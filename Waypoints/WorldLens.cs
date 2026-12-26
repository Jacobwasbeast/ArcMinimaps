using Arc.Api.Client.Rendering;
using ConsolesForever.Core;

namespace ArcMinimaps.Waypoints;

internal sealed class WorldLens
{
    private const float NearestDepth = 0.1f;
    private readonly float[] _projection = new float[16];
    private readonly float[] _modelView = new float[16];

    internal double EyeX { get; private set; }
    internal double EyeZ { get; private set; }

    internal void Follow(WorldRenderContext context)
    {
        context.CopyProjection(_projection);
        context.CopyModelView(_modelView);
        Vec3 eye = context.CameraPosition();
        EyeX = eye.X;
        EyeZ = eye.Z;
    }

    internal bool Project(float x, float z, out float across, out float down)
    {
        float viewX = Row(_modelView, 0, x, 0, z, 1);
        float viewY = Row(_modelView, 1, x, 0, z, 1);
        float viewZ = Row(_modelView, 2, x, 0, z, 1);
        float viewW = Row(_modelView, 3, x, 0, z, 1);
        float depth = Row(_projection, 3, viewX, viewY, viewZ, viewW);
        across = down = 0;
        if (depth < NearestDepth)
            return false;
        across = Row(_projection, 0, viewX, viewY, viewZ, viewW) / depth * 0.5f + 0.5f;
        down = 0.5f - Row(_projection, 1, viewX, viewY, viewZ, viewW) / depth * 0.5f;
        return true;
    }

    private static float Row(float[] matrix, int row, float x, float y, float z, float w)
    {
        return matrix[row] * x + matrix[row + 4] * y + matrix[row + 8] * z + matrix[row + 12] * w;
    }
}
