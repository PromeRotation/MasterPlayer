using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsEx1Valigarmanda => Definition == DawntrailExtremeCatalog.Ex1Valigarmanda;
    internal bool IsEx2ZoraalJa => Definition == DawntrailExtremeCatalog.Ex2ZoraalJa;
    internal bool IsEx3QueenEternal => Definition == DawntrailExtremeCatalog.Ex3QueenEternal;
    internal bool IsEx4Zelenia => Definition == DawntrailExtremeCatalog.Ex4Zelenia;
    internal bool IsEx5Necron => Definition == DawntrailExtremeCatalog.Ex5Necron;
    internal bool IsEx6GuardianArkveld => Definition == DawntrailExtremeCatalog.Ex6GuardianArkveld;
    internal bool IsEx7Doomtrain => Definition == DawntrailExtremeCatalog.Ex7Doomtrain;
    internal bool IsEx8Enuo => Definition == DawntrailExtremeCatalog.Ex8Enuo;
    internal bool IsDawntrailExtreme => IsEx1Valigarmanda || IsEx2ZoraalJa || IsEx3QueenEternal || IsEx4Zelenia || IsEx5Necron || IsEx6GuardianArkveld || IsEx7Doomtrain || IsEx8Enuo;

    private IEnumerable<(int Slot, BozjaActor Actor)> EwExAllSlots()
    {
        foreach (var member in Party)
        {
            if (member.Slot is < 0 or >= 64 || member.EntityId == 0) continue;
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false } actor)
                yield return (member.Slot, actor);
        }
    }

    private void ClearDawntrailExtreme(bool phaseTransition)
    {
        if (IsEx1Valigarmanda) ClearDtEx1();
        else if (IsEx2ZoraalJa) ClearDtEx2();
        else if (IsEx3QueenEternal) ClearDtEx3(phaseTransition);
        else if (IsEx4Zelenia) ClearDtEx4();
        else if (IsEx5Necron) ClearDtEx5(phaseTransition);
        else if (IsEx6GuardianArkveld) ClearDtEx6();
        else if (IsEx7Doomtrain) ClearDtEx7();
        else if (IsEx8Enuo) ClearDtEx8(phaseTransition);
    }

    private void ClearDtExComponent(string name)
    {
        if (IsEx1Valigarmanda) ClearDtEx1Rule(name);
        else if (IsEx2ZoraalJa) ClearDtEx2Rule(name);
        else if (IsEx3QueenEternal) ClearDtEx3Rule(name);
        else if (IsEx4Zelenia) ClearDtEx4Rule(name);
        else if (IsEx5Necron) ClearDtEx5Rule(name);
        else if (IsEx6GuardianArkveld) ClearDtEx6Rule(name);
        else if (IsEx7Doomtrain) ClearDtEx7Rule(name);
        else if (IsEx8Enuo) ClearDtEx8Rule(name);
    }

    private void ReplayDtExRule(BozjaRule rule)
    {
        if (IsEx1Valigarmanda) ReplayDtEx1Rule(rule);
        else if (IsEx2ZoraalJa) ReplayDtEx2Rule(rule);
        else if (IsEx3QueenEternal) ReplayDtEx3Rule(rule);
        else if (IsEx4Zelenia) ReplayDtEx4Rule(rule);
        else if (IsEx5Necron) ReplayDtEx5Rule(rule);
        else if (IsEx6GuardianArkveld) ReplayDtEx6Rule(rule);
        else if (IsEx7Doomtrain) ReplayDtEx7Rule(rule);
        else if (IsEx8Enuo) ReplayDtEx8Rule(rule);
    }

    private void UpdateDawntrailExtreme()
    {
        if (IsEx1Valigarmanda) UpdateDtEx1();
        else if (IsEx2ZoraalJa) UpdateDtEx2();
        else if (IsEx3QueenEternal) UpdateDtEx3();
        else if (IsEx4Zelenia) UpdateDtEx4();
        else if (IsEx5Necron) UpdateDtEx5();
        else if (IsEx6GuardianArkveld) UpdateDtEx6();
        else if (IsEx7Doomtrain) UpdateDtEx7();
        else if (IsEx8Enuo) UpdateDtEx8();
    }

    private void DtExActorCreated(BozjaActor actor)
    {
        if (IsEx1Valigarmanda) DtEx1ActorCreated(actor);
        else if (IsEx2ZoraalJa) DtEx2ActorCreated(actor);
        else if (IsEx3QueenEternal) DtEx3ActorCreated(actor);
        else if (IsEx4Zelenia) DtEx4ActorCreated(actor);
        else if (IsEx5Necron) DtEx5ActorCreated(actor);
        else if (IsEx6GuardianArkveld) DtEx6ActorCreated(actor);
        else if (IsEx7Doomtrain) DtEx7ActorCreated(actor);
        else if (IsEx8Enuo) DtEx8ActorCreated(actor);
    }

    private void DtExActorDeath(BozjaActor actor)
    {
        if (IsEx8Enuo) DtEx8ActorDeath(actor);
    }

    private void DtExActorDestroyed(BozjaActor actor)
    {
        if (IsEx8Enuo) DtEx8ActorDestroyed(actor);
    }

    private void DtExModelState(BozjaActor actor, byte modelState, byte animState1, byte animState2)
    {
        if (IsEx5Necron) DtEx5ModelState(actor, modelState, animState1);
        else if (IsEx6GuardianArkveld) DtEx6ModelState(actor, modelState, animState1, animState2);
    }

    private void DtExMapEffect(byte index, uint state)
    {
        if (IsEx1Valigarmanda) DtEx1MapEffect(index, state);
        else if (IsEx2ZoraalJa) DtEx2MapEffect(index, state);
        else if (IsEx3QueenEternal) DtEx3MapEffect(index, state);
        else if (IsEx4Zelenia) DtEx4MapEffect(index, state);
        else if (IsEx5Necron) DtEx5MapEffect(index, state);
        else if (IsEx7Doomtrain) DtEx7MapEffect(index, state);
    }

    private void DtExDirector(uint command, uint param1, uint param2)
    {
        if (IsEx3QueenEternal) DtEx3Director(command, param1);
        else if (IsEx5Necron) DtEx5Director(command, param1, param2);
    }

    private void DtExPlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (IsEx4Zelenia) DtEx4PlayActionTimeline(actor, id);
    }

    private void DtExActorTargetable(BozjaActor actor, bool targetable)
    {
        if (IsEx1Valigarmanda) DtEx1ActorTargetable(actor, targetable);
        else if (IsEx2ZoraalJa) DtEx2ActorTargetable(actor, targetable);
        else if (IsEx7Doomtrain) DtEx7ActorTargetable(actor, targetable);
    }

    private void DtExStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (IsEx1Valigarmanda) DtEx1Status(actor, status, gain, onlyRule);
        else if (IsEx2ZoraalJa) DtEx2Status(actor, status, gain, onlyRule);
        else if (IsEx3QueenEternal) DtEx3Status(actor, status, gain, onlyRule);
        else if (IsEx4Zelenia) DtEx4Status(actor, status, gain, onlyRule);
        else if (IsEx5Necron) DtEx5Status(actor, status, gain, onlyRule);
        else if (IsEx8Enuo) DtEx8Status(actor, status, gain, onlyRule);
    }

    private void DtExTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (IsEx2ZoraalJa) DtEx2Tether(source, tether, lost, onlyRule);
        else if (IsEx3QueenEternal) DtEx3Tether(source, tether, lost, onlyRule);
        else if (IsEx4Zelenia) DtEx4Tether(source, tether, lost, onlyRule);
        else if (IsEx5Necron) DtEx5Tether(source, tether, lost, onlyRule);
        else if (IsEx8Enuo) DtEx8Tether(source, tether, lost, onlyRule);
    }

    private void DtExIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (IsEx1Valigarmanda) DtEx1Icon(actor, icon);
        else if (IsEx2ZoraalJa) DtEx2Icon(actor, icon);
        else if (IsEx3QueenEternal) DtEx3Icon(actor, icon, target);
        else if (IsEx4Zelenia) DtEx4Icon(actor, icon, target);
        else if (IsEx5Necron) DtEx5Icon(actor, icon, target);
        else if (IsEx6GuardianArkveld) DtEx6Icon(actor, icon, target);
        else if (IsEx7Doomtrain) DtEx7Icon(actor, icon, target);
        else if (IsEx8Enuo) DtEx8Icon(actor, icon, target);
    }

    private bool StartDtExRule(BozjaActor actor, BozjaRule rule)
    {
        if (IsEx1Valigarmanda) return StartDtEx1Rule(actor, rule);
        if (IsEx2ZoraalJa) return StartDtEx2Rule(actor, rule);
        if (IsEx3QueenEternal) return StartDtEx3Rule(actor, rule);
        if (IsEx4Zelenia) return StartDtEx4Rule(actor, rule);
        if (IsEx5Necron) return StartDtEx5Rule(actor, rule);
        if (IsEx6GuardianArkveld) return StartDtEx6Rule(actor, rule);
        if (IsEx7Doomtrain) return StartDtEx7Rule(actor, rule);
        if (IsEx8Enuo) return StartDtEx8Rule(actor, rule);
        return false;
    }

    private bool FinishDtExRule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (IsEx1Valigarmanda) return FinishDtEx1Rule(actor, rule, spell);
        if (IsEx2ZoraalJa) return FinishDtEx2Rule(actor, rule, spell);
        if (IsEx3QueenEternal) return FinishDtEx3Rule(actor, rule, spell);
        if (IsEx4Zelenia) return FinishDtEx4Rule(actor, rule, spell);
        if (IsEx5Necron) return FinishDtEx5Rule(actor, rule, spell);
        if (IsEx6GuardianArkveld) return FinishDtEx6Rule(actor, rule, spell);
        if (IsEx7Doomtrain) return FinishDtEx7Rule(actor, rule, spell);
        if (IsEx8Enuo) return FinishDtEx8Rule(actor, rule, spell);
        return false;
    }

    private void DtExEffect(BozjaActor caster, uint action, ulong target, IReadOnlyList<ulong>? targets, Vector3? position = null, ushort? rotationInt = null)
    {
        if (IsEx1Valigarmanda) DtEx1Effect(caster, action, target, targets);
        else if (IsEx2ZoraalJa) DtEx2Effect(caster, action, target, targets);
        else if (IsEx3QueenEternal) DtEx3Effect(caster, action, target, targets);
        else if (IsEx4Zelenia) DtEx4Effect(caster, action, target, targets);
        else if (IsEx5Necron) DtEx5Effect(caster, action, target, targets);
        else if (IsEx6GuardianArkveld) DtEx6Effect(caster, action, target, position, rotationInt);
        else if (IsEx7Doomtrain) DtEx7Effect(caster, action, target, targets);
        else if (IsEx8Enuo) DtEx8Effect(caster, action, target, targets);
    }

    private IEnumerable<(float Center, float HalfWidth, DateTime Activation)> DtExDirections(BozjaActor viewer)
    {
        if (!Active) return [];
        if (IsEx8Enuo) return DtEx8Directions(viewer);
        return [];
    }

    internal MasterPlayer.Spatial.SafeZoneReborn.Solver.SolverTeleporter[] NativeTeleporters(BozjaActor viewer)
    {
        if (!Active || viewer == null) return [];
        if (IsEx5Necron) return DtEx5Teleporters(viewer);
        if (IsM08SHowlingBlade) return M08STeleporters();
        return [];
    }

    internal (string Mode, DateTime Activation)? EndwalkerExtremeSpecialMode(BozjaActor viewer)
    {
        if (!Active) return null;
        if (IsEx1Valigarmanda) return DtEx1SpecialMode(viewer);
        if (IsEx3QueenEternal) return DtEx3SpecialMode(viewer);
        if (IsEx8Enuo) return DtEx8SpecialMode(viewer);
        return null;
    }

    // ---- Shared GenericTowers helpers (MountainFire, RuinfallTower) ----
    private IEnumerable<BozjaAoe> EwExTowersVisible(BozjaActor? viewer, BozjaRule rule, List<SbExTower> towers)
    {
        if (viewer == null || towers.Count == 0) yield break;
        var slot = SbExSlot(viewer);
        var pos = viewer.Actor.Position;
        var living = SbExLivingParty(true).ToArray();
        foreach (var t in towers)
        {
            var forbidden = slot >= 0 && (t.ForbiddenMask & (1UL << slot)) != 0;
            var inside = SbExInCircle(pos, t.Position, t.Radius);
            var numInside = 0;
            foreach (var (ps, p) in living)
                if ((t.ForbiddenMask & (1UL << ps)) == 0 && SbExInCircle(p.Actor.Position, t.Position, t.Radius))
                    ++numInside;
            if (forbidden || (!inside && numInside >= t.MaxSoakers))
                yield return new(EwExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation), false);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> EwExTowersOutlines(BozjaActor viewer, BozjaRule rule, List<SbExTower> towers)
    {
        if (towers.Count == 0) yield break;
        var slot = SbExSlot(viewer);
        var pos = viewer.Actor.Position;
        var living = SbExLivingParty(true).ToArray();
        foreach (var t in towers)
        {
            if (slot >= 0 && (t.ForbiddenMask & (1UL << slot)) != 0)
                continue;
            var isInside = SbExInCircle(pos, t.Position, t.Radius);
            var numInside = 0;
            foreach (var (ps, p) in living)
                if ((t.ForbiddenMask & (1UL << ps)) == 0 && SbExInCircle(p.Actor.Position, t.Position, t.Radius))
                    ++numInside;
            var safe = numInside < t.MaxSoakers || (isInside && numInside <= t.MaxSoakers);
            if (safe || (isInside && numInside > t.MaxSoakers))
                yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation), safe);
        }
    }

    private IEnumerable<BozjaHint> EwExTowersHints(BozjaActor viewer, List<SbExTower> towers)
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
        var living = SbExLivingParty(true).ToArray();
        foreach (var t in towers)
            if ((t.ForbiddenMask & (1UL << slot)) == 0 && SbExInCircle(pos, t.Position, t.Radius))
            {
                var count = 0;
                foreach (var (ps, p) in living)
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
                foreach (var (ps, p) in living)
                    if ((t.ForbiddenMask & (1UL << ps)) == 0 && SbExInCircle(p.Actor.Position, t.Position, t.Radius))
                        ++count;
                if (count < t.MaxSoakers)
                {
                    yield return new("Soak the tower!", true);
                    yield break;
                }
            }
    }

    private IEnumerable<BozjaZone> EwExTowersNavigation(BozjaActor viewer, BozjaRule rule, List<SbExTower> towers, string keyPrefix, float avoidMargin = 0f)
    {
        var slot = SbExSlot(viewer);
        if (slot < 0 || towers.Count == 0) yield break;
        var pos = viewer.Actor.Position;
        var living = SbExLivingParty(true).ToArray();
        var joinShapes = new List<ISbExDistanceTemplate>();
        var avoidTowers = new List<SbExTower>();
        foreach (var t in towers)
        {
            var forbidden = (t.ForbiddenMask & (1UL << slot)) != 0;
            var inside = SbExInCircle(pos, t.Position, t.Radius);
            var count = 0;
            foreach (var (ps, p) in living)
                if ((t.ForbiddenMask & (1UL << ps)) == 0 && SbExInCircle(p.Actor.Position, t.Position, t.Radius))
                    ++count;
            var correct = count >= t.MinSoakers && count <= t.MaxSoakers;
            if (!forbidden && (count < t.MaxSoakers || (inside && correct)))
                joinShapes.Add(new SbExInvertedCircleSdfTemplate(t.Position, t.Radius));
            else if (forbidden || count > t.MaxSoakers || (!inside && correct))
                avoidTowers.Add(t);
        }
        if (joinShapes.Count > 0)
        {
            yield return new($"{keyPrefix}/join", rule.Component, towers[0].Activation,
                new SbExIntersectionSdfTemplate([.. joinShapes]), towers[0].Position, 0f);
        }
        else if (avoidTowers.Count > 0 && !towers.Any(t =>
        {
            var inside = SbExInCircle(pos, t.Position, t.Radius);
            if (!inside) return false;
            var count = living.Count(lp => (t.ForbiddenMask & (1UL << lp.Slot)) == 0 && SbExInCircle(lp.Actor.Actor.Position, t.Position, t.Radius));
            return count >= t.MinSoakers && count <= t.MaxSoakers;
        }))
        {
            for (var i = 0; i < avoidTowers.Count; ++i)
                yield return new($"{keyPrefix}/avoid/{i}", rule.Component, towers[0].Activation,
                    new CircleTemplate(avoidTowers[i].Radius + avoidMargin), avoidTowers[i].Position, 0f);
        }
    }

    private IEnumerable<BozjaDamage> EwExTowersDamage(List<SbExTower> towers)
    {
        if (towers.Count == 0) yield break;
        ulong mask = 0;
        var act = towers[0].Activation;
        var living = SbExLivingParty(true).ToArray();
        foreach (var t in towers)
            foreach (var (slot, p) in living)
                if ((t.ForbiddenMask & (1UL << slot)) == 0 && SbExInCircle(p.Actor.Position, t.Position, t.Radius))
                    mask |= 1UL << slot;
        yield return new(mask, act, "Raidwide");
    }

    // ---- Shared GenericWildCharge helpers (CalamitousCry, P2DemonsClawWaveCannon) ----
    // role: 0=Ignore, 1=Target, 2=TargetNotFirst, 3=Share, 4=ShareNotFirst, 5=Avoid
    private List<(Vector3 Origin, float Rot, float Length, float Sin, float Cos)> EwExWildChargeRects(
        BozjaActor? source, int[] roles, float fixedLength, int skipSlot = -1)
    {
        var list = new List<(Vector3, float, float, float, float)>();
        if (source == null) return list;
        var sPos = source.Actor.Position with { Y = 0f };
        foreach (var (slot, p) in SbExLivingParty(true))
        {
            if (slot == skipSlot || roles[slot] is not (1 or 2)) continue;
            var dx = p.Actor.Position.X - sPos.X;
            var dz = p.Actor.Position.Z - sPos.Z;
            var dist = MathF.Sqrt(dx * dx + dz * dz);
            var len = fixedLength > 0f ? fixedLength : dist;
            var inv = dist > 0f ? 1f / dist : 0f;
            var rot = SbExAngleFromDirection(dx, dz);
            list.Add((sPos, rot, len, dx * inv, dz * inv));
        }
        return list;
    }

    private IEnumerable<BozjaAoe> EwExWildChargeVisible(BozjaActor? viewer, BozjaRule rule,
        BozjaActor? source, int[] roles, float halfWidth, float fixedLength)
    {
        if (viewer == null || source == null) yield break;
        var vSlot = SbExSlot(viewer);
        if (vSlot >= 0 && roles[vSlot] == 0) yield break;
        var safe = !(vSlot >= 0 && roles[vSlot] == 5);
        foreach (var r in EwExWildChargeRects(source, roles, fixedLength))
            yield return new(EwExMakeCast(rule, source, RayRectangleTemplate.Symmetric(halfWidth * 2f, r.Length),
                r.Origin, r.Rot, default), false, safe);
    }

    private IEnumerable<BozjaHint> EwExWildChargeHints(BozjaActor viewer, BozjaActor? source, int[] roles,
        float halfWidth, float fixedLength)
    {
        if (source == null) yield break;
        var vSlot = SbExSlot(viewer);
        if (vSlot < 0) yield break;
        var sPos = source.Actor.Position with { Y = 0f };
        var role = roles[vSlot];
        switch (role)
        {
            case 2:
            {
                var others = EwExWildChargeRects(source, roles, fixedLength, vSlot);
                if (others.Any(r => SbExRectCheck(viewer.Actor.Position, r.Origin, r.Sin, r.Cos, r.Length, 0f, halfWidth)))
                {
                    yield return new("GTFO from other charges!", true);
                    break;
                }
                var selfDistSq = DistanceSquared(viewer.Actor.Position, sPos);
                var dx = viewer.Actor.Position.X - sPos.X;
                var dz = viewer.Actor.Position.Z - sPos.Z;
                var d = MathF.Sqrt(dx * dx + dz * dz);
                var len = fixedLength > 0f ? fixedLength : d;
                var inv = d > 0f ? 1f / d : 0f;
                var anyCloser = SbExLivingParty(true).Any(p => roles[p.Slot] == 3
                    && SbExRectCheck(p.Actor.Actor.Position, sPos, dx * inv, dz * inv, len, 0f, halfWidth)
                    && DistanceSquared(p.Actor.Actor.Position, sPos) < selfDistSq);
                if (!anyCloser)
                    yield return new("Hide behind tank!", true);
                break;
            }
            case 3 or 4:
            {
                var numShares = 0;
                var badShare = false;
                var selfDistSq = DistanceSquared(viewer.Actor.Position, sPos);
                foreach (var r in EwExWildChargeRects(source, roles, fixedLength))
                {
                    if (!SbExRectCheck(viewer.Actor.Position, r.Origin, r.Sin, r.Cos, r.Length, 0f, halfWidth))
                        continue;
                    if (++numShares > 1) break;
                    badShare = role == 3
                        ? SbExLivingParty(true).Any(p => roles[p.Slot] is 4 or 2
                            && SbExRectCheck(p.Actor.Actor.Position, r.Origin, r.Sin, r.Cos, r.Length, 0f, halfWidth)
                            && DistanceSquared(p.Actor.Actor.Position, r.Origin) < selfDistSq)
                        : !SbExLivingParty(true).Any(p => roles[p.Slot] is 3 or 1
                            && SbExRectCheck(p.Actor.Actor.Position, r.Origin, r.Sin, r.Cos, r.Length, 0f, halfWidth)
                            && DistanceSquared(p.Actor.Actor.Position, r.Origin) < selfDistSq);
                }
                if (numShares == 0) yield return new("Stay inside charge!", true);
                else if (numShares > 1) yield return new("Stay in single charge!", true);
                else if (badShare) yield return new(role == 3 ? "Move closer to charge source!" : "Hide behind tank!", true);
                break;
            }
            case 5:
                if (EwExWildChargeRects(source, roles, fixedLength).Any(r =>
                    SbExRectCheck(viewer.Actor.Position, r.Origin, r.Sin, r.Cos, r.Length, 0f, halfWidth)))
                    yield return new("GTFO from charge!", true);
                break;
        }
    }

    private IEnumerable<BozjaZone> EwExWildChargeNavigation(BozjaActor viewer, BozjaRule rule,
        BozjaActor? source, int[] roles, float halfWidth, float fixedLength, DateTime activation)
    {
        if (source == null) yield break;
        var vSlot = SbExSlot(viewer);
        if (vSlot < 0) yield break;
        var sPos = source.Actor.Position with { Y = 0f };
        var role = roles[vSlot];
        var list = new List<ISbExDistanceTemplate>();
        if (role is 1 or 2)
        {
            BozjaActor? closest = null;
            var bestSq = float.MaxValue;
            foreach (var (ps, p) in SbExLivingParty(true))
                if (roles[ps] is 3 or 4)
                {
                    var dSq = DistanceSquared(p.Actor.Position, viewer.Actor.Position);
                    if (dSq < bestSq) { bestSq = dSq; closest = p; }
                }
            if (closest != null)
            {
                var dx = closest.Actor.Position.X - sPos.X;
                var dz = closest.Actor.Position.Z - sPos.Z;
                var dist = MathF.Sqrt(dx * dx + dz * dz);
                var len = fixedLength > 0f ? fixedLength : dist;
                var inv = dist > 0f ? 1f / dist : 0f;
                list.Add(new EwExInvertedRectSdfTemplate(sPos, dx * inv, dz * inv, len, 0f, halfWidth * 0.5f));
            }
        }
        else if (role is 3 or 4)
        {
            foreach (var r in EwExWildChargeRects(source, roles, fixedLength))
                list.Add(new EwExInvertedRectSdfTemplate(r.Origin, r.Sin, r.Cos, r.Length, 0f, halfWidth));
        }
        else if (role == 5)
        {
            foreach (var r in EwExWildChargeRects(source, roles, fixedLength))
                list.Add(new EwExRectSdfTemplate(r.Origin, r.Sin, r.Cos, r.Length, 0f, halfWidth));
        }
        if (list.Count > 0)
        {
            yield return new($"ewex/{rule.Component}/nav", rule.Component, activation,
                new EwExOutsideOfUnionSdfTemplate([.. list]), sPos, 0f);
        }
    }

    private IEnumerable<BozjaDamage> EwExWildChargeDamage(BozjaActor? source, int[] roles,
        float halfWidth, float fixedLength, DateTime activation)
    {
        if (source == null) yield break;
        var living = SbExLivingParty(true).ToArray();
        foreach (var r in EwExWildChargeRects(source, roles, fixedLength))
        {
            ulong mask = 0;
            foreach (var (slot, p) in living)
                if (SbExRectCheck(p.Actor.Position, r.Origin, r.Sin, r.Cos, r.Length, 0f, halfWidth))
                    mask |= 1UL << slot;
            yield return new(mask, activation, "None");
        }
    }
}
