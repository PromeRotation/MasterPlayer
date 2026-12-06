using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate DtEx8Arc1Draw = new PtDonutSectorTemplate(17f, 19f, 40f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx8Arc2Draw = new PtDonutSectorTemplate(17f, 19f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx8Arc3Draw = new PtDonutSectorTemplate(17f, 19f, 20f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx8VacuumCircle = new CircleTemplate(7f);
    private static readonly GeometryTemplate DtEx8DeepFreezeCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate DtEx8MeltdownCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate DtEx8DenseCone = new FanTemplate(60f, 100f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx8AiryCone = new FanTemplate(60f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx8TurboCone = new FanTemplate(60f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate DtEx8WeightRect = RayRectangleTemplate.Symmetric(8f, 100f);
    private static readonly GeometryTemplate DtEx8DimZeroRect = RayRectangleTemplate.Symmetric(8f, 60f);
    private static readonly GeometryTemplate DtEx8HuntCircle = new CircleTemplate(6f);

    private static readonly IGeometryShape DtEx8NormalArena = new CircleGeometry(DawntrailExtremeCatalog.DtExCenter, 20f);
    private static readonly IGeometryShape DtEx8AddsArena = new CircleGeometry(DawntrailExtremeCatalog.DtExCenter, 40f);

    private DateTime? dtEx8MeteorainAct;
    private DateTime? dtEx8AlmagestAct;
    private DateTime? dtEx8LightlessAct;
    private BozjaActor? dtEx8WildSource;
    private DateTime dtEx8WildActivation;
    private readonly int[] dtEx8WildRoles = new int[64]; // 0=Ignore,1=Target,2=TargetNotFirst,3=Share,4=ShareNotFirst,5=Avoid

    private readonly List<EwExSpreadEntry> dtEx8MeltdownSpreads = [];
    private readonly (bool Active, DateTime Activation)[] dtEx8MeltdownStay = new (bool, DateTime)[64];

    private readonly List<EwExBait> dtEx8EmptinessBaits = [];
    private readonly List<EwExSpreadEntry> dtEx8FreezeSpreads = [];
    private readonly (bool Active, DateTime Activation)[] dtEx8FreezeMove = new (bool, DateTime)[64];

    private readonly List<BozjaActor> dtEx8Vacuums = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, int Kind)> dtEx8Arcs = [];

    private readonly List<(Vector3 Origin, DateTime Activation)> dtEx8LoomingKbs = [];
    private readonly List<SbExTower> dtEx8EmptyTowers = [];
    private readonly List<ulong> dtEx8EmptyTowerActorIds = [];
    private ulong dtEx8EmptyForbidden;
    private readonly List<EwExBait> dtEx8TurbulenceBaits = [];
    private readonly List<(Vector3 Origin, DateTime Activation)> dtEx8DemonEyes = [];
    private readonly List<EwExBait> dtEx8WeightBaits = [];
    private readonly List<BozjaActor> dtEx8DiseaseAffected = [];
    private readonly List<BozjaActor> dtEx8DiseasePending = [];

    private readonly List<EwExStackEntry> dtEx8ShroudedStacks = [];
    private readonly List<EwExBait> dtEx8DimZeroBaits = [];
    private int dtEx8DimZeroHits;

    private sealed class DtEx8Chaser(BozjaActor target, Vector3 prevPos, DateTime nextActivation)
    {
        public readonly BozjaActor Target = target;
        public Vector3 PrevPos = prevPos;
        public DateTime NextActivation = nextActivation;
        public float MoveDist;
        public int NumRemaining = 13;

        public Vector3 PredictedPosition()
        {
            var loc = Target.Actor.Position;
            var dx = loc.X - PrevPos.X;
            var dz = loc.Z - PrevPos.Z;
            var dist = MathF.Sqrt(dx * dx + dz * dz);
            var pos = dist > MoveDist && dist > 0f
                ? new Vector3(PrevPos.X + MoveDist * (dx / dist), 0f, PrevPos.Z + MoveDist * (dz / dist))
                : loc with { Y = 0f };
            return SbExQuantized(pos);
        }
    }
    private readonly List<BozjaActor> dtEx8HuntTargets = [];
    private readonly List<DtEx8Chaser> dtEx8HuntChasers = [];
    private int dtEx8HuntTetherCount;
    private readonly List<(BozjaActor Source, BozjaActor Target)> dtEx8JumpTethers = [];

    private void ClearDtEx8(bool phaseTransition)
    {
        if (!phaseTransition)
        {
            Arena = DtEx8NormalArena;
            Center = DawntrailExtremeCatalog.DtExCenter;
        }
        dtEx8MeteorainAct = null;
        dtEx8AlmagestAct = null;
        dtEx8LightlessAct = null;
        dtEx8WildSource = null;
        dtEx8WildActivation = default;
        Array.Clear(dtEx8WildRoles);
        dtEx8MeltdownSpreads.Clear();
        Array.Clear(dtEx8MeltdownStay);
        dtEx8EmptinessBaits.Clear();
        dtEx8FreezeSpreads.Clear();
        Array.Clear(dtEx8FreezeMove);
        dtEx8Vacuums.Clear();
        dtEx8Arcs.Clear();
        dtEx8LoomingKbs.Clear();
        dtEx8EmptyTowers.Clear();
        dtEx8EmptyTowerActorIds.Clear();
        dtEx8EmptyForbidden = 0;
        dtEx8TurbulenceBaits.Clear();
        dtEx8DemonEyes.Clear();
        dtEx8WeightBaits.Clear();
        dtEx8DiseaseAffected.Clear();
        dtEx8DiseasePending.Clear();
        dtEx8ShroudedStacks.Clear();
        dtEx8DimZeroBaits.Clear();
        dtEx8DimZeroHits = 0;
        dtEx8HuntTargets.Clear();
        dtEx8HuntChasers.Clear();
        dtEx8HuntTetherCount = 0;
        dtEx8JumpTethers.Clear();
    }

    private void ClearDtEx8Rule(string name)
    {
        switch (name)
        {
            case "Meteorain": dtEx8MeteorainAct = null; break;
            case "Almagest": dtEx8AlmagestAct = null; break;
            case "LightlessWorld": dtEx8LightlessAct = null; break;
            case "NaughtGrowsWildCharge":
                dtEx8WildSource = null; dtEx8WildActivation = default; Array.Clear(dtEx8WildRoles);
                break;
            case "MeltdownSpread": dtEx8MeltdownSpreads.Clear(); break;
            case "MeltdownWait": Array.Clear(dtEx8MeltdownStay); break;
            case "DenseAiryEmptiness": dtEx8EmptinessBaits.Clear(); break;
            case "DeepFreezeFlares": dtEx8FreezeSpreads.Clear(); break;
            case "DeepFreeze": Array.Clear(dtEx8FreezeMove); break;
            case "VacuumAOE": dtEx8Vacuums.Clear(); break;
            case "VacuumArc1": dtEx8Arcs.RemoveAll(a => a.Kind == 1); break;
            case "VacuumArc2": dtEx8Arcs.RemoveAll(a => a.Kind == 2); break;
            case "VacuumArc3": dtEx8Arcs.RemoveAll(a => a.Kind == 3); break;
            case "LoomingEmptinessKB": dtEx8LoomingKbs.Clear(); break;
            case "EmptyShadowTower": dtEx8EmptyTowers.Clear(); dtEx8EmptyTowerActorIds.Clear(); dtEx8EmptyForbidden = 0; break;
            case "VoidalTurbulanceCone": dtEx8TurbulenceBaits.Clear(); break;
            case "DemonEye": dtEx8DemonEyes.Clear(); break;
            case "WeightofNothing": dtEx8WeightBaits.Clear(); break;
            case "CurseoftheFlesh": dtEx8DiseaseAffected.Clear(); dtEx8DiseasePending.Clear(); break;
            case "ShroudedHoly": dtEx8ShroudedStacks.Clear(); break;
            case "DimensionZero": dtEx8DimZeroBaits.Clear(); dtEx8DimZeroHits = 0; break;
            case "NaughtHunts":
                dtEx8HuntTargets.Clear(); dtEx8HuntChasers.Clear(); dtEx8HuntTetherCount = 0;
                break;
            case "NaughtHuntsJumps": dtEx8JumpTethers.Clear(); break;
        }
    }

    private void ReplayDtEx8Rule(BozjaRule rule)
    {
        if (rule.Component == "VacuumAOE") UpdateDtEx8Vacuums();
    }

    private void UpdateDtEx8Vacuums()
    {
        dtEx8Vacuums.Clear();
        foreach (var z in Actors.Values)
            if (!z.Destroyed && z.Actor.Oid == 0x4DC4u && z.Actor.RenderFlags == 0
                && DistanceSquared(z.Actor.Position, Center) > 4f
                && z.Actor.Position.X == z.PrevPosition.X && z.Actor.Position.Z == z.PrevPosition.Z)
                dtEx8Vacuums.Add(z);
    }

    private void UpdateDtEx8()
    {
        if (EndwalkerExtremePhase == 0 && Primary?.Cast?.ActionId == 50010u)
        {
            TransitionEwExPhase(2);
            return;
        }
        if (EndwalkerExtremePhase == 2 && Primary?.Cast?.ActionId == 50029u)
        {
            TransitionEwExPhase(3);
            return;
        }
        if (EwExHas("VacuumAOE"))
            UpdateDtEx8Vacuums();
        if (EwExHas("NaughtHunts"))
            for (var i = dtEx8HuntChasers.Count - 1; i >= 0; --i)
            {
                var c = dtEx8HuntChasers[i];
                if ((c.Target.Destroyed || c.Target.Actor.Dead) && c.NumRemaining < 13)
                    dtEx8HuntChasers.RemoveAt(i);
            }
        if (EwExHas("CurseoftheFlesh") && dtEx8DiseasePending.Count > 0)
        {
            for (var i = dtEx8DiseasePending.Count - 1; i >= 0; --i)
            {
                var p = dtEx8DiseasePending[i];
                if (!p.Actor.Statuses.Any(s => s.Id == 3943u))
                    dtEx8DiseaseAffected.Remove(p);
                dtEx8DiseasePending.RemoveAt(i);
            }
        }
    }

    private void DtEx8ActorCreated(BozjaActor actor) { }

    private void DtEx8ActorDeath(BozjaActor actor)
    {
        if (EwExHas("ArenaChanges") && actor.Actor.Oid == 0x4DCBu)
        {
            Arena = DtEx8NormalArena;
            Center = DawntrailExtremeCatalog.DtExCenter;
        }
    }

    private void DtEx8ActorDestroyed(BozjaActor actor)
    {
        if (EwExHas("NaughtHunts") && actor.Actor.Oid == 0x4EB5u)
            dtEx8HuntChasers.Clear();
    }

    private void DtEx8Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (status.Id == 3523u && (onlyRule == null || onlyRule.Component == "DeepFreeze") && EwExHas("DeepFreeze"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
                dtEx8FreezeMove[slot] = gain ? (true, Now) : default;
        }
        if (status.Id == 4562u && (onlyRule == null || onlyRule.Component == "MeltdownWait") && EwExHas("MeltdownWait"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
                dtEx8MeltdownStay[slot] = gain ? (true, Now) : default;
        }
        if (status.Id == 3943u && (onlyRule == null || onlyRule.Component == "CurseoftheFlesh") && EwExHas("CurseoftheFlesh"))
        {
            if (gain)
            {
                if (!dtEx8DiseaseAffected.Contains(actor)) dtEx8DiseaseAffected.Add(actor);
            }
            else
            {
                dtEx8DiseasePending.Add(actor);
            }
        }
    }

    private void DtEx8Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule)
    {
        if ((onlyRule == null || onlyRule.Component == "NaughtHunts") && EwExHas("NaughtHunts") && !lost && tether.Id == 404u)
        {
            var p = Actors.GetValueOrDefault(tether.Target);
            if (dtEx8HuntTetherCount == 2) dtEx8HuntChasers.Clear();
            if (p != null)
            {
                dtEx8HuntChasers.Add(new(p, source.Actor.Position, Now.AddSeconds(6d)));
                ++dtEx8HuntTetherCount;
            }
            if (dtEx8HuntTetherCount == 4) dtEx8HuntTetherCount = 0;
        }
        if ((onlyRule == null || onlyRule.Component == "NaughtHuntsJumps") && EwExHas("NaughtHuntsJumps") && tether.Id == 405u)
        {
            var p = Actors.GetValueOrDefault(tether.Target);
            if (p != null)
            {
                if (!lost) dtEx8JumpTethers.Add((source, p));
                else if (dtEx8JumpTethers.Count > 0) dtEx8JumpTethers.Clear();
            }
        }
    }

    private void DtEx8Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (EwExHas("NaughtGrowsWildCharge"))
        {
            dtEx8WildSource = null;
            if (icon == 702u)
            {
                dtEx8WildSource = actor;
                foreach (var (slot, p) in SbExLivingParty())
                    if (p.Actor.Id != target)
                        dtEx8WildRoles[slot] = EwExTank(p) ? 3 : 4;
                if (Actors.GetValueOrDefault(target) is { } ta && SbExSlot(ta) is >= 0 and < 64 and var tSlot)
                    dtEx8WildRoles[tSlot] = 2;
            }
            else if (icon == 701u)
            {
                dtEx8WildSource = actor;
                foreach (var (slot, p) in SbExLivingParty())
                    dtEx8WildRoles[slot] = EwExHealer(p) ? 2 : EwExTank(p) ? 3 : 4;
            }
        }
        if (EwExHas("EmptyShadowTower") && icon == 721u && Actors.GetValueOrDefault(target) is { } tbTarget
            && SbExSlot(tbTarget) is >= 0 and < 64 and var tbSlot)
            dtEx8EmptyForbidden |= 1UL << tbSlot;
        if (EwExHas("VoidalTurbulanceCone") && icon == 721u && Actors.GetValueOrDefault(target) is { } vcTarget)
        {
            var src = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x4DC7u);
            if (src != null) dtEx8TurbulenceBaits.Add(new(src, vcTarget, DtEx8TurboCone, Now.AddSeconds(5.1d)));
        }
        if (EwExHas("DimensionZero") && icon == 719u && Actors.GetValueOrDefault(target) is { } dzTarget && Primary != null)
        {
            dtEx8DimZeroHits = 0;
            dtEx8DimZeroBaits.Add(new(Primary, dzTarget, DtEx8DimZeroRect, default));
        }
        if (EwExHas("NaughtHunts") && icon == 172u && Actors.GetValueOrDefault(target) is { } hTarget && !dtEx8HuntTargets.Contains(hTarget))
            dtEx8HuntTargets.Add(hTarget);
    }

    private bool StartDtEx8Rule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "ArenaChanges":
                if (aid == 49369u) { Arena = DtEx8AddsArena; Center = DawntrailExtremeCatalog.DtExCenter; }
                return true;
            case "Meteorain":
                if (aid == 50049u) dtEx8MeteorainAct = AllianceRaidwideActivation(actor);
                return true;
            case "Almagest":
                if (aid == 49972u) dtEx8AlmagestAct = AllianceRaidwideActivation(actor);
                return true;
            case "LightlessWorld":
                if (aid == 50029u) dtEx8LightlessAct = AllianceRaidwideActivation(actor);
                return true;
            case "MeltdownSpread":
                if (aid == 50042u && Actors.GetValueOrDefault(cast.TargetId) is { } msTarget)
                    dtEx8MeltdownSpreads.Add(new(msTarget, 5f, AllianceRaidwideActivation(actor)));
                return true;
            case "DenseAiryEmptiness":
                if (aid == 50033u && Primary != null)
                {
                    var act = Now.AddSeconds(5d);
                    foreach (var (_, p) in SbExLivingParty())
                        if (EwExHealer(p)) dtEx8EmptinessBaits.Add(new(Primary, p, DtEx8DenseCone, act));
                }
                else if (aid == 50032u && Primary != null)
                {
                    var act = Now.AddSeconds(5d);
                    foreach (var (_, p) in SbExLivingParty())
                        if (EwExSupport(p)) dtEx8EmptinessBaits.Add(new(Primary, p, DtEx8AiryCone, act));
                }
                return true;
            case "DeepFreezeFlares":
                if (aid == 50044u && Actors.GetValueOrDefault(cast.TargetId) is { } dfTarget)
                    dtEx8FreezeSpreads.Add(new(dfTarget, 10f, AllianceRaidwideActivation(actor)));
                return true;
            case "DeepFreeze":
                if (aid == 50044u)
                {
                    var act = Now.AddSeconds(Math.Max(0d, BurnRawTotal(cast) - actor.RawElapsed));
                    for (var i = 0; i < dtEx8FreezeMove.Length; ++i)
                        dtEx8FreezeMove[i] = (true, act);
                }
                return true;
            case "VacuumArc1":
            case "VacuumArc2":
            case "VacuumArc3":
                {
                    var kind = rule.Component == "VacuumArc1" ? 1 : rule.Component == "VacuumArc2" ? 2 : 3;
                    var exp = kind == 1 ? 49999u : kind == 2 ? 50000u : 49998u;
                    if (aid == exp)
                        dtEx8Arcs.Add((cast.Location with { Y = 0f }, cast.Rotation ?? actor.Actor.Rotation, AllianceRaidwideActivation(actor), kind));
                    return true;
                }
            case "LoomingEmptinessKB":
                if (aid == 49982u) dtEx8LoomingKbs.Add((cast.Location with { Y = 0f }, AllianceRaidwideActivation(actor)));
                return true;
            case "EmptyShadowTower":
                if (aid == 50013u)
                {
                    dtEx8EmptyTowers.Add(new(cast.Location with { Y = 0f }, 7f, 1, 1, dtEx8EmptyForbidden, AllianceRaidwideActivation(actor)));
                    dtEx8EmptyTowerActorIds.Add(actor.Actor.Id);
                }
                return true;
            case "DemonEye":
                if (aid == 50022u)
                    dtEx8DemonEyes.Add((cast.Location with { Y = 0f }, AllianceRaidwideActivation(actor)));
                return true;
            case "WeightofNothing":
                if (aid == 50021u && Actors.GetValueOrDefault(cast.TargetId) is { } wTarget)
                    dtEx8WeightBaits.Add(new(actor, wTarget, DtEx8WeightRect, AllianceRaidwideActivation(actor)));
                return true;
            case "ShroudedHoly":
                if (aid == 50046u && Actors.GetValueOrDefault(cast.TargetId) is { } shTarget)
                    dtEx8ShroudedStacks.Add(new(shTarget, 6f, AllianceRaidwideActivation(actor), 4, 4, 0UL));
                return true;
            case "DrainTouch":
            case "NaughtHunts":
                return true;
        }
        return false;
    }

    private bool FinishDtEx8Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "Meteorain":
                if (aid == 50049u) dtEx8MeteorainAct = null;
                return true;
            case "Almagest":
                if (aid == 49972u) dtEx8AlmagestAct = null;
                return true;
            case "LightlessWorld":
                if (aid == 50029u) dtEx8LightlessAct = null;
                return true;
            case "MeltdownSpread":
                if (aid == 50042u) dtEx8MeltdownSpreads.Clear();
                return true;
            case "DeepFreezeFlares":
                if (aid == 50044u) dtEx8FreezeSpreads.Clear();
                return true;
            case "VacuumArc1":
            case "VacuumArc2":
            case "VacuumArc3":
                {
                    var kind = rule.Component == "VacuumArc1" ? 1 : rule.Component == "VacuumArc2" ? 2 : 3;
                    var exp = kind == 1 ? 49999u : kind == 2 ? 50000u : 49998u;
                    if (aid == exp)
                    {
                        var origin = spell.Location with { Y = 0f };
                        var rot = spell.Rotation ?? actor.Actor.Rotation;
                        var idx = dtEx8Arcs.FindIndex(a => a.Kind == kind && a.Origin == origin && a.Rotation == rot);
                        if (idx >= 0) dtEx8Arcs.RemoveAt(idx);
                    }
                    return true;
                }
            case "LoomingEmptinessKB":
                if (aid == 49982u) dtEx8LoomingKbs.Clear();
                return true;
            case "EmptyShadowTower":
                if (aid == 50013u)
                    for (var i = dtEx8EmptyTowers.Count - 1; i >= 0; --i)
                        if (dtEx8EmptyTowerActorIds[i] == actor.Actor.Id)
                        { dtEx8EmptyTowers.RemoveAt(i); dtEx8EmptyTowerActorIds.RemoveAt(i); }
                return true;
            case "DemonEye":
                if (aid == 50022u) dtEx8DemonEyes.Clear();
                return true;
            case "WeightofNothing":
                if (aid == 50021u) dtEx8WeightBaits.Clear();
                return true;
            case "ShroudedHoly":
                if (aid == 50046u) dtEx8ShroudedStacks.Clear();
                return true;
        }
        return false;
    }

    private void DtEx8Effect(BozjaActor caster, uint action, ulong target, IReadOnlyList<ulong>? targets)
    {
        if (action is 49984u or 49983u && EwExHas("NaughtGrowsWildCharge"))
            Array.Clear(dtEx8WildRoles);
        if (action is 50034u or 50035u && EwExHas("DenseAiryEmptiness"))
            dtEx8EmptinessBaits.Clear();
        if (action == 50038u && EwExHas("EmptyShadowTower"))
            dtEx8EmptyForbidden = 0;
        if (action == 50038u && EwExHas("VoidalTurbulanceCone"))
            dtEx8TurbulenceBaits.Clear();
        if (action == 50048u && EwExHas("DimensionZero") && ++dtEx8DimZeroHits >= 3)
            dtEx8DimZeroBaits.Clear();
        if (action == 49993u && EwExHas("NaughtHunts") && dtEx8HuntChasers.Count != 0)
        {
            var tPos = target == caster.Actor.Id ? SbExQuantized(caster.Actor.Position)
                : Actors.GetValueOrDefault(target)?.Actor.Position ?? default;
            var bestIdx = -1;
            var bestSq = float.MaxValue;
            for (var i = 0; i < dtEx8HuntChasers.Count; ++i)
            {
                var sq = DistanceSquared(dtEx8HuntChasers[i].PredictedPosition(), tPos);
                if (sq < bestSq) { bestSq = sq; bestIdx = i; }
            }
            if (bestIdx >= 0)
            {
                var c = dtEx8HuntChasers[bestIdx];
                c.PrevPos = tPos;
                c.MoveDist = 2.9f;
                c.NextActivation = Now.AddSeconds(0.7d);
                if (--c.NumRemaining <= 0)
                    dtEx8HuntChasers.RemoveAt(bestIdx);
            }
            if (dtEx8HuntChasers.Count == 0) dtEx8HuntTargets.Clear();
        }
    }

    private (Vector3 Origin, float Sin, float Cos, float Length) DtEx8GetInvertedWildAoe(Vector3 sourcePos, Vector3 targetPos)
    {
        var dx = targetPos.X - sourcePos.X;
        var dz = targetPos.Z - sourcePos.Z;
        var dist = MathF.Sqrt(dx * dx + dz * dz);
        var dirX = dist > 0f ? dx / dist : 0f;
        var dirZ = dist > 0f ? dz / dist : 0f;
        var invOrigX = targetPos.X + dirX * 6f;
        var invOrigZ = targetPos.Z + dirZ * 6f;
        var toInvX = invOrigX - sourcePos.X;
        var toInvZ = invOrigZ - sourcePos.Z;
        var length = MathF.Sqrt(toInvX * toInvX + toInvZ * toInvZ);
        var nx = length > 0f ? toInvX / length : 0f;
        var nz = length > 0f ? toInvZ / length : 0f;
        var rotSin = MathF.Sin(180f * MathConstants.DegToRad);
        var rotCos = MathF.Cos(180f * MathConstants.DegToRad);
        return (new(invOrigX, 0f, invOrigZ), nx * rotCos + nz * rotSin, nz * rotCos - nx * rotSin, length);
    }

    private IEnumerable<(Vector3 Origin, float Sin, float Cos, float Length)> DtEx8EnumerateInvertedWild(int skipSlot = -1)
    {
        if (dtEx8WildSource == null) yield break;
        var sPos = dtEx8WildSource.Actor.Position with { Y = 0f };
        foreach (var (slot, p) in SbExLivingParty(true))
            if (slot != skipSlot && dtEx8WildRoles[slot] is 1 or 2)
                yield return DtEx8GetInvertedWildAoe(sPos, p.Actor.Position);
    }

    private bool DtEx8AnyWildRoleCloser((Vector3 Origin, float Sin, float Cos, float Length) aoe, int r1, int r2, float thresholdSq)
    {
        if (dtEx8WildSource == null) return false;
        var sPos = dtEx8WildSource.Actor.Position;
        foreach (var (slot, p) in SbExLivingParty(true))
        {
            if (dtEx8WildRoles[slot] != r1 && dtEx8WildRoles[slot] != r2) continue;
            var dSq = DistanceSquared(p.Actor.Position, sPos);
            if (dSq < thresholdSq && SbExRectCheck(p.Actor.Position, aoe.Origin, aoe.Sin, aoe.Cos, aoe.Length, 0f, 3f))
                return true;
        }
        return false;
    }

    private IEnumerable<(float Center, float HalfWidth, DateTime Activation)> DtEx8Directions(BozjaActor viewer)
    {
        if (!EwExHas("DemonEye") || dtEx8DemonEyes.Count == 0) yield break;
        foreach (var eye in dtEx8DemonEyes)
        {
            var dx = eye.Origin.X - viewer.Actor.Position.X;
            var dz = eye.Origin.Z - viewer.Actor.Position.Z;
            yield return (SbExAngleFromDirection(dx, dz), 45f * MathConstants.DegToRad, eye.Activation);
        }
    }

    internal (string Mode, DateTime Activation)? DtEx8SpecialMode(BozjaActor viewer)
    {
        var slot = SbExSlot(viewer);
        if (slot is < 0 or >= 64) return null;
        (string Mode, DateTime Activation)? best = null;
        if (EwExHas("MeltdownWait") && dtEx8MeltdownStay[slot] is { Active: true } stay)
            best = ("NoMovement", stay.Activation);
        if (EwExHas("DeepFreeze") && dtEx8FreezeMove[slot] is { Active: true } move
            && (best == null || move.Activation < best.Value.Activation))
            best = ("Freezing", move.Activation);
        return best;
    }

    private IEnumerable<BozjaAoe> DtEx8Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "NaughtGrowsWildCharge":
                {
                    if (viewer == null || dtEx8WildSource == null) return [];
                    var vSlot = SbExSlot(viewer);
                    if (vSlot >= 0 && dtEx8WildRoles[vSlot] == 0) return [];
                    var safe = !(vSlot >= 0 && dtEx8WildRoles[vSlot] == 5);
                    return DtEx8EnumerateInvertedWild().Select(a => new BozjaAoe(EwExMakeCast(rule, dtEx8WildSource, RayRectangleTemplate.Symmetric(6f, a.Length), a.Origin, SbExAngleFromDirection(a.Sin, a.Cos), dtEx8WildActivation), false, safe));
                }
            case "DenseAiryEmptiness": return DtEx8BaitStackVisible(viewer, rule, dtEx8EmptinessBaits);
            case "VacuumAOE": return dtEx8Vacuums.Select(z => new BozjaAoe(EwExMakeCast(rule, z, DtEx8VacuumCircle, z.Actor.Position, 0f, default), false));
            case "VacuumArc1":
            case "VacuumArc2":
            case "VacuumArc3":
                {
                    var kind = rule.Component == "VacuumArc1" ? 1 : rule.Component == "VacuumArc2" ? 2 : 3;
                    var shape = kind == 1 ? DtEx8Arc1Draw : kind == 2 ? DtEx8Arc2Draw : DtEx8Arc3Draw;
                    return dtEx8Arcs.Where(a => a.Kind == kind).Select(a => new BozjaAoe(EwExMakeCast(rule, Primary!, shape, a.Origin, a.Rotation, a.Activation), false));
                }
            case "EmptyShadowTower": return EwExTowersVisible(viewer, rule, dtEx8EmptyTowers);
            case "VoidalTurbulanceCone": return EwExBaitVisible(viewer, rule, dtEx8TurbulenceBaits, false);
            case "WeightofNothing": return EwExBaitVisible(viewer, rule, dtEx8WeightBaits, false);
            case "DimensionZero": return DtEx8BaitStackVisible(viewer, rule, dtEx8DimZeroBaits);
            case "NaughtHunts":
                return dtEx8HuntChasers.Select(c =>
                {
                    var pos = c.PredictedPosition();
                    var offX = pos.X - c.PrevPos.X;
                    var offZ = pos.Z - c.PrevPos.Z;
                    var rot = offX * offX + offZ * offZ > 0f ? SbExAngleFromDirection(offX, offZ) : 0f;
                    return new BozjaAoe(EwExMakeCast(rule, Primary!, DtEx8HuntCircle, pos, rot, c.NextActivation), false);
                });
            default: return [];
        }
    }

    private IEnumerable<BozjaHint> DtEx8Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "NaughtGrowsWildCharge":
                {
                    if (dtEx8WildSource == null) yield break;
                    var vSlot = SbExSlot(viewer);
                    if (vSlot < 0) yield break;
                    var role = dtEx8WildRoles[vSlot];
                    switch (role)
                    {
                        case 2:
                            if (DtEx8EnumerateInvertedWild(vSlot).Any(a => SbExRectCheck(viewer.Actor.Position, a.Origin, a.Sin, a.Cos, a.Length, 0f, 3f)))
                                yield return new("GTFO from other charges!", true);
                            else if (!DtEx8AnyWildRoleCloser(DtEx8GetInvertedWildAoe(dtEx8WildSource.Actor.Position, viewer.Actor.Position), 3, 3, DistanceSquared(viewer.Actor.Position, dtEx8WildSource.Actor.Position)))
                                yield return new("Hide behind tank!", true);
                            break;
                        case 3:
                        case 4:
                            var num = 0;
                            var bad = false;
                            foreach (var a in DtEx8EnumerateInvertedWild())
                            {
                                if (!SbExRectCheck(viewer.Actor.Position, a.Origin, a.Sin, a.Cos, a.Length, 0f, 3f)) continue;
                                if (++num > 1) break;
                                var dSq = DistanceSquared(viewer.Actor.Position, dtEx8WildSource.Actor.Position);
                                bad = role == 3
                                    ? DtEx8AnyWildRoleCloser(a, 4, 2, dSq)
                                    : !DtEx8AnyWildRoleCloser(a, 3, 1, dSq);
                            }
                            if (num == 0) yield return new("Stay inside charge!", true);
                            else if (num > 1) yield return new("Stay in single charge!", true);
                            else if (bad) yield return new(role == 3 ? "Move closer to charge source!" : "Hide behind tank!", true);
                            break;
                        case 5:
                            if (DtEx8EnumerateInvertedWild().Any(a => SbExRectCheck(viewer.Actor.Position, a.Origin, a.Sin, a.Cos, a.Length, 0f, 3f)))
                                yield return new("GTFO from charge!", true);
                            break;
                    }
                    yield break;
                }
            case "MeltdownSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dtEx8MeltdownSpreads)) yield return h;
                yield break;
            case "DenseAiryEmptiness":
                foreach (var h in DtEx8BaitStackHints(viewer, dtEx8EmptinessBaits)) yield return h;
                yield break;
            case "GazeOfTheVoidSoaks":
                yield break;
            case "DeepFreezeFlares":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dtEx8FreezeSpreads)) yield return h;
                yield break;
            case "DeepFreeze":
                {
                    var slot = SbExSlot(viewer);
                    if (slot is >= 0 and < 64 && dtEx8FreezeMove[slot].Active)
                    {
                        var prev = viewer.PrevPosition;
                        var invalidPrev = float.IsNaN(prev.X) || float.IsNaN(prev.Z);
                        yield return new("Move!", !invalidPrev && viewer.Actor.Position.Y == prev.Y);
                    }
                    yield break;
                }
            case "MeltdownWait":
                {
                    var slot = SbExSlot(viewer);
                    if (slot is >= 0 and < 64 && dtEx8MeltdownStay[slot].Active)
                    {
                        var prev = viewer.PrevPosition;
                        yield return new("Don't move!", float.IsNaN(prev.X) || float.IsNaN(prev.Z));
                    }
                    yield break;
                }
            case "EmptyShadowTower":
                foreach (var h in EwExTowersHints(viewer, dtEx8EmptyTowers)) yield return h;
                yield break;
            case "VoidalTurbulanceCone":
                foreach (var h in EwExBaitHints(viewer, dtEx8TurbulenceBaits, false, 0UL)) yield return h;
                yield break;
            case "DemonEye":
                foreach (var d in DtEx8Directions(viewer))
                {
                    var delta = MathF.Abs(viewer.Actor.Rotation - d.Center);
                    while (delta > MathF.PI) delta = MathF.Abs(delta - MathF.Tau);
                    if (delta <= d.HalfWidth)
                    {
                        yield return new("Turn away from gaze!", true);
                        yield break;
                    }
                }
                yield break;
            case "WeightofNothing":
                foreach (var h in EwExBaitHints(viewer, dtEx8WeightBaits, false, 0UL)) yield return h;
                yield break;
            case "CurseoftheFlesh":
                if (dtEx8DiseaseAffected.Count != 0)
                {
                    if (dtEx8DiseaseAffected.Contains(viewer))
                        yield return new(viewer.Actor.ClassJob is 6 or 24 or 28 or 33 or 40 or 5 or 23 ? "Cleanse yourself! (Doom)." : "You were doomed! Get cleansed fast.", true);
                    else if (viewer.Actor.ClassJob is 6 or 24 or 28 or 33 or 40 or 5 or 23)
                        foreach (var a in dtEx8DiseaseAffected)
                            yield return new($"Cleanse {a.Actor.Name}! (Doom)", true);
                }
                yield break;
            case "ShroudedHoly":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dtEx8ShroudedStacks, [])) yield return h;
                yield break;
            case "DimensionZero":
                foreach (var h in DtEx8BaitStackHints(viewer, dtEx8DimZeroBaits)) yield return h;
                yield break;
        }
    }

    private IEnumerable<string> DtEx8GlobalHints(BozjaRule rule)
    {
        if ((rule.Component == "Meteorain" && dtEx8MeteorainAct != null)
            || (rule.Component == "Almagest" && dtEx8AlmagestAct != null)
            || (rule.Component == "LightlessWorld" && dtEx8LightlessAct != null))
            yield return "Raidwide";
        else if (rule.Component == "GazeOfTheVoidSoaks" && Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid is 0x4DC5u or 0x4DC6u))
            yield return "Soak the orbs in pairs!";
        else if (rule.Component == "DrainTouch" && DtEx8InterruptTargets().Any())
            yield return "Interrupt!";
    }

    private IEnumerable<BozjaZone> DtEx8Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "NaughtGrowsWildCharge":
                {
                    if (dtEx8WildSource == null) return [];
                    var vSlot = SbExSlot(viewer);
                    if (vSlot < 0) return [];
                    var sPos = dtEx8WildSource.Actor.Position with { Y = 0f };
                    var role = dtEx8WildRoles[vSlot];
                    var templates = new List<ISbExDistanceTemplate>();
                    switch (role)
                    {
                        case 1:
                        case 2:
                            {
                                var shares = SbExLivingParty(true).Where(p => dtEx8WildRoles[p.Slot] is 3 or 4).ToArray();
                                BozjaActor? closest = null;
                                var bestSq = float.MaxValue;
                                foreach (var (_, p) in shares)
                                {
                                    var sq = DistanceSquared(p.Actor.Position, viewer.Actor.Position);
                                    if (sq < bestSq) { bestSq = sq; closest = p; }
                                }
                                if (closest != null)
                                {
                                    var st = DtEx8GetInvertedWildAoe(sPos, closest.Actor.Position);
                                    templates.Add(new EwExInvertedRectSdfTemplate(st.Origin, st.Sin, st.Cos, st.Length, 0f, 1.5f));
                                }
                                break;
                            }
                        case 3:
                        case 4:
                            foreach (var a in DtEx8EnumerateInvertedWild())
                                templates.Add(new EwExInvertedRectSdfTemplate(a.Origin, a.Sin, a.Cos, a.Length, 0f, 3f));
                            break;
                        case 5:
                            foreach (var a in DtEx8EnumerateInvertedWild())
                                templates.Add(new EwExRectSdfTemplate(a.Origin, a.Sin, a.Cos, a.Length, 0f, 3f));
                            break;
                    }
                    return templates.Count > 0 ? [new("dtex8/wild", rule.Component, dtEx8WildActivation, new EwExOutsideOfUnionSdfTemplate([.. templates]), sPos, 0f)] : [];
                }
            case "MeltdownSpread": return EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx8MeltdownSpreads);
            case "DenseAiryEmptiness": return DtEx8BaitStackNavigation(viewer, rule, dtEx8EmptinessBaits);
            case "GazeOfTheVoidSoaks":
                {
                    var oid = EwExTank(viewer) ? 0x4DC6u : 0x4DC5u;
                    var orbs = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid).ToArray();
                    if (orbs.Length == 0) return [];
                    var templates = new ISbExDistanceTemplate[orbs.Length];
                    for (var i = 0; i < orbs.Length; ++i)
                    {
                        var o = orbs[i];
                        var (s, c) = EwExDir(o.Actor.Rotation);
                        var origin = o.Actor.Position + new Vector3(0.5f * s, 0f, 0.5f * c);
                        templates[i] = new EwExInvertedRectSdfTemplate(origin with { Y = 0f }, 0f, 1f, 0.5f, 0.5f, 0.5f);
                    }
                    return [new("dtex8/orbs", rule.Component, DateTime.MaxValue, new SbExIntersectionSdfTemplate(templates), orbs[0].Actor.Position with { Y = 0f }, 0f)];
                }
            case "VacuumAOE": return dtEx8Vacuums.Select((z, i) => new BozjaZone($"dtex8/vac/{i}", rule.Component, default, DtEx8VacuumCircle, z.Actor.Position, 0f, Obstacle: true));
            case "VacuumArc1":
            case "VacuumArc2":
            case "VacuumArc3":
                {
                    var kind = rule.Component == "VacuumArc1" ? 1 : rule.Component == "VacuumArc2" ? 2 : 3;
                    var half = (kind == 1 ? 20f : kind == 2 ? 30f : 10f) * MathConstants.DegToRad;
                    return dtEx8Arcs.Where(a => a.Kind == kind).Select((a, i) => new BozjaZone($"dtex8/arc/{kind}/{i}", rule.Component, a.Activation,
                        new DtExDonutSectorSdfTemplate(a.Origin, 17f, 19f, a.Rotation, half, false), a.Origin, 0f));
                }
            case "DeepFreezeFlares": return EwExUniformStackSpreadNavigation(viewer, rule, [], dtEx8FreezeSpreads);
            case "EmptyShadowTower": return EwExTowersNavigation(viewer, rule, dtEx8EmptyTowers, "dtex8/empty");
            case "VoidalTurbulanceCone": return EwExBaitNavigation(viewer, rule, dtEx8TurbulenceBaits, false);
            case "WeightofNothing": return EwExBaitNavigation(viewer, rule, dtEx8WeightBaits, false);
            case "ShroudedHoly": return EwExUniformStackSpreadNavigation(viewer, rule, dtEx8ShroudedStacks, []);
            case "DimensionZero": return DtEx8BaitStackNavigation(viewer, rule, dtEx8DimZeroBaits);
            case "NaughtHunts":
                return DtEx8NaughtHuntsNavigation(viewer, rule);
            default: return [];
        }
    }

    private IEnumerable<BozjaZone> DtEx8NaughtHuntsNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (dtEx8HuntChasers.Count == 0) yield break;
        var (sin, cos) = EwExDir(viewer.Actor.Rotation);
        for (var pass = 0; pass < 2; ++pass)
        {
            var isTarget = pass == 0;
            for (var i = 0; i < dtEx8HuntChasers.Count; ++i)
            {
                var c = dtEx8HuntChasers[i];
                if (ReferenceEquals(c.Target, viewer) != isTarget) continue;
                var predicted = c.PredictedPosition();
                var position = isTarget
                    ? new Vector3(predicted.X - 6f * sin, 0f, predicted.Z - 6f * cos)
                    : predicted;
                yield return new($"dtex8/hunt/{pass}/{i}", rule.Component, c.NextActivation,
                    new CircleTemplate(isTarget ? 8.9f : 7f), position, 0f);
            }
        }
    }

    private IEnumerable<BozjaDamage> DtEx8Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Meteorain": return dtEx8MeteorainAct is { } m ? [new(PartyMask(_ => true), m, "Raidwide")] : [];
            case "Almagest": return dtEx8AlmagestAct is { } al ? [new(PartyMask(_ => true), al, "Raidwide")] : [];
            case "LightlessWorld": return dtEx8LightlessAct is { } lw ? [new(PartyMask(_ => true), lw, "Raidwide")] : [];
            case "NaughtGrowsWildCharge":
                {
                    if (dtEx8WildSource == null) return [];
                    var list = new List<BozjaDamage>();
                    foreach (var a in DtEx8EnumerateInvertedWild())
                    {
                        ulong mask = 0;
                        foreach (var (slot, p) in SbExLivingParty(true))
                            if (SbExRectCheck(p.Actor.Position, a.Origin, a.Sin, a.Cos, a.Length, 0f, 3f))
                                mask |= 1UL << slot;
                        list.Add(new(mask, dtEx8WildActivation, "None"));
                    }
                    return list;
                }
            case "MeltdownSpread": return EwExUniformStackSpreadDamage([], dtEx8MeltdownSpreads);
            case "DenseAiryEmptiness": return DtEx8BaitStackDamage(dtEx8EmptinessBaits);
            case "DeepFreezeFlares": return EwExUniformStackSpreadDamage([], dtEx8FreezeSpreads);
            case "EmptyShadowTower": return EwExTowersDamage(dtEx8EmptyTowers);
            case "VoidalTurbulanceCone": return EwExBaitDamage(dtEx8TurbulenceBaits, true, "Raidwide");
            case "WeightofNothing": return EwExBaitDamage(dtEx8WeightBaits, true, "Raidwide");
            case "ShroudedHoly": return EwExUniformStackSpreadDamage(dtEx8ShroudedStacks, []);
            case "DimensionZero": return DtEx8BaitStackDamage(dtEx8DimZeroBaits);
            default: return [];
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> DtEx8Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "LoomingEmptinessKB")
        {
            var from = viewer.Actor.Position;
            foreach (var kb in dtEx8LoomingKbs)
            {
                if (EwExIsKnockbackImmune(viewer, kb.Activation) || (from.X == kb.Origin.X && from.Z == kb.Origin.Z))
                    continue;
                yield return (from, Ex3AwayFromSource(from, kb.Origin, 20f));
            }
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> DtEx8ForegroundOutlines(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "MeltdownSpread" => EwExUniformStackSpreadOutlines(viewer, rule, [], dtEx8MeltdownSpreads),
        "DeepFreezeFlares" => EwExUniformStackSpreadOutlines(viewer, rule, [], dtEx8FreezeSpreads),
        "EmptyShadowTower" => EwExTowersOutlines(viewer, rule, dtEx8EmptyTowers),
        "VoidalTurbulanceCone" => EwExBaitOutlines(viewer, rule, dtEx8TurbulenceBaits, false),
        "WeightofNothing" => EwExBaitOutlines(viewer, rule, dtEx8WeightBaits, false),
        "ShroudedHoly" => EwExUniformStackSpreadOutlines(viewer, rule, dtEx8ShroudedStacks, []),
        "GazeOfTheVoidSoaks" =>
            Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid is 0x4DC5u or 0x4DC6u)
                .Select(a => (EwExMakeCast(rule, Primary!, new CircleTemplate(1f), a.Actor.Position, 0f, default),
                    a.Actor.Oid == 0x4DC5u ? EwExTank(viewer) : !EwExTank(viewer))),
        _ => [],
    };

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> DtEx8ForegroundLines(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "NaughtHunts" => dtEx8HuntChasers.Select(c => (c.PrevPos, c.Target.Actor.Position, false)),
        "NaughtHuntsJumps" => dtEx8JumpTethers.Select(t => (t.Source.Actor.Position, t.Target.Actor.Position, false)),
        _ => [],
    };

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DtEx8ImportantPlayers(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "VoidalTurbulanceCone" => EwExBaitImportantPlayers(dtEx8TurbulenceBaits),
        "WeightofNothing" => EwExBaitImportantPlayers(dtEx8WeightBaits),
        _ => [],
    };

    private IEnumerable<BozjaAoe> DtEx8BaitStackVisible(BozjaActor? viewer, BozjaRule rule, IReadOnlyList<EwExBait> baits)
    {
        if (viewer == null || baits.Count == 0) yield break;
        var slot = SbExSlot(viewer);
        if (slot < 0) yield break;
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0) yield break;
        var isTarget = active.Any(b => ReferenceEquals(b.Target, viewer));
        foreach (var b in active)
        {
            var safe = (b.ForbiddenMask & (1UL << slot)) == 0
                && ((isTarget && ReferenceEquals(b.Target, viewer)) || (!isTarget && !ReferenceEquals(b.Target, viewer)));
            yield return new(EwExMakeCast(rule, b.Source, b.Shape, EwExBaitOrigin(b, false), EwExBaitRotation(b), b.Activation), false, safe);
        }
    }

    private IEnumerable<BozjaHint> DtEx8BaitStackHints(BozjaActor viewer, IReadOnlyList<EwExBait> baits)
    {
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0) yield break;
        var slot = SbExSlot(viewer);
        if (slot < 0) yield break;
        var isTarget = false;
        var isInShape = false;
        var isInWrong = false;
        var allForbidden = true;
        foreach (var b in active)
        {
            if ((b.ForbiddenMask & (1UL << slot)) == 0) allForbidden = false;
            if (ReferenceEquals(b.Target, viewer)) { isTarget = true; continue; }
            if (EwExBaitContains(b, viewer.Actor.Position, false))
            {
                isInShape = true;
                if ((b.ForbiddenMask & (1UL << slot)) != 0) isInWrong = true;
            }
        }
        var overlapping = isTarget && active.Any(b => !ReferenceEquals(b.Target, viewer) && EwExBaitContains(b, viewer.Actor.Position, false));
        if (isInWrong || allForbidden)
        {
            yield return new("GTFO from stack!", isInWrong);
            yield break;
        }
        yield return new("Stack!", !isTarget && !isInShape);
        if (overlapping)
            yield return new("GTFO from other stacks!", true);
    }

    private IEnumerable<BozjaZone> DtEx8BaitStackNavigation(BozjaActor viewer, BozjaRule rule, IReadOnlyList<EwExBait> baits)
    {
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        var slot = SbExSlot(viewer);
        if (active.Length == 0 || slot < 0) yield break;
        var isTarget = active.Any(b => ReferenceEquals(b.Target, viewer));
        var inverted = new List<ISbExDistanceTemplate>();
        for (var i = 0; i < active.Length; ++i)
        {
            var b = active[i];
            var origin = EwExBaitOrigin(b, false);
            var rot = EwExBaitRotation(b);
            if (!ReferenceEquals(b.Target, viewer) && !isTarget)
            {
                if ((b.ForbiddenMask & (1UL << slot)) == 0)
                {
                    if (b.Shape is FanTemplate fan)
                        inverted.Add(new DtExInvertedConeSdfTemplate(origin, fan.Radius, rot, fan.AngleRadians * 0.5f));
                    else if (b.Shape is RayRectangleTemplate ray)
                    {
                        var (s, c) = EwExDir(rot);
                        var hw = (ray.MaxLocalX - ray.MinLocalX) * 0.5f;
                        inverted.Add(new EwExInvertedRectSdfTemplate(origin, s, c, ray.Length, 0f, hw));
                    }
                }
                else
                {
                    yield return new($"dtex8/{rule.Component}/{i}", rule.Component, b.Activation, b.Shape, origin, rot);
                }
            }
            else if (!ReferenceEquals(b.Target, viewer) && isTarget)
            {
                if (b.Shape is FanTemplate fan)
                    yield return new($"dtex8/{rule.Component}/overlap/{i}", rule.Component, b.Activation,
                        new SbExConeSdfTemplate(origin, fan.Radius, rot, fan.AngleRadians), origin, 0f);
                else if (b.Shape is RayRectangleTemplate ray)
                {
                    var fullW = (ray.MaxLocalX - ray.MinLocalX) * 2f;
                    yield return new($"dtex8/{rule.Component}/overlap/{i}", rule.Component, b.Activation,
                        RayRectangleTemplate.Symmetric(fullW, ray.Length), origin, rot);
                }
            }
            else
            {
                var buddyShapes = new List<ISbExDistanceTemplate>();
                foreach (var (ps, a) in SbExLivingParty())
                {
                    if (ReferenceEquals(a, b.Target) || (b.ForbiddenMask & (1UL << ps)) != 0) continue;
                    if (active.Any(x => ReferenceEquals(x.Target, a))) continue;
                    buddyShapes.Add(new SbExInvertedCircleSdfTemplate(a.Actor.Position with { Y = 0f }, 2f));
                }
                if (buddyShapes.Count > 0)
                    yield return new($"dtex8/{rule.Component}/self/{i}", rule.Component, b.Activation,
                        new EwExIntersectionSdfTemplate([.. buddyShapes]), origin, 0f);
            }
        }
        if (inverted.Count > 1)
            yield return new($"dtex8/{rule.Component}/join", rule.Component, active[0].Activation,
                new EwExOutsideOfUnionSdfTemplate([.. inverted]), Center, 0f);
        else if (inverted.Count == 1)
            yield return new($"dtex8/{rule.Component}/join", rule.Component, active[0].Activation,
                (GeometryTemplate)inverted[0], Center, 0f);
    }

    private IEnumerable<BozjaDamage> DtEx8BaitStackDamage(IReadOnlyList<EwExBait> baits)
    {
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0) yield break;
        var firstAct = DateTime.MaxValue;
        ulong mask = 0;
        const ulong full = 0xFFFFFFFFFFFFFFFFUL;
        foreach (var b in active)
        {
            mask |= full & ~b.ForbiddenMask;
            if (b.Activation < firstAct) firstAct = b.Activation;
        }
        if (mask != 0) yield return new(mask, firstAct, "Shared");
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> DtEx8DrawEnemies()
    {
        if (EwExHas("LoomingShadowAdd"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x4DC7u)
                    yield return (a, false, false);
        if (EwExHas("AggressiveShadowAdd"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x4DC9u)
                    yield return (a, false, false);
        if (EwExHas("SupportShadowAdds"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid is 0x4DC8u or 0x4DCAu)
                    yield return (a, false, false);
        if (EwExHas("BeaconAdd"))
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.Actor.Oid == 0x4DCBu)
                    yield return (a, false, false);
    }

    private IEnumerable<BozjaActor> DtEx8InterruptTargets()
        => EwExHas("DrainTouch")
            ? Actors.Values.Where(a => !a.Destroyed && a.Cast?.ActionId == 50018u)
            : [];
}
