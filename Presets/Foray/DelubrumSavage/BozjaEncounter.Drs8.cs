using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate Drs8DonutArenaChange = new DonutTemplate(25f, 43f);
    private static readonly GeometryTemplate Drs8ChessCross = new DungeonCrossTemplate(60f, 5f);
    private static readonly GeometryTemplate Drs8WindsCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate Drs8SphereCircle = new CircleTemplate(20f);
    private static readonly GeometryTemplate Drs8BombCircle = new CircleTemplate(10f);

    private readonly (BozjaActor? Actor, Vector3 FinalPosition)[] drs8Guards = new (BozjaActor?, Vector3)[4];
    private readonly (int FirstEdict, int SecondEdict, List<Vector3> Safespots)?[] drs8PlayerEdicts
        = new (int, int, List<Vector3>)?[64];
    private int drs8SafespotZOffset;
    internal int Drs8NumStuns { get; private set; }

    private ulong drs8WindsInvertedPlayers;
    private readonly List<BozjaActor> drs8WindsGreen = [];
    private readonly List<BozjaActor> drs8WindsPurple = [];
    private readonly Dictionary<ulong, float> drs8Weakpoints = [];
    private readonly List<BozjaActor> drs8QueensShotCasters = [];
    private readonly List<BozjaActor> drs8TurretsUnseenCasters = [];
    private (Vector3 Origin, DateTime Activation)? drs8Sphere;
    private readonly List<(Vector3 Origin, float Rotation, GeometryTemplate Shape, DateTime Activation, ulong ActorId)> drs8Turrets = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> drs8HeavensKb = [];
    private readonly (int Req, DateTime Activation)[] drs8StayMove = new (int, DateTime)[64]; // 0=None,1=Stay,3=Move
    private bool drs8AboveBoardInvertedBombs;
    private ulong drs8AboveBoardInvertedPlayers;
    private DateTime drs8AboveBoardActivation;

    internal BozjaActor? Drs8Warrior() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3118u);
    internal BozjaActor? Drs8Soldier() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x311Cu);
    internal BozjaActor? Drs8Gunner() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x311Eu);
    internal BozjaActor? Drs8Knight() => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x3115u);

    private void ClearDrs8()
    {
        ClearDrs8PhaseState();
    }

    private void ClearDrs8PhaseState(bool keepArenaChange = false)
    {
        if (!keepArenaChange)
            Casts.RemoveAll(c => c.Rule.Component == "ArenaChange");
        Array.Clear(drs8Guards);
        Array.Clear(drs8PlayerEdicts);
        drs8SafespotZOffset = 0;
        Drs8NumStuns = 0;
        drs8WindsInvertedPlayers = 0;
        drs8WindsGreen.Clear();
        drs8WindsPurple.Clear();
        drs8Weakpoints.Clear();
        drs8QueensShotCasters.Clear();
        drs8TurretsUnseenCasters.Clear();
        drs8Sphere = null;
        drs8Turrets.Clear();
        drs8HeavensKb.Clear();
        Array.Clear(drs8StayMove);
        drs8AboveBoardInvertedBombs = false;
        drs8AboveBoardInvertedPlayers = 0;
        drs8AboveBoardActivation = default;
    }

    private void ClearDrs8Rule(string name)
    {
        switch (name)
        {
            case "QueensWill" or "QueensEdict":
                Array.Clear(drs8Guards);
                Array.Clear(drs8PlayerEdicts);
                drs8SafespotZOffset = 0;
                Drs8NumStuns = 0;
                break;
            case "WindsOfWeight":
                drs8WindsInvertedPlayers = 0;
                drs8WindsGreen.Clear();
                drs8WindsPurple.Clear();
                break;
            case "QueensShot":
                drs8QueensShotCasters.Clear();
                break;
            case "TurretsTourUnseen":
                drs8TurretsUnseenCasters.Clear();
                break;
            case "UnluckyLotAetherialSphere":
                drs8Sphere = null;
                break;
            case "TurretsTour":
                drs8Turrets.Clear();
                break;
            case "HeavensWrathKnockback":
                drs8HeavensKb.Clear();
                break;
            case "FieryIcyPortent":
                Array.Clear(drs8StayMove);
                break;
            case "AboveBoard":
                drs8AboveBoardInvertedBombs = false;
                drs8AboveBoardInvertedPlayers = 0;
                DrsPart2AboveBoardState = 0;
                drs8AboveBoardActivation = default;
                break;
        }
    }

    private void TransitionDrs8Phase(int nextPhase)
    {
        DrsPart2Timeline?.Stop();
        var arenaChangeRule = drsPart2ActiveRules.FirstOrDefault(r => r.Component == "ArenaChange");
        var arenaCasts = Casts.Where(c => c.Rule.Component == "ArenaChange").ToArray();
        drsPart2ActiveRules.Clear();
        drsPart2Counts.Clear();
        Casts.Clear();
        ResetAllStacks();
        ClearDrs8PhaseState(keepArenaChange: true);
        if (arenaChangeRule != null)
        {
            drsPart2ActiveRules.Add(arenaChangeRule);
            Casts.AddRange(arenaCasts);
        }
        DrsPart2Phase = nextPhase;
        DrsPart2Timeline = new(this);
        DrsPart2Timeline.Begin();
    }

    private void UpdateDrs8()
    {
        if (Primary == null || Primary.Destroyed || (DrsPart2Phase == 1 && (Primary.Actor.Dead || Primary.Actor.Hp == 0)))
        {
            Active = false;
            Completed = true;
            DrsPart2Timeline?.Stop();
            Casts.Clear();
            return;
        }

        if (DrsPart2Phase == 0 && (Primary.Actor.Hp <= 1u || Primary.Cast?.ActionId == 23034u))
            TransitionDrs8Phase(1);
    }

    private void Drs8ActorCreated(BozjaActor actor) { }

    private void Drs8MapEffect(byte index, uint state)
    {
        if (index == 0x19)
        {
            if (state is 0x00020001u or 0x00400001u)
            {
                Arena = DrsPart2Catalog.Drs8DefaultArena;
                drsPart2SampleRadius = 25f;
                Casts.RemoveAll(c => c.Rule.Component == "ArenaChange");
            }
            else if (state == 0x00200010u)
            {
                Arena = DrsPart2Catalog.Drs8SquareArena;
                drsPart2SampleRadius = 25f;
                Casts.RemoveAll(c => c.Rule.Component == "ArenaChange");
            }
        }
        else if (index is 0x1C or 0x1D && state == 0x00020001u && DrsPart2Has("QueensEdict"))
        {
            drs8SafespotZOffset = index == 0x1D ? 2 : -2;
        }
    }

    private static int Drs8GuardIndex(uint oid) => oid switch
    {
        0x3115u => 0, // QueensKnight
        0x3118u => 1, // QueensWarrior
        0x311Cu => 2, // QueensSoldier
        0x311Eu => 3, // QueensGunner
        _ => -1,
    };

    private void Drs8Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        switch (status.Id)
        {
            case 2056u when gain:
                if ((onlyRule == null || onlyRule.Component is "QueensWill" or "QueensEdict") && (DrsPart2Has("QueensWill") || DrsPart2Has("QueensEdict")))
                {
                    var dist = status.Param switch { 0xE2 => 1, 0xE3 => 2, 0xE4 => 3, _ => 0 };
                    var idx = Drs8GuardIndex(actor.Actor.Oid);
                    if (dist != 0 && idx >= 0 && drs8Guards[idx].Actor == null)
                    {
                        var (sin, cos) = Math.SinCos(actor.Actor.Rotation);
                        drs8Guards[idx] = (actor, actor.Actor.Position + dist * 10f * new Vector3((float)sin, 0f, (float)cos));
                    }
                }
                break;
            case 149u:
                if ((onlyRule == null || onlyRule.Component == "QueensEdict") && DrsPart2Has("QueensEdict"))
                    Drs8NumStuns += gain ? 1 : -1;
                break;
            case 2474u or 2475u or 2476u when gain:
            case 2477u or 2478u or 2479u when gain:
                if ((onlyRule == null || onlyRule.Component == "QueensEdict") && DrsPart2Has("QueensEdict"))
                {
                    var slot = ViewerSlot(actor);
                    if (slot is >= 0 and < 64)
                    {
                        var st = drs8PlayerEdicts[slot] ?? (0, 0, []);
                        if (status.Id <= 2476u) st.FirstEdict = (int)status.Id - 2472;
                        else st.SecondEdict = (int)status.Id - 2475;
                        drs8PlayerEdicts[slot] = st;
                    }
                }
                break;
            case 2447u when gain:
                if ((onlyRule == null || onlyRule.Component == "WindsOfWeight") && DrsPart2Has("WindsOfWeight"))
                {
                    var slot = ViewerSlot(actor);
                    if (slot is >= 0 and < 64)
                        drs8WindsInvertedPlayers |= 1UL << slot;
                }
                if ((onlyRule == null || onlyRule.Component == "AboveBoard") && DrsPart2Has("AboveBoard"))
                {
                    if (actor.Actor.Oid is 0x3119u or 0x311Au)
                        drs8AboveBoardInvertedBombs = true;
                    else
                    {
                        var slot = ViewerSlot(actor);
                        if (slot is >= 0 and < 64)
                            drs8AboveBoardInvertedPlayers |= 1UL << slot;
                    }
                }
                break;
            case 2426u or 2427u or 2428u or 2429u when gain:
                if ((onlyRule == null || onlyRule.Component == "AboveBoard") && DrsPart2Has("AboveBoard") && DrsPart2AboveBoardState < 1)
                    DrsPart2AboveBoardState = 1;
                break;
            case 1707u or 1708u or 1709u:
                if (gain)
                    drs8Weakpoints[actor.Actor.Id] = (status.Id == 1708u ? 90f : status.Id == 1709u ? 180f : 270f) * MathConstants.DegToRad;
                else
                    drs8Weakpoints.Remove(actor.Actor.Id);
                break;
        }
    }

    private bool StartDrs8Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!DrsPart2IsActive(rule.Component))
            return true;
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "ArenaChange":
                if (SampleRadius > 26f)
                {
                    Casts.RemoveAll(c => c.Rule == rule);
                    Casts.Add(new(++serial, rule, actor, Center, 0f, Activation(actor, 4.8d))
                        { ShapeOverride = Drs8DonutArenaChange });
                }
                return true;
            case "WindsOfWeight":
                if (cast.ActionId == 23057u) drs8WindsGreen.Add(actor);
                else if (cast.ActionId == 23056u) drs8WindsPurple.Add(actor);
                return true;
            case "QueensShot":
                drs8QueensShotCasters.Add(actor);
                return true;
            case "TurretsTourUnseen":
                drs8TurretsUnseenCasters.Add(actor);
                return true;
            case "OptimalOffensive":
            {
                var origin = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position);
                var delta = cast.Location - actor.Actor.Position;
                var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                if (len > 0.01f)
                    Casts.Add(new(++serial, rule, actor, origin, MathF.Atan2(delta.X, delta.Z), Activation(actor))
                        { ShapeOverride = RayRectangleTemplate.Symmetric(5f, len) });
                return true;
            }
            case "OptimalOffensiveKnockback":
                if (!Casts.Any(c => c.Rule == rule))
                    Casts.Add(new(++serial, rule, actor, cast.Location, 0f, Activation(actor)));
                return true;
            case "UnluckyLotAetherialSphere" when cast.ActionId == 23045u:
                drs8Sphere = (cast.Location, Activation(actor, 2.6d));
                return true;
            case "UnluckyLotAetherialSphere":
                return true;
            case "TurretsTour" when cast.ActionId == 23080u:
            {
                var toTarget = cast.Location - actor.Actor.Position;
                var len = MathF.Sqrt(toTarget.X * toTarget.X + toTarget.Z * toTarget.Z);
                var act = Activation(actor);
                drs8Turrets.Add((DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                    MathF.Atan2(toTarget.X, toTarget.Z), RayRectangleTemplate.Symmetric(6f, len), act, actor.Actor.Id));
                var turrets = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x311Fu).OrderBy(a => a.BirthOrder).ToArray();
                if (drs8Turrets.Count == turrets.Length / 2)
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
                            if (fwd is >= 0f and <= 50f && MathF.Abs(side) <= 0.1f)
                            {
                                var distSq = off.X * off.X + off.Z * off.Z;
                                if (distSq < minSq) { minSq = distSq; closest = pt; }
                            }
                        }
                        drs8Turrets.Add((t.Actor.Position, t.Actor.Rotation,
                            RayRectangleTemplate.Symmetric(6f, closest != null ? MathF.Sqrt(minSq) : 50f), act, t.Actor.Id));
                    }
                }
                return true;
            }
            case "TurretsTour":
                return true;
            case "HeavensWrathKnockback":
                if (drs8HeavensKb.Count == 0)
                {
                    var act = Activation(actor);
                    drs8HeavensKb.Add((actor.Actor.Position, (cast.Rotation ?? 0f) + 90f * MathConstants.DegToRad, act));
                    drs8HeavensKb.Add((actor.Actor.Position, (cast.Rotation ?? 0f) - 90f * MathConstants.DegToRad, act));
                }
                return true;
            case "FieryIcyPortent":
            {
                var req = cast.ActionId == 23073u ? 1 : 3;
                var act = Activation(actor);
                for (var i = 0; i < drs8StayMove.Length; ++i)
                    drs8StayMove[i] = (req, act);
                return true;
            }
            case "NorthswainsGlow" or "JudgmentBlade" or "PawnOff" or "OptimalPlaySword" or "OptimalPlayShield" or "OptimalPlayCone":
                return false;
            case "HeavensWrathAOE":
                if (Casts.Any(c => c.Rule == rule))
                    return true;
                return false;
            default:
                return true;
        }
    }

    private bool FinishDrs8Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!DrsPart2IsActive(rule.Component))
            return true;
        switch (rule.Component)
        {
            case "WindsOfWeight":
                drs8WindsGreen.Remove(actor);
                drs8WindsPurple.Remove(actor);
                return true;
            case "QueensShot":
                drs8QueensShotCasters.Remove(actor);
                return true;
            case "TurretsTourUnseen":
                drs8TurretsUnseenCasters.Remove(actor);
                return true;
            case "OptimalOffensive" or "OptimalOffensiveKnockback":
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                return true;
            case "UnluckyLotAetherialSphere":
                if (spell.ActionId == 23046u)
                    drs8Sphere = null;
                return true;
            case "HeavensWrathKnockback":
                drs8HeavensKb.Clear();
                IncDrsPart2Count(rule.Component);
                return true;
            case "FieryIcyPortent":
                Array.Clear(drs8StayMove);
                return true;
            case "NorthswainsGlow" or "JudgmentBlade" or "PawnOff" or "OptimalPlaySword" or "OptimalPlayShield" or "OptimalPlayCone" or "HeavensWrathAOE":
                IncDrsPart2Count(rule.Component);
                return false;
            default:
                return true;
        }
    }

    private void Drs8Effect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        switch (action)
        {
            case 23015u or 23016u or 23017u or 23018u:
                if (DrsPart2Has("QueensWill")) IncDrsPart2Count("QueensWill");
                if (DrsPart2Has("QueensEdict")) IncDrsPart2Count("QueensEdict");
                break;
            case 23480u when DrsPart2Has("CleansingSlashSecond"):
                IncDrsPart2Count("CleansingSlashSecond");
                break;
            case 21487u when DrsPart2Has("GodsSaveTheQueen"):
                IncDrsPart2Count("GodsSaveTheQueen");
                break;
            case 21486u when DrsPart2Has("MaelstromsBolt"):
                IncDrsPart2Count("MaelstromsBolt");
                break;
            case 23087u when DrsPart2Has("TurretsTourUnseen"):
                IncDrsPart2Count("TurretsTourUnseen");
                break;
            case 23046u when DrsPart2Has("UnluckyLotAetherialSphere"):
                IncDrsPart2Count("UnluckyLotAetherialSphere");
                break;
            case 23080u or 23081u or 23082u when DrsPart2Has("TurretsTour"):
            {
                var idx = drs8Turrets.FindIndex(t => t.ActorId == caster.Actor.Id);
                if (idx >= 0)
                {
                    IncDrsPart2Count("TurretsTour");
                    drs8Turrets.RemoveAt(idx);
                }
                break;
            }
            case 23433u or 23053u when DrsPart2Has("AboveBoard"):
                if (DrsPart2AboveBoardState < 2) DrsPart2AboveBoardState = 2;
                break;
            case 23478u when DrsPart2Has("AboveBoard"):
                if (DrsPart2AboveBoardState < 3) DrsPart2AboveBoardState = 3;
                drs8AboveBoardActivation = Now.AddSeconds(4.2d);
                break;
        }
    }

    private bool Drs8AreBigBombsDangerous(int slot)
    {
        var invPlayer = slot is >= 0 and < 64 && (drs8AboveBoardInvertedPlayers & (1UL << slot)) != 0;
        if (invPlayer)
            return (DrsPart2AboveBoardState < 2) != drs8AboveBoardInvertedBombs;
        return drs8AboveBoardInvertedBombs;
    }

    private IEnumerable<BozjaAoe> Drs8Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component) || Primary == null)
            yield break;
        switch (rule.Component)
        {
            case "QueensWill" or "QueensEdict":
            {
                var casts = DrsPart2Count(rule.Component);
                if (casts < 4)
                {
                    var start = casts < 2 ? 0 : 2;
                    for (var i = start; i < Math.Min(4, start + 2); ++i)
                    {
                        var g = drs8Guards[i];
                        if (g.Actor != null)
                            yield return new(new(-(i + 1), rule, g.Actor, g.FinalPosition, g.Actor.Actor.Rotation, default)
                                { ShapeOverride = Drs8ChessCross }, false, true);
                    }
                }
                break;
            }
            case "WindsOfWeight":
            {
                var slot = viewer == null ? -1 : ViewerSlot(viewer);
                var inv = slot is >= 0 and < 64 && (drs8WindsInvertedPlayers & (1UL << slot)) != 0;
                foreach (var c in inv ? drs8WindsPurple : drs8WindsGreen)
                    if (c.Cast != null)
                        yield return new(new(-(long)c.Actor.Id, rule, c, c.Cast.Location, c.Actor.Cast?.Rotation ?? 0f, Activation(c))
                            { ShapeOverride = Drs8WindsCircle }, false, true);
                break;
            }
            case "UnluckyLotAetherialSphere":
                if (drs8Sphere is { } sp)
                    yield return new(new(-1, rule, Primary, sp.Origin, 0f, sp.Activation)
                        { ShapeOverride = Drs8SphereCircle }, false, true);
                break;
            case "TurretsTour":
                for (var i = 0; i < drs8Turrets.Count; ++i)
                {
                    var t = drs8Turrets[i];
                    yield return new(new(-(i + 1), rule, Primary, t.Origin, t.Rotation, t.Activation)
                        { ShapeOverride = t.Shape }, false, true);
                }
                break;
            case "AboveBoard":
            {
                var slot = viewer == null ? -1 : ViewerSlot(viewer);
                var oid = Drs8AreBigBombsDangerous(slot) ? 0x311Au : 0x3119u;
                var idx = 0;
                foreach (var b in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid).OrderBy(a => a.BirthOrder))
                    yield return new(new(-(idx++ + 1), rule, b, b.Actor.Position, 0f, drs8AboveBoardActivation)
                        { ShapeOverride = Drs8BombCircle }, false, true);
                break;
            }
            case "ArenaChange" or "OptimalOffensive":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new(c, false, true);
                break;
        }
    }

    private IEnumerable<BozjaHint> Drs8Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component))
            yield break;
        if (rule.Component == "FieryIcyPortent")
        {
            var slot = ViewerSlot(viewer);
            if (slot is >= 0 and < 64)
            {
                var (req, _) = drs8StayMove[slot];
                if (req == 1)
                    yield return new("Stop everything!", viewer.Actor.Cast != null || viewer.Actor.TargetId != 0);
                else if (req == 3)
                    yield return new("Move!", true);
            }
        }
        else if (rule.Component is "OptimalOffensiveKnockback" or "HeavensWrathKnockback")
        {
            if (Drs8Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
        }
    }

    private (string Mode, DateTime Activation)? Drs8SpecialMode(BozjaActor viewer)
    {
        if (!DrsPart2Has("FieryIcyPortent"))
            return null;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 64)
            return null;
        var (req, act) = drs8StayMove[slot];
        if (act == default)
            return null;
        return req == 1 ? ("Pyretic", act) : req == 3 ? ("Freezing", act) : null;
    }

    private IEnumerable<(Vector3 From, Vector3 To, float Direction)> Drs8Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "OptimalOffensiveKnockback")
        {
            var kb = Casts.FirstOrDefault(c => c.Rule == rule);
            if (kb != null)
            {
                var delta = viewer.Actor.Position - kb.Origin;
                var len = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                if (len > 0f)
                    yield return (viewer.Actor.Position, viewer.Actor.Position + new Vector3(delta.X / len * 10f, 0f, delta.Z / len * 10f),
                        MathF.Atan2(delta.X, delta.Z));
            }
            yield break;
        }
        if (rule.Component == "HeavensWrathKnockback")
        {
            var from = viewer.Actor.Position;
            for (var i = 0; i < drs8HeavensKb.Count; ++i)
            {
                var src = drs8HeavensKb[i];
                if (WindImmune(viewer, src.Activation))
                    continue;
                var (sin, cos) = Math.SinCos(src.Rotation);
                var dx = (float)sin;
                var dz = (float)cos;
                var off = from - src.Origin;
                var fwd = off.X * dx + off.Z * dz;
                var side = off.X * dz - off.Z * dx;
                if (fwd is >= 5f and <= 60f && MathF.Abs(side) <= 50f)
                {
                    var to = from + 15f * new Vector3(dx, 0f, dz);
                    yield return (from, to, src.Rotation);
                    from = to;
                }
            }
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Drs8ChessMoves(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDrs8 || !Active || rule.Component != "QueensEdict" || !DrsPart2Has("QueensEdict"))
            yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 64 || drs8PlayerEdicts[slot] is not { } state)
            yield break;
        if (state.Safespots.Count == 0)
        {
            if (drs8SafespotZOffset == 0 || state.FirstEdict == 0 || state.SecondEdict == 0
                || drs8Guards[0].Actor == null || drs8Guards[1].Actor == null || drs8Guards[2].Actor == null || drs8Guards[3].Actor == null)
                yield break;
            static int OffsetToCell(float off) => off < -25f ? -3 : off < -15f ? -2 : off < -5f ? -1 : off < 5f ? 0 : off < 15f ? 1 : off < 25f ? 2 : 3;
            Vector3 CellCenter(int x, int z) => Center + new Vector3(10f * x, 0f, 10f * z);
            static List<(int x, int z)> CellsAtManhattan((int x, int z) origin, int dist)
            {
                var cells = new List<(int, int)>();
                for (var x = -2; x <= 2; ++x)
                {
                    var dz = dist - Math.Abs(x - origin.x);
                    if (dz == 0) cells.Add((x, origin.z));
                    else if (dz > 0)
                    {
                        if (origin.z - dz >= -2) cells.Add((x, origin.z - dz));
                        if (origin.z + dz <= +2) cells.Add((x, origin.z + dz));
                    }
                }
                return cells;
            }
            var fCol1 = OffsetToCell(drs8Guards[2].FinalPosition.X - Center.X);
            var fCol2 = OffsetToCell(drs8Guards[3].FinalPosition.X - Center.X);
            var fRow1 = OffsetToCell(drs8Guards[0].FinalPosition.Z - Center.Z);
            var fRow2 = OffsetToCell(drs8Guards[1].FinalPosition.Z - Center.Z);
            foreach (var s2 in CellsAtManhattan((0, drs8SafespotZOffset), state.SecondEdict))
            {
                if (s2.x == fCol1 || s2.x == fCol2)
                    continue;
                foreach (var s1 in CellsAtManhattan(s2, state.FirstEdict))
                {
                    if (s1.z == fRow1 || s1.z == fRow2)
                        continue;
                    state.Safespots.Add(CellCenter(s1.x, s1.z));
                    state.Safespots.Add(CellCenter(s2.x, s2.z));
                    state.Safespots.Add(CellCenter(0, drs8SafespotZOffset));
                    break;
                }
                if (state.Safespots.Count > 0)
                    break;
            }
        }
        var from = viewer.Actor.Position;
        var safe = true;
        for (var i = DrsPart2Count("QueensEdict") / 2; i < state.Safespots.Count; ++i)
        {
            var p = state.Safespots[i];
            yield return (from, p, safe);
            from = p;
            safe = false;
        }
    }

    internal IEnumerable<Vector3> Drs8MaelstromBallLightnings()
        => !IsDrs8 || !Active || !DrsPart2Has("MaelstromsBolt")
            ? []
            : Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2FB0u && !a.Actor.Dead).Select(a => a.Actor.Position);

    internal IEnumerable<Vector3> Drs8MaelstromDomes()
        => !IsDrs8 || !Active || !DrsPart2Has("MaelstromsBolt")
            ? []
            : Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EB12Cu).Select(a => a.Actor.Position);

    private IEnumerable<BozjaZone> Drs8Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart2Has(rule.Component))
            yield break;
        var idx = 0;
        foreach (var a in Drs8Visible(viewer, rule))
            if (a.Risky && a.Cast.Shape != null)
                yield return new($"drs8/{rule.Component}/{idx++}", rule.Component, a.Cast.Activation,
                    a.Cast.Shape, a.Cast.Origin, a.Cast.Rotation);
    }

    private IEnumerable<BozjaEye> Drs8Eyes(BozjaActor viewer)
    {
        var comp = DrsPart2Has("QueensShot") ? "QueensShot" : DrsPart2Has("TurretsTourUnseen") ? "TurretsTourUnseen" : null;
        if (comp == null || !drs8Weakpoints.TryGetValue(viewer.Actor.Id, out var angle))
            yield break;
        var casters = comp == "QueensShot" ? drs8QueensShotCasters : drs8TurretsUnseenCasters;
        BozjaActor? selected = null;
        var minRem = float.MaxValue;
        foreach (var c in casters)
        {
            var inShape = comp == "QueensShot"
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
            yield return new(-410000 - selected.BirthOrder, selected.Actor.Position, Activation(selected),
                Inverted: true, Forward: angle, Range: 60f, Rule: rule);
        }
    }
}
