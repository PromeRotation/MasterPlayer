using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate Ba4TransCircle = new CircleTemplate(27f);
    private static readonly GeometryTemplate Ba4TransDonut = new DonutTemplate(17.5f, 38.5f);
    private static readonly GeometryTemplate Ba4TransRect = RayRectangleTemplate.Symmetric(11f, 40.5f);
    private static readonly float[] Ba4PyramidAnglesRad = [-120.003f * MathConstants.DegToRad, -0.003f * MathConstants.DegToRad, 119.997f * MathConstants.DegToRad];
    private static readonly GeometryTemplate Ba4CubeRect = RayRectangleTemplate.Symmetric(4f, 40.5f);
    private static readonly GeometryTemplate Ba4PyramidCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate Ba4TornadoCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate Ba4OzmaCapsule = new BozjaCapsuleTemplate(6f, 3f);
    private static readonly GeometryTemplate Ba4SphereOutline = new CircleTemplate(1f);

    // TransitionAttacks
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> ba4TransAoes = [];
    internal int ba4TransCasts;

    // AutoAttacksCube / AutoAttacksPyramid / AutoAttacksStar
    private readonly List<BozjaActor> ba4CubeTargets = [];
    private readonly List<EwExBait> ba4CubeBaits = [];
    private int ba4CubeCasts;
    private bool ba4PyramidActive;
    private readonly List<BozjaActor> ba4PyramidPlayers = [];
    private readonly List<EwExBait> ba4PyramidBaits = [];
    private bool ba4StarActive;
    private readonly List<BozjaActor> ba4StarPlayers = [];
    private readonly List<EwExStackEntry> ba4StarStacks = [];

    // BlackHole
    internal readonly List<FtbOpenWorldTower> ba4BlackHoles = [];

    // Tornado / ShootingStar / Holy / MeteorStack / MeteorBait / AccelerationBomb
    private readonly List<EwExBait> ba4TornadoBaits = [];
    private readonly List<(BozjaActor Source, Vector3 Origin, DateTime Activation)> ba4ShootingStars = [];
    private readonly List<(BozjaActor Source, Vector3 Origin, DateTime Activation)> ba4Holies = [];
    private readonly List<EwExStackEntry> ba4MeteorStacks = [];
    private readonly List<EwExSpreadEntry> ba4MeteorSpreads = [];
    internal DateTime[] ba4AccelBomb { get; } = new DateTime[64];

    private void ClearBa4()
    {
        ba4TransAoes.Clear();
        ba4TransCasts = 0;
        ba4CubeTargets.Clear();
        ba4CubeBaits.Clear();
        ba4CubeCasts = 0;
        ba4PyramidActive = false;
        ba4PyramidPlayers.Clear();
        ba4PyramidBaits.Clear();
        ba4StarActive = false;
        ba4StarPlayers.Clear();
        ba4StarStacks.Clear();
        ba4BlackHoles.Clear();
        ba4TornadoBaits.Clear();
        ba4ShootingStars.Clear();
        ba4Holies.Clear();
        ba4MeteorStacks.Clear();
        ba4MeteorSpreads.Clear();
        Array.Clear(ba4AccelBomb);
    }

    private void ClearBa4Rule(string name)
    {
        switch (name)
        {
            case "TransitionAttacks":
                ba4TransAoes.Clear();
                ba4TransCasts = 0;
                break;
            case "AutoAttacksCube":
                ba4CubeTargets.Clear();
                ba4CubeBaits.Clear();
                ba4CubeCasts = 0;
                break;
            case "AutoAttacksPyramid":
                ba4PyramidActive = false;
                ba4PyramidPlayers.Clear();
                ba4PyramidBaits.Clear();
                break;
            case "AutoAttacksStar":
                ba4StarActive = false;
                ba4StarPlayers.Clear();
                ba4StarStacks.Clear();
                break;
            case "BlackHole":
                ba4BlackHoles.Clear();
                break;
            case "Tornado":
                ba4TornadoBaits.Clear();
                break;
            case "ShootingStar":
                ba4ShootingStars.Clear();
                break;
            case "Holy":
                ba4Holies.Clear();
                break;
            case "MeteorStack":
                ba4MeteorStacks.Clear();
                break;
            case "MeteorBait":
                ba4MeteorSpreads.Clear();
                break;
            case "AccelerationBomb":
                Array.Clear(ba4AccelBomb);
                break;
        }
    }

    private void ReplayBa4Rule(BozjaRule rule)
    {
        if (rule.Component == "Tornado")
            foreach (var actor in Actors.Values)
                if (!actor.Destroyed && actor.Cast is { ActionId: 14255u } cast)
                    StartBa4(actor, rule, cast);
        if (rule.Component == "ShootingStar")
            foreach (var actor in Actors.Values)
                if (!actor.Destroyed && actor.Cast is { ActionId: 14264u } cast)
                    StartBa4(actor, rule, cast);
        if (rule.Component == "Holy")
            foreach (var actor in Actors.Values)
                if (!actor.Destroyed && actor.Cast is { ActionId: 14249u } cast)
                    StartBa4(actor, rule, cast);
    }

    private void Ba4PlatformClosest(List<BozjaActor> cache, Action<BozjaActor> onClosest)
    {
        if (Primary == null) return;
        var primaryPos = Primary.Actor.Position;
        var countP = cache.Count;
        if (countP == 0)
        {
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0u)
                    cache.Add(a);
        }
        List<BozjaActor>[] platformActors = [[], [], []];
        for (var i = 0; i < countP; ++i)
        {
            var a = cache[i];
            if (a.Destroyed || a.Actor.Dead) continue;
            for (var j = 0; j < 3; ++j)
            {
                var d = ForkedBloodCatalog.Ba4Directions[j];
                if (SbExRectCheck(a.Actor.Position, primaryPos, d.X, d.Y, 100f, 0f, 5f))
                {
                    platformActors[j].Add(a);
                    break;
                }
            }
        }
        for (var i = 0; i < 3; ++i)
        {
            BozjaActor? closest = null;
            var minDistSq = float.MaxValue;
            var rect = platformActors[i];
            for (var j = 0; j < rect.Count; ++j)
            {
                var d = DistanceSquared(rect[j].Actor.Position, primaryPos);
                if (d < minDistSq) { minDistSq = d; closest = rect[j]; }
            }
            if (closest != null)
                onClosest(closest);
        }
    }

    private void UpdateBa4()
    {
        if (ba4PyramidActive && FbHas("AutoAttacksPyramid") && Primary != null)
        {
            ba4PyramidBaits.Clear();
            Ba4PlatformClosest(ba4PyramidPlayers, p => ba4PyramidBaits.Add(new(Primary, p, Ba4PyramidCircle, default)));
        }
        if (ba4StarActive && FbHas("AutoAttacksStar") && Primary != null)
        {
            ba4StarStacks.Clear();
            Ba4PlatformClosest(ba4StarPlayers, p => ba4StarStacks.Add(new(p, 6f, default, 8, 24, 0)));
        }
    }

    private void Ba4Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (onlyRule != null && onlyRule.Component != "AccelerationBomb")
            return;
        if (FbHas("AccelerationBomb") && status.Id == 1072u)
        {
            var slot = ViewerSlot(actor);
            if (slot is >= 0 and < 64)
                ba4AccelBomb[slot] = gain ? status.ExpiresAt : default;
        }
    }

    private void Ba4Icon(BozjaActor actor, uint icon)
    {
        if (FbHas("MeteorStack") && icon == 62u)
            ba4MeteorStacks.Add(new(actor, 10f, Now.AddSeconds(5.1f), 4, 24, 0));
        if (FbHas("MeteorBait") && icon == 57u)
            ba4MeteorSpreads.Add(new(actor, 18f, Now.AddSeconds(8.9f)));
    }

    private bool StartBa4(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Tornado" when spell.ActionId == 14255u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } target)
                    ba4TornadoBaits.Add(new(actor, target, Ba4TornadoCircle, FbCastFinish(actor)));
                return true;
            case "ShootingStar" when spell.ActionId == 14264u:
                ba4ShootingStars.Add((actor, spell.Location, FbCastFinish(actor)));
                return true;
            case "Holy" when spell.ActionId == 14249u:
                ba4Holies.Add((actor, spell.Location, FbCastFinish(actor)));
                return true;
            case "MeteorBait" when spell.ActionId == 14256u:
                ba4MeteorSpreads.Clear();
                return true;
        }
        return true;
    }

    private bool FinishBa4(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Tornado" when spell.ActionId == 14255u:
                ba4TornadoBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
                return true;
            case "ShootingStar" when spell.ActionId == 14264u:
                ba4ShootingStars.RemoveAll(k => ReferenceEquals(k.Source, actor));
                return true;
            case "Holy" when spell.ActionId == 14249u:
                ba4Holies.RemoveAll(k => ReferenceEquals(k.Source, actor));
                return true;
        }
        return true;
    }

    private void Ba4Effect(BozjaActor caster, uint action, ulong mainTarget)
    {
        void AddTrans(GeometryTemplate shape, float rotRad = 0f, Vector3 origin = default)
            => ba4TransAoes.Add((shape, origin == default ? caster.Actor.Position : SbExQuantized(origin), rotRad, Now.AddSeconds(7.8d)));

        if (FbHas("TransitionAttacks"))
        {
            switch (action)
            {
                case 14258u:
                    if (ReferenceEquals(caster, Primary)) ++ba4TransCasts;
                    if (ba4TransCasts < 7) AddTrans(Ba4TransCircle);
                    break;
                case 14238u:
                    AddTrans(Ba4TransDonut);
                    if (ReferenceEquals(caster, Primary)) ++ba4TransCasts;
                    break;
                case 14244u:
                    if (ReferenceEquals(caster, Primary))
                    {
                        for (var i = 0; i < 3; ++i)
                            AddTrans(Ba4TransRect, Ba4PyramidAnglesRad[i], new(-17f, 0f, 29.012f));
                        ++ba4TransCasts;
                    }
                    else
                    {
                        switch ((int)caster.Actor.Position.X)
                        {
                            case -58: AddTrans(Ba4TransRect, 59.995f * MathConstants.DegToRad); break;
                            case -17: AddTrans(Ba4TransRect, 180f * MathConstants.DegToRad); break;
                            case 24: AddTrans(Ba4TransRect, -60f * MathConstants.DegToRad); break;
                        }
                    }
                    break;
                case 14247u or 14241u or 14261u:
                    if (ba4TransAoes.Count != 0)
                        ba4TransAoes.RemoveAt(0);
                    break;
            }
        }

        if (FbHas("AutoAttacksCube") && Primary != null)
        {
            void AddCubeBaits(DateTime act)
            {
                for (var i = 0; i < ba4CubeTargets.Count; ++i)
                    ba4CubeBaits.Add(new(Primary, ba4CubeTargets[i], Ba4CubeRect, act));
            }
            switch (action)
            {
                case 14251u:
                    if (ba4CubeTargets.Count == 3) ba4CubeTargets.Clear();
                    if (Actors.GetValueOrDefault(mainTarget) is { } target)
                        ba4CubeTargets.Add(target);
                    break;
                case 14240u when ReferenceEquals(caster, Primary):
                    AddCubeBaits(Now.AddSeconds(4.3d));
                    break;
                case 14252u:
                    ++ba4CubeCasts;
                    if (ba4CubeCasts % 3 == 0)
                    {
                        ba4CubeBaits.Clear();
                        if (ba4CubeCasts <= 42)
                            AddCubeBaits(Now.AddSeconds(2.6d));
                    }
                    break;
                case 14259u or 14245u or 14239u:
                    ba4CubeCasts = 0;
                    break;
            }
        }

        if (FbHas("AutoAttacksPyramid"))
        {
            if (action == 14246u && ReferenceEquals(caster, Primary))
                ba4PyramidActive = true;
            else if (action is 14259u or 14245u or 14239u)
            {
                ba4PyramidActive = false;
                ba4PyramidBaits.Clear();
            }
        }

        if (FbHas("AutoAttacksStar"))
        {
            if (action == 14260u && ReferenceEquals(caster, Primary))
                ba4StarActive = true;
            else if (action is 14259u or 14245u or 14239u)
            {
                ba4StarActive = false;
                ba4StarStacks.Clear();
            }
        }

        if (FbHas("BlackHole"))
        {
            if (action is 14259u or 14245u or 14239u)
            {
                var soakers = FtbAllOpenWorldSoakerIds();
                var act = Now.AddSeconds(9.1d);
                foreach (var b in Actors.Values)
                {
                    if (b.Destroyed || b.Actor.Oid != 0x1EA1A1u) continue;
                    var pos = b.Actor.Position;
                    if (Arena.Contains(pos, 0f) && (int)pos.Z != 44)
                        ba4BlackHoles.Add(new(pos, 2f, 1, 99, soakers, act));
                }
            }
            else if (action == 14237u)
                ba4BlackHoles.Clear();
        }

        if (FbHas("MeteorStack") && action == 14248u)
            ba4MeteorStacks.Clear();
    }

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> Ba4TransitionActiveAoes()
    {
        if (ba4TransAoes.Count == 0) yield break;
        var deadline = ba4TransAoes[0].Activation.AddSeconds(1d);
        for (var i = 0; i < ba4TransAoes.Count; ++i)
        {
            var a = ba4TransAoes[i];
            if (a.Activation >= deadline) break;
            yield return a;
        }
    }

    private IEnumerable<BozjaActor> Ba4LivingOrbs()
    {
        foreach (var o in Actors.Values)
            if (!o.Destroyed && o.Actor.Oid == 0x25EAu && !o.Actor.Dead)
                yield return o;
    }

    internal (string Mode, DateTime Activation)? ForkedBloodSpecialMode(BozjaActor viewer)
    {
        if (!IsBa4ProtoOzma || !Active) return null;
        var slot = ViewerSlot(viewer);
        return slot is >= 0 and < 64 && ba4AccelBomb[slot] != default ? ("Pyretic", ba4AccelBomb[slot]) : null;
    }

    private IEnumerable<BozjaAoe> Ba4Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "TransitionAttacks":
                foreach (var a in Ba4TransitionActiveAoes())
                    yield return new(SbExMakeCast(rule, Primary!, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                break;
            case "AutoAttacksCube":
                foreach (var a in EwExBaitVisible(viewer, rule, ba4CubeBaits, false, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "AutoAttacksPyramid":
                foreach (var a in EwExBaitVisible(viewer, rule, ba4PyramidBaits, true, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "Tornado":
                foreach (var a in EwExBaitVisible(viewer, rule, ba4TornadoBaits, true, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "Ozmaspheres" when !EwExTank(viewer):
                foreach (var o in Ba4LivingOrbs())
                    yield return new(SbExMakeCast(rule, o, Ba4OzmaCapsule, o.Actor.Position, o.Actor.Rotation, default), false);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ba4ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AutoAttacksCube":
                foreach (var o in EwExBaitOutlines(viewer, rule, ba4CubeBaits, false, false))
                    yield return o;
                break;
            case "AutoAttacksPyramid":
                foreach (var o in EwExBaitOutlines(viewer, rule, ba4PyramidBaits, true, false))
                    yield return o;
                break;
            case "AutoAttacksStar":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ba4StarStacks, []))
                    yield return o;
                break;
            case "BlackHole":
                foreach (var o in FtbOpenWorldTowerOutlines(viewer, rule, ba4BlackHoles))
                    yield return o;
                break;
            case "Tornado":
                foreach (var o in EwExBaitOutlines(viewer, rule, ba4TornadoBaits, true, false))
                    yield return o;
                break;
            case "MeteorStack":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ba4MeteorStacks, []))
                    yield return o;
                break;
            case "MeteorBait":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ba4MeteorSpreads))
                    yield return o;
                break;
            case "Ozmaspheres":
                var isTank = EwExTank(viewer);
                foreach (var o in Ba4LivingOrbs())
                    yield return (SbExMakeCast(rule, o, Ba4SphereOutline, o.Actor.Position, 0f, default), isTank);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Ba4DrawEnemies()
    {
        if (Primary != null && !Primary.Destroyed)
            yield return (Primary, false, false);
        foreach (var a in Actors.Values)
            if (!a.Destroyed && a.Actor.Oid == 0x25EBu && !a.Actor.Dead)
                yield return (a, false, false);
    }

    private static int Ba4TargetPriority(ReplayActorState actor)
        => actor.Oid == 0x25EBu ? 1 : 0;

    private IEnumerable<(Vector3 From, Vector3 To)> Ba4Movements(BozjaActor viewer, BozjaRule rule)
    {
        var pos = viewer.Actor.Position with { Y = 0f };
        switch (rule.Component)
        {
            case "ShootingStar" when ba4ShootingStars.Count != 0:
                if (EwExIsKnockbackImmune(viewer, ba4ShootingStars[0].Activation))
                    yield break;
                foreach (var s in ba4ShootingStars)
                {
                    if (!SbExInCircle(pos, s.Origin, 26f)) continue;
                    var dx = pos.X - s.Origin.X;
                    var dz = pos.Z - s.Origin.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    if (len < 1e-4f) continue;
                    var dir = new Vector3(dx / len, 0f, dz / len);
                    yield return (pos, pos + 8f * dir);
                }
                break;
            case "Holy" when ba4Holies.Count != 0:
                if (EwExIsKnockbackImmune(viewer, ba4Holies[0].Activation))
                    yield break;
                foreach (var h in ba4Holies)
                {
                    var dx = pos.X - h.Origin.X;
                    var dz = pos.Z - h.Origin.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    if (len < 1e-4f) continue;
                    var dir = new Vector3(dx / len, 0f, dz / len);
                    yield return (pos, pos + 3f * dir);
                }
                break;
        }
    }

    private IEnumerable<BozjaHint> Ba4Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AutoAttacksCube":
                foreach (var h in EwExBaitHints(viewer, ba4CubeBaits, false, 0)) yield return h;
                break;
            case "AutoAttacksPyramid":
                foreach (var h in EwExBaitHints(viewer, ba4PyramidBaits, true, 0)) yield return h;
                break;
            case "AutoAttacksStar":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ba4StarStacks, [])) yield return h;
                break;
            case "BlackHole" when ba4BlackHoles.Count != 0:
                var uncovered = false;
                var isInside = false;
                for (var i = 0; i < ba4BlackHoles.Count; ++i)
                {
                    var t = ba4BlackHoles[i];
                    if (FtbTowerNumInside(t) == 0) uncovered = true;
                    else if (SbExInCircle(viewer.Actor.Position, t.Position, t.Radius)) isInside = true;
                }
                if (uncovered) yield return new("There are uncovered black hole buffers!", true);
                yield return new("Stand inside a black hole buffer!", !isInside);
                break;
            case "Tornado":
                foreach (var h in EwExBaitHints(viewer, ba4TornadoBaits, true, 0)) yield return h;
                break;
            case "ShootingStar":
                if (Ba4Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!", true);
                break;
            case "MeteorStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ba4MeteorStacks, [])) yield return h;
                break;
            case "MeteorBait":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ba4MeteorSpreads)) yield return h;
                break;
            case "Ozmaspheres":
                if (Ba4LivingOrbs().Any())
                    yield return EwExTank(viewer)
                        ? new("Soak the orbs (with mitigations)!", true)
                        : new("Avoid the orbs!", true);
                break;
            case "AccelerationBomb":
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and < 64 && ba4AccelBomb[slot] != default)
                {
                    if (ba4AccelBomb[slot] <= Now.AddSeconds(3d))
                    {
                        var previous = cll3PreviousPositions.GetValueOrDefault(viewer, viewer.Actor.Position);
                        var invalidPrev = float.IsNaN(previous.X) || float.IsNaN(previous.Z);
                        yield return new("Stop everything!", invalidPrev || viewer.Actor.Cast != null || viewer.Actor.TargetId != 0);
                    }
                    if (viewer.Actor.Dead) ba4AccelBomb[slot] = default;
                }
                break;
        }
    }

    private IEnumerable<BozjaZone> Ba4Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "TransitionAttacks":
                var tidx = 0;
                foreach (var a in Ba4TransitionActiveAoes())
                    yield return new($"ba4/trans/{tidx++}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                break;
            case "AutoAttacksCube":
                foreach (var z in EwExBaitNavigation(viewer, rule, ba4CubeBaits, false)) yield return z;
                break;
            case "AutoAttacksPyramid":
                foreach (var z in EwExBaitNavigation(viewer, rule, ba4PyramidBaits, true)) yield return z;
                break;
            case "AutoAttacksStar":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ba4StarStacks, [])) yield return z;
                break;
            case "BlackHole":
                foreach (var z in FtbOpenWorldTowerNavigation(viewer, rule, ba4BlackHoles, "ba4/blackhole", prioritizeInsufficient: true))
                    yield return z;
                break;
            case "Tornado":
                foreach (var z in EwExBaitNavigation(viewer, rule, ba4TornadoBaits, true)) yield return z;
                break;
            case "ShootingStar" when ba4ShootingStars.Count != 0:
                var ssAct = ba4ShootingStars[0].Activation;
                if (EwExIsKnockbackImmune(viewer, ssAct)) yield break;
                GeometryTemplate? transShape = null;
                foreach (var a in Ba4TransitionActiveAoes()) { transShape = a.Shape; break; }
                var forbidden = new List<ISbExDistanceTemplate>(ba4ShootingStars.Count * 2);
                for (var i = 0; i < ba4ShootingStars.Count; ++i)
                {
                    var pos = ba4ShootingStars[i].Origin;
                    void AddCone(float deg) => forbidden.Add(new DtExInvertedConeSdfTemplate(pos, 3.5f, deg * MathConstants.DegToRad, 30f * MathConstants.DegToRad));
                    switch ((int)pos.X)
                    {
                        case -38:
                            if (transShape != Ba4TransDonut) AddCone(60f);
                            if (transShape != Ba4TransCircle) AddCone(-120f);
                            break;
                        case -17:
                            if (transShape != Ba4TransDonut) AddCone(180f);
                            if (transShape != Ba4TransCircle) AddCone(0f);
                            break;
                        case 4:
                            if (transShape != Ba4TransDonut) AddCone(-60f);
                            if (transShape != Ba4TransCircle) AddCone(120f);
                            break;
                    }
                }
                if (forbidden.Count != 0)
                    yield return new("ba4/shootingstar", rule.Component, ssAct, new FtbIntersectionSdfTemplate([.. forbidden]), ba4ShootingStars[0].Origin, 0f);
                break;
            case "MeteorStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ba4MeteorStacks, [])) yield return z;
                break;
            case "MeteorBait":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ba4MeteorSpreads)) yield return z;
                break;
            case "Ozmaspheres":
                var orbs = Ba4LivingOrbs().ToArray();
                if (orbs.Length == 0) yield break;
                if (EwExTank(viewer))
                {
                    var soak = new ISbExDistanceTemplate[orbs.Length];
                    for (var i = 0; i < orbs.Length; ++i)
                    {
                        var o = orbs[i];
                        var (sin, cos) = MathF.SinCos(o.Actor.Rotation);
                        var center = o.Actor.Position + new Vector3(0.5f * sin, 0f, 0.5f * cos);
                        soak[i] = new SbExInvertedRectSdfTemplate(center, 0f, 1f, 0.5f, 0.5f, 0.5f);
                    }
                    yield return new("ba4/ozmaspheres/tank", rule.Component, DateTime.MaxValue, new FtbIntersectionSdfTemplate(soak), Center, 0f);
                }
                else
                {
                    for (var i = 0; i < orbs.Length; ++i)
                    {
                        var o = orbs[i];
                        yield return new($"ba4/ozmaspheres/{i}", rule.Component, default, Ba4OzmaCapsule, o.Actor.Position, o.Actor.Rotation);
                    }
                }
                break;
            case "Holy" when ba4Holies.Count != 0 && Primary != null:
                var hAct = ba4Holies[0].Activation;
                if (!EwExIsKnockbackImmune(viewer, hAct))
                    yield return new("ba4/holy", rule.Component, hAct, new SbExInvertedCircleSdfTemplate(Primary.Actor.Position, 21.5f), Primary.Actor.Position, 0f);
                break;
        }
    }

    private IEnumerable<BozjaDamage> Ba4Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AutoAttacksCube":
                foreach (var d in EwExBaitDamage(ba4CubeBaits, false, null)) yield return d;
                break;
            case "AutoAttacksPyramid":
                foreach (var d in EwExBaitDamage(ba4PyramidBaits, false, null)) yield return d;
                break;
            case "AutoAttacksStar":
                foreach (var d in EwExUniformStackSpreadDamage(ba4StarStacks, [])) yield return d;
                break;
            case "BlackHole":
                foreach (var d in FtbOpenWorldTowerDamage(ba4BlackHoles)) yield return d;
                break;
            case "Tornado":
                foreach (var d in EwExBaitDamage(ba4TornadoBaits, false, "Raidwide")) yield return d;
                break;
            case "MeteorStack":
                foreach (var d in EwExUniformStackSpreadDamage(ba4MeteorStacks, [])) yield return d;
                break;
            case "MeteorBait":
                foreach (var d in EwExUniformStackSpreadDamage([], ba4MeteorSpreads)) yield return d;
                break;
        }
    }
}
