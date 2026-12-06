using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

// Each component owns its own tether list. Transfer Finish clears those lists,
// while the independent cast/visible queues retain their source lifetimes.
internal sealed class CompoundTransfers
{
    internal List<CompoundTransferAoe> Blades { get; } = [];
    internal List<CompoundTransferAoe> Spirals { get; } = [];
    internal List<CompoundTransferAoe> Lasers { get; } = [];
    internal List<CompoundTransferAoe> Towers { get; } = [];
    internal List<CompoundTransferAoe> Casters { get; } = [];
    internal List<(Vector3 Source, BozjaActor Target)> BladeTethers { get; } = [];
    internal List<(Vector3 Source, float Rotation, BozjaActor Target)> LaserTethers { get; } = [];
    internal List<(Vector3 Source, BozjaActor Target)> TowerTethers { get; } = [];
    internal int MovedLasers { get; private set; }
    internal int MovedTowers { get; private set; }
    private static readonly GeometryTemplate circle = new CircleTemplate(20);
    private static readonly GeometryTemplate rectangle = RayRectangleTemplate.Symmetric(20, 85);
    private static readonly GeometryTemplate donut = new DonutTemplate(8, 43);
    private static readonly GeometryTemplate laser = RayRectangleTemplate.Symmetric(15, 70);
    private static readonly GeometryTemplate tower = new CircleTemplate(5);

    internal void Created(BozjaActor actor, DateTime now)
    {
        if (actor.Actor.Oid == 0x1EB06D && Towers.Count != 6)
            Towers.Add(new(tower, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), 0, now.AddSeconds(9.9d)));
    }

    internal void Tether(BozjaActor source, uint id, BozjaActor? target, DateTime now)
    {
        if (id == 117)
            Spirals.Add(new(new CircleTemplate(8), DungeonEncounter.QuantizedDungeonPosition(source.Actor.Position), 0, now.AddSeconds(8.6d)));
        if (id != 116 || target == null) return;
        BladeTethers.Add((source.Actor.Position, target));
        LaserTethers.Add((source.Actor.Position, source.Actor.Rotation, target));
        TowerTethers.Add((source.Actor.Position, target));
    }

    internal void Start(uint action, Vector3 casterPosition, Vector3 location, float rotation, DateTime bladeActivation, DateTime laserActivation)
    {
        var shape = action switch { 20888 => circle, 20889 => rectangle, 20890 => donut, _ => null };
        if (shape != null)
            Casters.Add(new(shape, new((int)casterPosition.X, 0, (int)casterPosition.Z), 0, bladeActivation));
        if (action == 20901)
            Lasers.Add(new(laser, location with { Y = 0 }, rotation, laserActivation));
    }

    internal void Update(BozjaActor? boss, Func<IReadOnlyList<BozjaActor>> puppets, DateTime now)
    {
        for (var i = Casters.Count - 1; i >= 0; --i)
        {
            var cast = Casters[i];
            for (var j = BladeTethers.Count - 1; j >= 0; --j)
            {
                var tether = BladeTethers[j];
                if (!SameXZ(cast.Origin, tether.Target.Actor.Position)) continue;
                var rotation = 0f;
                if (ReferenceEquals(cast.Shape, rectangle))
                {
                    // Source dereferences BossP2 before looking up Puppet2P.
                    // Preserve the missing-reference failure for its owner to isolate.
                    if (boss == null) throw new InvalidOperationException("PrimeBladeTransfer requires the original Compound2P actor");
                    var matching = AlmostEqual(tether.Source, boss.Actor.Position) ? boss
                        : puppets().FirstOrDefault(p => AlmostEqual(tether.Source, p.Actor.Position));
                    if (matching == null) break;
                    rotation = matching.Actor.Rotation;
                }
                Blades.Add(new(cast.Shape, DungeonEncounter.QuantizedDungeonPosition(tether.Source), rotation, cast.Activation));
                Casters.RemoveAt(i);
                BladeTethers.RemoveAt(j);
                break;
            }
        }
        foreach (var aoe in Lasers)
            for (var j = LaserTethers.Count - 1; j >= 0; --j)
            {
                var tether = LaserTethers[j];
                if (!AlmostEqual(tether.Target.Actor.Position, aoe.Origin)) continue;
                aoe.Origin = tether.Source with { Y = 0 };
                aoe.Rotation = tether.Rotation;
                LaserTethers.RemoveAt(j);
                ++MovedLasers;
                break;
            }
        foreach (var aoe in Towers)
            for (var j = TowerTethers.Count - 1; j >= 0; --j)
            {
                var tether = TowerTethers[j];
                if (!AlmostEqual(tether.Target.Actor.Position, aoe.Origin)) continue;
                aoe.Origin = tether.Source with { Y = 0 };
                aoe.Activation = now.AddSeconds(10.2d);
                TowerTethers.RemoveAt(j);
                ++MovedTowers;
                break;
            }
    }

    internal void Finish(uint action)
    {
        if (action is 20888 or 20889 or 20890) Blades.Clear();
        if (action == 20939) Spirals.Clear();
        if (action == 21531)
        {
            Lasers.Clear();
            MovedLasers = 0;
        }
        if (action is not (20898 or 21562)) return;
        BladeTethers.Clear();
        LaserTethers.Clear();
        TowerTethers.Clear();
    }

    internal void Effect(uint action)
    {
        if (action != 20903) return;
        Towers.Clear();
        MovedTowers = 0;
    }

    internal void Clear()
    {
        Blades.Clear();
        Spirals.Clear();
        Lasers.Clear();
        Towers.Clear();
        Casters.Clear();
        BladeTethers.Clear();
        LaserTethers.Clear();
        TowerTethers.Clear();
        MovedLasers = MovedTowers = 0;
    }

    private static bool SameXZ(Vector3 a, Vector3 b) => a.X == b.X && a.Z == b.Z;
    private static bool AlmostEqual(Vector3 a, Vector3 b) => MathF.Abs(a.X - b.X) <= 1f && MathF.Abs(a.Z - b.Z) <= 1f;
}
