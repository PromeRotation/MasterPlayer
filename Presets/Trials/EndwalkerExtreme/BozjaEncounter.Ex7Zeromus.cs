using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private readonly List<BozjaCast> ex7EchoesCasts = [];
    private int ex7EchoesMaxCasts = 5;

    private BozjaActor? ex7SableSource;
    private readonly int[] ex7SableRoles = new int[64]; // 0=Ignore,1=Target,2=TargetNotFirst,3=Share,4=ShareNotFirst,5=Avoid

    private readonly List<EwExBait> ex7DarkMatterBaits = [];
    private readonly List<int> ex7DarkMatterRem = [];
    private readonly List<EwExStackEntry> ex7ForkedStacks = [];
    private readonly List<EwExSpreadEntry> ex7ForkedSpreads = [];
    private readonly List<(float HalfLength, Vector3 Origin, float Rotation, DateTime Activation)> ex7VisceralAoes = [];

    private readonly int[] ex7BondPartners = new int[64];
    private int ex7BondCount;
    private readonly List<EwExSpreadEntry> ex7DarkDividesSpreads = [];

    private readonly List<SbExTower> ex7FlareTowers = [];
    private readonly List<(Vector3 Origin, DateTime Activation)> ex7FlareScalds = [];
    private readonly List<EwExStackEntry> ex7SparklingStacks = [];
    private readonly List<EwExSpreadEntry> ex7SparklingSpreads = [];

    private readonly List<BozjaActor> ex7NoxTargets = [];
    private ulong ex7NoxTargetsMask;
    private sealed class Ex7Chaser(BozjaActor target, Vector3 prevPos, float moveDist, int numRemaining, DateTime nextActivation)
    {
        public readonly BozjaActor Target = target;
        public Vector3 PrevPos = prevPos;
        public float MoveDist = moveDist;
        public int NumRemaining = numRemaining;
        public DateTime NextActivation = nextActivation;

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
    private readonly List<Ex7Chaser> ex7NoxChasers = [];

    private readonly List<Vector3> ex7Meteors = [];
    private readonly (BozjaActor? TetherSource, int Order, bool Stretched, bool NonClipping)[] ex7MeteorStates = new (BozjaActor?, int, bool, bool)[64];
    private int ex7MeteorNumTethers;
    private GeometryTemplate? ex7MeteorShadowTemplate;

    private BozjaActor? ex7BlackHoleBaiter;
    private BozjaActor? ex7BlackHoleVoidzone;
    private DateTime ex7BlackHoleGrowthStart;

    private BozjaActor? ex7FracSource;
    private float ex7FracStartRot;
    private float ex7FracIncrement;
    private DateTime ex7FracStartAct;

    private readonly List<EwExStackEntry> ex7FlowStacks = [];
    private readonly List<EwExSpreadEntry> ex7FlowSpreads = [];
    private readonly List<Vector3> ex7AkhRhaiPositions = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> ex7ChasmicAoes = [];

    internal void SetEx7EchoesMaxCasts(int max) => ex7EchoesMaxCasts = max;
    internal int Ex7EchoesCasterCount => ex7EchoesCasts.Count;
    internal int Ex7DarkMatterMinRem => ex7DarkMatterRem.Count > 0 ? ex7DarkMatterRem.Min() : 0;
    internal bool Ex7ForkedActive => ex7ForkedStacks.Count > 0 || ex7ForkedSpreads.Count > 0;
    internal bool Ex7VisceralActive => ex7VisceralAoes.Count != 0;
    internal int Ex7BondCount => ex7BondCount;
    internal bool Ex7DarkDividesActive => ex7DarkDividesSpreads.Count > 0;
    internal bool Ex7SparklingActive => ex7SparklingStacks.Count > 0 || ex7SparklingSpreads.Count > 0;
    internal int Ex7NoxChaserCount => ex7NoxChasers.Count;
    internal bool Ex7BlackHoleHasBaiter => ex7BlackHoleBaiter != null;
    internal bool Ex7BlackHoleHasVoidzone => ex7BlackHoleVoidzone != null;
    internal bool Ex7FlowSpreadStackActive => ex7FlowStacks.Count > 0 || ex7FlowSpreads.Count > 0;

    private static readonly GeometryTemplate Ex7SableRect = RayRectangleTemplate.Symmetric(12f, 60f);
    private static readonly GeometryTemplate Ex7VisceralNormal = RayRectangleTemplate.Symmetric(28f, 29f);
    private static readonly GeometryTemplate Ex7VisceralOffset = RayRectangleTemplate.Symmetric(28f, 60f);
    private static readonly GeometryTemplate Ex7VoidBioVisual = new BozjaCapsuleTemplate(2f, 3f);
    private static readonly GeometryTemplate Ex7ChasmicCone = new FanTemplate(60f, 40f * (MathF.PI / 180f));
    private static readonly GeometryTemplate Ex7FracRect = RayRectangleTemplate.Symmetric(8f, 60f);

    private void ClearEwEx7()
    {
        ex7EchoesCasts.Clear();
        ex7EchoesMaxCasts = 5;
        ex7SableSource = null;
        Array.Clear(ex7SableRoles);
        ex7DarkMatterBaits.Clear();
        ex7DarkMatterRem.Clear();
        ex7ForkedStacks.Clear();
        ex7ForkedSpreads.Clear();
        ex7VisceralAoes.Clear();
        Array.Fill(ex7BondPartners, -1);
        ex7BondCount = 0;
        ex7DarkDividesSpreads.Clear();
        ex7FlareTowers.Clear();
        ex7FlareScalds.Clear();
        ex7SparklingStacks.Clear();
        ex7SparklingSpreads.Clear();
        ex7NoxTargets.Clear();
        ex7NoxTargetsMask = 0;
        ex7NoxChasers.Clear();
        ex7Meteors.Clear();
        Array.Clear(ex7MeteorStates);
        ex7MeteorNumTethers = 0;
        ex7MeteorShadowTemplate = null;
        ex7BlackHoleBaiter = null;
        ex7BlackHoleVoidzone = null;
        ex7BlackHoleGrowthStart = default;
        ex7FracSource = null;
        ex7FracStartRot = 0f;
        ex7FracIncrement = 0f;
        ex7FracStartAct = default;
        ex7FlowStacks.Clear();
        ex7FlowSpreads.Clear();
        ex7AkhRhaiPositions.Clear();
        ex7ChasmicAoes.Clear();
        ex7BigBangSpreads.Clear();
        ex7BigCrunchSpreads.Clear();
    }

    private void ClearEwEx7Rule(string name)
    {
        switch (name)
        {
            case "AbyssalEchoes": ex7EchoesCasts.Clear(); ex7EchoesMaxCasts = 5; break;
            case "SableThread": ex7SableSource = null; Array.Clear(ex7SableRoles); break;
            case "DarkMatter": ex7DarkMatterBaits.Clear(); ex7DarkMatterRem.Clear(); break;
            case "ForkedLightningDarkBeckons": ex7ForkedStacks.Clear(); ex7ForkedSpreads.Clear(); break;
            case "VisceralWhirl": ex7VisceralAoes.Clear(); break;
            case "BondsOfDarkness": Array.Fill(ex7BondPartners, -1); ex7BondCount = 0; break;
            case "DarkDivides": ex7DarkDividesSpreads.Clear(); break;
            case "FlareTowers": ex7FlareTowers.Clear(); break;
            case "FlareScald": ex7FlareScalds.Clear(); break;
            case "SparklingBrandingFlare": ex7SparklingStacks.Clear(); ex7SparklingSpreads.Clear(); break;
            case "Nox": ex7NoxTargets.Clear(); ex7NoxTargetsMask = 0; ex7NoxChasers.Clear(); break;
            case "MeteorImpactCharge":
                ex7Meteors.Clear();
                Array.Clear(ex7MeteorStates);
                ex7MeteorNumTethers = 0;
                ex7MeteorShadowTemplate = null;
                break;
            case "BlackHole":
                ex7BlackHoleBaiter = null;
                ex7BlackHoleVoidzone = null;
                ex7BlackHoleGrowthStart = default;
                break;
            case "FracturedEventide":
                ex7FracSource = null;
                ex7FracStartRot = 0f;
                ex7FracIncrement = 0f;
                ex7FracStartAct = default;
                break;
            case "FlowOfTheAbyssSpreadStack": ex7FlowStacks.Clear(); ex7FlowSpreads.Clear(); break;
            case "FlowOfTheAbyssAkhRhai": ex7AkhRhaiPositions.Clear(); break;
            case "ChasmicNails": ex7ChasmicAoes.Clear(); break;
            case "BigBangSpread": ex7BigBangSpreads.Clear(); break;
            case "BigCrunchSpread": ex7BigCrunchSpreads.Clear(); break;
        }
    }

    private void UpdateEwEx7()
    {
        if (EndwalkerExtremePhase == 0 && (Primary!.Actor.Dead || Primary.Actor.Hp <= 1 || Primary.Cast?.ActionId == 35853u))
        {
            TransitionEwExPhase(1);
            return;
        }
        if (EndwalkerExtremePhase == 1 && (Primary!.Actor.Dead || Primary.Actor.Hp <= 1 || Primary.Cast?.ActionId == 35870u))
        {
            TransitionEwExPhase(2);
            return;
        }
        if (EwExHas("DarkMatter"))
        {
            for (var i = ex7DarkMatterBaits.Count - 1; i >= 0; --i)
            {
                var t = ex7DarkMatterBaits[i].Target;
                if (t.Destroyed || t.Actor.Dead)
                {
                    ex7DarkMatterBaits.RemoveAt(i);
                    ex7DarkMatterRem.RemoveAt(i);
                }
            }
        }
        if (EwExHas("Nox"))
        {
            for (var i = ex7NoxChasers.Count - 1; i >= 0; --i)
            {
                var c = ex7NoxChasers[i];
                if ((c.Target.Destroyed || c.Target.Actor.Dead) && c.NumRemaining < 5)
                    ex7NoxChasers.RemoveAt(i);
            }
        }
    }

    private void EwEx7ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x1EB94Cu && EwExHas("BlackHole"))
        {
            ex7BlackHoleBaiter = null;
            ex7BlackHoleVoidzone = actor;
        }
    }

    private void EwEx7Animation(ulong source, uint state)
    {
        if (!EwExHas("BlackHole") || ex7BlackHoleVoidzone == null || source != ex7BlackHoleVoidzone.Actor.Id)
            return;
        if (state == 0x00100008u) ex7BlackHoleGrowthStart = Now;
        else if (state == 0x00040020u) ex7BlackHoleVoidzone = null;
    }

    private void ReplayEwEx7Rule(BozjaRule rule)
    {
        if (rule.Component == "BondsOfDarkness")
        {
            foreach (var actor in Actors.Values)
                if (actor.ObservedTether.Id == 163u)
                    EwEx7Tether(actor, actor.ObservedTether, false, rule);
        }
        else if (rule.Component == "DarkDivides" || rule.Component == "ForkedLightningDarkBeckons")
        {
            foreach (var actor in Actors.Values)
                foreach (var s in actor.Statuses.OfType<ReplayStatus>())
                    EwEx7Status(actor, s, true, rule);
        }
        else if (rule.Component == "BlackHole")
        {
            foreach (var actor in Actors.Values)
                if (!actor.Destroyed && actor.Actor.Oid == 0x1EB94Cu)
                {
                    ex7BlackHoleBaiter = null;
                    ex7BlackHoleVoidzone = actor;
                    break;
                }
        }
    }

    private void EwEx7Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!gain) return;
        if (status.Id == 3799u && (onlyRule == null || onlyRule.Component == "ForkedLightningDarkBeckons") && EwExHas("ForkedLightningDarkBeckons"))
            ex7ForkedSpreads.Add(new(actor, 5f, status.ExpiresAt));
        else if (status.Id == 3762u && (onlyRule == null || onlyRule.Component == "DarkDivides") && EwExHas("DarkDivides"))
            ex7DarkDividesSpreads.Add(new(actor, 5f, status.ExpiresAt));
    }

    private void EwEx7Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (tether.Id == 163u && (onlyRule == null || onlyRule.Component == "BondsOfDarkness") && EwExHas("BondsOfDarkness"))
        {
            var s1 = SbExSlot(source);
            var s2 = Actors.GetValueOrDefault(tether.Target) is { } tgt ? SbExSlot(tgt) : -1;
            if (s1 is >= 0 and < 64 && s2 is >= 0 and < 64)
            {
                if (lost)
                {
                    --ex7BondCount;
                    ex7BondPartners[s1] = -1;
                    ex7BondPartners[s2] = -1;
                }
                else
                {
                    ++ex7BondCount;
                    ex7BondPartners[s1] = s2;
                    ex7BondPartners[s2] = s1;
                }
            }
        }
        else if (!lost && tether.Id is >= 252u and <= 255u && (onlyRule == null || onlyRule.Component == "MeteorImpactCharge") && EwExHas("MeteorImpactCharge"))
        {
            var slot = Party.FirstOrDefault(p => p.EntityId == tether.Target)?.Slot ?? -1;
            if (slot is >= 0 and < 64)
            {
                ref var st = ref ex7MeteorStates[slot];
                if (st.TetherSource == null) st.Order = ++ex7MeteorNumTethers;
                st.TetherSource = source;
                st.Stretched = tether.Id is 254u or 255u;
                st.NonClipping = tether.Id is 253u or 255u;
            }
        }
    }

    private void EwEx7Icon(BozjaActor actor, uint icon)
    {
        switch (icon)
        {
            case 364u:
                if (EwExHas("DarkMatter") && Primary != null)
                {
                    ex7DarkMatterBaits.Add(new(Primary, actor, new CircleTemplate(8f), default));
                    ex7DarkMatterRem.Add(3);
                }
                if (EwExHas("ForkedLightningDarkBeckons"))
                {
                    var slot = SbExSlot(actor);
                    if (slot >= 0)
                        for (var i = 0; i < ex7ForkedStacks.Count; ++i)
                            ex7ForkedStacks[i] = ex7ForkedStacks[i] with { ForbiddenMask = ex7ForkedStacks[i].ForbiddenMask | (1UL << slot) };
                }
                break;
            case 62u:
                if (EwExHas("ForkedLightningDarkBeckons"))
                    ex7ForkedStacks.Add(new(actor, 6f, Now.AddSeconds(5.1d), 4, 4, 0));
                if (EwExHas("FlowOfTheAbyssSpreadStack"))
                    ex7FlowStacks.Add(new(actor, 6f, Now.AddSeconds(5d), 8, 8, 0));
                break;
            case 197u when EwExHas("Nox"):
                ex7NoxTargets.Add(actor);
                var nSlot = SbExSlot(actor);
                if (nSlot >= 0) ex7NoxTargetsMask |= 1UL << nSlot;
                break;
            case 330u when EwExHas("BlackHole"):
                ex7BlackHoleBaiter = actor;
                break;
            case 23u when EwExHas("FlowOfTheAbyssSpreadStack"):
                ex7FlowSpreads.Add(new(actor, 5f, Now.AddSeconds(5d)));
                break;
            case 211u when EwExHas("FlowOfTheAbyssSpreadStack"):
                ex7FlowStacks.Add(new(actor, 5f, Now.AddSeconds(5d), 2, 2, 0));
                break;
        }
    }

    private bool StartEwEx7Rule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        switch (rule.Component)
        {
            case "AbyssalEchoes":
                if (cast.ActionId == 35650u)
                    ex7EchoesCasts.Add(EwExMakeCast(rule, actor, new CircleTemplate(12f), cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                return true;
            case "VisceralWhirl":
            {
                var rot = cast.Rotation ?? 0f;
                var act = AllianceRaidwideActivation(actor);
                switch (cast.ActionId)
                {
                    case 35652u or 35655u:
                        ex7VisceralAoes.Add((29f, actor.Actor.Position with { Y = 0f }, rot, act));
                        break;
                    case 35653u:
                    {
                        var (s, c) = EwExDir(rot);
                        var origin = actor.Actor.Position + new Vector3(14f * c, 0f, -14f * s);
                        ex7VisceralAoes.Add((60f, origin with { Y = 0f }, rot, act));
                        break;
                    }
                    case 35656u:
                    {
                        var (s, c) = EwExDir(rot);
                        var origin = actor.Actor.Position + new Vector3(-14f * c, 0f, 14f * s);
                        ex7VisceralAoes.Add((60f, origin with { Y = 0f }, rot, act));
                        break;
                    }
                }
                return true;
            }
            case "FlareTowers":
                if (cast.ActionId == 35680u)
                    ex7FlareTowers.Add(new(cast.Location, 5f, 4, 4, 0, AllianceRaidwideActivation(actor)));
                return true;
            case "SparklingBrandingFlare":
            {
                var act = AllianceRaidwideActivation(actor);
                if (cast.ActionId == 35685u && Actors.GetValueOrDefault(cast.TargetId) is { } brTarget)
                    ex7SparklingStacks.Add(new(brTarget, 4f, act, 2, int.MaxValue, 0));
                else if (cast.ActionId == 35684u && Actors.GetValueOrDefault(cast.TargetId) is { } spTarget)
                    ex7SparklingSpreads.Add(new(spTarget, 4f, act));
                return true;
            }
            case "Nox":
                if (cast.ActionId == 36138u)
                {
                    var pos = cast.Location;
                    BozjaActor? target = null;
                    var minSq = float.MaxValue;
                    for (var i = 0; i < ex7NoxTargets.Count; ++i)
                    {
                        var t = ex7NoxTargets[i];
                        var sq = DistanceSquared(t.Actor.Position, pos);
                        if (sq < minSq) { minSq = sq; target = t; }
                    }
                    if (target != null)
                    {
                        ex7NoxTargets.Remove(target);
                        var s = SbExSlot(target);
                        if (s >= 0) ex7NoxTargetsMask &= ~(1UL << s);
                        ex7NoxChasers.Add(new(target, pos, 0f, 5, AllianceRaidwideActivation(actor)));
                    }
                }
                return true;
            case "BigBangSpread":
                if (cast.ActionId == 35806u && Actors.GetValueOrDefault(cast.TargetId) is { } bbTarget)
                    ex7BigBangSpreads.Add(new(bbTarget, 5f, AllianceRaidwideActivation(actor)));
                return true;
            case "BigCrunchSpread":
                if (cast.ActionId == 36146u && Actors.GetValueOrDefault(cast.TargetId) is { } bcTarget)
                    ex7BigCrunchSpreads.Add(new(bcTarget, 5f, AllianceRaidwideActivation(actor)));
                return true;
            case "FracturedEventide":
                if (cast.ActionId == 35646u)
                {
                    ex7FracSource = actor;
                    ex7FracStartRot = cast.Rotation ?? 0f;
                    ex7FracIncrement = (ex7FracStartRot > 0f ? -7f : 7f) * (MathF.PI / 180f);
                    ex7FracStartAct = AllianceRaidwideActivation(actor);
                }
                return true;
            case "ChasmicNails":
                if (cast.ActionId is 35705u or 35706u or 35707u or 35708u or 35709u)
                {
                    ex7ChasmicAoes.Add((cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                    if (ex7ChasmicAoes.Count == 5)
                        ex7ChasmicAoes.Sort((x, y) => x.Activation.CompareTo(y.Activation));
                }
                return true;
            case "MiasmicBlast":
            case "ProminenceSpine":
            case "BigBangPuddle":
            case "BigCrunchPuddle":
            case "MeteorImpactProximity":
            case "MeteorImpactExplosion":
            case "NostalgiaDimensionalSurge":
            case "FlowOfTheAbyssDimensionalSurge":
            {
                var shape = Ex7SimpleShape(cast.ActionId);
                if (shape != null)
                    Casts.Add(EwExMakeCast(rule, actor, shape, cast.Location, cast.Rotation ?? 0f, AllianceRaidwideActivation(actor)));
                return true;
            }
        }
        return false;
    }

    private static GeometryTemplate? Ex7SimpleShape(uint aid) => aid switch
    {
        35657u => new DungeonCrossTemplate(60f, 5f),
        35683u => RayRectangleTemplate.Symmetric(10f, 60f),
        35662u or 36145u or 35710u => new CircleTemplate(5f),
        35676u or 36148u => new CircleTemplate(10f),
        35714u => RayRectangleTemplate.Symmetric(14f, 60f),
        _ => null,
    };

    private bool FinishEwEx7Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "AbyssalEchoes":
                ex7EchoesCasts.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "VisceralWhirl":
                if (spell.ActionId is 35652u or 35653u or 35655u or 35656u)
                    ex7VisceralAoes.RemoveAll(a => MathF.Abs(MathF.IEEERemainder(a.Rotation - (spell.Rotation ?? 0f), MathF.Tau)) <= 0.05f);
                return true;
            case "FlareTowers":
                ex7FlareTowers.RemoveAll(t => SbExInCircle(t.Position, spell.Location, 0.5f));
                return true;
            case "SparklingBrandingFlare":
                if (spell.ActionId == 35685u) ex7SparklingStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                else if (spell.ActionId == 35684u) ex7SparklingSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "ChasmicNails":
                if (ex7ChasmicAoes.Count > 0) ex7ChasmicAoes.RemoveAt(0);
                IncEwExCount("ChasmicNails");
                return true;
            case "BigBangSpread":
                if (spell.ActionId == 35806u) ex7BigBangSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "BigCrunchSpread":
                if (spell.ActionId == 36146u) ex7BigCrunchSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
        }
        return false;
    }

    private readonly List<EwExSpreadEntry> ex7BigBangSpreads = [];
    private readonly List<EwExSpreadEntry> ex7BigCrunchSpreads = [];

    private void EwEx7Effect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        switch (action)
        {
            case 35650u when EwExHas("AbyssalEchoes"): IncEwExCount("AbyssalEchoes"); break;
            case 35567u when EwExHas("SableThread"):
                ex7SableSource = caster;
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s < 64)
                        ex7SableRoles[s] = p.Actor.Id == target ? 1 : EwExTank(p) ? 3 : 4;
                break;
            case 35643u when EwExHas("SableThread"): IncEwExCount("SableThread"); break;
            case 35716u when EwExHas("DarkMatter"):
                IncEwExCount("DarkMatter");
                for (var i = 0; i < ex7DarkMatterBaits.Count; ++i)
                    if (ex7DarkMatterBaits[i].Target.Actor.Id == target) { --ex7DarkMatterRem[i]; break; }
                break;
            case 35668u or 36154u when EwExHas("ForkedLightningDarkBeckons"):
                ex7ForkedStacks.Clear();
                ex7ForkedSpreads.Clear();
                break;
            case 35657u when EwExHas("MiasmicBlast"): IncEwExCount("MiasmicBlast"); break;
            case 35666u when EwExHas("DarkDivides"): ex7DarkDividesSpreads.Clear(); break;
            case 35680u:
                if (EwExHas("FlareTowers")) IncEwExCount("FlareTowers");
                if (EwExHas("FlareScald")) ex7FlareScalds.Add((caster.Actor.Position, Now.AddSeconds(2.1d)));
                break;
            case 35766u or 35682u when EwExHas("FlareScald"): IncEwExCount("FlareScald"); break;
            case 35683u when EwExHas("ProminenceSpine"): IncEwExCount("ProminenceSpine"); break;
            case 36138u or 36132u when EwExHas("Nox"):
            {
                IncEwExCount("Nox");
                var pos = target == caster.Actor.Id ? SbExQuantized(caster.Actor.Position)
                    : Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? caster.Actor.Position;
                Ex7Chaser? best = null;
                var minSq = float.MaxValue;
                for (var i = 0; i < ex7NoxChasers.Count; ++i)
                {
                    var c = ex7NoxChasers[i];
                    var sq = DistanceSquared(c.PredictedPosition(), pos);
                    if (sq < minSq) { minSq = sq; best = c; }
                }
                if (best != null)
                {
                    if (--best.NumRemaining <= 0) ex7NoxChasers.Remove(best);
                    else { best.PrevPos = pos; best.MoveDist = 5.5f; best.NextActivation = Now.AddSeconds(1.6d); }
                }
                break;
            }
            case 35676u:
                if (EwExHas("MeteorImpactProximity")) IncEwExCount("MeteorImpactProximity");
                if (EwExHas("MeteorImpactCharge")) ex7Meteors.Add(caster.Actor.Position);
                break;
            case 35672u or 35673u when EwExHas("MeteorImpactCharge"):
            {
                var pos = position ?? caster.Actor.Position;
                ex7Meteors.Add(pos);
                IncEwExCount("MeteorImpactCharge");
                var minSq = float.MaxValue;
                var bestSlot = -1;
                foreach (var (s, p) in SbExLivingParty(true))
                {
                    var sq = DistanceSquared(p.Actor.Position, pos);
                    if (sq < minSq) { minSq = sq; bestSlot = s; }
                }
                if (bestSlot is >= 0 and < 64) ex7MeteorStates[bestSlot].TetherSource = null;
                break;
            }
            case 36148u when EwExHas("MeteorImpactExplosion"): IncEwExCount("MeteorImpactExplosion"); break;
            case 35646u or 35762u when EwExHas("FracturedEventide"): IncEwExCount("FracturedEventide"); break;
            case 35710u when EwExHas("NostalgiaDimensionalSurge"): IncEwExCount("NostalgiaDimensionalSurge"); break;
            case 35693u or 35694u or 35695u or 35696u or 35697u or 35698u or 35699u when EwExHas("Nostalgia"): IncEwExCount("Nostalgia"); break;
            case 35714u when EwExHas("FlowOfTheAbyssDimensionalSurge"): IncEwExCount("FlowOfTheAbyssDimensionalSurge"); break;
            case 35700u or 35702u or 35703u:
                if (EwExHas("FlowOfTheAbyssSpreadStack")) { ex7FlowSpreads.Clear(); ex7FlowStacks.Clear(); }
                if (action == 35700u && EwExHas("FlowOfTheAbyssAkhRhai"))
                    ex7AkhRhaiPositions.Add(SbExQuantized(caster.Actor.Position));
                break;
            case 35701u when EwExHas("FlowOfTheAbyssAkhRhai"):
                IncEwExCount("FlowOfTheAbyssAkhRhai");
                if (EwExCount("FlowOfTheAbyssAkhRhai") >= ex7AkhRhaiPositions.Count * 10)
                    ex7AkhRhaiPositions.Clear();
                break;
        }
    }

    private BozjaActor? Ex7MeteorSourceIfActive(int slot)
    {
        if (slot is < 0 or >= 64) return null;
        var st = ex7MeteorStates[slot];
        var casts = EwExCount("MeteorImpactCharge");
        return casts < 4 ? (st.Order < 4 ? st.TetherSource : null)
            : casts < 8 ? (st.Order < 8 ? st.TetherSource : null) : null;
    }

    private static GeometryTemplate Ex7BuildMeteorShadowTemplate(Vector3 sourcePos, List<Vector3> meteors)
    {
        var center = EndwalkerExtremeCatalog.ArenaCenter;
        var polys = new List<Vector2[]>(meteors.Count);
        const float r = 2f;
        const float maxError = 0.05f;
        for (var i = 0; i < meteors.Count; ++i)
        {
            var mx = meteors[i].X - sourcePos.X;
            var mz = meteors[i].Z - sourcePos.Z;
            var len = MathF.Sqrt(mx * mx + mz * mz);
            if (len <= r * 2f) continue;
            var dirToM = SbExAngleFromDirection(mx, mz);
            var halfAngle = MathF.Asin(r * 2f / len);
            var dirFromM = dirToM + MathF.PI;
            var halfFromM = MathF.PI * 0.5f - halfAngle;
            var start = dirFromM + halfFromM;
            var end = dirFromM - halfFromM;
            var radius = r * 2f;
            var segs = Math.Max(3, (int)MathF.Ceiling(MathF.Abs(end - start) / (2f * MathF.Acos(Math.Clamp(1f - maxError / radius, -1f, 1f)))));
            var verts = new Vector2[segs + 3];
            var offM = new Vector2(meteors[i].X - center.X, meteors[i].Z - center.Z);
            for (var j = 0; j <= segs; ++j)
            {
                var ang = start + (end - start) * j / segs;
                var (s, c) = EwExDir(ang);
                verts[j] = new(offM.X + radius * s, offM.Y + radius * c);
            }
            var (s1, c1) = EwExDir(dirToM + halfAngle);
            var (s2, c2) = EwExDir(dirToM - halfAngle);
            verts[segs + 1] = new(sourcePos.X - center.X + 100f * s1, sourcePos.Z - center.Z + 100f * c1);
            verts[segs + 2] = new(sourcePos.X - center.X + 100f * s2, sourcePos.Z - center.Z + 100f * c2);
            polys.Add(verts);
        }
        var cp = ClipperPolygon.Difference(polys, [], out _, out _, out _, out _);
        return new JeunoClipperPolygonTemplate(cp, center);
    }

    private float Ex7BlackHoleRadius()
        => ex7BlackHoleGrowthStart == default ? 5f : MathF.Min(35f, 5f + 3.3f * (float)(Now - ex7BlackHoleGrowthStart).TotalSeconds);

    private IEnumerable<(BozjaActor Target, Vector3 Origin, float DirX, float DirZ, float Length)> Ex7SableAoes(int skipSlot = -1)
    {
        if (ex7SableSource == null) yield break;
        foreach (var (s, p) in SbExLivingParty(true))
        {
            if (s == skipSlot || s >= 64 || ex7SableRoles[s] is not (1 or 2)) continue;
            var dx = p.Actor.Position.X - ex7SableSource.Actor.Position.X;
            var dz = p.Actor.Position.Z - ex7SableSource.Actor.Position.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            var nx = len > 0f ? dx / len : 0f;
            var nz = len > 0f ? dz / len : 0f;
            yield return (p, ex7SableSource.Actor.Position, nx, nz, 60f);
        }
    }

    private IEnumerable<BozjaAoe> EwEx7Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AbyssalEchoes":
            {
                var count = Math.Min(ex7EchoesCasts.Count, ex7EchoesMaxCasts);
                for (var i = 0; i < count; ++i)
                    yield return new(ex7EchoesCasts[i], false);
                yield break;
            }
            case "SableThread":
                if (viewer != null && SbExSlot(viewer) is var sSlot and >= 0 and < 64 && ex7SableRoles[sSlot] != 0)
                {
                    var dangerous = ex7SableRoles[sSlot] == 5;
                    foreach (var aoe in Ex7SableAoes())
                        yield return new(EwExMakeCast(rule, ex7SableSource!, Ex7SableRect, aoe.Origin,
                            SbExAngleFromDirection(aoe.DirX, aoe.DirZ), default), false, SafeColor: !dangerous);
                }
                yield break;
            case "DarkMatter":
                foreach (var a in EwExBaitVisible(viewer, rule, ex7DarkMatterBaits, true)) yield return a;
                yield break;
            case "VisceralWhirl":
                if (Primary != null)
                    foreach (var a in ex7VisceralAoes)
                        yield return new(EwExMakeCast(rule, Primary, a.HalfLength < 40f ? Ex7VisceralNormal : Ex7VisceralOffset,
                            a.Origin, a.Rotation, a.Activation), false);
                yield break;
            case "VoidBio":
                foreach (var z in Actors.Values.OrderBy(a => a.BirthOrder))
                    if (!z.Destroyed && z.Actor.Oid == 0x40AFu && !z.Actor.Dead)
                        yield return new(EwExMakeCast(rule, z, Ex7VoidBioVisual, z.Actor.Position, 0f, default), false);
                yield break;
            case "FlareScald":
                if (Primary != null)
                {
                    var shape = new CircleTemplate(5f);
                    foreach (var s in ex7FlareScalds)
                        yield return new(EwExMakeCast(rule, Primary, shape, s.Origin, 0f, s.Activation), false);
                }
                yield break;
            case "Nox":
                if (Primary != null)
                {
                    var shape = new CircleTemplate(10f);
                    foreach (var c in ex7NoxChasers)
                    {
                        var pos = c.PredictedPosition();
                        var dx = pos.X - c.PrevPos.X;
                        var dz = pos.Z - c.PrevPos.Z;
                        var rot = (dx * dx + dz * dz) > 0f ? SbExAngleFromDirection(dx, dz) : 0f;
                        yield return new(EwExMakeCast(rule, Primary, shape, pos, rot, c.NextActivation), false);
                    }
                }
                yield break;
            case "MeteorImpactCharge":
                if (viewer != null && SbExSlot(viewer) is var mSlot && Ex7MeteorSourceIfActive(mSlot) is { } mSrc && Primary != null)
                {
                    ex7MeteorShadowTemplate ??= Ex7BuildMeteorShadowTemplate(mSrc.Actor.Position, ex7Meteors);
                    yield return new(EwExMakeCast(rule, Primary, ex7MeteorShadowTemplate, EndwalkerExtremeCatalog.ArenaCenter, 0f, default), false);
                }
                yield break;
            case "BlackHole":
                if (ex7BlackHoleVoidzone != null && Primary != null)
                    yield return new(EwExMakeCast(rule, Primary, new CircleTemplate(Ex7BlackHoleRadius()), ex7BlackHoleVoidzone.Actor.Position, 0f, default), false);
                yield break;
            case "FracturedEventide":
                if (ex7FracSource != null)
                {
                    var casts = EwExCount("FracturedEventide");
                    for (var i = casts + 1; i < 21; ++i)
                        yield return new(EwExMakeCast(rule, ex7FracSource, Ex7FracRect, ex7FracSource.Actor.Position,
                            ex7FracStartRot + i * ex7FracIncrement, ex7FracStartAct.AddSeconds(0.5d * i)), false);
                    if (casts < 21)
                        yield return new(EwExMakeCast(rule, ex7FracSource, Ex7FracRect, ex7FracSource.Actor.Position,
                            ex7FracStartRot + casts * ex7FracIncrement, ex7FracStartAct.AddSeconds(0.5d * casts)), true);
                }
                yield break;
            case "FlowOfTheAbyssAkhRhai":
                if (Primary != null && ex7AkhRhaiPositions.Count > 0)
                {
                    var shape = new CircleTemplate(5f);
                    foreach (var p in ex7AkhRhaiPositions)
                        yield return new(EwExMakeCast(rule, Primary, shape, p, 0f, default), false);
                }
                yield break;
            case "ChasmicNails":
                if (Primary != null && ex7ChasmicAoes.Count > 0)
                {
                    var max = Math.Min(ex7ChasmicAoes.Count, 3);
                    for (var i = 0; i < max; ++i)
                    {
                        var a = ex7ChasmicAoes[i];
                        var danger = i == 0 && ex7ChasmicAoes.Count > 1;
                        yield return new(EwExMakeCast(rule, Primary, Ex7ChasmicCone, a.Origin, a.Rotation, a.Activation), danger);
                    }
                }
                yield break;
        }
    }

    private IEnumerable<BozjaHint> EwEx7Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SableThread":
                if (ex7SableSource != null && SbExSlot(viewer) is var slot and >= 0 and < 64)
                {
                    var role = ex7SableRoles[slot];
                    var myDistSq = DistanceSquared(viewer.Actor.Position, ex7SableSource.Actor.Position);
                    if (role == 2)
                    {
                        if (Ex7SableAoes(slot).Any(a => SbExRectCheck(viewer.Actor.Position, a.Origin, a.DirX, a.DirZ, 60f, 0f, 6f)))
                            yield return new("GTFO from other charges!", true);
                        else
                        {
                            var dx = viewer.Actor.Position.X - ex7SableSource.Actor.Position.X;
                            var dz = viewer.Actor.Position.Z - ex7SableSource.Actor.Position.Z;
                            var len = MathF.Sqrt(dx * dx + dz * dz);
                            var nx = len > 0f ? dx / len : 0f;
                            var nz = len > 0f ? dz / len : 0f;
                            if (!SbExLivingParty(true).Any(p => p.Slot < 64 && ex7SableRoles[p.Slot] == 3
                                && SbExRectCheck(p.Actor.Actor.Position, ex7SableSource.Actor.Position, nx, nz, 60f, 0f, 6f)
                                && DistanceSquared(p.Actor.Actor.Position, ex7SableSource.Actor.Position) < myDistSq))
                                yield return new("Hide behind tank!", true);
                        }
                    }
                    else if (role is 3 or 4)
                    {
                        var badShare = false;
                        var numShares = 0;
                        var aoes = Ex7SableAoes().ToArray();
                        foreach (var aoe in aoes)
                        {
                            if (!SbExRectCheck(viewer.Actor.Position, aoe.Origin, aoe.DirX, aoe.DirZ, 60f, 0f, 6f)) continue;
                            if (++numShares > 1) break;
                            var hasCloserOther = SbExLivingParty(true).Any(p =>
                            {
                                if (p.Slot >= 64) return false;
                                var r = ex7SableRoles[p.Slot];
                                if (role == 3 ? (r is not (4 or 2)) : r != 3) return false;
                                return SbExRectCheck(p.Actor.Actor.Position, aoe.Origin, aoe.DirX, aoe.DirZ, 60f, 0f, 6f)
                                    && DistanceSquared(p.Actor.Actor.Position, ex7SableSource.Actor.Position) < myDistSq;
                            });
                            badShare = role == 3 ? hasCloserOther : !hasCloserOther;
                        }
                        if (numShares == 0) yield return new("Stay inside charge!", true);
                        else if (numShares > 1) yield return new("Stay in single charge!", true);
                        else if (badShare) yield return new(role == 3 ? "Move closer to charge source!" : "Hide behind tank!", true);
                    }
                    else if (role == 5 && Ex7SableAoes().Any(a => SbExRectCheck(viewer.Actor.Position, a.Origin, a.DirX, a.DirZ, 60f, 0f, 6f)))
                        yield return new("GTFO from charge!", true);
                }
                yield break;
            case "DarkMatter":
                foreach (var h in EwExBaitHints(viewer, ex7DarkMatterBaits, true, 0)) yield return h;
                yield break;
            case "ForkedLightningDarkBeckons":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex7ForkedStacks, ex7ForkedSpreads)) yield return h;
                yield break;
            case "BondsOfDarkness":
                if (SbExSlot(viewer) is var bSlot and >= 0 and < 64 && ex7BondPartners[bSlot] >= 0)
                    yield return new("Break tether!", true);
                yield break;
            case "DarkDivides":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ex7DarkDividesSpreads)) yield return h;
                yield break;
            case "FlareTowers":
                foreach (var h in SbExTowerHints(viewer, ex7FlareTowers)) yield return h;
                yield break;
            case "SparklingBrandingFlare":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex7SparklingStacks, ex7SparklingSpreads)) yield return h;
                yield break;
            case "BigBangSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ex7BigBangSpreads)) yield return h;
                yield break;
            case "BigCrunchSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ex7BigCrunchSpreads)) yield return h;
                yield break;
            case "MeteorImpactCharge":
            {
                var mSlot = SbExSlot(viewer);
                if (Ex7MeteorSourceIfActive(mSlot) != null && mSlot < 64)
                {
                    var st = ex7MeteorStates[mSlot];
                    if (!st.NonClipping) yield return new("Avoid other meteors!", true);
                    if (!st.Stretched) yield return new("Stretch the tether!", true);
                }
                foreach (var (i, p) in SbExLivingParty(true))
                {
                    if (ReferenceEquals(p, viewer)) continue;
                    if (Ex7MeteorSourceIfActive(i) is { } src)
                    {
                        var dx = p.Actor.Position.X - src.Actor.Position.X;
                        var dz = p.Actor.Position.Z - src.Actor.Position.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        var nx = len > 0f ? dx / len : 0f;
                        var nz = len > 0f ? dz / len : 0f;
                        if (SbExInCircle(viewer.Actor.Position, p.Actor.Position, 2f)
                            || SbExRectCheck(viewer.Actor.Position, src.Actor.Position, nx, nz, len, 0f, 2f))
                        {
                            yield return new("GTFO from charges!", true);
                            break;
                        }
                    }
                }
                yield break;
            }
            case "BlackHole":
                if (ReferenceEquals(ex7BlackHoleBaiter, viewer))
                {
                    if (SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 5f)))
                        yield return new("GTFO from raid!", true);
                }
                else if (ex7BlackHoleBaiter != null && SbExInCircle(viewer.Actor.Position, ex7BlackHoleBaiter.Actor.Position, 5f))
                    yield return new("GTFO from black hole baiter!", true);
                yield break;
            case "FlowOfTheAbyssSpreadStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ex7FlowStacks, ex7FlowSpreads)) yield return h;
                yield break;
        }
    }

    private IEnumerable<string> EwEx7GlobalHints(BozjaRule rule) => [];

    private IEnumerable<BozjaZone> EwEx7Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AbyssalEchoes":
            {
                var count = Math.Min(ex7EchoesCasts.Count, ex7EchoesMaxCasts);
                for (var i = 0; i < count; ++i)
                {
                    var c = ex7EchoesCasts[i];
                    yield return new($"ewex/echoes/{i}", rule.Component, c.Activation, c.ShapeOverride!, c.Origin, c.Rotation);
                }
                yield break;
            }
            case "SableThread":
                if (ex7SableSource != null && SbExSlot(viewer) is var sSlot and >= 0 and < 64)
                {
                    var role = ex7SableRoles[sSlot];
                    if (role is 1 or 2)
                    {
                        BozjaActor? closest = null;
                        var minSq = float.MaxValue;
                        foreach (var (ps, p) in SbExLivingParty(true))
                        {
                            if (ps < 64 && ex7SableRoles[ps] is 3 or 4)
                            {
                                var sq = DistanceSquared(p.Actor.Position, viewer.Actor.Position);
                                if (sq < minSq) { minSq = sq; closest = p; }
                            }
                        }
                        if (closest != null)
                        {
                            var dx = closest.Actor.Position.X - ex7SableSource.Actor.Position.X;
                            var dz = closest.Actor.Position.Z - ex7SableSource.Actor.Position.Z;
                            var len = MathF.Sqrt(dx * dx + dz * dz);
                            var nx = len > 0f ? dx / len : 0f;
                            var nz = len > 0f ? dz / len : 0f;
                            yield return new("ewex/sable/target", rule.Component, default,
                                new SbExInvertedRectSdfTemplate(ex7SableSource.Actor.Position, nx, nz, 60f, 0f, 3f),
                                ex7SableSource.Actor.Position, 0f);
                        }
                    }
                    else if (role is 3 or 4)
                    {
                        var rects = Ex7SableAoes().Select(a => (ISbExDistanceTemplate)new SbExInvertedRectSdfTemplate(a.Origin, a.DirX, a.DirZ, 60f, 0f, 6f)).ToArray();
                        if (rects.Length == 1)
                            yield return new("ewex/sable/share", rule.Component, default, (GeometryTemplate)rects[0], ex7SableSource.Actor.Position, 0f);
                        else if (rects.Length > 1)
                            yield return new("ewex/sable/share", rule.Component, default, new EwExOutsideOfUnionSdfTemplate(rects), ex7SableSource.Actor.Position, 0f);
                    }
                }
                yield break;
            case "DarkMatter":
                foreach (var z in EwExBaitNavigation(viewer, rule, ex7DarkMatterBaits, true)) yield return z;
                yield break;
            case "ForkedLightningDarkBeckons":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex7ForkedStacks, ex7ForkedSpreads)) yield return z;
                yield break;
            case "VisceralWhirl":
                for (var i = 0; i < ex7VisceralAoes.Count; ++i)
                {
                    var a = ex7VisceralAoes[i];
                    yield return new($"ewex/visceral/{i}", rule.Component, a.Activation,
                        a.HalfLength < 40f ? Ex7VisceralNormal : Ex7VisceralOffset, a.Origin, a.Rotation);
                }
                yield break;
            case "VoidBio":
            {
                var bubbles = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x40AFu && !a.Actor.Dead).OrderBy(a => a.BirthOrder).ToArray();
                if (bubbles.Length > 0)
                {
                    var (ds, dc) = EwExDir(-0.003f * (MathF.PI / 180f));
                    var futureAct = Now.AddSeconds(1.5d);
                    for (var i = 0; i < bubbles.Length; ++i)
                    {
                        var pos = bubbles[i].Actor.Position with { Y = 0f };
                        yield return new($"ewex/voidbio/future/{i}", rule.Component, futureAct,
                            new EwExCapsuleSdfTemplate(pos, ds, dc, 3f, 2f), pos, 0f);
                        yield return new($"ewex/voidbio/now/{i}", rule.Component, default,
                            new CircleTemplate(2f), pos, 0f);
                    }
                }
                yield break;
            }
            case "DarkDivides":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ex7DarkDividesSpreads)) yield return z;
                yield break;
            case "FlareTowers":
                foreach (var z in SbExTowerNavigation(viewer, rule, ex7FlareTowers, "ewex/flaretowers")) yield return z;
                yield break;
            case "FlareScald":
            {
                var shape = new CircleTemplate(5f);
                for (var i = 0; i < ex7FlareScalds.Count; ++i)
                    yield return new($"ewex/flarescald/{i}", rule.Component, ex7FlareScalds[i].Activation, shape, ex7FlareScalds[i].Origin, 0f);
                yield break;
            }
            case "SparklingBrandingFlare":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex7SparklingStacks, ex7SparklingSpreads)) yield return z;
                yield break;
            case "Nox":
            {
                var idx = 0;
                foreach (var c in ex7NoxChasers)
                {
                    var predicted = c.PredictedPosition();
                    var isTarget = ReferenceEquals(c.Target, viewer);
                    var r = isTarget ? 15.5f : 11f;
                    var pos = predicted;
                    if (isTarget)
                    {
                        var (sin, cos) = EwExDir(viewer.Actor.Rotation);
                        pos = new Vector3(predicted.X - 10f * sin, 0f, predicted.Z - 10f * cos);
                    }
                    yield return new($"ewex/nox/{idx++}", rule.Component, c.NextActivation, new CircleTemplate(r), pos, 0f);
                }
                yield break;
            }
            case "BigBangSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ex7BigBangSpreads)) yield return z;
                yield break;
            case "BigCrunchSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ex7BigCrunchSpreads)) yield return z;
                yield break;
            case "MeteorImpactCharge":
                if (ex7MeteorShadowTemplate != null)
                    yield return new("ewex/meteorshadow", rule.Component, default, ex7MeteorShadowTemplate, EndwalkerExtremeCatalog.ArenaCenter, 0f);
                yield break;
            case "FracturedEventide":
                if (ex7FracSource != null)
                {
                    var casts = EwExCount("FracturedEventide");
                    for (var i = casts; i < 21; ++i)
                        yield return new($"ewex/fractured/{i}", rule.Component, ex7FracStartAct.AddSeconds(0.5d * i),
                            Ex7FracRect, ex7FracSource.Actor.Position, ex7FracStartRot + i * ex7FracIncrement);
                }
                yield break;
            case "FlowOfTheAbyssSpreadStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ex7FlowStacks, ex7FlowSpreads)) yield return z;
                yield break;
            case "FlowOfTheAbyssAkhRhai":
            {
                var shape = new CircleTemplate(5f);
                for (var i = 0; i < ex7AkhRhaiPositions.Count; ++i)
                    yield return new($"ewex/akhrhai/{i}", rule.Component, default, shape, ex7AkhRhaiPositions[i], 0f);
                yield break;
            }
            case "ChasmicNails":
            {
                var max = Math.Min(ex7ChasmicAoes.Count, 3);
                for (var i = 0; i < max; ++i)
                    yield return new($"ewex/chasmic/{i}", rule.Component, ex7ChasmicAoes[i].Activation, Ex7ChasmicCone,
                        ex7ChasmicAoes[i].Origin, ex7ChasmicAoes[i].Rotation);
                yield break;
            }
        }
    }

    private IEnumerable<BozjaDamage> EwEx7Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SableThread":
                foreach (var aoe in Ex7SableAoes())
                {
                    ulong mask = 0;
                    foreach (var (slot, p) in SbExLivingParty(true))
                        if (SbExRectCheck(p.Actor.Position, aoe.Origin, aoe.DirX, aoe.DirZ, 60f, 0f, 6f))
                            mask |= 1UL << slot;
                    yield return new(mask, default, "Raidwide");
                }
                yield break;
            case "ForkedLightningDarkBeckons":
                foreach (var d in EwExUniformStackSpreadDamage(ex7ForkedStacks, ex7ForkedSpreads)) yield return d;
                yield break;
            case "DarkDivides":
                foreach (var d in EwExUniformStackSpreadDamage([], ex7DarkDividesSpreads)) yield return d;
                yield break;
            case "FlareTowers":
                foreach (var d in SbExTowerDamage(ex7FlareTowers)) yield return d;
                yield break;
            case "MeteorImpactProximity":
            {
                BozjaCast? first = null;
                foreach (var c in Casts)
                    if (c.Rule == rule) { first = c; break; }
                if (first != null)
                {
                    ulong mask = 0;
                    foreach (var (slot, _) in SbExLivingParty()) mask |= 1UL << slot;
                    yield return new(mask, first.Activation, "Raidwide");
                }
                yield break;
            }
            case "FlowOfTheAbyssSpreadStack":
                foreach (var d in EwExUniformStackSpreadDamage(ex7FlowStacks, ex7FlowSpreads)) yield return d;
                yield break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> EwEx7ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DarkMatter":
                foreach (var o in EwExBaitOutlines(viewer, rule, ex7DarkMatterBaits, true)) yield return o;
                yield break;
            case "ForkedLightningDarkBeckons":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex7ForkedStacks, ex7ForkedSpreads)) yield return o;
                yield break;
            case "DarkDivides":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ex7DarkDividesSpreads)) yield return o;
                yield break;
            case "FlareTowers":
            {
                var slot = SbExSlot(viewer);
                foreach (var t in ex7FlareTowers)
                    yield return (EwExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation),
                        slot >= 0 && (t.ForbiddenMask & (1UL << slot)) == 0);
                yield break;
            }
            case "SparklingBrandingFlare":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex7SparklingStacks, ex7SparklingSpreads)) yield return o;
                yield break;
            case "BigBangSpread":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ex7BigBangSpreads)) yield return o;
                yield break;
            case "BigCrunchSpread":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ex7BigCrunchSpreads)) yield return o;
                yield break;
            case "MeteorImpactCharge":
                if (Primary != null)
                {
                    var shape = new CircleTemplate(2f);
                    foreach (var m in ex7Meteors)
                        yield return (EwExMakeCast(rule, Primary, shape, m, 0f, default), true);
                    if (Ex7MeteorSourceIfActive(SbExSlot(viewer)) is { } pcSrc)
                        yield return (EwExMakeCast(rule, Primary, new CircleTemplate(26f), pcSrc.Actor.Position, 0f, default), false);
                }
                yield break;
            case "BlackHole":
                if (ex7BlackHoleBaiter != null)
                    yield return (EwExMakeCast(rule, ex7BlackHoleBaiter, new CircleTemplate(5f), ex7BlackHoleBaiter.Actor.Position, 0f, default), false);
                yield break;
            case "FlowOfTheAbyssSpreadStack":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ex7FlowStacks, ex7FlowSpreads)) yield return o;
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> EwEx7ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BondsOfDarkness":
                if (SbExSlot(viewer) is var slot and >= 0 and < 64 && ex7BondPartners[slot] is var pSlot and >= 0)
                    if (Party.FirstOrDefault(m => m.Slot == pSlot) is { } pm && Actors.GetValueOrDefault(pm.EntityId) is { Destroyed: false } partner)
                        yield return (viewer.Actor.Position, partner.Actor.Position, false);
                yield break;
            case "Nox":
                foreach (var c in ex7NoxChasers)
                    yield return (c.PrevPos, c.Target.Actor.Position, false);
                yield break;
            case "MeteorImpactCharge":
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s < 64 && Ex7MeteorSourceIfActive(s) is { } src)
                        yield return (src.Actor.Position, p.Actor.Position, ex7MeteorStates[s].Stretched);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EwEx7ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DarkMatter":
                foreach (var p in EwExBaitImportantPlayers(ex7DarkMatterBaits)) yield return p;
                yield break;
            case "ForkedLightningDarkBeckons":
                foreach (var s in ex7ForkedSpreads) yield return (s.Target, true, null);
                foreach (var s in ex7ForkedStacks) yield return (s.Target, false, null);
                yield break;
            case "BondsOfDarkness":
                if (SbExSlot(viewer) is var slot and >= 0 and < 64 && ex7BondPartners[slot] is var pSlot and >= 0)
                    if (Party.FirstOrDefault(m => m.Slot == pSlot) is { } pm && Actors.GetValueOrDefault(pm.EntityId) is { Destroyed: false } partner)
                        yield return (partner, false, null);
                yield break;
            case "DarkDivides":
                foreach (var s in ex7DarkDividesSpreads) yield return (s.Target, true, null);
                yield break;
            case "SparklingBrandingFlare":
                foreach (var s in ex7SparklingSpreads) yield return (s.Target, true, null);
                foreach (var s in ex7SparklingStacks) yield return (s.Target, false, null);
                yield break;
            case "Nox":
                foreach (var c in ex7NoxChasers) yield return (c.Target, false, null);
                yield break;
            case "BigBangSpread":
                foreach (var s in ex7BigBangSpreads) yield return (s.Target, true, null);
                yield break;
            case "BigCrunchSpread":
                foreach (var s in ex7BigCrunchSpreads) yield return (s.Target, true, null);
                yield break;
            case "MeteorImpactCharge":
                foreach (var (s, p) in SbExLivingParty(true))
                    if (Ex7MeteorSourceIfActive(s) != null)
                        yield return (p, false, null);
                yield break;
            case "BlackHole":
                if (ex7BlackHoleBaiter != null)
                    yield return (ex7BlackHoleBaiter, true, null);
                yield break;
            case "FlowOfTheAbyssSpreadStack":
                foreach (var s in ex7FlowSpreads) yield return (s.Target, true, null);
                foreach (var s in ex7FlowStacks) yield return (s.Target, false, null);
                yield break;
        }
    }
}
