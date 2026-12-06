using System.Numerics;

namespace MasterPlayer.Spatial.Geometry;

/// <summary>提供预三角化填充多边形的几何图形。</summary>
public interface IFillPolygonGeometry
{
    IReadOnlyList<IReadOnlyList<Vector3>>? FillPolygons { get; }
}
