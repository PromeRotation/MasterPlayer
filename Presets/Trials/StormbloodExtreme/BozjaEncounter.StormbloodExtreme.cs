using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsEx6Byakko => Definition == StormbloodExtremeCatalog.Ex6Byakko;
    internal bool IsEx7Suzaku => Definition == StormbloodExtremeCatalog.Ex7Suzaku;
    internal bool IsEx8Seiryu => Definition == StormbloodExtremeCatalog.Ex8Seiryu;
    internal bool IsStormbloodExtreme => IsEx6Byakko || IsEx7Suzaku || IsEx8Seiryu;
    internal bool HasStormbloodExtremeDrawing => IsStormbloodExtreme && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? StormbloodExtremeTimeline { get; private set; }
    private readonly List<BozjaRule> sbExActiveRules = [];
    private readonly Dictionary<string, int> sbExCounts = [];
    internal int StormbloodExtremePhase { get; private set; }
    internal void SetSbExPhase(int phase) => StormbloodExtremePhase = phase;

    private void TransitionSbExPhase(int nextPhase)
    {
        StormbloodExtremeTimeline?.Stop();
        sbExActiveRules.Clear();
        sbExCounts.Clear();
        Casts.Clear();
        ResetAllStacks();
        ClearEx6();
        ClearEx7();
        ClearEx8();
        StormbloodExtremePhase = nextPhase;
        StormbloodExtremeTimeline = new(this);
        StormbloodExtremeTimeline.Begin();
    }

    internal float SbExSampleRadius => sbExSampleRadius;
    private float sbExSampleRadius;
    private ClipperPolygon? sbExActivePoly;

    internal BozjaRule? SbExRule(string name) => Definition.Rules.FirstOrDefault(r => r.Component == name);
    private bool SbExIsActive(string name) => sbExActiveRules.Any(r => r.Component == name);
    internal bool SbExHas(string name) => SbExIsActive(name);
    internal int SbExCount(string name) => sbExCounts.GetValueOrDefault(name, 0);
    private void IncSbExCount(string name) => sbExCounts[name] = sbExCounts.GetValueOrDefault(name, 0) + 1;

    private void BeginStormbloodExtreme()
    {
        ClearSbExStateOnly();
        StormbloodExtremeTimeline = new(this);
        StormbloodExtremeTimeline.Begin();
    }

    internal void ActivateSbExRule(string name)
    {
        DeactivateSbExRule(name);
        var rule = SbExRule(name);
        if (rule == null)
            return;
        ClearSbExComponent(name);
        sbExActiveRules.Add(rule);
        ReplaySbExRule(rule);
    }

    internal void DeactivateSbExRule(string name)
    {
        var rule = sbExActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null)
            return;
        sbExActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetStacks(rule);
        sbExCounts.Remove(name);
        ClearSbExComponent(name);
    }

    private void ClearSbExComponent(string name)
    {
        if (IsEx6Byakko) ClearEx6Rule(name);
        else if (IsEx7Suzaku) ClearEx7Rule(name);
        else if (IsEx8Seiryu) ClearEx8Rule(name);
    }

    private void ReplaySbExRule(BozjaRule rule)
    {
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                Start(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveStormbloodExtremeStatus(actor, status, true, rule);
            if (actor.ObservedTether.Target != 0)
                ObserveStormbloodExtremeTether(actor, actor.ObservedTether, false, rule);
        }
        if (IsEx7Suzaku) ReplayEx7Rule(rule);
        else if (IsEx8Seiryu) ReplayEx8Rule(rule);
    }

    private void ClearStormbloodExtreme()
    {
        StormbloodExtremeTimeline?.Stop();
        StormbloodExtremeTimeline = null;
        ClearSbExStateOnly();
    }

    private void ClearSbExStateOnly()
    {
        sbExActiveRules.Clear();
        sbExCounts.Clear();
        StormbloodExtremePhase = 0;
        sbExSampleRadius = 0f;
        sbExActivePoly = IsEx6Byakko ? StormbloodExtremeCatalog.ByakkoNormalPoly
            : IsEx7Suzaku ? StormbloodExtremeCatalog.SuzakuPhase1Poly
            : IsEx8Seiryu ? StormbloodExtremeCatalog.SeiryuPhase1Poly
            : null;
        Arena = Definition.Arena;
        Center = Definition.Center;
        Casts.Clear();
        ResetAllStacks();
        ClearEx6();
        ClearEx7();
        ClearEx8();
    }

    private void UpdateStormbloodExtreme()
    {
        if (!IsStormbloodExtreme)
            return;
        if (Primary == null || Primary.Destroyed || Primary.Actor.Dead)
        {
            Active = false;
            Completed = true;
            ClearStormbloodExtreme();
            return;
        }
        if (IsEx6Byakko) UpdateEx6();
        else if (IsEx7Suzaku) UpdateEx7();
        else if (IsEx8Seiryu) UpdateEx8();
        if (Active)
            StormbloodExtremeTimeline?.Update();
    }

    internal void UpdateSbExArenaForViewer(BozjaActor? viewer)
    {
        if (IsEx8Seiryu) UpdateEx8ArenaForViewer(viewer);
    }

    private void StormbloodExtremeActorCreated(BozjaActor actor)
    {
        if (!Active || !IsStormbloodExtreme)
            return;
        if (IsEx6Byakko) Ex6ActorCreated(actor);
        else if (IsEx7Suzaku) Ex7ActorCreated(actor);
        else if (IsEx8Seiryu) Ex8ActorCreated(actor);
    }

    private void StormbloodExtremeActorDeath(BozjaActor actor) { }

    private void ObserveStormbloodExtremeStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!Active || !IsStormbloodExtreme)
            return;
        if (IsEx6Byakko) Ex6Status(actor, status, gain, onlyRule);
        else if (IsEx7Suzaku) Ex7Status(actor, status, gain, onlyRule);
        else if (IsEx8Seiryu) Ex8Status(actor, status, gain, onlyRule);
    }

    private void ObserveStormbloodExtremeTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (!Active || !IsStormbloodExtreme)
            return;
        if (IsEx7Suzaku)
        {
            if (!lost) Ex7Tether(source, tether, onlyRule);
        }
        else if (IsEx8Seiryu)
            Ex8Tether(source, tether, lost, onlyRule);
    }

    private void StormbloodExtremeIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!Active || !IsStormbloodExtreme)
            return;
        if (IsEx6Byakko) Ex6Icon(actor, icon, target);
        else if (IsEx7Suzaku) Ex7Icon(actor, icon, target);
        else if (IsEx8Seiryu) Ex8Icon(actor, icon, target);
    }

    private void StormbloodExtremeAnimation(ulong source, uint state)
    {
        if (!Active || !IsStormbloodExtreme)
            return;
        if (IsEx6Byakko) Ex6Animation(source, state);
        else if (IsEx7Suzaku) Ex7Animation(source, state);
    }

    private void StormbloodExtremeDirector(uint command, uint param1)
    {
        if (!Active || !IsStormbloodExtreme)
            return;
        if (IsEx7Suzaku) Ex7Director(command, param1);
    }

    private void StormbloodExtremePlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (!Active || !IsStormbloodExtreme)
            return;
        if (IsEx7Suzaku) Ex7PlayActionTimeline(actor, id);
    }

    private void StormbloodExtremeModelState(BozjaActor actor, byte model)
    {
        if (!Active || !IsStormbloodExtreme)
            return;
        if (IsEx8Seiryu) Ex8ModelState(actor, model);
    }

    private bool StormbloodExtremeStartCast(BozjaActor actor, BozjaRule rule)
    {
        if (!IsStormbloodExtreme)
            return false;
        if (IsEx6Byakko) return StartEx6Rule(actor, rule);
        if (IsEx7Suzaku) return StartEx7Rule(actor, rule);
        return StartEx8Rule(actor, rule);
    }

    private bool StormbloodExtremeFinishCast(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsStormbloodExtreme)
            return false;
        if (!rule.Actions.Contains(spell.ActionId))
            return false;
        if (IsEx6Byakko) return FinishEx6Rule(actor, rule, spell);
        if (IsEx7Suzaku) return FinishEx7Rule(actor, rule, spell);
        return FinishEx8Rule(actor, rule, spell);
    }

    private void StormbloodExtremeEffect(BozjaActor caster, uint action, ulong target, Vector3? position, ulong[]? targets)
    {
        if (!Active || !IsStormbloodExtreme)
            return;
        if (IsEx6Byakko) Ex6Effect(caster, action, position, targets);
        else if (IsEx7Suzaku) Ex7Effect(caster, action);
        else if (IsEx8Seiryu) Ex8Effect(caster, action, target, position, targets);
    }

    private IEnumerable<BozjaAoe> StormbloodExtremeVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx6Byakko) return Ex6Visible(viewer, rule);
        if (IsEx7Suzaku) return Ex7Visible(viewer, rule);
        return Ex8Visible(viewer, rule);
    }

    private IEnumerable<BozjaHint> StormbloodExtremeHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx6Byakko) return Ex6Hints(viewer, rule);
        if (IsEx7Suzaku) return Ex7Hints(viewer, rule);
        return Ex8Hints(viewer, rule);
    }

    private IEnumerable<string> StormbloodExtremeGlobalHints(BozjaRule rule)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx6Byakko) return Ex6GlobalHints(rule);
        if (IsEx7Suzaku) return Ex7GlobalHints(rule);
        return Ex8GlobalHints(rule);
    }

    private IEnumerable<BozjaZone> StormbloodExtremeNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx6Byakko) return Ex6Navigation(viewer, rule);
        if (IsEx7Suzaku) return Ex7Navigation(viewer, rule);
        return Ex8Navigation(viewer, rule);
    }

    private IEnumerable<BozjaDamage> StormbloodExtremeDamage(BozjaRule rule)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx6Byakko) return Ex6Damage(rule);
        if (IsEx7Suzaku) return Ex7Damage(rule);
        return Ex8Damage(rule);
    }

    internal IEnumerable<(float Center, float HalfWidth, DateTime Activation)> StormbloodExtremeDirections(BozjaActor viewer)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx7Suzaku) return Ex7Directions(viewer);
        return [];
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool StopAfterWall)> StormbloodExtremeMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx7Suzaku) return Ex7Movements(viewer, rule);
        if (IsEx8Seiryu) return Ex8Movements(viewer, rule);
        return [];
    }

    internal IEnumerable<(BozjaActor Actor, bool IsObject)> StormbloodExtremeDrawEnemies()
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx6Byakko) return Ex6DrawEnemies();
        if (IsEx7Suzaku) return Ex7DrawEnemies();
        return Ex8DrawEnemies();
    }

    internal IEnumerable<BozjaActor> StormbloodExtremeImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx6Byakko) return Ex6ImportantPlayers(viewer, rule);
        if (IsEx7Suzaku) return Ex7ImportantPlayers(rule);
        return Ex8ImportantPlayers(viewer, rule);
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> StormbloodExtremeForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx6Byakko) return Ex6ForegroundOutlines(viewer, rule);
        if (IsEx7Suzaku) return Ex7ForegroundOutlines(viewer, rule);
        return Ex8ForegroundOutlines(viewer, rule);
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> StormbloodExtremeForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsStormbloodExtreme)
            return [];
        if (IsEx8Seiryu) return Ex8ForegroundLines(viewer, rule);
        return [];
    }

    // ---- Shared helpers for Stormblood Extreme encounters ----

    private int SbExSlot(BozjaActor actor)
        => Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot)
            .FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;

    private IEnumerable<(int Slot, BozjaActor Actor)> SbExLivingParty(bool includeNonTargetable = false)
    {
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false, Actor.Dead: false } actor
                && (includeNonTargetable || actor.Actor.Targetable))
                yield return (member.Slot, actor);
        }
    }

    private BozjaCast SbExMakeCast(BozjaRule rule, BozjaActor source, GeometryTemplate shape,
        Vector3 origin, float rotation, DateTime activation)
        => new(++serial, rule, source, origin with { Y = 0f }, rotation, activation) { ShapeOverride = shape };

    private static Vector3 SbExQuantized(Vector3 p)
        => DungeonEncounter.QuantizedDungeonPosition(p);

    private static float SbExRayBounds(ClipperPolygon? poly, Vector3 center, Vector3 origin, Vector3 dir)
        => poly != null ? poly.Raycast(origin.X - center.X, origin.Z - center.Z, dir.X, dir.Z) : float.MaxValue;

    private static bool SbExInCircle(Vector3 a, Vector3 b, float radius)
        => DistanceSquared(a, b) <= radius * radius;

    private static float SbExAngleFromDirection(float dx, float dz) => MathF.Atan2(dx, dz);

    private static bool SbExConeCheck(Vector3 p, Vector3 origin, float radius, float centerDirRad, float halfAngleRad)
    {
        var dx = p.X - origin.X;
        var dz = p.Z - origin.Z;
        if (dx * dx + dz * dz > radius * radius) return false;
        var (s, c) = Math.SinCos(centerDirRad);
        return dx * (float)s + dz * (float)c >= MathF.Sqrt(dx * dx + dz * dz) * MathF.Cos(halfAngleRad);
    }

    private static bool SbExRectCheck(Vector3 p, Vector3 origin, float dirX, float dirZ, float lenFront, float lenBack, float halfWidth)
    {
        var dx = p.X - origin.X;
        var dz = p.Z - origin.Z;
        var parr = dx * dirX + dz * dirZ;
        if (parr < -lenBack || parr > lenFront) return false;
        var ortho = dx * dirZ - dz * dirX;
        return MathF.Abs(ortho) <= halfWidth;
    }

    // Cleave helper (SteelClaw): exact upstream BossMod.Components.Cleave semantics
    private IEnumerable<(BozjaActor Origin, BozjaActor Target, float Angle)> SbExCleaveOrigins(uint oid)
    {
        foreach (var enemy in Actors.Values.OrderBy(a => a.BirthOrder))
        {
            if (enemy.Destroyed || enemy.Actor.Oid != oid || enemy.Actor.Dead || !enemy.Actor.Targetable)
                continue;
            if (Actors.GetValueOrDefault(enemy.Actor.TargetId) is { Destroyed: false } target)
                yield return (enemy, target, SbExAngleFromDirection(
                    target.Actor.Position.X - enemy.Actor.Position.X,
                    target.Actor.Position.Z - enemy.Actor.Position.Z));
        }
    }

    private IEnumerable<BozjaZone> SbExCleaveNavigation(BozjaActor viewer, BozjaRule rule, uint oid, float radius, float halfAngleRad)
    {
        foreach (var (origin, target, angle) in SbExCleaveOrigins(oid))
        {
            var qOrigin = SbExQuantized(origin.Actor.Position);
            if (!ReferenceEquals(viewer, target))
            {
                yield return new($"sbex/cleave/{origin.BirthOrder}", rule.Component, default,
                    new FanTemplate(radius, halfAngleRad * 2f), qOrigin, angle);
            }
            else
            {
                foreach (var (_, other) in SbExLivingParty())
                {
                    if (ReferenceEquals(other, viewer)) continue;
                    var aAngle = SbExAngleFromDirection(
                        other.Actor.Position.X - origin.Actor.Position.X,
                        other.Actor.Position.Z - origin.Actor.Position.Z);
                    yield return new($"sbex/cleave/target/{other.BirthOrder}", rule.Component, default,
                        new SbExConeSdfTemplate(qOrigin, 100f, aAngle, halfAngleRad), qOrigin, 0f);
                }
            }
        }
    }

    private IEnumerable<BozjaHint> SbExCleaveHints(BozjaActor viewer, uint oid, float radius, float halfAngleRad)
    {
        var vPos = SbExQuantized(viewer.Actor.Position);
        foreach (var (origin, target, angle) in SbExCleaveOrigins(oid))
            if (!ReferenceEquals(viewer, target) && SbExConeCheck(vPos, origin.Actor.Position, radius, angle, halfAngleRad))
                yield return new("GTFO from cleave!", true);
    }

    // SpreadFromIcon shared helpers (WhiteHerald, AratamaPuddleBait, RekindleP1/P2, SerpentDescendingSpread)
    private static void SbExPruneDeadSpreads(List<(BozjaActor Target, DateTime Activation)> spreads)
        => spreads.RemoveAll(s => s.Target.Actor.Dead || s.Target.Destroyed);

    private IEnumerable<BozjaHint> SbExSpreadHints(BozjaActor viewer, List<(BozjaActor Target, DateTime Activation)> spreads, float radius)
    {
        if (spreads.Any(s => ReferenceEquals(s.Target, viewer)))
            yield return new("Spread!", SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(viewer.Actor.Position, SbExQuantized(p.Actor.Actor.Position), radius)));
        else if (spreads.Any(s => SbExInCircle(viewer.Actor.Position, SbExQuantized(s.Target.Actor.Position), radius)))
            yield return new("GTFO from spreads!");
    }

    private IEnumerable<BozjaZone> SbExSpreadNavigation(BozjaActor viewer, BozjaRule rule, List<(BozjaActor Target, DateTime Activation)> spreads, float radius)
    {
        var isSpread = spreads.Any(s => ReferenceEquals(s.Target, viewer));
        foreach (var s in spreads)
        {
            if (ReferenceEquals(s.Target, viewer))
                continue;
            yield return new($"sbex/{rule.Component}/spread/{s.Target.BirthOrder}", rule.Component, s.Activation,
                new CircleTemplate(radius + 1f), SbExQuantized(s.Target.Actor.Position), 0f);
        }
        if (isSpread)
        {
            var act = spreads.First(s => ReferenceEquals(s.Target, viewer)).Activation;
            foreach (var (_, other) in SbExLivingParty(true))
            {
                if (ReferenceEquals(other, viewer) || spreads.Any(s => ReferenceEquals(s.Target, other)))
                    continue;
                yield return new($"sbex/{rule.Component}/extra/{other.BirthOrder}", rule.Component, act,
                    new CircleTemplate(radius + 1f), SbExQuantized(other.Actor.Position), 0f);
            }
        }
    }

    private IEnumerable<BozjaDamage> SbExSpreadDamage(List<(BozjaActor Target, DateTime Activation)> spreads)
    {
        ulong mask = 0;
        DateTime act = default;
        foreach (var s in spreads)
        {
            var slot = SbExSlot(s.Target);
            if (slot >= 0) mask |= 1UL << slot;
            if (act == default || s.Activation < act) act = s.Activation;
        }
        if (mask != 0)
            yield return new(mask, act, "Spread");
    }

    // GenericTowers helpers (HighestStakes, RapturousEchoTowers, IncandescentInterlude, SerpentAscending)
    internal readonly record struct SbExTower(Vector3 Position, float Radius, int MinSoakers, int MaxSoakers, ulong ForbiddenMask, DateTime Activation);

    private IEnumerable<BozjaHint> SbExTowerHints(BozjaActor viewer, List<SbExTower> towers)
    {
        var slot = SbExSlot(viewer);
        if (slot < 0 || towers.Count == 0) yield break;
        var pos = viewer.Actor.Position;
        var gtfo = false;
        foreach (var t in towers)
            if ((t.ForbiddenMask & (1UL << slot)) != 0 && SbExInCircle(pos, t.Position, t.Radius))
            {
                gtfo = true;
                break;
            }
        if (gtfo)
        {
            yield return new("GTFO from tower!", true);
            yield break;
        }
        foreach (var t in towers)
            if ((t.ForbiddenMask & (1UL << slot)) == 0 && SbExInCircle(pos, t.Position, t.Radius))
            {
                var count = 0;
                foreach (var (ps, p) in SbExLivingParty(true))
                    if ((t.ForbiddenMask & (1UL << ps)) == 0 && SbExInCircle(p.Actor.Position, t.Position, t.Radius))
                        ++count;
                if (count < t.MinSoakers) yield return new("Too few soakers in the tower!", true);
                else if (count > t.MaxSoakers) yield return new("Too many soakers in the tower!", true);
                else yield return new("Soak the tower!", false);
                yield break;
            }
        foreach (var t in towers)
            if ((t.ForbiddenMask & (1UL << slot)) == 0)
            {
                var count = 0;
                foreach (var (ps, p) in SbExLivingParty(true))
                    if ((t.ForbiddenMask & (1UL << ps)) == 0 && SbExInCircle(p.Actor.Position, t.Position, t.Radius))
                        ++count;
                if (count < t.MaxSoakers)
                {
                    yield return new("Soak the tower!", true);
                    yield break;
                }
            }
    }

    private IEnumerable<BozjaZone> SbExTowerNavigation(BozjaActor viewer, BozjaRule rule, List<SbExTower> towers, string keyPrefix)
    {
        var slot = SbExSlot(viewer);
        if (slot < 0 || towers.Count == 0) yield break;
        var pos = viewer.Actor.Position;
        var joinShapes = new List<ISbExDistanceTemplate>();
        var avoidTowers = new List<SbExTower>();
        foreach (var t in towers)
        {
            var forbidden = (t.ForbiddenMask & (1UL << slot)) != 0;
            var inside = SbExInCircle(pos, t.Position, t.Radius);
            var count = 0;
            foreach (var (ps, p) in SbExLivingParty(true))
                if ((t.ForbiddenMask & (1UL << ps)) == 0 && SbExInCircle(p.Actor.Position, t.Position, t.Radius))
                    ++count;
            var canSoak = !forbidden && (inside ? count <= t.MaxSoakers : count < t.MaxSoakers);
            if (canSoak)
                joinShapes.Add(new SbExInvertedCircleSdfTemplate(t.Position, t.Radius));
            else if (forbidden || count > t.MaxSoakers || (!inside && count >= t.MinSoakers))
                avoidTowers.Add(t);
        }
        if (joinShapes.Count > 0)
        {
            yield return new($"{keyPrefix}/join", rule.Component, towers[0].Activation,
                new SbExIntersectionSdfTemplate([.. joinShapes]), towers[0].Position, 0f);
        }
        else
        {
            for (var i = 0; i < avoidTowers.Count; ++i)
            {
                var t = avoidTowers[i];
                yield return new($"{keyPrefix}/avoid/{i}", rule.Component, t.Activation,
                    new CircleTemplate(t.Radius), t.Position, 0f);
            }
        }
    }

    private IEnumerable<BozjaDamage> SbExTowerDamage(List<SbExTower> towers)
    {
        if (towers.Count == 0) yield break;
        ulong mask = 0;
        var act = towers[0].Activation;
        foreach (var t in towers)
        {
            foreach (var (slot, p) in SbExLivingParty(true))
                if (SbExInCircle(p.Actor.Position, t.Position, t.Radius))
                    mask |= 1UL << slot;
        }
        yield return new(mask, act, "Raidwide");
    }
}
