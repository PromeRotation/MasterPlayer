using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    // DespairUnforgotten: 0=None, 1=Donut, 2=Spread, 3=Flare, 4=Stack
    private readonly byte[] ex3DespairStates = new byte[64 * 4];
    private readonly int[] ex3DespairDone = new int[64];
    private bool ex3DespairDoneFlag;

    // Elenchos
    private BozjaActor? ex3ElenchosCenter;
    private readonly List<BozjaActor> ex3ElenchosSides = [];

    // Endsong
    private readonly List<BozjaActor> ex3EndsongActive = [];

    // Planets
    private BozjaActor? ex3PlanetsHead;
    private readonly List<Vector3> ex3PlanetsFiery = [];
    private readonly List<Vector3> ex3PlanetsAzure = [];

    // TwinsongAporrhoia: 0=Center, 1=Danger1, 2=Danger2, 3=Safe1, 4=Safe2
    private int ex3TwinsongCastsDone;
    private bool ex3TwinsongRingsAssigned;
    private float ex3TwinsongCenterStartRot;
    private readonly (BozjaActor? Actor, int Rings)[] ex3TwinsongHeads = new (BozjaActor?, int)[5];

    internal int Ex3ElegeiaCasts => EwExCount("Elegeia");
    internal int Ex3TelomaniaCasts => EwExCount("Telomania");
    internal int Ex3UltimateFateCasts => EwExCount("UltimateFate");
    internal int Ex3HubrisCasts => EwExCount("Hubris");
    internal int Ex3EironeiaCasts => EwExCount("Eironeia");
    internal bool Ex3DespairDone => ex3DespairDoneFlag;

    private void ClearEx3()
    {
        Array.Clear(ex3DespairStates);
        Array.Clear(ex3DespairDone);
        ex3DespairDoneFlag = false;
        ex3ElenchosCenter = null;
        ex3ElenchosSides.Clear();
        ex3EndsongActive.Clear();
        ex3PlanetsHead = null;
        ex3PlanetsFiery.Clear();
        ex3PlanetsAzure.Clear();
        ex3TwinsongCastsDone = 0;
        ex3TwinsongRingsAssigned = false;
        ex3TwinsongCenterStartRot = 0f;
        Array.Clear(ex3TwinsongHeads);
    }

    private void ClearEx3Rule(string name)
    {
        switch (name)
        {
            case "DespairUnforgotten":
                Array.Clear(ex3DespairStates);
                Array.Clear(ex3DespairDone);
                ex3DespairDoneFlag = false;
                break;
            case "Elenchos":
                ex3ElenchosCenter = null;
                ex3ElenchosSides.Clear();
                break;
            case "Endsong":
                ex3EndsongActive.Clear();
                break;
            case "Planets":
                ex3PlanetsHead = null;
                ex3PlanetsFiery.Clear();
                ex3PlanetsAzure.Clear();
                break;
            case "TwinsongAporrhoia":
                ex3TwinsongCastsDone = 0;
                ex3TwinsongRingsAssigned = false;
                ex3TwinsongCenterStartRot = 0f;
                Array.Clear(ex3TwinsongHeads);
                break;
        }
    }

    private void UpdateEx3() { }

    private void Ex3Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (EwExHas("DespairUnforgotten") && (onlyRule == null || onlyRule.Component == "DespairUnforgotten"))
        {
            if (gain)
            {
                var slot = SbExSlot(actor);
                if (slot is >= 0 and < 64)
                {
                    switch (status.Id)
                    {
                        case 2397u:
                            var rings = status.Param switch
                            {
                                0x17C => 1,
                                0x17D => 2,
                                0x17E => 3,
                                _ => 0,
                            };
                            if (rings != 0)
                                ex3DespairStates[slot * 4 + 3] = ex3DespairStates[slot * 4 + 3 - rings];
                            break;
                        case 2989u when ex3DespairDone[slot] <= 3:
                            ex3DespairStates[slot * 4 + ex3DespairDone[slot]] = 1;
                            break;
                        case 2990u when ex3DespairDone[slot] <= 3:
                            ex3DespairStates[slot * 4 + ex3DespairDone[slot]] = 2;
                            break;
                        case 2991u when ex3DespairDone[slot] <= 3:
                            ex3DespairStates[slot * 4 + ex3DespairDone[slot]] = 3;
                            break;
                        case 2992u when ex3DespairDone[slot] <= 3:
                            ex3DespairStates[slot * 4 + ex3DespairDone[slot]] = 4;
                            break;
                    }
                }
            }
            else if (status.Id is 2989u or 2990u or 2991u or 2992u)
            {
                var slot = SbExSlot(actor);
                if (slot is >= 0 and < 64)
                    ex3DespairDoneFlag |= ++ex3DespairDone[slot] > 3;
            }
        }

        if (gain && status.Id == 2056u && EwExHas("TwinsongAporrhoia")
            && (onlyRule == null || onlyRule.Component == "TwinsongAporrhoia"))
        {
            var rings = status.Param switch
            {
                0x178 => 1,
                0x179 => 2,
                0x17A => 3,
                _ => 0,
            };
            if (rings != 0)
            {
                for (var i = 0; i < ex3TwinsongHeads.Length; ++i)
                {
                    if (ReferenceEquals(ex3TwinsongHeads[i].Actor, actor))
                    {
                        ex3TwinsongHeads[i].Rings = rings;
                        ex3TwinsongRingsAssigned = true;
                        break;
                    }
                }
            }
        }
    }

    private void Ex3Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule)
    {
        if (!EwExHas("Endsong") || (onlyRule != null && onlyRule.Component != "Endsong"))
            return;
        if (!lost && tether.Id is 189u or 181u)
        {
            if (!ex3EndsongActive.Contains(source))
                ex3EndsongActive.Add(source);
        }
        else if (lost)
        {
            ex3EndsongActive.Remove(source);
        }
    }

    private bool StartEx3Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return false;
        switch (rule.Component)
        {
            case "Elenchos":
                if (actor.Cast.ActionId == 28706u)
                    ex3ElenchosCenter = actor;
                else if (actor.Cast.ActionId == 28705u && !ex3ElenchosSides.Contains(actor))
                    ex3ElenchosSides.Add(actor);
                return true;
            case "Planets":
                if (actor.Cast.ActionId == 28668u)
                    ex3PlanetsHead = actor;
                return true;
            case "TwinsongAporrhoia":
                switch (actor.Cast.ActionId)
                {
                    case 28678u:
                        if (ex3TwinsongHeads[0].Actor == null)
                        {
                            ex3TwinsongHeads[0] = (actor, 0);
                            ex3TwinsongCenterStartRot = actor.Actor.Rotation;
                        }
                        break;
                    case 28681u:
                        if (ex3TwinsongHeads[1].Actor == null) ex3TwinsongHeads[1] = (actor, 0);
                        else if (ex3TwinsongHeads[2].Actor == null) ex3TwinsongHeads[2] = (actor, 0);
                        break;
                    case 28682u:
                        if (ex3TwinsongHeads[3].Actor == null) ex3TwinsongHeads[3] = (actor, 0);
                        else if (ex3TwinsongHeads[4].Actor == null) ex3TwinsongHeads[4] = (actor, 0);
                        break;
                }
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private bool FinishEx3Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Elenchos":
                if (spell.ActionId == 28706u) ex3ElenchosCenter = null;
                else if (spell.ActionId == 28705u) ex3ElenchosSides.Remove(actor);
                return true;
            case "Planets":
                if (ReferenceEquals(ex3PlanetsHead, actor))
                    ex3PlanetsHead = null;
                return true;
            case "TwinsongAporrhoia":
                if (spell.ActionId == 28680u) ++ex3TwinsongCastsDone;
                else if (spell.ActionId == 28689u) ex3TwinsongRingsAssigned = false;
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private void Ex3Effect(BozjaActor caster, uint action)
    {
        switch (action)
        {
            case 28663u when EwExHas("Elegeia"): IncEwExCount("Elegeia"); break;
            case 29381u when EwExHas("Telomania"): IncEwExCount("Telomania"); break;
            case 28722u when EwExHas("UltimateFate"): IncEwExCount("UltimateFate"); break;
            case 28717u when EwExHas("Hubris"): IncEwExCount("Hubris"); break;
            case 28720u when EwExHas("Eironeia"): IncEwExCount("Eironeia"); break;
            case 28670u when EwExHas("Planets"): Ex3AddPlanet(caster, false, true); break;
            case 28671u or 28664u when EwExHas("Planets"): Ex3AddPlanet(caster, false, false); break;
            case 28672u when EwExHas("Planets"): Ex3AddPlanet(caster, true, true); break;
            case 28673u or 28665u when EwExHas("Planets"): Ex3AddPlanet(caster, true, false); break;
            case 28666u or 28675u when EwExHas("Planets"):
                if (ex3PlanetsFiery.Count > 0) ex3PlanetsFiery.RemoveAt(0);
                break;
            case 28667u or 28677u when EwExHas("Planets"):
                if (ex3PlanetsAzure.Count > 0) ex3PlanetsAzure.RemoveAt(0);
                break;
        }
    }

    private void Ex3AddPlanet(BozjaActor caster, bool azure, bool firstOfPair)
    {
        var (sin, cos) = ((float, float))Math.SinCos(caster.Actor.Rotation);
        var origin = Center + 19.8f * new Vector3(sin, 0f, cos);
        var list = azure ? ex3PlanetsAzure : ex3PlanetsFiery;
        list.Insert(firstOfPair ? 0 : list.Count, origin);
    }

    private static Vector3 Ex3AwayFromSource(Vector3 pos, Vector3 origin, float distance)
    {
        var dx = pos.X - origin.X;
        var dz = pos.Z - origin.Z;
        if (dx == 0f && dz == 0f)
            return pos;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        return new(pos.X + distance * (dx / len), pos.Y, pos.Z + distance * (dz / len));
    }

    private IEnumerable<BozjaAoe> Ex3Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Elenchos":
                if (ex3ElenchosCenter != null)
                    yield return new(EwExMakeCast(rule, ex3ElenchosCenter, RayRectangleTemplate.Symmetric(14f, 40f),
                        ex3ElenchosCenter.Actor.Position, ex3ElenchosCenter.Cast?.Rotation ?? ex3ElenchosCenter.Actor.Rotation,
                        ex3ElenchosCenter.Cast != null ? AllianceRaidwideActivation(ex3ElenchosCenter) : Now), false);
                foreach (var s in ex3ElenchosSides)
                    yield return new(EwExMakeCast(rule, s, new RectangleTemplate(13f, 80f),
                        s.Actor.Position, s.Cast?.Rotation ?? s.Actor.Rotation,
                        s.Cast != null ? AllianceRaidwideActivation(s) : Now), false);
                break;
            case "Endsong":
                foreach (var a in ex3EndsongActive)
                    yield return new(EwExMakeCast(rule, a, new CircleTemplate(15f), a.Actor.Position, 0f, Now), false);
                break;
            case "Planets" when Primary != null:
                if (ex3PlanetsHead != null)
                    yield return new(EwExMakeCast(rule, ex3PlanetsHead, new FanTemplate(20f, 180f * MathConstants.DegToRad),
                        ex3PlanetsHead.Actor.Position, ex3PlanetsHead.Cast?.Rotation ?? ex3PlanetsHead.Actor.Rotation,
                        ex3PlanetsHead.Cast != null ? AllianceRaidwideActivation(ex3PlanetsHead) : Now), false);
                if (ex3PlanetsFiery.Count > 0)
                    yield return new(EwExMakeCast(rule, Primary, new CircleTemplate(30f), ex3PlanetsFiery[0], 0f, Now), false);
                break;
            case "TwinsongAporrhoia":
                if (ex3TwinsongCastsDone >= 3 && !ex3TwinsongRingsAssigned)
                    yield break;
                var center = ex3TwinsongHeads[0];
                if (center.Actor != null)
                {
                    var rot = ex3TwinsongCenterStartRot - (ex3TwinsongCastsDone - center.Rings) * (90f * MathConstants.DegToRad);
                    yield return new(EwExMakeCast(rule, center.Actor, new FanTemplate(20f, 180f * MathConstants.DegToRad),
                        center.Actor.Actor.Position, rot, Now), false);
                }
                for (var i = 1; i < ex3TwinsongHeads.Length; ++i)
                {
                    var head = ex3TwinsongHeads[i];
                    if (head.Actor == null)
                        continue;
                    var safeCounter = (i >= 3 ? 1 : 0) + ex3TwinsongCastsDone - head.Rings;
                    GeometryTemplate shape = (safeCounter & 1) != 0 ? new DonutTemplate(5f, 15f) : new CircleTemplate(15f);
                    yield return new(EwExMakeCast(rule, head.Actor, shape, head.Actor.Actor.Position, 0f, Now), false);
                }
                break;
        }
    }

    private IEnumerable<BozjaHint> Ex3Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DespairUnforgotten":
                var slot = SbExSlot(viewer);
                if (slot is >= 0 and < 64 && ex3DespairDone[slot] <= 3)
                {
                    switch (ex3DespairStates[slot * 4 + ex3DespairDone[slot]])
                    {
                        case 1:
                        case 4:
                            yield return new("Stay in center", false);
                            break;
                        case 2:
                        case 3:
                            yield return new("Go to edge", false);
                            break;
                    }
                }
                break;
            case "Planets":
                if (ex3PlanetsHead != null && SbExConeCheck(viewer.Actor.Position, ex3PlanetsHead.Actor.Position, 20f,
                    ex3PlanetsHead.Cast?.Rotation ?? ex3PlanetsHead.Actor.Rotation, 90f * MathConstants.DegToRad))
                    yield return new("GTFO from head aoe!");
                if (ex3PlanetsFiery.Count > 0 && SbExInCircle(viewer.Actor.Position, ex3PlanetsFiery[0], 30f))
                    yield return new("GTFO from planet aoe!");
                if (ex3PlanetsAzure.Count > 0 && !Arena.Contains(Ex3AwayFromSource(viewer.Actor.Position, ex3PlanetsAzure[0], 25f), 0f))
                    yield return new("About to be knocked into wall!");
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> Ex3Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "Planets" && ex3PlanetsAzure.Count > 0)
            yield return (viewer.Actor.Position, Ex3AwayFromSource(viewer.Actor.Position, ex3PlanetsAzure[0], 25f));
    }
}
