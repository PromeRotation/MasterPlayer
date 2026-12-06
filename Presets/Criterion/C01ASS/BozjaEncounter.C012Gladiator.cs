using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private enum GladiatorChargeRole { Ignore, Target, TargetNotFirst, Share, ShareNotFirst, Avoid }

    // SculptorsPassion
    private BozjaActor? gladiatorSculptorSource;
    private readonly GladiatorChargeRole[] gladiatorSculptorRoles = new GladiatorChargeRole[64];
    private int gladiatorSculptorCount;

    // CurseOfTheFallen
    private readonly List<BozjaActor> gladiatorCurseFallen = [];
    private BozjaActor? gladiatorCurseThunderous;
    private ulong gladiatorCurseLingering;
    private DateTime gladiatorCurseSpreadResolve, gladiatorCurseStackResolve;
    private bool gladiatorCurseDirty;
    private readonly List<(BozjaActor Target, DateTime Activation)> gladiatorActiveCurseSpreads = [];
    private (BozjaActor Target, DateTime Activation, ulong Forbidden)? gladiatorActiveCurseStack;

    // GoldenSilverFlame
    private readonly List<BozjaActor> gladiatorGoldenFlames = [];
    private readonly List<BozjaActor> gladiatorSilverFlames = [];
    private readonly int[] gladiatorFlameDebuffs = new int[64];

    // ScreamOfTheFallen
    private readonly List<BozjaActor> gladiatorScreamSpreads = [];
    private ulong gladiatorScreamSecond;
    private readonly List<BozjaActor> gladiatorScreamTowers = [];
    private int gladiatorScreamCount;

    internal bool GladiatorCurseActive => gladiatorActiveCurseSpreads.Count > 0 || gladiatorActiveCurseStack != null;
    internal bool GladiatorCellsActive => gladiatorGoldenFlames.Count + gladiatorSilverFlames.Count > 0;

    private static bool GladiatorIsTank(BozjaActor actor)
        => JobRoleHelper.IsTank(actor.Actor.ClassJob);

    private void ResetC012GladiatorState()
    {
        gladiatorSculptorSource = null;
        Array.Clear(gladiatorSculptorRoles);
        gladiatorSculptorCount = 0;

        gladiatorCurseFallen.Clear();
        gladiatorCurseThunderous = null;
        gladiatorCurseLingering = 0;
        gladiatorCurseSpreadResolve = gladiatorCurseStackResolve = default;
        gladiatorCurseDirty = false;
        gladiatorActiveCurseSpreads.Clear();
        gladiatorActiveCurseStack = null;

        gladiatorGoldenFlames.Clear();
        gladiatorSilverFlames.Clear();
        Array.Clear(gladiatorFlameDebuffs);

        gladiatorScreamSpreads.Clear();
        gladiatorScreamSecond = 0;
        gladiatorScreamTowers.Clear();
        gladiatorScreamCount = 0;
    }

    private void OnEnterGladiatorRule(string component)
    {
        switch (component)
        {
            case "SculptorsPassion":
                gladiatorSculptorSource = null;
                Array.Clear(gladiatorSculptorRoles);
                gladiatorSculptorCount = 0;
                break;
            case "CurseOfTheFallen":
                gladiatorCurseFallen.Clear();
                gladiatorCurseThunderous = null;
                gladiatorCurseLingering = 0;
                gladiatorCurseSpreadResolve = gladiatorCurseStackResolve = default;
                gladiatorCurseDirty = false;
                gladiatorActiveCurseSpreads.Clear();
                gladiatorActiveCurseStack = null;
                break;
            case "GoldenSilverFlame":
                gladiatorGoldenFlames.Clear();
                gladiatorSilverFlames.Clear();
                Array.Clear(gladiatorFlameDebuffs);
                break;
            case "ScreamOfTheFallen":
                gladiatorScreamSpreads.Clear();
                gladiatorScreamSecond = 0;
                gladiatorScreamTowers.Clear();
                gladiatorScreamCount = 0;
                break;
        }
    }

    private void OnExitGladiatorRule(string component)
    {
        switch (component)
        {
            case "SculptorsPassion":
                gladiatorSculptorSource = null;
                Array.Clear(gladiatorSculptorRoles);
                c01AssCounts[component] = gladiatorSculptorCount;
                break;
            case "CurseOfTheFallen":
                gladiatorActiveCurseSpreads.Clear();
                gladiatorActiveCurseStack = null;
                break;
            case "GoldenSilverFlame":
                gladiatorGoldenFlames.Clear();
                gladiatorSilverFlames.Clear();
                break;
            case "ScreamOfTheFallen":
                gladiatorScreamSpreads.Clear();
                gladiatorScreamTowers.Clear();
                c01AssCounts[component] = gladiatorScreamCount;
                break;
        }
    }

    private void C012GladiatorStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        if (!gain)
            return;
        if ((singleRule == null || singleRule.Component == "CurseOfTheFallen") && C01AssHas("CurseOfTheFallen"))
        {
            switch (status.Id)
            {
                case 3290u:
                    gladiatorCurseFallen.Add(actor);
                    gladiatorCurseSpreadResolve = status.ExpiresAt;
                    gladiatorCurseDirty = true;
                    break;
                case 3293u:
                    gladiatorCurseThunderous = actor;
                    gladiatorCurseStackResolve = status.ExpiresAt;
                    gladiatorCurseDirty = true;
                    break;
                case 3292u:
                    if (ViewerSlot(actor) is >= 0 and < 64 and var slot)
                    {
                        gladiatorCurseLingering |= 1UL << slot;
                        gladiatorCurseDirty = true;
                    }
                    break;
            }
        }
        if ((singleRule == null || singleRule.Component == "GoldenSilverFlame") && C01AssHas("GoldenSilverFlame"))
        {
            var debuff = status.Id switch
            {
                3295u => status.Param,
                3296u => status.Param << 16,
                _ => 0,
            };
            if (debuff != 0 && ViewerSlot(actor) is >= 0 and < 64 and var fSlot)
                gladiatorFlameDebuffs[fSlot] |= debuff;
        }
        if ((singleRule == null || singleRule.Component == "ScreamOfTheFallen") && C01AssHas("ScreamOfTheFallen"))
        {
            switch (status.Id)
            {
                case 3004u:
                    gladiatorScreamSpreads.Add(actor);
                    break;
                case 3005u:
                    if (ViewerSlot(actor) is >= 0 and < 64 and var sSlot)
                        gladiatorScreamSecond |= 1UL << sSlot;
                    break;
            }
        }
    }

    private bool StartC012Gladiator(BozjaActor actor, BozjaRule rule)
    {
        var aid = actor.Cast!.ActionId;
        switch (C01AssCanonical(rule.Component))
        {
            case "SculptorsPassion":
                return true;
            case "GoldenSilverFlame":
                if (aid is 30319u or 30641u) gladiatorGoldenFlames.Add(actor);
                else if (aid is 30320u or 30642u) gladiatorSilverFlames.Add(actor);
                return true;
            case "ScreamOfTheFallen":
                if (aid is 30314u or 30636u) gladiatorScreamTowers.Add(actor);
                return true;
            default:
                return false;
        }
    }

    private bool FinishC012Gladiator(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "SculptorsPassion":
                return true;
            case "GoldenSilverFlame":
                if (spell.ActionId is 30319u or 30641u) gladiatorGoldenFlames.Remove(actor);
                else if (spell.ActionId is 30320u or 30642u) gladiatorSilverFlames.Remove(actor);
                return true;
            case "ScreamOfTheFallen":
                if (spell.ActionId is 30314u or 30636u)
                {
                    ++gladiatorScreamCount;
                    c01AssCounts["ScreamOfTheFallen"] = gladiatorScreamCount;
                    if (gladiatorScreamCount == 2)
                    {
                        gladiatorScreamSpreads.Clear();
                        foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64))
                            if ((gladiatorScreamSecond & (1UL << p.Slot)) != 0
                                && Actors.TryGetValue(p.EntityId, out var a) && !a.Actor.Dead)
                                gladiatorScreamSpreads.Add(a);
                    }
                    else if (gladiatorScreamCount == 4)
                    {
                        gladiatorScreamSpreads.Clear();
                    }
                }
                return true;
            default:
                return false;
        }
    }

    private void C012GladiatorEffect(BozjaActor caster, uint action, ulong mainTarget)
    {
        if (C01AssHas("SculptorsPassion"))
        {
            if (action == 26708u && Primary != null)
            {
                gladiatorSculptorSource = Primary;
                Array.Clear(gladiatorSculptorRoles);
                foreach (var (slot, player) in Party.Where(p => p.Slot is >= 0 and < 64)
                    .Select(p => (p.Slot, Actor: Actors.GetValueOrDefault(p.EntityId)))
                    .Where(t => t.Actor is { Actor.Dead: false }))
                {
                    gladiatorSculptorRoles[slot] = player!.Actor.Id == mainTarget ? GladiatorChargeRole.Target
                        : GladiatorIsTank(player) ? GladiatorChargeRole.Share
                        : GladiatorChargeRole.ShareNotFirst;
                }
            }
            else if (action is 30316u or 30638u)
            {
                ++gladiatorSculptorCount;
                c01AssCounts["SculptorsPassion"] = gladiatorSculptorCount;
            }
        }
        if (C01AssHas("CurseOfTheFallen"))
        {
            switch (action)
            {
                case 30325u:
                case 30647u:
                    gladiatorCurseFallen.RemoveAll(a => a.Actor.Id == mainTarget);
                    gladiatorCurseDirty = true;
                    break;
                case 30326u:
                case 30648u:
                    gladiatorCurseThunderous = null;
                    gladiatorCurseDirty = true;
                    break;
                case 30327u:
                case 30649u:
                    gladiatorCurseLingering = 0;
                    gladiatorCurseDirty = true;
                    break;
            }
        }
    }

    private void UpdateC012Gladiator()
    {
        if (C01AssHas("CurseOfTheFallen") && gladiatorCurseDirty)
        {
            gladiatorCurseDirty = false;
            gladiatorActiveCurseSpreads.Clear();
            gladiatorActiveCurseStack = null;
            if (gladiatorCurseFallen.Count > 0
                && (gladiatorCurseThunderous == null || gladiatorCurseSpreadResolve < gladiatorCurseStackResolve))
            {
                foreach (var a in gladiatorCurseFallen)
                    gladiatorActiveCurseSpreads.Add((a, gladiatorCurseSpreadResolve));
            }
            else if (gladiatorCurseThunderous != null
                && (gladiatorCurseFallen.Count == 0 || gladiatorCurseStackResolve < gladiatorCurseSpreadResolve))
            {
                gladiatorActiveCurseStack = (gladiatorCurseThunderous, gladiatorCurseStackResolve, gladiatorCurseLingering);
            }
        }
    }

    private IEnumerable<(Vector3 Origin, Vector2 Dir, float Len)> GladiatorChargeAoes()
    {
        if (gladiatorSculptorSource == null)
            yield break;
        var src = gladiatorSculptorSource.Actor.Position;
        foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64))
        {
            if (gladiatorSculptorRoles[p.Slot] is not (GladiatorChargeRole.Target or GladiatorChargeRole.TargetNotFirst))
                continue;
            if (Actors.GetValueOrDefault(p.EntityId) is not { } target)
                continue;
            var dx = target.Actor.Position.X - src.X;
            var dz = target.Actor.Position.Z - src.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            var dir = len > 0f ? new Vector2(dx / len, dz / len) : default;
            yield return (src, dir, len);
        }
    }

    private static bool PointInChargeRect(Vector3 point, Vector3 origin, Vector2 dir, float len, float halfWidth)
    {
        var dx = point.X - origin.X;
        var dz = point.Z - origin.Z;
        var parr = dx * dir.X + dz * dir.Y;
        var ortho = MathF.Abs(dx * dir.Y - dz * dir.X);
        return parr >= 0f && parr <= len && ortho <= halfWidth;
    }

    private bool GladiatorAnyRoleCloser((Vector3 Origin, Vector2 Dir, float Len) aoe,
        GladiatorChargeRole role1, GladiatorChargeRole role2, float thresholdSq)
    {
        foreach (var p in Party.Where(pm => pm.Slot is >= 0 and < 64))
        {
            var r = gladiatorSculptorRoles[p.Slot];
            if ((r == role1 || r == role2)
                && Actors.TryGetValue(p.EntityId, out var a)
                && PointInChargeRect(a.Actor.Position, aoe.Origin, aoe.Dir, aoe.Len, 4f)
                && DistanceSquared(a.Actor.Position, aoe.Origin) < thresholdSq)
                return true;
        }
        return false;
    }

    private static bool RectShapeCheck(Vector3 pos, Vector3 origin, float rotation, float lenFront, float halfWidth)
        => PointInFrontRect(pos, origin, rotation, lenFront, halfWidth);

    private int GladiatorDebuffsAtPosition(Vector3 pos)
    {
        var silver = gladiatorSilverFlames.Count(a => a.Cast != null
            && RectShapeCheck(pos, a.Actor.Position, a.Cast.Rotation ?? a.Actor.Rotation, 60f, 5f));
        var gold = gladiatorGoldenFlames.Count(a => a.Cast != null
            && RectShapeCheck(pos, a.Actor.Position, a.Cast.Rotation ?? a.Actor.Rotation, 60f, 5f));
        return silver | (gold << 16);
    }

    private IEnumerable<BozjaActor> GladiatorScreamActiveTowers(bool second)
    {
        var count = gladiatorScreamTowers.Count;
        if (second)
        {
            for (var i = 0; i < 2 && i < count; ++i)
                yield return gladiatorScreamTowers[i];
        }
        else
        {
            for (var i = 2; i < count; ++i)
                yield return gladiatorScreamTowers[i];
        }
    }

    internal IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, bool Safe)> GladiatorCustomBackground(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AssGladiator || !Active)
            yield break;
        if (C01AssCanonical(rule.Component) == "SculptorsPassion" && gladiatorSculptorSource != null
            && ViewerSlot(viewer) is >= 0 and < 64 and var slot
            && gladiatorSculptorRoles[slot] != GladiatorChargeRole.Ignore)
        {
            foreach (var (origin, dir, len) in GladiatorChargeAoes())
            {
                var dangerous = gladiatorSculptorRoles[slot] == GladiatorChargeRole.Avoid;
                yield return (new RayRectangleTemplate(-4f, 4f, len), origin, MathF.Atan2(dir.X, dir.Y), !dangerous);
            }
        }
        else if (rule.Component == "GoldenSilverFlame" && GladiatorCellsActive
            && ViewerSlot(viewer) is >= 0 and < 64 and var fSlot)
        {
            var wanted = gladiatorFlameDebuffs[fSlot];
            var cellShape = new RectangleTemplate(10f, 10f);
            for (var x = Center.X - 15f; x < Center.X + 20f; x += 10f)
                for (var z = Center.Z - 15f; z < Center.Z + 20f; z += 10f)
                {
                    var c = new Vector3(x, 0f, z);
                    if (GladiatorDebuffsAtPosition(c) == wanted)
                        yield return (cellShape, c, MathF.PI * 0.5f, true);
                }
        }
    }

    internal IEnumerable<(BozjaActor Actor, float Radius, bool Safe)> GladiatorForegroundRings(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AssGladiator || !Active)
            yield break;
        if (rule.Component == "CurseOfTheFallen")
        {
            var activeSpreads = gladiatorActiveCurseSpreads.Where(s => !s.Target.Actor.Dead).ToArray();
            var activeStack = gladiatorActiveCurseStack is { Target.Actor.Dead: false } st ? st : default;
            var viewerSpread = activeSpreads.Any(s => ReferenceEquals(s.Target, viewer));
            var viewerStack = activeStack.Target != null && ReferenceEquals(activeStack.Target, viewer);
            if (!viewerSpread && !viewerStack)
            {
                if (activeSpreads.Any(s => DistanceSquared(viewer.Actor.Position, DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position)) <= 36f))
                {
                    foreach (var s in activeSpreads)
                        yield return (s.Target, 6f, false);
                }
                else if (activeStack.Target != null)
                {
                    var vSlot = ViewerSlot(viewer);
                    var forbidden = (uint)vSlot < 64 && (activeStack.Forbidden & (1UL << vSlot)) != 0;
                    yield return (activeStack.Target, 5f, !forbidden);
                }
            }
        }
        else if (rule.Component == "ScreamOfTheFallen")
        {
            var isSpread = gladiatorScreamSpreads.Any(a => !a.Actor.Dead && ReferenceEquals(a, viewer));
            if (!isSpread)
            {
                var vSlot = ViewerSlot(viewer);
                var second = (uint)vSlot < 64 && (gladiatorScreamSecond & (1UL << vSlot)) != 0;
                foreach (var t in GladiatorScreamActiveTowers(second))
                    yield return (t, 3f, true);
            }
        }
    }

    private IEnumerable<BozjaAoe> C012GladiatorVisible(BozjaActor? viewer, BozjaRule rule)
    {
        yield break;
    }

    private IEnumerable<BozjaHint> C012GladiatorHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "SculptorsPassion" when gladiatorSculptorSource != null
                && ViewerSlot(viewer) is >= 0 and < 64 and var slot:
            {
                var role = gladiatorSculptorRoles[slot];
                if (role is GladiatorChargeRole.Share or GladiatorChargeRole.ShareNotFirst)
                {
                    var badShare = false;
                    var numShares = 0;
                    foreach (var aoe in GladiatorChargeAoes())
                    {
                        if (!PointInChargeRect(viewer.Actor.Position, aoe.Origin, aoe.Dir, aoe.Len, 4f))
                            continue;
                        if (++numShares > 1)
                            break;
                        var distSq = DistanceSquared(viewer.Actor.Position, aoe.Origin);
                        badShare = role == GladiatorChargeRole.Share
                            ? GladiatorAnyRoleCloser(aoe, GladiatorChargeRole.ShareNotFirst, GladiatorChargeRole.TargetNotFirst, distSq)
                            : !GladiatorAnyRoleCloser(aoe, GladiatorChargeRole.Share, GladiatorChargeRole.Target, distSq);
                    }
                    if (numShares == 0) yield return new("Stay inside charge!");
                    else if (numShares > 1) yield return new("Stay in single charge!");
                    else if (badShare) yield return new(role == GladiatorChargeRole.Share ? "Move closer to charge source!" : "Hide behind tank!");
                }
                break;
            }
            case "CurseOfTheFallen":
            {
                var activeSpreads = gladiatorActiveCurseSpreads.Where(s => !s.Target.Actor.Dead).ToArray();
                var activeStack = gladiatorActiveCurseStack is { Target.Actor.Dead: false } st ? st : default;
                var spreadCasts = activeSpreads
                    .Select(s => new BozjaCast(-500100 - s.Target.BirthOrder, rule, s.Target, s.Target.Actor.Position, 0f, s.Activation) { Target = s.Target })
                    .ToArray();
                if (spreadCasts.Length > 0)
                    foreach (var h in UniformSpreadHints(viewer, spreadCasts, 6f))
                        yield return h;
                else if (activeStack.Target != null)
                {
                    var vSlot = ViewerSlot(viewer);
                    var forbidden = (uint)vSlot < 64 && (activeStack.Forbidden & (1UL << vSlot)) != 0;
                    var targetPos = DungeonEncounter.QuantizedDungeonPosition(activeStack.Target.Actor.Position);
                    if (ReferenceEquals(activeStack.Target, viewer))
                    {
                        var numStacked = 1;
                        var badOverlap = false;
                        foreach (var m in C01AssLivingParty())
                        {
                            if (ReferenceEquals(m, viewer)) continue;
                            if (DistanceSquared(m.Actor.Position, targetPos) <= 25f)
                            {
                                ++numStacked;
                                var mSlot = ViewerSlot(m);
                                if ((uint)mSlot < 64 && (activeStack.Forbidden & (1UL << mSlot)) != 0)
                                    badOverlap = true;
                            }
                        }
                        yield return new("Stack!", badOverlap || numStacked < 3 || numStacked > 3);
                    }
                    else if (forbidden)
                    {
                        if (DistanceSquared(viewer.Actor.Position, targetPos) <= 25f)
                            yield return new("GTFO from forbidden stacks!");
                    }
                    else
                    {
                        var inCircle = DistanceSquared(viewer.Actor.Position, targetPos) <= 25f;
                        if (inCircle)
                            yield return new("Stack!", false);
                        else
                        {
                            var numInside = 1 + C01AssLivingParty().Count(p => !ReferenceEquals(p, activeStack.Target)
                                && DistanceSquared(p.Actor.Position, targetPos) <= 25f);
                            if (numInside < 3)
                                yield return new("Stack!", true);
                        }
                    }
                }
                break;
            }
            case "GoldenSilverFlame" when ViewerSlot(viewer) is >= 0 and < 64 and var fSlot:
                if (GladiatorDebuffsAtPosition(viewer.Actor.Position) != gladiatorFlameDebuffs[fSlot])
                    yield return new("Go to correct cell!");
                break;
            case "ScreamOfTheFallen":
            {
                var casts = gladiatorScreamSpreads.Where(a => !a.Actor.Dead)
                    .Select(a => new BozjaCast(-500150 - a.BirthOrder, rule, a, a.Actor.Position, 0f, default) { Target = a })
                    .ToArray();
                foreach (var h in UniformSpreadHints(viewer, casts, 15f))
                    yield return h;
                if (!casts.Any(c => ReferenceEquals(c.Target, viewer)))
                {
                    var vSlot = ViewerSlot(viewer);
                    var second = (uint)vSlot < 64 && (gladiatorScreamSecond & (1UL << vSlot)) != 0;
                    var inside = GladiatorScreamActiveTowers(second)
                        .Any(t => DistanceSquared(viewer.Actor.Position, t.Actor.Position) <= 9f);
                    yield return new("Soak the tower!", !inside);
                }
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> C012GladiatorNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "SculptorsPassion" when gladiatorSculptorSource != null
                && ViewerSlot(viewer) is >= 0 and < 64 and var slot:
            {
                var role = gladiatorSculptorRoles[slot];
                var aoes = GladiatorChargeAoes().ToArray();
                if (aoes.Length == 0) yield break;
                if (role is GladiatorChargeRole.Target or GladiatorChargeRole.TargetNotFirst)
                {
                    var closest = C01AssLivingParty()
                        .Where(p => ViewerSlot(p) is >= 0 and < 64 and var s
                            && gladiatorSculptorRoles[s] is GladiatorChargeRole.Share or GladiatorChargeRole.ShareNotFirst)
                        .OrderBy(p => DistanceSquared(p.Actor.Position, viewer.Actor.Position))
                        .FirstOrDefault();
                    if (closest != null)
                    {
                        var src = gladiatorSculptorSource.Actor.Position;
                        var dx = closest.Actor.Position.X - src.X;
                        var dz = closest.Actor.Position.Z - src.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        var dir = len > 0f ? new Vector2(dx / len, dz / len) : default;
                        yield return new("c01ass/gladiator/sculptor/target", rule.Component, default,
                            new JeunoInvertedRectTemplate(src, MathF.Atan2(dir.X, dir.Y), len, 0f, 2f, dir), src, 0f);
                    }
                }
                else if (role is GladiatorChargeRole.Share or GladiatorChargeRole.ShareNotFirst)
                {
                    // Upstream adds SDOutsideOfUnion of SDInvertedRect (which for single rect is just SDInvertedRect)
                    var aoe = aoes[0];
                    yield return new("c01ass/gladiator/sculptor/share", rule.Component, default,
                        new JeunoInvertedRectTemplate(aoe.Origin, MathF.Atan2(aoe.Dir.X, aoe.Dir.Y), aoe.Len, 0f, 4f, aoe.Dir),
                        aoe.Origin, 0f);
                }
                break;
            }
            case "CurseOfTheFallen":
            {
                var activeSpreads = gladiatorActiveCurseSpreads.Where(s => !s.Target.Actor.Dead).ToArray();
                var activeStack = gladiatorActiveCurseStack is { Target.Actor.Dead: false } st ? st : default;
                var members = C01AssLivingParty().ToArray();
                if (members.Length < 2) yield break;
                if (activeSpreads.Length > 0)
                {
                    var spreadShape = new CircleTemplate(7f);
                    foreach (var s in activeSpreads)
                    {
                        if (!ReferenceEquals(s.Target, viewer))
                        {
                            yield return new($"c01ass/gladiator/curse/spread/{s.Target.BirthOrder}", rule.Component, s.Activation,
                                spreadShape, DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position), 0f);
                        }
                        else
                        {
                            foreach (var m in members)
                            {
                                if (activeSpreads.Any(sp => ReferenceEquals(sp.Target, m))) continue;
                                yield return new($"c01ass/gladiator/curse/spread/own/{m.BirthOrder}", rule.Component, s.Activation,
                                    spreadShape, DungeonEncounter.QuantizedDungeonPosition(m.Actor.Position), 0f);
                            }
                        }
                    }
                }
                else if (activeStack.Target != null)
                {
                    var tPos = DungeonEncounter.QuantizedDungeonPosition(activeStack.Target.Actor.Position);
                    if (ReferenceEquals(activeStack.Target, viewer))
                    {
                        var buddies = members.Where(m => !ReferenceEquals(m, viewer)
                            && ViewerSlot(m) is >= 0 and < 64 and var ms
                            && (activeStack.Forbidden & (1UL << ms)) == 0)
                            .Select(m => m.Actor.Position).ToArray();
                        if (buddies.Length > 0)
                            yield return new("c01ass/gladiator/curse/stack/own", rule.Component, activeStack.Activation,
                                null, default, 0f, buddies, JoinRadius: 2.5f);
                    }
                    else
                    {
                        var vSlot = ViewerSlot(viewer);
                        var forbidden = (uint)vSlot < 64 && (activeStack.Forbidden & (1UL << vSlot)) != 0;
                        var numInside = members.Count(m =>
                            !(ViewerSlot(m) is >= 0 and < 64 and var ms && (activeStack.Forbidden & (1UL << ms)) != 0)
                            && DistanceSquared(m.Actor.Position, tPos) <= 25f);
                        var isInside = DistanceSquared(viewer.Actor.Position, tPos) <= 25f;
                        if (!forbidden && (!isInside && numInside < 3 || isInside && numInside <= 3))
                            yield return new("c01ass/gladiator/curse/stack/join", rule.Component, activeStack.Activation,
                                null, default, 0f, [tPos], JoinRadius: 5f);
                        else
                            yield return new("c01ass/gladiator/curse/stack/avoid", rule.Component, activeStack.Activation,
                                new CircleTemplate(5f), tPos, 0f);
                    }
                }
                break;
            }
            case "ScreamOfTheFallen":
            {
                var casts = gladiatorScreamSpreads.Where(a => !a.Actor.Dead)
                    .Select(a => new BozjaCast(-500150 - a.BirthOrder, rule, a, a.Actor.Position, 0f, default) { Target = a })
                    .ToArray();
                foreach (var z in UniformSpreadNavigation(viewer, "c01ass/gladiator/scream", rule, casts, 15f))
                    yield return z;
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> C012GladiatorDamage(BozjaRule rule)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "SculptorsPassion" when gladiatorSculptorSource != null:
                foreach (var aoe in GladiatorChargeAoes())
                {
                    var mask = PartyMask(a => PointInChargeRect(a.Actor.Position, aoe.Origin, aoe.Dir, aoe.Len, 4f));
                    yield return new(mask, default, "Raidwide");
                }
                break;
            case "CurseOfTheFallen":
                if (gladiatorActiveCurseSpreads.Any(s => !s.Target.Actor.Dead))
                {
                    var active = gladiatorActiveCurseSpreads.Where(s => !s.Target.Actor.Dead).ToArray();
                    var mask = PartyMask(a => active.Any(s => ReferenceEquals(s.Target, a)));
                    if (mask != 0) yield return new(mask, active[0].Activation, "Raidwide");
                }
                else if (gladiatorActiveCurseStack is { Target.Actor.Dead: false } st && st.Forbidden != 0)
                {
                    var mask = PartyMask(a => ViewerSlot(a) is >= 0 and < 64 and var s && (st.Forbidden & (1UL << s)) == 0);
                    yield return new(mask, st.Activation, "Shared");
                }
                break;
            case "ScreamOfTheFallen":
                if (gladiatorScreamSpreads.Any(a => !a.Actor.Dead))
                {
                    var mask = PartyMask(a => gladiatorScreamSpreads.Contains(a));
                    if (mask != 0) yield return new(mask, default, "Raidwide");
                }
                break;
        }
    }
}
