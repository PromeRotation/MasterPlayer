using System.Numerics;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class FalseIdolArena
{
    internal static readonly Vector3 OriginalCenter = new(-700, 0, -700);
    internal static readonly FalseIdolArenaBounds PhaseOneBounds = new(24.5f);
    internal static readonly FalseIdolArenaBounds PhaseTwoBounds = new(25);
    private static readonly Vector3[] distortionHole = FalseIdolArenaBounds.Polygon(OriginalCenter, 6, Vector3.Zero);
    private static readonly Vector3[] redGirlHole = FalseIdolArenaBounds.Rectangle(new(-700, 0, -723.5f), 25, 1.5f);
    internal static readonly FalseIdolArenaBounds DistortionBounds = new([distortionHole]);
    internal static readonly FalseIdolArenaBounds RedGirlsBounds = new([redGirlHole]);
    internal static readonly FalseIdolArenaBounds CombinedBounds = new([redGirlHole, distortionHole]);
    internal FalseIdolArenaBounds Bounds { get; private set; } = PhaseOneBounds;
    internal Vector3 Center { get; private set; } = OriginalCenter;
    internal IGeometryShape Geometry { get; private set; } = PhaseOneBounds.Resolve(OriginalCenter);
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal Vector3[]? FirstTower { get; private set; }

    internal void EnterPhaseTwo() => Set(PhaseTwoBounds);

    private void Set(FalseIdolArenaBounds bounds, Vector3? center = null)
    {
        Bounds = bounds;
        if (center != null) Center = center.Value;
        Geometry = Bounds.Resolve(Center);
    }

    internal void Start(uint action, Vector3 location, DateTime activation)
    {
        if (action is 23565 or 23537)
            Aoes.Add(new(new CircleTemplate(action == 23565 ? 6 : 7), location with { Y = 0 }, 0, activation));
    }

    internal void Finish(uint action, Vector3 casterPosition)
    {
        if (action == 23537)
        {
            var tower = FalseIdolArenaBounds.Polygon(casterPosition with { Y = 0 }, 7.5f, Vector3.Zero);
            if (FirstTower == null)
            {
                FirstTower = tower;
                Set(new([tower]));
            }
            else
            {
                Set(new([FirstTower, tower]));
                FirstTower = null;
            }
            if (Aoes.Count != 0) Aoes.RemoveAt(0);
        }
        else if (action == 23540) Set(PhaseTwoBounds);
    }

    internal void Map(byte index, uint state, DateTime now)
    {
        if (index != 1) return;
        switch (state)
        {
            case 0x02000100:
                Aoes.Clear();
                Set(ReferenceEquals(Bounds, PhaseTwoBounds) ? DistortionBounds : CombinedBounds);
                break;
            case 0x00800001:
                Set(ReferenceEquals(Bounds, DistortionBounds) ? PhaseTwoBounds : RedGirlsBounds);
                break;
            case 0x08000001: Set(PhaseTwoBounds, OriginalCenter); break;
            case 0x80004000:
                Aoes.Add(new(RayRectangleTemplate.Symmetric(50, 3), new(-700, 0, -725), 0, now.AddSeconds(10d)));
                break;
            case 0x20001000:
                Aoes.Clear();
                Set(RedGirlsBounds, RedGirlsBounds.AutoCenter);
                break;
        }
    }

    internal void Clear()
    {
        Aoes.Clear();
        FirstTower = null;
        Set(PhaseOneBounds, OriginalCenter);
    }
}
