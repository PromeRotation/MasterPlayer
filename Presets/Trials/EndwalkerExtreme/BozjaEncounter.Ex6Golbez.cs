using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private readonly List<int> ex6GaleSides = []; // 0=S, 1=E, 2=N, 3=W
    private readonly List<BozjaActor>[] ex6GaleSpheres = [[], [], [], []];
    private int ex6GaleNumCasts;

    private readonly List<EwExBait> ex6VoidMeteorBaits = [];
    private int ex6AzdajaMechanic; // 0=Unknown, 1=CircleStack, 2=DonutSpread
    private readonly int[] ex6FlamesStacks = new int[64];
    private ulong ex6FlamesForbidden;

    private readonly List<EwExSpreadEntry> ex6BurningSpreads = [];
    private readonly List<EwExStackEntry> ex6ImmolatingStacks = [];
    private readonly List<EwExStackEntry> ex6VoidBlizzardStacks = [];
    private readonly List<EwExStackEntry> ex6VoidAeroStacks = [];
    private readonly List<EwExStackEntry> ex6VoidTornadoStacks = [];
    private readonly List<EwExStackEntry> ex6QuasarStacks = [];

    private BozjaActor? ex6DragonSource;
    private DateTime ex6DragonActivation;
    private readonly List<EwExSpreadEntry> ex6DoubleMeteorSpreads = [];
    private ulong ex6ExplosionForbidden;
    private BozjaActor? ex6TowerTH;
    private BozjaActor? ex6TowerDD;
    private bool ex6ExplosionDone;
    private readonly List<EwExBait> ex6CauterizeBaits = [];

    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> ex6VoidStardust = [];
    private int ex6EventideMechanic; // 0=None, 1=Parties, 2=Roles

    internal int Ex6GaleNumCasts => ex6GaleNumCasts;
    internal bool Ex6VoidStacksActive => ex6VoidAeroStacks.Count > 0 || ex6VoidTornadoStacks.Count > 0;
    internal bool Ex6ShadeStacksActive => ex6BurningSpreads.Count > 0 || ex6ImmolatingStacks.Count > 0;
    internal bool Ex6ExplosionDone => ex6ExplosionDone;
    internal bool Ex6DoubleMeteorActive => ex6DoubleMeteorSpreads.Count > 0;
    internal bool Ex6QuasarActive => ex6QuasarStacks.Count > 0;

    private static readonly GeometryTemplate Ex6GaleRect = RayRectangleTemplate.Symmetric(5f, 30f);
    private static readonly GeometryTemplate Ex6PhasesCone = new FanTemplate(22f, MathF.PI);
    private static readonly GeometryTemplate Ex6FlamesRect = RayRectangleTemplate.Symmetric(6f, 50f);
    private static readonly GeometryTemplate Ex6CauterizeRect = RayRectangleTemplate.Symmetric(12f, 50f);

    private void ClearEwEx6()
    {
        ex6GaleSides.Clear();
        for (var i = 0; i < 4; ++i) ex6GaleSpheres[i].Clear();
        ex6GaleNumCasts = 0;
        ex6VoidMeteorBaits.Clear();
        ex6AzdajaMechanic = 0;
        Array.Clear(ex6FlamesStacks);
        ex6FlamesForbidden = 0;
        ex6BurningSpreads.Clear();
        ex6ImmolatingStacks.Clear();
        ex6VoidBlizzardStacks.Clear();
        ex6VoidAeroStacks.Clear();
        ex6VoidTornadoStacks.Clear();
        ex6QuasarStacks.Clear();
        ex6DragonSource = null;
        ex6DragonActivation = default;
        ex6DoubleMeteorSpreads.Clear();
        ex6ExplosionForbidden = 0;
        ex6TowerTH = null;
        ex6TowerDD = null;
        ex6ExplosionDone = false;
        ex6CauterizeBaits.Clear();
        ex6VoidStardust.Clear();
        ex6EventideMechanic = 0;
    }

    private void ClearEwEx6Rule(string name)
    {
        switch (name)
        {
            case "GaleSphere":
                ex6GaleSides.Clear();
                for (var i = 0; i < 4; ++i) ex6GaleSpheres[i].Clear();
                ex6GaleNumCasts = 0;
                break;
            case "VoidMeteor": ex6VoidMeteorBaits.Clear(); break;
            case "AzdajasShadow": ex6AzdajaMechanic = 0; break;
            case "FlamesOfEventide": Array.Clear(ex6FlamesStacks); ex6FlamesForbidden = 0; break;
            case "BurningShade": ex6BurningSpreads.Clear(); break;
            case "ImmolatingShade": ex6ImmolatingStacks.Clear(); break;
            case "VoidBlizzard": ex6VoidBlizzardStacks.Clear(); break;
            case "VoidAero": ex6VoidAeroStacks.Clear(); break;
            case "VoidTornado": ex6VoidTornadoStacks.Clear(); break;
            case "DragonsDescent": ex6DragonSource = null; ex6DragonActivation = default; break;
            case "DoubleMeteor": ex6DoubleMeteorSpreads.Clear(); break;
            case "Explosion":
                ex6ExplosionForbidden = 0;
                ex6TowerTH = null;
                ex6TowerDD = null;
                ex6ExplosionDone = false;
                break;
            case "Cauterize": ex6CauterizeBaits.Clear(); break;
            case "VoidStardust": ex6VoidStardust.Clear(); break;
            case "AbyssalQuasar": ex6QuasarStacks.Clear(); break;
            case "EventideFallTriad": ex6EventideMechanic = 0; break;
        }
    }

    private void UpdateEwEx6() { }

    private void EwEx6ActorCreated(BozjaActor actor) { }

    private void ReplayEwEx6Rule(BozjaRule rule)
    {
        if (rule.Component == "FlamesOfEventide")
        {
            foreach (var actor in Actors.Values)
                foreach (var s in actor.Statuses.OfType<ReplayStatus>())
                    EwEx6Status(actor, s, true, rule);
        }
        else if (rule.Component == "AzdajasShadow" && Primary?.Cast is { ActionId: 33912u or 33913u })
        {
            StartEwEx6Rule(Primary, rule);
        }
        else if (rule.Component == "Cauterize")
        {
            foreach (var actor in Actors.Values)
                if (actor.ObservedTether.Id == 17u)
                    EwEx6Tether(actor, actor.ObservedTether, false, rule);
        }
    }

    private void EwEx6Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (status.Id != 3573u || (onlyRule != null && onlyRule.Component != "FlamesOfEventide") || !EwExHas("FlamesOfEventide"))
            return;
        var slot = SbExSlot(actor);
        if (slot is < 0 or >= 64) return;
        if (gain)
        {
            ex6FlamesStacks[slot] = status.Param;
            if (status.Param >= 2) ex6FlamesForbidden |= 1UL << slot;
        }
        else
        {
            ex6FlamesStacks[slot] = 0;
            ex6FlamesForbidden &= ~(1UL << slot);
        }
    }

    private void EwEx6Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (!lost && tether.Id == 17u && (onlyRule == null || onlyRule.Component == "Cauterize") && EwExHas("Cauterize")
            && Actors.GetValueOrDefault(tether.Target) is { } target)
        {
            ex6CauterizeBaits.Add(new(source, target, Ex6CauterizeRect, default));
        }
    }

    private void EwEx6Icon(BozjaActor actor, uint icon)
    {
        switch (icon)
        {
            case 344u when EwExHas("VoidMeteor") && Primary != null:
                ex6VoidMeteorBaits.Add(new(Primary, actor, new CircleTemplate(6f), default));
                break;
            case 474u:
                if (EwExHas("DragonsDescent"))
                {
                    ex6DragonSource = actor;
                    ex6DragonActivation = Now.AddSeconds(8.2f);
                }
                if (EwExHas("Explosion"))
                {
                    var slot = SbExSlot(actor);
                    if (slot >= 0) ex6ExplosionForbidden |= 1UL << slot;
                }
                break;
            case 473u:
                if (EwExHas("DoubleMeteor"))
                    ex6DoubleMeteorSpreads.Add(new(actor, 15f, Now.AddSeconds(11.1d)));
                if (EwExHas("Explosion"))
                {
                    var slot = SbExSlot(actor);
                    if (slot >= 0) ex6ExplosionForbidden |= 1UL << slot;
                }
                break;
        }
    }

    private static int Ex6GaleCastOrder(uint aid) => aid switch
    {
        33880u => 0,
        33881u => 1,
        33882u => 2,
        33883u => 3,
        _ => -1,
    };

    private bool StartEwEx6Rule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "GaleSphere":
            {
                var order = Ex6GaleCastOrder(cast.ActionId);
                if (order >= 0) ex6GaleSpheres[order].Add(actor);
                return true;
            }
            case "AzdajasShadow":
                if (cast.ActionId == 33912u) ex6AzdajaMechanic = 1;
                else if (cast.ActionId == 33913u) ex6AzdajaMechanic = 2;
                return true;
            case "BurningShade":
                if (cast.ActionId == 33940u && Actors.GetValueOrDefault(cast.TargetId) is { } bs)
                    ex6BurningSpreads.Add(new(bs, 5f, AllianceRaidwideActivation(actor)));
                return true;
            case "ImmolatingShade":
                if (cast.ActionId == 33942u && Actors.GetValueOrDefault(cast.TargetId) is { } ims)
                    ex6ImmolatingStacks.Add(new(ims, 6f, AllianceRaidwideActivation(actor), 4, 4, 0));
                return true;
            case "VoidBlizzard":
                if (cast.ActionId == 33890u && Actors.GetValueOrDefault(cast.TargetId) is { } vb)
                    ex6VoidBlizzardStacks.Add(new(vb, 6f, AllianceRaidwideActivation(actor), 4, 4, 0));
                return true;
            case "VoidAero":
                if (cast.ActionId == 33884u && Actors.GetValueOrDefault(cast.TargetId) is { } va)
                    ex6VoidAeroStacks.Add(new(va, 3f, AllianceRaidwideActivation(actor), 2, 2, 0));
                return true;
            case "VoidTornado":
                if (cast.ActionId == 33885u && Actors.GetValueOrDefault(cast.TargetId) is { } vt)
                    ex6VoidTornadoStacks.Add(new(vt, 6f, AllianceRaidwideActivation(actor), 4, 4, 0));
                return true;
            case "AbyssalQuasar":
                if (cast.ActionId == 33963u && Actors.GetValueOrDefault(cast.TargetId) is { } aq)
                    ex6QuasarStacks.Add(new(aq, 3f, AllianceRaidwideActivation(actor), 2, 2, 0));
                return true;
            case "Explosion":
                if (cast.ActionId == 33949u) ex6TowerTH = actor;
                else if (cast.ActionId == 33950u) ex6TowerDD = actor;
                return true;
            case "VoidStardust":
                if (cast.ActionId == 33958u) ex6VoidStardust.Add((cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                else if (cast.ActionId == 33960u) ex6VoidStardust.Add((cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor, 2.9f)));
                return true;
            case "EventideFallTriad":
                if (cast.ActionId == 33925u) ex6EventideMechanic = 1;
                else if (cast.ActionId == 33920u) ex6EventideMechanic = 2;
                return true;
            case "Terrastorm":
            case "LingeringSpark":
            case "PhasesOfTheBladeFront":
            case "PhasesOfTheBladeBack":
            case "ArcticAssault":
            case "PhasesOfTheShadowFront":
            case "PhasesOfTheShadowBack":
            case "RisingBeacon":
            case "RisingRing":
            {
                var shape = Ex6SimpleShape(cast.ActionId);
                if (shape != null)
                    Casts.Add(EwExMakeCast(rule, actor, shape, cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                return true;
            }
        }
        return false;
    }

    private static GeometryTemplate? Ex6SimpleShape(uint aid) => aid switch
    {
        33894u => new CircleTemplate(16f),
        33898u => new CircleTemplate(5f),
        34523u or 34546u or 34535u or 34543u => Ex6PhasesCone,
        33889u => RayRectangleTemplate.Symmetric(15f, 15f),
        34540u => new CircleTemplate(10f),
        34541u => new DonutTemplate(6f, 22f),
        _ => null,
    };

    private bool FinishEwEx6Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "GaleSphere":
            {
                var order = Ex6GaleCastOrder(spell.ActionId);
                if (order >= 0) ex6GaleSpheres[order].Remove(actor);
                if (order >= ex6GaleNumCasts) ex6GaleNumCasts = order + 1;
                return true;
            }
            case "AzdajasShadow":
            case "VoidStardust":
            case "EventideFallTriad":
                return true;
            case "BurningShade":
                ex6BurningSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "ImmolatingShade":
                ex6ImmolatingStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "VoidBlizzard":
                ex6VoidBlizzardStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "VoidAero":
                ex6VoidAeroStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "VoidTornado":
                ex6VoidTornadoStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "AbyssalQuasar":
                ex6QuasarStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "Explosion":
                if (spell.ActionId == 33949u) { ex6TowerTH = null; ex6ExplosionDone = true; }
                else if (spell.ActionId == 33950u) { ex6TowerDD = null; ex6ExplosionDone = true; }
                return true;
        }
        return false;
    }

    private void EwEx6Effect(BozjaActor caster, uint action, ulong target)
    {
        switch (action)
        {
            case 33894u when EwExHas("Terrastorm"): IncEwExCount("Terrastorm"); break;
            case 33898u when EwExHas("LingeringSpark"): IncEwExCount("LingeringSpark"); break;
            case 34523u when EwExHas("PhasesOfTheBladeFront"): IncEwExCount("PhasesOfTheBladeFront"); break;
            case 34546u when EwExHas("PhasesOfTheBladeBack"): IncEwExCount("PhasesOfTheBladeBack"); break;
            case 33874u when EwExHas("GaleSphere"): ex6GaleSides.Add(0); break;
            case 33872u when EwExHas("GaleSphere"): ex6GaleSides.Add(1); break;
            case 33871u when EwExHas("GaleSphere"): ex6GaleSides.Add(2); break;
            case 33873u when EwExHas("GaleSphere"): ex6GaleSides.Add(3); break;
            case 33889u when EwExHas("ArcticAssault"): IncEwExCount("ArcticAssault"); break;
            case 33969u when EwExHas("VoidMeteor"): IncEwExCount("VoidMeteor"); break;
            case 34586u or 34512u or 33908u or 34587u or 34715u or 33980u when EwExHas("BlackFang"): IncEwExCount("BlackFang"); break;
            case 33915u when EwExHas("FlamesOfEventide"): IncEwExCount("FlamesOfEventide"); break;
            case 34535u when EwExHas("PhasesOfTheShadowFront"): IncEwExCount("PhasesOfTheShadowFront"); break;
            case 34543u when EwExHas("PhasesOfTheShadowBack"): IncEwExCount("PhasesOfTheShadowBack"); break;
            case 34540u when EwExHas("RisingBeacon"): IncEwExCount("RisingBeacon"); break;
            case 34541u when EwExHas("RisingRing"): IncEwExCount("RisingRing"); break;
            case 33944u when EwExHas("DragonsDescent"): IncEwExCount("DragonsDescent"); break;
            case 33975u or 34700u when EwExHas("DoubleMeteor"):
                ex6DoubleMeteorSpreads.RemoveAll(s => s.Target.Actor.Id == target);
                break;
            case 33954u when EwExHas("Cauterize"): IncEwExCount("Cauterize"); break;
            case 33958u or 33962u when EwExHas("VoidStardust"):
                IncEwExCount("VoidStardust");
                if (ex6VoidStardust.Count != 0) ex6VoidStardust.RemoveAt(0);
                break;
        }
    }

    private IEnumerable<EwExBait> Ex6FlamesBaits()
    {
        if (Primary == null) yield break;
        var target = Actors.GetValueOrDefault(Primary.Actor.TargetId);
        if (target != null)
            yield return new(Primary, target, Ex6FlamesRect, default);
    }

    private IEnumerable<BozjaAoe> EwEx6Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "GaleSphere":
                if (ex6GaleNumCasts < 4)
                {
                    foreach (var s in ex6GaleSpheres[ex6GaleNumCasts])
                    {
                        var rot = s.Cast?.Rotation ?? s.Actor.Rotation;
                        var act = s.RawCast != null ? AllianceRaidwideActivation(s) : default;
                        yield return new(EwExMakeCast(rule, s, Ex6GaleRect, SbExQuantized(s.Actor.Position), rot, act), false);
                    }
                }
                yield break;
            case "VoidMeteor":
                foreach (var a in EwExBaitVisible(viewer, rule, ex6VoidMeteorBaits, true)) yield return a;
                yield break;
            case "FlamesOfEventide":
                foreach (var a in EwExBaitVisible(viewer, rule, Ex6FlamesBaits(), false)) yield return a;
                yield break;
            case "Cauterize":
                foreach (var a in EwExBaitVisible(viewer, rule, ex6CauterizeBaits, false)) yield return a;
                yield break;
            case "VoidStardust":
                if (Primary != null && ex6VoidStardust.Count > 0)
                {
                    var max = Math.Min(ex6VoidStardust.Count, 12);
                    var shape = new CircleTemplate(6f);
                    for (var i = 0; i < max; ++i)
                    {
                        var a = ex6VoidStardust[i];
                        var danger = i < 2 && ex6VoidStardust.Count > 2;
                        yield return new(EwExMakeCast(rule, Primary, shape, a.Origin, a.Rotation, a.Activation), danger);
                    }
                }
                yield break;
        }
    }

    private IEnumerable<BozjaHint> EwEx6Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "VoidMeteor":
                foreach (var h in EwExBaitHints(viewer, ex6VoidMeteorBaits, true, 0)) yield return h;
                yield break;
            case "FlamesOfEventide":
                if (Primary != null)
                {
                    var baits = Ex6FlamesBaits().ToArray();
                    if (Primary.Actor.TargetId == viewer.Actor.Id)
                    {
                        var slot = SbExSlot(viewer);
                        if (slot is >= 0 and < 64 && ex6FlamesStacks[slot] >= 2)
                            yield return new("Pass aggro!", true);
                        var dirAngle = SbExAngleFromDirection(viewer.Actor.Position.X - Primary.Actor.Position.X, viewer.Actor.Position.Z - Primary.Actor.Position.Z);
                        var (sin, cos) = EwExDir(dirAngle);
                        if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer)
                            && SbExRectCheck(p.Actor.Actor.Position, Primary.Actor.Position, sin, cos, 50f, 0f, 3f)))
                            yield return new("GTFO from raid!", true);
                    }
                    else if (baits.Length > 0)
                    {
                        if (EwExBaitContains(baits[0], viewer.Actor.Position, false))
                            yield return new("GTFO from tank!", true);
                        var vSlot = SbExSlot(viewer);
                        if (vSlot is >= 0 and < 64 && ex6FlamesStacks[vSlot] < 2 && EwExTank(viewer)
                            && Party.FirstOrDefault(p => p.EntityId == Primary.Actor.TargetId) is { } mainTank
                            && mainTank.Slot is >= 0 and < 64 && ex6FlamesStacks[mainTank.Slot] >= 2)
                            yield return new("Taunt!", true);
                    }
                }
                yield break;
            case "BurningShade":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ex6BurningSpreads)) yield return h;
                yield break;
            case "ImmolatingShade":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex6ImmolatingStacks, [])) yield return h;
                yield break;
            case "VoidBlizzard":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex6VoidBlizzardStacks, [])) yield return h;
                yield break;
            case "VoidAero":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex6VoidAeroStacks, [])) yield return h;
                yield break;
            case "VoidTornado":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex6VoidTornadoStacks, [])) yield return h;
                yield break;
            case "AbyssalQuasar":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex6QuasarStacks, [])) yield return h;
                yield break;
            case "DoubleMeteor":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ex6DoubleMeteorSpreads)) yield return h;
                yield break;
            case "DragonsDescent":
                if (ex6DragonSource != null && !ReferenceEquals(ex6DragonSource, viewer))
                {
                    var dx = viewer.Actor.Position.X - ex6DragonSource.Actor.Position.X;
                    var dz = viewer.Actor.Position.Z - ex6DragonSource.Actor.Position.Z;
                    var dist = MathF.Sqrt(dx * dx + dz * dz);
                    var px = dist > 0f ? viewer.Actor.Position.X + 13f * (dx / dist) : viewer.Actor.Position.X;
                    var pz = dist > 0f ? viewer.Actor.Position.Z + 13f * (dz / dist) : viewer.Actor.Position.Z;
                    if (MathF.Abs(px - 100f) > 15f || MathF.Abs(pz - 100f) > 15f)
                        yield return new("About to be knocked into danger!", true);
                }
                yield break;
            case "Explosion":
            {
                var slot = SbExSlot(viewer);
                var forbidden = slot >= 0 && (ex6ExplosionForbidden & (1UL << slot)) != 0;
                var isSupport = EwExSupport(viewer);
                var tower = forbidden ? null : isSupport ? ex6TowerTH : ex6TowerDD;
                if (tower != null)
                    yield return new("Soak the tower!", !SbExInCircle(viewer.Actor.Position, tower.Actor.Position, 4f));
                yield break;
            }
            case "Cauterize":
                foreach (var h in EwExBaitHints(viewer, ex6CauterizeBaits, false, 0)) yield return h;
                yield break;
        }
    }

    private IEnumerable<string> EwEx6GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "GaleSphere":
                if (ex6GaleSides.Count > ex6GaleNumCasts)
                {
                    static string SideName(int s) => s switch { 0 => "S", 1 => "E", 2 => "N", _ => "W" };
                    yield return $"Order: {string.Join(" -> ", ex6GaleSides.Skip(ex6GaleNumCasts).Select(SideName))}";
                }
                yield break;
            case "AzdajasShadow":
                if (ex6AzdajaMechanic != 0)
                    yield return $"Next mechanic: {(ex6AzdajaMechanic == 1 ? "out -> stack" : "in -> spread")}";
                yield break;
            case "EventideFallTriad":
                if (ex6EventideMechanic != 0)
                    yield return $"Stack by: {(ex6EventideMechanic == 1 ? "Parties" : "Roles")}";
                yield break;
        }
    }

    private IEnumerable<BozjaZone> EwEx6Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "GaleSphere":
                if (ex6GaleNumCasts < 4)
                {
                    var spheres = ex6GaleSpheres[ex6GaleNumCasts];
                    for (var i = 0; i < spheres.Count; ++i)
                    {
                        var s = spheres[i];
                        yield return new($"ewex/gale/{ex6GaleNumCasts}/{i}", rule.Component, s.RawCast != null ? AllianceRaidwideActivation(s) : default,
                            Ex6GaleRect, SbExQuantized(s.Actor.Position), s.Cast?.Rotation ?? s.Actor.Rotation);
                    }
                }
                yield break;
            case "VoidMeteor":
                foreach (var z in EwExBaitNavigation(viewer, rule, ex6VoidMeteorBaits, true)) yield return z;
                yield break;
            case "FlamesOfEventide":
                foreach (var z in EwExBaitNavigation(viewer, rule, Ex6FlamesBaits(), false)) yield return z;
                yield break;
            case "BurningShade":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ex6BurningSpreads)) yield return z;
                yield break;
            case "ImmolatingShade":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex6ImmolatingStacks, [])) yield return z;
                yield break;
            case "VoidBlizzard":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex6VoidBlizzardStacks, [])) yield return z;
                yield break;
            case "VoidAero":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex6VoidAeroStacks, [])) yield return z;
                yield break;
            case "VoidTornado":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex6VoidTornadoStacks, [])) yield return z;
                yield break;
            case "AbyssalQuasar":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex6QuasarStacks, [])) yield return z;
                yield break;
            case "DoubleMeteor":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ex6DoubleMeteorSpreads)) yield return z;
                yield break;
            case "Cauterize":
                foreach (var z in EwExBaitNavigation(viewer, rule, ex6CauterizeBaits, false)) yield return z;
                yield break;
            case "VoidStardust":
            {
                var max = Math.Min(ex6VoidStardust.Count, 12);
                var shape = new CircleTemplate(6f);
                for (var i = 0; i < max; ++i)
                {
                    var a = ex6VoidStardust[i];
                    yield return new($"ewex/stardust/{i}", rule.Component, a.Activation, shape, a.Origin, a.Rotation);
                }
                yield break;
            }
        }
    }

    private IEnumerable<BozjaDamage> EwEx6Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DoubleMeteor":
                foreach (var d in EwExUniformStackSpreadDamage([], ex6DoubleMeteorSpreads)) yield return d;
                yield break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> EwEx6ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "VoidMeteor":
                foreach (var o in EwExBaitOutlines(viewer, rule, ex6VoidMeteorBaits, true)) yield return o;
                yield break;
            case "FlamesOfEventide":
                foreach (var o in EwExBaitOutlines(viewer, rule, Ex6FlamesBaits(), false)) yield return o;
                yield break;
            case "BurningShade":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ex6BurningSpreads)) yield return o;
                yield break;
            case "ImmolatingShade":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex6ImmolatingStacks, [])) yield return o;
                yield break;
            case "VoidBlizzard":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex6VoidBlizzardStacks, [])) yield return o;
                yield break;
            case "VoidAero":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex6VoidAeroStacks, [])) yield return o;
                yield break;
            case "VoidTornado":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex6VoidTornadoStacks, [])) yield return o;
                yield break;
            case "AbyssalQuasar":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex6QuasarStacks, [])) yield return o;
                yield break;
            case "DoubleMeteor":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ex6DoubleMeteorSpreads)) yield return o;
                yield break;
            case "Explosion":
            {
                var slot = SbExSlot(viewer);
                var forbidden = slot >= 0 && (ex6ExplosionForbidden & (1UL << slot)) != 0;
                var isSupport = EwExSupport(viewer);
                if (ex6TowerTH != null)
                    yield return (EwExMakeCast(rule, ex6TowerTH, new CircleTemplate(4f), ex6TowerTH.Actor.Position, 0f, default), !forbidden && isSupport);
                if (ex6TowerDD != null)
                    yield return (EwExMakeCast(rule, ex6TowerDD, new CircleTemplate(4f), ex6TowerDD.Actor.Position, 0f, default), !forbidden && !isSupport);
                yield break;
            }
            case "Cauterize":
                foreach (var o in EwExBaitOutlines(viewer, rule, ex6CauterizeBaits, false)) yield return o;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> EwEx6ForegroundLines(BozjaActor viewer, BozjaRule rule) => [];

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EwEx6ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "VoidMeteor":
                foreach (var p in EwExBaitImportantPlayers(ex6VoidMeteorBaits)) yield return p;
                yield break;
            case "FlamesOfEventide":
                foreach (var p in EwExBaitImportantPlayers(Ex6FlamesBaits())) yield return p;
                yield break;
            case "BurningShade":
                foreach (var s in ex6BurningSpreads) yield return (s.Target, true, null);
                yield break;
            case "ImmolatingShade":
                foreach (var s in ex6ImmolatingStacks) yield return (s.Target, false, null);
                yield break;
            case "VoidBlizzard":
                foreach (var s in ex6VoidBlizzardStacks) yield return (s.Target, false, null);
                yield break;
            case "VoidAero":
                foreach (var s in ex6VoidAeroStacks) yield return (s.Target, false, null);
                yield break;
            case "VoidTornado":
                foreach (var s in ex6VoidTornadoStacks) yield return (s.Target, false, null);
                yield break;
            case "AbyssalQuasar":
                foreach (var s in ex6QuasarStacks) yield return (s.Target, false, null);
                yield break;
            case "DoubleMeteor":
                foreach (var s in ex6DoubleMeteorSpreads) yield return (s.Target, true, null);
                yield break;
            case "Cauterize":
                foreach (var p in EwExBaitImportantPlayers(ex6CauterizeBaits)) yield return p;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> EwEx6Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "DragonsDescent" && ex6DragonSource != null && !ReferenceEquals(viewer, ex6DragonSource))
        {
            var from = viewer.Actor.Position;
            var origin = ex6DragonSource.Actor.Position;
            if (from.X != origin.X || from.Z != origin.Z)
                yield return (from, Ex3AwayFromSource(from, origin, 13f));
        }
    }
}
