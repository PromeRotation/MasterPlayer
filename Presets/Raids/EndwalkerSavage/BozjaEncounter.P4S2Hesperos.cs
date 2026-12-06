using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P4S2WreathAoeCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate P4S2WreathTowerCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate P4S2HellsStingCone = new FanTemplate(50f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P4S2Act3Cone = new FanTemplate(50f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P4S2Circle1 = new CircleTemplate(1f);
    private static readonly GeometryTemplate P4S2Circle10 = new CircleTemplate(10f);

    // DemigodDouble & HeartStake
    private readonly DtSavSharedTbState p4s2DemigodDouble = new();
    private int p4s2HeartStakeNumCasts;

    // NearFarSight: 0=Near, 1=Far, 2=Done
    internal int p4s2NearFarState = 2;
    private ulong p4s2NearFarTargets;
    private ulong p4s2NearFarInAoe;

    // HellsSting
    private int p4s2HellsStingNumCasts;
    private readonly List<float> p4s2HellsStingDirs = [];

    // WreathOfThorns1: 0=FirstAOEs, 1=Towers, 2=LastAOEs, 3=Done
    internal int p4s2Wreath1State;
    private readonly List<BozjaActor> p4s2Wreath1Helpers = [];

    // WreathOfThorns2: 0=DarkDesign, 1=FirstSet, 2=SecondSet, 3=Done
    internal int p4s2Wreath2State;
    private readonly List<BozjaActor> p4s2Wreath2Helpers = [];
    private (BozjaActor? Source, BozjaActor? Target) p4s2Wreath2DarkTH;
    private (BozjaActor? Source, BozjaActor? Target) p4s2Wreath2FireTH;
    private (BozjaActor? Source, BozjaActor? Target) p4s2Wreath2FireDD;
    private readonly uint[] p4s2Wreath2Icons = new uint[64];
    private int p4s2Wreath2NumAoeCasts;

    // WreathOfThorns3: 0=RangedTowers, 1=Knockback, 2=MeleeTowers, 3=Done
    internal int p4s2Wreath3State;
    internal int p4s2Wreath3NumJumps;
    internal int p4s2Wreath3NumCones;
    private readonly List<BozjaActor> p4s2Wreath3Helpers = [];
    private BozjaActor? p4s2Wreath3JumpTarget;
    private ulong p4s2Wreath3ConeTargets;
    private ulong p4s2Wreath3PlayersInAoe;

    // WreathOfThorns4
    internal bool p4s2Wreath4ReadyToBreak;
    private readonly uint[] p4s2Wreath4Icons = new uint[64];
    private readonly BozjaActor?[] p4s2Wreath4TetherSource = new BozjaActor?[64];
    private List<BozjaActor>? p4s2Wreath4DarkOrder;
    private int p4s2Wreath4DoneTowers;
    private int p4s2Wreath4ActiveTethers;

    // WreathOfThorns5
    private readonly List<ulong> p4s2Wreath5PlayersOrder = [];
    private readonly List<BozjaActor> p4s2Wreath5TowersOrder = [];
    private int p4s2Wreath5CastsDone;

    // CurtainCall
    private readonly int[] p4s2CurtainOrder = new int[64];
    private List<BozjaActor>? p4s2CurtainOrdered;
    private int p4s2CurtainNumCasts;

    private static bool P4S2InConeDirection(Vector3 p, Vector3 origin, float angleRad, float halfAngleRad)
    {
        var dx = p.X - origin.X;
        var dz = p.Z - origin.Z;
        var lenSq = dx * dx + dz * dz;
        if (lenSq <= 0f) return false;
        var (s, c) = Math.SinCos(angleRad);
        return (dx * (float)s + dz * (float)c) / MathF.Sqrt(lenSq) >= MathF.Cos(halfAngleRad);
    }

    private void ClearP4S2()
    {
        ClearP4S2Rule("DemigodDouble");
        ClearP4S2Rule("HeartStake");
        ClearP4S2Rule("NearFarSight");
        ClearP4S2Rule("HellsSting");
        ClearP4S2Rule("WreathOfThorns1");
        ClearP4S2Rule("WreathOfThorns2");
        ClearP4S2Rule("WreathOfThorns3");
        ClearP4S2Rule("WreathOfThorns4");
        ClearP4S2Rule("WreathOfThorns5");
        ClearP4S2Rule("CurtainCall");
    }

    private void ClearP4S2Rule(string name)
    {
        switch (name)
        {
            case "DemigodDouble":
                p4s2DemigodDouble.Clear();
                break;
            case "HeartStake":
                p4s2HeartStakeNumCasts = 0;
                break;
            case "NearFarSight":
                p4s2NearFarState = 2;
                p4s2NearFarTargets = p4s2NearFarInAoe = 0ul;
                break;
            case "HellsSting":
                p4s2HellsStingNumCasts = 0;
                p4s2HellsStingDirs.Clear();
                break;
            case "WreathOfThorns1":
                p4s2Wreath1State = 0;
                p4s2Wreath1Helpers.Clear();
                break;
            case "WreathOfThorns2":
                p4s2Wreath2State = 0;
                p4s2Wreath2Helpers.Clear();
                p4s2Wreath2DarkTH = p4s2Wreath2FireTH = p4s2Wreath2FireDD = default;
                Array.Clear(p4s2Wreath2Icons);
                p4s2Wreath2NumAoeCasts = 0;
                break;
            case "WreathOfThorns3":
                p4s2Wreath3State = 0;
                p4s2Wreath3NumJumps = p4s2Wreath3NumCones = 0;
                p4s2Wreath3Helpers.Clear();
                p4s2Wreath3JumpTarget = null;
                p4s2Wreath3ConeTargets = p4s2Wreath3PlayersInAoe = 0ul;
                break;
            case "WreathOfThorns4":
                p4s2Wreath4ReadyToBreak = false;
                Array.Clear(p4s2Wreath4Icons);
                Array.Clear(p4s2Wreath4TetherSource);
                p4s2Wreath4DarkOrder = null;
                p4s2Wreath4DoneTowers = p4s2Wreath4ActiveTethers = 0;
                break;
            case "WreathOfThorns5":
                p4s2Wreath5PlayersOrder.Clear();
                p4s2Wreath5TowersOrder.Clear();
                p4s2Wreath5CastsDone = 0;
                break;
            case "CurtainCall":
                Array.Clear(p4s2CurtainOrder);
                p4s2CurtainOrdered = null;
                p4s2CurtainNumCasts = 0;
                break;
        }
    }

    private void ReplayP4S2Rule(BozjaRule rule)
    {
        if (rule.Component == "NearFarSight")
        {
            p4s2NearFarState = (Primary?.Cast?.ActionId ?? 0u) switch
            {
                27174u => 0,
                27175u => 1,
                _ => 2,
            };
        }
        UpdateP4S2();
    }

    private void UpdateP4S2()
    {
        if (EwSavHas("NearFarSight"))
        {
            p4s2NearFarTargets = p4s2NearFarInAoe = 0ul;
            if (p4s2NearFarState != 2 && Primary != null)
            {
                var living = SbExLivingParty().ToArray();
                var sorted = living.OrderBy(x => DistanceSquared(x.Actor.Actor.Position, Primary.Actor.Position)).ToArray();
                var picked = p4s2NearFarState == 0 ? sorted.Take(2) : sorted.TakeLast(2);
                foreach (var (i, player) in picked)
                {
                    p4s2NearFarTargets |= 1ul << i;
                    foreach (var (j, other) in living)
                        if (j != i && SbExInCircle(other.Actor.Position, player.Actor.Position, 5f))
                            p4s2NearFarInAoe |= 1ul << j;
                }
            }
        }

        if (EwSavHas("WreathOfThorns3"))
        {
            p4s2Wreath3ConeTargets = p4s2Wreath3PlayersInAoe = 0ul;
            if (Primary != null)
            {
                var living = SbExLivingParty().ToArray();
                if (p4s2Wreath3NumCones == p4s2Wreath3NumJumps)
                {
                    p4s2Wreath3JumpTarget = living.OrderBy(x => DistanceSquared(x.Actor.Actor.Position, Primary.Actor.Position)).LastOrDefault().Actor;
                    if (p4s2Wreath3JumpTarget != null)
                        foreach (var (i, player) in living)
                            if (!ReferenceEquals(player, p4s2Wreath3JumpTarget) && SbExInCircle(player.Actor.Position, p4s2Wreath3JumpTarget.Actor.Position, 10f))
                                p4s2Wreath3PlayersInAoe |= 1ul << i;
                }
                else
                {
                    foreach (var (i, player) in living.OrderBy(x => DistanceSquared(x.Actor.Actor.Position, Primary.Actor.Position)).Take(3))
                    {
                        p4s2Wreath3ConeTargets |= 1ul << i;
                        var dx = player.Actor.Position.X - Primary.Actor.Position.X;
                        var dz = player.Actor.Position.Z - Primary.Actor.Position.Z;
                        if (dx != 0f || dz != 0f)
                        {
                            var dir = SbExAngleFromDirection(dx, dz);
                            foreach (var (j, other) in living)
                                if (j != i && P4S2InConeDirection(other.Actor.Position, Primary.Actor.Position, dir, 45f * MathConstants.DegToRad))
                                    p4s2Wreath3PlayersInAoe |= 1ul << j;
                        }
                    }
                }
            }
        }

        if (EwSavHas("WreathOfThorns4"))
        {
            if (p4s2Wreath4DarkOrder == null && p4s2Wreath4ActiveTethers == 8)
            {
                p4s2Wreath4DarkOrder = [];
                AddDark(p => p.Z < Center.Z && p.X <= Center.X);
                AddDark(p => p.X > Center.X && p.Z <= Center.Z);
                AddDark(p => p.Z > Center.Z && p.X >= Center.X);
                AddDark(p => p.X < Center.X && p.Z >= Center.Z);

                void AddDark(Predicate<Vector3> pred)
                {
                    for (var i = 0; i < 64; ++i)
                        if (p4s2Wreath4Icons[i] == 301u && p4s2Wreath4TetherSource[i] is { } src && pred(src.Actor.Position))
                        {
                            p4s2Wreath4DarkOrder.Add(src);
                            return;
                        }
                }
            }
            else if (p4s2Wreath4DarkOrder?.Count == p4s2Wreath4ActiveTethers + 1 && p4s2Wreath4DarkOrder[0].ObservedTether.Target != 0)
            {
                if (p4s2Wreath4DarkOrder[1].ObservedTether.Target == 0)
                {
                    var moved = p4s2Wreath4DarkOrder[0];
                    p4s2Wreath4DarkOrder.RemoveAt(0);
                    p4s2Wreath4DarkOrder.Add(moved);
                }
                else if (p4s2Wreath4DarkOrder[^1].ObservedTether.Target == 0)
                {
                    var moved = p4s2Wreath4DarkOrder[^1];
                    p4s2Wreath4DarkOrder.RemoveAt(p4s2Wreath4DarkOrder.Count - 1);
                    p4s2Wreath4DarkOrder.Insert(0, moved);
                }
            }
        }

        if (EwSavHas("CurtainCall") && p4s2CurtainOrdered == null)
        {
            p4s2CurtainOrdered = Party.Where(p => p.Slot is >= 0 and < 64 && p4s2CurtainOrder[p.Slot] != 0)
                .OrderBy(p => p.Slot)
                .OrderBy(p => p4s2CurtainOrder[p.Slot])
                .Select(p => Actors.TryGetValue(p.EntityId, out var a) && !a.Destroyed ? a : null!)
                .Where(a => a != null)
                .ToList();
        }
    }

    private void P4S2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (EwSavHas("CurtainCall") && (onlyRule == null || onlyRule.Component == "CurtainCall") && status.Id == 2804u)
        {
            if (gain)
            {
                var slot = PartySlot(actor.Actor.Id);
                if (slot is >= 0 and < 64)
                {
                    p4s2CurtainOrder[slot] = 2 * (int)((status.ExpiresAt - Now).TotalSeconds / 10d);
                    if (EwSavRole(actor) is 1 or 2)
                        --p4s2CurtainOrder[slot];
                    p4s2CurtainOrdered = null;
                }
            }
            else
            {
                ++p4s2CurtainNumCasts;
            }
        }
    }

    private void P4S2Icon(BozjaActor actor, uint icon)
    {
        if (EwSavHas("WreathOfThorns2"))
        {
            var slot = PartySlot(actor.Actor.Id);
            if (slot is >= 0 and < 64)
            {
                p4s2Wreath2Icons[slot] = icon;
                P4S2Wreath2TryAssign(slot, actor);
            }
        }
        if (EwSavHas("WreathOfThorns4"))
        {
            var slot = PartySlot(actor.Actor.Id);
            if (slot is >= 0 and < 64)
                p4s2Wreath4Icons[slot] = icon;
        }
    }

    private void P4S2Tether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        bool Match(string name) => EwSavHas(name) && (onlyRule == null || onlyRule.Component == name);
        if (!cancel)
        {
            if (Match("WreathOfThorns1") && source.Actor.Oid == 0x233Cu && tether.Id == 173u)
                p4s2Wreath1Helpers.Add(source);

            if (Match("WreathOfThorns2"))
            {
                if (source.Actor.Oid == 0x233Cu && tether.Id == 173u)
                    p4s2Wreath2Helpers.Add(source);
                else if (source.Actor.Kind == 1)
                {
                    var slot = PartySlot(source.Actor.Id);
                    if (slot is >= 0 and < 64)
                        P4S2Wreath2TryAssign(slot, source, tether.Target);
                }
            }

            if (Match("WreathOfThorns3") && source.Actor.Oid == 0x233Cu && tether.Id == 173u)
                p4s2Wreath3Helpers.Add(source);

            if (Match("WreathOfThorns4") && source.Actor.Oid == 0x233Cu)
            {
                var slot = PartySlot(tether.Target);
                if (slot is >= 0 and < 64)
                {
                    p4s2Wreath4TetherSource[slot] = source;
                    ++p4s2Wreath4ActiveTethers;
                }
            }

            if (Match("WreathOfThorns5") && source.Actor.Oid == 0x233Cu)
                p4s2Wreath5TowersOrder.Add(source);
        }
        else
        {
            if (Match("WreathOfThorns4") && source.Actor.Oid == 0x233Cu)
            {
                var slot = PartySlot(tether.Target);
                if (slot is >= 0 and < 64)
                {
                    p4s2Wreath4TetherSource[slot] = null;
                    --p4s2Wreath4ActiveTethers;
                }
            }
        }
    }

    private void P4S2Wreath2TryAssign(int slot, BozjaActor actor, ulong explicitTargetId = 0ul)
    {
        var tid = explicitTargetId != 0ul ? explicitTargetId : actor.ObservedTether.Target;
        if (p4s2Wreath2Icons[slot] == 0u || tid == 0ul) return;
        var partner = Actors.GetValueOrDefault(tid);
        if (partner == null) return;
        if (p4s2Wreath2Icons[slot] == 301u)
            p4s2Wreath2DarkTH = (actor, partner);
        else if (p4s2Wreath2Icons[slot] == 303u)
        {
            if (EwSavRole(actor) is 1 or 2) p4s2Wreath2FireTH = (actor, partner);
            else p4s2Wreath2FireDD = (actor, partner);
        }
    }

    private static bool P4S2Wreath2IsTower(Vector3 pos) => pos.X < 90f
        ? pos.Z > 100f
        : pos.Z < 90f
        ? pos.X < 100f
        : pos.X > 110f ? pos.Z < 100f : pos.Z > 110f && pos.X > 100f;

    private static bool P4S2Wreath2IsAOE(Vector3 pos) => pos.X < 90f
        ? pos.Z < 100f
        : pos.Z < 90f
        ? pos.X > 100f
        : pos.X > 110f ? pos.Z > 100f : pos.Z > 110f && pos.X < 100f;

    private Vector3 P4S2RotateCW(Vector3 pos, float angleRad, float radius)
    {
        var dir = SbExAngleFromDirection(pos.X - Center.X, pos.Z - Center.Z) - angleRad;
        var (s, c) = Math.SinCos(dir);
        return new(Center.X + radius * (float)s, 0f, Center.Z + radius * (float)c);
    }

    private BozjaActor? P4S2Wreath4DetermineTower(BozjaActor source)
    {
        var pos = P4S2RotateCW(source.Actor.Position, 45f * MathConstants.DegToRad, 18f);
        return p4s2Wreath4TetherSource.FirstOrDefault(x => x != null && SbExInCircle(x.Actor.Position, pos, 4f));
    }

    private BozjaActor? P4S2Wreath4NextAOE()
    {
        var nextIndex = Math.Max(0, 4 - p4s2Wreath4ActiveTethers);
        return p4s2Wreath4DarkOrder != null && nextIndex < p4s2Wreath4DarkOrder.Count ? p4s2Wreath4DarkOrder[nextIndex] : null;
    }

    private bool StartP4S2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component == "DemigodDouble" && spell.ActionId == 28280u)
        {
            p4s2DemigodDouble.Source = actor;
            p4s2DemigodDouble.Target = Actors.GetValueOrDefault(spell.TargetId);
            p4s2DemigodDouble.Activation = Activation(actor);
            return true;
        }
        if (rule.Component == "HellsSting" && spell.ActionId == 27168u)
        {
            p4s2HellsStingDirs.Add(actor.Actor.Rotation);
            return true;
        }
        return false;
    }

    private bool FinishP4S2(BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DemigodDouble":
                if (spell.ActionId == 28280u)
                    p4s2DemigodDouble.Source = p4s2DemigodDouble.Target = null;
                return true;
            case "HellsSting":
                if (spell.ActionId is 27168u or 27169u)
                    ++p4s2HellsStingNumCasts;
                return true;
            case "WreathOfThorns1":
                if (p4s2Wreath1State == 0 && spell.ActionId == 27149u) p4s2Wreath1State = 1;
                else if (p4s2Wreath1State == 1 && spell.ActionId == 27150u) p4s2Wreath1State = 2;
                else if (p4s2Wreath1State == 2 && spell.ActionId == 27149u) p4s2Wreath1State = 3;
                return true;
            case "WreathOfThorns2":
                if (p4s2Wreath2State == 0 && spell.ActionId == 27177u) p4s2Wreath2State = 1;
                else if (p4s2Wreath2State == 1 && spell.ActionId == 27149u && ++p4s2Wreath2NumAoeCasts >= 2) p4s2Wreath2State = 2;
                else if (p4s2Wreath2State == 2 && spell.ActionId == 27149u && ++p4s2Wreath2NumAoeCasts >= 4) p4s2Wreath2State = 3;
                return true;
            case "WreathOfThorns3":
                if (p4s2Wreath3State == 0 && spell.ActionId == 27150u) p4s2Wreath3State = 1;
                else if (p4s2Wreath3State == 1 && spell.ActionId == 27152u) p4s2Wreath3State = 2;
                else if (p4s2Wreath3State == 2 && spell.ActionId == 27150u) p4s2Wreath3State = 3;
                return true;
            case "WreathOfThorns4":
                if (spell.ActionId == 27150u) ++p4s2Wreath4DoneTowers;
                return true;
            default:
                return false;
        }
    }

    private void P4S2Effect(uint action, ulong target)
    {
        if (action == 28280u && EwSavHas("DemigodDouble")) ++p4s2DemigodDouble.NumCasts;
        if (action == 28279u && EwSavHas("HeartStake")) ++p4s2HeartStakeNumCasts;
        if (action is 27176u or 28123u && EwSavHas("NearFarSight")) p4s2NearFarState = 2;
        if (EwSavHas("WreathOfThorns3"))
        {
            if (action == 27171u)
            {
                ++p4s2Wreath3NumJumps;
                p4s2Wreath3JumpTarget = Actors.GetValueOrDefault(target);
            }
            else if (action is 28276u or 27172u)
            {
                ++p4s2Wreath3NumCones;
            }
        }
        if (EwSavHas("WreathOfThorns5"))
        {
            if (action == 27164u) p4s2Wreath5PlayersOrder.Add(target);
            else if (action == 27150u) ++p4s2Wreath5CastsDone;
        }
    }

    private IEnumerable<BozjaAoe> P4S2Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DemigodDouble":
                foreach (var a in DtSavSharedTbVisible(viewer, rule, p4s2DemigodDouble, 6f))
                    yield return a;
                yield break;
            case "HellsSting":
                if (p4s2HellsStingNumCasts >= p4s2HellsStingDirs.Count * 2 || Primary == null) yield break;
                {
                    var second = p4s2HellsStingNumCasts >= p4s2HellsStingDirs.Count;
                    foreach (var d in p4s2HellsStingDirs)
                        yield return new(SbExMakeCast(rule, Primary, P4S2HellsStingCone, Primary.Actor.Position, second ? d + 22.5f * MathConstants.DegToRad : d, default), true);
                    yield break;
                }
            case "WreathOfThorns1":
                if (p4s2Wreath1State is 0 or 2)
                    foreach (var h in p4s2Wreath1State == 0 ? p4s2Wreath1Helpers.Take(2) : p4s2Wreath1Helpers.Skip(10))
                        yield return new(SbExMakeCast(rule, h, P4S2WreathAoeCircle, h.Actor.Position, 0f, default), true);
                yield break;
            case "WreathOfThorns2":
                if (p4s2Wreath2State != 3)
                    foreach (var h in (p4s2Wreath2State == 2 ? p4s2Wreath2Helpers.Skip(4) : p4s2Wreath2Helpers.Take(4)).Where(x => P4S2Wreath2IsAOE(x.Actor.Position)))
                        yield return new(SbExMakeCast(rule, h, P4S2WreathAoeCircle, h.Actor.Position, 0f, default), true);
                yield break;
            case "WreathOfThorns3":
                if (p4s2Wreath3ConeTargets != 0ul && Primary != null)
                    foreach (var (i, player) in SbExLivingParty())
                        if ((p4s2Wreath3ConeTargets & (1ul << i)) != 0ul)
                        {
                            var rot = SbExAngleFromDirection(player.Actor.Position.X - Primary.Actor.Position.X, player.Actor.Position.Z - Primary.Actor.Position.Z);
                            yield return new(SbExMakeCast(rule, Primary, P4S2Act3Cone, Primary.Actor.Position, rot, default), true);
                        }
                yield break;
            case "WreathOfThorns4":
                if (p4s2Wreath4DoneTowers >= 4 && P4S2Wreath4NextAOE() is { } nextAoe)
                    yield return new(SbExMakeCast(rule, nextAoe, P4S2WreathAoeCircle, nextAoe.Actor.Position, 0f, default), true);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P4S2Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        if (slot < 0) yield break;

        switch (rule.Component)
        {
            case "DemigodDouble":
                foreach (var h in DtSavSharedTbHints(viewer, p4s2DemigodDouble, 6f))
                    yield return h;
                yield break;
            case "NearFarSight":
                if (p4s2NearFarTargets == 0ul) yield break;
                {
                    var isTarget = (p4s2NearFarTargets & (1ul << slot)) != 0ul;
                    var shouldBeTarget = EwSavRole(viewer) == 1;
                    var isFailing = isTarget != shouldBeTarget;
                    var shouldBeNear = p4s2NearFarState == 0 ? shouldBeTarget : !shouldBeTarget;
                    yield return new(shouldBeNear ? "Stay near boss" : "Stay on max melee", isFailing);
                    if ((p4s2NearFarInAoe & (1ul << slot)) != 0ul)
                        yield return new("GTFO from tanks!", true);
                    yield break;
                }
            case "HellsSting":
                if (p4s2HellsStingNumCasts >= p4s2HellsStingDirs.Count * 2 || Primary == null) yield break;
                {
                    var second = p4s2HellsStingNumCasts >= p4s2HellsStingDirs.Count;
                    var hit = p4s2HellsStingDirs.Any(d => P4S2InConeDirection(viewer.Actor.Position, Primary.Actor.Position, second ? d + 22.5f * MathConstants.DegToRad : d, 15f * MathConstants.DegToRad));
                    if (hit)
                        yield return new("GTFO from cone!", true);
                    yield break;
                }
            case "WreathOfThorns1":
                if (p4s2Wreath1State == 0)
                {
                    if (p4s2Wreath1Helpers.Take(2).Any(h => SbExInCircle(viewer.Actor.Position, h.Actor.Position, 20f)))
                        yield return new("GTFO from AOE!", true);
                }
                else if (p4s2Wreath1State == 1)
                {
                    var soaked = p4s2Wreath1Helpers.Skip(2).Take(8).FirstOrDefault(h => SbExInCircle(viewer.Actor.Position, h.Actor.Position, 4f));
                    if (soaked == null)
                        yield return new("Soak the tower!", true);
                    else if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(x.Actor.Actor.Position, soaked.Actor.Position, 4f)))
                        yield return new("Multiple soakers for the tower!", true);
                }
                else if (p4s2Wreath1State == 2)
                {
                    if (p4s2Wreath1Helpers.Skip(10).Any(h => SbExInCircle(viewer.Actor.Position, h.Actor.Position, 20f)))
                        yield return new("GTFO from AOE!", true);
                }
                yield break;
            case "WreathOfThorns2":
                {
                    var isSoaker = ReferenceEquals(viewer, p4s2Wreath2DarkTH.Source) || ReferenceEquals(viewer, p4s2Wreath2DarkTH.Target);
                    if (p4s2Wreath2State == 0)
                    {
                        if (!isSoaker)
                            yield return new("Stay in center", false);
                        else if (p4s2Wreath2DarkTH.Source!.ObservedTether.Id != 0u)
                            yield return new("Break tether!", true);
                    }
                    else
                    {
                        var curFire = p4s2Wreath2FireTH.Source?.ObservedTether.Id != 0u ? p4s2Wreath2FireTH
                            : p4s2Wreath2FireDD.Source?.ObservedTether.Id != 0u ? p4s2Wreath2FireDD
                            : (Source: (BozjaActor?)null, Target: (BozjaActor?)null);
                        var inCurFire = ReferenceEquals(viewer, curFire.Source) || ReferenceEquals(viewer, curFire.Target);
                        if (inCurFire)
                            yield return new("Break tether!", true);
                        else if (curFire.Source != null && !isSoaker)
                        {
                            var near = SbExInCircle(viewer.Actor.Position, curFire.Source.Actor.Position, 6f)
                                || SbExInCircle(viewer.Actor.Position, curFire.Target!.Actor.Position, 6f);
                            yield return new("Stack with breaking tether!", !near);
                        }

                        if (p4s2Wreath2State != 3)
                        {
                            var rel = (p4s2Wreath2State == 1 ? p4s2Wreath2Helpers.Take(4) : p4s2Wreath2Helpers.Skip(4)).ToArray();
                            if (rel.Any(h => P4S2Wreath2IsAOE(h.Actor.Position) && SbExInCircle(viewer.Actor.Position, h.Actor.Position, 20f)))
                                yield return new("GTFO from AOE!", true);

                            var soaked = rel.FirstOrDefault(h => P4S2Wreath2IsTower(h.Actor.Position) && SbExInCircle(viewer.Actor.Position, h.Actor.Position, 4f));
                            if (isSoaker)
                                yield return new("Soak the tower!", soaked == null);
                            else if (soaked != null)
                                yield return new("GTFO from tower!", true);
                        }
                    }
                    yield break;
                }
            case "WreathOfThorns3":
                if (p4s2Wreath3State != 3)
                {
                    var role = EwSavRole(viewer);
                    var shouldSoak = p4s2Wreath3State == 0 ? role is 4 or 2 : role is 3 or 1;
                    var towers = p4s2Wreath3State == 0 ? p4s2Wreath3Helpers.Take(4) : p4s2Wreath3Helpers.Skip(5);
                    var soaked = towers.FirstOrDefault(h => SbExInCircle(viewer.Actor.Position, h.Actor.Position, 4f));
                    if (shouldSoak)
                        yield return new("Soak the tower!", soaked == null);
                    else if (soaked != null)
                        yield return new("GTFO from tower!", true);
                }
                if ((p4s2Wreath3PlayersInAoe & (1ul << slot)) != 0ul)
                    yield return new("GTFO from aoe!", true);
                if (p4s2Wreath3NumCones == p4s2Wreath3NumJumps && ReferenceEquals(viewer, p4s2Wreath3JumpTarget) && p4s2Wreath3PlayersInAoe != 0ul)
                    yield return new("GTFO from raid!", true);
                if (p4s2Wreath3NumCones != p4s2Wreath3NumJumps && ReferenceEquals(viewer, p4s2Wreath3JumpTarget) && (p4s2Wreath3ConeTargets & (1ul << slot)) != 0ul)
                    yield return new("GTFO from boss!", true);
                yield break;
            case "WreathOfThorns4":
                if (!p4s2Wreath4ReadyToBreak) yield break;
                if (p4s2Wreath4DoneTowers < 4)
                {
                    if (p4s2Wreath4Icons[slot] == 300u)
                    {
                        yield return new("Break tether!", true);
                        if (SbExLivingParty().Any(x => x.Slot != slot && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 10f)))
                            yield return new("GTFO from others!", true);
                    }
                    else if (p4s2Wreath4Icons[slot] == 301u)
                    {
                        var soaked = false;
                        for (var i = 0; i < 64; ++i)
                            if (p4s2Wreath4Icons[i] == 300u && p4s2Wreath4TetherSource[i] is { } src && SbExInCircle(viewer.Actor.Position, src.Actor.Position, 4f))
                            {
                                soaked = true;
                                break;
                            }
                        yield return new("Soak the tower!", !soaked);
                    }
                }
                else if (P4S2Wreath4NextAOE() is { } nextAoe)
                {
                    if (nextAoe.ObservedTether.Target == viewer.Actor.Id)
                        yield return new("Break tether!", true);
                    if (SbExInCircle(viewer.Actor.Position, nextAoe.Actor.Position, 20f))
                        yield return new("GTFO from AOE!", true);
                }
                yield break;
            case "WreathOfThorns5":
                {
                    var order = p4s2Wreath5PlayersOrder.IndexOf(viewer.Actor.Id);
                    if (order >= 0)
                    {
                        yield return new($"Order: {order + 1}", false);
                        if (order >= p4s2Wreath5CastsDone && order < p4s2Wreath5TowersOrder.Count)
                            yield return new("Soak tower!", !SbExInCircle(viewer.Actor.Position, p4s2Wreath5TowersOrder[order].Actor.Position, 4f));
                    }
                    if (p4s2Wreath5PlayersOrder.Count < 8)
                        yield return new("Spread!", SbExLivingParty().Any(x => x.Slot != slot && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 5f)));
                    yield break;
                }
            case "CurtainCall":
                if (p4s2CurtainOrder[slot] > p4s2CurtainNumCasts)
                {
                    var relOrder = p4s2CurtainOrder[slot] - p4s2CurtainNumCasts;
                    yield return new($"Tether break order: {relOrder}", relOrder == 1);
                }
                yield break;
        }
    }

    private IEnumerable<string> P4S2GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "WreathOfThorns4":
                if (p4s2Wreath4DarkOrder != null && p4s2Wreath4ActiveTethers > 0)
                {
                    var skip = 4 - Math.Min(p4s2Wreath4ActiveTethers, 4);
                    yield return $"Dark order: {string.Join(" -> ", p4s2Wreath4DarkOrder.Skip(skip).Select(src => Actors.GetValueOrDefault(src.ObservedTether.Target)?.Actor.Name ?? "???"))}";
                }
                yield break;
            case "WreathOfThorns5":
                yield return $"Order: {string.Join(" -> ", p4s2Wreath5PlayersOrder.Skip(p4s2Wreath5CastsDone).Select(id => Actors.GetValueOrDefault(id)?.Actor.Name ?? "???"))}";
                yield break;
            case "CurtainCall":
                if (p4s2CurtainOrdered != null)
                    yield return $"Order: {string.Join(" -> ", p4s2CurtainOrdered.Skip(p4s2CurtainNumCasts).Select(p => { var st = p.Statuses.OfType<ReplayStatus>().FirstOrDefault(s => s.Id == 2804u); var rem = st != null ? (st.ExpiresAt - Now).TotalSeconds : 0d; return $"{p.Actor.Name} ({rem:f1}s)"; }))}";
                yield break;
        }
    }

    private IEnumerable<BozjaZone> P4S2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "DemigodDouble")
            foreach (var z in DtSavSharedTbNavigation(viewer, rule, p4s2DemigodDouble, 6f, "p4s2/dd"))
                yield return z;
    }

    private IEnumerable<BozjaDamage> P4S2Damage(BozjaRule rule)
    {
        if (rule.Component == "DemigodDouble")
            foreach (var d in DtSavSharedTbDamage(p4s2DemigodDouble))
                yield return d;
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P4S2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "DemigodDouble":
                foreach (var (cast, safe) in DtSavSharedTbOutlines(viewer, rule, p4s2DemigodDouble, 6f))
                    yield return (cast, safe, false);
                yield break;
            case "NearFarSight":
                foreach (var (i, player) in SbExLivingParty())
                    if ((p4s2NearFarTargets & (1ul << i)) != 0ul)
                        yield return (SbExMakeCast(rule, player, P4S1Circle5, player.Actor.Position, 0f, default), false, true);
                yield break;
            case "WreathOfThorns1":
                if (p4s2Wreath1State == 1)
                    foreach (var t in p4s2Wreath1Helpers.Skip(2).Take(8))
                        yield return (SbExMakeCast(rule, t, P4S2WreathTowerCircle, t.Actor.Position, 0f, default), true, false);
                yield break;
            case "WreathOfThorns2":
                {
                    var isSoaker = ReferenceEquals(viewer, p4s2Wreath2DarkTH.Source) || ReferenceEquals(viewer, p4s2Wreath2DarkTH.Target);
                    if (isSoaker && p4s2Wreath2State != 3)
                        foreach (var t in (p4s2Wreath2State == 2 ? p4s2Wreath2Helpers.Skip(4) : p4s2Wreath2Helpers.Take(4)).Where(h => P4S2Wreath2IsTower(h.Actor.Position)))
                            yield return (SbExMakeCast(rule, t, P4S2WreathTowerCircle, t.Actor.Position, 0f, default), p4s2Wreath2State != 0, false);
                    if (p4s2Wreath2State != 0)
                    {
                        var curFire = p4s2Wreath2FireTH.Source?.ObservedTether.Id != 0u ? p4s2Wreath2FireTH
                            : p4s2Wreath2FireDD.Source?.ObservedTether.Id != 0u ? p4s2Wreath2FireDD
                            : default;
                        if (curFire.Source != null)
                        {
                            yield return (SbExMakeCast(rule, curFire.Source, P4S1Circle6, curFire.Source.Actor.Position, 0f, default), !isSoaker, false);
                            yield return (SbExMakeCast(rule, curFire.Target!, P4S1Circle6, curFire.Target!.Actor.Position, 0f, default), !isSoaker, false);
                        }
                    }
                    yield break;
                }
            case "WreathOfThorns3":
                if (p4s2Wreath3State != 3)
                    foreach (var t in p4s2Wreath3State == 0 ? p4s2Wreath3Helpers.Take(4) : p4s2Wreath3Helpers.Skip(5))
                        yield return (SbExMakeCast(rule, t, P4S2WreathTowerCircle, t.Actor.Position, 0f, default), true, false);
                if (p4s2Wreath3NumCones == p4s2Wreath3NumJumps && p4s2Wreath3JumpTarget != null)
                    yield return (SbExMakeCast(rule, p4s2Wreath3JumpTarget, P4S2Circle10, p4s2Wreath3JumpTarget.Actor.Position, 0f, default), false, true);
                yield break;
            case "WreathOfThorns4":
                if (slot >= 0 && p4s2Wreath4TetherSource[slot] is { } pcSrc && p4s2Wreath4DoneTowers < 4)
                {
                    if (p4s2Wreath4Icons[slot] == 300u)
                    {
                        yield return (SbExMakeCast(rule, viewer, P4S2Circle10, viewer.Actor.Position, 0f, default), false, true);
                        yield return (SbExMakeCast(rule, pcSrc, P4S2Circle1, P4S2RotateCW(pcSrc.Actor.Position, 3f * 45f * MathConstants.DegToRad, 18f), 0f, default), true, false);
                    }
                    else
                    {
                        for (var i = 0; i < 64; ++i)
                            if (p4s2Wreath4Icons[i] == 300u && Party.FirstOrDefault(m => m.Slot == i) is { } pm && Actors.TryGetValue(pm.EntityId, out var pl) && !pl.Destroyed)
                                yield return (SbExMakeCast(rule, pl, P4S2Circle10, pl.Actor.Position, 0f, default), false, true);
                        if (P4S2Wreath4DetermineTower(pcSrc) is { } tower)
                            yield return (SbExMakeCast(rule, tower, P4S2WreathTowerCircle, tower.Actor.Position, 0f, default), true, false);
                    }
                }
                yield break;
            case "WreathOfThorns5":
                {
                    var order = p4s2Wreath5PlayersOrder.IndexOf(viewer.Actor.Id);
                    if (order >= p4s2Wreath5CastsDone && order < p4s2Wreath5TowersOrder.Count)
                        yield return (SbExMakeCast(rule, p4s2Wreath5TowersOrder[order], P4S2WreathTowerCircle, p4s2Wreath5TowersOrder[order].Actor.Position, 0f, default), true, false);
                    if (p4s2Wreath5PlayersOrder.Count < 8)
                        yield return (SbExMakeCast(rule, viewer, P4S1Circle5, viewer.Actor.Position, 0f, default), false, true);
                    yield break;
                }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P4S2ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "WreathOfThorns2":
                if (slot < 0) yield break;
                {
                    var partner = viewer.ObservedTether.Target != 0ul
                        ? Actors.GetValueOrDefault(viewer.ObservedTether.Target)
                        : SbExLivingParty().Select(x => x.Actor).FirstOrDefault(p => p.ObservedTether.Target == viewer.Actor.Id);
                    if (partner != null)
                    {
                        var safe = p4s2Wreath2Icons[slot] == 302u;
                        yield return (viewer.Actor.Position, partner.Actor.Position, safe, !safe);
                    }
                    yield break;
                }
            case "WreathOfThorns4":
                if (slot >= 0 && p4s2Wreath4TetherSource[slot] is { } src)
                    yield return (viewer.Actor.Position, src.Actor.Position, p4s2Wreath4Icons[slot] == 300u, p4s2Wreath4Icons[slot] != 300u);
                yield break;
            case "WreathOfThorns5":
                if (Actors.GetValueOrDefault(viewer.ObservedTether.Target) is { Destroyed: false } w5Target)
                    yield return (viewer.Actor.Position, w5Target.Actor.Position, viewer.ObservedTether.Id != 173u, viewer.ObservedTether.Id == 173u);
                yield break;
            case "CurtainCall":
                if (Actors.GetValueOrDefault(viewer.ObservedTether.Target) is { Destroyed: false } ccTarget)
                    yield return (viewer.Actor.Position, ccTarget.Actor.Position, viewer.ObservedTether.Id != 173u, viewer.ObservedTether.Id == 173u);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P4S2ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "DemigodDouble":
                foreach (var ip in DtSavSharedTbImportantPlayers(p4s2DemigodDouble))
                    yield return ip;
                yield break;
            case "NearFarSight":
                foreach (var (i, player) in SbExLivingParty())
                    if ((p4s2NearFarTargets & (1ul << i)) != 0ul)
                        yield return (player, true, null);
                    else
                        yield return (player, false, (p4s2NearFarInAoe & (1ul << i)) != 0ul ? true : (bool?)null);
                yield break;
            case "WreathOfThorns1":
                if (p4s2Wreath1State == 1)
                    foreach (var (_, player) in SbExLivingParty())
                        yield return (player, false, null);
                yield break;
            case "WreathOfThorns2":
                foreach (var (_, player) in SbExLivingParty())
                    if (!ReferenceEquals(player, viewer))
                        yield return (player, false, null);
                yield break;
            case "WreathOfThorns3":
                foreach (var (i, player) in SbExLivingParty())
                    yield return (player, false, (p4s2Wreath3PlayersInAoe & (1ul << i)) != 0ul ? true : (bool?)null);
                if (p4s2Wreath3NumCones != p4s2Wreath3NumJumps)
                {
                    foreach (var (i, player) in SbExLivingParty())
                        if ((p4s2Wreath3ConeTargets & (1ul << i)) != 0ul)
                            yield return (player, true, null);
                    if (p4s2Wreath3JumpTarget != null)
                        yield return (p4s2Wreath3JumpTarget, false, true);
                }
                else if (p4s2Wreath3JumpTarget != null)
                {
                    yield return (p4s2Wreath3JumpTarget, true, null);
                }
                yield break;
            case "WreathOfThorns4":
                foreach (var (i, player) in SbExLivingParty())
                    if (!ReferenceEquals(player, viewer))
                    {
                        var icon = p4s2Wreath4Icons[i];
                        var nextBreaking = p4s2Wreath4DoneTowers < 4 ? icon == 300u : (icon == 301u && P4S2Wreath4NextAOE()?.ObservedTether.Target == player.Actor.Id);
                        yield return (player, nextBreaking, null);
                    }
                yield break;
            case "WreathOfThorns5":
                if (p4s2Wreath5PlayersOrder.Count < 8)
                    foreach (var (_, player) in SbExLivingParty())
                        if (!ReferenceEquals(player, viewer))
                            yield return (player, false, SbExInCircle(player.Actor.Position, viewer.Actor.Position, 5f) ? true : (bool?)null);
                yield break;
            case "CurtainCall":
                foreach (var (i, player) in SbExLivingParty())
                    if (!ReferenceEquals(player, viewer))
                        yield return (player, p4s2CurtainOrder[i] == p4s2CurtainNumCasts + 1, null);
                yield break;
        }
    }
}
