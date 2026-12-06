using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate M07SSwingCircle = new CircleTemplate(12f);
    private static readonly GeometryTemplate M07SSwingCone = new FanTemplate(25f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M07SSwingDonut = new DonutTemplate(9f, 60f);
    private static readonly GeometryTemplate M07SSwingDonutSector = new PtDonutSectorTemplate(22f, 88f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M07SSmashCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate M07STendrilCross = new DungeonCrossTemplate(60f, 2f);
    private static readonly GeometryTemplate M07SUnpottedCone = new FanTemplate(60f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M07SGlowerRect = RayRectangleTemplate.Symmetric(14f, 65f);
    private static readonly GeometryTemplate M07SBlinkCircle = new CircleTemplate(24f);
    private static readonly GeometryTemplate M07SBlinkCenterForbidden = new RectangleTemplate(50f, 48f);
    private static readonly GeometryTemplate M07SLariatRect = RayRectangleTemplate.Symmetric(32f, 70f);
    private static readonly GeometryTemplate M07SLariatPredPoly = new LocalPolygonTemplate([
        new(-70f, -25f), new(70f, -25f), new(70f, 7f), new(-70f, 7f),
    ]);

    // Counters / Slaminator
    internal int m07sBrutalImpactCasts;
    internal int m07sRevenge2Casts;
    private readonly List<DtSavTower> m07sSlaminatorTowers = [];
    internal int m07sSlaminatorCasts;
    internal int m07sExplosionCasts;
    internal int m07sSporesplosionCasts;
    internal int m07sSporeSacCasts;
    internal int m07sPollenCasts;
    internal int m07sSinisterAoeCasts;
    internal int m07sRootsCasts;

    // NeoBombarianSpecialKB / ArenaChanges
    private readonly List<(BozjaActor Source, Vector3 Origin, DateTime Activation)> m07sKbCasters = [];
    private ClipperPolygon m07sKbInsetPoly = ClipperPolygon.Empty;
    private bool m07sIsKnockbackBounds;

    // BrutalSwing / BrutalSmash
    private BozjaCast? m07sSwingAoe;
    internal int m07sBrutalSwingCasts;
    private readonly DtSavSharedTbState m07sSmashState = new();
    private bool m07sSmashClose;
    internal int m07sBrutalSmashCasts;

    // Add phase: QuarrySwamp / AddInterruptHint
    private readonly BozjaSight m07sSight = new();
    private BozjaCast? m07sQuarrySafezone;
    internal int m07sQuarryCasts;
    private readonly List<BozjaActor> m07sIntDonutCasters = [];
    private readonly List<BozjaActor> m07sIntCrossCasters = [];

    // Seeds / Tendrils / Impact / PulpSmash / TheUnpotted
    internal readonly List<EwExSpreadEntry> m07sSinisterSpreads = [];
    internal int m07sSinisterFinished;
    internal readonly List<EwExSpreadEntry> m07sStrangeSpreads = [];
    internal int m07sStrangeFinished;
    internal readonly List<EwExStackEntry> m07sKillerStacks = [];
    internal int m07sKillerFinished;
    private readonly List<EwExBait> m07sTendrilBaits = [];
    private readonly List<BozjaCast> m07sTendrilPredictions = [];
    internal readonly List<BozjaCast> m07sTendrilAoes = [];
    private readonly List<EwExStackEntry> m07sImpactStacks = [];
    internal int m07sImpactCasts;
    private readonly List<EwExStackEntry> m07sPulpStacks = [];
    internal int m07sPulpFinished;
    private readonly List<EwExBait> m07sUnpottedBaits = [];
    internal int m07sUnpottedCasts;

    // GlowerPower / ElectrogeneticForce / ThornsOfDeath / AbominableBlink / LashingLariat
    private BozjaCast? m07sGlowerAoe;
    internal bool m07sGlowerActive;
    private readonly List<EwExSpreadEntry> m07sElectroSpreads = [];
    internal int m07sElectroCasts;
    private readonly List<(BozjaActor Player, BozjaActor Source)> m07sThornsTethers = [];
    private ulong m07sThornsMask;
    private readonly List<EwExBait> m07sBlinkBaits = [];
    internal int m07sBlinkCasts;
    private BozjaActor? m07sLariatWall;
    private float m07sLariatAngle;
    private (Vector3 Origin, float Rotation, DateTime Activation, bool IsPrediction)? m07sLariatAoe;
    internal int m07sLariatCasts;

    private IEnumerable<BozjaActor> M07SDrawAdds()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x4784u);

    private IEnumerable<BozjaActor> M07SInterruptTargets()
    {
        if (!DtSavHas("AddInterruptHint")) yield break;
        if (m07sIntDonutCasters.Count != 0)
        {
            foreach (var c in m07sIntDonutCasters) yield return c;
            yield break;
        }
        foreach (var c in m07sIntCrossCasters) yield return c;
    }

    private void ClearM07S()
    {
        m07sBrutalImpactCasts = 0;
        m07sRevenge2Casts = 0;
        m07sSlaminatorTowers.Clear();
        m07sSlaminatorCasts = 0;
        m07sExplosionCasts = 0;
        m07sSporesplosionCasts = 0;
        m07sSporeSacCasts = 0;
        m07sPollenCasts = 0;
        m07sSinisterAoeCasts = 0;
        m07sRootsCasts = 0;
        m07sKbCasters.Clear();
        m07sKbInsetPoly = ClipperPolygon.Empty;
        m07sIsKnockbackBounds = false;
        m07sSwingAoe = null;
        m07sBrutalSwingCasts = 0;
        m07sSmashState.Clear();
        m07sSmashClose = false;
        m07sBrutalSmashCasts = 0;
        m07sSight.Casters.Clear();
        m07sSight.Safezones.Clear();
        m07sSight.Origin = null;
        m07sQuarrySafezone = null;
        m07sQuarryCasts = 0;
        m07sIntDonutCasters.Clear();
        m07sIntCrossCasters.Clear();
        m07sSinisterSpreads.Clear();
        m07sSinisterFinished = 0;
        m07sStrangeSpreads.Clear();
        m07sStrangeFinished = 0;
        m07sKillerStacks.Clear();
        m07sKillerFinished = 0;
        m07sTendrilBaits.Clear();
        m07sTendrilPredictions.Clear();
        m07sTendrilAoes.Clear();
        m07sImpactStacks.Clear();
        m07sImpactCasts = 0;
        m07sPulpStacks.Clear();
        m07sPulpFinished = 0;
        m07sUnpottedBaits.Clear();
        m07sUnpottedCasts = 0;
        m07sGlowerAoe = null;
        m07sGlowerActive = false;
        m07sElectroSpreads.Clear();
        m07sElectroCasts = 0;
        m07sThornsTethers.Clear();
        m07sThornsMask = 0;
        m07sBlinkBaits.Clear();
        m07sBlinkCasts = 0;
        m07sLariatWall = null;
        m07sLariatAngle = 0f;
        m07sLariatAoe = null;
        m07sLariatCasts = 0;
    }

    private void ClearM07SRule(string name)
    {
        switch (name)
        {
            case "BrutalImpact": m07sBrutalImpactCasts = 0; break;
            case "RevengeOfTheVines2": m07sRevenge2Casts = 0; break;
            case "Slaminator":
                m07sSlaminatorTowers.Clear();
                m07sSlaminatorCasts = 0;
                break;
            case "Explosion": m07sExplosionCasts = 0; break;
            case "Sporesplosion": m07sSporesplosionCasts = 0; break;
            case "SporeSac": m07sSporeSacCasts = 0; break;
            case "Pollen": m07sPollenCasts = 0; break;
            case "SinisterSeedsAOE": m07sSinisterAoeCasts = 0; break;
            case "RootsOfEvil": m07sRootsCasts = 0; break;
            case "NeoBombarianSpecialKB":
                m07sKbCasters.Clear();
                break;
            case "BrutalSwing":
                m07sSwingAoe = null;
                m07sBrutalSwingCasts = 0;
                break;
            case "BrutalSmash":
                m07sSmashState.Clear();
                m07sSmashClose = false;
                m07sBrutalSmashCasts = 0;
                break;
            case "QuarrySwamp":
                m07sSight.Casters.Clear();
                m07sSight.Safezones.Clear();
                m07sSight.Origin = null;
                m07sQuarrySafezone = null;
                m07sQuarryCasts = 0;
                break;
            case "AddInterruptHint":
                m07sIntDonutCasters.Clear();
                m07sIntCrossCasters.Clear();
                break;
            case "SinisterSeedsSpread":
                m07sSinisterSpreads.Clear();
                m07sSinisterFinished = 0;
                break;
            case "StrangeSeeds":
                m07sStrangeSpreads.Clear();
                m07sStrangeFinished = 0;
                break;
            case "KillerSeeds":
                m07sKillerStacks.Clear();
                m07sKillerFinished = 0;
                break;
            case "TendrilsOfTerrorBait":
                m07sTendrilBaits.Clear();
                break;
            case "TendrilsOfTerrorPrediction":
                m07sTendrilPredictions.Clear();
                break;
            case "TendrilsOfTerror":
                m07sTendrilAoes.Clear();
                break;
            case "Impact":
                m07sImpactStacks.Clear();
                m07sImpactCasts = 0;
                break;
            case "PulpSmash":
                m07sPulpStacks.Clear();
                m07sPulpFinished = 0;
                break;
            case "TheUnpotted":
                m07sUnpottedBaits.Clear();
                m07sUnpottedCasts = 0;
                break;
            case "GlowerPower":
                m07sGlowerAoe = null;
                m07sGlowerActive = false;
                break;
            case "ElectrogeneticForce":
                m07sElectroSpreads.Clear();
                m07sElectroCasts = 0;
                break;
            case "ThornsOfDeath":
                m07sThornsTethers.Clear();
                m07sThornsMask = 0;
                break;
            case "AbominableBlink":
                m07sBlinkBaits.Clear();
                m07sBlinkCasts = 0;
                break;
            case "LashingLariat":
                m07sLariatWall = null;
                m07sLariatAngle = 0f;
                m07sLariatAoe = null;
                m07sLariatCasts = 0;
                break;
        }
    }

    private void ReplayM07SRule(BozjaRule rule)
    {
        if (rule.Component == "QuarrySwamp" && m07sSight.Casters.Count != 0)
            M07SRefreshQuarry(rule);
        if (rule.Component == "TendrilsOfTerrorBait")
        {
            foreach (var actor in Actors.Values)
            {
                if (actor.NativeNpc && actor.Cast is { ActionId: 42350u or 42392u or 42395u } sp
                    && Actors.GetValueOrDefault(sp.TargetId) is { } tgt)
                {
                    var act = DtSavCastFinish(actor, 4.6f);
                    m07sTendrilBaits.Add(new(tgt, tgt, M07STendrilCross, act, 0UL, 0f));
                    m07sTendrilBaits.Add(new(tgt, tgt, M07STendrilCross, act, 0UL, 45f * MathConstants.DegToRad));
                }
            }
        }
    }

    private void UpdateM07S()
    {
        if (DtSavHas("BrutalSmash") && m07sSmashState.Source != null && Primary != null)
        {
            BozjaActor? selected = null;
            var bestDist = m07sSmashClose ? float.MaxValue : float.MinValue;
            foreach (var (_, p) in SbExLivingParty())
            {
                var d2 = DistanceSquared(p.Actor.Position, Primary.Actor.Position);
                if (m07sSmashClose ? d2 < bestDist : d2 > bestDist)
                {
                    bestDist = d2;
                    selected = p;
                }
            }
            m07sSmashState.Target = selected;
        }

        if (DtSavHas("QuarrySwamp") && m07sSight.Casters.Count != 0 && Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x4784u))
            M07SRefreshQuarry(DtSavRule("QuarrySwamp")!);
    }

    private void M07SRefreshQuarry(BozjaRule rule)
    {
        m07sQuarrySafezone = null;
        m07sSight.Safezones.Clear();
        var active = m07sSight.Casters.Where(c => c.Cast != null).OrderBy(c => c.Cast!.FinishAt).FirstOrDefault();
        var origin = active?.Cast?.Location;
        m07sSight.Origin = origin;
        if (active == null || origin is not { } orig) return;
        var blockers = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x4784u)
            .OrderBy(a => a.BirthOrder).ToArray();
        if (blockers.Length == 0) return;
        m07sQuarrySafezone = new(++serial, rule, active, Center, 0f, DtSavCastFinish(active))
        {
            ShapeOverride = new BozjaMeteorTemplate(new(Center, orig, blockers, 60f, false, sourceIndexedDistance: true)),
        };
    }

    private void M07SMapEffect(byte index, uint state)
    {
        if (!DtSavHas("ArenaChanges") || state != 0x00020001u) return;
        if (index == 0x00)
        {
            Arena = BruteNormalArena.FinalAt(BruteNormalArena.FinalCenter);
            Center = BruteNormalArena.FinalCenter;
            dtSavSampleRadius = 25f;
            m07sIsKnockbackBounds = false;
        }
        else if (index == 0x01)
        {
            Arena = BruteNormalArena.DefaultAt(Center);
            dtSavSampleRadius = 20f;
            m07sIsKnockbackBounds = false;
        }
    }

    private void M07SStatusGain(BozjaActor actor, ReplayStatus status, BozjaRule? onlyRule)
    {
        if ((onlyRule == null || onlyRule.Component == "LashingLariat")
            && DtSavHas("LashingLariat") && status.Id == 2056u)
        {
            m07sLariatAngle = status.Param switch
            {
                0x388 or 0x38A => -90f * MathConstants.DegToRad,
                0x389 or 0x38B => 90f * MathConstants.DegToRad,
                _ => 0f,
            };
            M07STryInitLariatPrediction();
        }
    }

    private void M07STryInitLariatPrediction()
    {
        if (m07sLariatWall != null && m07sLariatAngle != 0f)
            m07sLariatAoe = (m07sLariatWall.Actor.Position, m07sLariatWall.Actor.Rotation + m07sLariatAngle, Now.AddSeconds(13.8d), true);
    }

    private void M07SIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (DtSavHas("PulpSmash") && icon == 161u)
            m07sPulpStacks.Add(new(Actors.GetValueOrDefault(targetId) ?? actor, 6f, Now.AddSeconds(5.1f), 8, 8, 0));
        if (DtSavHas("AbominableBlink") && icon == 327u && Primary != null)
            m07sBlinkBaits.Add(new(Primary, Actors.GetValueOrDefault(targetId) ?? actor, M07SBlinkCircle, Now.AddSeconds(6.4d)));
    }

    private void M07STether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        if ((onlyRule == null || onlyRule.Component == "LashingLariat")
            && !cancel && DtSavHas("LashingLariat") && tether.Id == 339u && source.Actor.Oid == 0x4785u)
        {
            m07sLariatWall = source;
            M07STryInitLariatPrediction();
        }
        if ((onlyRule == null || onlyRule.Component == "ThornsOfDeath")
            && DtSavHas("ThornsOfDeath") && tether.Id is 325u or 338u or 84u
            && Actors.GetValueOrDefault(tether.Target) is { } target)
        {
            var slot = ViewerSlot(target);
            if (!cancel)
            {
                m07sThornsTethers.Add((target, source));
                if (slot is >= 0 and < 64) m07sThornsMask |= 1UL << slot;
            }
            else
            {
                m07sThornsTethers.Remove((target, source));
                if (slot is >= 0 and < 64) m07sThornsMask &= ~(1UL << slot);
            }
        }
    }

    private bool StartM07S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Slaminator" when spell.ActionId == 42414u:
                m07sSlaminatorTowers.Add(new(spell.Location with { Y = 0f }, 8f, 8, 8, 0, DtSavCastFinish(actor)));
                return true;

            case "ArenaChanges" when spell.ActionId == 42364u:
                Arena = BruteNormalArena.Knockback;
                Center = BruteNormalArena.KnockbackCenter;
                dtSavSampleRadius = 70f;
                m07sIsKnockbackBounds = true;
                return true;

            case "NeoBombarianSpecialKB" when spell.ActionId == 42364u:
                m07sKbCasters.Add((actor, spell.Location with { Y = 0f }, DtSavCastFinish(actor)));
                return true;

            case "BrutalSwing":
            {
                GeometryTemplate? shape = spell.ActionId switch
                {
                    42337u => M07SSwingCircle,
                    42403u or 42386u => M07SSwingCone,
                    42338u => M07SSwingDonut,
                    42387u or 42405u => M07SSwingDonutSector,
                    _ => null,
                };
                if (shape != null)
                    m07sSwingAoe = SbExMakeCast(rule, actor, shape, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor));
                return true;
            }

            case "BrutalSmash" when spell.ActionId is 42335u or 42336u:
                m07sSmashState.Source = actor;
                m07sSmashClose = spell.ActionId == 42335u;
                m07sSmashState.Activation = DtSavCastFinish(actor, 2.1d);
                return true;

            case "AddInterruptHint":
                if (spell.ActionId == 43277u) m07sIntDonutCasters.Add(actor);
                else if (spell.ActionId == 43278u) m07sIntCrossCasters.Add(actor);
                return true;

            case "QuarrySwamp" when spell.ActionId == 42357u:
                m07sSight.Casters.Add(actor);
                M07SRefreshQuarry(rule);
                return true;

            case "SinisterSeedsSpread" when spell.ActionId == 42350u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } sst)
                    m07sSinisterSpreads.Add(new(sst, 6f, DtSavCastFinish(actor)));
                return true;

            case "StrangeSeeds" when spell.ActionId == 42392u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } stt)
                    m07sStrangeSpreads.Add(new(stt, 6f, DtSavCastFinish(actor)));
                return true;

            case "KillerSeeds" when spell.ActionId == 42395u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } kt)
                    m07sKillerStacks.Add(new(kt, 6f, DtSavCastFinish(actor), 2, 2, 0));
                return true;

            case "TendrilsOfTerrorBait" when spell.ActionId is 42350u or 42392u or 42395u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } bTarget)
                {
                    var act = DtSavCastFinish(actor, 4.6f);
                    m07sTendrilBaits.Add(new(bTarget, bTarget, M07STendrilCross, act, 0UL, 0f));
                    m07sTendrilBaits.Add(new(bTarget, bTarget, M07STendrilCross, act, 0UL, 45f * MathConstants.DegToRad));
                }
                return true;

            case "TendrilsOfTerrorPrediction" when spell.ActionId is 42352u or 42394u or 42397u:
                m07sTendrilPredictions.Clear();
                return true;

            case "TendrilsOfTerror" when spell.ActionId is 42352u or 42394u or 42397u:
                m07sTendrilAoes.Add(SbExMakeCast(rule, actor, M07STendrilCross, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;

            case "TheUnpotted" when spell.ActionId == 42362u && Primary != null:
            {
                var act = DtSavCastFinish(actor, 0.1d);
                foreach (var (_, p) in SbExLivingParty())
                    m07sUnpottedBaits.Add(new(Primary, p, M07SUnpottedCone, act));
                return true;
            }

            case "GlowerPower":
                switch (spell.ActionId)
                {
                    case 42403u or 42405u:
                        m07sGlowerAoe = SbExMakeCast(rule, actor, M07SGlowerRect, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor, 4.8d));
                        m07sGlowerActive = true;
                        break;
                    case 43340u or 43358u:
                        m07sGlowerAoe = SbExMakeCast(rule, actor, M07SGlowerRect, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor));
                        m07sGlowerActive = true;
                        break;
                }
                return true;

            case "ElectrogeneticForce" when spell.ActionId is 42403u or 42405u:
            {
                var act = DtSavCastFinish(actor, 2.9d);
                foreach (var (_, p) in SbExLivingParty())
                    m07sElectroSpreads.Add(new(p, 6f, act));
                return true;
            }

            case "LashingLariat" when spell.ActionId is 42408u or 42410u:
                m07sLariatAoe = (spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor), false);
                return true;

            default:
                return true;
        }
    }

    private bool FinishM07S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Slaminator" when spell.ActionId == 42414u:
                m07sSlaminatorTowers.Clear();
                ++m07sSlaminatorCasts;
                return true;

            case "NeoBombarianSpecialKB" when spell.ActionId == 42364u:
                m07sKbCasters.Clear();
                return true;

            case "BrutalSwing" when spell.ActionId is 42337u or 42403u or 42386u or 42338u or 42387u or 42405u:
                m07sSwingAoe = null;
                ++m07sBrutalSwingCasts;
                return true;

            case "AddInterruptHint":
                if (spell.ActionId == 43277u) m07sIntDonutCasters.Remove(actor);
                else if (spell.ActionId == 43278u) m07sIntCrossCasters.Remove(actor);
                return true;

            case "QuarrySwamp" when spell.ActionId == 42357u:
                m07sSight.Casters.Remove(actor);
                M07SRefreshQuarry(rule);
                return true;

            case "SinisterSeedsSpread" when spell.ActionId == 42350u:
                m07sSinisterSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                ++m07sSinisterFinished;
                return true;

            case "StrangeSeeds" when spell.ActionId == 42392u:
                m07sStrangeSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                ++m07sStrangeFinished;
                return true;

            case "KillerSeeds" when spell.ActionId == 42395u:
                m07sKillerStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                ++m07sKillerFinished;
                return true;

            case "TendrilsOfTerrorBait" when spell.ActionId is 42350u or 42392u or 42395u:
                for (var i = m07sTendrilBaits.Count - 1; i >= 0; --i)
                    if (m07sTendrilBaits[i].Target.Actor.Id == spell.TargetId)
                        m07sTendrilBaits.RemoveAt(i);
                return true;

            case "TendrilsOfTerrorPrediction" when spell.ActionId is 42350u or 42392u or 42395u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } predTarget)
                {
                    var pos = predTarget.Actor.Position with { Y = 0f };
                    var act = DtSavCastFinish(actor, 4f);
                    m07sTendrilPredictions.Add(SbExMakeCast(rule, predTarget, M07STendrilCross, pos, 0f, act));
                    m07sTendrilPredictions.Add(SbExMakeCast(rule, predTarget, M07STendrilCross, pos, 45f * MathConstants.DegToRad, act));
                }
                return true;

            case "TendrilsOfTerror" when spell.ActionId is 42352u or 42394u or 42397u:
                m07sTendrilAoes.Clear();
                return true;

            case "Impact" when spell.ActionId == 42350u && m07sImpactStacks.Count == 0:
            {
                var act = DtSavCastFinish(actor, 4.6d);
                foreach (var (_, p) in SbExLivingParty(true))
                    if (EwExHealer(p))
                        m07sImpactStacks.Add(new(p, 6f, act, 4, 4, 0));
                return true;
            }

            case "GlowerPower":
                if (spell.ActionId is 43340u or 43358u)
                {
                    m07sGlowerAoe = null;
                    m07sGlowerActive = false;
                }
                else if (spell.ActionId is 42386u or 42387u)
                {
                    m07sGlowerAoe = SbExMakeCast(rule, actor, M07SGlowerRect, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor, 3d));
                    m07sGlowerActive = true;
                }
                return true;

            case "ElectrogeneticForce" when spell.ActionId is 42386u or 42387u:
            {
                var act = DtSavCastFinish(actor, 4.7d);
                foreach (var (_, p) in SbExLivingParty())
                    m07sElectroSpreads.Add(new(p, 6f, act));
                return true;
            }

            case "LashingLariat" when spell.ActionId is 42408u or 42410u:
                ++m07sLariatCasts;
                return true;

            default:
                return true;
        }
    }

    private void M07SEffect(BozjaActor caster, uint action, ulong target)
    {
        if (DtSavHas("BrutalImpact") && action == 42332u) ++m07sBrutalImpactCasts;
        if (DtSavHas("RevengeOfTheVines2") && action == 42553u) ++m07sRevenge2Casts;
        if (DtSavHas("Explosion") && action == 42358u) ++m07sExplosionCasts;
        if (DtSavHas("Sporesplosion") && action == 42379u) ++m07sSporesplosionCasts;
        if (DtSavHas("SporeSac") && action == 42346u) ++m07sSporeSacCasts;
        if (DtSavHas("Pollen") && action == 42347u) ++m07sPollenCasts;
        if (DtSavHas("SinisterSeedsAOE") && action == 42353u) ++m07sSinisterAoeCasts;
        if (DtSavHas("RootsOfEvil") && action == 42354u) ++m07sRootsCasts;
        if (DtSavHas("NeoBombarianSpecialKB") && action == 42364u && m07sKbCasters.Count != 0)
            m07sKbCasters.RemoveAt(0);
        if (DtSavHas("BrutalSmash") && action is 42342u or 42341u)
        {
            m07sSmashState.Source = null;
            ++m07sBrutalSmashCasts;
        }
        if (DtSavHas("QuarrySwamp") && action == 42357u) ++m07sQuarryCasts;
        if (DtSavHas("Impact") && action == 42355u) ++m07sImpactCasts;
        if (DtSavHas("PulpSmash") && action == 42361u)
        {
            for (var i = 0; i < m07sPulpStacks.Count; ++i)
                if (m07sPulpStacks[i].Target.Actor.Id == target)
                {
                    m07sPulpStacks.RemoveAt(i);
                    break;
                }
            ++m07sPulpFinished;
        }
        if (DtSavHas("TheUnpotted") && action == 42363u)
        {
            m07sUnpottedBaits.Clear();
            ++m07sUnpottedCasts;
        }
        if (DtSavHas("ElectrogeneticForce") && action == 42374u) ++m07sElectroCasts;
        if (DtSavHas("AbominableBlink") && action == 43156u)
        {
            if (m07sBlinkBaits.Count != 0) m07sBlinkBaits.RemoveAt(0);
            ++m07sBlinkCasts;
        }
    }

    private IEnumerable<BozjaAoe> M07SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Slaminator":
                foreach (var a in DtSavTowerVisible(viewer, rule, m07sSlaminatorTowers)) yield return a;
                break;
            case "BrutalSwing" when m07sSwingAoe != null:
                yield return new(m07sSwingAoe, false);
                break;
            case "BrutalSmash":
                foreach (var a in DtSavSharedTbVisible(viewer, rule, m07sSmashState, 6f)) yield return a;
                break;
            case "QuarrySwamp" when m07sQuarrySafezone != null:
                yield return new(m07sQuarrySafezone, false, SafeColor: true);
                break;
            case "TendrilsOfTerrorPrediction":
                for (var i = 0; i < m07sTendrilPredictions.Count; ++i)
                    yield return new(m07sTendrilPredictions[i], false);
                break;
            case "TendrilsOfTerror":
                for (var i = 0; i < m07sTendrilAoes.Count; ++i)
                    yield return new(m07sTendrilAoes[i], Danger: true);
                break;
            case "TheUnpotted":
                foreach (var a in EwExBaitVisible(viewer, rule, m07sUnpottedBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "GlowerPower" when m07sGlowerAoe != null:
                yield return new(m07sGlowerAoe, false);
                break;
            case "AbominableBlink":
                foreach (var a in EwExBaitVisible(viewer, rule, m07sBlinkBaits, true, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "LashingLariat" when m07sLariatAoe is { } la && Primary != null:
                yield return new(SbExMakeCast(rule, Primary, la.IsPrediction ? M07SLariatPredPoly : M07SLariatRect, la.Origin, la.Rotation, la.Activation), false);
                break;
        }
    }

    private IEnumerable<BozjaHint> M07SHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Slaminator":
                foreach (var h in DtSavTowerHints(viewer, m07sSlaminatorTowers)) yield return h;
                break;
            case "NeoBombarianSpecialKB":
                foreach (var (_, to) in M07SMovements(viewer, rule))
                    if (!Arena.Contains(to, 0f))
                    {
                        yield return new("About to be knocked into danger!");
                        break;
                    }
                break;
            case "BrutalSmash" when m07sSmashState.Target != null && m07sSmashState.Source != null:
            {
                var target = m07sSmashState.Target;
                if (ReferenceEquals(target, viewer))
                {
                    if (EwExTank(viewer))
                    {
                        var otherTankIn = false;
                        foreach (var (_, a) in SbExLivingParty())
                            if (!ReferenceEquals(a, viewer) && EwExTank(a) && SbExInCircle(a.Actor.Position, target.Actor.Position, 6f))
                            {
                                otherTankIn = true;
                                break;
                            }
                        yield return new("Stack with other tanks or press invuln!", !otherTankIn);
                    }
                    else
                        yield return new(m07sSmashClose ? "Move further away from boss!" : "Move closer to boss!");
                }
                else if (EwExTank(viewer))
                {
                    if (!EwExTank(target))
                        yield return new(!m07sSmashClose ? "Move further away from boss!" : "Move closer to boss!");
                    else
                        yield return new("Stack with tank!", !SbExInCircle(viewer.Actor.Position, target.Actor.Position, 6f));
                }
                else if (EwExTank(target) && SbExInCircle(viewer.Actor.Position, target.Actor.Position, 6f))
                    yield return new("GTFO from tank!", true);
                break;
            }
            case "QuarrySwamp":
                if (m07sQuarrySafezone is { } safe && m07sSight.Origin is { } origin
                    && DistanceSquared(viewer.Actor.Position, origin) < 3600f && !safe.Contains(viewer.Actor.Position))
                    yield return new("Hide behind obstacle!");
                break;
            case "SinisterSeedsSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m07sSinisterSpreads)) yield return h;
                break;
            case "StrangeSeeds":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m07sStrangeSpreads)) yield return h;
                break;
            case "KillerSeeds":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m07sKillerStacks, [])) yield return h;
                break;
            case "Impact":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m07sImpactStacks, [])) yield return h;
                break;
            case "PulpSmash":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m07sPulpStacks, [])) yield return h;
                break;
            case "TheUnpotted":
                foreach (var h in EwExBaitHints(viewer, m07sUnpottedBaits, false, 0UL)) yield return h;
                break;
            case "ElectrogeneticForce":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m07sElectroSpreads)) yield return h;
                break;
            case "ThornsOfDeath":
            {
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and < 64 && (m07sThornsMask & (1UL << slot)) != 0)
                    yield return new(EwExTank(viewer)
                        ? "Stay close to tethered wall or pass aggro to co-tank if needed!"
                        : "Stay close to tethered wall!");
                break;
            }
            case "AbominableBlink":
                foreach (var h in EwExBaitHints(viewer, m07sBlinkBaits, true, 0UL)) yield return h;
                break;
        }
    }

    private IEnumerable<string> M07SGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "BrutalSmash" && m07sSmashState.Source != null)
            yield return "Proximity shared tankbuster";
        else if (rule.Component == "AddInterruptHint")
        {
            if (m07sIntDonutCasters.Count != 0) yield return "Interrupt donut caster!";
            else if (m07sIntCrossCasters.Count != 0) yield return "Interrupt cross caster!";
        }
    }

    private ClipperPolygon M07SGetKnockbackInsetPoly()
    {
        if (m07sKbInsetPoly.Parts.Length != 0) return m07sKbInsetPoly;
        Vector2 Rel(Vector3 pos) => new(pos.X - Center.X, pos.Z - Center.Z);
        Vector2[] Rect(Vector3 pos, float hw, float hh)
        {
            var p = Rel(pos);
            return [p + new Vector2(-hw, -hh), p + new Vector2(hw, -hh), p + new Vector2(hw, hh), p + new Vector2(-hw, hh)];
        }
        m07sKbInsetPoly = ClipperPolygon.Difference(
            [Rect(BruteNormalArena.FirstCenter, 19f, 19f), Rect(BruteNormalArena.FinalCenter, 11.5f, 24f)],
            [], out _, out _, out _, out _);
        return m07sKbInsetPoly;
    }

    private IEnumerable<BozjaZone> M07SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Slaminator":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m07sSlaminatorTowers, "m07s/slaminator")) yield return z;
                break;
            case "NeoBombarianSpecialKB" when m07sIsKnockbackBounds && Primary != null && m07sKbCasters.Count != 0:
            {
                var inset = M07SGetKnockbackInsetPoly();
                var act = m07sKbCasters[0].Activation;
                var origin = Primary.Actor.Position;
                yield return new("m07s/kb", rule.Component, act,
                    new DtSavKnockbackInPolygonSdfTemplate(inset, Center, origin, 58f), Center, 0f);
                break;
            }
            case "BrutalSmash":
                foreach (var z in DtSavSharedTbNavigation(viewer, rule, m07sSmashState, 6f, "m07s/smash")) yield return z;
                break;
            case "QuarrySwamp" when m07sQuarrySafezone != null:
                yield return new("m07s/sight", rule.Component, m07sQuarrySafezone.Activation, m07sQuarrySafezone.Shape, m07sQuarrySafezone.Origin, 0f);
                break;
            case "SinisterSeedsSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m07sSinisterSpreads)) yield return z;
                break;
            case "StrangeSeeds":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m07sStrangeSpreads)) yield return z;
                break;
            case "KillerSeeds":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m07sKillerStacks, [])) yield return z;
                break;
            case "Impact":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m07sImpactStacks, [])) yield return z;
                break;
            case "PulpSmash":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m07sPulpStacks, [])) yield return z;
                break;
            case "TheUnpotted":
                foreach (var z in EwExBaitNavigation(viewer, rule, m07sUnpottedBaits, false)) yield return z;
                break;
            case "ElectrogeneticForce":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m07sElectroSpreads)) yield return z;
                break;
            case "AbominableBlink":
                foreach (var z in EwExBaitNavigation(viewer, rule, m07sBlinkBaits, true)) yield return z;
                if (m07sBlinkBaits.Any(b => ReferenceEquals(b.Target, viewer)))
                    yield return new("m07s/blink/center", rule.Component, m07sBlinkBaits[0].Activation.AddSeconds(1d), M07SBlinkCenterForbidden, Center, 0f);
                break;
            case "LashingLariat" when m07sLariatAoe is { } la:
                if (la.IsPrediction)
                {
                    var (s, c) = ((float, float))Math.SinCos(la.Rotation);
                    yield return new("m07s/lariat/pred", rule.Component, la.Activation, new SbExRectSdfTemplate(la.Origin, s, c, 25f, 7f, 70f), la.Origin, la.Rotation);
                }
                else
                    yield return new("m07s/lariat", rule.Component, la.Activation, M07SLariatRect, la.Origin, la.Rotation);
                break;
            case "BrutalSwing"
                or "TendrilsOfTerrorPrediction"
                or "TendrilsOfTerror"
                or "GlowerPower":
            {
                var idx = 0;
                foreach (var aoe in M07SVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"m07s/aoe/{rule.Component}/{idx++}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> M07SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Slaminator":
                foreach (var d in DtSavTowerDamage(m07sSlaminatorTowers)) yield return d;
                break;
            case "BrutalSmash":
                foreach (var d in DtSavSharedTbDamage(m07sSmashState)) yield return d;
                break;
            case "SinisterSeedsSpread":
                foreach (var d in EwExUniformStackSpreadDamage([], m07sSinisterSpreads, false)) yield return d;
                break;
            case "StrangeSeeds":
                foreach (var d in EwExUniformStackSpreadDamage([], m07sStrangeSpreads, false)) yield return d;
                break;
            case "KillerSeeds":
                foreach (var d in EwExUniformStackSpreadDamage(m07sKillerStacks, [], false)) yield return d;
                break;
            case "Impact":
                foreach (var d in EwExUniformStackSpreadDamage(m07sImpactStacks, [], false)) yield return d;
                break;
            case "PulpSmash":
                foreach (var d in EwExUniformStackSpreadDamage(m07sPulpStacks, [], true)) yield return d;
                break;
            case "ElectrogeneticForce":
                foreach (var d in EwExUniformStackSpreadDamage([], m07sElectroSpreads, false)) yield return d;
                break;
            case "ThornsOfDeath" when m07sThornsMask != 0:
                yield return new(m07sThornsMask, Now.AddSeconds(1d), "Tankbuster");
                break;
            case "AbominableBlink" when m07sBlinkBaits.Count != 0:
                ulong abMask = 0;
                for (var i = 0; i < m07sBlinkBaits.Count; ++i)
                    if (ViewerSlot(m07sBlinkBaits[i].Target) is >= 0 and < 64 and var sl)
                        abMask |= 1UL << sl;
                if (abMask != 0) yield return new(abMask, m07sBlinkBaits[0].Activation, "Raidwide");
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M07SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "NeoBombarianSpecialKB" || m07sKbCasters.Count == 0) yield break;
        var from = viewer.Actor.Position with { Y = 0f };
        for (var i = 0; i < m07sKbCasters.Count; ++i)
        {
            var origin = m07sKbCasters[i].Origin;
            if (DistanceSquared(from, origin) == 0f) continue;
            var to = BruteLanding(from, origin);
            yield return (from, to);
            from = to;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M07SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Slaminator":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m07sSlaminatorTowers)) yield return o;
                break;
            case "BrutalSmash":
                foreach (var o in DtSavSharedTbOutlines(viewer, rule, m07sSmashState, 6f)) yield return o;
                break;
            case "SinisterSeedsSpread":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m07sSinisterSpreads)) yield return o;
                break;
            case "StrangeSeeds":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m07sStrangeSpreads)) yield return o;
                break;
            case "KillerSeeds":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m07sKillerStacks, [])) yield return o;
                break;
            case "TendrilsOfTerrorBait":
                for (var i = 0; i < m07sTendrilBaits.Count; ++i)
                {
                    var b = m07sTendrilBaits[i];
                    if (ReferenceEquals(b.Target, viewer))
                        yield return (SbExMakeCast(rule, b.Source, b.Shape, b.Source.Actor.Position, b.CustomRotation ?? b.Source.Actor.Rotation, b.Activation), false);
                }
                break;
            case "Impact":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m07sImpactStacks, [])) yield return o;
                break;
            case "PulpSmash":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m07sPulpStacks, [])) yield return o;
                break;
            case "TheUnpotted":
                foreach (var o in EwExBaitOutlines(viewer, rule, m07sUnpottedBaits, false)) yield return o;
                break;
            case "ElectrogeneticForce":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m07sElectroSpreads)) yield return o;
                break;
            case "AbominableBlink":
                foreach (var o in EwExBaitOutlines(viewer, rule, m07sBlinkBaits, true)) yield return o;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M07SForegroundLines(BozjaRule rule)
    {
        if (rule.Component == "ThornsOfDeath")
            for (var i = 0; i < m07sThornsTethers.Count; ++i)
                yield return (m07sThornsTethers[i].Source.Actor.Position, m07sThornsTethers[i].Player.Actor.Position, false);
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M07SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BrutalSmash":
                foreach (var p in DtSavSharedTbImportantPlayers(m07sSmashState)) yield return p;
                break;
            case "SinisterSeedsSpread":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m07sSinisterSpreads)) yield return p;
                break;
            case "StrangeSeeds":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m07sStrangeSpreads)) yield return p;
                break;
            case "KillerSeeds":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m07sKillerStacks, [])) yield return p;
                break;
            case "TendrilsOfTerrorBait":
                for (var i = 0; i < m07sTendrilBaits.Count; ++i)
                {
                    var t = m07sTendrilBaits[i].Target;
                    if (!ReferenceEquals(t, viewer) && !t.Destroyed && !t.Actor.Dead)
                        yield return (t, false, true);
                }
                break;
            case "Impact":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m07sImpactStacks, [])) yield return p;
                break;
            case "PulpSmash":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m07sPulpStacks, [])) yield return p;
                break;
            case "TheUnpotted":
                for (var i = 0; i < m07sUnpottedBaits.Count; ++i)
                {
                    var t = m07sUnpottedBaits[i].Target;
                    if (!ReferenceEquals(t, viewer) && !t.Destroyed && !t.Actor.Dead)
                        yield return (t, false, true);
                }
                break;
            case "ElectrogeneticForce":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m07sElectroSpreads)) yield return p;
                break;
            case "AbominableBlink":
                for (var i = 0; i < m07sBlinkBaits.Count; ++i)
                {
                    var t = m07sBlinkBaits[i].Target;
                    if (!ReferenceEquals(t, viewer) && !t.Destroyed && !t.Actor.Dead)
                        yield return (t, false, true);
                }
                break;
        }
    }
}
