using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P10SCircle2 = new CircleTemplate(2f);
    private static readonly GeometryTemplate P10SCircle4 = new CircleTemplate(4f);
    private static readonly GeometryTemplate P10SCircle5 = new CircleTemplate(5f);
    private static readonly GeometryTemplate P10SCircle8 = new CircleTemplate(8f);
    private static readonly GeometryTemplate P10SRect80x2 = new RectangleTemplate(2f, 80f);
    private static readonly GeometryTemplate P10STurretRect = RayRectangleTemplate.Symmetric(5f, 50f);
    private static readonly GeometryTemplate P10SMeltdownStackRect = RayRectangleTemplate.Symmetric(6f, 50f);
    private static readonly GeometryTemplate P10SMeltdownSpreadRect = RayRectangleTemplate.Symmetric(4f, 50f);
    private static readonly GeometryTemplate P10SDividingCone = new FanTemplate(60f, 120f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P10SPlumesCone = new FanTemplate(50f, 20f * MathConstants.DegToRad);

    // Border
    private bool p10sBridgeL;
    private bool p10sBridgeR;
    private ClipperPolygon p10sArenaPoly = EndwalkerSavageCatalog.P10SDefaultArenaData.Poly;
    private Vector3 p10sArenaPolyCenter = EndwalkerSavageCatalog.P10SDefaultArenaData.Center;

    // SoulGrasp
    private readonly DtSavSharedTbState p10sSoulGrasp = new();

    // DividingWings
    private int p10sDividingNumCasts;
    private DateTime p10sDividingActivation;
    private readonly List<(BozjaActor Source, BozjaActor Target)> p10sDividingTargets = [];

    // SteelWebStack / SteelWebTethers
    private ulong p10sSteelForbidden;
    private readonly List<EwExStackEntry> p10sSteelStacks = [];
    internal bool p10sSteelWebActive => p10sSteelStacks.Count > 0;
    private readonly List<(BozjaActor From, BozjaActor To, bool DangerColor)> p10sSteelWebs = [];

    // EntanglingWebHints & simple AOE timeline counters
    internal int p10sEntanglingWebCasters => Casts.Count(c => c.Rule.Component == "EntanglingWebAOE");
    private readonly List<BozjaActor> p10sEntanglingTargets = [];
    private int p10sEntanglingWebNumCasts;
    private int p10sImprisonmentNumCasts;
    private int p10sRayNumCasts;
    private int p10sTouchdownNumCasts;

    // Silkspit
    private readonly List<EwExSpreadEntry> p10sSilkspitSpreads = [];
    internal bool p10sSilkspitActive => p10sSilkspitSpreads.Count > 0;

    // DaemoniacBonds
    internal int p10sDaemoniacNumMechanics;
    private int p10sDaemoniacMinStack = 2;
    private readonly List<BozjaActor> p10sDaemoniacSpreadTargets = [];
    private readonly List<BozjaActor> p10sDaemoniacStackTargets = [];
    private DateTime p10sDaemoniacSpreadResolve;
    private DateTime p10sDaemoniacStackResolve;
    private readonly List<EwExStackEntry> p10sDaemoniacStacks = [];
    private readonly List<EwExSpreadEntry> p10sDaemoniacSpreads = [];

    // PandaemoniacPillars
    private readonly List<BozjaCast> p10sPillarsTowers = [];
    private int p10sPillarsNumCasts;

    // WickedStep
    private readonly BozjaActor?[] p10sWickedTowers = [null, null];
    private int p10sWickedNumCasts;

    // JadePassage
    private DateTime p10sJadeActivation;
    private int p10sJadeNumCasts;

    // Turrets
    private readonly BozjaActor?[] p10sTurrets = new BozjaActor?[8];
    private DateTime p10sTurretsActivation;
    private ulong p10sTurretsForbidden;
    private int p10sTurretsNumCasts;

    // PandaemoniacMeltdown
    private int p10sMeltdownNumCasts;
    private BozjaActor? p10sMeltdownStackTarget;
    private readonly List<BozjaActor> p10sMeltdownSpreadTargets = [];

    // HarrowingHell
    private int p10sHarrowingNumCasts;
    private ulong p10sHarrowingClosest;

    // PartedPlumes
    private readonly List<(BozjaActor Caster, Vector3 Origin, float Rotation, DateTime Activation)> p10sPlumesCasters = [];
    internal int p10sPartedPlumesCasters => p10sPlumesCasters.Count;
    private int p10sPlumesNumCasts;

    private void ClearP10S()
    {
        ClearP10SRule("Border");
        ClearP10SRule("SoulGrasp");
        ClearP10SRule("DividingWings");
        ClearP10SRule("SteelWebStack");
        ClearP10SRule("SteelWebTethers");
        ClearP10SRule("EntanglingWebHints");
        ClearP10SRule("EntanglingWebAOE");
        ClearP10SRule("Imprisonment");
        ClearP10SRule("PandaemoniacRay");
        ClearP10SRule("Touchdown");
        ClearP10SRule("Silkspit");
        ClearP10SRule("DaemoniacBonds");
        ClearP10SRule("PandaemoniacPillars");
        ClearP10SRule("WickedStep");
        ClearP10SRule("JadePassage");
        ClearP10SRule("Turrets");
        ClearP10SRule("PandaemoniacMeltdown");
        ClearP10SRule("HarrowingHell");
        ClearP10SRule("PartedPlumes");
    }

    private void ClearP10SRule(string name)
    {
        switch (name)
        {
            case "Border":
                p10sBridgeL = false;
                p10sBridgeR = false;
                p10sArenaPoly = EndwalkerSavageCatalog.P10SDefaultArenaData.Poly;
                p10sArenaPolyCenter = EndwalkerSavageCatalog.P10SDefaultArenaData.Center;
                if (IsP10SPandaemonium)
                {
                    Arena = EndwalkerSavageCatalog.P10SDefaultArenaData.Arena;
                    Center = EndwalkerSavageCatalog.P10SCenter;
                    ewSavSampleRadius = EndwalkerSavageCatalog.P10SDefaultArenaData.Radius;
                }
                break;
            case "SoulGrasp":
                p10sSoulGrasp.Clear();
                break;
            case "DividingWings":
                p10sDividingNumCasts = 0;
                p10sDividingActivation = default;
                p10sDividingTargets.Clear();
                break;
            case "SteelWebStack":
                p10sSteelForbidden = 0ul;
                p10sSteelStacks.Clear();
                break;
            case "SteelWebTethers":
                p10sSteelWebs.Clear();
                break;
            case "EntanglingWebHints":
                p10sEntanglingTargets.Clear();
                break;
            case "EntanglingWebAOE":
                p10sEntanglingWebNumCasts = 0;
                break;
            case "Imprisonment":
                p10sImprisonmentNumCasts = 0;
                break;
            case "PandaemoniacRay":
                p10sRayNumCasts = 0;
                break;
            case "Touchdown":
                p10sTouchdownNumCasts = 0;
                break;
            case "Silkspit":
                p10sSilkspitSpreads.Clear();
                break;
            case "DaemoniacBonds":
                p10sDaemoniacNumMechanics = 0;
                p10sDaemoniacMinStack = 2;
                p10sDaemoniacSpreadTargets.Clear();
                p10sDaemoniacStackTargets.Clear();
                p10sDaemoniacSpreadResolve = default;
                p10sDaemoniacStackResolve = default;
                p10sDaemoniacStacks.Clear();
                p10sDaemoniacSpreads.Clear();
                break;
            case "PandaemoniacPillars":
                p10sPillarsTowers.Clear();
                p10sPillarsNumCasts = 0;
                break;
            case "WickedStep":
                Array.Clear(p10sWickedTowers);
                p10sWickedNumCasts = 0;
                break;
            case "JadePassage":
                p10sJadeActivation = default;
                p10sJadeNumCasts = 0;
                break;
            case "Turrets":
                Array.Clear(p10sTurrets);
                p10sTurretsActivation = default;
                p10sTurretsForbidden = 0ul;
                p10sTurretsNumCasts = 0;
                break;
            case "PandaemoniacMeltdown":
                p10sMeltdownNumCasts = 0;
                p10sMeltdownStackTarget = null;
                p10sMeltdownSpreadTargets.Clear();
                break;
            case "HarrowingHell":
                p10sHarrowingNumCasts = 0;
                p10sHarrowingClosest = 0ul;
                break;
            case "PartedPlumes":
                p10sPlumesCasters.Clear();
                p10sPlumesNumCasts = 0;
                break;
        }
    }

    private void P10SOnRuleAdded(BozjaRule rule)
    {
        if (rule.Component == "JadePassage")
            p10sJadeActivation = Now.AddSeconds(3.6d);
        else if (rule.Component == "HarrowingHell")
            UpdateP10SHarrowingHell();
    }

    private void ReplayP10SRule(BozjaRule rule) { }

    private void UpdateP10S()
    {
        if (EwSavHas("HarrowingHell")) UpdateP10SHarrowingHell();
    }

    private void UpdateP10SHarrowingHell()
    {
        p10sHarrowingClosest = 0ul;
        foreach (var (slot, _) in SbExLivingParty()
            .Where(x => !x.Actor.Actor.Dead)
            .OrderBy(x => x.Actor.Actor.Position.Z)
            .Take(2))
        {
            if (slot is >= 0 and < 64) p10sHarrowingClosest |= 1UL << slot;
        }
    }

    internal void P10SShowDaemoniacBonds()
    {
        if (!EwSavHas("DaemoniacBonds")) return;
        p10sDaemoniacStacks.Clear();
        p10sDaemoniacSpreads.Clear();
        if (p10sDaemoniacSpreadResolve < p10sDaemoniacStackResolve)
        {
            foreach (var t in p10sDaemoniacSpreadTargets)
                p10sDaemoniacSpreads.Add(new(t, 6f, p10sDaemoniacSpreadResolve));
        }
        else
        {
            foreach (var t in p10sDaemoniacStackTargets)
                p10sDaemoniacStacks.Add(new(t, 4f, p10sDaemoniacStackResolve, p10sDaemoniacMinStack, p10sDaemoniacMinStack, 0ul));
        }
    }

    private IEnumerable<BozjaActor> P10SPillarAdds()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3F21u).OrderBy(a => a.BirthOrder);

    private IEnumerable<BozjaActor> P10SLiveSpheres()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x3F22u && !a.Actor.Dead).OrderBy(a => a.BirthOrder);

    private List<(BozjaActor? Source, BozjaActor? Target)> P10SImminentTurrets()
    {
        List<(BozjaActor?, BozjaActor?)> list = [];
        var count = 0;
        for (var i = p10sTurretsNumCasts; i < p10sTurrets.Length && count < 2; ++i)
        {
            var t = p10sTurrets[i];
            var target = t != null && t.Actor.TargetId != 0ul ? Actors.GetValueOrDefault(t.Actor.TargetId) : null;
            list.Add((t, target));
            ++count;
        }
        return list;
    }

    private List<BozjaActor?> P10SFutureTurrets()
    {
        List<BozjaActor?> list = [];
        var count = 0;
        for (var i = p10sTurretsNumCasts + 2; i < p10sTurrets.Length && count < 2; ++i)
        {
            list.Add(p10sTurrets[i]);
            ++count;
        }
        return list;
    }

    private void P10SMapEffect(byte index, uint state)
    {
        if (!EwSavHas("Border") || index is not (2 or 3) || state is not (0x00020001u or 0x00080004u))
            return;
        var active = state == 0x00020001u;
        if (index == 2) p10sBridgeR = active;
        else p10sBridgeL = active;
        var data = (p10sBridgeL, p10sBridgeR) switch
        {
            (false, false) => EndwalkerSavageCatalog.P10SDefaultArenaData,
            (true, false) => EndwalkerSavageCatalog.P10SArenaLData,
            (false, true) => EndwalkerSavageCatalog.P10SArenaRData,
            (true, true) => EndwalkerSavageCatalog.P10SArenaLRData,
        };
        p10sArenaPoly = data.Poly;
        p10sArenaPolyCenter = data.Center;
        Arena = data.Arena;
        ewSavSampleRadius = data.Radius;
    }

    private void P10SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (!gain) return;
        if ((onlyRule == null || onlyRule.Component == "DaemoniacBonds") && EwSavHas("DaemoniacBonds"))
        {
            switch (status.Id)
            {
                case 3550u:
                    p10sDaemoniacSpreadTargets.Add(actor);
                    p10sDaemoniacSpreadResolve = status.ExpiresAt;
                    break;
                case 3551u:
                case 3696u:
                    p10sDaemoniacMinStack = status.Id == 3696u ? 4 : 2;
                    p10sDaemoniacStackTargets.Add(actor);
                    p10sDaemoniacStackResolve = status.ExpiresAt;
                    break;
            }
        }
        if ((onlyRule == null || onlyRule.Component == "Turrets") && EwSavHas("Turrets") && status.Id == 3323u)
        {
            var slot = PartySlot(actor.Actor.Id);
            if (slot is >= 0 and < 64) p10sTurretsForbidden |= 1UL << slot;
        }
    }

    private void P10SIcon(BozjaActor actor, uint icon)
    {
        if (EwSavHas("SoulGrasp") && icon == 467u)
        {
            p10sSoulGrasp.Source = Primary;
            p10sSoulGrasp.Target = actor;
            p10sSoulGrasp.Activation = Now.AddSeconds(5.8d);
        }

        if (EwSavHas("SteelWebStack"))
        {
            if (icon == 428u)
                p10sSteelStacks.Add(new(actor, 6f, Now.AddSeconds(6.1d), 3, int.MaxValue, p10sSteelForbidden));
            else if (icon == 430u)
            {
                var s = PartySlot(actor.Actor.Id);
                if (s is >= 0 and < 64) p10sSteelForbidden |= 1UL << s;
            }
        }

        if (EwSavHas("EntanglingWebHints") && icon == 430u)
            p10sEntanglingTargets.Add(actor);

        if (EwSavHas("Silkspit") && icon == 427u)
            p10sSilkspitSpreads.Add(new(actor, 7f, Now.AddSeconds(8)));

        if (EwSavHas("PandaemoniacMeltdown") && icon == 23u)
            p10sMeltdownSpreadTargets.Add(actor);

        if (EwSavHas("Turrets"))
        {
            var order = icon switch { 336u => 0, 337u => 1, 338u => 2, 339u => 3, _ => -1 };
            if (order >= 0)
            {
                p10sTurretsActivation = Now.AddSeconds(8.1d);
                if (p10sTurrets[order * 2] == null) p10sTurrets[order * 2] = actor;
                else if (p10sTurrets[order * 2 + 1] == null) p10sTurrets[order * 2 + 1] = actor;
            }
        }
    }

    private void P10STether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        if ((onlyRule == null || onlyRule.Component == "DividingWings") && EwSavHas("DividingWings") && tether.Id == 242u)
        {
            if (!cancel && Actors.TryGetValue(tether.Target, out var dt))
            {
                if (p10sDividingActivation == default) p10sDividingActivation = Now;
                p10sDividingTargets.Add((source, dt));
            }
            else if (cancel)
            {
                p10sDividingTargets.RemoveAll(t => ReferenceEquals(t.Source, source) && t.Target.Actor.Id == tether.Target);
            }
        }
        if (!cancel && (onlyRule == null || onlyRule.Component == "SteelWebStack") && EwSavHas("SteelWebStack") && tether.Id == 242u)
        {
            var s = PartySlot(tether.Target);
            if (s is >= 0 and < 64) p10sSteelForbidden |= 1UL << s;
        }
        if ((onlyRule == null || onlyRule.Component == "SteelWebTethers") && EwSavHas("SteelWebTethers") && tether.Id is 226u or 227u)
        {
            if (!cancel)
            {
                if (Actors.TryGetValue(tether.Target, out var target))
                    p10sSteelWebs.Add((source, target, tether.Id == 226u));
            }
            else
            {
                p10sSteelWebs.RemoveAll(w => ReferenceEquals(w.From, source));
            }
        }
    }

    private bool StartP10S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "EntanglingWebHints":
                if (spell.ActionId == 33406u && p10sEntanglingTargets.Count > 0)
                    p10sEntanglingTargets.RemoveAt(0);
                return true;
            case "PandaemoniacPillars":
                if (spell.ActionId == 33410u)
                    p10sPillarsTowers.Add(SbExMakeCast(rule, actor, P10SCircle2, spell.Location, 0f, Activation(actor)));
                return true;
            case "WickedStep":
                if (spell.ActionId == 33434u) p10sWickedTowers[0] = actor;
                else if (spell.ActionId == 33435u) p10sWickedTowers[1] = actor;
                return true;
            case "PartedPlumes":
                if (spell.ActionId == 33429u)
                {
                    p10sPlumesCasters.Add((actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                    p10sPlumesCasters.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                }
                return true;
            default:
                return true;
        }
    }

    private bool FinishP10S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "PandaemoniacPillars":
                if (spell.ActionId == 33410u)
                    p10sPillarsTowers.RemoveAll(t => ReferenceEquals(t.Source, actor));
                return true;
            case "WickedStep":
                if (spell.ActionId == 33434u) { p10sWickedTowers[0] = null; ++p10sWickedNumCasts; }
                else if (spell.ActionId == 33435u) { p10sWickedTowers[1] = null; ++p10sWickedNumCasts; }
                return true;
            case "PartedPlumes":
                if (spell.ActionId == 33429u)
                {
                    p10sPlumesCasters.RemoveAll(c => ReferenceEquals(c.Caster, actor));
                    ++p10sPlumesNumCasts;
                }
                return true;
            default:
                return true;
        }
    }

    private void P10SEffect(uint action, ulong target)
    {
        if (EwSavHas("EntanglingWebAOE") && action == 33406u) ++p10sEntanglingWebNumCasts;
        if (EwSavHas("PandaemoniacPillars") && action == 33410u) ++p10sPillarsNumCasts;
        if (EwSavHas("Imprisonment") && action == 33413u) ++p10sImprisonmentNumCasts;
        if (EwSavHas("PandaemoniacRay") && action == 33418u) ++p10sRayNumCasts;
        if (EwSavHas("Touchdown") && action == 33422u) ++p10sTouchdownNumCasts;
        if (EwSavHas("SoulGrasp") && action == 33440u) ++p10sSoulGrasp.NumCasts;
        if (EwSavHas("DividingWings") && action == 33432u)
        {
            ++p10sDividingNumCasts;
            if (p10sDividingTargets.Count == 0) p10sDividingActivation = default;
        }
        if (EwSavHas("SteelWebStack") && action == 33407u)
            p10sSteelStacks.RemoveAll(s => s.Target.Actor.Id == target);
        if (EwSavHas("Silkspit") && action == 33405u)
            p10sSilkspitSpreads.Clear();
        if (EwSavHas("DaemoniacBonds"))
        {
            if (action == 33442u)
            {
                p10sDaemoniacSpreads.Clear();
                p10sDaemoniacNumMechanics = p10sDaemoniacSpreadResolve < p10sDaemoniacStackResolve ? 1 : 2;
                if (p10sDaemoniacNumMechanics == 1 && p10sDaemoniacStacks.Count == 0)
                    foreach (var t in p10sDaemoniacStackTargets)
                        p10sDaemoniacStacks.Add(new(t, 4f, p10sDaemoniacStackResolve, p10sDaemoniacMinStack, p10sDaemoniacMinStack, 0ul));
            }
            else if (action is 33443u or 34734u)
            {
                p10sDaemoniacStacks.Clear();
                p10sDaemoniacNumMechanics = p10sDaemoniacStackResolve < p10sDaemoniacSpreadResolve ? 1 : 2;
                if (p10sDaemoniacNumMechanics == 1 && p10sDaemoniacSpreads.Count == 0)
                    foreach (var t in p10sDaemoniacSpreadTargets)
                        p10sDaemoniacSpreads.Add(new(t, 6f, p10sDaemoniacSpreadResolve));
            }
        }
        if (EwSavHas("JadePassage") && action == 33420u) ++p10sJadeNumCasts;
        if (EwSavHas("Turrets") && action == 33416u) ++p10sTurretsNumCasts;
        if (EwSavHas("PandaemoniacMeltdown"))
        {
            if (action == 33438u) ++p10sMeltdownNumCasts;
            else if (action == 26708u && target != 0ul && Actors.TryGetValue(target, out var st))
                p10sMeltdownStackTarget = st;
        }
        if (EwSavHas("HarrowingHell") && action is 33424u or 33425u or 33426u or 33427u or 34489u or 34490u or 34491u or 34492u or 33428u)
            ++p10sHarrowingNumCasts;
    }

    private IEnumerable<BozjaAoe> P10SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DividingWings":
                foreach (var (src, t) in p10sDividingTargets)
                    if (!ReferenceEquals(t, viewer))
                        yield return new(SbExMakeCast(rule, t, P10SDividingCone, src.Actor.Position, EwSavAngle(src.Actor.Position, t.Actor.Position), p10sDividingActivation), false, true);
                yield break;
            case "JadePassage":
                foreach (var s in P10SLiveSpheres())
                {
                    var act = s.Cast != null ? Activation(s) : p10sJadeActivation;
                    yield return new(SbExMakeCast(rule, s, P10SRect80x2, s.Actor.Position, s.Actor.Rotation, act), false, true);
                }
                yield break;
            case "PandaemoniacMeltdown":
            {
                var isSpread = p10sMeltdownSpreadTargets.Contains(viewer);
                if (p10sMeltdownStackTarget != null && !ReferenceEquals(p10sMeltdownStackTarget, viewer) && Primary != null)
                    yield return new(SbExMakeCast(rule, p10sMeltdownStackTarget, P10SMeltdownStackRect, Primary.Actor.Position,
                        EwSavAngle(Primary.Actor.Position, p10sMeltdownStackTarget.Actor.Position), default), false, true, SafeColor: !isSpread);
                if (Primary != null)
                    foreach (var t in p10sMeltdownSpreadTargets)
                        if (!ReferenceEquals(t, viewer))
                            yield return new(SbExMakeCast(rule, t, P10SMeltdownStackRect, Primary.Actor.Position,
                                EwSavAngle(Primary.Actor.Position, t.Actor.Position), default), false, true);
                yield break;
            }
            case "PartedPlumes":
            {
                var count = Math.Min(p10sPlumesCasters.Count, 16);
                var hasDanger = count > 2;
                for (var i = 0; i < count; ++i)
                {
                    var c = p10sPlumesCasters[i];
                    yield return new(SbExMakeCast(rule, c.Caster, P10SPlumesCone, c.Origin, c.Rotation, c.Activation), hasDanger && i < 2, true);
                }
                yield break;
            }
            case "PartedPlumesVoidzone":
                yield return new(SbExMakeCast(rule, Primary ?? viewer, P10SCircle8, EndwalkerSavageCatalog.Center, 0f, default), false, true);
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P10SHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "SoulGrasp":
                foreach (var h in DtSavSharedTbHints(viewer, p10sSoulGrasp, 4f)) yield return h;
                yield break;
            case "DividingWings":
                if (p10sDividingTargets.Count != 0)
                {
                    if (p10sDividingTargets.Any(b => ReferenceEquals(b.Target, viewer)
                        && SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer)
                            && P10SDividingCone.Resolve(b.Source.Actor.Position, EwSavAngle(b.Source.Actor.Position, viewer.Actor.Position), null).Contains(x.Actor.Actor.Position))))
                        yield return new("Bait away from raid!");
                    if (p10sDividingTargets.Any(b => !ReferenceEquals(b.Target, viewer)
                        && P10SDividingCone.Resolve(b.Source.Actor.Position, EwSavAngle(b.Source.Actor.Position, b.Target.Actor.Position), null).Contains(viewer.Actor.Position)))
                        yield return new("GTFO from baited aoe!");
                }
                yield break;
            case "SteelWebStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p10sSteelStacks, [])) yield return h;
                yield break;
            case "EntanglingWebHints":
                if (p10sEntanglingTargets.Contains(viewer))
                {
                    var overlapCount = p10sEntanglingTargets.Count(t => !ReferenceEquals(t, viewer)
                        && DistanceSquared(t.Actor.Position, viewer.Actor.Position) <= 100f);
                    if (overlapCount < 2 && !P10SPillarAdds().Any(p => DistanceSquared(p.Actor.Position, viewer.Actor.Position) <= 25f))
                        yield return new("Stand near pillar!");
                    if (overlapCount == 0)
                        yield return new("Overlap with other web!");
                }
                else if (p10sEntanglingTargets.Any(t => DistanceSquared(t.Actor.Position, viewer.Actor.Position) <= 25f))
                {
                    yield return new("GTFO from webs!");
                }
                yield break;
            case "Silkspit":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p10sSilkspitSpreads)) yield return h;
                if (p10sSilkspitSpreads.Any(s => ReferenceEquals(s.Target, viewer))
                    && P10SPillarAdds().Any(p => DistanceSquared(p.Actor.Position, viewer.Actor.Position) <= 49f))
                    yield return new("GTFO from pillars!");
                yield break;
            case "DaemoniacBonds":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p10sDaemoniacStacks, p10sDaemoniacSpreads)) yield return h;
                yield break;
            case "PandaemoniacPillars":
                if (p10sPillarsTowers.Count != 0)
                {
                    var soaked = p10sPillarsTowers.FirstOrDefault(t => t.Contains(viewer.Actor.Position));
                    if (soaked != null)
                    {
                        var num = SbExLivingParty().Count(x => soaked.Contains(x.Actor.Actor.Position));
                        if (num < 1) yield return new("Too few soakers in the tower!");
                        else if (num > 1) yield return new("Too many soakers in the tower!");
                    }
                    else if (p10sPillarsTowers.Any(t => SbExLivingParty().Count(x => t.Contains(x.Actor.Actor.Position)) < 1))
                        yield return new("Soak the tower!");
                }
                yield break;
            case "WickedStep":
                if (P10SMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                {
                    var soaking = p10sWickedTowers.Any(t => t != null && DistanceSquared(t.Actor.Position, viewer.Actor.Position) <= 16f);
                    var shouldSoak = EwSavRole(viewer) == 1;
                    if (soaking != shouldSoak)
                        yield return new(shouldSoak ? "Soak the tower!" : "GTFO from tower!");
                }
                yield break;
            case "Turrets":
            {
                var turrets = P10SImminentTurrets();
                if (turrets.Count == 0) yield break;
                if (P10SMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                var inCount = 0;
                foreach (var (source, target) in turrets)
                {
                    if (source == null || target == null) continue;
                    var shape = P10STurretRect.Resolve(source.Actor.Position, EwSavAngle(source.Actor.Position, target.Actor.Position), null);
                    if (shape.Contains(viewer.Actor.Position)) ++inCount;
                }
                if (inCount > 1)
                    yield return new("GTFO from one of the knockbacks!");
                else if (inCount > 0 && slot is >= 0 and < 64 && (p10sTurretsForbidden & (1UL << slot)) != 0ul)
                    yield return new("GTFO from knockback!");
                yield break;
            }
            case "PandaemoniacMeltdown":
                if (Primary != null)
                {
                    var isSpread = p10sMeltdownSpreadTargets.Contains(viewer);
                    if (p10sMeltdownSpreadTargets.Any(t => !ReferenceEquals(t, viewer)
                        && P10SMeltdownSpreadRect.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, t.Actor.Position), null).Contains(viewer.Actor.Position)))
                        yield return new("GTFO from other spreads!");
                    if (isSpread)
                    {
                        var own = P10SMeltdownSpreadRect.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), null);
                        if (SbExLivingParty().Any(x => !x.Actor.Actor.Dead && !ReferenceEquals(x.Actor, viewer) && own.Contains(x.Actor.Actor.Position)))
                            yield return new("Aim spread away from raid!");
                    }
                    if (ReferenceEquals(p10sMeltdownStackTarget, viewer))
                    {
                        var stackShape = P10SMeltdownStackRect.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), null);
                        if (p10sMeltdownSpreadTargets.Any(t => stackShape.Contains(t.Actor.Position)))
                            yield return new("Aim stack away from spreads!");
                    }
                    else if (p10sMeltdownStackTarget != null)
                    {
                        var inStack = P10SMeltdownStackRect.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, p10sMeltdownStackTarget.Actor.Position), null)
                            .Contains(viewer.Actor.Position);
                        if (isSpread == inStack)
                            yield return new(isSpread ? "GTFO from stack!" : "Stack in line!");
                    }
                }
                yield break;
            case "HarrowingHell":
                if (slot is >= 0 and < 64)
                {
                    var soaking = (p10sHarrowingClosest & (1UL << slot)) != 0ul;
                    var shouldSoak = EwSavRole(viewer) == 1;
                    if (soaking != shouldSoak)
                        yield return new(shouldSoak ? "Stay in front of the raid!" : "Go behind tanks!");
                }
                yield break;
        }
    }

    private IEnumerable<string> P10SGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "DaemoniacBonds" && p10sDaemoniacSpreadResolve != default && p10sDaemoniacStackResolve != default)
        {
            var stackHint = p10sDaemoniacMinStack == 2 ? "Pairs" : "Groups";
            yield return p10sDaemoniacSpreadResolve > p10sDaemoniacStackResolve
                ? $"Debuff order: {stackHint} -> Spread"
                : $"Debuff order: Spread -> {stackHint}";
        }
    }

    private IEnumerable<BozjaZone> P10SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SoulGrasp":
                foreach (var z in DtSavSharedTbNavigation(viewer, rule, p10sSoulGrasp, 4f, "p10s/sg")) yield return z;
                yield break;
            case "DividingWings":
                foreach (var (src, t) in p10sDividingTargets)
                {
                    if (!ReferenceEquals(t, viewer))
                        yield return new($"p10s/dw/{src.BirthOrder}/{t.BirthOrder}", rule.Component, p10sDividingActivation, P10SDividingCone, src.Actor.Position, EwSavAngle(src.Actor.Position, t.Actor.Position));
                    else
                        foreach (var (_, a) in SbExLivingParty())
                            if (!ReferenceEquals(a, viewer))
                                yield return new($"p10s/dw/avoid/{src.BirthOrder}/{a.BirthOrder}", rule.Component, p10sDividingActivation,
                                    new FanTemplate(100f, 120f * MathConstants.DegToRad), src.Actor.Position, EwSavAngle(src.Actor.Position, a.Actor.Position));
                }
                yield break;
            case "SteelWebStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p10sSteelStacks, [])) yield return z;
                yield break;
            case "Silkspit":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p10sSilkspitSpreads)) yield return z;
                yield break;
            case "DaemoniacBonds":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p10sDaemoniacStacks, p10sDaemoniacSpreads)) yield return z;
                yield break;
            case "PandaemoniacPillars" when p10sPillarsTowers.Count != 0:
            {
                var inAnyGood = p10sPillarsTowers.Any(t => t.Contains(viewer.Actor.Position)
                    && SbExLivingParty().Count(x => t.Contains(x.Actor.Actor.Position)) == 1);
                var join = new List<Vector3>();
                var avoid = new List<BozjaCast>();
                foreach (var t in p10sPillarsTowers)
                {
                    var inside = t.Contains(viewer.Actor.Position);
                    var num = SbExLivingParty().Count(x => t.Contains(x.Actor.Actor.Position));
                    if (num < 1 || inside && num == 1) join.Add(t.Origin);
                    else if (num > 1 || !inside && num == 1) avoid.Add(t);
                }
                if (join.Count > 0)
                    yield return new($"p10s/pillars/{p10sPillarsTowers[0].Generation}/join", rule.Component, p10sPillarsTowers[0].Activation, null, default, 0f,
                        join.ToArray(), JoinRadius: 2f);
                else if (!inAnyGood)
                    foreach (var t in avoid)
                        yield return new($"p10s/pillars/{t.Generation}/avoid", rule.Component, p10sPillarsTowers[0].Activation, t.Shape, t.Origin, 0f);
                yield break;
            }
            case "JadePassage":
                foreach (var s in P10SLiveSpheres())
                    yield return new($"p10s/jade/{s.BirthOrder}", rule.Component,
                        s.Cast != null ? Activation(s) : p10sJadeActivation, P10SRect80x2, s.Actor.Position, s.Actor.Rotation);
                yield break;
            case "PartedPlumes":
            {
                var count = Math.Min(p10sPlumesCasters.Count, 16);
                for (var i = 0; i < count; ++i)
                {
                    var c = p10sPlumesCasters[i];
                    yield return new($"p10s/plumes/{i}", rule.Component, c.Activation, P10SPlumesCone, c.Origin, c.Rotation);
                }
                yield break;
            }
            case "PartedPlumesVoidzone":
                yield return new("p10s/plumesvz", rule.Component, default, P10SCircle8, EndwalkerSavageCatalog.Center, 0f);
                yield break;
        }
    }

    private IEnumerable<BozjaDamage> P10SDamage(BozjaRule rule) => rule.Component switch
    {
        "SoulGrasp" => DtSavSharedTbDamage(p10sSoulGrasp),
        "DividingWings" => P10SDividingWingsDamage(),
        "SteelWebStack" => EwExUniformStackSpreadDamage(p10sSteelStacks, []),
        "Silkspit" => EwExUniformStackSpreadDamage([], p10sSilkspitSpreads),
        "DaemoniacBonds" => EwExUniformStackSpreadDamage(p10sDaemoniacStacks, p10sDaemoniacSpreads),
        "PandaemoniacPillars" => EwSavTowerDamage(p10sPillarsTowers),
        _ => [],
    };

    private IEnumerable<BozjaDamage> P10SDividingWingsDamage()
    {
        ulong mask = 0;
        foreach (var (_, t) in p10sDividingTargets)
        {
            var slot = PartySlot(t.Actor.Id);
            if (slot is >= 0 and < 64) mask |= 1UL << slot;
        }
        if (mask != 0)
            yield return new(mask, p10sDividingActivation, "Tankbuster");
    }

    private IEnumerable<(Vector3 From, Vector3 To)> P10SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "WickedStep")
        {
            foreach (var t in p10sWickedTowers)
                if (t != null && DistanceSquared(t.Actor.Position, viewer.Actor.Position) <= 16f)
                {
                    var to = P1SAwayFromSource(viewer.Actor.Position, t.Actor.Position, 36f);
                    if (to != viewer.Actor.Position)
                        yield return (viewer.Actor.Position, to);
                }
        }
        else if (rule.Component == "Turrets")
        {
            const float maxErr = 0.001f;
            var from = viewer.Actor.Position;
            foreach (var (source, target) in P10SImminentTurrets())
            {
                if (source == null || target == null) continue;
                var rot = EwSavAngle(source.Actor.Position, target.Actor.Position);
                if (!P10STurretRect.Resolve(source.Actor.Position, rot, null).Contains(from)) continue;
                var dir = EwSavSinCos(rot);
                var bound = p10sArenaPoly.Raycast(from.X - p10sArenaPolyCenter.X, from.Z - p10sArenaPolyCenter.Z, dir.X, dir.Z);
                var d = MathF.Min(17f, bound + maxErr);
                var to = from + d * dir;
                if (to != from)
                    yield return (from, to);
                yield break; // MaxCasts == 1
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P10SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "SteelWebTethers")
        {
            foreach (var (from, to, danger) in p10sSteelWebs)
                yield return (from.Actor.Position, to.Actor.Position, !danger, danger);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P10SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SoulGrasp":
                foreach (var (cast, safe) in DtSavSharedTbOutlines(viewer, rule, p10sSoulGrasp, 4f))
                    yield return (cast, safe, false);
                yield break;
            case "DividingWings":
                foreach (var (src, t) in p10sDividingTargets)
                    if (ReferenceEquals(t, viewer))
                        yield return (SbExMakeCast(rule, viewer, P10SDividingCone, src.Actor.Position, EwSavAngle(src.Actor.Position, viewer.Actor.Position), p10sDividingActivation), false, false);
                yield break;
            case "SteelWebStack":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p10sSteelStacks, [])) yield return (cast, safe, false);
                yield break;
            case "EntanglingWebHints":
                foreach (var t in p10sEntanglingTargets)
                    yield return (SbExMakeCast(rule, t, P10SCircle5, t.Actor.Position, 0f, default), false, true);
                yield break;
            case "Silkspit":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], p10sSilkspitSpreads)) yield return (cast, safe, false);
                yield break;
            case "DaemoniacBonds":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p10sDaemoniacStacks, p10sDaemoniacSpreads)) yield return (cast, safe, false);
                yield break;
            case "PandaemoniacPillars":
                foreach (var t in p10sPillarsTowers)
                    yield return (t, false, false);
                yield break;
            case "WickedStep":
                foreach (var t in p10sWickedTowers)
                    if (t != null)
                        yield return (SbExMakeCast(rule, t, P10SCircle4, t.Actor.Position, 0f, default), EwSavRole(viewer) == 1, false);
                yield break;
            case "Turrets":
                foreach (var (source, target) in P10SImminentTurrets())
                    if (source != null && target != null)
                        yield return (SbExMakeCast(rule, source, P10STurretRect, source.Actor.Position, EwSavAngle(source.Actor.Position, target.Actor.Position), default), false, false);
                yield break;
            case "PandaemoniacMeltdown":
                if (Primary != null)
                {
                    if (ReferenceEquals(viewer, p10sMeltdownStackTarget))
                        yield return (SbExMakeCast(rule, viewer, P10SMeltdownStackRect, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), default), true, false);
                    else if (p10sMeltdownSpreadTargets.Contains(viewer))
                        yield return (SbExMakeCast(rule, viewer, P10SMeltdownSpreadRect, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), default), false, true);
                }
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P10SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SoulGrasp":
                foreach (var ip in DtSavSharedTbImportantPlayers(p10sSoulGrasp)) yield return ip;
                yield break;
            case "DividingWings":
                foreach (var (_, t) in p10sDividingTargets)
                    yield return (t, false, false);
                yield break;
            case "SteelWebStack":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p10sSteelStacks, [])) yield return p;
                yield break;
            case "Silkspit":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], p10sSilkspitSpreads)) yield return p;
                yield break;
            case "DaemoniacBonds":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p10sDaemoniacStacks, p10sDaemoniacSpreads)) yield return p;
                yield break;
            case "Turrets":
                foreach (var (_, target) in P10SImminentTurrets())
                    if (target != null)
                        yield return (target, false, false);
                yield break;
            case "PandaemoniacMeltdown":
                if (p10sMeltdownStackTarget != null)
                    yield return (p10sMeltdownStackTarget, false, false);
                foreach (var s in p10sMeltdownSpreadTargets)
                    if (!ReferenceEquals(s, p10sMeltdownStackTarget))
                        yield return (s, true, false);
                yield break;
        }
    }
}
