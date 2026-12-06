using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCE115 => Definition.Key == "CE115CursedConcern";
    internal bool IsSanguineRecluse => Definition.Key == "FTB0SanguineRecluse";
    internal bool HasSanguineRecluseDrawing => IsSanguineRecluse && Primary != null && !Completed;

    private sealed class Ce115BuyingAoe(long generation, Vector3 origin, DateTime activation, GeometryTemplate shape)
    {
        internal long Generation { get; } = generation;
        internal Vector3 Origin { get; } = origin;
        internal DateTime Activation { get; } = activation;
        internal GeometryTemplate Shape { get; set; } = shape;
        internal bool SafeColor { get; set; }
        internal bool Inverted { get; set; }
    }

    private enum Ce115StayMoveKind { None, Stay, Move }
    private readonly record struct Ce115StayMoveState(Ce115StayMoveKind Requirement, DateTime Activation);

    private DateTime ce115Earthquake;
    private readonly List<BozjaCast> ce115Waterspouts = [];
    private readonly List<BozjaCast> ce115Hoards = [];
    private readonly List<BozjaCast> ce115CostOfLiving = [];
    private readonly Ce115StayMoveState[] ce115StayMove = new Ce115StayMoveState[64];
    private DateTime ce115MarchActivation;
    private ulong ce115MarchMask;
    private readonly (Vector3 Dropoff, int Required, int Current)[] ce115BuyingPlayers = new (Vector3, int, int)[64];
    private readonly List<Ce115BuyingAoe>?[] ce115BuyingAoes = new List<Ce115BuyingAoe>?[64];
    private BozjaCast? ftb0Cryptcall;
    private readonly List<BozjaActor> ftb0Doom = [];

    private void ClearCrescentSouthHornCleanup()
    {
        ce115Earthquake = default;
        ce115Waterspouts.Clear();
        ce115Hoards.Clear();
        ce115CostOfLiving.Clear();
        Array.Clear(ce115StayMove);
        ce115MarchActivation = default;
        ce115MarchMask = 0;
        Array.Clear(ce115BuyingPlayers);
        Array.Clear(ce115BuyingAoes);
        ftb0Cryptcall = null;
        ftb0Doom.Clear();
    }

    private void BeginCE115Rule(BozjaActor actor, BozjaRule rule)
    {
        if (rule.Component == "CostOfLiving")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
        if (rule.Component is "BuyersRemorseECFreeze" or "BuyersRemorseForcedMarch")
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) CrescentSouthHornStatus(actor, status, true);
        if (rule.Component == "WhatreYouBuying")
        {
            if (actor.ObservedTether.Target != 0) CE115Tether(actor, actor.ObservedTether);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) CrescentSouthHornStatus(actor, status, true);
        }
        if (actor.Cast != null) Start(actor, rule);
    }

    private void UpdateSanguineRecluseArena(BozjaActor? viewer)
    {
        if (!IsSanguineRecluse) return;
        var pos = (viewer?.Actor.Position ?? Primary?.Actor.Position ?? default) with { Y = 0 };
        if (Center != pos || Arena is not CircleGeometry c || MathF.Abs(c.Radius - 30f) > .01f)
        {
            Center = pos;
            Arena = new CircleGeometry(pos, 30f);
        }
    }

    private bool StartCrescentSouthHornCleanup(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCE115 && !IsSanguineRecluse) return false;
        var cast = actor.Cast!;
        if (IsCE115)
        {
            switch (rule.Component)
            {
                case "Earthquake":
                    if (cast.ActionId == 41528) ce115Earthquake = Activation(actor, 0.9f);
                    return true;
                case "Waterspout":
                    ce115Waterspouts.Add(new(++serial, rule, actor, cast.Location, cast.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                    return true;
                case "HoardWealth":
                    ce115Hoards.Add(new(++serial, rule, actor, cast.Location, cast.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                    return true;
                case "CostOfLiving":
                    ce115CostOfLiving.Add(new(++serial, rule, actor, cast.Location, 0, Activation(actor)));
                    return true;
                case "WhatreYouBuying":
                    if (cast.ActionId is 41515 or 43452)
                    {
                        var aoes = new List<Ce115BuyingAoe>(3);
                        var act = Now.AddSeconds(10d);
                        uint[] towerOids = [0x46E9, 0x46E8, 0x46EA];
                        foreach (var oid in towerOids)
                        {
                            var tower = Actors.Values.Where(a => a.Actor.Oid == oid).OrderBy(a => a.BirthOrder).FirstOrDefault();
                            if (tower != null)
                                aoes.Add(new(++serial, tower.Actor.Position, act, new CircleTemplate(7)));
                        }
                        for (var i = 0; i < 8; ++i)
                            ce115BuyingAoes[i] = aoes.Select(a => new Ce115BuyingAoe(++serial, a.Origin, a.Activation, a.Shape)).ToList();
                    }
                    return true;
                default:
                    return true;
            }
        }
        if (rule.Component == "Cryptcall")
        {
            if (cast.ActionId == 43264)
                ftb0Cryptcall = new(++serial, rule, actor, cast.Location,
                    cast.Rotation ?? actor.Actor.Rotation, Activation(actor, 3d));
            return true;
        }
        return false;
    }

    private bool FinishCrescentSouthHornCleanup(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsCE115 && !IsSanguineRecluse) return false;
        if (IsCE115)
        {
            switch (rule.Component)
            {
                case "Waterspout":
                    ce115Waterspouts.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                    return true;
                case "HoardWealth":
                    ce115Hoards.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                    return true;
                case "CostOfLiving":
                    ce115CostOfLiving.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                    return true;
                default:
                    return true;
            }
        }
        if (rule.Component == "Cryptcall")
        {
            if (spell.ActionId == 43265) ftb0Cryptcall = null;
            return true;
        }
        return false;
    }

    private void CrescentSouthHornEffect(BozjaActor caster, uint action)
    {
        if (!Active || !IsCE115) return;
        _ = caster;
        if (action == 41529) ce115Earthquake = default;
        if (action == 41516)
        {
            Array.Clear(ce115BuyingPlayers);
            Array.Clear(ce115BuyingAoes);
        }
    }

    private void CE115Tether(BozjaActor source, (uint Id, ulong Target) tether)
    {
        if (!Active || !IsCE115) return;
        var slot = ViewerSlot(source);
        if (slot is < 0 or > 7) return;
        var price = tether.Id switch
        {
            328 => 1,
            329 => 2,
            330 => 3,
            331 => 4,
            332 => 5,
            333 => 6,
            _ => 0,
        };
        if (price == 0 || !Actors.TryGetValue(tether.Target, out var target)) return;
        ce115BuyingPlayers[slot] = (target.Actor.Position, price, 0);
    }

    private void CE115Icon(BozjaActor actor, uint iconId)
    {
        if (!Active || !IsCE115 || iconId is not (503 or 504)) return;
        var slot = ViewerSlot(actor);
        if (slot is >= 0 and <= 7) ce115BuyingPlayers[slot] = default;
    }

    private void CrescentSouthHornStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!Active) return;
        if (IsSanguineRecluse)
        {
            if (status.Id != 3364) return;
            if (gain)
            {
                if (!ftb0Doom.Contains(actor)) ftb0Doom.Add(actor);
            }
            else
                ftb0Doom.Remove(actor);
            return;
        }
        var slot = ViewerSlot(actor);
        if (slot is < 0 or >= 64) return;
        if (!IsCE115) return;
        if (status.Id == 4342)
            ce115StayMove[slot] = gain ? new(Ce115StayMoveKind.Stay, status.ExpiresAt) : default;
        else if (status.Id == 4343)
            ce115StayMove[slot] = gain ? new(Ce115StayMoveKind.Move, status.ExpiresAt) : default;
        else if (status.Id == 4344)
        {
            if (gain)
            {
                ce115MarchActivation = status.ExpiresAt;
                ce115MarchMask |= 1UL << slot;
            }
            else
                ce115MarchMask &= ~(1UL << slot);
        }
        else if (gain && status.Id == 4376 && slot <= 7)
        {
            var coins = status.Param switch
            {
                0x29 => 1,
                0x2A => 2,
                0x2B => 4,
                0x2C => 2,
                0x2D => 3,
                0x2E => 4,
                0x2F => 5,
                0x30 => 6,
                0x31 => 8,
                _ => 0,
            };
            ref var pSlot = ref ce115BuyingPlayers[slot];
            pSlot.Current = coins;
            var delta = pSlot.Required - pSlot.Current;
            if (delta <= 0 && ce115BuyingAoes[slot] is { } playerAoes)
            {
                foreach (var aoe in playerAoes)
                    if (MathF.Abs(aoe.Origin.X - pSlot.Dropoff.X) <= 1f
                        && MathF.Abs(aoe.Origin.Z - pSlot.Dropoff.Z) <= 1f)
                    {
                        aoe.SafeColor = true;
                        aoe.Inverted = true;
                        aoe.Shape = new SanDoriaInvertedCircleTemplate(aoe.Origin, 7);
                        return;
                    }
            }
        }
    }

    internal (string Mode, DateTime Activation)? CE115SpecialMode(BozjaActor? viewer)
    {
        if (!Active || !IsCE115 || viewer == null) return null;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 64) return null;
        var state = ce115StayMove[slot];
        if (state.Activation == default) return null;
        return state.Requirement switch
        {
            Ce115StayMoveKind.Stay => ("Pyretic", state.Activation),
            Ce115StayMoveKind.Move => ("Freezing", state.Activation),
            _ => null,
        };
    }

    private IEnumerable<BozjaAoe> CrescentSouthHornVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (IsCE115)
        {
            if (rule.Component == "Waterspout")
            {
                var limit = Math.Min(8, ce115Waterspouts.Count);
                var dangerFirst = ce115Waterspouts.Count > 1;
                for (var i = 0; i < limit; ++i)
                    yield return new(ce115Waterspouts[i], Danger: dangerFirst && i == 0);
            }
            else if (rule.Component == "HoardWealth")
            {
                var limit = Math.Min(3, ce115Hoards.Count);
                for (var i = 0; i < limit; ++i)
                    yield return new(ce115Hoards[i], false);
            }
            else if (rule.Component == "WhatreYouBuying" && viewer != null)
            {
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and <= 7 && ce115BuyingPlayers[slot] != default
                    && ce115BuyingAoes[slot] is { } aoes)
                {
                    var shapeTemplate = new CircleTemplate(7);
                    foreach (var aoe in aoes)
                    {
                        var cast = new BozjaCast(aoe.Generation, rule, Primary!, aoe.Origin, 0, aoe.Activation)
                        {
                            ShapeOverride = shapeTemplate,
                        };
                        yield return new(cast, false, SafeColor: aoe.SafeColor);
                    }
                }
            }
            yield break;
        }
        if (IsSanguineRecluse && rule.Component == "Cryptcall" && ftb0Cryptcall != null)
            yield return new(ftb0Cryptcall, false);
    }

    private IEnumerable<BozjaZone> CrescentSouthHornNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsCE115 && !IsSanguineRecluse) yield break;
        if (IsSanguineRecluse)
        {
            if (rule.Component == "Cryptcall" && ftb0Cryptcall != null)
                yield return new($"ftb0/cryptcall/{ftb0Cryptcall.Generation}", rule.Component, ftb0Cryptcall.Activation,
                    ftb0Cryptcall.Shape, ftb0Cryptcall.Origin, ftb0Cryptcall.Rotation);
            yield break;
        }
        switch (rule.Component)
        {
            case "Waterspout":
            case "HoardWealth":
                foreach (var aoe in CrescentSouthHornVisible(viewer, rule))
                    yield return new($"ce115/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "CostOfLiving":
                if (ce115CostOfLiving.Count != 0)
                {
                    var c = ce115CostOfLiving[0];
                    var slot = ViewerSlot(viewer);
                    if (slot < 0 || !WindImmune(viewer, c.Activation))
                        yield return new($"ce115/costofliving/{c.Generation}", rule.Component, c.Activation,
                            new CrescentKnockbackTemplate(Center, c.Origin, 30f, 23f, []), c.Origin, 0);
                }
                break;
            case "BuyersRemorseForcedMarch":
            {
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and < 64 && (ce115MarchMask & (1UL << slot)) != 0)
                    yield return new("ce115/march/center", rule.Component, ce115MarchActivation,
                        new CircleTemplate(15), Center, 0);
                break;
            }
            case "WhatreYouBuying":
            {
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and <= 7 && ce115BuyingPlayers[slot] is var data && data != default)
                {
                    if (ce115BuyingAoes[slot] is { } aoes)
                    {
                        foreach (var aoe in aoes)
                            yield return new($"ce115/buying/{aoe.Generation}", rule.Component, aoe.Activation,
                                aoe.Shape, aoe.Inverted ? default : aoe.Origin, 0);
                    }
                    var delta = data.Required - data.Current;
                    if (delta > 0)
                    {
                        uint coins = 0;
                        foreach (var (bit, oid) in new (int Bit, uint Oid)[] { (4, 0x1EBD40), (2, 0x1EBD3F), (1, 0x1EBD3E) })
                        {
                            if ((delta & bit) != 0)
                            {
                                coins = oid;
                                break;
                            }
                        }
                        if (coins != 0)
                        {
                            foreach (var coin in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == coins && a.Actor.Targetable)
                                .OrderBy(a => a.BirthOrder))
                                yield return new($"ce115/coin-goal/{coin.Actor.Id}", rule.Component, default,
                                    new CircleTemplate(2f + coin.Actor.HitboxRadius), coin.Actor.Position, 0, Goal: true, GoalPriority: 5);
                        }
                    }
                }
                break;
            }
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> CE115Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsCE115) yield break;
        var slot = ViewerSlot(viewer);
        if (rule.Component == "CostOfLiving" && ce115CostOfLiving.Count != 0)
        {
            var c = ce115CostOfLiving[0];
            if (slot >= 0 && WindImmune(viewer, c.Activation)) yield break;
            var pos = viewer.Actor.Position;
            var dx = pos.X - c.Origin.X;
            var dz = pos.Z - c.Origin.Z;
            var lenSq = dx * dx + dz * dz;
            if (lenSq <= 0f) yield break;
            var inv = 30f / MathF.Sqrt(lenSq);
            yield return (pos, new(pos.X + dx * inv, pos.Y, pos.Z + dz * inv));
        }
        else if (rule.Component == "BuyersRemorseForcedMarch" && slot is >= 0 and < 64
            && (ce115MarchMask & (1UL << slot)) != 0)
        {
            var pos = viewer.Actor.Position;
            var (sin, cos) = Math.SinCos(viewer.Actor.Rotation);
            yield return (pos, new(pos.X + 35f * (float)sin, pos.Y, pos.Z + 35f * (float)cos));
        }
    }

    internal IEnumerable<(float Center, float HalfWidth, DateTime Activation)> CE115Directions(ReplayActorState viewer)
    {
        if (!Active || !IsCE115) yield break;
        var actor = Actors.GetValueOrDefault(viewer.Id);
        if (actor == null) yield break;
        var slot = ViewerSlot(actor);
        if (slot is < 0 or >= 64 || (ce115MarchMask & (1UL << slot)) == 0) yield break;
        var dx = viewer.Position.X - Center.X;
        var dz = viewer.Position.Z - Center.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        var halfWidth = MathF.Acos(Math.Clamp(-((len * len + 600f) / (len * 70f)), -1f, 1f));
        yield return (MathF.Atan2(dx, dz), halfWidth, ce115MarchActivation);
    }

    internal IEnumerable<BozjaActor> CE115CoinObjects(BozjaActor viewer)
    {
        if (!Active || !IsCE115) yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or > 7) yield break;
        var data = ce115BuyingPlayers[slot];
        if (data == default) yield break;
        var delta = data.Required - data.Current;
        if (delta <= 0) yield break;
        foreach (var (bit, oid) in new (int Bit, uint Oid)[] { (4, 0x1EBD40), (2, 0x1EBD3F), (1, 0x1EBD3E) })
        {
            if ((delta & bit) == 0) continue;
            foreach (var coin in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid).OrderBy(a => a.BirthOrder))
                yield return coin;
        }
    }

    internal BozjaActor? CE115InteractTarget(BozjaActor viewer)
    {
        if (!Active || !IsCE115) return null;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or > 7) return null;
        var data = ce115BuyingPlayers[slot];
        if (data == default) return null;
        var delta = data.Required - data.Current;
        if (delta <= 0) return null;
        uint coins = 0;
        foreach (var (bit, oid) in new (int Bit, uint Oid)[] { (4, 0x1EBD40), (2, 0x1EBD3F), (1, 0x1EBD3E) })
        {
            if ((delta & bit) != 0)
            {
                coins = oid;
                break;
            }
        }
        if (coins == 0) return null;
        BozjaActor? closest = null;
        var minDistSq = float.MaxValue;
        foreach (var coin in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == coins && a.Actor.Targetable)
            .OrderBy(a => a.BirthOrder))
        {
            var distSq = DistanceSquared(viewer.Actor.Position, coin.Actor.Position);
            if (distSq < minDistSq)
            {
                minDistSq = distSq;
                closest = coin;
            }
        }
        return closest;
    }

    private IEnumerable<BozjaHint> CrescentSouthHornHints(BozjaActor viewer, BozjaRule rule)
    {
        if (IsCE115)
        {
            if (rule.Component == "CostOfLiving"
                && CE115Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!", true);
            else if (rule.Component == "BuyersRemorseForcedMarch"
                && CE115Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!", true);
            else if (rule.Component == "BuyersRemorseECFreeze")
            {
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and < 64)
                {
                    var state = ce115StayMove[slot];
                    if (state.Requirement != Ce115StayMoveKind.None && state.Activation <= Now.AddSeconds(1e3d))
                    {
                        var previous = cll3PreviousPositions.GetValueOrDefault(viewer, viewer.Actor.Position);
                        var invalidPrevious = float.IsNaN(previous.X) || float.IsNaN(previous.Z);
                        yield return state.Requirement == Ce115StayMoveKind.Stay
                            ? new("Stop everything!", invalidPrevious || viewer.Actor.Cast != null || viewer.Actor.TargetId != 0)
                            : new("Move!", !invalidPrevious && viewer.Actor.Position.Y == previous.Y);
                    }
                    if (viewer.Actor.Dead) ce115StayMove[slot] = default;
                }
            }
            else if (rule.Component == "WhatreYouBuying")
            {
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and <= 7 && ce115BuyingPlayers[slot] is var data && data != default)
                {
                    var delta = data.Required - data.Current;
                    if (delta <= 0)
                        yield return new("Deliver the coins!", false);
                    else
                        yield return new($"Fetch {delta} more coin{(delta == 1 ? "" : "s")}!", true);
                }
            }
            yield break;
        }
        if (IsSanguineRecluse && rule.Component == "Doom" && ftb0Doom.Count != 0)
        {
            var cleanser = viewer.Actor.ClassJob is 6 or 24 or 28 or 33 or 40 or 23;
            if (ftb0Doom.Contains(viewer))
                yield return new(cleanser ? "Cleanse yourself! (Doom)." : "You were doomed! Get cleansed fast.", true);
            else if (cleanser)
                foreach (var target in ftb0Doom)
                    yield return new($"Cleanse {target.Actor.Name}! (Doom)", true);
        }
    }

    private IEnumerable<string> CrescentSouthHornGlobalHints(BozjaRule rule)
    {
        if (IsCE115 && rule.Component == "Earthquake" && ce115Earthquake != default)
            yield return "Raidwide";
    }

    private IEnumerable<BozjaDamage> CrescentSouthHornDamage(BozjaRule rule)
    {
        if (IsCE115 && rule.Component == "Earthquake" && ce115Earthquake != default)
            yield return new(PartyMask(_ => true), ce115Earthquake, "Raidwide");
    }
}
