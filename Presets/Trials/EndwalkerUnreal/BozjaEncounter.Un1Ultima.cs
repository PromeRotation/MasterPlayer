using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly CircleTemplate Un1CleaveShape = new(2f);
    private static readonly FanTemplate Un1DiffractiveShape = new(12f, 120f * MathConstants.DegToRad);
    private static readonly RayRectangleTemplate Un1AssaultCannonShape = RayRectangleTemplate.Symmetric(2f, 45f);
    private static readonly RayRectangleTemplate Un1MagitekRayShape = RayRectangleTemplate.Symmetric(6f, 40f);
    private static readonly FanTemplate Un1MistralSongShape = new(20f, 150f * MathConstants.DegToRad);
    private static readonly DonutTemplate Un1EotsShape = new(13f, 25f);
    private static readonly CircleTemplate Un1GeocrushShape = new(18f);
    private static readonly CircleTemplate Un1RadiantPlumeShape = new(8f);
    private static readonly CircleTemplate Un1WeightOfLandShape = new(6f);
    private static readonly CircleTemplate Un1EruptionShape = new(8f);
    private static readonly RayRectangleTemplate Un1CrimsonCycloneShape = RayRectangleTemplate.Symmetric(12f, 38f);

    private readonly int[] un1TankStacks = new int[64];
    private readonly HashSet<ulong> un1OrbsSharedExploded = [];
    private readonly HashSet<ulong> un1OrbsKitedExploded = [];
    private readonly List<ulong> un1OrbKiters = [];
    private float? un1MagitekOffset;
    private DateTime un1MagitekActivation;

    private bool un1VulcanBurstImminent;
    private BozjaActor? un1MistralSong;
    private BozjaActor? un1Eots;
    private BozjaActor? un1Geocrush;

    private readonly List<(BozjaActor Caster, CircleTemplate Shape, Vector3 Origin, DateTime Activation)> un1SimpleAoes = [];
    private readonly List<(BozjaActor Caster, DateTime Activation)> un1CrimsonCyclone = [];

    private void ClearUn1()
    {
        Array.Clear(un1TankStacks);
        un1OrbsSharedExploded.Clear();
        un1OrbsKitedExploded.Clear();
        un1OrbKiters.Clear();
        un1MagitekOffset = null;
        un1MagitekActivation = default;
        un1VulcanBurstImminent = false;
        un1MistralSong = null;
        un1Eots = null;
        un1Geocrush = null;
        un1SimpleAoes.Clear();
        un1CrimsonCyclone.Clear();
    }

    private void ClearUn1Rule(string name)
    {
        switch (name)
        {
            case "Mechanics":
                Array.Clear(un1TankStacks);
                un1OrbsSharedExploded.Clear();
                un1OrbsKitedExploded.Clear();
                un1OrbKiters.Clear();
                un1MagitekOffset = null;
                un1MagitekActivation = default;
                break;
            case "Garuda":
                un1VulcanBurstImminent = false;
                un1MistralSong = null;
                un1Eots = null;
                un1Geocrush = null;
                break;
            case "TitanIfrit":
                un1SimpleAoes.Clear();
                un1CrimsonCyclone.Clear();
                break;
        }
    }

    private void ReplayUn1Rule(BozjaRule rule)
    {
        if (rule.Component == "Mechanics")
        {
            foreach (var actor in Actors.Values)
            {
                if (!actor.Destroyed && actor.NativeNpc && actor.Cast is { } cast)
                {
                    float? ray = cast.ActionId switch
                    {
                        28402u => 0f,
                        28404u => 45f * MathConstants.DegToRad,
                        28403u => -45f * MathConstants.DegToRad,
                        _ => null,
                    };
                    if (ray != null)
                    {
                        un1MagitekOffset = ray.Value;
                        un1MagitekActivation = Activation(actor);
                    }
                }
            }
        }
        else if (rule.Component == "Garuda")
        {
            foreach (var actor in Actors.Values)
            {
                if (actor.Destroyed || !actor.NativeNpc || actor.Cast is not { } cast) continue;
                switch (cast.ActionId)
                {
                    case 28412u: un1MistralSong = actor; un1VulcanBurstImminent = true; break;
                    case 28414u: un1Eots = actor; break;
                    case 28415u: un1Geocrush = actor; break;
                }
            }
        }
        else if (rule.Component == "TitanIfrit")
        {
            foreach (var actor in Actors.Values)
            {
                if (actor.Destroyed || !actor.NativeNpc || actor.Cast is not { } cast) continue;
                switch (cast.ActionId)
                {
                    case 28416u: un1SimpleAoes.Add((actor, Un1RadiantPlumeShape, cast.Location with { Y = 0f }, Activation(actor))); break;
                    case 28417u: un1SimpleAoes.Add((actor, Un1WeightOfLandShape, cast.Location with { Y = 0f }, Activation(actor))); break;
                    case 28419u: un1SimpleAoes.Add((actor, Un1EruptionShape, cast.Location with { Y = 0f }, Activation(actor))); break;
                    case 28420u: un1CrimsonCyclone.Add((actor, Activation(actor))); break;
                }
            }
        }
    }

    private void UpdateUn1()
    {
        if (un1OrbKiters.Count > 0 && !Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x385Fu))
            un1OrbKiters.Clear();
    }

    private void Un1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if ((onlyRule == null || onlyRule.Component == "Mechanics") && status.Id == 369u)
        {
            var slot = SbExSlot(actor);
            if (slot >= 0)
                un1TankStacks[slot] = gain ? status.Param : 0;
        }
    }

    private bool StartUn1Rule(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "Mechanics":
            {
                float? ray = aid switch
                {
                    28402u => 0f,
                    28404u => 45f * MathConstants.DegToRad,
                    28403u => -45f * MathConstants.DegToRad,
                    _ => null,
                };
                if (ray != null)
                {
                    un1MagitekOffset = ray.Value;
                    un1MagitekActivation = Activation(actor);
                    return true;
                }
                return aid == 28421u;
            }
            case "Garuda":
                switch (aid)
                {
                    case 28412u: un1MistralSong = actor; un1VulcanBurstImminent = true; return true;
                    case 28414u: un1Eots = actor; return true;
                    case 28415u: un1Geocrush = actor; return true;
                }
                return false;
            case "TitanIfrit":
                switch (aid)
                {
                    case 28416u: un1SimpleAoes.Add((actor, Un1RadiantPlumeShape, cast.Location with { Y = 0f }, Activation(actor))); return true;
                    case 28417u: un1SimpleAoes.Add((actor, Un1WeightOfLandShape, cast.Location with { Y = 0f }, Activation(actor))); return true;
                    case 28419u: un1SimpleAoes.Add((actor, Un1EruptionShape, cast.Location with { Y = 0f }, Activation(actor))); return true;
                    case 28420u: un1CrimsonCyclone.Add((actor, Activation(actor))); return true;
                }
                return false;
        }
        return false;
    }

    private bool FinishUn1Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "Mechanics":
                if (aid is 28402u or 28403u or 28404u)
                {
                    un1MagitekOffset = null;
                    return true;
                }
                return aid == 28421u;
            case "Garuda":
                switch (aid)
                {
                    case 28412u: un1MistralSong = null; un1VulcanBurstImminent = false; return true;
                    case 28414u: un1Eots = null; return true;
                    case 28415u: un1Geocrush = null; return true;
                }
                return false;
            case "TitanIfrit":
                switch (aid)
                {
                    case 28416u:
                    case 28417u:
                    case 28419u:
                        un1SimpleAoes.RemoveAll(e => ReferenceEquals(e.Caster, actor));
                        return true;
                    case 28420u:
                        un1CrimsonCyclone.RemoveAll(e => ReferenceEquals(e.Caster, actor));
                        return true;
                }
                return false;
        }
        return false;
    }

    private void Un1Effect(BozjaActor caster, uint action, ulong target)
    {
        switch (action)
        {
            case 28407u: un1OrbsSharedExploded.Add(caster.Actor.Id); break;
            case 28405u: un1OrbsKitedExploded.Add(caster.Actor.Id); break;
            case 28423u: un1OrbKiters.Add(target); break;
            case 28413u: un1VulcanBurstImminent = false; break;
        }
    }

    private Vector3 Un1GarudaAdjPos(BozjaActor viewer)
    {
        var pos = viewer.Actor.Position with { Y = 0f };
        if (!un1VulcanBurstImminent || un1MistralSong == null)
            return pos;
        var origin = un1MistralSong.Actor.Position with { Y = 0f };
        var dx = pos.X - origin.X;
        var dz = pos.Z - origin.Z;
        var lenSq = dx * dx + dz * dz;
        if (lenSq <= 0f)
            return pos;
        var len = MathF.Sqrt(lenSq);
        var moved = new Vector3(pos.X + 30f * (dx / len), 0f, pos.Z + 30f * (dz / len));
        var mLenSq = moved.X * moved.X + moved.Z * moved.Z;
        if (mLenSq > 400f)
        {
            var scale = 20f / MathF.Sqrt(mLenSq);
            moved = new(moved.X * scale, 0f, moved.Z * scale);
        }
        return moved;
    }

    private IEnumerable<BozjaAoe> Un1Visible(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Mechanics":
                if (un1MagitekOffset != null && Primary != null)
                    yield return new(EwExMakeCast(rule, Primary, Un1MagitekRayShape,
                        Primary.Actor.Position with { Y = 0f }, Primary.Actor.Rotation + un1MagitekOffset.Value, un1MagitekActivation), false);
                foreach (var bit in Actors.Values)
                    if (!bit.Destroyed && bit.Actor.Oid == 0x3861u && bit.Actor.Cast != null)
                        yield return new(EwExMakeCast(rule, bit, Un1AssaultCannonShape,
                            bit.Actor.Position with { Y = 0f }, bit.Actor.Rotation, Activation(bit)), false);
                yield break;
            case "Garuda":
                if (un1MistralSong != null && un1MistralSong.Actor.Cast != null)
                    yield return new(EwExMakeCast(rule, un1MistralSong, Un1MistralSongShape,
                        un1MistralSong.Actor.Position with { Y = 0f }, un1MistralSong.Actor.Rotation, Activation(un1MistralSong)), false);
                if (un1Eots != null && un1Eots.Actor.Cast != null)
                    yield return new(EwExMakeCast(rule, un1Eots, Un1EotsShape,
                        un1Eots.Actor.Position with { Y = 0f }, un1Eots.Actor.Rotation, Activation(un1Eots)), false);
                if (un1Eots == null && un1Geocrush != null && un1Geocrush.Actor.Cast != null)
                    yield return new(EwExMakeCast(rule, un1Geocrush, Un1GeocrushShape,
                        un1Geocrush.Actor.Position with { Y = 0f }, un1Geocrush.Actor.Rotation, Activation(un1Geocrush)), false);
                yield break;
            case "TitanIfrit":
                foreach (var a in un1SimpleAoes)
                    yield return new(EwExMakeCast(rule, a.Caster, a.Shape, a.Origin, 0f, a.Activation), false);
                foreach (var c in un1CrimsonCyclone)
                    yield return new(EwExMakeCast(rule, c.Caster, Un1CrimsonCycloneShape,
                        c.Caster.Actor.Position with { Y = 0f }, c.Caster.Actor.Rotation, c.Activation), false);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> Un1Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Mechanics":
            {
                if (Primary == null) yield break;
                var slot = SbExSlot(viewer);
                var mtSlot = -1;
                BozjaActor? mt = null;
                foreach (var (ps, p) in SbExLivingParty(true))
                {
                    if (p.Actor.Id == Primary.Actor.TargetId)
                    {
                        mtSlot = ps;
                        mt = p;
                        break;
                    }
                }
                if (EwExTank(viewer))
                {
                    if (Primary.Actor.TargetId == viewer.Actor.Id)
                    {
                        if (slot >= 0 && un1TankStacks[slot] >= 4)
                            yield return new("Pass aggro to co-tank!", true);
                    }
                    else if (mtSlot >= 0 && un1TankStacks[mtSlot] >= 4)
                    {
                        yield return new("Taunt boss!", true);
                    }
                }
                if (slot != mtSlot && mt != null)
                {
                    var pPos = Primary.Actor.Position;
                    var mPos = mt.Actor.Position;
                    var ang = SbExAngleFromDirection(mPos.X - pPos.X, mPos.Z - pPos.Z);
                    if (SbExInCircle(viewer.Actor.Position, mPos, 2f)
                        || SbExConeCheck(viewer.Actor.Position, pPos, 12f, ang, 60f * MathConstants.DegToRad))
                        yield return new("GTFO from tank!", true);
                }
                if (un1MagitekOffset != null && EwUnRectCheck(viewer.Actor.Position, Primary.Actor.Position,
                    Primary.Actor.Rotation + un1MagitekOffset.Value, 40f, 0f, 3f))
                    yield return new("GTFO from ray aoe!", true);
                if (un1OrbKiters.Contains(viewer.Actor.Id))
                    yield return new("Kite the orb!", true);
                foreach (var bit in Actors.Values)
                {
                    if (!bit.Destroyed && bit.Actor.Oid == 0x3861u && bit.Actor.Cast != null
                        && EwUnRectCheck(viewer.Actor.Position, bit.Actor.Position, bit.Actor.Rotation, 45f, 0f, 1f))
                    {
                        yield return new("GTFO from bit aoe!", true);
                        break;
                    }
                }
                yield break;
            }
            case "Garuda":
            {
                if (un1MistralSong != null)
                {
                    var adj = Un1GarudaAdjPos(viewer);
                    if (SbExConeCheck(adj, un1MistralSong.Actor.Position, 20f, un1MistralSong.Actor.Rotation, 75f * MathConstants.DegToRad))
                        yield return new("GTFO from aoe!", true);
                }
                if (un1Eots != null)
                {
                    var dSq = DistanceSquared(viewer.Actor.Position, un1Eots.Actor.Position);
                    var inDonut = dSq >= 13f * 13f && dSq <= 25f * 25f;
                    yield return new("Stand near inner edge", inDonut);
                }
                else if (un1Geocrush != null && SbExInCircle(viewer.Actor.Position, un1Geocrush.Actor.Position, 18f))
                {
                    yield return new("Go to edge!", true);
                }
                yield break;
            }
            case "TitanIfrit":
                if (un1SimpleAoes.Any(e => SbExInCircle(viewer.Actor.Position, e.Origin, e.Shape.Radius))
                    || un1CrimsonCyclone.Any(a => EwUnRectCheck(viewer.Actor.Position, a.Caster.Actor.Position, a.Caster.Actor.Rotation, 38f, 0f, 6f)))
                    yield return new("GTFO from aoe!", true);
                yield break;
        }
    }

    private IEnumerable<string> Un1GlobalHints(BozjaRule rule)
    {
        if (rule.Component != "Phases" || Primary == null)
            return [];
        var ratio = Primary.Actor.MaxHp > 0 ? (float)Primary.Actor.Hp / Primary.Actor.MaxHp : 0f;
        var hint = ratio switch
        {
            > 0.8f => "Garuda -> 80% Titan",
            > 0.65f => "Titan -> 65% Ifrit",
            > 0.5f => "Ifrit -> 50% Boom1",
            > 0.4f => "Boom1 -> 40% Bits1",
            > 0.3f => "Bits1 -> 30% Boom2",
            > 0.25f => "Boom2 -> 25% Bits2",
            > 0.15f => "Bits2 -> 15% Boom3",
            _ => "Boom3 -> Enrage",
        };
        return [hint];
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Un1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "Mechanics" || Primary == null)
            yield break;
        var mt = Actors.GetValueOrDefault(Primary.Actor.TargetId);
        if (mt != null)
            yield return (EwExMakeCast(rule, Primary, Un1CleaveShape, mt.Actor.Position with { Y = 0f }, 0f, default), false);
        foreach (var orb in Actors.Values)
            if (!orb.Destroyed && orb.Actor.Oid == 0x3860u && !un1OrbsSharedExploded.Contains(orb.Actor.Id))
                yield return (EwExMakeCast(rule, orb, new CircleTemplate(8f), orb.Actor.Position with { Y = 0f }, 0f, default), true);
        foreach (var orb in Actors.Values)
            if (!orb.Destroyed && orb.Actor.Oid == 0x385Fu && !un1OrbsKitedExploded.Contains(orb.Actor.Id))
                yield return (EwExMakeCast(rule, orb, new CircleTemplate(6f), orb.Actor.Position with { Y = 0f }, 0f, default), false);
    }

    private IEnumerable<(Vector3 From, Vector3 To)> Un1Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "Garuda" || !un1VulcanBurstImminent || un1MistralSong == null)
            yield break;
        var from = viewer.Actor.Position with { Y = 0f };
        var to = Un1GarudaAdjPos(viewer);
        if (to != from)
            yield return (from, to);
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> Un1ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "Mechanics" || Primary == null)
            yield break;
        foreach (var (_, p) in SbExLivingParty(true))
        {
            if (ReferenceEquals(p, viewer)) continue;
            if (un1OrbKiters.Contains(p.Actor.Id))
                yield return (p, true, null);
            else if (p.Actor.Id == Primary.Actor.TargetId)
                yield return (p, false, null);
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Un1DrawEnemies()
    {
        foreach (var a in Actors.Values)
        {
            if (a.Destroyed || a.Actor.Dead) continue;
            if (a.Actor.Oid == 0x3860u && !un1OrbsSharedExploded.Contains(a.Actor.Id))
                yield return (a, false, true);
            else if (a.Actor.Oid == 0x385Fu && !un1OrbsKitedExploded.Contains(a.Actor.Id))
                yield return (a, false, true);
            else if (a.Actor.Oid == 0x3861u)
                yield return (a, false, true);
        }
    }
}
