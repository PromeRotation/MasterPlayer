using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    // P8S1 Shapes
    private static readonly GeometryTemplate P8S1Rect60x5 = RayRectangleTemplate.Symmetric(5f, 60f);
    private static readonly GeometryTemplate P8S1Rect60x10 = RayRectangleTemplate.Symmetric(10f, 60f);
    private static readonly GeometryTemplate P8S1SunforgeCenterSafeSide = RayRectangleTemplate.Symmetric(42f, 14f);
    private static readonly GeometryTemplate P8S1SunforgeSidesSafeCenter = RayRectangleTemplate.Symmetric(14f, 42f);
    private static readonly GeometryTemplate P8S1Circle23 = new CircleTemplate(23f);
    private static readonly GeometryTemplate P8S1Circle10 = new CircleTemplate(10f);
    private static readonly GeometryTemplate P8S1Circle30 = new CircleTemplate(30f);
    private static readonly GeometryTemplate P8S1Circle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate P8S1Circle5 = new CircleTemplate(5f);
    private static readonly GeometryTemplate P8S1Circle2 = new CircleTemplate(2f);
    private static readonly GeometryTemplate P8S1Circle3 = new CircleTemplate(3f);
    private static readonly GeometryTemplate P8S1Cone25 = new FanTemplate(25f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P8S1TrailblazeSafe = RayRectangleTemplate.Symmetric(14f, 40f);

    // P8S1 Counters & States
    private int p8s1VolcanicNumCasts;
    private int p8s1AbyssalNumCasts;

    // TetraOctaFlareImmediate & Conceptual & CentaurTetra/Diflare
    private readonly List<EwExStackEntry> p8s1FlareImmStacks = [];
    private readonly List<EwExSpreadEntry> p8s1FlareImmSpreads = [];
    internal bool p8s1TetraImmediateActive => p8s1FlareImmStacks.Count > 0 || p8s1FlareImmSpreads.Count > 0;

    private int p8s1FlareConcept; // 0=None, 1=Tetra, 2=Octa
    private readonly List<EwExStackEntry> p8s1FlareConceptStacks = [];
    private readonly List<EwExSpreadEntry> p8s1FlareConceptSpreads = [];
    internal bool p8s1TetraConceptualActive => p8s1FlareConceptStacks.Count > 0 || p8s1FlareConceptSpreads.Count > 0;

    private readonly List<EwExStackEntry> p8s1CentaurTetraStacks = [];
    private readonly List<EwExStackEntry> p8s1CentaurDiflareStacks = [];

    // ManifoldFlames & NestOfFlamevipers
    private readonly List<EwExSpreadEntry> p8s1ManifoldSpreads = [];
    private ulong p8s1NestBaitedForbidden;
    private ulong p8s1NestBaitedMask;
    private int p8s1NestBaitedNumCasts;
    internal bool p8s1NestBaitedActive => p8s1NestBaitedNumCasts == 0 && p8s1NestBaitedForbidden != 0ul;
    private ulong p8s1NestEveryoneMask;
    private int p8s1NestEveryoneNumCasts;
    internal bool p8s1NestEveryoneActive => p8s1NestEveryoneNumCasts == 0 && p8s1NestEveryoneMask != 0ul;

    // ChtonicVent
    private readonly List<Vector3> p8s1VentCenters = [];
    private int p8s1VentNumCasts;

    // Flameviper
    private ulong p8s1FlameviperFirstTarget;
    private int p8s1FlameviperNumCasts;

    // CentaurCommon / Centaur1
    private int p8s1FootprintNumCasts;
    private int p8s1RearingSecondNumCasts;
    private int p8s1RearingLastNumCasts;
    private readonly List<EwExSpreadEntry> p8s1UpliftSpreads = [];
    private readonly List<EwExStackEntry> p8s1UpliftStacks = [];
    private readonly int[] p8s1UpliftOrderPerSlot = new int[64];
    internal int p8s1NumUplifts;
    internal int p8s1NumStomps;

    // Centaur2
    private Vector3? p8s1ImpactSource;
    private int p8s1ImpactNumCasts;
    private (Vector3 Origin, DateTime Activation)? p8s1CrushAoe;
    private int p8s1CrushNumCasts;
    internal int p8s1NumFootfallsDone;
    private int p8s1FootfallsSeenVisuals;
    private bool p8s1FootfallsFirstCrush;
    private bool p8s1FootfallsFirstSafeLeft;
    private bool p8s1FootfallsSecondSafeTop;

    // SnakeCommon / Snake1 / Gorgospit / Snake2
    private int p8s1SnakingKickNumCasts;
    private readonly List<(ulong Id, Vector3 Position, DateTime Activation, int Priority)> p8s1ActiveGorgons = [];
    internal int p8s1SnakeNumCasts;
    internal int p8s1SnakeNumEyeCasts;
    internal int p8s1SnakeNumBloodCasts;
    internal int p8s1SnakeNumCrownCasts;
    internal int p8s1SnakeNumBreathCasts;
    private readonly int[] p8s1Snake1Order = P8SMakeIntArray(64, -1);
    private readonly bool[] p8s1Snake1Explode = new bool[64];
    private readonly bool[] p8s1Snake2LongPetrify = new bool[64];
    private readonly bool[] p8s1Snake2HasCrown = new bool[64];
    private readonly bool[] p8s1Snake2HasBreath = new bool[64];
    private readonly List<(BozjaActor Caster, DateTime Finish)> p8s1GorgospitCasters = [];

    private static int[] P8SMakeIntArray(int len, int value)
    {
        var arr = new int[len];
        Array.Fill(arr, value);
        return arr;
    }

    private void ClearP8S1()
    {
        p8s1VolcanicNumCasts = 0;
        p8s1AbyssalNumCasts = 0;
        ClearP8S1Rule("SunforgeCenterHint");
        ClearP8S1Rule("SunforgeSidesHint");
        ClearP8S1Rule("TetraOctaFlareImmediate");
        ClearP8S1Rule("TetraOctaFlareConceptual");
        ClearP8S1Rule("ManifoldFlames");
        ClearP8S1Rule("NestOfFlamevipersBaited");
        ClearP8S1Rule("NestOfFlamevipersEveryone");
        ClearP8S1Rule("CthonicVent");
        ClearP8S1Rule("Flameviper");
        ClearP8S1Rule("Footprint");
        ClearP8S1Rule("RearingRampageSecond");
        ClearP8S1Rule("RearingRampageLast");
        ClearP8S1Rule("UpliftStompDead");
        ClearP8S1Rule("SnakingKick");
        ClearP8S1Rule("Snake1");
        ClearP8S1Rule("Gorgospit");
        ClearP8S1Rule("Snake2");
        ClearP8S1Rule("QuadrupedalImpact");
        ClearP8S1Rule("QuadrupedalCrush");
        ClearP8S1Rule("CentaurTetraflare");
        ClearP8S1Rule("CentaurDiflare");
        ClearP8S1Rule("BlazingFootfalls");
    }

    private void ClearP8S1Rule(string name)
    {
        switch (name)
        {
            case "VolcanicTorches":
                p8s1VolcanicNumCasts = 0;
                break;
            case "AbyssalFires":
                p8s1AbyssalNumCasts = 0;
                break;
            case "TetraOctaFlareImmediate":
                p8s1FlareImmStacks.Clear();
                p8s1FlareImmSpreads.Clear();
                break;
            case "TetraOctaFlareConceptual":
                p8s1FlareConcept = 0;
                p8s1FlareConceptStacks.Clear();
                p8s1FlareConceptSpreads.Clear();
                break;
            case "CentaurTetraflare":
                p8s1CentaurTetraStacks.Clear();
                break;
            case "CentaurDiflare":
                p8s1CentaurDiflareStacks.Clear();
                break;
            case "ManifoldFlames":
                p8s1ManifoldSpreads.Clear();
                break;
            case "NestOfFlamevipersBaited":
                p8s1NestBaitedForbidden = 0ul;
                p8s1NestBaitedMask = 0ul;
                p8s1NestBaitedNumCasts = 0;
                break;
            case "NestOfFlamevipersEveryone":
                p8s1NestEveryoneMask = 0ul;
                p8s1NestEveryoneNumCasts = 0;
                break;
            case "CthonicVent":
                p8s1VentCenters.Clear();
                p8s1VentNumCasts = 0;
                break;
            case "Flameviper":
                p8s1FlameviperFirstTarget = 0ul;
                p8s1FlameviperNumCasts = 0;
                break;
            case "Footprint":
                p8s1FootprintNumCasts = 0;
                break;
            case "RearingRampageSecond":
                p8s1RearingSecondNumCasts = 0;
                break;
            case "RearingRampageLast":
                p8s1RearingLastNumCasts = 0;
                break;
            case "UpliftStompDead":
                p8s1UpliftSpreads.Clear();
                p8s1UpliftStacks.Clear();
                Array.Clear(p8s1UpliftOrderPerSlot);
                p8s1NumUplifts = 0;
                p8s1NumStomps = 0;
                break;
            case "SnakingKick":
                p8s1SnakingKickNumCasts = 0;
                break;
            case "Gorgospit":
                p8s1GorgospitCasters.Clear();
                break;
            case "Snake1":
            case "Snake2":
                p8s1ActiveGorgons.Clear();
                p8s1SnakeNumCasts = 0;
                p8s1SnakeNumEyeCasts = 0;
                p8s1SnakeNumBloodCasts = 0;
                p8s1SnakeNumCrownCasts = 0;
                p8s1SnakeNumBreathCasts = 0;
                Array.Fill(p8s1Snake1Order, -1);
                Array.Clear(p8s1Snake1Explode);
                Array.Clear(p8s1Snake2LongPetrify);
                Array.Clear(p8s1Snake2HasCrown);
                Array.Clear(p8s1Snake2HasBreath);
                break;
            case "QuadrupedalImpact":
                p8s1ImpactSource = null;
                p8s1ImpactNumCasts = 0;
                break;
            case "QuadrupedalCrush":
                p8s1CrushAoe = null;
                p8s1CrushNumCasts = 0;
                break;
            case "BlazingFootfalls":
                p8s1NumFootfallsDone = 0;
                p8s1FootfallsSeenVisuals = 0;
                p8s1FootfallsFirstCrush = false;
                p8s1FootfallsFirstSafeLeft = false;
                p8s1FootfallsSecondSafeTop = false;
                break;
        }
    }

    private void P8S1OnRuleAdded(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ManifoldFlames":
                p8s1ManifoldSpreads.Clear();
                foreach (var (_, p) in P8SLivingOrAllParty(includeDead: true))
                    p8s1ManifoldSpreads.Add(new(p, 6f, default));
                break;
            case "UpliftStompDead":
                p8s1UpliftSpreads.Clear();
                p8s1UpliftStacks.Clear();
                Array.Clear(p8s1UpliftOrderPerSlot);
                foreach (var (_, p) in P8SLivingOrAllParty(includeDead: true))
                    p8s1UpliftSpreads.Add(new(p, 6f, default));
                break;
        }
    }

    private void ReplayP8S1Rule(BozjaRule rule) => P8S1OnRuleAdded(rule);

    private IEnumerable<(int Slot, BozjaActor Actor)> P8SLivingOrAllParty(bool includeDead)
    {
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false } a
                && a.Actor.Kind == 1 && (includeDead || !a.Actor.Dead))
                yield return (member.Slot, a);
    }

    private void P8S1SetupFlareConcept(int concept, List<EwExStackEntry> stacks, List<EwExSpreadEntry> spreads)
    {
        if (concept == 1)
        {
            foreach (var (_, p) in SbExLivingParty(true))
                if (EwSavRole(p) is 1 or 2)
                    stacks.Add(new(p, 3f, default, 2, 2, 0ul));
        }
        else if (concept == 2)
        {
            foreach (var (_, p) in SbExLivingParty(true))
                spreads.Add(new(p, 6f, default));
        }
    }

    internal void P8S1ShowConceptualFlare()
    {
        P8S1SetupFlareConcept(p8s1FlareConcept, p8s1FlareConceptStacks, p8s1FlareConceptSpreads);
        p8s1FlareConcept = 0;
    }

    private void UpdateP8S1()
    {
        if (EwSavHas("NestOfFlamevipersBaited"))
        {
            if (p8s1NestBaitedActive && Primary != null)
            {
                var pPos = Primary.Actor.Position;
                ulong mask = 0ul;
                foreach (var (slot, _) in SbExLivingParty(true)
                    .OrderBy(p => DistanceSquared(p.Actor.Actor.Position, pPos))
                    .Take(4))
                    if (slot is >= 0 and < 64) mask |= 1UL << slot;
                p8s1NestBaitedMask = mask;
            }
            else
                p8s1NestBaitedMask = 0ul;
        }

        if (EwSavHas("UpliftStompDead") && p8s1UpliftSpreads.Count == 0 && Primary != null)
        {
            p8s1UpliftStacks.Clear();
            var pPos = Primary.Actor.Position;
            var farthest = SbExLivingParty().OrderByDescending(p => DistanceSquared(p.Actor.Actor.Position, pPos)).FirstOrDefault().Actor;
            if (farthest != null)
                p8s1UpliftStacks.Add(new(farthest, 6f, default, 2, 2, 0ul));
        }
    }

    private void P8S1ActionTimeline(BozjaActor actor, ushort id)
    {
        if (EwSavHas("Gorgospit") && actor.Actor.Oid == 0x3ACEu && id == 0x11D2)
            p8s1GorgospitCasters.Add((actor, Now.AddSeconds(8d)));
    }

    private void P8S1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!P8S1RuleMatch("Snake1", onlyRule) && !P8S1RuleMatch("Snake2", onlyRule)) return;
        var slot = PartySlot(actor.Actor.Id);
        if (slot is < 0 or >= 64) return;

        if (P8S1RuleMatch("Snake1", onlyRule))
        {
            switch (status.Id)
            {
                case 3004u:
                    p8s1Snake1Order[slot] = gain ? 0 : -1;
                    break;
                case 3005u:
                    p8s1Snake1Order[slot] = gain ? 1 : -1;
                    break;
                case 3351u:
                    if (gain) p8s1Snake1Explode[slot] = false;
                    break;
                case 3326u:
                    if (gain) p8s1Snake1Explode[slot] = true;
                    break;
            }
        }
        if (P8S1RuleMatch("Snake2", onlyRule) && gain)
        {
            switch (status.Id)
            {
                case 3351u:
                    p8s1Snake2LongPetrify[slot] = (status.ExpiresAt - Now).TotalSeconds > 25d;
                    break;
                case 3352u:
                    p8s1Snake2HasCrown[slot] = true;
                    break;
                case 3327u:
                    p8s1Snake2HasBreath[slot] = true;
                    break;
            }
        }
    }

    private bool P8S1RuleMatch(string component, BozjaRule? onlyRule)
        => onlyRule != null ? onlyRule.Component == component : EwSavHas(component);

    private bool StartP8S1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "SunforgeCenterHint":
            case "SunforgeSidesHint":
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                return true;
            case "TetraOctaFlareImmediate":
                if (spell.ActionId == 31005u) P8S1SetupFlareConcept(2, p8s1FlareImmStacks, p8s1FlareImmSpreads);
                else if (spell.ActionId == 31006u) P8S1SetupFlareConcept(1, p8s1FlareImmStacks, p8s1FlareImmSpreads);
                return true;
            case "TetraOctaFlareConceptual":
                if (spell.ActionId == 30996u) p8s1FlareConcept = 2;
                else if (spell.ActionId == 30997u) p8s1FlareConcept = 1;
                return true;
            case "CentaurTetraflare":
                if (spell.ActionId == 30998u) P8S1SetupFlareConcept(1, p8s1CentaurTetraStacks, p8s1FlareImmSpreads);
                return true;
            case "CentaurDiflare":
                if (spell.ActionId == 30999u)
                    foreach (var (_, p) in SbExLivingParty(true))
                        if (EwSavRole(p) == 2)
                            p8s1CentaurDiflareStacks.Add(new(p, 6f, default, 4, 4, 0ul));
                return true;
            case "NestOfFlamevipersEveryone":
                if (spell.ActionId == 31007u)
                {
                    ulong mask = 0ul;
                    foreach (var (slot, _) in SbExLivingParty(true))
                        if (slot is >= 0 and < 64) mask |= 1UL << slot;
                    p8s1NestEveryoneMask = mask;
                }
                return true;
            case "CthonicVent":
                if (spell.ActionId == 31013u)
                    p8s1VentCenters.Add(actor.Actor.Position);
                return true;
            case "Flameviper":
                if (spell.ActionId == 31045u)
                    p8s1FlameviperFirstTarget = spell.TargetId;
                return true;
            case "Snake1":
            case "Snake2":
                if (spell.ActionId == 31019u)
                {
                    var off = actor.Actor.Position - Center;
                    var dir = SbExAngleFromDirection(off.X, off.Z);
                    var priority = ((int)MathF.Round((180f - dir * (180f / MathF.PI)) / 45f)) & 7;
                    p8s1ActiveGorgons.Add((actor.Actor.Id, actor.Actor.Position, Activation(actor, 1.1f), priority));
                }
                return true;
            case "Gorgospit":
                return true;
            case "QuadrupedalImpact":
                if (spell.ActionId == 31236u)
                    p8s1ImpactSource = spell.Location;
                return true;
            case "QuadrupedalCrush":
                if (spell.ActionId == 31237u)
                    p8s1CrushAoe = (spell.Location, Activation(actor, 0.9f));
                return true;
            case "BlazingFootfalls":
                if (spell.ActionId == 31036u)
                {
                    if (p8s1FootfallsSeenVisuals > 0) p8s1FootfallsSecondSafeTop = spell.Location.Z < Center.Z;
                    else p8s1FootfallsFirstSafeLeft = spell.Location.X < Center.X;
                    ++p8s1FootfallsSeenVisuals;
                }
                else if (spell.ActionId == 31037u)
                {
                    if (p8s1FootfallsSeenVisuals > 0) p8s1FootfallsSecondSafeTop = spell.Location.Z > Center.Z;
                    else { p8s1FootfallsFirstCrush = true; p8s1FootfallsFirstSafeLeft = spell.Location.X > Center.X; }
                    ++p8s1FootfallsSeenVisuals;
                }
                return true;
            default:
                return true;
        }
    }

    private bool FinishP8S1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "SunforgeCenterHint":
                if (spell.ActionId == 30992u) Casts.RemoveAll(c => c.Rule == rule);
                return true;
            case "SunforgeSidesHint":
                if (spell.ActionId == 30993u) Casts.RemoveAll(c => c.Rule == rule);
                return true;
            case "Gorgospit":
                if (spell.ActionId == 31026u)
                    p8s1GorgospitCasters.RemoveAll(c => ReferenceEquals(c.Caster, actor));
                return true;
            case "BlazingFootfalls":
                if (spell.ActionId is 31038u or 28934u or 28935u)
                    ++p8s1NumFootfallsDone;
                return true;
            default:
                return true;
        }
    }

    private void P8S1Effect(BozjaActor caster, uint action)
    {
        if (action == 31015u && EwSavHas("VolcanicTorches")) ++p8s1VolcanicNumCasts;
        if (action == 31060u && EwSavHas("AbyssalFires")) ++p8s1AbyssalNumCasts;
        if (action == 31046u && EwSavHas("Flameviper")) ++p8s1FlameviperNumCasts;
        if (action == 28937u && EwSavHas("Footprint")) ++p8s1FootprintNumCasts;
        if (action == 31028u && EwSavHas("RearingRampageSecond")) ++p8s1RearingSecondNumCasts;
        if (action == 31061u && EwSavHas("RearingRampageLast")) ++p8s1RearingLastNumCasts;
        if (action == 31017u && EwSavHas("SnakingKick")) ++p8s1SnakingKickNumCasts;
        if (action == 28932u && EwSavHas("QuadrupedalImpact")) ++p8s1ImpactNumCasts;
        if (action == 28933u && EwSavHas("QuadrupedalCrush")) ++p8s1CrushNumCasts;

        if (action is 31000u or 31001u)
        {
            if (EwSavHas("TetraOctaFlareImmediate")) { p8s1FlareImmStacks.Clear(); p8s1FlareImmSpreads.Clear(); }
            if (EwSavHas("TetraOctaFlareConceptual")) { p8s1FlareConceptStacks.Clear(); p8s1FlareConceptSpreads.Clear(); }
            if (EwSavHas("CentaurTetraflare")) p8s1CentaurTetraStacks.Clear();
        }
        if (action == 31003u && EwSavHas("CentaurDiflare"))
            p8s1CentaurDiflareStacks.Clear();

        if (action is 31011u or 31012u or 31013u or 31054u or 31014u && EwSavHas("CthonicVent"))
        {
            if (action == 31012u)
            {
                var (sin, cos) = EwExDir(caster.Actor.Rotation);
                p8s1VentCenters.Add(caster.Actor.Position + new Vector3(sin, 0f, cos) * 30f);
            }
            else if (action == 31011u)
            {
                var (sin, cos) = EwExDir(caster.Actor.Rotation);
                p8s1VentCenters.Add(caster.Actor.Position + new Vector3(sin, 0f, cos) * 42.426407f);
            }
            else
            {
                ++p8s1VentNumCasts;
                p8s1VentCenters.RemoveAll(c => MathF.Abs(c.X - caster.Actor.Position.X) <= 2f && MathF.Abs(c.Z - caster.Actor.Position.Z) <= 2f);
            }
        }

        if (action == 31009u || action == 29390u || action == 31008u)
        {
            if (action == 31008u)
            {
                if (EwSavHas("NestOfFlamevipersBaited")) ++p8s1NestBaitedNumCasts;
                if (EwSavHas("NestOfFlamevipersEveryone")) ++p8s1NestEveryoneNumCasts;
            }
        }

        if (EwSavHas("UpliftStompDead") && action == 31031u)
            ++p8s1NumStomps;

        if (EwSavHas("Gorgospit") && action == 31026u)
            p8s1GorgospitCasters.RemoveAll(c => ReferenceEquals(c.Caster, caster));

        if (EwSavHas("Snake1") || EwSavHas("Snake2"))
        {
            switch (action)
            {
                case 26404u: ++p8s1SnakeNumCasts; break;
                case 31021u: ++p8s1SnakeNumEyeCasts; break;
                case 31023u: ++p8s1SnakeNumBloodCasts; break;
                case 31022u: ++p8s1SnakeNumCrownCasts; break;
                case 31024u: ++p8s1SnakeNumBreathCasts; break;
            }
        }
    }

    private void P8S1EffectTarget(BozjaActor caster, uint action, ulong target)
    {
        if (action == 29390u && EwSavHas("NestOfFlamevipersBaited"))
        {
            var slot = PartySlot(target);
            if (slot is >= 0 and < 64) p8s1NestBaitedForbidden |= 1UL << slot;
        }
        if (action == 31029u && EwSavHas("UpliftStompDead"))
        {
            p8s1UpliftSpreads.RemoveAll(s => s.Target.Actor.Id == target);
            var slot = PartySlot(target);
            if (slot is >= 0 and < 64) p8s1UpliftOrderPerSlot[slot] = 4 - p8s1UpliftSpreads.Count / 2;
            ++p8s1NumUplifts;
        }
        if (action == 31026u && EwSavHas("Gorgospit"))
            p8s1GorgospitCasters.RemoveAll(c => ReferenceEquals(c.Caster, caster));
    }

    private static float P8S1AngleDiffDeg(float a, float b)
    {
        var d = (a - b) % (2f * MathF.PI);
        if (d > MathF.PI) d -= 2f * MathF.PI;
        else if (d < -MathF.PI) d += 2f * MathF.PI;
        return MathF.Abs(d) * (180f / MathF.PI);
    }

    private IEnumerable<BozjaAoe> P8S1Visible(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SunforgeCenterHint":
                if (Casts.Any(c => c.Rule == rule))
                {
                    yield return new(SbExMakeCast(rule, Primary!, P8S1SunforgeCenterSafeSide, Center + new Vector3(7f, 0f, 0f), MathF.PI / 2f, default), true, SafeColor: true);
                    yield return new(SbExMakeCast(rule, Primary!, P8S1SunforgeCenterSafeSide, Center - new Vector3(7f, 0f, 0f), -MathF.PI / 2f, default), true, SafeColor: true);
                }
                yield break;
            case "SunforgeSidesHint":
                if (Casts.Any(c => c.Rule == rule))
                    yield return new(SbExMakeCast(rule, Primary!, P8S1SunforgeSidesSafeCenter, Center - new Vector3(0f, 0f, 21f), 0f, default), true, SafeColor: true);
                yield break;
            case "CthonicVent":
                if (Primary != null)
                    foreach (var pos in p8s1VentCenters)
                        yield return new(SbExMakeCast(rule, Primary, P8S1Circle23, pos, 0f, default), false, true);
                yield break;
            case "SnakingKick":
                if (Primary != null)
                    yield return new(SbExMakeCast(rule, Primary, P8S1Circle10, Primary.Actor.Position, 0f, default), false, true);
                yield break;
            case "Gorgospit":
                foreach (var (caster, finish) in p8s1GorgospitCasters)
                {
                    if (caster.Cast is { } cast)
                        yield return new(SbExMakeCast(rule, caster, P8S1Rect60x10, cast.Location, cast.Rotation ?? caster.Actor.Rotation, Activation(caster)), false, true);
                    else
                        yield return new(SbExMakeCast(rule, caster, P8S1Rect60x10, caster.Actor.Position, caster.Actor.Rotation, finish), false, true);
                }
                yield break;
            case "QuadrupedalCrush":
                if (Primary != null && p8s1CrushAoe is { } crush)
                    yield return new(SbExMakeCast(rule, Primary, P8S1Circle30, crush.Origin, 0f, crush.Activation), false, true);
                yield break;
            case "BlazingFootfalls":
                if (Primary != null)
                {
                    if (p8s1NumFootfallsDone == 0)
                        yield return new(SbExMakeCast(rule, Primary, P8S1TrailblazeSafe, Center - new Vector3(0f, 0f, 20f), 0f, default), true);
                    if (p8s1NumFootfallsDone == 2)
                        yield return new(SbExMakeCast(rule, Primary, P8S1TrailblazeSafe, Center - new Vector3(20f, 0f, 0f), MathF.PI / 2f, default), true);
                    if (p8s1FootfallsFirstCrush && p8s1NumFootfallsDone < 2)
                        yield return new(SbExMakeCast(rule, Primary, P8S1Circle30, Center + new Vector3(p8s1FootfallsFirstSafeLeft ? 20f : -20f, 0f, 0f), 0f, default), true);
                    if (!p8s1FootfallsFirstCrush && p8s1NumFootfallsDone is >= 2 and < 4)
                        yield return new(SbExMakeCast(rule, Primary, P8S1Circle30, Center + new Vector3(0f, 0f, p8s1FootfallsSecondSafeTop ? 20f : -20f), 0f, default), true);
                }
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P8S1Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "TetraOctaFlareImmediate":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p8s1FlareImmStacks, p8s1FlareImmSpreads)) yield return h;
                yield break;
            case "TetraOctaFlareConceptual":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p8s1FlareConceptStacks, p8s1FlareConceptSpreads)) yield return h;
                yield break;
            case "CentaurTetraflare":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p8s1CentaurTetraStacks, [])) yield return h;
                yield break;
            case "CentaurDiflare":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p8s1CentaurDiflareStacks, [])) yield return h;
                yield break;
            case "ManifoldFlames":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p8s1ManifoldSpreads)) yield return h;
                yield break;
            case "NestOfFlamevipersBaited":
            case "NestOfFlamevipersEveryone":
            {
                var mask = rule.Component == "NestOfFlamevipersBaited" ? p8s1NestBaitedMask : p8s1NestEveryoneMask;
                if (Primary != null)
                {
                    var pPos = Primary.Actor.Position;
                    var hit = false;
                    foreach (var (pSlot, p) in SbExLivingParty(true))
                    {
                        if (pSlot < 0 || pSlot >= 64 || (mask & (1UL << pSlot)) == 0 || ReferenceEquals(p, viewer)) continue;
                        var dir = SbExAngleFromDirection(p.Actor.Position.X - pPos.X, p.Actor.Position.Z - pPos.Z);
                        var (sin, cos) = EwExDir(dir);
                        if (SbExRectCheck(viewer.Actor.Position, pPos, sin, cos, 60f, 0f, 2.5f))
                        {
                            hit = true;
                            break;
                        }
                    }
                    if (hit) yield return new("GTFO from baited aoe!");
                }
                if (rule.Component == "NestOfFlamevipersBaited" && p8s1NestBaitedActive && slot is >= 0 and < 64)
                {
                    var shouldBait = (p8s1NestBaitedForbidden & (1UL << slot)) == 0;
                    var isBaiting = (p8s1NestBaitedMask & (1UL << slot)) != 0;
                    yield return new(shouldBait ? "Move closer to bait" : "GTFO to avoid baits", shouldBait != isBaiting);
                }
                yield break;
            }
            case "Flameviper":
                if (EwExTank(viewer) && Primary != null && Primary.Actor.TargetId == p8s1FlameviperFirstTarget)
                    yield return new(viewer.Actor.Id == p8s1FlameviperFirstTarget ? "Pass aggro to co-tank" : "Taunt!");
                yield break;
            case "Footprint":
            case "QuadrupedalImpact":
                foreach (var (_, to) in P8S1Movements(viewer, rule))
                    if (!Arena.Contains(to, 0f))
                    {
                        yield return new("About to be knocked into danger!");
                        break;
                    }
                yield break;
            case "UpliftStompDead":
                if (slot is >= 0 and < 64 && p8s1UpliftOrderPerSlot[slot] > 0)
                    yield return new($"Bait order: {p8s1UpliftOrderPerSlot[slot]}", false);
                if (p8s1UpliftSpreads.Count > 0)
                {
                    foreach (var h in EwExUniformStackSpreadHints(viewer, [], p8s1UpliftSpreads)) yield return h;
                }
                else
                {
                    var isBaiting = p8s1UpliftStacks.Any(s => SbExInCircle(viewer.Actor.Position, s.Target.Actor.Position, s.Radius));
                    var shouldBait = slot is >= 0 and < 64 && p8s1UpliftOrderPerSlot[slot] == p8s1NumStomps + 1;
                    yield return new(shouldBait ? "Bait jump!" : "Avoid jump!", isBaiting != shouldBait);
                }
                yield break;
            case "Snake1":
            case "Snake2":
                foreach (var eye in P8S1ActiveEyes())
                    if (SbExInCircle(viewer.Actor.Position, eye.Position, 10000f) && EyeDanger(eye, viewer.Actor))
                    {
                        yield return new("Turn away from gaze!");
                        break;
                    }
                if (rule.Component == "Snake1" && slot is >= 0 and < 64 && p8s1Snake1Order[slot] >= 0)
                    yield return new($"Order: {(p8s1Snake1Explode[slot] ? "explode" : "petrify")} {p8s1Snake1Order[slot] + 1}", false);
                if (rule.Component == "Snake2" && slot is >= 0 and < 64)
                    yield return new($"Petrify order: {(p8s1Snake2LongPetrify[slot] ? 2 : 1)}, {(p8s1Snake2HasCrown[slot] ? "hide behind snake" : "stack between snakes")}", false);
                yield break;
        }
    }

    private IEnumerable<string> P8S1GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "SunforgeCenterHint" && Casts.Any(c => c.Rule == rule))
            yield return "Avoid center";
        if (rule.Component == "SunforgeSidesHint" && Casts.Any(c => c.Rule == rule))
            yield return "Avoid sides";
        if (rule.Component == "TetraOctaFlareConceptual" && p8s1FlareConcept != 0)
            yield return p8s1FlareConcept == 1 ? "Prepare to stack in pairs" : "Prepare to spread";
    }

    private IEnumerable<BozjaZone> P8S1Navigation(BozjaActor viewer, BozjaRule rule) => rule.Component switch
    {
        "TetraOctaFlareImmediate" => EwExUniformStackSpreadNavigation(viewer, rule, p8s1FlareImmStacks, p8s1FlareImmSpreads),
        "TetraOctaFlareConceptual" => EwExUniformStackSpreadNavigation(viewer, rule, p8s1FlareConceptStacks, p8s1FlareConceptSpreads),
        "CentaurTetraflare" => EwExUniformStackSpreadNavigation(viewer, rule, p8s1CentaurTetraStacks, []),
        "CentaurDiflare" => EwExUniformStackSpreadNavigation(viewer, rule, p8s1CentaurDiflareStacks, []),
        "ManifoldFlames" => EwExUniformStackSpreadNavigation(viewer, rule, [], p8s1ManifoldSpreads),
        "CthonicVent" => Primary != null ? p8s1VentCenters.Select((p, i) => new BozjaZone($"p8s1/vent/{i}", rule.Component, default, P8S1Circle23, p, 0f)) : [],
        "SnakingKick" => Primary != null ? [new("p8s1/snakingkick", rule.Component, default, P8S1Circle10, Primary.Actor.Position, 0f)] : [],
        "Gorgospit" => p8s1GorgospitCasters.Select((c, i) => c.Caster.Cast is { } cast
            ? new BozjaZone($"p8s1/gorgospit/{i}", rule.Component, Activation(c.Caster), P8S1Rect60x10, cast.Location, cast.Rotation ?? c.Caster.Actor.Rotation)
            : new BozjaZone($"p8s1/gorgospit/{i}", rule.Component, c.Finish, P8S1Rect60x10, c.Caster.Actor.Position, c.Caster.Actor.Rotation)),
        "QuadrupedalCrush" => p8s1CrushAoe is { } c ? [new("p8s1/crush", rule.Component, c.Activation, P8S1Circle30, c.Origin, 0f)] : [],
        "UpliftStompDead" => p8s1UpliftSpreads.Count > 0
            ? EwExUniformStackSpreadNavigation(viewer, rule, [], p8s1UpliftSpreads)
            : EwExUniformStackSpreadNavigation(viewer, rule, p8s1UpliftStacks, []),
        _ => [],
    };

    private IEnumerable<BozjaDamage> P8S1Damage(BozjaRule rule) => rule.Component switch
    {
        "TetraOctaFlareImmediate" => EwExUniformStackSpreadDamage(p8s1FlareImmStacks, p8s1FlareImmSpreads),
        "TetraOctaFlareConceptual" => EwExUniformStackSpreadDamage(p8s1FlareConceptStacks, p8s1FlareConceptSpreads),
        "CentaurTetraflare" => EwExUniformStackSpreadDamage(p8s1CentaurTetraStacks, []),
        "CentaurDiflare" => EwExUniformStackSpreadDamage(p8s1CentaurDiflareStacks, []),
        "ManifoldFlames" => EwExUniformStackSpreadDamage([], p8s1ManifoldSpreads),
        "UpliftStompDead" => p8s1UpliftSpreads.Count > 0
            ? EwExUniformStackSpreadDamage([], p8s1UpliftSpreads)
            : EwExUniformStackSpreadDamage(p8s1UpliftStacks, []),
        _ => [],
    };

    private IEnumerable<(Vector3 From, Vector3 To)> P8S1Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "Footprint" && Primary != null && !EwExIsKnockbackImmune(viewer, default))
        {
            var to = P1SAwayFromSource(viewer.Actor.Position, Primary.Actor.Position, 20f);
            if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to);
        }
        else if (rule.Component == "QuadrupedalImpact" && p8s1ImpactSource is { } src)
        {
            var to = P1SAwayFromSource(viewer.Actor.Position, src, 30f);
            if (to != viewer.Actor.Position) yield return (viewer.Actor.Position, to);
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P8S1ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "BlazingFootfalls")
        {
            var p = viewer.Actor.Position;
            if (p8s1NumFootfallsDone == 0)
            {
                var adj = p + new Vector3(p.X < Center.X ? -10f : 10f, 0f, 0f);
                if (adj != p) yield return (p, adj, false, false);
            }
            if (p8s1NumFootfallsDone == 2)
            {
                var adj = p + new Vector3(0f, 0f, p.Z < Center.Z ? -10f : 10f);
                if (adj != p) yield return (p, adj, false, false);
            }
            if (!p8s1FootfallsFirstCrush && p8s1NumFootfallsDone == 1)
            {
                var adj = P1SAwayFromSource(p, Center + new Vector3(p8s1FootfallsFirstSafeLeft ? -20f : 20f, 0f, 0f), 30f);
                if (adj != p) yield return (p, adj, false, false);
            }
            if (p8s1FootfallsFirstCrush && p8s1NumFootfallsDone == 3)
            {
                var adj = P1SAwayFromSource(p, Center + new Vector3(0f, 0f, p8s1FootfallsSecondSafeTop ? -20f : 20f), 30f);
                if (adj != p) yield return (p, adj, false, false);
            }
        }
    }

    private IEnumerable<(Vector3 Position, float Rotation, bool Danger)> P8S1ForegroundProjectedActors(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "BlazingFootfalls")
        {
            var p = viewer.Actor.Position;
            if (p8s1NumFootfallsDone == 0)
            {
                var adj = p + new Vector3(p.X < Center.X ? -10f : 10f, 0f, 0f);
                if (adj != p) yield return (adj, viewer.Actor.Rotation, true);
            }
            if (p8s1NumFootfallsDone == 2)
            {
                var adj = p + new Vector3(0f, 0f, p.Z < Center.Z ? -10f : 10f);
                if (adj != p) yield return (adj, viewer.Actor.Rotation, true);
            }
            if (!p8s1FootfallsFirstCrush && p8s1NumFootfallsDone == 1)
            {
                var adj = P1SAwayFromSource(p, Center + new Vector3(p8s1FootfallsFirstSafeLeft ? -20f : 20f, 0f, 0f), 30f);
                if (adj != p) yield return (adj, viewer.Actor.Rotation, true);
            }
            if (p8s1FootfallsFirstCrush && p8s1NumFootfallsDone == 3)
            {
                var adj = P1SAwayFromSource(p, Center + new Vector3(0f, 0f, p8s1FootfallsSecondSafeTop ? -20f : 20f), 30f);
                if (adj != p) yield return (adj, viewer.Actor.Rotation, true);
            }
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P8S1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "TetraOctaFlareImmediate":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p8s1FlareImmStacks, p8s1FlareImmSpreads))
                    yield return (cast, safe, false);
                yield break;
            case "TetraOctaFlareConceptual":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p8s1FlareConceptStacks, p8s1FlareConceptSpreads))
                    yield return (cast, safe, false);
                yield break;
            case "CentaurTetraflare":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p8s1CentaurTetraStacks, []))
                    yield return (cast, safe, false);
                yield break;
            case "CentaurDiflare":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p8s1CentaurDiflareStacks, []))
                    yield return (cast, safe, false);
                yield break;
            case "ManifoldFlames":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], p8s1ManifoldSpreads))
                    yield return (cast, safe, false);
                yield break;
            case "UpliftStompDead":
                if (p8s1UpliftSpreads.Count > 0)
                    foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], p8s1UpliftSpreads))
                        yield return (cast, safe, false);
                else
                    foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p8s1UpliftStacks, []))
                        yield return (cast, safe, false);
                yield break;
            case "NestOfFlamevipersBaited":
            case "NestOfFlamevipersEveryone":
            {
                var mask = rule.Component == "NestOfFlamevipersBaited" ? p8s1NestBaitedMask : p8s1NestEveryoneMask;
                if (Primary != null)
                {
                    var pPos = Primary.Actor.Position;
                    foreach (var (pSlot, p) in SbExLivingParty(true))
                        if (pSlot is >= 0 and < 64 && (mask & (1UL << pSlot)) != 0)
                        {
                            var dir = SbExAngleFromDirection(p.Actor.Position.X - pPos.X, p.Actor.Position.Z - pPos.Z);
                            yield return (SbExMakeCast(rule, Primary, P8S1Rect60x5, pPos, dir, default), false, false);
                        }
                }
                yield break;
            }
            case "BlazingFootfalls":
                if (Primary != null)
                {
                    if (p8s1NumFootfallsDone < 2 && p8s1FootfallsSeenVisuals > 0)
                        yield return (SbExMakeCast(rule, Primary, P8S1Circle3, Center + new Vector3(p8s1FootfallsFirstSafeLeft ? -15f : 15f, 0f, 0f), 0f, default), true, false);
                    if (p8s1NumFootfallsDone < 4 && p8s1FootfallsSeenVisuals > 1)
                        yield return (SbExMakeCast(rule, Primary, P8S1Circle3, Center + new Vector3(0f, 0f, p8s1FootfallsSecondSafeTop ? -15f : 15f), 0f, default), true, false);
                }
                yield break;
            case "Snake1":
                if (slot is >= 0 and < 64 && p8s1Snake1Order[slot] >= 0)
                {
                    var delayed = p8s1Snake1Order[slot] == 1 && p8s1SnakeNumCasts < 2;
                    yield return p8s1Snake1Explode[slot]
                        ? (SbExMakeCast(rule, viewer, P8S1Circle5, viewer.Actor.Position, 0f, default), delayed, false)
                        : (SbExMakeCast(rule, viewer, P8S1Cone25, viewer.Actor.Position, viewer.Actor.Rotation, default), delayed, false);
                }
                yield break;
            case "Snake2":
                if (slot is >= 0 and < 64)
                {
                    if (p8s1SnakeNumEyeCasts < 8)
                    {
                        var delayed = p8s1SnakeNumCasts == 0;
                        yield return p8s1Snake2LongPetrify[slot] != (p8s1SnakeNumEyeCasts < 4)
                            ? (SbExMakeCast(rule, viewer, P8S1Cone25, viewer.Actor.Position, viewer.Actor.Rotation, default), delayed, false)
                            : (SbExMakeCast(rule, viewer, P8S1Circle5, viewer.Actor.Position, 0f, default), delayed, false);
                    }
                    else if (p8s1SnakeNumBreathCasts == 0)
                    {
                        foreach (var (pSlot, player) in SbExLivingParty(true))
                            if (pSlot is >= 0 and < 64 && p8s1Snake2HasBreath[pSlot])
                                yield return (SbExMakeCast(rule, player, P8S1Circle6, player.Actor.Position, 0f, default), true, false);
                    }
                }
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P8S1ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "TetraOctaFlareImmediate":
                return DtSavUniformStackSpreadImportantPlayers(viewer, p8s1FlareImmStacks, p8s1FlareImmSpreads);
            case "TetraOctaFlareConceptual":
                return DtSavUniformStackSpreadImportantPlayers(viewer, p8s1FlareConceptStacks, p8s1FlareConceptSpreads);
            case "CentaurTetraflare":
                return DtSavUniformStackSpreadImportantPlayers(viewer, p8s1CentaurTetraStacks, []);
            case "CentaurDiflare":
                return DtSavUniformStackSpreadImportantPlayers(viewer, p8s1CentaurDiflareStacks, []);
            case "ManifoldFlames":
                return DtSavUniformStackSpreadImportantPlayers(viewer, [], p8s1ManifoldSpreads);
            case "UpliftStompDead":
                return p8s1UpliftSpreads.Count > 0
                    ? DtSavUniformStackSpreadImportantPlayers(viewer, [], p8s1UpliftSpreads)
                    : DtSavUniformStackSpreadImportantPlayers(viewer, p8s1UpliftStacks, []);
            case "Snake2":
                if (p8s1SnakeNumCrownCasts == 0)
                    return SbExLivingParty(true)
                        .Where(p => p.Slot is >= 0 and < 64 && p8s1Snake2HasCrown[p.Slot])
                        .Select(p => (p.Actor, true, (bool?)null));
                return [];
            default:
                return [];
        }
    }

    private IEnumerable<BozjaEye> P8S1ActiveEyes()
    {
        var rule = EwSavHas("Snake1") ? EwSavRule("Snake1") : EwSavHas("Snake2") ? EwSavRule("Snake2") : null;
        if (rule == null || p8s1ActiveGorgons.Count <= p8s1SnakeNumCasts)
            yield break;
        var maxAct = p8s1ActiveGorgons[p8s1SnakeNumCasts].Activation.AddSeconds(1d);
        for (var i = p8s1SnakeNumCasts; i < p8s1ActiveGorgons.Count; ++i)
        {
            var g = p8s1ActiveGorgons[i];
            if (g.Activation >= maxAct) break;
            yield return new(-(10000L + i), g.Position, g.Activation, false, g.Id, 0f, true, 10000f, rule);
        }
    }
}
