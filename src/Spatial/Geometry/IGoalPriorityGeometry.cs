using System.Numerics;

namespace MasterPlayer.Spatial.Geometry;

/// <summary>
/// 具有连续目标评分的不可变几何。返回值为该位置的真实优先级，零表示没有偏好。
/// 该目标仅提供偏好，不豁免危险余量；普通固定优先级目标不使用此合同。
/// </summary>
public interface IGoalPriorityGeometry : IGeometryShape
{
    float PriorityAt(Vector3 position);
}
