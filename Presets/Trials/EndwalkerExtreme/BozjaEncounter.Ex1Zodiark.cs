using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    // Adikia / Algedon / Ania
    private readonly List<BozjaActor> ex1AdikiaCasters = [];
    private BozjaActor? ex1AlgedonCaster;
    private BozjaActor? ex1AniaTarget;

    // Styx (UniformStackSpread)
    private readonly List<(BozjaActor Target, DateTime Activation)> ex1StyxStacks = [];

    // AstralEclipse
    private readonly int[] ex1EclipsePatterns = new int[3];
    private static readonly Vector3[] Ex1EclipseBasisX = [-Vector3.UnitZ, -Vector3.UnitX, Vector3.UnitZ];
    private static readonly Vector3[] Ex1EclipseBasisY = [-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitX];

    // Exoterikos
    private readonly List<(BozjaActor Source, GeometryTemplate Shape)> ex1ExoSources = [];
    private static readonly GeometryTemplate Ex1ExoSquare = RayRectangleTemplate.Symmetric(42f, 21f);
    private static readonly GeometryTemplate Ex1ExoTriangle = new FanTemplate(47f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Ex1ExoRay = RayRectangleTemplate.Symmetric(14f, 42f);

    // Paradeigma
    private int ex1ParaFlow; // 0=None, 1=CW, 2=CCW
    private readonly List<Vector3> ex1ParaBirds = [];
    private readonly List<Vector3> ex1ParaBehemoths = [];
    private readonly List<(Vector3 Offset, float Angle)> ex1ParaSnakes = [];
    private readonly List<Vector3> ex1ParaFireLines = [];

    internal bool Ex1ApomCast => EwExCount("Apomnemoneumata") > 0;
    internal int Ex1StyxCasts => EwExCount("Styx");
    internal bool Ex1AdikiaDone => ex1AdikiaCasters.Count == 0;
    internal bool Ex1AlgedonDone => ex1AlgedonCaster == null;
    internal bool Ex1AniaDone => ex1AniaTarget == null;
    internal bool Ex1ExoDone => ex1ExoSources.Count == 0;

    internal bool Ex1AllTenebrousCleared()
        => SbExLivingParty().All(p => !p.Actor.Statuses.Any(s => s is { Id: 2832u }));

    private void ClearEx1()
    {
        ex1AdikiaCasters.Clear();
        ex1AlgedonCaster = null;
        ex1AniaTarget = null;
        ex1StyxStacks.Clear();
        Array.Clear(ex1EclipsePatterns);
        ex1ExoSources.Clear();
        ex1ParaFlow = 0;
        ex1ParaBirds.Clear();
        ex1ParaBehemoths.Clear();
        ex1ParaSnakes.Clear();
        ex1ParaFireLines.Clear();
    }

    private void ClearEx1Rule(string name)
    {
        switch (name)
        {
            case "Adikia": ex1AdikiaCasters.Clear(); break;
            case "Algedon": ex1AlgedonCaster = null; break;
            case "Ania": ex1AniaTarget = null; break;
            case "Styx": ex1StyxStacks.Clear(); break;
            case "AstralEclipse": Array.Clear(ex1EclipsePatterns); break;
            case "Exoterikos": ex1ExoSources.Clear(); break;
            case "Paradeigma":
                ex1ParaFlow = 0;
                ex1ParaBirds.Clear();
                ex1ParaBehemoths.Clear();
                ex1ParaSnakes.Clear();
                ex1ParaFireLines.Clear();
                break;
        }
    }

    private void UpdateEx1() { }

    private void Ex1Icon(BozjaActor actor, uint icon)
    {
        if (icon == 316u && EwExHas("Styx"))
            ex1StyxStacks.Add((actor, default));
    }

    private void Ex1Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule)
    {
        if (lost || (onlyRule != null && onlyRule.Component != "Exoterikos") || !EwExHas("Exoterikos"))
            return;
        if (!ReferenceEquals(source, Primary) || Actors.GetValueOrDefault(tether.Target) is not { } target)
            return;
        var shape = Ex1ShapeForSigil(target.Actor.Oid);
        if (shape != null)
            ex1ExoSources.Add((target, shape));
    }

    private void Ex1MapEffect(byte index, uint state)
    {
        if (EwExHas("AstralEclipse") && index is >= 6 and <= 8)
        {
            var seq = index - 6;
            ex1EclipsePatterns[seq] = state switch
            {
                0x00080004u => 0,
                0x00020001u => Ex1BuildEclipsePattern(seq, new(0f, 1f), new(-1f, 0f)),
                0x00200010u => Ex1BuildEclipsePattern(seq, new(1f, 1f), new(0f, 0f)),
                0x00800040u => Ex1BuildEclipsePattern(seq, new(-1f, 1f), new(1f, 0f)),
                0x10000800u => Ex1BuildEclipsePattern(seq, new(1f, 1f), new(0f, -1f)),
                _ => 0xFFFF,
            };
        }
        if (EwExHas("Paradeigma"))
        {
            const float birdBeh = 10.5f;
            const float snakeN = 5.5f;
            const float snakeF = 15.5f;
            const float snakeOrtho = 21f;
            if (index == 2)
            {
                if (state == 0x00020001u) ex1ParaFlow = 1;
                else if (state == 0x00200010u) ex1ParaFlow = 2;
            }
            else if (index == 5)
            {
                if (state == 0x00020001u)
                {
                    ex1ParaFireLines.Add(new(20f, 0f, -20f));
                    ex1ParaFireLines.Add(new(-20f, 0f, 20f));
                }
                else if (state == 0x00400020u)
                {
                    ex1ParaFireLines.Add(new(-20f, 0f, -20f));
                    ex1ParaFireLines.Add(new(20f, 0f, 20f));
                }
            }
            else if (index is >= 9 and <= 24 && state == 0x00200010u)
            {
                switch (index)
                {
                    case 9: ex1ParaBehemoths.Add(new(-birdBeh, 0f, -birdBeh)); break;
                    case 10: ex1ParaBehemoths.Add(new(+birdBeh, 0f, -birdBeh)); break;
                    case 11: ex1ParaBehemoths.Add(new(-birdBeh, 0f, +birdBeh)); break;
                    case 12: ex1ParaBehemoths.Add(new(+birdBeh, 0f, +birdBeh)); break;
                    case 13:
                        ex1ParaSnakes.Add((new(-snakeF, 0f, -snakeOrtho), 0f));
                        ex1ParaSnakes.Add((new(+snakeN, 0f, -snakeOrtho), 0f));
                        break;
                    case 14:
                        ex1ParaSnakes.Add((new(-snakeN, 0f, -snakeOrtho), 0f));
                        ex1ParaSnakes.Add((new(+snakeF, 0f, -snakeOrtho), 0f));
                        break;
                    case 15:
                        ex1ParaSnakes.Add((new(-snakeF, 0f, snakeOrtho), MathF.PI));
                        ex1ParaSnakes.Add((new(+snakeN, 0f, snakeOrtho), MathF.PI));
                        break;
                    case 16:
                        ex1ParaSnakes.Add((new(-snakeN, 0f, snakeOrtho), MathF.PI));
                        ex1ParaSnakes.Add((new(+snakeF, 0f, snakeOrtho), MathF.PI));
                        break;
                    case 17:
                        ex1ParaSnakes.Add((new(-snakeOrtho, 0f, -snakeF), 90f * MathConstants.DegToRad));
                        ex1ParaSnakes.Add((new(-snakeOrtho, 0f, +snakeN), 90f * MathConstants.DegToRad));
                        break;
                    case 18:
                        ex1ParaSnakes.Add((new(-snakeOrtho, 0f, -snakeN), 90f * MathConstants.DegToRad));
                        ex1ParaSnakes.Add((new(-snakeOrtho, 0f, +snakeF), 90f * MathConstants.DegToRad));
                        break;
                    case 19:
                        ex1ParaSnakes.Add((new(snakeOrtho, 0f, -snakeF), -90f * MathConstants.DegToRad));
                        ex1ParaSnakes.Add((new(snakeOrtho, 0f, +snakeN), -90f * MathConstants.DegToRad));
                        break;
                    case 20:
                        ex1ParaSnakes.Add((new(snakeOrtho, 0f, -snakeN), -90f * MathConstants.DegToRad));
                        ex1ParaSnakes.Add((new(snakeOrtho, 0f, +snakeF), -90f * MathConstants.DegToRad));
                        break;
                    case 21: ex1ParaBirds.Add(new(-birdBeh, 0f, -birdBeh)); break;
                    case 22: ex1ParaBirds.Add(new(+birdBeh, 0f, -birdBeh)); break;
                    case 23: ex1ParaBirds.Add(new(-birdBeh, 0f, +birdBeh)); break;
                    case 24: ex1ParaBirds.Add(new(+birdBeh, 0f, +birdBeh)); break;
                }
            }
        }
    }

    private static GeometryTemplate? Ex1ShapeForSigil(uint oid) => oid switch
    {
        0x3590u => Ex1ExoSquare,
        0x3591u => Ex1ExoTriangle,
        0x358Fu => Ex1ExoRay,
        _ => null,
    };

    private static int Ex1BuildEclipseMask(int seq, Vector2 coords)
    {
        var w = Ex1EclipseBasisX[seq] * coords.X + Ex1EclipseBasisY[seq] * coords.Y;
        var xPos = w.X > 0f ? 2 : (w.X < 0f ? 0 : 1);
        var zPos = w.Z > 0f ? 2 : (w.Z < 0f ? 0 : 1);
        return 1 << (zPos * 4 + xPos);
    }

    private static int Ex1BuildEclipsePattern(int seq, Vector2 safe1, Vector2 safe2)
        => 0x777 & ~Ex1BuildEclipseMask(seq, safe1) & ~Ex1BuildEclipseMask(seq, safe2);

    private IEnumerable<Vector3> Ex1EclipseSpots(int pattern)
    {
        if (pattern == 0) yield break;
        for (var z = -1; z <= 1; ++z)
            for (var x = -1; x <= 1; ++x)
                if ((pattern & (1 << ((z + 1) * 4 + (x + 1)))) != 0)
                    yield return Center + 14f * new Vector3(x, 0f, z);
    }

    private IEnumerable<(Vector3 From, Vector3 To)> Ex1EclipseMovements(Vector3 startPos)
    {
        var prev = startPos with { Y = 0f };
        var bossPos = Primary != null ? Primary.Actor.Position with { Y = 0f } : Center;
        foreach (var p in ex1EclipsePatterns)
        {
            if (p == 0) continue;
            if (p == 0xFFFF) break;
            var best = prev;
            var bestScore = float.MaxValue;
            foreach (var pos in Ex1EclipseSpots(~p))
            {
                var score = DistanceSquared(pos, prev) + DistanceSquared(pos, bossPos) * 0.2f;
                if (score < bestScore) { bestScore = score; best = pos; }
            }
            yield return (prev, best);
            prev = best;
        }
    }

    private Vector3 Ex1ParaRotated(Vector3 offset) => ex1ParaFlow switch
    {
        1 => Center + new Vector3(-offset.Z, 0f, offset.X),
        2 => Center + new Vector3(offset.Z, 0f, -offset.X),
        _ => Center + offset,
    };

    private (Vector3 Origin, float Rotation) Ex1ParaRotatedSnake((Vector3 Offset, float Angle) s) => ex1ParaFlow switch
    {
        1 => (Center + new Vector3(-s.Offset.Z, 0f, s.Offset.X), s.Angle - 90f * MathConstants.DegToRad),
        2 => (Center + new Vector3(s.Offset.Z, 0f, -s.Offset.X), s.Angle + 90f * MathConstants.DegToRad),
        _ => (Center + s.Offset, s.Angle),
    };

    private bool Ex1InFireAoe(Vector3 corner, Vector3 pos)
    {
        var p1 = Center + corner;
        var p2 = Ex1ParaRotated(corner);
        var pMid = 0.5f * (p1 + p2);
        var dir = SbExAngleFromDirection(pMid.X - Center.X, pMid.Z - Center.Z);
        return SbExConeCheck(pos, Center, 1000f, dir, 45f * MathConstants.DegToRad);
    }

    private IEnumerable<(BozjaActor Source, GeometryTemplate Shape)> Ex1ActiveExoterikos()
    {
        var hadSideSquare = false;
        DateTime lastRay = default;
        foreach (var (actor, shape) in ex1ExoSources)
        {
            if (ReferenceEquals(shape, Ex1ExoSquare) && MathF.Abs(actor.Actor.Position.X - Center.X) > 10f)
            {
                if (hadSideSquare) continue;
                hadSideSquare = true;
            }
            else if (ReferenceEquals(shape, Ex1ExoRay))
            {
                var finish = actor.Cast != null ? AllianceRaidwideActivation(actor) : default;
                if (lastRay != default && (actor.Cast == null || (finish - lastRay).TotalSeconds > 2d))
                    continue;
                lastRay = finish;
            }
            yield return (actor, shape);
        }
    }

    private bool StartEx1Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return false;
        switch (rule.Component)
        {
            case "Adikia":
                ex1AdikiaCasters.Add(actor);
                return true;
            case "Algedon":
                ex1AlgedonCaster = actor;
                return true;
            case "Ania":
                ex1AniaTarget = Actors.GetValueOrDefault(actor.Cast.TargetId);
                return true;
            case "Exoterikos":
                var shape = Ex1ShapeForSigil(actor.Actor.Oid);
                if (shape != null && !ex1ExoSources.Any(s => ReferenceEquals(s.Source, actor)))
                    ex1ExoSources.Add((actor, shape));
                return true;
            default:
                return false;
        }
    }

    private bool FinishEx1Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Adikia":
                ex1AdikiaCasters.Remove(actor);
                return true;
            case "Algedon":
                ex1AlgedonCaster = null;
                return true;
            case "Ania":
                ex1AniaTarget = null;
                return true;
            case "Exoterikos":
                ex1ExoSources.RemoveAll(s => ReferenceEquals(s.Source, actor));
                return true;
            default:
                return false;
        }
    }

    private void Ex1Effect(uint action)
    {
        if (action == 26612u && EwExHas("Styx"))
            IncEwExCount("Styx");
        else if (action == 28027u && EwExHas("Apomnemoneumata"))
            IncEwExCount("Apomnemoneumata");
    }

    private IEnumerable<BozjaAoe> Ex1Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Adikia":
                foreach (var c in ex1AdikiaCasters)
                    yield return new(EwExMakeCast(rule, c, new CircleTemplate(21f), c.Actor.Position, c.Cast?.Rotation ?? c.Actor.Rotation,
                        c.Cast != null ? AllianceRaidwideActivation(c) : Now), false);
                break;
            case "Algedon":
                if (ex1AlgedonCaster != null)
                    yield return new(EwExMakeCast(rule, ex1AlgedonCaster, RayRectangleTemplate.Symmetric(30f, 60f),
                        ex1AlgedonCaster.Actor.Position, ex1AlgedonCaster.Cast?.Rotation ?? ex1AlgedonCaster.Actor.Rotation,
                        ex1AlgedonCaster.Cast != null ? AllianceRaidwideActivation(ex1AlgedonCaster) : Now), false);
                break;
            case "AstralEclipse":
                var nextPattern = ex1EclipsePatterns.FirstOrDefault(p => p != 0);
                if (nextPattern != 0 && Primary != null)
                    foreach (var p in Ex1EclipseSpots(nextPattern))
                        yield return new(EwExMakeCast(rule, Primary, new CircleTemplate(10f), p, 0f, Now), false);
                break;
            case "Exoterikos":
                foreach (var (src, shape) in Ex1ActiveExoterikos())
                    yield return new(EwExMakeCast(rule, src, shape, src.Actor.Position, src.Cast?.Rotation ?? src.Actor.Rotation,
                        src.Cast != null ? AllianceRaidwideActivation(src) : Now), false);
                break;
            case "Paradeigma":
                if (Primary == null) yield break;
                foreach (var o in ex1ParaBirds)
                    yield return new(EwExMakeCast(rule, Primary, new DonutTemplate(5f, 15f), Ex1ParaRotated(o), 0f, Now), false);
                foreach (var o in ex1ParaBehemoths)
                    yield return new(EwExMakeCast(rule, Primary, new CircleTemplate(15f), Ex1ParaRotated(o), 0f, Now), false);
                foreach (var s in ex1ParaSnakes)
                {
                    var (origin, rot) = Ex1ParaRotatedSnake(s);
                    yield return new(EwExMakeCast(rule, Primary, RayRectangleTemplate.Symmetric(11f, 42f), origin, rot, Now), false);
                }
                foreach (var c in ex1ParaFireLines)
                {
                    var rotPos = Ex1ParaRotated(c) - Center;
                    var poly = new LocalPolygonTemplate([new(c.X, c.Z), new(rotPos.X, rotPos.Z), Vector2.Zero]);
                    yield return new(EwExMakeCast(rule, Primary, poly, Center, 0f, Now), false);
                }
                break;
        }
    }

    private IEnumerable<BozjaHint> Ex1Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Styx":
                foreach (var h in EwExUniformStackHints(viewer, ex1StyxStacks, 5f)) yield return h;
                break;
            case "Adikia":
                if (ex1AdikiaCasters.Any(c => SbExInCircle(viewer.Actor.Position, c.Actor.Position, 21f)))
                    yield return new("GTFO from side smash aoe!");
                break;
            case "Algedon":
                if (ex1AlgedonCaster != null)
                {
                    var (s, c) = MathF.SinCos(ex1AlgedonCaster.Cast?.Rotation ?? ex1AlgedonCaster.Actor.Rotation);
                    if (SbExRectCheck(viewer.Actor.Position, ex1AlgedonCaster.Actor.Position, s, c, 60f, 0f, 15f))
                        yield return new("GTFO from diagonal aoe!");
                }
                break;
            case "Ania":
                if (ex1AniaTarget == null) yield break;
                if (ReferenceEquals(viewer, ex1AniaTarget))
                {
                    if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 3f)))
                        yield return new("GTFO from raid!");
                    if (Primary != null && Primary.Actor.TargetId == ex1AniaTarget.Actor.Id)
                        yield return new("Pass aggro!");
                }
                else
                {
                    if (SbExInCircle(viewer.Actor.Position, ex1AniaTarget.Actor.Position, 3f))
                        yield return new("GTFO from tank!");
                    if (AlthykTank(viewer) && Primary != null && Primary.Actor.TargetId != viewer.Actor.Id)
                        yield return new("Taunt!");
                }
                break;
            case "AstralEclipse":
                var nextPattern = ex1EclipsePatterns.FirstOrDefault(p => p != 0);
                if (nextPattern != 0 && Ex1EclipseSpots(nextPattern).Any(p => SbExInCircle(viewer.Actor.Position, p, 10f)))
                    yield return new("GTFO from explosion!");
                break;
            case "Exoterikos":
                foreach (var (src, shape) in Ex1ActiveExoterikos())
                {
                    var rot = src.Cast?.Rotation ?? src.Actor.Rotation;
                    var hit = ReferenceEquals(shape, Ex1ExoTriangle)
                        ? SbExConeCheck(viewer.Actor.Position, src.Actor.Position, 47f, rot, 30f * MathConstants.DegToRad)
                        : ReferenceEquals(shape, Ex1ExoSquare)
                            ? SbExRectCheck(viewer.Actor.Position, src.Actor.Position, MathF.Sin(rot), MathF.Cos(rot), 21f, 0f, 21f)
                            : SbExRectCheck(viewer.Actor.Position, src.Actor.Position, MathF.Sin(rot), MathF.Cos(rot), 42f, 0f, 7f);
                    if (hit)
                    {
                        yield return new("GTFO from exo aoe!");
                        break;
                    }
                }
                break;
            case "Paradeigma":
                if (ex1ParaBirds.Any(b => { var o = Ex1ParaRotated(b); return SbExInCircle(viewer.Actor.Position, o, 15f) && !SbExInCircle(viewer.Actor.Position, o, 5f); })
                    || ex1ParaBehemoths.Any(b => SbExInCircle(viewer.Actor.Position, Ex1ParaRotated(b), 15f)))
                    yield return new("GTFO from bird/behemoth aoe!");
                if (ex1ParaSnakes.Any(sn => { var (o, r) = Ex1ParaRotatedSnake(sn); var (s, c) = MathF.SinCos(r); return SbExRectCheck(viewer.Actor.Position, o, s, c, 42f, 0f, 5.5f); }))
                    yield return new("GTFO from snake aoe!");
                if (ex1ParaFireLines.Any(c => Ex1InFireAoe(c, viewer.Actor.Position)))
                    yield return new("GTFO from fire aoe!");
                break;
        }
    }

    private IEnumerable<BozjaZone> Ex1Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "Styx")
            foreach (var z in EwExUniformStackNavigation(viewer, rule, ex1StyxStacks, 5f))
                yield return z;
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ex1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "Styx")
            foreach (var o in EwExUniformStackOutlines(viewer, rule, ex1StyxStacks, 5f)) yield return o;
        else if (rule.Component == "Ania" && ex1AniaTarget != null)
            yield return (EwExMakeCast(rule, ex1AniaTarget, new CircleTemplate(3f), ex1AniaTarget.Actor.Position, 0f, Now), false);
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Ex1ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "AstralEclipse")
        {
            foreach (var (from, to) in Ex1EclipseMovements(viewer.Actor.Position))
                yield return (from, to, true);
        }
        else if (rule.Component == "Paradeigma" && ex1ParaFireLines.Count == 2)
        {
            yield return (Center + ex1ParaFireLines[0], Center + ex1ParaFireLines[1], false);
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> Ex1ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "Styx")
        {
            foreach (var s in ex1StyxStacks)
                if (!ReferenceEquals(s.Target, viewer))
                    yield return (s.Target, false, null);
        }
        else if (rule.Component == "Ania" && ex1AniaTarget != null)
        {
            if (ReferenceEquals(viewer, ex1AniaTarget))
            {
                foreach (var (_, a) in SbExLivingParty(true))
                    if (!ReferenceEquals(a, viewer) && SbExInCircle(a.Actor.Position, ex1AniaTarget.Actor.Position, 3f))
                        yield return (a, false, null);
            }
            else
            {
                yield return (ex1AniaTarget, true, null);
            }
        }
    }
}
