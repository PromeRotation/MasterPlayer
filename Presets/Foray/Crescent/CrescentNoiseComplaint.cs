using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentNoiseComplaint
{
    internal CrescentLockedAoeQueue Lightning { get; } = new(3.5d);
    internal List<SuperiorFlightAoe> Rushes { get; } = [];
    internal List<BozjaActor> Birds { get; } = [];
    internal bool? Cardinal { get; private set; }
    internal bool ShowBait { get; private set; }
    internal int NumCasts { get; private set; }
    private DateTime baitActivation;

    internal void Start(uint action, ulong actor, Vector3 location, float rotation, DateTime activation)
    {
        GeometryTemplate? shape = action switch
        {
            41186 => new CircleTemplate(12),
            41187 => new CircleTemplate(30),
            41184 => new FanTemplate(70, 2f * (22.5f * (MathF.PI / 180f))),
            _ => null,
        };
        if (shape == null) return;
        Lightning.Add(actor, shape, location, rotation, activation);
        if (Lightning.Pending.Count > 4) Lightning.SortByActivation();
    }

    internal void Status(bool? cardinal, BozjaActor primary, Vector3 center, DateTime now)
    {
        Cardinal = cardinal;
        if (cardinal != null) Init(primary, center, now);
    }

    internal void Icon(BozjaActor actor, BozjaActor primary, Vector3 center, DateTime now)
    {
        if (Rushes.Count == 0) Birds.Clear();
        Birds.Add(actor);
        if (NumCasts != 1) Init(primary, center, now);
        else
        {
            ShowBait = true;
            baitActivation = now.AddSeconds(6.3d);
        }
    }

    private void Init(BozjaActor primary, Vector3 center, DateTime now)
    {
        if (Rushes.Count != 0 || Birds.Count == 0 || Cardinal == null) return;
        var bird = Birds[0].Actor.Position with { Y = 0 };
        // Destination uses the module's fixed ArenaCenter, while the dynamic
        // bait rectangle below uses its quantized current Arena.Center.
        var delta = bird - new Vector3(461, 0, -363);
        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        var normalized = length > 0f ? delta * (1f / length) : default;
        var destination = DungeonEncounter.QuantizedDungeonPosition(bird - 6f * normalized);
        var origin = primary.Actor.Position with { Y = 0 };
        var dir = destination - origin;
        var angle = MathF.Atan2(dir.X, dir.Z);
        Rushes.Add(new(RayRectangleTemplate.Symmetric(8, MathF.Sqrt(dir.X * dir.X + dir.Z * dir.Z)),
            DungeonEncounter.QuantizedDungeonPosition(origin), angle, now.AddSeconds(6.3d)));
        Rushes.Add(new(new CircleTemplate(30), DungeonEncounter.QuantizedDungeonPosition(destination), 0, now.AddSeconds(9.4d)));
        var coneAngle = angle + (Cardinal == true ? 0f : 45f) * (MathF.PI / 180f);
        for (var i = 0; i < 4; ++i)
            Rushes.Add(new(new FanTemplate(70, 2f * (22.5f * (MathF.PI / 180f))),
                destination, coneAngle + i * (90f * (MathF.PI / 180f)), now.AddSeconds(10.5d)));
    }

    internal IEnumerable<SuperiorFlightAoe> Visible(Vector3 center)
    {
        if (!ShowBait || Birds.Count == 0) return Rushes;
        var dir = (Birds[0].Actor.Position with { Y = 0 }) - center;
        return [new(RayRectangleTemplate.Symmetric(8, MathF.Sqrt(dir.X * dir.X + dir.Z * dir.Z)),
            DungeonEncounter.QuantizedDungeonPosition(center), MathF.Atan2(dir.X, dir.Z), baitActivation)];
    }

    internal void Finish(uint action, ulong actor)
    {
        if (action is 41186 or 41187 or 41184) Lightning.Finish(actor);
        if (action == 41179 && Rushes.Count != 0) Rushes.RemoveAt(0);
    }

    internal void Effect(uint action, BozjaActor primary, Vector3 center, DateTime now)
    {
        if (action == 41178)
        {
            ShowBait = false;
            if (++NumCasts == 5) NumCasts = 1;
            if (Rushes.Count != 0) Rushes.RemoveAt(0);
            if (Birds.Count != 0) Birds.RemoveAt(0);
        }
        if (action == 42984 && Rushes.Count != 0)
        {
            Rushes.RemoveAt(0);
            Init(primary, center, now);
        }
    }

    // The host's existing strong-goal channel does not accept a lone weight-5
    // goal. Retain the source intent for diagnostics, without a forced safe area.
    internal (Vector3 Origin, float Radius, float Weight)? WeakGoal
        => ShowBait && Birds.Count != 0 ? (Birds[0].Actor.Position, 12f, 5f) : null;
}
