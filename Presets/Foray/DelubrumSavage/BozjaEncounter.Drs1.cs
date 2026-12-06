using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate Drs1ArenaChangeDonut = new DonutTemplate(25f, 30f);
    private static readonly GeometryTemplate Drs1ActOfMercyShape = new DungeonCrossTemplate(50f, 4f);
    private static readonly GeometryTemplate Drs1BalefulSwatheShape = new ThaleiaBackRectTemplate(50f, 50f, -5f);
    private static readonly GeometryTemplate Drs1MercyCone = new FanTemplate(50f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Drs1MercifulArcCone = new FanTemplate(12f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Drs1DeadIronCone = new FanTemplate(50f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Drs1OnslaughtCone = new FanTemplate(10f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Drs1FirestormRect = RayRectangleTemplate.Symmetric(20f, 50f);

    private bool drs1Reduced;
    private bool drs1ActOfMercyActive;
    private DateTime drs1ActOfMercyAct;
    private bool drs1BalefulSwatheActive;
    private DateTime drs1BalefulSwatheAct;
    private (Vector3 Position, DateTime Activation)? drs1MercifulMoonEye;
    private readonly List<BozjaAoe> drs1Mercies = [];
    internal int Drs1MercyCount => drs1Mercies.Count;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> drs1MercifulArcBaits = [];
    internal bool Drs1HasMercifulArcBait => drs1MercifulArcBaits.Count > 0;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> drs1DeadIronBaits = [];
    private readonly BozjaActor?[] drs1ChainPartners = new BozjaActor?[64];
    private bool drs1BalefulBladeActive;
    private bool drs1BalefulBladePhantomEdge;
    private DateTime drs1BalefulBladeAct;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, ulong ActorId)> drs1Firestorms = [];

    private void ClearDrs1()
    {
        drs1Reduced = false;
        seekerHostArena = null;
        ClearDrs1PhaseState();
    }

    private void ClearDrs1PhaseState()
    {
        drs1ActOfMercyActive = false;
        drs1ActOfMercyAct = default;
        drs1BalefulSwatheActive = false;
        drs1BalefulSwatheAct = default;
        drs1MercifulMoonEye = null;
        drs1Mercies.Clear();
        drs1MercifulArcBaits.Clear();
        drs1DeadIronBaits.Clear();
        Array.Clear(drs1ChainPartners);
        drs1BalefulBladeActive = false;
        drs1BalefulBladePhantomEdge = false;
        drs1BalefulBladeAct = default;
        drs1Firestorms.Clear();
    }

    private void ClearDrs1Rule(string name)
    {
        switch (name)
        {
            case "ActOfMercy":
                drs1ActOfMercyActive = false;
                break;
            case "BalefulSwathe":
                drs1BalefulSwatheActive = false;
                break;
            case "MercifulMoon":
                drs1MercifulMoonEye = null;
                break;
            case "MercyFourfold":
                drs1Mercies.Clear();
                break;
            case "MercifulArc":
                drs1MercifulArcBaits.Clear();
                break;
            case "DeadIron":
                drs1DeadIronBaits.Clear();
                break;
            case "BurningChains":
                Array.Clear(drs1ChainPartners);
                break;
            case "BalefulBlade":
                drs1BalefulBladeActive = false;
                break;
            case "BalefulFirestorm":
                drs1Firestorms.Clear();
                break;
        }
    }

    private void TransitionDrs1Phase(int nextPhase)
    {
        DrsPart1Timeline?.Stop();
        drsPart1ActiveRules.Clear();
        drsPart1Counts.Clear();
        Casts.Clear();
        ResetAllStacks();
        ClearDrs1PhaseState();
        DrsPart1Phase = nextPhase;
        DrsPart1Timeline = new(this);
        DrsPart1Timeline.Begin();
    }

    private void UpdateDrs1()
    {
        if (Primary == null || Primary.Destroyed || Primary.Actor.Dead || Primary.Actor.Hp == 0)
        {
            Active = false;
            Completed = true;
            DrsPart1Timeline?.Stop();
            Casts.Clear();
            return;
        }

        var nextPhase = DrsPart1Phase switch
        {
            0 when Primary.Actor.Hp <= 1 || Primary.Cast?.ActionId == 23192u => 1,
            1 when Primary.Actor.Hp <= 1 || Primary.Cast?.ActionId == 23193u => 2,
            2 when Primary.Actor.Hp <= 1 || Primary.Cast?.ActionId == 23191u => 3,
            _ => DrsPart1Phase,
        };
        if (nextPhase != DrsPart1Phase)
            TransitionDrs1Phase(nextPhase);
    }

    private void Drs1ActorDeath() { }

    private void Drs1ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x3137u && DrsPart1Has("MercifulMoon"))
            drs1MercifulMoonEye = (actor.Actor.Position, Now.AddSeconds(5.8d));
    }

    private void Drs1MapEffect(byte index, uint state)
    {
        if (index != 0x1B || state != 0x00020001u)
            return;
        Arena = DrsPart1Catalog.Drs1DefaultArena;
        Center = DrsPart1Catalog.Drs1DefaultCenter;
        drsPart1SampleRadius = DelubrumArenas.SeekerDefaultRadius;
        drs1Reduced = true;
        seekerHostArena = null;
        Casts.RemoveAll(c => c.Rule.Component == "ArenaChange");
    }

    private void Drs1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!gain || status.Id != 2056u)
            return;
        if (onlyRule != null && onlyRule.Component != "MercyFourfold")
            return;
        if (onlyRule == null && !DrsPart1Has("MercyFourfold"))
            return;
        var degrees = status.Param switch { 0xF7 => -45f, 0xF8 => -135f, 0xF9 => 45f, 0xFA => 135f, _ => 0f };
        if (degrees == 0f)
            return;
        var rule = onlyRule ?? Definition.Rules.Single(r => r.Component == "MercyFourfold");
        var baseRot = Primary?.Cast?.Rotation ?? actor.Actor.Rotation;
        var rot = WrapAngleDrs(baseRot + degrees * MathConstants.DegToRad);
        var pos = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position);
        var act = Now.AddSeconds(13.4d + 1.7d * drs1Mercies.Count);
        drs1Mercies.Add(new(new(++serial, rule, actor, pos, rot, act) { ShapeOverride = Drs1MercyCone }, false, true));
        if (drs1Mercies.Count > 1)
            UpdateDrs1MercyAoes();
    }

    private void UpdateDrs1MercyAoes()
    {
        if (drs1Mercies.Count == 0)
            return;
        drs1Mercies[0] = drs1Mercies[0] with { Danger = drs1Mercies.Count > 1, Risky = true };
        if (drs1Mercies.Count > 1)
        {
            var delta = WrapAngleDrs(drs1Mercies[0].Cast.Rotation - (drs1Mercies[1].Cast.Rotation + MathF.PI));
            if (MathF.Abs(delta) <= MathConstants.DegToRad)
                drs1Mercies[1] = drs1Mercies[1] with { Risky = false };
        }
    }

    private void Drs1Tether(BozjaActor actor, (uint Id, ulong Target) tether, bool remove, BozjaRule? onlyRule = null)
    {
        if (tether.Id != 128u)
            return;
        if (onlyRule != null && onlyRule.Component != "BurningChains")
            return;
        if (onlyRule == null && !DrsPart1Has("BurningChains"))
            return;
        if (remove)
        {
            SetPartner(actor.Actor.Id, null);
            SetPartner(tether.Target, null);
        }
        else if (Actors.GetValueOrDefault(tether.Target) is { } target)
        {
            SetPartner(actor.Actor.Id, target);
            SetPartner(tether.Target, actor);
        }

        void SetPartner(ulong entityId, BozjaActor? partner)
        {
            var slot = Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot)
                .FirstOrDefault(p => p.EntityId == entityId)?.Slot;
            if (slot is { } s)
                drs1ChainPartners[s] = partner;
        }
    }

    internal BozjaActor? Drs1Partner(BozjaActor viewer)
    {
        var slot = ViewerSlot(viewer);
        return slot is >= 0 and < 64 ? drs1ChainPartners[slot] : null;
    }

    private void Drs1Icon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (Primary == null)
            return;
        var target = Actors.GetValueOrDefault(targetId) ?? actor;
        if (icon == 243u && DrsPart1Has("MercifulArc"))
            drs1MercifulArcBaits.Add((Primary, target, Now.AddSeconds(5.1d)));
        else if (icon == 237u && DrsPart1Has("DeadIron"))
            drs1DeadIronBaits.Add((Primary, target, Now.AddSeconds(4.6d)));
    }

    private bool StartDrs1Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!DrsPart1IsActive(rule.Component))
            return true;
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "ArenaChange":
                if (drs1Reduced)
                    return true;
                Casts.RemoveAll(c => c.Rule == rule);
                Casts.Add(new(++serial, rule, actor, Center, 0f, Activation(actor, 3.8d))
                    { ShapeOverride = Drs1ArenaChangeDonut });
                return true;
            case "IronSplitter":
            {
                var dist = MathF.Sqrt(DistanceSquared(actor.Actor.Position, Center));
                GeometryTemplate[] shapes = dist is < 3f or > 9f and < 11f or > 17f and < 19f
                    ? [new CircleTemplate(4f), new DonutTemplate(8f, 12f), new DonutTemplate(16f, 20f)]
                    : [new DonutTemplate(4f, 8f), new DonutTemplate(12f, 16f), new DonutTemplate(20f, 25f)];
                var qCenter = DungeonEncounter.QuantizedDungeonPosition(Center);
                foreach (var shape in shapes)
                    Casts.Add(new(++serial, rule, actor, qCenter, 0f, Activation(actor)) { ShapeOverride = shape });
                return true;
            }
            case "BalefulBlade":
                drs1BalefulBladePhantomEdge = cast.ActionId == 23231u;
                drs1BalefulBladeActive = true;
                drs1BalefulBladeAct = Activation(actor, 0.1d);
                return true;
            case "MercifulBreeze":
            case "MercifulBlooms":
            case "IronRose":
                return false;
            default:
                return true;
        }
    }

    private bool FinishDrs1Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!DrsPart1IsActive(rule.Component))
            return true;
        switch (rule.Component)
        {
            case "IronSplitter":
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                IncDrsPart1Count("IronSplitter");
                return true;
            case "MercifulBreeze":
            case "MercifulBlooms":
            case "IronRose":
                IncDrsPart1Count(rule.Component);
                return false;
            default:
                return true;
        }
    }

    private void Drs1Effect(BozjaActor caster, uint action, ulong target)
    {
        switch (action)
        {
            case 23347u when DrsPart1Has("VerdantTempest"):
                IncDrsPart1Count("VerdantTempest");
                break;
            case 23247u when DrsPart1Has("ActOfMercy"):
                IncDrsPart1Count("ActOfMercy");
                drs1ActOfMercyActive = false;
                break;
            case 23248u when DrsPart1Has("BalefulSwathe"):
                IncDrsPart1Count("BalefulSwathe");
                drs1BalefulSwatheActive = false;
                break;
            case 23444u when DrsPart1Has("MercyFourfold"):
                IncDrsPart1Count("MercyFourfold");
                if (drs1Mercies.Count > 0)
                {
                    drs1Mercies.RemoveAt(0);
                    UpdateDrs1MercyAoes();
                }
                break;
            case 23241u when DrsPart1Has("MercifulMoon"):
                IncDrsPart1Count("MercifulMoon");
                break;
            case 23252u when DrsPart1Has("MercifulArc"):
                IncDrsPart1Count("MercifulArc");
                if (drs1MercifulArcBaits.Count > 0)
                    drs1MercifulArcBaits.RemoveAt(0);
                break;
            case 23245u when DrsPart1Has("DeadIron"):
                IncDrsPart1Count("DeadIron");
                if (drs1DeadIronBaits.Count > 0)
                    drs1DeadIronBaits.RemoveAt(0);
                break;
            case 23253u when DrsPart1Has("BalefulOnslaught1"):
                IncDrsPart1Count("BalefulOnslaught1");
                break;
            case 23254u when DrsPart1Has("BalefulOnslaught2"):
                IncDrsPart1Count("BalefulOnslaught2");
                break;
            case 23250u when DrsPart1Has("IronImpact"):
                IncDrsPart1Count("IronImpact");
                break;
            case 23243u when DrsPart1Has("BurningChains"):
                IncDrsPart1Count("BurningChains");
                break;
            case 23230u or 23231u when DrsPart1Has("BalefulBlade"):
                IncDrsPart1Count("BalefulBlade");
                drs1BalefulBladeActive = false;
                break;
            case 23255u when DrsPart1Has("BalefulFirestorm"):
            {
                var delay = 7.6d + drs1Firestorms.Count;
                drs1Firestorms.Add((DungeonEncounter.QuantizedDungeonPosition(caster.Actor.Position),
                    caster.Actor.Rotation, Now.AddSeconds(delay), caster.Actor.Id));
                break;
            }
            case 23256u when DrsPart1Has("BalefulFirestorm"):
            {
                var idx = drs1Firestorms.FindIndex(f => f.ActorId == caster.Actor.Id);
                if (idx >= 0)
                {
                    drs1Firestorms.RemoveAt(idx);
                    return;
                }
                IncDrsPart1Count("BalefulFirestorm");
                break;
            }
        }
    }

    private static BozjaCast Drs1BaitView((BozjaActor Source, BozjaActor Target, DateTime Activation) bait, BozjaRule rule, GeometryTemplate shape)
    {
        var delta = bait.Target.Actor.Position - bait.Source.Actor.Position;
        var rot = ReferenceEquals(bait.Source, bait.Target) ? bait.Source.Actor.Rotation : MathF.Atan2(delta.X, delta.Z);
        return new(-(long)bait.Target.Actor.Id, rule, bait.Source, bait.Source.Actor.Position, rot, bait.Activation)
            { ShapeOverride = shape };
    }

    private BozjaCast? Drs1CleaveCast(BozjaRule rule, bool quantizedOrigin = true)
    {
        if (Primary == null || Primary.Actor.Dead || !Primary.Actor.Targetable || Primary.Actor.TargetId == 0)
            return null;
        var target = Actors.GetValueOrDefault(Primary.Actor.TargetId);
        if (target == null)
            return null;
        var delta = target.Actor.Position - Primary.Actor.Position;
        var rot = ReferenceEquals(Primary, target) ? Primary.Actor.Rotation : MathF.Atan2(delta.X, delta.Z);
        var origin = quantizedOrigin ? DungeonEncounter.QuantizedDungeonPosition(Primary.Actor.Position) : Primary.Actor.Position;
        return new(-(long)Primary.Actor.Id, rule, Primary, origin, rot, default)
            { Target = target, ShapeOverride = Drs1OnslaughtCone };
    }

    internal IEnumerable<BozjaCast> Drs1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsDrs1 || !Active || !DrsPart1Has(rule.Component))
            yield break;
        if (rule.Component == "MercifulArc")
        {
            foreach (var b in drs1MercifulArcBaits)
                if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                    yield return Drs1BaitView(b, rule, Drs1MercifulArcCone);
        }
        else if (rule.Component == "DeadIron")
        {
            foreach (var b in drs1DeadIronBaits)
                if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                    yield return Drs1BaitView(b, rule, Drs1DeadIronCone);
        }
        else if (rule.Component is "BalefulOnslaught1" or "BalefulOnslaught2")
        {
            if (Drs1CleaveCast(rule) is { } cleave)
                yield return cleave;
        }
    }

    private IEnumerable<BozjaAoe> Drs1Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component) || Primary == null)
            yield break;
        switch (rule.Component)
        {
            case "ActOfMercy":
                if (drs1ActOfMercyActive)
                    yield return new(new(-1, rule, Primary, Primary.Actor.Position, Primary.Actor.Rotation, drs1ActOfMercyAct)
                        { ShapeOverride = Drs1ActOfMercyShape }, false, true);
                break;
            case "BalefulSwathe":
                if (drs1BalefulSwatheActive)
                {
                    yield return new(new(-1, rule, Primary, Primary.Actor.Position, WrapAngleDrs(Primary.Actor.Rotation + 90f * MathConstants.DegToRad), drs1BalefulSwatheAct)
                        { ShapeOverride = Drs1BalefulSwatheShape }, false, true);
                    yield return new(new(-2, rule, Primary, Primary.Actor.Position, WrapAngleDrs(Primary.Actor.Rotation - 90f * MathConstants.DegToRad), drs1BalefulSwatheAct)
                        { ShapeOverride = Drs1BalefulSwatheShape }, false, true);
                }
                break;
            case "MercyFourfold":
                if (drs1Firestorms.Count != 0)
                    yield break;
                var max = Casts.Any(c => c.Rule.Component == "IronSplitter") ? Math.Min(1, drs1Mercies.Count) : Math.Min(2, drs1Mercies.Count);
                for (var i = 0; i < max; ++i)
                    yield return drs1Mercies[i];
                break;
            case "BalefulFirestorm":
                var fMax = Math.Min(3, drs1Firestorms.Count);
                for (var i = 0; i < fMax; ++i)
                {
                    var f = drs1Firestorms[i];
                    yield return new(new(-(i + 1), rule, Primary, f.Origin, f.Rotation, f.Activation)
                        { ShapeOverride = Drs1FirestormRect }, false, true);
                }
                break;
            case "BalefulBlade":
                if (drs1BalefulBladeActive)
                    yield return new(new(-1, rule, Primary, Center, 0f, drs1BalefulBladeAct)
                        { ShapeOverride = DrsPart1Catalog.BuildDrs1BladeSafeTemplate(drs1BalefulBladePhantomEdge, Center) },
                        Danger: false, Risky: true, SafeColor: true);
                break;
            case "ArenaChange":
            case "MercifulBreeze":
            case "MercifulBlooms":
            case "IronRose":
            case "IronSplitter":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new(c, false, true);
                break;
        }
    }

    internal (Vector3 Position, DateTime Activation)? Drs1GazeEye => DrsPart1Has("MercifulMoon") ? drs1MercifulMoonEye : null;

    internal IEnumerable<BozjaEye> Drs1Eyes()
    {
        if (!IsDrs1 || !Active || !DrsPart1Has("MercifulMoon") || drs1MercifulMoonEye is not { } eye)
            yield break;
        yield return new(-1, eye.Position, eye.Activation, false, 0, 0, false, 60f,
            Definition.Rules.Single(r => r.Component == "MercifulMoon"));
    }

    private IEnumerable<BozjaHint> Drs1Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "MercifulMoon":
                if (drs1MercifulMoonEye is { } eye && eye.Position != viewer.Actor.Position && EyeDanger(new(-1, eye.Position, eye.Activation, false, 0, 0, false, 60f, null), viewer.Actor))
                    yield return new("Turn away from gaze!");
                break;
            case "BurningChains":
                if (Drs1Partner(viewer) != null)
                    yield return new("Break the chains!");
                break;
            case "BalefulBlade":
                if (drs1BalefulBladeActive)
                {
                    var safe = DrsPart1Catalog.BuildDrs1BladeSafeTemplate(drs1BalefulBladePhantomEdge, Center)
                        .Resolve(Center, 0f, null).Contains(viewer.Actor.Position, 0f);
                    yield return new(drs1BalefulBladePhantomEdge ? "Stay in front of barricade!" : "Hide behind barricade!", !safe);
                }
                break;
            case "MercifulArc":
            case "DeadIron":
            {
                var list = rule.Component == "MercifulArc" ? drs1MercifulArcBaits : drs1DeadIronBaits;
                var shape = rule.Component == "MercifulArc" ? Drs1MercifulArcCone : Drs1DeadIronCone;
                var baits = list.Where(b => !b.Source.Actor.Dead).Select(b => (Bait: b, View: Drs1BaitView(b, rule, shape))).ToArray();
                if (baits.Any(b => ReferenceEquals(b.Bait.Target, viewer) && Members().Any(m => !ReferenceEquals(m, viewer)
                    && b.View.Contains(m.Actor.Position))))
                    yield return new("Bait away from raid!");
                if (baits.Any(b => !ReferenceEquals(b.Bait.Target, viewer) && b.View.Contains(viewer.Actor.Position)))
                    yield return new("GTFO from baited aoe!");
                break;
            }
            case "BalefulOnslaught1":
            case "BalefulOnslaught2":
                if (Drs1CleaveCast(rule, quantizedOrigin: false) is { } cleave && cleave.Target != null
                    && !ReferenceEquals(cleave.Target, viewer) && cleave.Contains(DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position)))
                    yield return new("GTFO from cleave!");
                break;
        }
    }

    private IEnumerable<BozjaZone> Drs1Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "ActOfMercy":
            case "BalefulSwathe":
            case "MercyFourfold":
            case "BalefulFirestorm":
            case "ArenaChange":
            case "MercifulBreeze":
            case "MercifulBlooms":
            case "IronRose":
            case "IronSplitter":
            {
                var idx = 0;
                foreach (var a in Drs1Visible(viewer, rule))
                    if (a.Risky)
                        yield return new($"drs1/{rule.Component}/{idx++}", rule.Component, a.Cast.Activation,
                            a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "BalefulBlade":
                if (drs1BalefulBladeActive)
                    yield return new("drs1/blade", rule.Component, drs1BalefulBladeAct,
                        DrsPart1Catalog.BuildDrs1BladeNavTemplate(drs1BalefulBladePhantomEdge, Center), Center, 0f);
                break;
            case "BurningChains":
                if (Drs1Partner(viewer) is { } partner)
                    yield return new("drs1/chains", rule.Component, Now.AddSeconds(10d),
                        new CircleTemplate(MathF.Sqrt(DistanceSquared(partner.Actor.Position, viewer.Actor.Position)) + 1f),
                        partner.Actor.Position, 0f);
                break;
            case "MercifulArc":
            case "DeadIron":
            {
                var list = rule.Component == "MercifulArc" ? drs1MercifulArcBaits : drs1DeadIronBaits;
                var shape = rule.Component == "MercifulArc" ? Drs1MercifulArcCone : Drs1DeadIronCone;
                var halfAngle = rule.Component == "MercifulArc" ? 90f * MathConstants.DegToRad : 30f * MathConstants.DegToRad;
                var idx = 0;
                foreach (var b in list)
                {
                    if (b.Source.Actor.Dead)
                        continue;
                    var view = Drs1BaitView(b, rule, shape);
                    if (!ReferenceEquals(b.Target, viewer))
                    {
                        yield return new($"drs1/{rule.Component}/{idx++}", rule.Component, b.Activation, view.Shape!, view.Origin, view.Rotation);
                    }
                    else
                    {
                        foreach (var m in Members())
                        {
                            if (ReferenceEquals(m, viewer))
                                continue;
                            var delta = m.Actor.Position - view.Origin;
                            yield return new($"drs1/{rule.Component}/{idx}/{m.BirthOrder}", rule.Component, b.Activation,
                                new FanTemplate(100f, halfAngle), view.Origin, MathF.Atan2(delta.X, delta.Z));
                        }
                        ++idx;
                    }
                }
                break;
            }
            case "BalefulOnslaught1":
            case "BalefulOnslaught2":
                if (Drs1CleaveCast(rule) is { } cleave)
                {
                    if (!ReferenceEquals(cleave.Target, viewer))
                    {
                        yield return new($"drs1/{rule.Component}", rule.Component, cleave.Activation, cleave.Shape!, cleave.Origin, cleave.Rotation);
                    }
                    else
                    {
                        foreach (var m in Members())
                        {
                            if (ReferenceEquals(m, viewer))
                                continue;
                            var delta = m.Actor.Position - cleave.Source.Actor.Position;
                            yield return new($"drs1/{rule.Component}/{m.BirthOrder}", rule.Component, cleave.Activation,
                                new FanTemplate(100f, 90f * MathConstants.DegToRad), cleave.Origin, MathF.Atan2(delta.X, delta.Z));
                        }
                    }
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> Drs1Damage(BozjaRule rule)
    {
        if (!DrsPart1Has(rule.Component))
            yield break;
        if (rule.Component is "MercifulArc" or "DeadIron")
        {
            var list = rule.Component == "MercifulArc" ? drs1MercifulArcBaits : drs1DeadIronBaits;
            var active = list.Where(b => !b.Source.Actor.Dead).ToArray();
            if (active.Length > 0)
            {
                var mask = PartyMask(p => active.Any(b => b.Target.Actor.Id == p.Actor.Id));
                if (mask != 0)
                    yield return new(mask, active[0].Activation, "Raidwide");
            }
        }
    }
}
