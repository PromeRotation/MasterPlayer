using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed record FruPrecisePositionSdf : SbExSdfTemplate
{
    private readonly float originX, originZ, dirX, dirZ, normalX, normalZ, cellSize;

    internal FruPrecisePositionSdf(Vector3 origin, Vector3 direction, float cellSize, Vector3 starting, float tolerance = 0f)
    {
        this.cellSize = cellSize;
        var dx = starting.X - origin.X;
        var dz = starting.Z - origin.Z;
        var dparr = dx * direction.X + dz * direction.Z;
        if (dparr > tolerance && dparr <= cellSize)
            origin -= cellSize * direction;
        else if (dparr < -tolerance && dparr >= -cellSize)
            origin += cellSize * direction;

        var normal = new Vector3(direction.Z, 0f, -direction.X);
        var dortho = dx * normal.X + dz * normal.Z;
        if (dortho > tolerance && dortho <= cellSize)
            origin -= cellSize * normal;
        else if (dortho < -tolerance && dortho >= -cellSize)
            origin += cellSize * normal;

        originX = origin.X;
        originZ = origin.Z;
        dirX = direction.X;
        dirZ = direction.Z;
        normalX = normal.X;
        normalZ = normal.Z;
    }

    public override float Distance(float x, float z)
    {
        var px = x - originX;
        var pz = z - originZ;
        var distParr = px * dirX + pz * dirZ;
        var distOrtho = px * normalX + pz * normalZ;
        var maxParr = MathF.Max(distParr - cellSize, -distParr - cellSize);
        var maxOrtho = MathF.Max(distOrtho - cellSize, -distOrtho - cellSize);
        return -MathF.Max(maxParr, maxOrtho);
    }
}
