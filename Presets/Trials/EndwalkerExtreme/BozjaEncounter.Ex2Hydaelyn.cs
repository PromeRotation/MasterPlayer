using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    // HerosSundering
    private (BozjaActor Source, BozjaActor Target, DateTime Activation)? ex2Sundering;
    // MousaScorn
    private (BozjaActor Source, BozjaActor Target, DateTime Activation)? ex2MousaScorn;
    // Crystallize: 0=None, 1=Water, 2=Earth, 3=Ice
    private int ex2CrystallizeElement;
    // Echoes / ShiningSaber
    private readonly List<(BozjaActor Target, DateTime Activation)> ex2EchoesStacks = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> ex2SaberStacks = [];
    // IntermissionAdds
    private readonly HashSet<ulong> ex2ActiveCrystals = [];
    // Lightwave
    private readonly List<BozjaActor> ex2Waves = [];
    private int ex2LightwaveCasts;
    private Vector3 ex2Lw1SafeCrystal, ex2Lw1First, ex2Lw1Second, ex2Lw1Third;
    private Vector3 ex2Lw2SafeCrystal;
    private (Vector3 Pos, float Rot)? ex2Lw2SafeOrigin;
    // ParhelicCircle
    private readonly List<BozjaCast> ex2ParhelicAoes = [];
    // Parhelion
    private readonly List<BozjaActor> ex2CompletedParhelions = [];
    private bool ex2Subparhelions;
    // WeaponTracker
    private enum Ex2Stance { None, Sword, Staff, Chakram }
    private Ex2Stance ex2Stance;
    private BozjaCast? ex2WeaponAoe;

    internal bool Ex2WeaponImminent => ex2WeaponAoe != null;
    internal bool Ex2WeaponIsStaff => ex2Stance == Ex2Stance.Staff;
    internal bool Ex2WeaponIsChakram => ex2Stance == Ex2Stance.Chakram;
    internal bool Ex2CrystallizeNone => ex2CrystallizeElement == 0;
    internal int Ex2PureCrystalCasts => EwExCount("PureCrystal");
    internal int Ex2ExodusCasts => EwExCount("Exodus");
    internal int Ex2AureoleCasts => EwExCount("Aureole");
    internal int Ex2EchoesCasts => EwExCount("Echoes");
    internal int Ex2ArcCasts => EwExCount("InfralateralArc");
    internal int Ex2ParhelicCasts => EwExCount("ParhelicCircle");
    internal int Ex2SpectrumCasts => EwExCount("Spectrum");
    internal int Ex2Lightwave1Casts => EwExHas("Lightwave1") ? ex2LightwaveCasts : 0;
    internal int Ex2Lightwave2Casts => EwExHas("Lightwave2") ? ex2LightwaveCasts : 0;

    internal bool Ex2EchoesDown()
        => !Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x34EEu && a.Actor.Targetable && !a.Actor.Dead);

    private void ClearEx2()
    {
        ex2Sundering = null;
        ex2MousaScorn = null;
        ex2CrystallizeElement = 0;
        ex2EchoesStacks.Clear();
        ex2SaberStacks.Clear();
        ex2ActiveCrystals.Clear();
        ex2Waves.Clear();
        ex2LightwaveCasts = 0;
        ex2Lw1SafeCrystal = ex2Lw1First = ex2Lw1Second = ex2Lw1Third = default;
        ex2Lw2SafeCrystal = default;
        ex2Lw2SafeOrigin = null;
        ex2ParhelicAoes.Clear();
        ex2CompletedParhelions.Clear();
        ex2Subparhelions = false;
        ex2Stance = Ex2Stance.None;
        ex2WeaponAoe = null;
    }

    private void ClearEx2Rule(string name)
    {
        switch (name)
        {
            case "HerosSundering": ex2Sundering = null; break;
            case "MousaScorn": ex2MousaScorn = null; break;
            case "Crystallize": ex2CrystallizeElement = 0; break;
            case "Echoes": ex2EchoesStacks.Clear(); break;
            case "ShiningSaber": ex2SaberStacks.Clear(); break;
            case "IntermissionAdds": ex2ActiveCrystals.Clear(); break;
            case "Lightwave1":
                ex2Waves.Clear();
                ex2LightwaveCasts = 0;
                ex2Lw1SafeCrystal = ex2Lw1First = ex2Lw1Second = ex2Lw1Third = default;
                break;
            case "Lightwave2":
                ex2Waves.Clear();
                ex2LightwaveCasts = 0;
                ex2Lw2SafeCrystal = default;
                ex2Lw2SafeOrigin = null;
                break;
            case "Lightwave3":
                ex2Waves.Clear();
                ex2LightwaveCasts = 0;
                break;
            case "ParhelicCircle": ex2ParhelicAoes.Clear(); break;
            case "Parhelion":
                ex2CompletedParhelions.Clear();
                ex2Subparhelions = false;
                break;
            case "WeaponTracker":
                ex2Stance = Ex2Stance.None;
                ex2WeaponAoe = null;
                break;
        }
    }

    private void ReplayEx2Rule(BozjaRule rule)
    {
        if (rule.Component == "Crystallize" && Primary?.Cast != null)
        {
            ex2CrystallizeElement = Primary.Cast.ActionId switch
            {
                26010u or 28373u => 1,
                26011u or 26014u => 2,
                26012u or 26013u => 3,
                _ => 0,
            };
        }
    }

    private void UpdateEx2()
    {
        if (Active && EndwalkerExtremePhase == 0 && Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x34F0u))
            TransitionEwExPhase(1);

        if (EwExHas("ShiningSaber") && Primary?.Cast != null)
        {
            ex2SaberStacks.Clear();
            if (Actors.GetValueOrDefault(Primary.Actor.TargetId) is { Destroyed: false } target)
                ex2SaberStacks.Add((target, default));
        }

        if (EwExHas("Lightwave1") && ex2Waves.Count == 0)
        {
            foreach (var w in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x233Cu && a.Actor.Position.Z < 71f).OrderBy(a => a.BirthOrder))
                ex2Waves.Add(w);
            if (ex2Waves.Count > 0)
            {
                var leftWave = ex2Waves.Any(w => w.Actor.Position.X < 90f);
                ex2Lw1SafeCrystal = new(leftWave ? 110f : 90f, 0f, 92f);
                ex2Lw1First = new(100f, 0f, 86f);
                ex2Lw1Second = new(leftWave ? 90f : 110f, 0f, 92f);
                ex2Lw1Third = new(100f, 0f, 116f);
            }
        }

        if (EwExHas("Lightwave2") && ex2LightwaveCasts == 4 && Primary?.Cast?.ActionId == 26024u)
        {
            var curOrigin = (Primary.Actor.Position, Primary.Actor.Rotation);
            if (ex2Lw2SafeOrigin != curOrigin)
            {
                ex2Lw2SafeOrigin = curOrigin;
                var candidates = new Vector3[] { new(90f, 0f, 92f), new(110f, 0f, 92f), new(90f, 0f, 110f), new(110f, 0f, 110f) };
                var pRot = Primary.Cast.Rotation ?? Primary.Actor.Rotation;
                ex2Lw2SafeCrystal = candidates.FirstOrDefault(c => !SbExConeCheck(c, Primary.Actor.Position, 40f, pRot, 90f * MathConstants.DegToRad));
            }
        }

        if (EwExHas("Lightwave3") && ex2Waves.Count == 0)
        {
            foreach (var w in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x233Cu &&
                (MathF.Abs(a.Actor.Position.X - 70f) < 1f || MathF.Abs(a.Actor.Position.X - 130f) < 1f
                 || MathF.Abs(a.Actor.Position.Z - 70f) < 1f || MathF.Abs(a.Actor.Position.Z - 130f) < 1f))
                .OrderBy(a => a.BirthOrder))
                ex2Waves.Add(w);
        }
    }

    private void Ex2ActorCreated(BozjaActor actor)
    {
        if (!EwExHas("ParhelicCircle") || EwExRule("ParhelicCircle") is not { } rule)
            return;
        var act = Now.AddSeconds(7.6d);
        var c = Center;
        if (actor.Actor.Oid == 0x1EB24Cu)
        {
            var (sin, cos) = ((float, float))Math.SinCos(actor.Actor.Rotation);
            var dir = c + 17f * new Vector3(sin, 0f, cos);
            var qDir = SbExQuantized(dir);
            ex2ParhelicAoes.Add(EwExMakeCast(rule, actor, new CircleTemplate(6f), SbExQuantized(c), 0f, act));
            for (var i = 1; i < 7; ++i)
                ex2ParhelicAoes.Add(EwExMakeCast(rule, actor, new CircleTemplate(6f), Ex2RotateAround(i * 60f, c, qDir), 0f, act));
        }
        else if (actor.Actor.Oid == 0x1EB24Du)
        {
            var (sin, cos) = ((float, float))Math.SinCos(actor.Actor.Rotation);
            var dir = c + 8f * new Vector3(sin, 0f, cos);
            var qDir = SbExQuantized(dir);
            for (var i = 1; i < 4; ++i)
                ex2ParhelicAoes.Add(EwExMakeCast(rule, actor, new CircleTemplate(6f), Ex2RotateAround(-60f + i * 120f, c, qDir), 0f, act));
        }
    }

    private static Vector3 Ex2RotateAround(float angleDeg, Vector3 origin, Vector3 p)
    {
        var dx = p.X - origin.X;
        var dz = p.Z - origin.Z;
        var (s, c) = ((float, float))Math.SinCos(angleDeg * (MathF.PI / 180f));
        var rotatedX = c * dx - s * dz;
        var rotatedZ = s * dx + c * dz;
        return new(origin.X + rotatedX, 0f, origin.Z + rotatedZ);
    }

    private void Ex2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (status.Id != 2273u || (onlyRule != null && onlyRule.Component != "WeaponTracker") || !EwExHas("WeaponTracker")
            || EwExRule("WeaponTracker") is not { } rule)
            return;
        if (gain)
        {
            var act = Now.AddSeconds(6d);
            if (status.Param == 0x1B4)
            {
                ex2WeaponAoe = EwExMakeCast(rule, actor, new CircleTemplate(10f), SbExQuantized(actor.Actor.Position), 0f, act);
                ex2Stance = Ex2Stance.Staff;
            }
            else if (status.Param == 0x1B5)
            {
                ex2WeaponAoe = EwExMakeCast(rule, actor, new DonutTemplate(5f, 40f), SbExQuantized(actor.Actor.Position), 0f, act);
                ex2Stance = Ex2Stance.Chakram;
            }
        }
        else
        {
            ex2WeaponAoe = EwExMakeCast(rule, actor, new DungeonCrossTemplate(40f, 5f), SbExQuantized(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(6.9d));
            ex2Stance = Ex2Stance.Sword;
        }
    }

    private void Ex2Icon(BozjaActor actor, uint icon)
    {
        if (icon == 305u && EwExHas("Echoes"))
            ex2EchoesStacks.Add((actor, default));
    }

    private bool StartEx2Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return false;
        switch (rule.Component)
        {
            case "HerosSundering":
                if (Actors.GetValueOrDefault(actor.Cast.TargetId) is { } st)
                    ex2Sundering = (actor, st, AllianceRaidwideActivation(actor));
                return true;
            case "MousaScorn":
                if (Actors.GetValueOrDefault(actor.Cast.TargetId) is { } mt)
                    ex2MousaScorn = (actor, mt, AllianceRaidwideActivation(actor));
                return true;
            default:
                return false;
        }
    }

    private bool FinishEx2Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "HerosSundering":
                if (ex2Sundering is { } hs && ReferenceEquals(hs.Source, actor))
                    ex2Sundering = null;
                return true;
            case "MousaScorn":
                if (ex2MousaScorn is { } ms && ReferenceEquals(ms.Source, actor))
                    ex2MousaScorn = null;
                return true;
            case "ParhelicCircle":
                if (spell.ActionId == 26031u)
                {
                    IncEwExCount("ParhelicCircle");
                    ex2ParhelicAoes.Clear();
                }
                return true;
            default:
                return false;
        }
    }

    private void Ex2Effect(BozjaActor caster, uint action)
    {
        switch (action)
        {
            case 26045u when EwExHas("PureCrystal"): IncEwExCount("PureCrystal"); break;
            case 26155u when EwExHas("Exodus"): IncEwExCount("Exodus"); break;
            case 26026u when EwExHas("InfralateralArc"): IncEwExCount("InfralateralArc"); break;
            case 26042u when EwExHas("Echoes"): IncEwExCount("Echoes"); break;
            case 26041u when EwExHas("Spectrum"): IncEwExCount("Spectrum"); break;
            case 26256u or 28436u or 27794u or 28434u when EwExHas("Aureole"): IncEwExCount("Aureole"); break;
            case 26018u or 26019u or 26020u when EwExHas("Crystallize"):
                ex2CrystallizeElement = 0;
                break;
            case 26046u when EwExHas("IntermissionAdds"):
                ex2ActiveCrystals.Add(caster.Actor.Id);
                break;
            case 26022u:
                if (EwExHas("Lightwave1") || EwExHas("Lightwave2") || EwExHas("Lightwave3"))
                    ++ex2LightwaveCasts;
                break;
            case 26023u:
                if ((EwExHas("Lightwave1") || EwExHas("Lightwave2") || EwExHas("Lightwave3")) && !ex2Waves.Contains(caster))
                    ex2Waves.Add(caster);
                break;
            case 26034u when EwExHas("Parhelion"):
                ex2CompletedParhelions.Add(caster);
                ex2Subparhelions = ex2CompletedParhelions.Count >= 15;
                break;
            case 26035u when EwExHas("Parhelion"):
                ex2CompletedParhelions.Remove(caster);
                break;
            case 26004u or 26008u or 28338u when EwExHas("WeaponTracker"):
                ex2WeaponAoe = null;
                break;
        }
    }

    private static bool Ex2InSafeCone(Vector3 origin, Vector3 blocking, Vector3 pos)
    {
        var dx = blocking.X - origin.X;
        var dz = blocking.Z - origin.Z;
        var cx = pos.X - origin.X;
        var cz = pos.Z - origin.Z;
        var distSq = dx * dx + dz * dz;
        if (distSq > cx * cx + cz * cz) return false;
        var dist = MathF.Sqrt(distSq);
        if (dist <= 0f) return false;
        var center = SbExAngleFromDirection(dx, dz);
        var half = MathF.Asin(Math.Clamp(1f / dist, -1f, 1f));
        return SbExConeCheck(pos, origin, 1000f, center, half);
    }

    private BozjaAoe Ex2SafeConeAoe(BozjaRule rule, Vector3 origin, Vector3 blocking)
    {
        var dx = blocking.X - origin.X;
        var dz = blocking.Z - origin.Z;
        var dist = MathF.Sqrt(dx * dx + dz * dz);
        var center = SbExAngleFromDirection(dx, dz);
        var half = MathF.Asin(Math.Clamp(1f / dist, -1f, 1f));
        return new(EwExMakeCast(rule, Primary!, new PtDonutSectorTemplate(dist, 40f, half * 2f), origin, center, Now),
            Danger: false, Risky: false, SafeColor: true);
    }

    private Vector3 Ex2Lw2Wave1Pos() => ex2Waves.Count > 0 ? ex2Waves[0].Actor.Position : new(86f, 0f, 70f);
    private Vector3 Ex2Lw2Wave2Pos() => ex2Waves.Count switch
    {
        0 => new(114f, 0f, 70f),
        1 => new(ex2Waves[0].Actor.Position.X < 100f ? 114f : 86f, 0f, 70f),
        _ => ex2Waves[1].Actor.Position,
    };
    private Vector3 Ex2Lw2Wave3Pos() => ex2Waves.Count > 2 ? ex2Waves[2].Actor.Position : new(100f, 0f, 70f);
    private Vector3 Ex2Lw2NextSideCrystal()
    {
        var w1Next = (ex2LightwaveCasts & 1) == 0;
        var w1Left = Ex2Lw2Wave1Pos().X < 100f;
        var nx = w1Next == w1Left ? 90f : 110f;
        var nz = (ex2LightwaveCasts & 2) == 0 ? 92f : 110f;
        return new(nx, 0f, nz);
    }

    private IEnumerable<BozjaActor> Ex2ActiveParhelions()
        => ex2Subparhelions
            ? ex2CompletedParhelions.Take(10)
            : Actors.Values.Where(p => !p.Destroyed && p.Actor.Oid == 0x34F2u && p.Cast != null).OrderBy(p => p.BirthOrder);

    private static int Ex2EffectiveRole(BozjaActor a)
    {
        var job = a.Actor.ClassJob;
        if (AlthykTank(a)) return 1;
        if (EwExHealer(a)) return 2;
        return 3; // Melee + Ranged both map to Melee (3)
    }

    private IEnumerable<BozjaAoe> Ex2Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HerosSundering":
                if (ex2Sundering is { } hs && !hs.Source.Actor.Dead && (viewer == null || !ReferenceEquals(hs.Target, viewer)))
                {
                    var rot = SbExAngleFromDirection(hs.Target.Actor.Position.X - hs.Source.Actor.Position.X, hs.Target.Actor.Position.Z - hs.Source.Actor.Position.Z);
                    yield return new(EwExMakeCast(rule, hs.Source, new FanTemplate(40f, 90f * MathConstants.DegToRad), hs.Source.Actor.Position, rot, hs.Activation), false);
                }
                break;
            case "MousaScorn":
                if (ex2MousaScorn is { } ms && (viewer == null || !AlthykTank(viewer)))
                    yield return new(EwExMakeCast(rule, ms.Source, new CircleTemplate(4f), ms.Target.Actor.Position, ms.Target.Actor.Rotation, ms.Activation), false);
                break;
            case "ParhelicCircle":
                foreach (var a in ex2ParhelicAoes) yield return new(a, false);
                break;
            case "WeaponTracker":
                if (ex2WeaponAoe != null) yield return new(ex2WeaponAoe, false);
                break;
            case "Parhelion":
                foreach (var p in Ex2ActiveParhelions())
                    yield return new(EwExMakeCast(rule, p, RayRectangleTemplate.Symmetric(6f, 45f), p.Actor.Position, p.Cast?.Rotation ?? p.Actor.Rotation, Now), false);
                break;
            case "Lightwave1":
                if (ex2Waves.Count == 0 || Primary == null) yield break;
                foreach (var w in ex2Waves)
                    yield return new(EwExMakeCast(rule, w, RayRectangleTemplate.Symmetric(16f, 50f), w.Actor.Position, w.Cast?.Rotation ?? w.Actor.Rotation, Now), false);
                if (ex2LightwaveCasts == 0) yield return Ex2SafeConeAoe(rule, ex2Lw1First, ex2Lw1SafeCrystal);
                else if (ex2LightwaveCasts == 1) yield return Ex2SafeConeAoe(rule, ex2Lw1Second, ex2Lw1SafeCrystal);
                else if (ex2LightwaveCasts == 2)
                {
                    yield return Ex2SafeConeAoe(rule, ex2Lw1Third, ex2Lw1SafeCrystal);
                    yield return Ex2SafeConeAoe(rule, ex2Lw1Third, ex2Lw1First);
                    yield return Ex2SafeConeAoe(rule, ex2Lw1Third, ex2Lw1Second);
                }
                break;
            case "Lightwave2":
                if (Primary == null) yield break;
                if (Primary.Cast?.ActionId == 26024u)
                    yield return new(EwExMakeCast(rule, Primary, new FanTemplate(40f, 180f * MathConstants.DegToRad), Primary.Actor.Position, Primary.Cast.Rotation ?? Primary.Actor.Rotation, AllianceRaidwideActivation(Primary)), false);
                if (ex2LightwaveCasts < 4)
                {
                    yield return new(EwExMakeCast(rule, Primary, RayRectangleTemplate.Symmetric(16f, 50f), Ex2Lw2Wave1Pos(), 0f, Now), false);
                    yield return new(EwExMakeCast(rule, Primary, RayRectangleTemplate.Symmetric(16f, 50f), Ex2Lw2Wave2Pos(), 0f, Now), false);
                    yield return Ex2SafeConeAoe(rule, Ex2Lw2NextSideCrystal(), new(100f, 0f, 101f));
                }
                else
                {
                    yield return new(EwExMakeCast(rule, Primary, RayRectangleTemplate.Symmetric(16f, 50f), Ex2Lw2Wave3Pos(), 0f, Now), false);
                    if (ex2Lw2SafeCrystal != default)
                        yield return Ex2SafeConeAoe(rule, new(100f, 0f, 101f), ex2Lw2SafeCrystal);
                }
                break;
            case "Lightwave3":
                foreach (var w in ex2Waves)
                    yield return new(EwExMakeCast(rule, w, RayRectangleTemplate.Symmetric(16f, 50f), w.Actor.Position, w.Cast?.Rotation ?? w.Actor.Rotation, Now), false);
                break;
        }
    }

    private IEnumerable<BozjaHint> Ex2Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HerosSundering":
                if (ex2Sundering is { } hs && !hs.Source.Actor.Dead)
                {
                    var rot = SbExAngleFromDirection(hs.Target.Actor.Position.X - hs.Source.Actor.Position.X, hs.Target.Actor.Position.Z - hs.Source.Actor.Position.Z);
                    if (ReferenceEquals(hs.Target, viewer) && SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExConeCheck(p.Actor.Actor.Position, hs.Source.Actor.Position, 40f, rot, 45f * MathConstants.DegToRad)))
                        yield return new("Bait away from raid!");
                    else if (!ReferenceEquals(hs.Target, viewer) && SbExConeCheck(viewer.Actor.Position, hs.Source.Actor.Position, 40f, rot, 45f * MathConstants.DegToRad))
                        yield return new("GTFO from baited aoe!");
                }
                break;
            case "MousaScorn":
                if (ex2MousaScorn is { } ms)
                {
                    var inside = SbExInCircle(viewer.Actor.Position, ms.Target.Actor.Position, 4f);
                    if (ReferenceEquals(ms.Target, viewer))
                        yield return new("Stack with other tanks or press invuln!", !SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && AlthykTank(p.Actor) && SbExInCircle(p.Actor.Actor.Position, ms.Target.Actor.Position, 4f)));
                    else if (AlthykTank(viewer))
                        yield return new("Stack with tank!", !inside);
                    else if (inside)
                        yield return new("GTFO from tank!");
                }
                break;
            case "Crystallize":
                if (ex2CrystallizeElement == 1)
                {
                    var healers = SbExLivingParty(true).Count(p => EwExHealer(p.Actor) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 6f));
                    if (healers > 1) yield return new("Hit by two aoes!");
                    else if (healers == 0) yield return new("Stack with healer!");
                }
                else if (ex2CrystallizeElement == 2)
                {
                    if (SbExLivingParty(true).Any(p => !SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 6f)))
                        yield return new("Stack!");
                }
                else if (ex2CrystallizeElement == 3)
                {
                    if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 5f)))
                        yield return new("Spread!");
                }
                break;
            case "Echoes":
                foreach (var h in EwExUniformStackHints(viewer, ex2EchoesStacks, 6f)) yield return h;
                break;
            case "ShiningSaber":
                foreach (var h in EwExUniformStackHints(viewer, ex2SaberStacks, 6f)) yield return h;
                break;
            case "InfralateralArc":
                if (Primary != null)
                {
                    var vRole = Ex2EffectiveRole(viewer);
                    var vDir = SbExAngleFromDirection(viewer.Actor.Position.X - Primary.Actor.Position.X, viewer.Actor.Position.Z - Primary.Actor.Position.Z);
                    if (SbExLivingParty(true).Any(p => Ex2EffectiveRole(p.Actor) != vRole && SbExConeCheck(p.Actor.Actor.Position, Primary.Actor.Position, 1000f, vDir, 45f * MathConstants.DegToRad)))
                        yield return new("Spread by roles!");
                }
                break;
            case "Spectrum":
                var tanksIn = 0;
                var nonTanksIn = 0;
                foreach (var (_, other) in SbExLivingParty(true))
                {
                    if (ReferenceEquals(other, viewer) || !SbExInCircle(other.Actor.Position, viewer.Actor.Position, 5f)) continue;
                    if (AlthykTank(other)) ++tanksIn; else ++nonTanksIn;
                }
                if (nonTanksIn != 0 || (!AlthykTank(viewer) && tanksIn != 0))
                    yield return new("Spread!");
                if (AlthykTank(viewer) && tanksIn == 0)
                    yield return new("Stack with co-tank");
                break;
            case "Lightwave1":
                if (ex2Waves.Count == 0) yield break;
                if (ex2Waves.Any(w => { var (s, c) = MathF.SinCos(w.Actor.Rotation); return SbExRectCheck(viewer.Actor.Position, w.Actor.Position, s, c, 50f, 0f, 8f); }))
                    yield return new("GTFO from wave!");
                var safe1 = ex2LightwaveCasts switch
                {
                    0 => Ex2InSafeCone(ex2Lw1First, ex2Lw1SafeCrystal, viewer.Actor.Position),
                    1 => Ex2InSafeCone(ex2Lw1Second, ex2Lw1SafeCrystal, viewer.Actor.Position),
                    2 => Ex2InSafeCone(ex2Lw1Third, ex2Lw1SafeCrystal, viewer.Actor.Position)
                         || Ex2InSafeCone(ex2Lw1Third, ex2Lw1First, viewer.Actor.Position)
                         || Ex2InSafeCone(ex2Lw1Third, ex2Lw1Second, viewer.Actor.Position),
                    _ => true,
                };
                if (!safe1) yield return new("Hide behind crystal!");
                break;
            case "Lightwave2":
                if (Primary?.Cast?.ActionId == 26024u && SbExConeCheck(viewer.Actor.Position, Primary.Actor.Position, 40f, Primary.Cast.Rotation ?? Primary.Actor.Rotation, 90f * MathConstants.DegToRad))
                    yield return new("GTFO from glory aoe!");
                var (inWave2, safe2) = ex2LightwaveCasts < 4
                    ? (SbExRectCheck(viewer.Actor.Position, Ex2Lw2Wave1Pos(), 0f, 1f, 50f, 0f, 8f) || SbExRectCheck(viewer.Actor.Position, Ex2Lw2Wave2Pos(), 0f, 1f, 50f, 0f, 8f),
                       Ex2InSafeCone(Ex2Lw2NextSideCrystal(), new(100f, 0f, 101f), viewer.Actor.Position))
                    : (SbExRectCheck(viewer.Actor.Position, Ex2Lw2Wave3Pos(), 0f, 1f, 50f, 0f, 8f),
                       ex2Lw2SafeCrystal == default || Ex2InSafeCone(new(100f, 0f, 101f), ex2Lw2SafeCrystal, viewer.Actor.Position));
                if (inWave2) yield return new("GTFO from wave!");
                if (!safe2) yield return new("Hide behind crystal!");
                break;
            case "Lightwave3":
                if (ex2Waves.Any(w => { var (s, c) = MathF.SinCos(w.Actor.Rotation); return SbExRectCheck(viewer.Actor.Position, w.Actor.Position, s, c, 50f, 0f, 8f); }))
                    yield return new("GTFO from wave!");
                break;
        }
    }

    private IEnumerable<string> Ex2GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "Crystallize")
        {
            var hint = ex2CrystallizeElement switch
            {
                1 => "Stack in fours",
                2 => "Stack all",
                3 => "Spread",
                _ => "",
            };
            if (hint.Length > 0) yield return hint;
        }
    }

    private IEnumerable<BozjaZone> Ex2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HerosSundering":
                if (ex2Sundering is { } hs && !hs.Source.Actor.Dead)
                {
                    if (!ReferenceEquals(hs.Target, viewer))
                    {
                        var rot = SbExAngleFromDirection(hs.Target.Actor.Position.X - hs.Source.Actor.Position.X, hs.Target.Actor.Position.Z - hs.Source.Actor.Position.Z);
                        yield return new($"ex2/sundering/{hs.Source.BirthOrder}", rule.Component, hs.Activation,
                            new FanTemplate(40f, 90f * MathConstants.DegToRad), hs.Source.Actor.Position with { Y = 0f }, rot);
                    }
                    else
                    {
                        foreach (var (_, other) in SbExLivingParty())
                        {
                            if (ReferenceEquals(other, viewer)) continue;
                            var ang = SbExAngleFromDirection(other.Actor.Position.X - hs.Source.Actor.Position.X, other.Actor.Position.Z - hs.Source.Actor.Position.Z);
                            yield return new($"ex2/sundering/own/{other.BirthOrder}", rule.Component, hs.Activation,
                                new SbExConeSdfTemplate(hs.Source.Actor.Position with { Y = 0f }, 100f, ang, 45f * MathConstants.DegToRad), hs.Source.Actor.Position with { Y = 0f }, 0f);
                        }
                    }
                }
                break;
            case "MousaScorn":
                if (ex2MousaScorn is { } ms)
                {
                    if (!ReferenceEquals(ms.Target, viewer))
                    {
                        yield return new("ex2/mousa", rule.Component, ms.Activation,
                            AlthykTank(viewer)
                                ? (GeometryTemplate)new SbExInvertedCircleSdfTemplate(ms.Target.Actor.Position with { Y = 0f }, 4f)
                                : new CircleTemplate(4f),
                            ms.Target.Actor.Position with { Y = 0f }, 0f);
                    }
                    else
                    {
                        foreach (var (_, p) in SbExLivingParty())
                            if (!AlthykTank(p) && !ReferenceEquals(p, ms.Target))
                                yield return new($"ex2/mousa/own/{p.BirthOrder}", rule.Component, ms.Activation,
                                    new CircleTemplate(4f), p.Actor.Position with { Y = 0f }, 0f);
                    }
                }
                break;
            case "ParhelicCircle":
                foreach (var a in ex2ParhelicAoes)
                    yield return new($"ex2/parhelic/{a.Generation}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                break;
            case "WeaponTracker":
                if (ex2WeaponAoe != null)
                    yield return new($"ex2/weapon/{ex2WeaponAoe.Generation}", rule.Component, ex2WeaponAoe.Activation, ex2WeaponAoe.Shape, ex2WeaponAoe.Origin, ex2WeaponAoe.Rotation);
                break;
            case "Echoes":
                foreach (var z in EwExUniformStackNavigation(viewer, rule, ex2EchoesStacks, 6f)) yield return z;
                break;
            case "ShiningSaber":
                foreach (var z in EwExUniformStackNavigation(viewer, rule, ex2SaberStacks, 6f)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> Ex2Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HerosSundering":
                if (ex2Sundering is { } hs && !hs.Source.Actor.Dead && SbExSlot(hs.Target) is >= 0 and var hSlot)
                    yield return new(1UL << hSlot, hs.Activation, "Raidwide");
                break;
            case "MousaScorn":
                if (ex2MousaScorn is { } ms)
                {
                    var mask = PartyMask(AlthykTank);
                    if (mask != 0) yield return new(mask, ms.Activation, "Tankbuster");
                }
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ex2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HerosSundering":
                if (ex2Sundering is { } hs && !hs.Source.Actor.Dead && ReferenceEquals(hs.Target, viewer))
                    yield return (EwExMakeCast(rule, hs.Source, new FanTemplate(40f, 90f * MathConstants.DegToRad), hs.Source.Actor.Position,
                        SbExAngleFromDirection(hs.Target.Actor.Position.X - hs.Source.Actor.Position.X, hs.Target.Actor.Position.Z - hs.Source.Actor.Position.Z), hs.Activation), false);
                break;
            case "MousaScorn":
                if (ex2MousaScorn is { } ms && AlthykTank(viewer))
                    yield return (EwExMakeCast(rule, ms.Target, new CircleTemplate(4f), ms.Target.Actor.Position, 0f, ms.Activation), !ReferenceEquals(ms.Target, viewer));
                break;
            case "Crystallize" when Primary != null:
                if (ex2CrystallizeElement == 1)
                {
                    foreach (var (_, p) in SbExLivingParty(true))
                        if (EwExHealer(p))
                            yield return (EwExMakeCast(rule, p, new CircleTemplate(6f), p.Actor.Position, 0f, Now), true);
                }
                else if (ex2CrystallizeElement == 2)
                    yield return (EwExMakeCast(rule, viewer, new CircleTemplate(6f), viewer.Actor.Position, 0f, Now), true);
                else if (ex2CrystallizeElement == 3)
                    yield return (EwExMakeCast(rule, viewer, new CircleTemplate(5f), viewer.Actor.Position, 0f, Now), false);
                break;
            case "Echoes":
                foreach (var o in EwExUniformStackOutlines(viewer, rule, ex2EchoesStacks, 6f)) yield return o;
                break;
            case "ShiningSaber":
                foreach (var o in EwExUniformStackOutlines(viewer, rule, ex2SaberStacks, 6f)) yield return o;
                break;
            case "Spectrum":
                yield return (EwExMakeCast(rule, viewer, new CircleTemplate(5f), viewer.Actor.Position, 0f, Now), false);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Ex2ForegroundLines(BozjaRule rule)
    {
        if (rule.Component == "IntermissionAdds")
            foreach (var c in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x34F0u))
                if (c.ObservedTether.Target != 0 && Actors.GetValueOrDefault(c.ObservedTether.Target) is { Destroyed: false } t)
                    yield return (c.Actor.Position, t.Actor.Position, false);
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> Ex2ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Crystallize":
                if (ex2CrystallizeElement == 1)
                {
                    foreach (var (_, p) in SbExLivingParty(true))
                        if (EwExHealer(p)) yield return (p, true, null);
                }
                else if (ex2CrystallizeElement is 2 or 3)
                {
                    var rad = ex2CrystallizeElement == 2 ? 6f : 5f;
                    foreach (var (_, p) in SbExLivingParty(true))
                        if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, viewer.Actor.Position, rad))
                            yield return (p, false, null);
                }
                break;
            case "Echoes":
                foreach (var s in ex2EchoesStacks) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, null);
                break;
            case "ShiningSaber":
                foreach (var s in ex2SaberStacks) if (!ReferenceEquals(s.Target, viewer)) yield return (s.Target, false, null);
                break;
            case "InfralateralArc" when Primary != null:
                var vRole = Ex2EffectiveRole(viewer);
                var vDir = SbExAngleFromDirection(viewer.Actor.Position.X - Primary.Actor.Position.X, viewer.Actor.Position.Z - Primary.Actor.Position.Z);
                foreach (var (_, p) in SbExLivingParty(true))
                    if (Ex2EffectiveRole(p) != vRole && SbExConeCheck(p.Actor.Position, Primary.Actor.Position, 1000f, vDir, 45f * MathConstants.DegToRad))
                        yield return (p, true, null);
                break;
            case "Spectrum":
                foreach (var (_, p) in SbExLivingParty(true))
                    if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, viewer.Actor.Position, 5f))
                        yield return (p, false, null);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Ex2DrawEnemies()
    {
        if (Primary != null) yield return (Primary, false, true);
        if (EwExHas("IntermissionAdds"))
        {
            foreach (var e in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x34EEu).OrderBy(a => a.BirthOrder))
                yield return (e, false, true);
            foreach (var c in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x34F0u && a.Actor.Targetable && !a.Actor.Dead).OrderBy(a => a.BirthOrder))
                yield return (c, false, ex2ActiveCrystals.Contains(c.Actor.Id));
        }
    }
}
