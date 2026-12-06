using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsRokkonGorai => Definition.Key == "V23Gorai";
    internal bool HasGoraiDrawing => IsRokkonGorai && Primary != null && !Completed;
    private readonly List<Vector3> goraiOctagons = [];
    private readonly Dictionary<uint, List<BozjaActor>> goraiEnemies = [];
    private readonly List<BozjaAoe> goraiThunder = [], goraiFlames = [], goraiRotationViews = [], goraiStringViews = [];
    private readonly List<(BozjaCast Cast, float Increment, int Remaining)> goraiRotations = [];
    private readonly List<(BozjaCast Cast, int Stage)> goraiStrings = [];
    internal List<RokkonGoraiTower> GoraiTowers { get; } = [];
    private BozjaCast? goraiBorder;
    private DateTime goraiRaidwide;
    private int goraiOrbCounter, goraiRotationCount, goraiRotationVersion, goraiRotationSize;
    private int goraiStringCount, goraiStringVersion, goraiStringSize;
    private static readonly GeometryTemplate[] goraiStringShapes =
        [new CircleTemplate(10), new DonutTemplate(10, 20), new DonutTemplate(20, 30)];

    private BozjaRule GoraiRule(string component) => Definition.Rules.Single(r => r.Component == component);

    private void ClearGorai()
    {
        goraiOctagons.Clear();
        goraiEnemies.Clear();
        goraiThunder.Clear();
        goraiFlames.Clear();
        goraiRotationViews.Clear();
        goraiStringViews.Clear();
        goraiRotations.Clear();
        goraiStrings.Clear();
        GoraiTowers.Clear();
        goraiBorder = null;
        goraiRaidwide = default;
        goraiOrbCounter = goraiRotationCount = goraiRotationVersion = goraiRotationSize = 0;
        goraiStringCount = goraiStringVersion = goraiStringSize = 0;
    }

    private void BeginGoraiRule(BozjaActor actor, BozjaRule rule)
    {
        if (rule.Component == "Thundercall")
        {
            GoraiCreated(actor);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) GoraiStatus(actor, status, true);
        }
        if (actor.Cast != null) Start(actor, rule);
    }

    private void GoraiCreated(BozjaActor actor)
    {
        if (IsRokkonGorai && goraiEnemies.TryGetValue(actor.Actor.Oid, out var enemies) && !enemies.Contains(actor))
            enemies.Add(actor);
        if (!IsRokkonGorai || !Active || actor.Actor.Oid != 0x3F60 || goraiOrbCounter >= 2) return;
        ++goraiOrbCounter;
        GoraiThunder(actor, 18, Now.AddSeconds(10.8d));
    }

    private List<BozjaActor> GoraiEnemies(uint oid)
    {
        if (!goraiEnemies.TryGetValue(oid, out var enemies))
            goraiEnemies[oid] = enemies = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid).ToList();
        return enemies;
    }

    private void GoraiDestroyed(BozjaActor actor)
    {
        if (IsRokkonGorai) goraiEnemies.GetValueOrDefault(actor.Actor.Oid)?.Remove(actor);
    }

    private void GoraiThunder(BozjaActor actor, float radius, DateTime activation)
        => goraiThunder.Add(new(new(++serial, GoraiRule("Thundercall"), actor,
            DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position) with { Y = 0 }, 0, activation)
            { ShapeOverride = new CircleTemplate(radius) }, false));

    private void GoraiStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsRokkonGorai || !Active || !gain || status.Id != 2970 || actor.Actor.Oid != 0x3F60) return;
        var activation = Now.AddSeconds(10d);
        GoraiThunder(actor, 8, activation);
        foreach (var other in GoraiEnemies(0x3F60))
            if (!ReferenceEquals(other, actor)) GoraiThunder(other, 18, activation);
    }

    private bool StartGorai(BozjaActor actor, BozjaRule rule)
    {
        if (!IsRokkonGorai) return false;
        var spell = actor.Cast!;
        BozjaCast Cast(double delay = 0) => new(++serial, rule, actor, spell.Location with { Y = 0 },
            spell.Rotation ?? actor.Actor.Rotation, Activation(actor, delay));
        switch (rule.Component)
        {
            case "ArenaChange":
                if (SampleRadius > 20)
                    goraiBorder = Cast(.5d) with { Origin = Center, Rotation = 0, ShapeOverride = new RokkonYozakuraBorderTemplate(Center) };
                return true;
            case "Unenlightenment":
                if (spell.ActionId == 34048) goraiRaidwide = Activation(actor, .5d);
                return true;
            case "WorldlyPursuit":
                if (spell.ActionId is 34042 or 34043)
                    goraiRotations.Add((Cast() with { ShapeOverride = new DungeonCrossTemplate(60, 10) },
                        (spell.ActionId == 34043 ? -22.5f : 22.5f) * (MathF.PI / 180), 5));
                return true;
            case "StringSnap":
                if (spell.ActionId == 34026) goraiStrings.Add((Cast() with { Rotation = 0 }, 0));
                return true;
            case "FlameAndSulphur":
                if (spell.ActionId is 34008 or 34009)
                {
                    var split = spell.ActionId == 34009;
                    foreach (var oid in new uint[] { 0x1EB893, 0x1EB894 })
                        foreach (var enemy in GoraiEnemies(oid))
                        {
                            GeometryTemplate shape = oid == 0x1EB893 ? RayRectangleTemplate.Symmetric(split ? 5 : 10, 46)
                                : split ? new DonutTemplate(5, 16) : new CircleTemplate(11);
                            void Add(Vector3 origin) => goraiFlames.Add(new(Cast(3.1d) with
                            {
                                Origin = DungeonEncounter.QuantizedDungeonPosition(origin) with { Y = 0 },
                                Rotation = enemy.Actor.Rotation, ShapeOverride = shape,
                            }, false));
                            if (split && oid == 0x1EB893)
                            {
                                var rot = enemy.Actor.Rotation;
                                var (sin, cos) = Math.SinCos(rot);
                                var offset = new Vector3((float)cos, 0, -(float)sin) * 7.5f;
                                Add(enemy.Actor.Position + offset);
                                Add(enemy.Actor.Position - offset);
                            }
                            else Add(enemy.Actor.Position);
                        }
                }
                return true;
            case "Thundercall":
            case "TorchingTorment":
            case "MalformedPrayer":
                return true;
            default:
                return false;
        }
    }

    private bool FinishGorai(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsRokkonGorai) return false;
        if (rule.Component == "WorldlyPursuit")
        {
            if (spell.ActionId is 34042 or 34043 or 34044)
            {
                ++goraiRotationCount;
                if (goraiRotations.Count != 0)
                {
                    var sequence = goraiRotations[0];
                    if (--sequence.Remaining == 0) goraiRotations.RemoveAt(0);
                    else goraiRotations[0] = (sequence.Cast with
                    {
                        Rotation = sequence.Cast.Rotation + sequence.Increment, Activation = Now.AddSeconds(3.7d),
                    }, sequence.Increment, sequence.Remaining);
                }
            }
            return true;
        }
        if (rule.Component == "StringSnap")
        {
            if (goraiStrings.Count != 0 && spell.ActionId is >= 34026 and <= 34028)
            {
                ++goraiStringCount;
                var stage = (int)spell.ActionId - 34026;
                var index = goraiStrings.FindIndex(s => s.Stage == stage
                    && MathF.Abs(s.Cast.Origin.X - spell.Location.X) <= 1
                    && MathF.Abs(s.Cast.Origin.Z - spell.Location.Z) <= 1
                    && MathF.Abs(s.Cast.Rotation) <= .05f);
                if (index >= 0)
                {
                    if (stage == 2) goraiStrings.RemoveAt(index);
                    else goraiStrings[index] = (goraiStrings[index].Cast with { Activation = Now.AddSeconds(2d) }, stage + 1);
                }
            }
            return true;
        }
        return rule.Kind == BozjaRuleKind.CastCounter || rule.Component == "TorchingTorment";
    }

    private void GoraiEffect(uint action)
    {
        if (!IsRokkonGorai || !Active) return;
        if (action is 34036 or 34037) goraiThunder.Clear();
        if (action is 34010 or 34011 or 34013 or 34014) goraiFlames.Clear();
        if (action == 34049) goraiRaidwide = default;
        if (action == 34018 && GoraiTowers.Count != 0) GoraiTowers.RemoveAt(0);
        if (action == 34047)
        {
            var first = Casts.FindIndex(c => c.Rule.Component == "TorchingTorment");
            if (first >= 0) Casts.RemoveAt(first);
        }
    }

    private void GoraiIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsRokkonGorai || !Active || icon != 344 || Primary == null) return;
        Casts.Add(new(++serial, GoraiRule("TorchingTorment"), Primary, default, 0, Now.AddSeconds(5.9d))
            { Target = Actors.GetValueOrDefault(target) ?? actor });
    }

    private void GoraiMap(byte index, uint state)
    {
        if (!IsRokkonGorai || !Active) return;
        if (index == 0x16 && state == 0x00020001)
        {
            Arena = new RectangleGeometry(Center, 0, 40, 40);
            goraiBorder = null;
        }
        else if (index is >= 0x3D and <= 0x40 && state != 0x00020001)
        {
            var center = new Vector3(index is 0x3D or 0x3F ? 731 : 751, 0, index <= 0x3E ? -200 : -180);
            if (state == 0x00200010) goraiOctagons.Add(center);
            else goraiOctagons.Remove(center);
            Arena = RokkonGoraiArena.Build(Center, goraiOctagons);
            Center = Arena.Position;
        }
        if (state != 0x00020001 || index is < 0x1F or > 0x26) return;
        Vector3[] positions =
        [
            new(741, 0, -201), new(748.778f, 0, -197.778f), new(752, 0, -190), new(748.778f, 0, -182.222f),
            new(741, 0, -179), new(733.222f, 0, -182.222f), new(730, 0, -190), new(733.222f, 0, -197.778f),
        ];
        GoraiTowers.Add(new(++serial, DungeonEncounter.QuantizedDungeonPosition(positions[index - 0x1F]), Now.AddSeconds(9d)));
    }

    private void UpdateGorai()
    {
        if (!IsRokkonGorai || !Active) return;
        Casts.RemoveAll(c => c.Rule.Component == "TorchingTorment" && c.Target!.Actor.Dead);
        for (var i = 0; i < GoraiTowers.Count; ++i)
            GoraiTowers[i] = GoraiTowers[i] with { Min = i == 0 ? 1 : 0, Max = i == 0 ? 4 : 0 };
        if (goraiRotationSize != goraiRotations.Count || goraiRotationVersion != goraiRotationCount)
        {
            goraiRotationSize = goraiRotations.Count;
            goraiRotationVersion = goraiRotationCount;
            goraiRotationViews.Clear();
            foreach (var sequence in goraiRotations) goraiRotationViews.Add(new(sequence.Cast, false));
        }
        if (goraiStringSize != goraiStrings.Count || goraiStringVersion != goraiStringCount)
        {
            goraiStringSize = goraiStrings.Count;
            goraiStringVersion = goraiStringCount;
            goraiStringViews.Clear();
            foreach (var sequence in goraiStrings)
                goraiStringViews.Add(new(sequence.Cast with { ShapeOverride = goraiStringShapes[sequence.Stage] }, false));
        }
    }

    private IEnumerable<BozjaAoe> GoraiVisible(BozjaRule rule)
    {
        if (!IsRokkonGorai) return [];
        return rule.Component switch
        {
            "ArenaChange" => goraiBorder is { } border ? [new(border, false)] : [],
            "Thundercall" => goraiThunder,
            "FlameAndSulphur" => goraiFlames,
            "WorldlyPursuit" => goraiRotationViews,
            "StringSnap" => goraiStringViews,
            _ => [],
        };
    }

    internal IEnumerable<BozjaActor> GoraiDrawEnemies()
        => HasGoraiDrawing ? new[] { Primary! }.Concat(GoraiEnemies(0x3F5D)) : [];
}
