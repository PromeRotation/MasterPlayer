using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsUn1Ultima => Definition == EndwalkerUnrealCatalog.Un1Ultima;
    internal bool IsUn2Sephirot => Definition == EndwalkerUnrealCatalog.Un2Sephirot;
    internal bool IsUn3Sophia => Definition == EndwalkerUnrealCatalog.Un3Sophia;
    internal bool IsUn4Zurvan => Definition == EndwalkerUnrealCatalog.Un4Zurvan;
    internal bool IsEndwalkerUnreal => IsUn1Ultima || IsUn2Sephirot || IsUn3Sophia || IsUn4Zurvan;

    private sealed record EwUnSimpleKb(BozjaRule Rule, ulong SourceId, Vector3 Origin, float Distance, DateTime Activation, bool IgnoreImmunes);
    private readonly List<EwUnSimpleKb> ewUnSimpleKnockbacks = [];
    internal bool HasEwUnSimpleKb(string component) => ewUnSimpleKnockbacks.Any(k => k.Rule.Component == component);

    private void ClearEndwalkerUnreal(bool phaseTransition)
    {
        ewUnSimpleKnockbacks.Clear();
        if (!phaseTransition)
            Eyes.Clear();
        if (IsUn1Ultima && !phaseTransition) ClearUn1();
        else if (IsUn2Sephirot && !phaseTransition) ClearUn2();
        else if (IsUn3Sophia && !phaseTransition) ClearUn3();
        else if (IsUn4Zurvan) ClearUn4(phaseTransition);
    }

    private void ClearEwUnComponent(string name)
    {
        ewUnSimpleKnockbacks.RemoveAll(k => k.Rule.Component == name);
        if (IsUn1Ultima) ClearUn1Rule(name);
        else if (IsUn2Sephirot) ClearUn2Rule(name);
        else if (IsUn3Sophia) ClearUn3Rule(name);
        else if (IsUn4Zurvan) ClearUn4Rule(name);
    }

    private void ReplayEwUnRule(BozjaRule rule)
    {
        if (IsUn1Ultima) ReplayUn1Rule(rule);
        else if (IsUn2Sephirot) ReplayUn2Rule(rule);
        else if (IsUn3Sophia) ReplayUn3Rule(rule);
        else if (IsUn4Zurvan) ReplayUn4Rule(rule);
    }

    private void UpdateEndwalkerUnreal()
    {
        if (IsUn1Ultima) UpdateUn1();
        else if (IsUn2Sephirot) UpdateUn2();
        else if (IsUn3Sophia) UpdateUn3();
        else if (IsUn4Zurvan) UpdateUn4();
    }

    private void EwUnActorCreated(BozjaActor actor)
    {
        if (IsUn2Sephirot) Un2ActorCreated(actor);
        else if (IsUn4Zurvan) Un4ActorCreated(actor);
    }

    private void EwUnAnimation(ulong source, uint state)
    {
        if (IsUn2Sephirot) Un2Animation(source, state);
        else if (IsUn4Zurvan) Un4Animation(source, state);
    }

    private void EwUnStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (IsUn1Ultima) Un1Status(actor, status, gain, onlyRule);
        else if (IsUn2Sephirot) Un2Status(actor, status, gain, onlyRule);
        else if (IsUn3Sophia) Un3Status(actor, status, gain, onlyRule);
    }

    private void EwUnTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (IsUn4Zurvan) Un4Tether(source, tether, lost, onlyRule);
    }

    private void EwUnIcon(BozjaActor actor, uint icon)
    {
        if (IsUn2Sephirot) Un2Icon(actor, icon);
        else if (IsUn3Sophia) Un3Icon(actor, icon);
        else if (IsUn4Zurvan) Un4Icon(actor, icon);
    }

    private bool StartEwUnRule(BozjaActor actor, BozjaRule rule)
    {
        if (IsUn1Ultima) return StartUn1Rule(actor, rule);
        if (IsUn2Sephirot) return StartUn2Rule(actor, rule);
        if (IsUn3Sophia) return StartUn3Rule(actor, rule);
        return StartUn4Rule(actor, rule);
    }

    private bool FinishEwUnRule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (IsUn1Ultima) return FinishUn1Rule(actor, rule, spell);
        if (IsUn2Sephirot) return FinishUn2Rule(actor, rule, spell);
        if (IsUn3Sophia) return FinishUn3Rule(actor, rule, spell);
        return FinishUn4Rule(actor, rule, spell);
    }

    private void EwUnEffect(BozjaActor caster, uint action, ulong target, Vector3? pos)
    {
        if (IsUn1Ultima) Un1Effect(caster, action, target);
        else if (IsUn2Sephirot) Un2Effect(action, target);
        else if (IsUn3Sophia) Un3Effect(caster, action, target, pos);
        else if (IsUn4Zurvan) Un4Effect(action, target);
    }

    private IEnumerable<BozjaAoe> EwUnVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (IsUn1Ultima) return Un1Visible(rule);
        if (IsUn2Sephirot) return Un2Visible(viewer, rule);
        if (IsUn3Sophia) return Un3Visible(rule);
        return Un4Visible(viewer, rule);
    }

    private IEnumerable<BozjaHint> EwUnHints(BozjaActor viewer, BozjaRule rule)
    {
        if (IsUn1Ultima) return Un1Hints(viewer, rule);
        if (IsUn2Sephirot) return Un2Hints(viewer, rule);
        if (IsUn3Sophia) return Un3Hints(viewer, rule);
        return Un4Hints(viewer, rule);
    }

    private IEnumerable<string> EwUnGlobalHints(BozjaRule rule)
        => IsUn1Ultima ? Un1GlobalHints(rule) : [];

    private IEnumerable<BozjaZone> EwUnNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (IsUn2Sephirot) return Un2Navigation(viewer, rule);
        if (IsUn3Sophia) return Un3Navigation(viewer, rule);
        if (IsUn4Zurvan) return Un4Navigation(viewer, rule);
        return [];
    }

    private IEnumerable<BozjaDamage> EwUnDamage(BozjaRule rule)
    {
        if (IsUn2Sephirot) return Un2Damage(rule);
        if (IsUn3Sophia) return Un3Damage(rule);
        if (IsUn4Zurvan) return Un4Damage(rule);
        return [];
    }

    private IEnumerable<(Vector3 From, Vector3 To)> EwUnMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (IsUn1Ultima) return Un1Movements(viewer, rule);
        if (IsUn2Sephirot) return Un2Movements(viewer, rule);
        if (IsUn3Sophia) return Un3Movements(viewer, rule);
        return Un4Movements(viewer, rule);
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> EwUnForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (IsUn1Ultima) return Un1ForegroundOutlines(viewer, rule);
        if (IsUn2Sephirot) return Un2ForegroundOutlines(viewer, rule);
        if (IsUn3Sophia) return Un3ForegroundOutlines(viewer, rule);
        return Un4ForegroundOutlines(viewer, rule);
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> EwUnForegroundLines(BozjaActor viewer, BozjaRule rule)
        => IsUn4Zurvan ? Un4ForegroundLines(viewer, rule) : [];

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EwUnImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (IsUn1Ultima) return Un1ImportantPlayers(viewer, rule);
        if (IsUn2Sephirot) return Un2ImportantPlayers(viewer, rule);
        if (IsUn4Zurvan) return Un4ImportantPlayers(viewer, rule);
        return [];
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> EwUnDrawEnemies()
    {
        if (IsUn1Ultima) return Un1DrawEnemies();
        if (IsUn2Sephirot) return Un2DrawEnemies();
        if (IsUn3Sophia) return Un3DrawEnemies();
        if (IsUn4Zurvan) return Un4DrawEnemies();
        return [];
    }

    // ---- Shared EndwalkerUnreal helpers ----
    private bool EwUnAddSimpleCast(BozjaActor actor, BozjaRule rule, uint castAid, uint expectedAid,
        GeometryTemplate shape)
    {
        if (castAid != expectedAid || actor.Cast is not { } cast)
            return false;
        Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
        var origin = cast.Location with { Y = 0f };
        Casts.Add(EwExMakeCast(rule, actor, shape, origin, cast.Rotation ?? actor.Actor.Rotation, Activation(actor)));
        return true;
    }

    private bool EwUnAddSimpleKb(BozjaActor actor, BozjaRule rule, uint castAid, uint expectedAid,
        float distance, bool ignoreImmunes)
    {
        if (castAid != expectedAid || actor.Cast is not { } cast)
            return false;
        ewUnSimpleKnockbacks.RemoveAll(k => k.Rule == rule && k.SourceId == actor.Actor.Id);
        var origin = cast.Location with { Y = 0f };
        ewUnSimpleKnockbacks.Add(new(rule, actor.Actor.Id, origin, distance, Activation(actor), ignoreImmunes));
        return true;
    }

    private IEnumerable<BozjaHint> EwUnSimpleKbHints(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var k in ewUnSimpleKnockbacks)
        {
            if (k.Rule != rule) continue;
            if (!k.IgnoreImmunes && EwExIsKnockbackImmune(viewer, k.Activation)) continue;
            var moved = EwUnMoveAwayFromOrigin(viewer.Actor.Position with { Y = 0f }, k.Origin, k.Distance);
            if (!Arena.Contains(moved, 0))
            {
                yield return new("About to be knocked into danger!", true);
                yield break;
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> EwUnSimpleKbMovements(BozjaActor viewer, BozjaRule rule)
    {
        var from = viewer.Actor.Position with { Y = 0f };
        var pos = from;
        foreach (var k in ewUnSimpleKnockbacks)
        {
            if (k.Rule != rule) continue;
            if (!k.IgnoreImmunes && EwExIsKnockbackImmune(viewer, k.Activation)) continue;
            var next = EwUnMoveAwayFromOrigin(pos, k.Origin, k.Distance);
            if (next != pos)
            {
                yield return (pos, next);
                pos = next;
            }
        }
    }

    private static Vector3 EwUnMoveAwayFromOrigin(Vector3 from, Vector3 origin, float distance)
    {
        var dx = from.X - origin.X;
        var dz = from.Z - origin.Z;
        var lenSq = dx * dx + dz * dz;
        if (lenSq <= 0f || distance <= 0f) return from;
        var invLen = 1f / MathF.Sqrt(lenSq);
        var dirX = dx * invLen;
        var dirZ = dz * invLen;
        return new(from.X + distance * dirX, 0f, from.Z + distance * dirZ);
    }

    private IEnumerable<(BozjaActor Origin, BozjaActor Target, float Angle)> EwUnCleaveOrigins(uint enemyOid, bool originAtTarget = false)
    {
        foreach (var e in Actors.Values)
        {
            if (e.Destroyed || e.Actor.Dead || e.Actor.Oid != enemyOid || !e.Actor.Targetable)
                continue;
            if (Actors.GetValueOrDefault(e.Actor.TargetId) is not { } target)
                continue;
            var dx = target.Actor.Position.X - e.Actor.Position.X;
            var dz = target.Actor.Position.Z - e.Actor.Position.Z;
            yield return (originAtTarget ? target : e, target, SbExAngleFromDirection(dx, dz));
        }
    }

    private IEnumerable<BozjaHint> EwUnCleaveHints(BozjaActor viewer, uint enemyOid, GeometryTemplate shape, bool originAtTarget = false)
    {
        var qPos = SbExQuantized(viewer.Actor.Position);
        foreach (var (origin, target, angle) in EwUnCleaveOrigins(enemyOid, originAtTarget))
        {
            if (ReferenceEquals(viewer, target)) continue;
            var hit = shape switch
            {
                FanTemplate fan => SbExConeCheck(qPos, origin.Actor.Position, fan.Radius, angle, fan.AngleRadians * 0.5f),
                CircleTemplate circle => SbExInCircle(qPos, origin.Actor.Position, circle.Radius),
                _ => false,
            };
            if (hit)
            {
                yield return new("GTFO from cleave!", true);
                yield break;
            }
        }
    }

    private static bool EwUnRectCheck(Vector3 pos, Vector3 origin, float rot, float front, float back, float hw)
    {
        var (sin, cos) = EwExDir(rot);
        return SbExRectCheck(pos, origin, sin, cos, front, back, hw);
    }

    private IEnumerable<BozjaZone> EwUnCleaveNavigation(BozjaActor viewer, BozjaRule rule, uint enemyOid, GeometryTemplate shape, bool originAtTarget = false)
    {
        var origins = EwUnCleaveOrigins(enemyOid, originAtTarget).ToArray();
        for (var i = 0; i < origins.Length; ++i)
        {
            var (origin, target, angle) = origins[i];
            var qOrigin = SbExQuantized(origin.Actor.Position);
            if (!ReferenceEquals(viewer, target))
            {
                yield return new($"ewun/{rule.Component}/{i}", rule.Component, default, shape, qOrigin, angle);
                continue;
            }
            foreach (var (_, a) in SbExLivingParty())
            {
                if (ReferenceEquals(a, viewer)) continue;
                var qa = SbExQuantized(a.Actor.Position);
                if (shape is CircleTemplate circle)
                {
                    yield return new($"ewun/{rule.Component}/{i}/{a.BirthOrder}", rule.Component, default, circle, qa, 0f);
                }
                else if (shape is FanTemplate fan)
                {
                    var dx = a.Actor.Position.X - origin.Actor.Position.X;
                    var dz = a.Actor.Position.Z - origin.Actor.Position.Z;
                    yield return new($"ewun/{rule.Component}/{i}/{a.BirthOrder}", rule.Component, default,
                        new SbExConeSdfTemplate(qOrigin, 100f, SbExAngleFromDirection(dx, dz), fan.AngleRadians * 0.5f), qOrigin, 0f);
                }
            }
        }
    }
}
