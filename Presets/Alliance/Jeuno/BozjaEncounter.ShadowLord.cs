using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsShadowLord => Definition == ShadowLordCatalog.Definition;
    internal bool HasShadowLordDrawing => IsShadowLord && !Completed && Primary != null;

    private static readonly Vector3 ShadowLordCenter = new(150f, 0f, 800f);
    internal static readonly IGeometryShape ShadowLordDefaultArena = new CircleGeometry(ShadowLordCenter, 30f);

    private static readonly Vector3[] ShadowLordCircles =
    [
        new(166.251f, 0f, 800f),
        new(133.788f, 0f, 800f),
        new(150f, 0f, 816.227f),
        new(150f, 0f, 783.812f),
    ];

    private static readonly Vector2[][] ShadowLordComplexUnions =
    [
        JeunoClipperHelper.PolygonContour(ShadowLordCircles[0], 8f, 64),
        JeunoClipperHelper.PolygonContour(ShadowLordCircles[1], 8f, 64),
        JeunoClipperHelper.PolygonContour(ShadowLordCircles[2], 8f, 64),
        JeunoClipperHelper.PolygonContour(ShadowLordCircles[3], 8f, 64),
        JeunoClipperHelper.RectSEContour(ShadowLordCircles[1], ShadowLordCircles[2], 2f),
        JeunoClipperHelper.RectSEContour(ShadowLordCircles[1], ShadowLordCircles[3], 2f),
        JeunoClipperHelper.RectSEContour(ShadowLordCircles[3], ShadowLordCircles[0], 2f),
        JeunoClipperHelper.RectSEContour(ShadowLordCircles[0], ShadowLordCircles[2], 2f),
    ];

    private static readonly (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena, GeometryTemplate CthonicAoe, GeometryTemplate BattlementsAoe)
        ShadowLordArenaData = BuildShadowLordArenaData();

    private static readonly IGeometryShape ShadowLordComplexArena = ShadowLordArenaData.Arena;
    private static readonly Vector3 ShadowLordComplexCenter = ShadowLordArenaData.Center;
    private static readonly float ShadowLordComplexRadius = ShadowLordArenaData.Radius;
    private static readonly GeometryTemplate ShadowLordCthonicAoeShape = ShadowLordArenaData.CthonicAoe;
    private static readonly GeometryTemplate ShadowLordBattlementsShape = ShadowLordArenaData.BattlementsAoe;

    private static readonly GeometryTemplate ShadowLordUmbraRect = RayRectangleTemplate.Symmetric(60f, 5f);
    private static readonly GeometryTemplate ShadowLordImplosionSmall = new FanTemplate(12f, 180f * (MathF.PI / 180f));
    private static readonly GeometryTemplate ShadowLordImplosionLarge = new FanTemplate(90f, 180f * (MathF.PI / 180f));
    private static readonly GeometryTemplate[] ShadowLordGigaShapes =
    [
        new FanTemplate(60f, 225f * (MathF.PI / 180f)),
        new FanTemplate(60f, 270f * (MathF.PI / 180f)),
        new FanTemplate(60f, 210f * (MathF.PI / 180f)),
    ];
    private static readonly GeometryTemplate ShadowLordBurningCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate ShadowLordBurningDonut = new DonutTemplate(5f, 15f);
    private static readonly GeometryTemplate ShadowLordBurningRect = RayRectangleTemplate.Symmetric(23f, 23f);
    private static readonly GeometryTemplate ShadowLordBindingCircle = new CircleTemplate(9f);
    private static readonly GeometryTemplate ShadowLordEchoCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate ShadowLordUnbridledRect = RayRectangleTemplate.Symmetric(8f, 100f);

    private static readonly Vector3[] ShadowLordNebulaDirs =
    [
        ShadowLordDir(45f),
        -ShadowLordDir(135f),
        -ShadowLordDir(45f),
        ShadowLordDir(135f),
    ];

    private sealed class ShadowLordTower(Vector3 origin, DateTime activation, ulong actorId, long generation)
    {
        internal readonly Vector3 Origin = origin;
        internal readonly DateTime Activation = activation;
        internal readonly ulong ActorId = actorId;
        internal readonly long Generation = generation;
        internal ulong ForbiddenMask;
    }

    private float shadowLordSampleRadius = 30f;
    private bool shadowLordForkExited;
    private bool shadowLordTeleported;
    private bool shadowLordComplex;

    private readonly List<BozjaExaflare> shadowLordUmbraLines = [];
    private readonly List<BozjaAoe> shadowLordUmbraPublished = [];
    private int shadowLordUmbraVersion, shadowLordUmbraLastVersion, shadowLordUmbraLastCount;

    private readonly List<BozjaCast> shadowLordImplosions = [];
    private readonly List<BozjaCast> shadowLordGigaSlashes = [];
    private readonly List<ShadowLordTower> shadowLordTowers = [];
    private BozjaCast? shadowLordCthonicAoe;
    private readonly List<BozjaCast> shadowLordBurnings = [];
    private readonly List<BozjaActor> shadowLordNebulas = [];
    private readonly List<(BozjaActor Target, DateTime Activation, long Generation)> shadowLordEchoes = [];
    private int shadowLordEchoCasts;
    private readonly List<(Vector3 Origin, DateTime Activation, long Generation)> shadowLordBindings = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, long Generation)> shadowLordUnbridleds = [];

    private BozjaRule ShadowLordRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private IEnumerable<BozjaRule> ShadowLordActiveRules
        => shadowLordForkExited ? Definition.Rules.Where(r => r.Component != "Teleport") : Definition.Rules;

    private static Vector3 ShadowLordDir(float deg)
    {
        var rad = deg * (MathF.PI / 180f);
        var (s, c) = ((float, float))Math.SinCos(rad);
        return new(s, 0f, c);
    }

    private static (ClipperPolygon Poly, Vector3 Center, float Radius, IGeometryShape Arena, GeometryTemplate CthonicAoe, GeometryTemplate BattlementsAoe)
        BuildShadowLordArenaData()
    {
        var complexPoly = ClipperPolygon.Difference(ShadowLordComplexUnions, [], out var center, out _, out _, out var radius);
        var arena = complexPoly.ToArenaGeometry(center);
        var relDef = new[] { JeunoClipperHelper.RelRotatedSquareContour(ShadowLordCenter, ShadowLordCenter, 30f, 0f) };
        Vector2[][] relCombined =
        [
            JeunoClipperHelper.RelPolygonContour(ShadowLordCircles[0], ShadowLordCenter, 8f, 64),
            JeunoClipperHelper.RelPolygonContour(ShadowLordCircles[1], ShadowLordCenter, 8f, 64),
            JeunoClipperHelper.RelPolygonContour(ShadowLordCircles[2], ShadowLordCenter, 8f, 64),
            JeunoClipperHelper.RelPolygonContour(ShadowLordCircles[3], ShadowLordCenter, 8f, 64),
            JeunoClipperHelper.RelRectSEContour(ShadowLordCircles[1], ShadowLordCircles[2], ShadowLordCenter, 2f),
            JeunoClipperHelper.RelRectSEContour(ShadowLordCircles[1], ShadowLordCircles[3], ShadowLordCenter, 2f),
            JeunoClipperHelper.RelRectSEContour(ShadowLordCircles[3], ShadowLordCircles[0], ShadowLordCenter, 2f),
            JeunoClipperHelper.RelRectSEContour(ShadowLordCircles[0], ShadowLordCircles[2], ShadowLordCenter, 2f),
        ];
        var cthonicPoly = JeunoClipperHelper.BuildFromRelative(relDef, relCombined);
        var battlementPoly = JeunoClipperHelper.BuildFromRelative(relDef,
            [JeunoClipperHelper.RelRotatedSquareContour(ShadowLordCenter, ShadowLordCenter, 11.5f, 45f * (MathF.PI / 180f))]);
        return (complexPoly, center, radius, arena,
            new JeunoClipperPolygonTemplate(cthonicPoly, ShadowLordCenter),
            new JeunoClipperPolygonTemplate(battlementPoly, ShadowLordCenter));
    }

    private static float ShadowLordExtraCastTime(uint actionId) => actionId switch
    {
        40795u or 40787u => 0.5f,
        40766u or 40767u or 40772u or 40773u or 42020u or 42021u or 42022u or 42023u or 40789u => 1f,
        _ => 0f,
    };

    private void ClearShadowLord()
    {
        shadowLordSampleRadius = 30f;
        shadowLordForkExited = false;
        shadowLordTeleported = false;
        shadowLordComplex = false;
        if (IsShadowLord)
        {
            Arena = ShadowLordDefaultArena;
            Center = ShadowLordCenter;
        }
        shadowLordUmbraLines.Clear();
        shadowLordUmbraPublished.Clear();
        shadowLordUmbraVersion = shadowLordUmbraLastVersion = shadowLordUmbraLastCount = 0;
        shadowLordImplosions.Clear();
        shadowLordGigaSlashes.Clear();
        shadowLordTowers.Clear();
        shadowLordCthonicAoe = null;
        shadowLordBurnings.Clear();
        shadowLordNebulas.Clear();
        shadowLordEchoes.Clear();
        shadowLordEchoCasts = 0;
        shadowLordBindings.Clear();
        shadowLordUnbridleds.Clear();
    }

    private void UpdateShadowLord()
    {
        if (!IsShadowLord)
            return;
        if (!shadowLordForkExited && Active && (Primary?.Cast != null || shadowLordTeleported))
            shadowLordForkExited = true;

        if (shadowLordUmbraLastCount != shadowLordUmbraLines.Count || shadowLordUmbraLastVersion != shadowLordUmbraVersion)
        {
            shadowLordUmbraLastCount = shadowLordUmbraLines.Count;
            shadowLordUmbraLastVersion = shadowLordUmbraVersion;
            shadowLordUmbraPublished.Clear();
            BozjaExaflarePublication.Publish(shadowLordUmbraLines, Now, shadowLordUmbraPublished, ref serial);
        }
    }

    private void ShadowLordIcon(BozjaActor target, uint iconId)
    {
        if (!IsShadowLord || !Active)
            return;
        if (iconId == 545u)
            shadowLordEchoes.Add((target, Now.AddSeconds(9.2d), ++serial));
        else if (iconId == 471u && Primary != null)
            shadowLordUnbridleds.Add((Primary, target, Now.AddSeconds(5.9d), ++serial));
    }

    private void ShadowLordEffect(BozjaActor? caster, uint action, ulong[]? targets)
    {
        if (!IsShadowLord || !Active)
            return;
        switch (action)
        {
            case 40810u:
                shadowLordTeleported = true;
                break;
            case 40792u or 41110u or 41111u when caster != null:
            {
                var cid = caster.Actor.Id;
                for (var i = 0; i < shadowLordTowers.Count; ++i)
                    if (shadowLordTowers[i].ActorId == cid)
                    {
                        shadowLordTowers.RemoveAt(i);
                        break;
                    }
                ulong forbidden = 0;
                if (targets != null)
                {
                    for (var i = 0; i < targets.Length; ++i)
                    {
                        var p = Party.FirstOrDefault(m => m.EntityId == targets[i]);
                        if (p != null && p.Slot is >= 0 and < 64)
                            forbidden |= 1UL << p.Slot;
                    }
                }
                if (forbidden != 0)
                    foreach (var t in shadowLordTowers)
                        t.ForbiddenMask |= forbidden;
                break;
            }
            case 41900u:
                if (++shadowLordEchoCasts >= 5)
                    shadowLordEchoes.Clear();
                break;
            case 40808u:
                if (shadowLordUnbridleds.Count != 0)
                    shadowLordUnbridleds.RemoveAt(0);
                break;
        }
    }

    private bool StartShadowLord(BozjaActor actor, BozjaRule rule)
    {
        if (!IsShadowLord || actor.Cast == null)
            return false;
        var aid = actor.Cast.ActionId;
        switch (rule.Component)
        {
            case "Teleport":
                return true;
            case "UmbraSmash":
            {
                if (aid is 40797u or 40798u or 40799u or 40800u or 40788u)
                {
                    var rot = actor.Cast.Rotation ?? actor.Actor.Rotation;
                    var (s, c) = MathF.SinCos(rot);
                    var origin = actor.Actor.Position with { Y = 0 } + 30f * new Vector3(s, 0f, c);
                    var orthoL = new Vector3(c, 0f, -s);
                    var orthoR = new Vector3(-c, 0f, s);
                    var act = Activation(actor);
                    var halfPi = 90f * (MathF.PI / 180f);
                    shadowLordUmbraLines.Add(new(new(++serial, rule, actor, origin, rot + halfPi, act)
                    {
                        ShapeOverride = ShadowLordUmbraRect,
                    }, 5f * orthoL, 6, 2, 2.3d));
                    shadowLordUmbraLines.Add(new(new(++serial, rule, actor, origin, rot - halfPi, act)
                    {
                        ShapeOverride = ShadowLordUmbraRect,
                    }, 5f * orthoR, 6, 2, 2.3d));
                }
                return true;
            }
            case "Implosion":
            {
                GeometryTemplate? shape = aid switch
                {
                    40774u or 40776u => ShadowLordImplosionLarge,
                    40775u or 40777u => ShadowLordImplosionSmall,
                    _ => null,
                };
                if (shape != null)
                    shadowLordImplosions.Add(new(++serial, rule, actor, actor.Cast.Location with { Y = 0 },
                        actor.Cast.Rotation ?? actor.Actor.Rotation, Activation(actor))
                    {
                        ShapeOverride = shape,
                    });
                return true;
            }
            case "GigaSlash":
            {
                void AddGiga(GeometryTemplate shape, float degOffset, float finishOffset)
                {
                    var r = (actor.Cast.Rotation ?? actor.Actor.Rotation) + degOffset * (MathF.PI / 180f);
                    shadowLordGigaSlashes.Add(new(++serial, rule, actor, actor.Cast.Location with { Y = 0 }, r,
                        Activation(actor, finishOffset))
                    {
                        ShapeOverride = shape,
                    });
                }
                switch (aid)
                {
                    case 40766u:
                        AddGiga(ShadowLordGigaShapes[0], 67.5f, 1f);
                        AddGiga(ShadowLordGigaShapes[1], -90f, 3.1f);
                        break;
                    case 40767u:
                        AddGiga(ShadowLordGigaShapes[0], -67.5f, 1f);
                        AddGiga(ShadowLordGigaShapes[1], 90f, 3.1f);
                        break;
                    case 42020u:
                        AddGiga(ShadowLordGigaShapes[0], 67.5f, 1f);
                        AddGiga(ShadowLordGigaShapes[1], -90f, 3.1f);
                        AddGiga(ShadowLordGigaShapes[2], 0f, 5.2f);
                        break;
                    case 42021u:
                        AddGiga(ShadowLordGigaShapes[0], 67.5f, 1f);
                        AddGiga(ShadowLordGigaShapes[1], -90f, 3.1f);
                        AddGiga(ShadowLordGigaShapes[2], 180f, 5.2f);
                        break;
                    case 42022u:
                        AddGiga(ShadowLordGigaShapes[0], -67.5f, 1f);
                        AddGiga(ShadowLordGigaShapes[1], 90f, 3.1f);
                        AddGiga(ShadowLordGigaShapes[2], 0f, 5.2f);
                        break;
                    case 42023u:
                        AddGiga(ShadowLordGigaShapes[0], -67.5f, 1f);
                        AddGiga(ShadowLordGigaShapes[1], 90f, 3.1f);
                        AddGiga(ShadowLordGigaShapes[2], 180f, 5.2f);
                        break;
                }
                return true;
            }
            case "DamningStrikes":
                if (aid is 40792u or 41110u or 41111u)
                    shadowLordTowers.Add(new(actor.Cast.Location with { Y = 0 }, Activation(actor), actor.Actor.Id, ++serial));
                return true;
            case "CthonicFury":
                if (aid == 40778u)
                    shadowLordCthonicAoe = new(++serial, rule, actor, Center, 0f, Activation(actor))
                    {
                        ShapeOverride = ShadowLordCthonicAoeShape,
                    };
                return true;
            case "BurningCourtMoatKeepBattlements":
            {
                GeometryTemplate? shape = aid switch
                {
                    40780u => ShadowLordBurningCircle,
                    40781u => ShadowLordBurningDonut,
                    40782u => ShadowLordBurningRect,
                    40783u => ShadowLordBattlementsShape,
                    _ => null,
                };
                if (shape != null)
                {
                    var rot = actor.Cast.Rotation ?? actor.Actor.Rotation;
                    shadowLordBurnings.Add(new(++serial, rule, actor, actor.Cast.Location with { Y = 0 }, rot, Activation(actor))
                    {
                        ShapeOverride = shape,
                    });
                }
                return true;
            }
            case "DarkNebula":
                if (aid is 41532u or 40785u)
                    shadowLordNebulas.Add(actor);
                return true;
            case "EchoesOfAgony":
                if (aid == 41899u)
                    shadowLordEchoCasts = 0;
                return true;
            case "BindingSigil":
                if (aid == 41513u)
                    shadowLordBindings.Add((actor.Cast.Location with { Y = 0 }, Activation(actor, 9.6d), ++serial));
                return true;
            case "UnbridledRage":
                return true;
        }
        return false;
    }

    private bool FinishShadowLord(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsShadowLord)
            return false;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "Teleport":
            case "DamningStrikes":
            case "EchoesOfAgony":
            case "UnbridledRage":
                return true;
            case "UmbraSmash":
                if (aid is 40797u or 40798u or 40799u or 40800u or 40788u)
                {
                    var (s, c) = MathF.SinCos(spell.Rotation ?? actor.Actor.Rotation);
                    var origin = actor.Actor.Position with { Y = 0 } + 30f * new Vector3(s, 0f, c);
                    var nextAct = Now.AddSeconds(1d);
                    for (var i = 0; i < shadowLordUmbraLines.Count; ++i)
                    {
                        var l = shadowLordUmbraLines[i];
                        if (MathF.Abs(l.Cast.Origin.X - origin.X) <= 1f && MathF.Abs(l.Cast.Origin.Z - origin.Z) <= 1f)
                        {
                            l.Cast = l.Cast with { Origin = origin + l.Advance, Activation = nextAct };
                            l.Left -= 1;
                            shadowLordUmbraLines[i] = new(l.Cast, l.Advance, l.Left, l.MaxShown, 1d);
                        }
                    }
                }
                else if (aid == 40801u)
                {
                    var pos = actor.Actor.Position with { Y = 0 };
                    for (var i = 0; i < shadowLordUmbraLines.Count; ++i)
                    {
                        var l = shadowLordUmbraLines[i];
                        if (MathF.Abs(l.Cast.Origin.X - pos.X) <= 1f && MathF.Abs(l.Cast.Origin.Z - pos.Z) <= 1f)
                        {
                            var nextLeft = l.Left - 1;
                            if (nextLeft <= 0)
                            {
                                shadowLordUmbraLines.RemoveAt(i);
                            }
                            else
                            {
                                l.Cast = l.Cast with { Origin = pos + l.Advance, Activation = Now.AddSeconds(l.Interval) };
                                l.Left = nextLeft;
                            }
                            ++shadowLordUmbraVersion;
                            break;
                        }
                    }
                }
                return true;
            case "Implosion":
                if (aid is 40774u or 40775u or 40776u or 40777u)
                    shadowLordImplosions.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "GigaSlash":
                if (aid is 40768u or 40769u or 40770u or 40771u or 42024u or 42025u or 42027u or 42028u or 42029u or 42030u)
                    if (shadowLordGigaSlashes.Count != 0)
                        shadowLordGigaSlashes.RemoveAt(0);
                return true;
            case "CthonicFury":
                if (aid == 40778u)
                {
                    shadowLordCthonicAoe = null;
                    shadowLordComplex = true;
                    Arena = ShadowLordComplexArena;
                    Center = ShadowLordComplexCenter;
                    shadowLordSampleRadius = ShadowLordComplexRadius;
                }
                else if (aid == 40779u)
                {
                    shadowLordComplex = false;
                    Arena = ShadowLordDefaultArena;
                    Center = ShadowLordCenter;
                    shadowLordSampleRadius = 30f;
                }
                return true;
            case "BurningCourtMoatKeepBattlements":
                if (aid is 40780u or 40781u or 40782u or 40783u)
                    shadowLordBurnings.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "DarkNebula":
                if (aid is 41532u or 40785u)
                    shadowLordNebulas.Remove(actor);
                return true;
            case "BindingSigil":
                if (aid == 41514u && shadowLordBindings.Count != 0)
                    shadowLordBindings.RemoveAt(0);
                return true;
        }
        return false;
    }

    private IEnumerable<BozjaAoe> ShadowLordVisible(BozjaRule rule)
    {
        if (!IsShadowLord)
            yield break;
        switch (rule.Component)
        {
            case "UmbraSmash":
                foreach (var u in shadowLordUmbraPublished)
                    yield return u;
                break;
            case "Implosion" when shadowLordGigaSlashes.Count == 0:
                foreach (var c in shadowLordImplosions)
                    yield return new(c, false);
                break;
            case "GigaSlash" when shadowLordGigaSlashes.Count != 0:
                yield return new(shadowLordGigaSlashes[0], false, Risky: shadowLordNebulas.Count == 0);
                break;
            case "CthonicFury" when shadowLordCthonicAoe != null:
                yield return new(shadowLordCthonicAoe, false);
                break;
            case "BurningCourtMoatKeepBattlements":
                foreach (var c in shadowLordBurnings)
                    yield return new(c, false);
                break;
            case "BindingSigil" when shadowLordBindings.Count != 0:
            {
                var deadline = shadowLordBindings[0].Activation.AddSeconds(1d);
                foreach (var (origin, act, gen) in shadowLordBindings)
                {
                    if (act >= deadline) break;
                    yield return new(new(gen, rule, Primary!, origin, 0f, act) { ShapeOverride = ShadowLordBindingCircle }, false);
                }
                break;
            }
        }
    }

    internal IEnumerable<(Vector3 Origin, float Radius, float Rotation, bool IsRect)> ShadowLordBaitViews(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsShadowLord || !Active)
            yield break;
        if (rule.Component == "EchoesOfAgony")
        {
            foreach (var (t, _, _) in shadowLordEchoes)
                if (!t.Actor.Dead)
                    yield return (t.Actor.Position, 5f, 0f, false);
        }
        else if (rule.Component == "UnbridledRage")
        {
            foreach (var (s, t, _, _) in shadowLordUnbridleds)
            {
                if (s.Actor.Dead || t.Actor.Dead || ReferenceEquals(t, viewer)) continue;
                var rot = MathF.Atan2(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z);
                var dx = viewer.Actor.Position.X - s.Actor.Position.X;
                var dz = viewer.Actor.Position.Z - s.Actor.Position.Z;
                var (sin, cos) = MathF.SinCos(rot);
                var parr = dx * sin + dz * cos;
                var ortho = MathF.Abs(dx * cos - dz * sin);
                if (parr >= 0f && parr <= 100f && ortho <= 4f)
                    yield return (s.Actor.Position, 100f, rot, true);
            }
        }
    }

    internal IEnumerable<(Vector3 Origin, bool Correct)> ShadowLordTowerViews()
    {
        if (!IsShadowLord || !Active)
            yield break;
        foreach (var t in shadowLordTowers)
        {
            var count = AlthykMembers().Count(x =>
                (t.ForbiddenMask & (1UL << x.Slot)) == 0
                && DistanceSquared(x.Actor.Actor.Position, t.Origin) <= 9f);
            yield return (t.Origin, count == 8);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> ShadowLordMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsShadowLord || rule.Component != "DarkNebula" || shadowLordNebulas.Count == 0)
            yield break;
        var count = shadowLordNebulas.Count > 2 ? 2 : shadowLordNebulas.Count;
        var pos = viewer.Actor.Position;
        var cPos = pos - Center;
        for (var i = 0; i < count; ++i)
        {
            var c = shadowLordNebulas[i];
            var act = Activation(c);
            if (WindImmune(viewer, act))
                continue;
            var dir = c.Cast?.Rotation ?? c.Actor.Rotation;
            var (sin, cos) = MathF.SinCos(dir);
            var orthoL = new Vector3(cos, 0f, -sin);
            var push = orthoL.X * (pos.X - c.Actor.Position.X) + orthoL.Z * (pos.Z - c.Actor.Position.Z) >= 0f ? orthoL : -orthoL;
            var ray = shadowLordComplex
                ? ShadowLordArenaData.Poly.Raycast(pos.X - Center.X, pos.Z - Center.Z, push.X, push.Z)
                : WindurstArenaHelper.IntersectCircleBounds(cPos, push, shadowLordSampleRadius);
            var dist = Math.Min(20f, ray + 0.001f);
            if (dist > 0f)
                yield return (pos, pos + dist * push);
        }
    }

    private IEnumerable<BozjaHint> ShadowLordHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsShadowLord)
            yield break;
        var slot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "DamningStrikes" when shadowLordTowers.Count != 0:
            {
                if (slot is >= 0 and < 64 && shadowLordTowers.Any(t =>
                    (t.ForbiddenMask & (1UL << slot)) != 0
                    && DistanceSquared(viewer.Actor.Position, t.Origin) <= 9f))
                {
                    yield return new("GTFO from tower!");
                    break;
                }
                ShadowLordTower? soaked = null;
                foreach (var t in shadowLordTowers)
                {
                    if ((slot is >= 0 and < 64 && (t.ForbiddenMask & (1UL << slot)) != 0)
                        || DistanceSquared(viewer.Actor.Position, t.Origin) > 9f)
                        continue;
                    soaked = t;
                    break;
                }
                if (soaked != null)
                {
                    var count = AlthykMembers().Count(x =>
                        (soaked.ForbiddenMask & (1UL << x.Slot)) == 0
                        && DistanceSquared(x.Actor.Actor.Position, soaked.Origin) <= 9f);
                    if (count < 8) yield return new("Too few soakers in the tower!");
                    else if (count > 8) yield return new("Too many soakers in the tower!");
                    else yield return new("Soak the tower!", false);
                }
                else
                {
                    var insufficient = shadowLordTowers.Any(t =>
                        (slot < 0 || slot >= 64 || (t.ForbiddenMask & (1UL << slot)) == 0)
                        && AlthykMembers().Count(x => (t.ForbiddenMask & (1UL << x.Slot)) == 0
                            && DistanceSquared(x.Actor.Actor.Position, t.Origin) <= 9f) < 8);
                    if (insufficient) yield return new("Soak the tower!");
                }
                break;
            }
            case "DarkNebula" when shadowLordNebulas.Count != 0:
                if (ShadowLordMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "EchoesOfAgony" when shadowLordEchoes.Count != 0:
            {
                var active = shadowLordEchoes.Where(s => !s.Target.Actor.Dead).Select(s =>
                    new BozjaCast(s.Generation, rule, Primary!, s.Target.Actor.Position, 0f, s.Activation) { Target = s.Target }).ToArray();
                foreach (var h in UniformStackHints(viewer, active, 5f, minSize: 24))
                    yield return h;
                break;
            }
            case "UnbridledRage" when shadowLordUnbridleds.Count != 0:
            {
                var baiting = false;
                var clipped = false;
                var members = Members();
                foreach (var (s, t, _, _) in shadowLordUnbridleds)
                {
                    if (s.Actor.Dead || t.Actor.Dead) continue;
                    var rot = MathF.Atan2(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z);
                    var (sin, cos) = MathF.SinCos(rot);
                    if (ReferenceEquals(t, viewer))
                    {
                        foreach (var m in members)
                        {
                            if (ReferenceEquals(m, viewer)) continue;
                            var dx = m.Actor.Position.X - s.Actor.Position.X;
                            var dz = m.Actor.Position.Z - s.Actor.Position.Z;
                            var parr = dx * sin + dz * cos;
                            var ortho = MathF.Abs(dx * cos - dz * sin);
                            if (parr >= 0f && parr <= 100f && ortho <= 4f)
                            {
                                baiting = true;
                                break;
                            }
                        }
                    }
                    else
                    {
                        var dx = viewer.Actor.Position.X - s.Actor.Position.X;
                        var dz = viewer.Actor.Position.Z - s.Actor.Position.Z;
                        var parr = dx * sin + dz * cos;
                        var ortho = MathF.Abs(dx * cos - dz * sin);
                        if (parr >= 0f && parr <= 100f && ortho <= 4f)
                            clipped = true;
                    }
                }
                if (baiting) yield return new("Bait away from raid!");
                if (clipped) yield return new("GTFO from baited aoe!");
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> ShadowLordNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsShadowLord)
            yield break;
        var slot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "UmbraSmash":
                for (var i = 0; i < shadowLordUmbraLines.Count; ++i)
                {
                    var l = shadowLordUmbraLines[i];
                    if (l.Left != 0)
                        yield return new($"shadow/umbra/{i}", rule.Component, l.Cast.Activation, l.Cast.Shape,
                            DungeonEncounter.QuantizedDungeonPosition(l.Cast.Origin), l.Cast.Rotation);
                }
                break;
            case "Implosion":
            case "CthonicFury":
            case "BurningCourtMoatKeepBattlements":
            case "BindingSigil":
                foreach (var v in ShadowLordVisible(rule))
                    if (v.Risky)
                        yield return new($"shadow/{rule.Component}/{v.Cast.Generation}", rule.Component, v.Cast.Activation,
                            v.Cast.Shape, v.Cast.Origin, v.Cast.Rotation);
                break;
            case "GigaSlash" when shadowLordGigaSlashes.Count != 0:
            {
                var aoe0 = shadowLordGigaSlashes[0];
                if (shadowLordNebulas.Count == 0)
                {
                    yield return new($"shadow/giga/{aoe0.Generation}", rule.Component, aoe0.Activation, aoe0.Shape, aoe0.Origin, aoe0.Rotation);
                    if (shadowLordGigaSlashes.Count > 1 && aoe0.Origin == shadowLordGigaSlashes[1].Origin)
                        yield return new($"shadow/giga/mid/{aoe0.Generation}", rule.Component, aoe0.Activation,
                            new SanDoriaInvertedCircleTemplate(aoe0.Origin, 3f), aoe0.Origin, 0f);
                }
                break;
            }
            case "DamningStrikes" when shadowLordTowers.Count != 0:
            {
                var inTower = shadowLordTowers.Any(t =>
                    (slot < 0 || slot >= 64 || (t.ForbiddenMask & (1UL << slot)) == 0)
                    && DistanceSquared(viewer.Actor.Position, t.Origin) <= 9f
                    && AlthykMembers().Count(x => (t.ForbiddenMask & (1UL << x.Slot)) == 0
                        && DistanceSquared(x.Actor.Actor.Position, t.Origin) <= 9f) == 8);
                var join = new List<Vector3>();
                var avoid = new List<Vector3>();
                foreach (var t in shadowLordTowers)
                {
                    var forbidden = slot is >= 0 and < 64 && (t.ForbiddenMask & (1UL << slot)) != 0;
                    var isInside = DistanceSquared(viewer.Actor.Position, t.Origin) <= 9f;
                    var numInside = AlthykMembers().Count(x => (t.ForbiddenMask & (1UL << x.Slot)) == 0
                        && DistanceSquared(x.Actor.Actor.Position, t.Origin) <= 9f);
                    var correct = numInside == 8;
                    if (!forbidden && (numInside < 8 || isInside && correct))
                        join.Add(t.Origin);
                    else if (forbidden || numInside > 8 || !isInside && correct)
                        avoid.Add(t.Origin);
                }
                if (join.Count == 1)
                    yield return new("shadow/damning/join", rule.Component, shadowLordTowers[0].Activation,
                        new SanDoriaInvertedCircleTemplate(join[0], 3f), join[0], 0f);
                else if (join.Count > 1)
                    yield return new("shadow/damning/join", rule.Component, shadowLordTowers[0].Activation,
                        null, default, 0f, [.. join], JoinRadius: 3f);
                else if (!inTower)
                    for (var i = 0; i < avoid.Count; ++i)
                        yield return new($"shadow/damning/avoid/{i}", rule.Component, shadowLordTowers[0].Activation,
                            new CircleTemplate(3f), avoid[i], 0f);
                break;
            }
            case "DarkNebula" when shadowLordNebulas.Count != 0:
            {
                var c0 = shadowLordNebulas[0];
                var act = Activation(c0);
                var rot = (int)(c0.Actor.Rotation * (180f / MathF.PI));
                (int[]? Circles, Vector3 Dir) spec = rot switch
                {
                    -45 => ([2, 0], ShadowLordNebulaDirs[2]),
                    -135 => ([1, 2], ShadowLordNebulaDirs[3]),
                    134 => ([3, 1], ShadowLordNebulaDirs[0]),
                    44 => ([0, 3], ShadowLordNebulaDirs[1]),
                    _ => default,
                };
                if (spec.Circles == null) yield break;
                var kbRot = MathF.Atan2(spec.Dir.X, spec.Dir.Z);
                var kbDir = new Vector2(spec.Dir.X, spec.Dir.Z);
                if (shadowLordNebulas.Count == 1)
                {
                    var r0 = new JeunoInvertedRectTemplate(ShadowLordCircles[spec.Circles[0]], kbRot, 4f, 0f, 1.75f, kbDir);
                    var r1 = new JeunoInvertedRectTemplate(ShadowLordCircles[spec.Circles[1]], kbRot, 4f, 0f, 1.75f, kbDir);
                    yield return new("shadow/nebula", rule.Component, act,
                        new JeunoInvertedRectIntersectionTemplate([r0, r1], Center, shadowLordSampleRadius), Center, 0f);
                }
                else
                {
                    var c1 = shadowLordNebulas[1];
                    var diff = MathF.Abs(WrapAnglePi(c0.Actor.Rotation - (c1.Actor.Rotation + MathF.PI * 0.5f)));
                    var circleIdx = diff <= (MathF.PI / 180f) ? spec.Circles[0] : spec.Circles[1];
                    var orig = ShadowLordCircles[circleIdx];
                    yield return new("shadow/nebula", rule.Component, act,
                        new JeunoInvertedRectTemplate(orig, kbRot, 4f, 0f, 1.75f, kbDir), orig, kbRot);
                }
                break;
            }
            case "EchoesOfAgony" when shadowLordEchoes.Count != 0:
            {
                var active = shadowLordEchoes.Where(s => !s.Target.Actor.Dead).Select(s =>
                    new BozjaCast(s.Generation, rule, Primary!, s.Target.Actor.Position with { Y = 0 }, 0f, s.Activation) { Target = s.Target }).ToArray();
                foreach (var z in UniformStackNavigation(viewer, "shadow/echoes", rule, active, 5f))
                    yield return z;
                break;
            }
            case "UnbridledRage" when shadowLordUnbridleds.Count != 0:
                foreach (var (s, t, act, gen) in shadowLordUnbridleds)
                {
                    if (s.Actor.Dead || t.Actor.Dead) continue;
                    var sPos = s.Actor.Position with { Y = 0 };
                    if (!ReferenceEquals(t, viewer))
                    {
                        var rot = MathF.Atan2(t.Actor.Position.X - sPos.X, t.Actor.Position.Z - sPos.Z);
                        yield return new($"shadow/unbridled/{gen}", rule.Component, act, ShadowLordUnbridledRect, sPos, rot);
                    }
                    else
                    {
                        foreach (var m in Members())
                        {
                            if (ReferenceEquals(m, viewer) || ReferenceEquals(s, t)) continue;
                            var dx = m.Actor.Position.X - sPos.X;
                            var dz = m.Actor.Position.Z - sPos.Z;
                            var dist = MathF.Sqrt(dx * dx + dz * dz);
                            var halfAngle = MathF.Asin(4f / dist);
                            yield return new($"shadow/unbridled/own/{gen}/{m.BirthOrder}", rule.Component, act,
                                new FanTemplate(100f, 2f * halfAngle), sPos, MathF.Atan2(dx, dz));
                        }
                    }
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> ShadowLordDamage(BozjaRule rule)
    {
        if (!IsShadowLord)
            yield break;
        switch (rule.Component)
        {
            case "DamningStrikes" when shadowLordTowers.Count != 0:
            {
                ulong mask = 0;
                foreach (var t in shadowLordTowers)
                    foreach (var (sl, m) in AlthykMembers())
                        if (!m.Actor.Dead && (t.ForbiddenMask & (1UL << sl)) == 0
                            && DistanceSquared(m.Actor.Position, t.Origin) <= 9f)
                            mask |= 1UL << sl;
                yield return new(mask, shadowLordTowers[0].Activation, "Raidwide");
                break;
            }
            case "UnbridledRage" when shadowLordUnbridleds.Count != 0:
            {
                ulong mask = 0;
                DateTime act = default;
                foreach (var (s, t, a, _) in shadowLordUnbridleds)
                {
                    if (s.Actor.Dead || t.Actor.Dead) continue;
                    if (act == default) act = a;
                    var sl = ViewerSlot(t);
                    if (sl is >= 0 and < 64) mask |= 1UL << sl;
                }
                if (mask != 0)
                    yield return new(mask, act, "Raidwide");
                break;
            }
        }
    }
}
