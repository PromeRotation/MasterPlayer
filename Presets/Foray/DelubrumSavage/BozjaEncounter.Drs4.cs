using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate Drs4DonutArenaChange = new DonutTemplate(25f, 30f);
    private static readonly GeometryTemplate Drs4UnluckyLotCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate Drs4BombCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate Drs4WindsCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate Drs4FlameSmallCircle = new CircleTemplate(10f);
    private static readonly GeometryTemplate Drs4FlameBigCircle = new CircleTemplate(18f);

    private bool drs4ArenaReduced;
    private (Vector3 Origin, DateTime Activation)? drs4ArenaTelegraph;
    private string drs4SpellforgeHint = "";
    internal string Drs4SpellforgeHint => drs4SpellforgeHint;
    private (Vector3 Origin, DateTime Activation)? drs4UnluckyLot;
    private bool drs4AboveBoardInvertedBombs;
    private ulong drs4AboveBoardInvertedPlayers;
    internal int DrsPart2AboveBoardState { get; private set; }
    private DateTime drs4AboveBoardActivation;
    private ulong drs4WindsInvertedPlayers;
    private readonly List<BozjaActor> drs4WindsGreen = [];
    private readonly List<BozjaActor> drs4WindsPurple = [];
    private DateTime drs4FireballActivation;
    private readonly Dictionary<ulong, float> drs4Weakpoints = [];
    private readonly List<BozjaActor> drs4QueensShotCasters = [];
    private readonly List<BozjaActor> drs4TurretsUnseenCasters = [];
    private readonly List<(Vector3 Origin, float Rotation, GeometryTemplate Shape, DateTime Activation, ulong ActorId)> drs4Turrets = [];
    private readonly Dictionary<ulong, int> drs4Parries = [];
    internal bool Drs4CoatOfArmsActive => drs4Parries.Values.Any(s => (s & 0xF) != 0);

    internal BozjaActor? Drs4Knight() => Primary == null || Primary.Destroyed ? null : Primary;
    internal BozjaActor? Drs4Warrior() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x30C7u);
    internal BozjaActor? Drs4Soldier() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x30CBu);
    internal BozjaActor? Drs4Gunner() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x30CFu);
    internal int Drs4WardsActiveCount => Actors.Values.Count(a => !a.Destroyed && a.Actor.Oid == 0x30C4u && a.Actor.Targetable);
    internal bool Drs4GunTurretsTargetable() => Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x30D1u && a.Actor.Targetable);

    private void ClearDrs4()
    {
        drs4ArenaReduced = false;
        ClearDrs4PhaseState();
    }

    private void ClearDrs4PhaseState()
    {
        drs4ArenaTelegraph = null;
        drs4SpellforgeHint = "";
        drs4UnluckyLot = null;
        drs4AboveBoardInvertedBombs = false;
        drs4AboveBoardInvertedPlayers = 0;
        DrsPart2AboveBoardState = 0;
        drs4AboveBoardActivation = default;
        drs4WindsInvertedPlayers = 0;
        drs4WindsGreen.Clear();
        drs4WindsPurple.Clear();
        drs4FireballActivation = default;
        drs4Weakpoints.Clear();
        drs4QueensShotCasters.Clear();
        drs4TurretsUnseenCasters.Clear();
        drs4Turrets.Clear();
        drs4Parries.Clear();
    }

    private void ClearDrs4Rule(string name)
    {
        switch (name)
        {
            case "ArenaChange":
                drs4ArenaTelegraph = null;
                break;
            case "SpellforgeSteelstingHint":
                drs4SpellforgeHint = "";
                break;
            case "UnluckyLot":
                drs4UnluckyLot = null;
                break;
            case "AboveBoard":
                drs4AboveBoardInvertedBombs = false;
                drs4AboveBoardInvertedPlayers = 0;
                DrsPart2AboveBoardState = 0;
                drs4AboveBoardActivation = default;
                break;
            case "WindsOfWeight":
                drs4WindsInvertedPlayers = 0;
                drs4WindsGreen.Clear();
                drs4WindsPurple.Clear();
                break;
            case "GreatBallOfFire":
                drs4FireballActivation = default;
                break;
            case "QueensShotUnseen":
                drs4QueensShotCasters.Clear();
                break;
            case "TurretsTourUnseen":
                drs4TurretsUnseenCasters.Clear();
                break;
            case "TurretsTour":
                drs4Turrets.Clear();
                break;
            case "CoatOfArms":
                drs4Parries.Clear();
                break;
        }
    }

    private void BeginDrs4UnluckyLot()
        => drs4UnluckyLot = (Center, Now.AddSeconds(7.6d));

    private void TransitionDrs4Phase(int nextPhase)
    {
        DrsPart2Timeline?.Stop();
        drsPart2ActiveRules.Clear();
        drsPart2Counts.Clear();
        Casts.Clear();
        ResetAllStacks();
        ClearDrs4PhaseState();
        DrsPart2Phase = nextPhase;
        DrsPart2Timeline = new(this);
        DrsPart2Timeline.Begin();
    }

    private void UpdateDrs4()
    {
        if (Primary == null || Primary.Destroyed)
        {
            Active = false;
            Completed = true;
            DrsPart2Timeline?.Stop();
            Casts.Clear();
            return;
        }

        if (DrsPart2Phase == 0)
        {
            if (DrsPart2Has("ArenaChange") && !drs4ArenaReduced && drs4ArenaTelegraph == null)
            {
                foreach (var f in Actors.Values)
                {
                    if (!f.Destroyed && f.Actor.Oid == 0x1EA1A1u && f.Actor.EventState == 0
                        && MathF.Abs(f.Actor.Position.X - 244f) <= 1f && MathF.Abs(f.Actor.Position.Z + 129f) <= 1f)
                    {
                        drs4ArenaTelegraph = (Center, Now.AddSeconds(5d));
                        break;
                    }
                }
            }
            if (!(Drs4Knight()?.Actor.Targetable ?? true) && !(Drs4Warrior()?.Actor.Targetable ?? true)
                && !(Drs4Soldier()?.Actor.Targetable ?? true) && !(Drs4Gunner()?.Actor.Targetable ?? true))
                TransitionDrs4Phase(1);
        }
        else if (DrsPart2Phase == 1)
        {
            var k = Drs4Knight();
            var w = Drs4Warrior();
            if (!(k?.Actor.Targetable ?? true) && (k?.Actor.Hp ?? 0) <= 1
                && !(w?.Actor.Targetable ?? true) && (w?.Actor.Hp ?? 0) <= 1)
                TransitionDrs4Phase(2);
        }
        else if (DrsPart2Phase == 2)
        {
            var g = Drs4Gunner();
            var s = Drs4Soldier();
            if (!(g?.Actor.Targetable ?? true) && (g?.Actor.Hp ?? 0) <= 1
                && !(s?.Actor.Targetable ?? true) && (s?.Actor.Hp ?? 0) <= 1)
                TransitionDrs4Phase(3);
        }
    }

    private void Drs4ActorCreated(BozjaActor actor) { }

    private void Drs4MapEffect(byte index, uint state)
    {
        if (index != 0x18 || state != 0x00020001u)
            return;
        Arena = DrsPart2Catalog.Drs4DefaultArena;
        Center = DrsPart2Catalog.Drs4DefaultCenter;
        drsPart2SampleRadius = DelubrumArenas.GuardDefaultRadius;
        drs4ArenaReduced = true;
        drs4ArenaTelegraph = null;
    }

    private void Drs4Tether(BozjaActor source, (uint Id, ulong Target) tether, BozjaRule? onlyRule)
    {
        if (onlyRule != null && onlyRule.Component != "SpellforgeSteelstingHint")
            return;
        if (onlyRule == null && !DrsPart2Has("SpellforgeSteelstingHint"))
            return;
        if (tether.Id == 136u) drs4SpellforgeHint = "Spellforge";
        else if (tether.Id == 137u) drs4SpellforgeHint = "Steelsting";
    }

    private void Drs4Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        switch (status.Id)
        {
            case 812u or 899u when !gain:
                if ((onlyRule == null || onlyRule.Component == "SpellforgeSteelstingHint") && DrsPart2Has("SpellforgeSteelstingHint"))
                    drs4SpellforgeHint = "";
                break;
            case 2447u when gain:
                if ((onlyRule == null || onlyRule.Component == "AboveBoard") && DrsPart2Has("AboveBoard"))
                {
                    if (actor.Actor.Oid is 0x30C8u or 0x30C9u)
                        drs4AboveBoardInvertedBombs = true;
                    else
                    {
                        var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
                        if (slot is >= 0 and < 64)
                            drs4AboveBoardInvertedPlayers |= 1UL << slot;
                    }
                }
                if ((onlyRule == null || onlyRule.Component == "WindsOfWeight") && DrsPart2Has("WindsOfWeight"))
                {
                    var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
                    if (slot is >= 0 and < 64)
                        drs4WindsInvertedPlayers |= 1UL << slot;
                }
                break;
            case 2426u or 2427u or 2428u or 2429u when gain:
                if ((onlyRule == null || onlyRule.Component == "AboveBoard") && DrsPart2Has("AboveBoard") && DrsPart2AboveBoardState < 1)
                    DrsPart2AboveBoardState = 1;
                break;
            case 1707u or 1708u or 1709u:
                if (gain)
                    drs4Weakpoints[actor.Actor.Id] = (status.Id == 1708u ? 90f : status.Id == 1709u ? 180f : 270f) * MathConstants.DegToRad;
                else
                    drs4Weakpoints.Remove(actor.Actor.Id);
                break;
            case 680u:
                if ((onlyRule == null || onlyRule.Component == "CoatOfArms") && DrsPart2Has("CoatOfArms"))
                {
                    if (gain)
                    {
                        drs4Parries[actor.Actor.Id] = status.Param & 0xF;
                    }
                    else
                    {
                        var next = drs4Parries.GetValueOrDefault(actor.Actor.Id) & ~0xF;
                        if (next == 0) drs4Parries.Remove(actor.Actor.Id);
                        else drs4Parries[actor.Actor.Id] = next;
                    }
                }
                break;
        }
    }

    private bool StartDrs4Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!DrsPart2IsActive(rule.Component))
            return true;
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "OptimalOffensiveSword" or "OptimalOffensiveShield":
            {
                var origin = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position);
                var delta = cast.Location - actor.Actor.Position;
                var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                if (len > 0.01f)
                    Casts.Add(new(++serial, rule, actor, origin, MathF.Atan2(delta.X, delta.Z), Activation(actor))
                        { ShapeOverride = RayRectangleTemplate.Symmetric(5f, len) });
                return true;
            }
            case "OptimalOffensiveShieldKnockback":
                if (!Casts.Any(c => c.Rule == rule))
                    Casts.Add(new(++serial, rule, actor, cast.Location, 0f, Activation(actor)));
                return true;
            case "UnluckyLot" when cast.ActionId == 22556u:
                drs4UnluckyLot = (actor.Actor.Position, Now.AddSeconds(8.6d));
                return true;
            case "UnluckyLot":
                return true;
            case "WindsOfWeight":
                if (cast.ActionId == 22572u) drs4WindsGreen.Add(actor);
                else if (cast.ActionId == 22571u) drs4WindsPurple.Add(actor);
                return true;
            case "QueensShotUnseen":
                drs4QueensShotCasters.Add(actor);
                return true;
            case "TurretsTourUnseen":
                drs4TurretsUnseenCasters.Add(actor);
                return true;
            case "TurretsTour" when cast.ActionId == 22598u:
            {
                var toTarget = cast.Location - actor.Actor.Position;
                var len = MathF.Sqrt(toTarget.X * toTarget.X + toTarget.Z * toTarget.Z);
                var act = Activation(actor);
                drs4Turrets.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                    MathF.Atan2(toTarget.X, toTarget.Z), RayRectangleTemplate.Symmetric(6f, len), act, actor.Actor.Id));
                var turrets = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x30D0u).OrderBy(a => a.BirthOrder).ToArray();
                if (drs4Turrets.Count == turrets.Length / 2)
                {
                    for (var i = 0; i < turrets.Length; ++i)
                    {
                        var t = turrets[i];
                        var (sin, cos) = Math.SinCos(t.Actor.Rotation);
                        var dx = (float)sin;
                        var dz = (float)cos;
                        var minSq = float.MaxValue;
                        BozjaActor? closest = null;
                        for (var j = 0; j < turrets.Length; ++j)
                        {
                            if (i == j)
                                continue;
                            var pt = turrets[j];
                            var off = pt.Actor.Position - t.Actor.Position;
                            var fwd = off.X * dx + off.Z * dz;
                            var side = off.X * dz - off.Z * dx;
                            if (fwd is >= 0f and <= 55f && MathF.Abs(side) <= 0.1f)
                            {
                                var distSq = off.X * off.X + off.Z * off.Z;
                                if (distSq < minSq) { minSq = distSq; closest = pt; }
                            }
                        }
                        drs4Turrets.Add((t.Actor.Position, t.Actor.Rotation,
                            RayRectangleTemplate.Symmetric(6f, closest != null ? MathF.Sqrt(minSq) : 55f), act, t.Actor.Id));
                    }
                }
                return true;
            }
            case "TurretsTour":
                return true;
            case "CoatOfArms":
            {
                var sides = cast.ActionId == 22559u ? 3 : cast.ActionId == 22560u ? 12 : 0;
                if (sides != 0)
                    drs4Parries[actor.Actor.Id] = (drs4Parries.GetValueOrDefault(actor.Actor.Id) & 0xF) | (sides << 4);
                return true;
            }
            case "OptimalPlaySword" or "OptimalPlayShield" or "OptimalPlayCone" or "PawnOff":
                return false;
            case "FieryPortent" or "IcyPortent":
                Casts.Add(new(++serial, rule, actor, cast.Location, 0f, Activation(actor)));
                return true;
            default:
                return true;
        }
    }

    private bool FinishDrs4Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!DrsPart2IsActive(rule.Component))
            return true;
        switch (rule.Component)
        {
            case "OptimalOffensiveSword" or "OptimalOffensiveShield" or "OptimalOffensiveShieldKnockback":
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                return true;
            case "UnluckyLot":
                if (spell.ActionId == 22557u) drs4UnluckyLot = null;
                return true;
            case "WindsOfWeight":
                drs4WindsGreen.Remove(actor);
                drs4WindsPurple.Remove(actor);
                return true;
            case "QueensShotUnseen":
                drs4QueensShotCasters.Remove(actor);
                return true;
            case "TurretsTourUnseen":
                drs4TurretsUnseenCasters.Remove(actor);
                return true;
            case "OptimalPlaySword" or "OptimalPlayShield" or "OptimalPlayCone" or "PawnOff":
                IncDrsPart2Count(rule.Component);
                return false;
            case "FieryPortent" or "IcyPortent":
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                return true;
            default:
                return true;
        }
    }

    private void Drs4Effect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        switch (action)
        {
            case 23405u or 22568u when DrsPart2Has("AboveBoard"):
                if (DrsPart2AboveBoardState < 2) DrsPart2AboveBoardState = 2;
                break;
            case 23479u when DrsPart2Has("AboveBoard"):
                if (DrsPart2AboveBoardState < 3) DrsPart2AboveBoardState = 3;
                drs4AboveBoardActivation = Now.AddSeconds(4.2d);
                break;
            case 22589u or 22590u when DrsPart2Has("GreatBallOfFire"):
                IncDrsPart2Count("GreatBallOfFire");
                break;
            case 22606u when DrsPart2Has("TurretsTourUnseen"):
                IncDrsPart2Count("TurretsTourUnseen");
                break;
            case 22599u or 22600u or 22601u when DrsPart2Has("TurretsTour"):
            {
                var idx = drs4Turrets.FindIndex(t => t.ActorId == caster.Actor.Id);
                if (idx >= 0)
                {
                    IncDrsPart2Count("TurretsTour");
                    drs4Turrets.RemoveAt(idx);
                }
                break;
            }
            case 23445u when DrsPart2Has("Fracture"):
                IncDrsPart2Count("Fracture");
                break;
        }
    }

    private bool Drs4AreBigBombsDangerous(int slot)
    {
        var invPlayer = slot is >= 0 and < 64 && (drs4AboveBoardInvertedPlayers & (1UL << slot)) != 0;
        if (invPlayer)
            return (DrsPart2AboveBoardState < 2) != drs4AboveBoardInvertedBombs;
        return drs4AboveBoardInvertedBombs;
    }

    private IEnumerable<BozjaAoe> Drs4Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component) || Primary == null)
            yield break;
        switch (rule.Component)
        {
            case "ArenaChange":
                if (drs4ArenaTelegraph is { } at)
                    yield return new(new(-1, rule, Primary, at.Origin, 0f, at.Activation)
                        { ShapeOverride = Drs4DonutArenaChange }, false, true);
                break;
            case "UnluckyLot":
                if (drs4UnluckyLot is { } ul)
                    yield return new(new(-1, rule, Primary, ul.Origin, 0f, ul.Activation)
                        { ShapeOverride = Drs4UnluckyLotCircle }, false, true);
                break;
            case "AboveBoard":
            {
                var slot = viewer == null ? -1 : ViewerSlot(viewer);
                var oid = Drs4AreBigBombsDangerous(slot) ? 0x30C9u : 0x30C8u;
                var idx = 0;
                foreach (var b in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid).OrderBy(a => a.BirthOrder))
                    yield return new(new(-(idx++ + 1), rule, b, b.Actor.Position, 0f, drs4AboveBoardActivation)
                        { ShapeOverride = Drs4BombCircle }, false, true);
                break;
            }
            case "WindsOfWeight":
            {
                var slot = viewer == null ? -1 : ViewerSlot(viewer);
                var inverted = slot is >= 0 and < 64 && (drs4WindsInvertedPlayers & (1UL << slot)) != 0;
                var list = inverted ? drs4WindsPurple : drs4WindsGreen;
                foreach (var c in list)
                    if (c.Cast != null)
                        yield return new(new(-(long)c.Actor.Id, rule, c, c.Cast.Location, c.Actor.Cast?.Rotation ?? 0f, Activation(c))
                            { ShapeOverride = Drs4WindsCircle }, false, true);
                break;
            }
            case "GreatBallOfFire":
            {
                var idx = 0;
                foreach (var f in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x30CDu).OrderBy(a => a.BirthOrder))
                    yield return new(new(-(idx++ + 1), rule, f, f.Actor.Position, 0f, f.Cast != null ? Activation(f) : drs4FireballActivation)
                        { ShapeOverride = Drs4FlameSmallCircle }, false, true);
                foreach (var f in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x30CEu).OrderBy(a => a.BirthOrder))
                    yield return new(new(-(idx++ + 1), rule, f, f.Actor.Position, 0f, f.Cast != null ? Activation(f) : drs4FireballActivation)
                        { ShapeOverride = Drs4FlameBigCircle }, false, true);
                break;
            }
            case "TurretsTour":
                for (var i = 0; i < drs4Turrets.Count; ++i)
                {
                    var t = drs4Turrets[i];
                    yield return new(new(-(i + 1), rule, Primary, t.Origin, t.Rotation, t.Activation)
                        { ShapeOverride = t.Shape }, false, true);
                }
                break;
            case "OptimalOffensiveSword" or "OptimalOffensiveShield":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new(c, false, true);
                break;
        }
    }

    private IEnumerable<string> Drs4GlobalHints(BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component))
            yield break;
        if (rule.Component == "SpellforgeSteelstingHint" && drs4SpellforgeHint.Length > 0)
            yield return drs4SpellforgeHint;
        else if (rule.Component == "FieryPortent" && Casts.Any(c => c.Rule == rule))
            yield return "Stand still!";
        else if (rule.Component == "IcyPortent" && Casts.Any(c => c.Rule == rule))
            yield return "Move!";
    }

    private IEnumerable<BozjaHint> Drs4Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component))
            yield break;
        if (rule.Component == "OptimalOffensiveShieldKnockback" && Drs4Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
            yield return new("About to be knocked into danger!");
        else if (rule.Component == "CoatOfArms" && drs4Parries.Count > 0)
        {
            var target = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x30C4u && a.Actor.Targetable && !a.Actor.Dead && a.Actor.Id == viewer.Actor.TargetId);
            if (target != null && drs4Parries.TryGetValue(target.Actor.Id, out var state)
                && ((state & 0xF | (state >> 4) & 0xF) & GuardAttackSide(viewer, target)) != 0)
                yield return new("Attack target from unshielded side!");
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, float Direction)> Drs4Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "OptimalOffensiveShieldKnockback")
            yield break;
        var kb = Casts.FirstOrDefault(c => c.Rule == rule);
        if (kb == null)
            yield break;
        var delta = viewer.Actor.Position - kb.Origin;
        var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        if (len > 0f)
            yield return (viewer.Actor.Position, viewer.Actor.Position + new Vector3(delta.X / len * 10f, 0f, delta.Z / len * 10f),
                MathF.Atan2(delta.X, delta.Z));
    }

    private IEnumerable<BozjaZone> Drs4Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component))
            yield break;
        if (rule.Component == "CoatOfArms")
        {
            foreach (var (id, state) in drs4Parries)
            {
                if (Actors.GetValueOrDefault(id) is not { Destroyed: false } target || viewer.Actor.TargetId != id)
                    continue;
                var forbidden = (state & 0xF) | ((state >> 4) & 0xF);
                if ((forbidden & GuardAttackSide(viewer, target)) == 0)
                    continue;
                foreach (var (bit, deg) in new (int, float)[] { (1, 0f), (4, 90f), (2, 180f), (8, 270f) })
                    if ((forbidden & bit) != 0)
                        yield return new($"drs4/parry/{id}/{bit}", rule.Component, DateTime.MaxValue,
                            new FanTemplate(100f, 90f * MathConstants.DegToRad), target.Actor.Position,
                            target.Actor.Rotation + deg * MathConstants.DegToRad);
            }
            yield break;
        }
        var idx = 0;
        foreach (var a in Drs4Visible(viewer, rule))
            if (a.Risky && a.Cast.Shape != null)
                yield return new($"drs4/{rule.Component}/{idx++}", rule.Component, a.Cast.Activation,
                    a.Cast.Shape, a.Cast.Origin, a.Cast.Rotation);
    }

    private IEnumerable<BozjaEye> Drs4Eyes(BozjaActor viewer)
    {
        var comp = DrsPart2Has("QueensShotUnseen") ? "QueensShotUnseen" : DrsPart2Has("TurretsTourUnseen") ? "TurretsTourUnseen" : null;
        if (comp == null || !drs4Weakpoints.TryGetValue(viewer.Actor.Id, out var angle))
            yield break;
        var casters = comp == "QueensShotUnseen" ? drs4QueensShotCasters : drs4TurretsUnseenCasters;
        BozjaActor? selected = null;
        var minRem = float.MaxValue;
        foreach (var c in casters)
        {
            var inShape = comp == "QueensShotUnseen"
                ? DistanceSquared(viewer.Actor.Position, c.Actor.Position) <= 3600f
                : InFrontRect(viewer.Actor.Position, c.Actor.Position, c.Cast?.Rotation ?? c.Actor.Rotation, 50f, 2.5f);
            if (!inShape)
                continue;
            var rem = c.Cast != null ? Total(c.Cast) - c.Elapsed : 0f;
            if (rem < minRem) { minRem = rem; selected = c; }
        }
        if (selected != null)
        {
            var rule = Definition.Rules.Single(r => r.Component == comp);
            yield return new(-400000 - selected.BirthOrder, selected.Actor.Position, Activation(selected),
                Inverted: true, Forward: angle, Range: 60f, Rule: rule);
        }
    }

    internal IEnumerable<ulong> Drs4ForbiddenTargets(BozjaActor viewer)
    {
        if (!Active || !IsDrs4 || !DrsPart2Has("CoatOfArms"))
            yield break;
        foreach (var (id, state) in drs4Parries)
            if ((state & 0xF) != 0 && Actors.GetValueOrDefault(id) is { Destroyed: false } target
                && ((state & 0xF | (state >> 4) & 0xF) & GuardAttackSide(viewer, target)) != 0)
                yield return id;
    }

    internal IEnumerable<(string Key, Vector3[] Points, bool Active)> Drs4ParryArcs()
    {
        if (!Active || !IsDrs4 || !DrsPart2Has("CoatOfArms"))
            yield break;
        foreach (var actor in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x30C4u && a.Actor.Targetable && !a.Actor.Dead))
        {
            if (!drs4Parries.TryGetValue(actor.Actor.Id, out var state))
                continue;
            foreach (var (bit, deg) in new (int, float)[] { (1, 0f), (2, 180f), (4, 90f), (8, 270f) })
            {
                if (((state & 0xF | (state >> 4) & 0xF) & bit) == 0)
                    continue;
                var dir = actor.Actor.Rotation + deg * MathConstants.DegToRad;
                var min = dir - 45f * MathConstants.DegToRad;
                var max = dir + 45f * MathConstants.DegToRad;
                var segments = Math.Clamp((int)Math.Ceiling(Math.Abs(max - min) * 24f / MathF.PI), 2, 64);
                var points = new Vector3[segments + 1];
                for (var i = 0; i <= segments; ++i)
                {
                    var (sin, cos) = Math.SinCos(min + (max - min) * i / segments);
                    points[i] = actor.Actor.Position + new Vector3(1.5f * (float)sin, 0f, 1.5f * (float)cos);
                }
                yield return ($"drs4/parry/{actor.BirthOrder}/{bit}", points, (state & bit) != 0);
            }
        }
    }

    private static bool InFrontRect(Vector3 p, Vector3 origin, float rot, float lenFront, float halfWidth)
    {
        var (sin, cos) = Math.SinCos(rot);
        var dx = p.X - origin.X;
        var dz = p.Z - origin.Z;
        var fwd = dx * (float)sin + dz * (float)cos;
        var side = dx * (float)cos - dz * (float)sin;
        return fwd >= 0f && fwd <= lenFront && MathF.Abs(side) <= halfWidth;
    }
}
