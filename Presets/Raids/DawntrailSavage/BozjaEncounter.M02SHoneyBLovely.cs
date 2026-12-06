using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate M02SStingCone = new FanTemplate(50f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M02SStageOut = new CircleTemplate(7f);
    private static readonly GeometryTemplate M02SStageIn = new DonutTemplate(7f, 30f);
    private static readonly GeometryTemplate M02SStageCross = new DungeonCrossTemplate(30f, 7f);
    private static readonly GeometryTemplate M02SStageCone = new FanTemplate(30f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M02SSweetheartCapsule = new BozjaCapsuleTemplate(1f, 3f);
    private static readonly GeometryTemplate M02SSweetheartCircle = new CircleTemplate(1f);
    private static readonly GeometryTemplate M02SPoisonStingCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate M02SPoisonVoidzone = new CircleTemplate(6f);
    private static readonly float[] M02SCardinals = [-90.004f * MathConstants.DegToRad, -0.003f * MathConstants.DegToRad, 180f * MathConstants.DegToRad, 89.999f * MathConstants.DegToRad];
    private static readonly float[] M02SIntercardinals = [-45.003f * MathConstants.DegToRad, 44.998f * MathConstants.DegToRad, 134.999f * MathConstants.DegToRad, -135.005f * MathConstants.DegToRad];

    // StingingSlash / KillerSting
    private readonly List<EwExBait> m02sStingBaits = [];
    internal int m02sStingCasts;
    internal readonly DtSavSharedTbState m02sKillerSting = new();

    // DropSplashOfVenom
    private int m02sVenomNext; // 0 None, 1 Pairs, 2 Spread
    internal readonly List<EwExStackEntry> m02sVenomStacks = [];
    internal readonly List<EwExSpreadEntry> m02sVenomSpreads = [];

    // CastCounters / SimpleAOEs
    internal int m02sBeelineCasts;
    internal int m02sTwistCasts;
    internal int m02sBeelineBeatCasts;
    internal int m02sTwistBeatCasts;
    internal int m02sBeat1Casts;
    internal int m02sBeat2Casts;
    internal int m02sBeat3Casts;
    internal int m02sLoveseekerCasts;

    // StageCombo
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> m02sStageAoes = [];
    internal int m02sStageCasts;

    // HoneyBLiveHearts / Fracture / Heartsore / Sweethearts / Heartsick
    private readonly int[] m02sHearts = new int[64];
    internal readonly List<DtSavTower> m02sFractureTowers = [];
    internal int m02sFractureCasts;
    private ulong m02sFracture2Spreads;
    private ulong m02sFracture3Defamations;
    private readonly List<EwExSpreadEntry> m02sHeartsoreSpreads = [];
    internal int m02sHeartsoreFinished;
    private readonly List<BozjaActor> m02sSweethearts = [];
    internal readonly List<EwExStackEntry> m02sHeartsickStacks = [];
    private bool m02sHeartsickRoles;
    internal int m02sHeartsickFinished;

    // AlarmPheromones / PoisonSting / BeeSting / Beat3BigBurst / RottenHeart
    internal readonly List<BozjaCast> m02sBlindingBaits = [];
    internal int m02sBlindingBaitCasts;
    private readonly List<EwExBait> m02sPoisonBaits = [];
    internal int m02sPoisonCasts;
    private readonly List<EwExStackEntry> m02sBeeStacks = [];
    internal int m02sBeeFinished;
    private readonly int[] m02sBurstOrder = new int[64];
    private readonly DateTime[] m02sBurstActs = new DateTime[2];
    private readonly List<EwExSpreadEntry> m02sBurstSpreads = [];
    internal int m02sBurstCasts;
    internal int m02sRottenHeartCasts;
    private int m02sRottenNumRaidwides;
    private readonly int[] m02sRottenOrders = new int[64];
    internal int m02sRottenBurstCasts;

    private void ClearM02S()
    {
        m02sStingBaits.Clear();
        m02sStingCasts = 0;
        m02sKillerSting.Clear();
        m02sVenomNext = 0;
        m02sVenomStacks.Clear();
        m02sVenomSpreads.Clear();
        m02sBeelineCasts = 0;
        m02sTwistCasts = 0;
        m02sBeelineBeatCasts = 0;
        m02sTwistBeatCasts = 0;
        m02sBeat1Casts = 0;
        m02sBeat2Casts = 0;
        m02sBeat3Casts = 0;
        m02sLoveseekerCasts = 0;
        m02sStageAoes.Clear();
        m02sStageCasts = 0;
        Array.Clear(m02sHearts);
        m02sFractureTowers.Clear();
        m02sFractureCasts = 0;
        m02sFracture2Spreads = 0;
        m02sFracture3Defamations = 0;
        m02sHeartsoreSpreads.Clear();
        m02sHeartsoreFinished = 0;
        m02sSweethearts.Clear();
        m02sHeartsickStacks.Clear();
        m02sHeartsickRoles = false;
        m02sHeartsickFinished = 0;
        m02sBlindingBaits.Clear();
        m02sBlindingBaitCasts = 0;
        m02sPoisonBaits.Clear();
        m02sPoisonCasts = 0;
        m02sBeeStacks.Clear();
        m02sBeeFinished = 0;
        Array.Clear(m02sBurstOrder);
        Array.Clear(m02sBurstActs);
        m02sBurstSpreads.Clear();
        m02sBurstCasts = 0;
        m02sRottenHeartCasts = 0;
        m02sRottenNumRaidwides = 0;
        Array.Clear(m02sRottenOrders);
        m02sRottenBurstCasts = 0;
    }

    private void ClearM02SRule(string name)
    {
        switch (name)
        {
            case "StingingSlash":
                m02sStingBaits.Clear();
                m02sStingCasts = 0;
                break;
            case "KillerSting":
                m02sKillerSting.Clear();
                break;
            case "DropSplashOfVenom":
                m02sVenomNext = 0;
                m02sVenomStacks.Clear();
                m02sVenomSpreads.Clear();
                break;
            case "HoneyBeeline": m02sBeelineCasts = 0; break;
            case "TemptingTwist": m02sTwistCasts = 0; break;
            case "HoneyBeelineBeat": m02sBeelineBeatCasts = 0; break;
            case "TemptingTwistBeat": m02sTwistBeatCasts = 0; break;
            case "HoneyBLiveBeat1": m02sBeat1Casts = 0; break;
            case "HoneyBLiveBeat2": m02sBeat2Casts = 0; break;
            case "HoneyBLiveBeat3": m02sBeat3Casts = 0; break;
            case "Loveseeker": m02sLoveseekerCasts = 0; break;
            case "StageCombo":
                m02sStageAoes.Clear();
                m02sStageCasts = 0;
                break;
            case "HoneyBLiveHearts":
                Array.Clear(m02sHearts);
                break;
            case "Fracture1":
            case "Fracture2":
            case "Fracture3":
                m02sFractureTowers.Clear();
                m02sFractureCasts = 0;
                m02sFracture2Spreads = 0;
                m02sFracture3Defamations = 0;
                break;
            case "Heartsore":
                m02sHeartsoreSpreads.Clear();
                m02sHeartsoreFinished = 0;
                break;
            case "SweetheartsS":
                m02sSweethearts.Clear();
                break;
            case "Heartsick1":
            case "Heartsick2":
                m02sHeartsickStacks.Clear();
                m02sHeartsickRoles = false;
                m02sHeartsickFinished = 0;
                break;
            case "BlindingLoveBait":
                m02sBlindingBaits.Clear();
                m02sBlindingBaitCasts = 0;
                break;
            case "PoisonStingBait":
                m02sPoisonBaits.Clear();
                m02sPoisonCasts = 0;
                break;
            case "BeeSting":
                m02sBeeStacks.Clear();
                m02sBeeFinished = 0;
                break;
            case "HoneyBLiveBeat3BigBurst":
                Array.Clear(m02sBurstOrder);
                Array.Clear(m02sBurstActs);
                m02sBurstSpreads.Clear();
                m02sBurstCasts = 0;
                break;
            case "RottenHeart":
                m02sRottenHeartCasts = 0;
                break;
            case "RottenHeartBigBurst":
                m02sRottenNumRaidwides = 0;
                Array.Clear(m02sRottenOrders);
                m02sRottenBurstCasts = 0;
                break;
        }
    }

    private void ReplayM02SRule(BozjaRule rule)
    {
        if (rule.Component == "Fracture3")
        {
            var order = m02sBurstCasts == 0 ? 1 : 2;
            ulong mask = 0;
            foreach (var (slot, _) in SbExLivingParty(true))
                if (slot is >= 0 and < 64 && m02sBurstOrder[slot] == order)
                    mask |= 1UL << slot;
            m02sFracture3Defamations = mask;
        }
        if (rule.Component is "Heartsick1" or "Heartsick2")
            m02sHeartsickRoles = rule.Component == "Heartsick2";
        if (rule.Component == "StageCombo" && Primary != null && Primary.Cast is { ActionId: 37292u or 37293u } sc)
            StartM02S(Primary, rule, sc);
    }

    private static int M02SNumHearts(uint sid) => sid switch
    {
        3922u => 0, 3923u => 1, 3924u => 2, 3925u => 3, 3926u => 4, _ => -1,
    };

    private void UpdateM02S()
    {
        if (DtSavHas("Fracture1") || DtSavHas("Fracture2") || DtSavHas("Fracture3"))
        {
            ulong forbidden = 0;
            if (DtSavHas("Fracture1"))
            {
                for (var i = 0; i < 64; ++i)
                    if (m02sHearts[i] == 3) forbidden |= 1UL << i;
            }
            else if (DtSavHas("Fracture2"))
            {
                forbidden = m02sFracture2Spreads;
                for (var i = 0; i < 64; ++i)
                    if (m02sHearts[i] > 1) forbidden |= 1UL << i;
            }
            else
            {
                forbidden = m02sFracture3Defamations;
            }
            for (var i = 0; i < m02sFractureTowers.Count; ++i)
                m02sFractureTowers[i] = m02sFractureTowers[i] with { ForbiddenMask = forbidden };
        }

        if (DtSavHas("Heartsick1") || DtSavHas("Heartsick2"))
        {
            var roles = DtSavHas("Heartsick2");
            for (var s = 0; s < m02sHeartsickStacks.Count; ++s)
            {
                var st = m02sHeartsickStacks[s];
                var tSup = EwExSupport(st.Target);
                ulong fMask = 0;
                for (var i = 0; i < 8; ++i)
                {
                    var p = Party.FirstOrDefault(m => m.Slot == i) is { } pm ? Actors.GetValueOrDefault(pm.EntityId) : null;
                    var forbid = roles
                        ? (m02sHearts[i] > 0 || tSup != (p != null && EwExSupport(p)))
                        : m02sHearts[i] == 3;
                    if (forbid) fMask |= 1UL << i;
                }
                m02sHeartsickStacks[s] = st with { ForbiddenMask = fMask };
            }
        }
    }

    private void M02SActorCreated(BozjaActor actor)
    {
        if (DtSavHas("SweetheartsS") && actor.Actor.Oid == 0x422Fu)
        {
            // Timeline 0x11D3 activates Sweetheart; kept in M02SActionTimeline too
        }
    }

    private void M02SActionTimeline(BozjaActor actor, ushort id)
    {
        if (DtSavHas("SweetheartsS") && actor.Actor.Oid == 0x422Fu && id == 0x11D3)
        {
            if (!m02sSweethearts.Contains(actor))
                m02sSweethearts.Add(actor);
        }
    }

    private void M02SActorDestroyed(BozjaActor actor)
    {
        if (DtSavHas("SweetheartsS") && actor.Actor.Oid == 0x422Fu)
            m02sSweethearts.Remove(actor);
    }

    private void M02SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (onlyRule == null || onlyRule.Component == "HoneyBLiveHearts")
        {
            var h = M02SNumHearts(status.Id);
            if (h >= 0 && DtSavHas("HoneyBLiveHearts") && ViewerSlot(actor) is >= 0 and < 64 and var slot)
            {
                if (gain) m02sHearts[slot] = h;
                else if (m02sHearts[slot] == h) m02sHearts[slot] = 0;
            }
        }
        if (gain && (onlyRule == null || onlyRule.Component == "HoneyBLiveBeat3BigBurst")
            && status.Id == 3934u && DtSavHas("HoneyBLiveBeat3BigBurst") && ViewerSlot(actor) is >= 0 and < 64 and var bSlot)
        {
            var order = (status.ExpiresAt - Now).TotalSeconds > 30d ? 1 : 0;
            m02sBurstActs[order] = status.ExpiresAt;
            m02sBurstOrder[bSlot] = order + 1;
        }
        if (gain && (onlyRule == null || onlyRule.Component == "RottenHeartBigBurst")
            && status.Id is 3932u or 3933u && DtSavHas("RottenHeartBigBurst") && ViewerSlot(actor) is >= 0 and < 64 and var rSlot)
        {
            m02sRottenOrders[rSlot] = (status.ExpiresAt - Now).TotalSeconds switch
            {
                < 15d => 1,
                < 30d => 2,
                < 45d => 3,
                _ => 4,
            };
        }
    }

    private void M02SIcon(BozjaActor actor, uint icon)
    {
        if (DtSavHas("StingingSlash") && icon == 471u && Primary != null)
            m02sStingBaits.Add(new(Primary, actor, M02SStingCone, Now.AddSeconds(5.1d)));
        if (DtSavHas("KillerSting") && icon == 259u && Primary != null)
        {
            m02sKillerSting.Source = Primary;
            m02sKillerSting.Target = actor;
            m02sKillerSting.Activation = Now.AddSeconds(5.1d);
        }
        if (DtSavHas("Fracture2") && icon == 515u && ViewerSlot(actor) is >= 0 and < 64 and var fs)
            m02sFracture2Spreads |= 1UL << fs;
        if (DtSavHas("Heartsore") && icon == 515u)
            m02sHeartsoreSpreads.Add(new(actor, 6f, Now.AddSeconds(7.1f)));
        if ((DtSavHas("Heartsick1") || DtSavHas("Heartsick2")) && icon == 517u)
        {
            var roles = DtSavHas("Heartsick2");
            m02sHeartsickRoles = roles;
            var size = roles ? 2 : 4;
            m02sHeartsickStacks.Add(new(actor, 6f, Now.AddSeconds(7f), size, size, 0));
        }
    }

    private bool StartM02S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DropSplashOfVenom":
                if (spell.ActionId is 37252u or 39688u) m02sVenomNext = 2;
                else if (spell.ActionId is 37253u or 39689u) m02sVenomNext = 1;
                break;

            case "StageCombo":
                var (first, last, firstRotDeg) = spell.ActionId switch
                {
                    37292u => (M02SStageIn, M02SStageOut, 0f),
                    37293u => (M02SStageOut, M02SStageIn, 45f),
                    _ => (null, null, 0f),
                };
                if (first != null && last != null)
                {
                    var firstAct = DtSavCastFinish(actor, 1.2d);
                    var crossAct = DtSavCastFinish(actor, 4.2d);
                    var lastAct = DtSavCastFinish(actor, 7.5d);
                    var fr = firstRotDeg * MathConstants.DegToRad;
                    m02sStageAoes.Add((first, Center, 180f * MathConstants.DegToRad, firstAct));
                    for (var i = 0; i < 4; ++i)
                        m02sStageAoes.Add((M02SStageCone, Center, fr + M02SCardinals[i], firstAct));
                    m02sStageAoes.Add((M02SStageCross, Center, 180f * MathConstants.DegToRad, crossAct));
                    m02sStageAoes.Add((last, Center, 180f * MathConstants.DegToRad, lastAct));
                    for (var i = 0; i < 4; ++i)
                        m02sStageAoes.Add((M02SStageCone, Center, fr + M02SIntercardinals[i], lastAct));
                }
                break;

            case "Fracture1" or "Fracture2" or "Fracture3" when spell.ActionId == 37283u:
                m02sFractureTowers.Add(new(spell.Location, 4f, 1, 1, 0, DtSavCastFinish(actor)));
                break;

            case "HoneyBLiveBeat3BigBurst" when spell.ActionId == 37283u && m02sBurstSpreads.Count == 0:
                var order = m02sBurstCasts == 0 ? 1 : 2;
                var act = m02sBurstActs[order - 1];
                foreach (var (slot, a) in SbExLivingParty(true))
                    if (slot is >= 0 and < 64 && m02sBurstOrder[slot] == order)
                        m02sBurstSpreads.Add(new(a, 14f, act));
                break;

            case "BlindingLoveBait" when spell.ActionId == 39629u:
                m02sBlindingBaits.Add(SbExMakeCast(rule, actor, new RayRectangleTemplate(-4f, 4f, 50f),
                    spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                break;

            case "PoisonStingBait" when spell.ActionId == 37267u && Actors.GetValueOrDefault(spell.TargetId) is { } pt:
                m02sPoisonBaits.Add(new(actor, pt, M02SPoisonStingCircle, DtSavCastFinish(actor)));
                break;

            case "BeeSting" when spell.ActionId == 37289u && Actors.GetValueOrDefault(spell.TargetId) is { } bt:
                m02sBeeStacks.Add(new(bt, 6f, DtSavCastFinish(actor), 4, 4, 0));
                break;
        }
        return true;
    }

    private bool FinishM02S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Fracture1" or "Fracture2" or "Fracture3" when spell.ActionId == 37283u:
                if (m02sFractureTowers.Count != 0) m02sFractureTowers.RemoveAt(0);
                break;
            case "BlindingLoveBait" when spell.ActionId == 39629u:
                m02sBlindingBaits.RemoveAll(c => ReferenceEquals(c.Source, actor));
                break;
            case "PoisonStingBait" when spell.ActionId == 37267u:
                m02sPoisonBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
                break;
            case "BeeSting" when spell.ActionId == 37289u:
                var bi = m02sBeeStacks.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (bi >= 0) { ++m02sBeeFinished; m02sBeeStacks.RemoveAt(bi); }
                break;
        }
        return true;
    }

    private void M02SEffect(BozjaActor caster, uint action, ulong mainTarget)
    {
        if (DtSavHas("StingingSlash") && action == 37277u)
        {
            m02sStingBaits.Clear();
            ++m02sStingCasts;
        }
        if (DtSavHas("KillerSting") && action == 37278u)
        {
            ++m02sKillerSting.NumCasts;
            m02sKillerSting.Source = null;
            m02sKillerSting.Target = null;
        }
        if (DtSavHas("DropSplashOfVenom"))
        {
            if (action is 39626u or 39625u or 39697u or 39696u)
            {
                if (m02sVenomNext == 1)
                {
                    var act = Now.AddSeconds(4.5f);
                    foreach (var (_, a) in SbExLivingParty(true))
                        if (EwExSupport(a))
                            m02sVenomStacks.Add(new(a, 6f, act, 2, 2, 0));
                }
                else if (m02sVenomNext == 2)
                {
                    var act = Now.AddSeconds(4.5f);
                    foreach (var (_, a) in SbExLivingParty(true))
                        m02sVenomSpreads.Add(new(a, 6f, act));
                }
            }
            else if (action is 37257u or 37258u or 39694u or 39695u)
            {
                m02sVenomSpreads.Clear();
                m02sVenomStacks.Clear();
                m02sVenomNext = 0;
            }
        }
        if (DtSavHas("HoneyBeeline") && action == 39625u) ++m02sBeelineCasts;
        if (DtSavHas("TemptingTwist") && action == 39626u) ++m02sTwistCasts;
        if (DtSavHas("HoneyBeelineBeat") && action == 39696u) ++m02sBeelineBeatCasts;
        if (DtSavHas("TemptingTwistBeat") && action == 39697u) ++m02sTwistBeatCasts;
        if (DtSavHas("Loveseeker") && action == 39806u) ++m02sLoveseekerCasts;
        if ((DtSavHas("Fracture1") || DtSavHas("Fracture2") || DtSavHas("Fracture3")) && action == 37283u) ++m02sFractureCasts;
        if (DtSavHas("BlindingLoveBait") && action == 39629u) ++m02sBlindingBaitCasts;
        if (DtSavHas("PoisonStingBait") && action == 37267u) ++m02sPoisonCasts;
        if (DtSavHas("HoneyBLiveBeat1") && action == 39551u) ++m02sBeat1Casts;
        if (DtSavHas("HoneyBLiveBeat2") && action == 39975u) ++m02sBeat2Casts;
        if (DtSavHas("HoneyBLiveBeat3") && action == 39976u) ++m02sBeat3Casts;

        if (DtSavHas("StageCombo") && action is 37297u or 37298u or 37299u or 37300u)
        {
            var shape = action switch
            {
                37297u => M02SStageOut,
                37298u => M02SStageCross,
                37299u => M02SStageCone,
                _ => M02SStageIn,
            };
            ++m02sStageCasts;
            if (m02sStageAoes.Count > 0)
            {
                var firstAct = m02sStageAoes[0].Activation;
                m02sStageAoes.RemoveAll(a => ReferenceEquals(a.Shape, shape) && a.Activation == firstAct
                    && MathF.Abs(NormalizeAngle(a.Rotation - caster.Actor.Rotation)) < 0.1f);
            }
        }

        if (DtSavHas("Heartsore") && action == 37281u)
        {
            var idx = m02sHeartsoreSpreads.FindIndex(s => s.Target.Actor.Id == mainTarget);
            if (idx >= 0) { ++m02sHeartsoreFinished; m02sHeartsoreSpreads.RemoveAt(idx); }
        }
        if (DtSavHas("SweetheartsS") && action == 37285u)
            m02sSweethearts.Remove(caster);
        if ((DtSavHas("Heartsick1") || DtSavHas("Heartsick2")) && action == 37280u)
        {
            var idx = m02sHeartsickStacks.FindIndex(s => s.Target.Actor.Id == mainTarget);
            if (idx >= 0) { ++m02sHeartsickFinished; m02sHeartsickStacks.RemoveAt(idx); }
        }
        if (DtSavHas("HoneyBLiveBeat3BigBurst") && action == 37302u)
        {
            ++m02sBurstCasts;
            m02sBurstSpreads.Clear();
        }
        if (DtSavHas("RottenHeart") && action == 37330u)
            ++m02sRottenHeartCasts;
        if (DtSavHas("RottenHeartBigBurst"))
        {
            if (action == 37291u) ++m02sRottenBurstCasts;
            else if (action == 37251u) ++m02sRottenNumRaidwides;
        }
    }

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> M02SStageActive()
    {
        if (m02sStageAoes.Count == 0) yield break;
        var deadline = m02sStageAoes[0].Activation.AddSeconds(1d);
        for (var i = 0; i < m02sStageAoes.Count; ++i)
        {
            var a = m02sStageAoes[i];
            if (a.Activation >= deadline) break;
            yield return a;
        }
    }

    private BozjaActor? M02SRottenPartner(int slot)
    {
        if (slot < 0 || slot >= 64) return null;
        var order = m02sRottenOrders[slot];
        if (order == 0) return null;
        for (var i = 0; i < 8; ++i)
            if (i != slot && m02sRottenOrders[i] == order)
                return Party.FirstOrDefault(m => m.Slot == i) is { } pm ? Actors.GetValueOrDefault(pm.EntityId) : null;
        return null;
    }

    private IEnumerable<BozjaAoe> M02SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "StingingSlash":
                foreach (var a in EwExBaitVisible(viewer, rule, m02sStingBaits, false, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "KillerSting":
                foreach (var a in DtSavSharedTbVisible(viewer, rule, m02sKillerSting, 6f))
                    yield return a;
                break;
            case "StageCombo" when Primary != null:
                foreach (var a in M02SStageActive())
                    yield return new(SbExMakeCast(rule, Primary, a.Shape, a.Origin, a.Rotation, a.Activation), false);
                break;
            case "Fracture1" or "Fracture2" or "Fracture3":
                foreach (var a in DtSavTowerVisible(viewer, rule, m02sFractureTowers))
                    yield return a;
                break;
            case "SweetheartsS":
                foreach (var h in m02sSweethearts)
                    yield return new(SbExMakeCast(rule, h, M02SSweetheartCapsule, h.Actor.Position, h.Actor.Rotation, default), false);
                break;
            case "BlindingLoveBait":
                for (var i = 0; i < m02sBlindingBaits.Count; ++i)
                    yield return new(m02sBlindingBaits[i], m02sBlindingBaits.Count > 2 && i < 2);
                break;
            case "PoisonStingBait":
                foreach (var a in EwExBaitVisible(viewer, rule, m02sPoisonBaits, true, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "PoisonStingVoidzone":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x1EBAA1u && a.Actor.EventState != 7)
                        yield return new(SbExMakeCast(rule, a, M02SPoisonVoidzone, a.Actor.Position, 0f, default), false);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M02SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "StingingSlash":
                foreach (var o in EwExBaitOutlines(viewer, rule, m02sStingBaits, false, false)) yield return o;
                break;
            case "KillerSting":
                foreach (var o in DtSavSharedTbOutlines(viewer, rule, m02sKillerSting, 6f)) yield return o;
                break;
            case "DropSplashOfVenom":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m02sVenomStacks, m02sVenomSpreads)) yield return o;
                break;
            case "Fracture1" or "Fracture2" or "Fracture3":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m02sFractureTowers)) yield return o;
                break;
            case "Heartsore":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m02sHeartsoreSpreads)) yield return o;
                break;
            case "Heartsick1" or "Heartsick2":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m02sHeartsickStacks, [])) yield return o;
                break;
            case "PoisonStingBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, m02sPoisonBaits, true, false)) yield return o;
                break;
            case "BeeSting":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m02sBeeStacks, [])) yield return o;
                break;
            case "HoneyBLiveBeat3BigBurst":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m02sBurstSpreads)) yield return o;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M02SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "RottenHeartBigBurst")
        {
            var slot = ViewerSlot(viewer);
            if (slot is >= 0 and < 64 && m02sRottenOrders[slot] > m02sRottenBurstCasts && M02SRottenPartner(slot) is { } partner)
                yield return (viewer.Actor.Position, partner.Actor.Position, m02sRottenOrders[slot] != m02sRottenNumRaidwides + 1);
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M02SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "KillerSting":
                foreach (var p in DtSavSharedTbImportantPlayers(m02sKillerSting)) yield return p;
                break;
            case "DropSplashOfVenom":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m02sVenomStacks, m02sVenomSpreads)) yield return p;
                break;
            case "Heartsore":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m02sHeartsoreSpreads)) yield return p;
                break;
            case "Heartsick1" or "Heartsick2":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m02sHeartsickStacks, [])) yield return p;
                break;
            case "BeeSting":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m02sBeeStacks, [])) yield return p;
                break;
            case "HoneyBLiveBeat3BigBurst":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m02sBurstSpreads)) yield return p;
                break;
            case "RottenHeartBigBurst":
                var vSlot = ViewerSlot(viewer);
                if (vSlot is >= 0 and < 64 && m02sRottenOrders[vSlot] != 0)
                    foreach (var (s, a) in SbExLivingParty())
                        if (s is >= 0 and < 64 && m02sRottenOrders[s] == m02sRottenOrders[vSlot])
                            yield return (a, true, false);
                break;
        }
    }

    private IEnumerable<string> M02SGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "DropSplashOfVenom" && m02sVenomNext != 0)
            yield return m02sVenomNext == 1 ? "Pairs" : "Spread";
    }

    private IEnumerable<BozjaHint> M02SHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "StingingSlash":
                foreach (var h in EwExBaitHints(viewer, m02sStingBaits, false, 0)) yield return h;
                break;
            case "KillerSting":
                foreach (var h in DtSavSharedTbHints(viewer, m02sKillerSting, 6f)) yield return h;
                break;
            case "DropSplashOfVenom":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m02sVenomStacks, m02sVenomSpreads)) yield return h;
                break;
            case "Fracture1" or "Fracture2" or "Fracture3":
                foreach (var h in DtSavTowerHints(viewer, m02sFractureTowers)) yield return h;
                break;
            case "Heartsore":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m02sHeartsoreSpreads)) yield return h;
                break;
            case "Heartsick1" or "Heartsick2":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m02sHeartsickStacks, [])) yield return h;
                break;
            case "PoisonStingBait":
                foreach (var h in EwExBaitHints(viewer, m02sPoisonBaits, true, 0)) yield return h;
                break;
            case "BeeSting":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m02sBeeStacks, [])) yield return h;
                break;
            case "HoneyBLiveBeat3BigBurst":
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and < 64 && m02sBurstOrder[slot] != 0)
                    yield return new($"Order: {m02sBurstOrder[slot]}", false);
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m02sBurstSpreads)) yield return h;
                break;
            case "RottenHeartBigBurst":
                var rSlot = ViewerSlot(viewer);
                if (rSlot is >= 0 and < 64 && m02sRottenOrders[rSlot] > m02sRottenBurstCasts)
                    yield return new($"Order: {m02sRottenOrders[rSlot]}", m02sRottenOrders[rSlot] == m02sRottenNumRaidwides + 1);
                break;
        }
    }

    private IEnumerable<BozjaZone> M02SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "StingingSlash":
                foreach (var z in EwExBaitNavigation(viewer, rule, m02sStingBaits, false)) yield return z;
                break;
            case "KillerSting":
                foreach (var z in DtSavSharedTbNavigation(viewer, rule, m02sKillerSting, 6f, "m02s/killersting")) yield return z;
                break;
            case "DropSplashOfVenom":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m02sVenomStacks, m02sVenomSpreads)) yield return z;
                break;
            case "StageCombo":
                var sidx = 0;
                foreach (var a in M02SStageActive())
                    yield return new($"m02s/stage/{sidx++}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                break;
            case "Fracture1" or "Fracture2" or "Fracture3":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m02sFractureTowers, "m02s/fracture")) yield return z;
                break;
            case "Heartsore":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m02sHeartsoreSpreads)) yield return z;
                break;
            case "SweetheartsS" when m02sSweethearts.Count != 0 && Primary != null:
                var future = new BozjaZone[m02sSweethearts.Count];
                var imminent = new BozjaZone[m02sSweethearts.Count + 1];
                for (var i = 0; i < m02sSweethearts.Count; ++i)
                {
                    var h = m02sSweethearts[i];
                    future[i] = new("", "", default, M02SSweetheartCapsule, h.Actor.Position, h.Actor.Rotation);
                    imminent[i] = new("", "", default, M02SSweetheartCircle, h.Actor.Position, 0f);
                }
                imminent[m02sSweethearts.Count] = new("", "", default, new CircleTemplate(Primary.Actor.HitboxRadius), Center, 0f);
                yield return new("m02s/hearts/future", rule.Component, Now.AddSeconds(1.5d), new MokoUnionTemplate(future), default, 0f);
                yield return new("m02s/hearts/imminent", rule.Component, default, new MokoUnionTemplate(imminent), default, 0f);
                break;
            case "Heartsick1" or "Heartsick2":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m02sHeartsickStacks, [])) yield return z;
                break;
            case "BlindingLoveBait":
                for (var i = 0; i < m02sBlindingBaits.Count; ++i)
                {
                    var b = m02sBlindingBaits[i];
                    yield return new($"m02s/blinding/{i}", rule.Component, b.Activation, b.Shape, b.Origin, b.Rotation);
                }
                break;
            case "PoisonStingBait":
                foreach (var z in EwExBaitNavigation(viewer, rule, m02sPoisonBaits, true)) yield return z;
                break;
            case "PoisonStingVoidzone":
                var vidx = 0;
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x1EBAA1u && a.Actor.EventState != 7)
                        yield return new($"m02s/void/{vidx++}", rule.Component, default, M02SPoisonVoidzone, a.Actor.Position, 0f, Obstacle: true);
                break;
            case "BeeSting":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m02sBeeStacks, [])) yield return z;
                break;
            case "HoneyBLiveBeat3BigBurst":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m02sBurstSpreads)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> M02SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "StingingSlash":
                foreach (var d in EwExBaitDamage(m02sStingBaits, false, "Tankbuster")) yield return d;
                break;
            case "KillerSting":
                foreach (var d in DtSavSharedTbDamage(m02sKillerSting)) yield return d;
                break;
            case "DropSplashOfVenom":
                foreach (var d in EwExUniformStackSpreadDamage(m02sVenomStacks, m02sVenomSpreads)) yield return d;
                break;
            case "Fracture1" or "Fracture2" or "Fracture3":
                foreach (var d in DtSavTowerDamage(m02sFractureTowers)) yield return d;
                break;
            case "Heartsore":
                foreach (var d in EwExUniformStackSpreadDamage([], m02sHeartsoreSpreads)) yield return d;
                break;
            case "Heartsick1" or "Heartsick2":
                foreach (var d in EwExUniformStackSpreadDamage(m02sHeartsickStacks, [])) yield return d;
                break;
            case "PoisonStingBait":
                foreach (var d in EwExBaitDamage(m02sPoisonBaits, false, "Raidwide")) yield return d;
                break;
            case "HoneyBLiveBeat3BigBurst":
                foreach (var d in EwExUniformStackSpreadDamage([], m02sBurstSpreads)) yield return d;
                break;
        }
    }
}
