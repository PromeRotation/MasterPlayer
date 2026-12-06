using System.Numerics;
using System.Text;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate M05SDeepCutCone = new FanTemplate(60f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M05SSnapTwistRect = RayRectangleTemplate.Symmetric(40f, 20f);
    private static readonly GeometryTemplate M05SFlipCone = new FanTemplate(60f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M05SFlipRect = RayRectangleTemplate.Symmetric(8f, 50f);
    private static readonly GeometryTemplate M05SFunkyTile = new RectangleTemplate(5f, 5f);
    private static readonly GeometryTemplate M05SCircle7 = new CircleTemplate(7f);
    private static readonly GeometryTemplate M05SDonut5 = new DonutTemplate(5f, 40f);
    private static readonly GeometryTemplate M05SGetDownBaitCone = new FanTemplate(40f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M05SLetsDanceRect = RayRectangleTemplate.Symmetric(50f, 25f);
    private static readonly GeometryTemplate M05SWaveFull = RayRectangleTemplate.Symmetric(5f, 40f);
    private static readonly GeometryTemplate M05SWaveMid = RayRectangleTemplate.Symmetric(5f, 20f);
    private static readonly GeometryTemplate M05SWaveShort = RayRectangleTemplate.Symmetric(5f, 15f);
    private static readonly GeometryTemplate M05SBackUpCone = new FanTemplate(60f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M05SHustleCone = new FanTemplate(50f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M05SWavePartnerCircle = new CircleTemplate(2f);

    private static readonly float[] M05SCardinals =
        [-90.004f * MathConstants.DegToRad, -0.003f * MathConstants.DegToRad, 180f * MathConstants.DegToRad, 89.999f * MathConstants.DegToRad];

    private static readonly Vector3[] M05SSpotlight1Set1 =
    [
        new(87.48f, 0f, 112.474f), new(107.5f, 0f, 102.495f), new(92.485f, 0f, 97.49f), new(112.474f, 0f, 87.48f),
        new(102.495f, 0f, 92.485f), new(87.48f, 0f, 87.48f), new(97.49f, 0f, 107.5f), new(112.474f, 0f, 112.474f),
    ];

    private static readonly Vector3[] M05SSpotlight1Set2 =
    [
        new(87.48f, 0f, 112.474f), new(97.49f, 0f, 92.49f), new(112.474f, 0f, 87.48f), new(102.495f, 0f, 107.5f),
        new(107.5f, 0f, 97.49f), new(112.474f, 0f, 112.474f), new(87.48f, 0f, 87.48f), new(92.485f, 0f, 102.495f),
    ];

    private static readonly Vector3[] M05SSpotlight2Set1 =
    [
        new(84.977f, 0f, 84.977f), new(114.977f, 0f, 84.977f), new(84.977f, 0f, 114.977f), new(114.977f, 0f, 114.977f),
    ];

    private static readonly Vector3[] M05SSpotlight2Set2 =
    [
        new(84.977f, 0f, 99.992f), new(99.992f, 0f, 84.977f), new(99.992f, 0f, 114.977f), new(114.977f, 0f, 99.992f),
    ];

    // DeepCut / SnapTwist / FlipToABSide
    internal readonly List<EwExBait> m05sDeepCutBaits = [];
    internal int m05sDeepCutCasts;
    private readonly List<BozjaCast> m05sSnapTwistAoes = [];
    internal int m05sSnapTwistCasts;
    internal BozjaActor? m05sFlipSource;
    private bool m05sFlipLightParty;
    private bool m05sFlipActive;
    private DateTime m05sFlipActivation;
    internal int m05sFlipCasts;
    private readonly List<EwExBait> m05sFlipBaits = [];

    // FunkyFloor / Spotlights
    private readonly List<BozjaCast> m05sFunkyTiles = [];
    private bool? m05sFunkyActiveSet;
    internal int m05sFunkyFloorCasts;
    private readonly int[] m05sSpotlightOrders = new int[64];
    private bool? m05sSpotlightPattern200010;
    private bool? m05sSpotlightSet;
    internal int m05sSpotlightFinished;
    private readonly List<DtSavTower> m05sSpotlights = [];

    // InsideOutOutsideIn / GetDown / LetsDance / Wavelength
    internal readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> m05sInOutAoes = [];
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> m05sGetDownOutInAoes = [];
    internal int m05sGetDownOutInCasts;
    internal bool m05sGetDownFirst = true;
    private readonly List<EwExBait> m05sGetDownBaits = [];
    internal int m05sGetDownBaitCasts;
    internal int m05sGetDownConeCasts;
    private readonly List<BozjaCast> m05sLetsDanceAoes = [];
    internal int m05sLetsDanceCasts;
    private readonly List<BozjaCast> m05sLetsDanceRemixAoes = [];
    internal int m05sLetsDanceRemixCasts;
    private readonly (int Order, BozjaActor Actor, DateTime Expiration)[] m05sWavelengthSlots = new (int, BozjaActor, DateTime)[8];
    private int m05sWavelengthBaitCasts;
    private DateTime m05sWavelengthFirstAct;

    // RideTheWaves / Beats / BackUpDance / DoTheHustle
    internal readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> m05sWaveAoes = [];
    internal int m05sWaveCasts;
    internal readonly List<EwExStackEntry> m05sQuarterStacks = [];
    internal readonly List<EwExSpreadEntry> m05sEighthSpreads = [];
    private readonly List<BozjaActor> m05sBackUpSources = [];
    private DateTime m05sBackUpAct;
    private readonly List<EwExBait> m05sBackUpBaits = [];
    internal int m05sBackUpCasts;
    internal int m05sDoTheHustleCasts;

    private void ClearM05S()
    {
        m05sDeepCutBaits.Clear();
        m05sDeepCutCasts = 0;
        m05sSnapTwistAoes.Clear();
        m05sSnapTwistCasts = 0;
        m05sFlipSource = null;
        m05sFlipLightParty = false;
        m05sFlipActive = false;
        m05sFlipActivation = default;
        m05sFlipCasts = 0;
        m05sFlipBaits.Clear();
        m05sFunkyTiles.Clear();
        m05sFunkyActiveSet = null;
        m05sFunkyFloorCasts = 0;
        Array.Clear(m05sSpotlightOrders);
        m05sSpotlightPattern200010 = null;
        m05sSpotlightSet = null;
        m05sSpotlightFinished = 0;
        m05sSpotlights.Clear();
        m05sInOutAoes.Clear();
        m05sGetDownOutInAoes.Clear();
        m05sGetDownOutInCasts = 0;
        m05sGetDownFirst = true;
        m05sGetDownBaits.Clear();
        m05sGetDownBaitCasts = 0;
        m05sGetDownConeCasts = 0;
        m05sLetsDanceAoes.Clear();
        m05sLetsDanceCasts = 0;
        m05sLetsDanceRemixAoes.Clear();
        m05sLetsDanceRemixCasts = 0;
        Array.Clear(m05sWavelengthSlots);
        m05sWavelengthBaitCasts = 0;
        m05sWavelengthFirstAct = default;
        m05sWaveAoes.Clear();
        m05sWaveCasts = 0;
        m05sQuarterStacks.Clear();
        m05sEighthSpreads.Clear();
        m05sBackUpSources.Clear();
        m05sBackUpAct = default;
        m05sBackUpBaits.Clear();
        m05sBackUpCasts = 0;
        m05sDoTheHustleCasts = 0;
    }

    private void ClearM05SRule(string name)
    {
        switch (name)
        {
            case "DeepCut":
                m05sDeepCutBaits.Clear();
                m05sDeepCutCasts = 0;
                break;
            case "TwoThreeFourSnapTwistDropTheNeedle":
                m05sSnapTwistAoes.Clear();
                m05sSnapTwistCasts = 0;
                break;
            case "FlipToABSide":
                m05sFlipSource = null;
                m05sFlipLightParty = false;
                m05sFlipActive = false;
                m05sFlipActivation = default;
                m05sFlipCasts = 0;
                m05sFlipBaits.Clear();
                break;
            case "FunkyFloor":
                m05sFunkyTiles.Clear();
                m05sFunkyActiveSet = null;
                m05sFunkyFloorCasts = 0;
                break;
            case "Spotlights1":
            case "Spotlights2":
                Array.Clear(m05sSpotlightOrders);
                m05sSpotlightPattern200010 = null;
                m05sSpotlightSet = null;
                m05sSpotlightFinished = 0;
                m05sSpotlights.Clear();
                break;
            case "InsideOutOutsideIn":
                m05sInOutAoes.Clear();
                break;
            case "GetDownOutIn":
                m05sGetDownOutInAoes.Clear();
                m05sGetDownOutInCasts = 0;
                break;
            case "GetDownBait":
                m05sGetDownFirst = true;
                m05sGetDownBaits.Clear();
                m05sGetDownBaitCasts = 0;
                break;
            case "GetDownCone":
                m05sGetDownConeCasts = 0;
                break;
            case "LetsDance":
                m05sLetsDanceAoes.Clear();
                m05sLetsDanceCasts = 0;
                break;
            case "LetsDanceRemix":
                m05sLetsDanceRemixAoes.Clear();
                m05sLetsDanceRemixCasts = 0;
                break;
            case "WavelengthAlphaBeta":
                Array.Clear(m05sWavelengthSlots);
                m05sWavelengthBaitCasts = 0;
                m05sWavelengthFirstAct = default;
                break;
            case "RideTheWaves":
                m05sWaveAoes.Clear();
                m05sWaveCasts = 0;
                break;
            case "QuarterBeats":
                m05sQuarterStacks.Clear();
                break;
            case "EighthBeats":
                m05sEighthSpreads.Clear();
                break;
            case "BackUpDance":
                m05sBackUpSources.Clear();
                m05sBackUpAct = default;
                m05sBackUpBaits.Clear();
                m05sBackUpCasts = 0;
                break;
            case "DoTheHustle":
                m05sDoTheHustleCasts = 0;
                break;
        }
    }

    private void ReplayM05SRule(BozjaRule rule)
    {
        if (rule.Component is "Spotlights1" or "Spotlights2")
        {
            foreach (var actor in Actors.Values)
                if (!actor.Destroyed && actor.Actor.Oid == 0x47BBu && actor.Actor.EventState != 0)
                    M05SActionTimeline(actor, 0x11DC, rule);
        }
    }

    internal void M05SSetFlipActivation(double delay) => m05sFlipActivation = Now.AddSeconds(delay);

    private static float M05SWrapPi(float a)
    {
        while (a > MathF.PI) a -= MathF.Tau;
        while (a < -MathF.PI) a += MathF.Tau;
        return a;
    }

    private static bool M05SAlmostEqual(float a, float b, float eps) => MathF.Abs(M05SWrapPi(a - b)) <= eps;

    private static bool M05SIsSameRole(BozjaActor a, BozjaActor b)
    {
        var ra = EwExTank(a) ? 0 : EwExHealer(a) ? 1 : 2;
        var rb = EwExTank(b) ? 0 : EwExHealer(b) ? 1 : 2;
        return ra == rb;
    }

    private void UpdateM05S()
    {
        if (DtSavHas("FlipToABSide") && !m05sFlipActive && m05sFlipSource != null && (m05sFlipActivation - Now).TotalSeconds < 5.1d)
        {
            if (m05sFlipLightParty)
            {
                foreach (var (_, p) in SbExLivingParty(true))
                    if (EwExHealer(p))
                        m05sFlipBaits.Add(new(m05sFlipSource, p, M05SFlipRect, m05sFlipActivation, 0UL));
            }
            else
            {
                ulong allowedTanks = 0, allowedHealers = 0, allowedDDs = 0;
                foreach (var (slot, a) in SbExLivingParty(true))
                {
                    if (slot is < 0 or >= 64) continue;
                    var bit = 1UL << slot;
                    if (EwExTank(a)) allowedTanks |= bit;
                    else if (EwExHealer(a)) allowedHealers |= bit;
                    else allowedDDs |= bit;
                }
                bool addedTank = false, addedHealer = false, addedDD = false;
                foreach (var (_, p) in SbExLivingParty(true))
                {
                    if (p.Actor.Dead) continue;
                    if (EwExTank(p))
                    {
                        if (!addedTank)
                        {
                            m05sFlipBaits.Add(new(m05sFlipSource, p, M05SFlipCone, m05sFlipActivation, ~allowedTanks));
                            addedTank = true;
                        }
                    }
                    else if (EwExHealer(p))
                    {
                        if (!addedHealer)
                        {
                            m05sFlipBaits.Add(new(m05sFlipSource, p, M05SFlipCone, m05sFlipActivation, ~allowedHealers));
                            addedHealer = true;
                        }
                    }
                    else if (!addedDD)
                    {
                        m05sFlipBaits.Add(new(m05sFlipSource, p, M05SFlipCone, m05sFlipActivation, ~allowedDDs));
                        addedDD = true;
                    }
                }
            }
            m05sFlipActive = true;
        }

        if (DtSavHas("BackUpDance"))
        {
            m05sBackUpBaits.Clear();
            if (m05sBackUpAct != default)
            {
                for (var i = 0; i < m05sBackUpSources.Count; ++i)
                {
                    var source = m05sBackUpSources[i];
                    BozjaActor? closest = null;
                    var closestDistSq = float.MaxValue;
                    foreach (var (_, player) in SbExLivingParty())
                    {
                        var distSq = DistanceSquared(player.Actor.Position, source.Actor.Position);
                        if (distSq < closestDistSq)
                        {
                            closestDistSq = distSq;
                            closest = player;
                        }
                    }
                    if (closest != null)
                        m05sBackUpBaits.Add(new(source, closest, M05SBackUpCone, m05sBackUpAct));
                }
            }
        }
    }

    private void M05SActionTimeline(BozjaActor actor, ushort id, BozjaRule? onlyRule = null)
    {
        if (id != 0x11DC || actor.Actor.Oid != 0x47BBu || m05sSpotlightSet != null) return;
        if ((onlyRule == null || onlyRule.Component == "Spotlights1") && DtSavHas("Spotlights1"))
        {
            var pos = actor.Actor.Position;
            if (MathF.Abs(pos.X - 102.5f) < 1e-4f && MathF.Abs(pos.Z - 107.5f) < 1e-4f)
                m05sSpotlightSet = true;
            else if (MathF.Abs(pos.X - 102.5f) < 1e-4f && MathF.Abs(pos.Z - 92.5f) < 1e-4f)
                m05sSpotlightSet = false;
        }
        else if ((onlyRule == null || onlyRule.Component == "Spotlights2") && DtSavHas("Spotlights2"))
        {
            var pos = actor.Actor.Position;
            if (MathF.Abs(pos.X - 115f) < 1e-4f && MathF.Abs(pos.Z - 115f) < 1e-4f)
                m05sSpotlightSet = true;
            else if (MathF.Abs(pos.X - 115f) < 1e-4f && MathF.Abs(pos.Z - 100f) < 1e-4f)
                m05sSpotlightSet = false;

            if (m05sSpotlightSet is bool set)
            {
                var s1 = set ? M05SSpotlight2Set2 : M05SSpotlight2Set1;
                var s2 = set ? M05SSpotlight2Set1 : M05SSpotlight2Set2;
                var (forb1, forb2) = M05SForbiddenSpotlightMasks();
                var act2 = Now.AddSeconds(19.5d);
                for (var i = 0; i < 4; ++i)
                    m05sSpotlights.Add(new(s2[i], 2.5f, 1, 1, forb2, act2));
                var act1 = Now.AddSeconds(9.5d);
                for (var i = 0; i < 4; ++i)
                    m05sSpotlights.Add(new(s1[i], 2.5f, 1, 1, forb1, act1));
            }
        }
    }

    private (ulong First, ulong Second) M05SForbiddenSpotlightMasks()
    {
        ulong forb1 = 0, forb2 = 0;
        for (var i = 0; i < 8; ++i)
        {
            if (m05sSpotlightOrders[i] == 2) forb1 |= 1UL << i;
            else forb2 |= 1UL << i;
        }
        return (forb1, forb2);
    }

    private void M05SMapEffect(byte index, uint state)
    {
        if (DtSavHas("FunkyFloor") && index == 0x03 && m05sFunkyActiveSet == null && Primary != null)
        {
            var act = Now.AddSeconds(3.2d);
            var rule = DtSavRule("FunkyFloor")!;
            void AddSet(int offset)
            {
                for (var i = 0; i < 8; ++i)
                {
                    var z = i * 5f;
                    var start = (i + offset) & 1;
                    for (var j = start; j < 8; j += 2)
                        m05sFunkyTiles.Add(SbExMakeCast(rule, Primary, M05SFunkyTile, new(82.5f + j * 5f, 0f, 82.5f + z), 0f, act));
                }
            }
            AddSet(0);
            AddSet(1);
            m05sFunkyActiveSet = state switch
            {
                0x00020001u => true,
                0x00200010u => false,
                _ => m05sFunkyActiveSet,
            };
        }

        if (DtSavHas("Spotlights1") && index == 0x03 && m05sSpotlightPattern200010 == null)
        {
            m05sSpotlightPattern200010 ??= state switch
            {
                0x00020001u => false,
                0x00200010u => true,
                _ => null,
            };
            if (m05sSpotlightPattern200010 is bool pattern && m05sSpotlightSet is bool set)
            {
                var src1 = set ? M05SSpotlight1Set1 : M05SSpotlight1Set2;
                var src2 = set ? M05SSpotlight1Set2 : M05SSpotlight1Set1;
                var offset = pattern ? 0 : 4;
                var (forb1, forb2) = M05SForbiddenSpotlightMasks();
                var act2 = Now.AddSeconds(33.6d);
                for (var i = 0; i < 4; ++i)
                    m05sSpotlights.Add(new(src2[offset + i], 2.5f, 1, 1, forb2, act2));
                var act1 = Now.AddSeconds(22d);
                for (var i = 0; i < 4; ++i)
                    m05sSpotlights.Add(new(src1[offset + i], 2.5f, 1, 1, forb1, act1));
            }
        }

        if (DtSavHas("RideTheWaves") && index == 0x04 && m05sWaveAoes.Count == 0)
        {
            ReadOnlySpan<(GeometryTemplate Shape, float X, float Z)> pattern =
            [
                (M05SWaveFull, 82.5f, 80f),
                (M05SWaveFull, 87.5f, 80f),
                (M05SWaveMid, 92.5f, 100f),
                (M05SWaveShort, 97.5f, 80f),
                (M05SWaveFull, 102.5f, 80f),
                (M05SWaveMid, 107.5f, 100f),
                (M05SWaveShort, 112.5f, 80f),
                (M05SWaveFull, 117.5f, 80f),
            ];
            for (var i = 0; i < 8; ++i)
            {
                ref readonly var p = ref pattern[i];
                var finalX = state switch
                {
                    0x02000200u => p.X,
                    0x00800080u => 200f - p.X,
                    _ => 0f,
                };
                m05sWaveAoes.Add((p.Shape, new(finalX, 0f, p.Z - 35f), default));
            }
        }
    }

    private void M05SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if ((onlyRule == null || onlyRule.Component is "Spotlights1" or "Spotlights2")
            && (DtSavHas("Spotlights1") || DtSavHas("Spotlights2")) && status.Id == 4461u
            && ViewerSlot(actor) is >= 0 and < 8 and var sSlot)
        {
            if (gain)
            {
                var threshold = DtSavHas("Spotlights2") ? 15d : 30d;
                m05sSpotlightOrders[sSlot] = (status.ExpiresAt - Now).TotalSeconds < threshold ? 1 : 2;
            }
            else
            {
                m05sSpotlightOrders[sSlot] = 0;
                if (++m05sSpotlightFinished >= 4)
                {
                    if (m05sSpotlights.Count == 8) m05sSpotlights.RemoveRange(4, 4);
                    else m05sSpotlights.Clear();
                }
            }
        }

        if (gain && (onlyRule == null || onlyRule.Component == "GetDownBait")
            && DtSavHas("GetDownBait") && m05sGetDownFirst && status.Id is 4462u or 4463u)
        {
            for (var i = 0; i < m05sGetDownBaits.Count; ++i)
            {
                if (ReferenceEquals(m05sGetDownBaits[i].Target, actor))
                {
                    m05sGetDownBaits.RemoveAt(i);
                    break;
                }
            }
            var act = Now.AddSeconds(2.5d);
            for (var i = 0; i < m05sGetDownBaits.Count; ++i)
                m05sGetDownBaits[i] = m05sGetDownBaits[i] with { Activation = act };
        }

        if ((onlyRule == null || onlyRule.Component == "WavelengthAlphaBeta")
            && DtSavHas("WavelengthAlphaBeta") && status.Id is 4462u or 4463u
            && ViewerSlot(actor) is >= 0 and < 8 and var wSlot)
        {
            if (gain)
            {
                if (m05sWavelengthFirstAct == default)
                    m05sWavelengthFirstAct = Now.AddSeconds(27.5d);
                var order = (status.ExpiresAt - m05sWavelengthFirstAct).TotalSeconds switch
                {
                    < 4d => 1,
                    < 9d => 2,
                    < 14d => 3,
                    _ => 4,
                };
                m05sWavelengthSlots[wSlot] = (order, actor, status.ExpiresAt);
            }
            else
            {
                m05sWavelengthSlots[wSlot] = default;
            }
        }
    }

    private void M05SIcon(BozjaActor actor, uint icon)
    {
        if (DtSavHas("DeepCut") && icon == 471u && Primary != null)
            m05sDeepCutBaits.Add(new(Primary, actor, M05SDeepCutCone, Now.AddSeconds(5.7f)));
    }

    private void M05SModelState(BozjaActor actor, byte modelState, BozjaRule? onlyRule = null)
    {
        if (actor.Actor.Oid != 0x47BAu) return;

        if ((onlyRule == null || onlyRule.Component == "LetsDance") && DtSavHas("LetsDance") && modelState is 5 or 7)
        {
            var count = m05sLetsDanceAoes.Count;
            var act = count != 0 ? m05sLetsDanceAoes[0].Activation.AddSeconds(count * 2.4d) : Now.AddSeconds(26.1d);
            var pos = DungeonEncounter.QuantizedDungeonPosition(Center);
            var rot = modelState == 5 ? M05SCardinals[3] : M05SCardinals[0];
            if (count == 1)
            {
                var (s, c) = ((float, float))Math.SinCos(rot);
                pos += new Vector3(5f * s, 0f, 5f * c);
            }
            m05sLetsDanceAoes.Add(SbExMakeCast(DtSavRule("LetsDance")!, actor, M05SLetsDanceRect, pos, rot, act));
        }

        if ((onlyRule == null || onlyRule.Component == "LetsDanceRemix") && DtSavHas("LetsDanceRemix") && modelState is 5 or 7 or 31 or 32)
        {
            var count = m05sLetsDanceRemixAoes.Count;
            var act = count != 0 ? m05sLetsDanceRemixAoes[0].Activation.AddSeconds(count * 1.5d) : Now.AddSeconds(26d);
            var rot = modelState switch
            {
                5 => M05SCardinals[3],
                31 => M05SCardinals[1],
                32 => M05SCardinals[2],
                _ => M05SCardinals[0],
            };
            var pos = DungeonEncounter.QuantizedDungeonPosition(Center);
            var check = count != 0 && M05SAlmostEqual(m05sLetsDanceRemixAoes[0].Rotation, rot + M05SCardinals[2], MathConstants.DegToRad);
            if (count == 1 && check)
            {
                var (s, c) = ((float, float))Math.SinCos(rot);
                pos += new Vector3(5f * s, 0f, 5f * c);
            }
            m05sLetsDanceRemixAoes.Add(SbExMakeCast(DtSavRule("LetsDanceRemix")!, actor, M05SLetsDanceRect, pos, rot, act));
        }
    }

    private bool StartM05S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "TwoThreeFourSnapTwistDropTheNeedle":
                switch (spell.ActionId)
                {
                    case 42792u or 42793u or 42794u or 42795u or 42796u or 42797u or 42203u or 42204u
                        or 42205u or 42206u or 42800u or 42801u or 42802u or 42803u or 42804u or 42805u
                        or 42207u or 42208u or 42809u or 42810u or 42811u or 42812u or 42813u or 42814u:
                    {
                        var loc = spell.Location with { Y = 0f };
                        var rot = spell.Rotation ?? actor.Actor.Rotation;
                        var (s, c) = ((float, float))Math.SinCos(rot);
                        var backPos = loc - new Vector3(5f * s, 0f, 5f * c);
                        m05sSnapTwistAoes.Add(SbExMakeCast(rule, actor, M05SSnapTwistRect, loc, rot, DtSavCastFinish(actor)));
                        m05sSnapTwistAoes.Add(SbExMakeCast(rule, actor, M05SSnapTwistRect, backPos, rot + MathF.PI, DtSavCastFinish(actor, 3.5d)));
                        break;
                    }
                }
                return true;

            case "FlipToABSide":
                if (spell.ActionId == 42880u)
                {
                    m05sFlipSource = actor;
                    ++m05sFlipCasts;
                    m05sFlipLightParty = false;
                }
                else if (spell.ActionId == 42881u)
                {
                    m05sFlipSource = actor;
                    ++m05sFlipCasts;
                    m05sFlipLightParty = true;
                }
                return true;

            case "InsideOutOutsideIn":
                switch (spell.ActionId)
                {
                    case 42876u:
                        m05sInOutAoes.Add((M05SCircle7, spell.Location with { Y = 0f }, DtSavCastFinish(actor, 0.1d)));
                        m05sInOutAoes.Add((M05SDonut5, spell.Location with { Y = 0f }, DtSavCastFinish(actor, 2.6d)));
                        break;
                    case 42878u:
                        m05sInOutAoes.Add((M05SDonut5, spell.Location with { Y = 0f }, DtSavCastFinish(actor, 0.1d)));
                        m05sInOutAoes.Add((M05SCircle7, spell.Location with { Y = 0f }, DtSavCastFinish(actor, 2.6d)));
                        break;
                }
                return true;

            case "GetDownOutIn" when spell.ActionId == 39908u:
                for (var i = 0; i < 4; ++i)
                {
                    var delay = i * 5d;
                    var loc = spell.Location with { Y = 0f };
                    m05sGetDownOutInAoes.Add((M05SCircle7, loc, DtSavCastFinish(actor, delay)));
                    m05sGetDownOutInAoes.Add((M05SDonut5, loc, DtSavCastFinish(actor, delay + 2.5d)));
                }
                return true;

            case "GetDownBait" when spell.ActionId == 39908u && Primary != null:
                var baitAct = DtSavCastFinish(actor, 0.3d);
                foreach (var (_, p) in SbExLivingParty(true))
                    m05sGetDownBaits.Add(new(Primary, p, M05SGetDownBaitCone, baitAct));
                return true;

            case "GetDownCone":
                Casts.Add(SbExMakeCast(rule, actor, M05SGetDownBaitCone, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;

            case "QuarterBeats" when spell.ActionId == 42844u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } qt)
                    m05sQuarterStacks.Add(new(qt, 4f, DtSavCastFinish(actor), 2, 2, 0));
                return true;

            case "EighthBeats" when spell.ActionId == 42846u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } et)
                    m05sEighthSpreads.Add(new(et, 5f, DtSavCastFinish(actor)));
                return true;

            case "BackUpDance" when spell.ActionId == 42871u:
                m05sBackUpSources.Add(actor);
                m05sBackUpAct = DtSavCastFinish(actor, 0.6d);
                return true;

            case "DoTheHustle":
                Casts.Add(SbExMakeCast(rule, actor, M05SHustleCone, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;

            default:
                return true;
        }
    }

    private bool FinishM05S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "TwoThreeFourSnapTwistDropTheNeedle":
                switch (spell.ActionId)
                {
                    case 42792u or 42793u or 42794u or 42795u or 42796u or 42797u or 42203u or 42204u
                        or 42205u or 42206u or 42800u or 42801u or 42802u or 42803u or 42804u or 42805u
                        or 42207u or 42208u or 42809u or 42810u or 42811u or 42812u or 42813u or 42814u:
                        ++m05sSnapTwistCasts;
                        break;
                    case 42798u or 42799u or 42807u or 42808u or 42817u or 42818u:
                        var count = m05sSnapTwistAoes.Count;
                        if (count != 0)
                        {
                            m05sSnapTwistAoes.RemoveAt(0);
                            if (count == 2)
                            {
                                var aoe2 = m05sSnapTwistAoes[0];
                                var (s, c) = ((float, float))Math.SinCos(aoe2.Rotation);
                                m05sSnapTwistAoes[0] = aoe2 with { Origin = aoe2.Origin - new Vector3(5f * s, 0f, 5f * c) };
                            }
                        }
                        ++m05sSnapTwistCasts;
                        break;
                }
                return true;

            case "QuarterBeats":
                m05sQuarterStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;

            case "EighthBeats":
                m05sEighthSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;

            case "DoTheHustle":
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                return true;

            case "GetDownCone":
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                return true;

            default:
                return true;
        }
    }

    private void M05SEffect(BozjaActor caster, uint action, ulong[] targets, ushort? rotationInt)
    {
        if (DtSavHas("DeepCut") && action == 42786u)
        {
            m05sDeepCutBaits.Clear();
            ++m05sDeepCutCasts;
        }
        if (DtSavHas("FlipToABSide") && action is 42883u or 42884u)
        {
            m05sFlipSource = null;
            m05sFlipBaits.Clear();
        }
        if (DtSavHas("FunkyFloor") && action == 42835u && m05sFunkyTiles.Count == 64 && m05sFunkyActiveSet is bool set)
        {
            var nextSet = !set;
            m05sFunkyActiveSet = nextSet;
            var act = Now.AddSeconds(4d);
            var start = nextSet ? 0 : 32;
            for (var i = 0; i < 32; ++i)
                m05sFunkyTiles[start + i] = m05sFunkyTiles[start + i] with { Activation = act };
            ++m05sFunkyFloorCasts;
        }
        if (DtSavHas("InsideOutOutsideIn") && action is 37826u or 37827u or 37828u or 37829u && m05sInOutAoes.Count != 0)
            m05sInOutAoes.RemoveAt(0);
        if (DtSavHas("GetDownOutIn") && action is 39908u or 42850u or 42851u)
        {
            ++m05sGetDownOutInCasts;
            if (m05sGetDownOutInAoes.Count != 0)
                m05sGetDownOutInAoes.RemoveAt(0);
        }
        if (DtSavHas("GetDownCone") && action == 42853u)
            ++m05sGetDownConeCasts;
        if (DtSavHas("WavelengthAlphaBeta") && action == 42852u)
            ++m05sWavelengthBaitCasts;
        if (DtSavHas("GetDownBait") && action == 42852u)
        {
            if (++m05sGetDownBaitCasts == 8)
                m05sGetDownBaits.Clear();
            else if (!m05sGetDownFirst)
            {
                if (targets.Length == 1)
                {
                    var tid = targets[0];
                    for (var i = 0; i < m05sGetDownBaits.Count; ++i)
                        if (m05sGetDownBaits[i].Target.Actor.Id == tid)
                        {
                            m05sGetDownBaits.RemoveAt(i);
                            break;
                        }
                }
                else
                {
                    var spellRot = rotationInt is { } r ? r * (MathF.Tau / 65535f) - MathF.PI : caster.Actor.Rotation;
                    var closestDiffDeg = 180f;
                    BozjaActor? closestActor = null;
                    for (var i = 0; i < targets.Length; ++i)
                    {
                        var actor = Actors.GetValueOrDefault(targets[i]);
                        if (actor == null) continue;
                        var angleToActor = DtSavAngleFromDir(actor.Actor.Position.X - Center.X, actor.Actor.Position.Z - Center.Z);
                        var diffDeg = MathF.Abs(M05SWrapPi(angleToActor - spellRot) * (180f / MathF.PI));
                        if (diffDeg < closestDiffDeg)
                        {
                            closestDiffDeg = diffDeg;
                            closestActor = actor;
                        }
                    }
                    for (var i = 0; i < m05sGetDownBaits.Count; ++i)
                        if (ReferenceEquals(m05sGetDownBaits[i].Target, closestActor))
                        {
                            m05sGetDownBaits.RemoveAt(i);
                            break;
                        }
                }
            }
        }
        if (DtSavHas("LetsDance") && action == 39901u)
        {
            ++m05sLetsDanceCasts;
            var count = m05sLetsDanceAoes.Count;
            if (count != 0)
            {
                m05sLetsDanceAoes.RemoveAt(0);
                if (count > 1)
                {
                    var a1 = m05sLetsDanceAoes[0];
                    var (s1, c1) = ((float, float))Math.SinCos(a1.Rotation);
                    m05sLetsDanceAoes[0] = a1 with { Origin = a1.Origin - new Vector3(5f * s1, 0f, 5f * c1) };
                    if (count > 2)
                    {
                        var a2 = m05sLetsDanceAoes[1];
                        var (s2, c2) = ((float, float))Math.SinCos(a2.Rotation);
                        m05sLetsDanceAoes[1] = a2 with { Origin = a2.Origin + new Vector3(5f * s2, 0f, 5f * c2) };
                    }
                }
            }
        }
        if (DtSavHas("LetsDanceRemix") && action == 41877u)
        {
            ++m05sLetsDanceRemixCasts;
            var count = m05sLetsDanceRemixAoes.Count;
            if (count != 0)
            {
                m05sLetsDanceRemixAoes.RemoveAt(0);
                if (count > 1)
                {
                    var qCenter = DungeonEncounter.QuantizedDungeonPosition(Center);
                    var a1 = m05sLetsDanceRemixAoes[0];
                    var rot1 = a1.Rotation;
                    if (a1.Origin != qCenter)
                    {
                        var (s1, c1) = ((float, float))Math.SinCos(rot1);
                        m05sLetsDanceRemixAoes[0] = a1 with { Origin = a1.Origin - new Vector3(5f * s1, 0f, 5f * c1) };
                    }
                    if (count > 2)
                    {
                        var a2 = m05sLetsDanceRemixAoes[1];
                        var rot2 = a2.Rotation;
                        if (M05SAlmostEqual(rot1, rot2 + M05SCardinals[2], MathConstants.DegToRad))
                        {
                            var (s2, c2) = ((float, float))Math.SinCos(rot2);
                            m05sLetsDanceRemixAoes[1] = a2 with { Origin = a2.Origin + new Vector3(5f * s2, 0f, 5f * c2) };
                        }
                    }
                }
            }
        }
        if (DtSavHas("RideTheWaves") && m05sWaveAoes.Count != 0 && action == 42837u)
        {
            ++m05sWaveCasts;
            var act = Now.AddSeconds(2d);
            for (var i = 0; i < 8; ++i)
            {
                var (shape, origin, _) = m05sWaveAoes[i];
                m05sWaveAoes[i] = (shape, new(origin.X, 0f, origin.Z + 5f), act);
            }
        }
        if (DtSavHas("BackUpDance") && action == 42872u)
        {
            ++m05sBackUpCasts;
            m05sBackUpBaits.Clear();
            m05sBackUpSources.Clear();
            m05sBackUpAct = default;
        }
        if (DtSavHas("DoTheHustle") && action is 42869u or 42870u or 42789u or 42788u)
            ++m05sDoTheHustleCasts;
    }

    private IEnumerable<BozjaAoe> M05SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DeepCut":
                foreach (var a in EwExBaitVisible(viewer, rule, m05sDeepCutBaits, false, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "TwoThreeFourSnapTwistDropTheNeedle":
                var snapMax = Math.Min(2, m05sSnapTwistAoes.Count);
                for (var i = 0; i < snapMax; ++i)
                    yield return new(m05sSnapTwistAoes[i], false);
                break;
            case "FlipToABSide":
                if (m05sFlipBaits.Count != 0)
                {
                    var isBaitTarget = m05sFlipBaits.Any(b => ReferenceEquals(b.Target, viewer));
                    var vSlot = ViewerSlot(viewer);
                    for (var i = 0; i < m05sFlipBaits.Count; ++i)
                    {
                        var b = m05sFlipBaits[i];
                        var origin = b.Source.Actor.Position;
                        var rot = DtSavAngleFromDir(b.Target.Actor.Position.X - origin.X, b.Target.Actor.Position.Z - origin.Z);
                        var forb = vSlot < 0 || vSlot >= 64 || (b.ForbiddenMask & (1UL << vSlot)) != 0;
                        var safe = !forb && (isBaitTarget && ReferenceEquals(b.Target, viewer) || !isBaitTarget && !ReferenceEquals(b.Target, viewer));
                        yield return new(SbExMakeCast(rule, b.Source, b.Shape, origin, rot, b.Activation), false, SafeColor: safe);
                    }
                }
                break;
            case "FunkyFloor" when m05sFunkyActiveSet is bool set && m05sFunkyTiles.Count == 64:
                var start = set ? 0 : 32;
                for (var i = 0; i < 32; ++i)
                    yield return new(m05sFunkyTiles[start + i], false);
                break;
            case "InsideOutOutsideIn" when m05sInOutAoes.Count != 0:
                var io = m05sInOutAoes[0];
                if (Primary != null)
                    yield return new(SbExMakeCast(rule, Primary, io.Shape, io.Origin, 0f, io.Activation), false);
                break;
            case "GetDownOutIn" when m05sGetDownOutInAoes.Count != 0:
                var gd = m05sGetDownOutInAoes[0];
                if (Primary != null)
                    yield return new(SbExMakeCast(rule, Primary, gd.Shape, gd.Origin, 0f, gd.Activation), false);
                break;
            case "GetDownBait":
                foreach (var a in EwExBaitVisible(viewer, rule, m05sGetDownBaits, false, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "GetDownCone":
                foreach (var c in Casts)
                    if (c.Rule == rule)
                        yield return new(c, Danger: true);
                break;
            case "LetsDance" when m05sGetDownBaits.Count == 0 && m05sLetsDanceAoes.Count != 0:
                var ldMax = Math.Min(2, m05sLetsDanceAoes.Count);
                for (var i = 0; i < ldMax; ++i)
                    yield return new(m05sLetsDanceAoes[i], false);
                break;
            case "LetsDanceRemix" when m05sGetDownBaits.Count == 0 && m05sLetsDanceRemixAoes.Count != 0:
                var ldrMax = Math.Min(2, m05sLetsDanceRemixAoes.Count);
                var dangerFirst = m05sLetsDanceRemixAoes.Count > 1
                    && !M05SAlmostEqual(m05sLetsDanceRemixAoes[0].Rotation, m05sLetsDanceRemixAoes[1].Rotation + M05SCardinals[2], MathConstants.DegToRad);
                for (var i = 0; i < ldrMax; ++i)
                    yield return new(m05sLetsDanceRemixAoes[i], i == 0 && dangerFirst);
                break;
            case "RideTheWaves" when Primary != null:
                for (var i = 0; i < m05sWaveAoes.Count; ++i)
                {
                    var w = m05sWaveAoes[i];
                    yield return new(SbExMakeCast(rule, Primary, w.Shape, w.Origin, 0f, w.Activation), false);
                }
                break;
            case "BackUpDance":
                foreach (var a in EwExBaitVisible(viewer, rule, m05sBackUpBaits, false, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "DoTheHustle":
                BozjaCast? first = null;
                foreach (var c in Casts)
                {
                    if (c.Rule != rule) continue;
                    if (first == null) first = c;
                    else if (c.Activation >= first.Activation.AddSeconds(1d)) break;
                    yield return new(c, false);
                }
                break;
        }
    }

    private IEnumerable<BozjaHint> M05SHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DeepCut":
                foreach (var h in EwExBaitHints(viewer, m05sDeepCutBaits, false, 0UL))
                    yield return h;
                break;
            case "FlipToABSide" when m05sFlipBaits.Count != 0:
            {
                var vSlot = ViewerSlot(viewer);
                var isBaitTarget = false;
                var isInBait = false;
                var isInWrong = false;
                var allForbidden = true;
                for (var i = 0; i < m05sFlipBaits.Count; ++i)
                {
                    var b = m05sFlipBaits[i];
                    var forb = vSlot < 0 || vSlot >= 64 || (b.ForbiddenMask & (1UL << vSlot)) != 0;
                    if (!forb) allForbidden = false;
                    if (ReferenceEquals(b.Target, viewer))
                    {
                        isBaitTarget = true;
                        continue;
                    }
                    var origin = b.Source.Actor.Position;
                    var rot = DtSavAngleFromDir(b.Target.Actor.Position.X - origin.X, b.Target.Actor.Position.Z - origin.Z);
                    if (b.Shape.Resolve(origin, rot, null).Contains(viewer.Actor.Position))
                    {
                        isInBait = true;
                        if (forb) isInWrong = true;
                    }
                }
                var inExtraStack = false;
                if (isBaitTarget)
                {
                    for (var i = 0; i < m05sFlipBaits.Count; ++i)
                    {
                        var b = m05sFlipBaits[i];
                        if (ReferenceEquals(b.Target, viewer)) continue;
                        var origin = b.Source.Actor.Position;
                        var rot = DtSavAngleFromDir(b.Target.Actor.Position.X - origin.X, b.Target.Actor.Position.Z - origin.Z);
                        if (b.Shape.Resolve(origin, rot, null).Contains(viewer.Actor.Position))
                        {
                            inExtraStack = true;
                            break;
                        }
                    }
                }
                if (isInWrong || allForbidden)
                {
                    yield return new("GTFO from stack!", isInWrong);
                    yield break;
                }
                if (!isBaitTarget && !isInBait)
                    yield return new("Stack!");
                else
                    yield return new("Stack!", false);
                if (isBaitTarget && inExtraStack)
                    yield return new("GTFO from other stacks!");
                break;
            }
            case "Spotlights1":
            case "Spotlights2":
            {
                var slot = ViewerSlot(viewer);
                if (slot is >= 0 and < 8 && m05sSpotlightOrders[slot] > 0)
                    yield return new($"Spotlight order: {m05sSpotlightOrders[slot]}", false);
                break;
            }
            case "GetDownBait":
                foreach (var h in EwExBaitHints(viewer, m05sGetDownBaits, false, 0UL))
                    yield return h;
                break;
            case "WavelengthAlphaBeta" when m05sWavelengthBaitCasts == 8:
            {
                var slot = ViewerSlot(viewer);
                if (slot is < 0 or >= 8) yield break;
                var player = m05sWavelengthSlots[slot];
                var inRisk = false;
                if (player != default)
                    yield return new($"Order: {player.Order} -", false);
                for (var i = 0; i < 8; ++i)
                {
                    var exp = m05sWavelengthSlots[i];
                    if (exp == default || slot == i) continue;
                    var remaining = Math.Max(0d, (exp.Expiration - Now).TotalSeconds);
                    var check = remaining < 5d;
                    if (exp.Order == player.Order)
                        yield return new($"Partner: {exp.Actor.Actor.Name} in {remaining:f0}s", check);
                    else if (check && SbExInCircle(viewer.Actor.Position, exp.Actor.Actor.Position, 2f))
                        inRisk = true;
                }
                if (inRisk)
                    yield return new("GTFO from incorrect stacks!");
                break;
            }
            case "QuarterBeats":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m05sQuarterStacks, []))
                    yield return h;
                break;
            case "EighthBeats":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m05sEighthSpreads))
                    yield return h;
                break;
            case "BackUpDance":
                foreach (var h in EwExBaitHints(viewer, m05sBackUpBaits, false, 0UL))
                    yield return h;
                break;
        }
    }

    private IEnumerable<string> M05SGlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DeepCut" when m05sDeepCutBaits.Count != 0:
                yield return "Tankbuster cleave";
                break;
            case "FlipToABSide" when m05sFlipSource != null && m05sFlipBaits.Count == 0:
                yield return $"Stored: {(m05sFlipLightParty ? "Light party" : "Role")} stack";
                break;
            case "InsideOutOutsideIn" when m05sInOutAoes.Count > 0:
            {
                var sb = new StringBuilder(9);
                for (var i = 0; i < m05sInOutAoes.Count; ++i)
                {
                    sb.Append(m05sInOutAoes[i].Shape is CircleTemplate ? "Out" : m05sInOutAoes[i].Shape is DonutTemplate ? "In" : "");
                    if (i < m05sInOutAoes.Count - 1) sb.Append(" -> ");
                }
                yield return sb.ToString();
                break;
            }
            case "LetsDanceRemix" when m05sLetsDanceRemixAoes.Count > 0:
            {
                var count = m05sLetsDanceRemixAoes.Count;
                var sb = new StringBuilder(4 * (count - 1) + count * 5);
                for (var i = 0; i < count; ++i)
                {
                    var roundedRot = (int)(m05sLetsDanceRemixAoes[i].Rotation * (180f / MathF.PI));
                    sb.Append(roundedRot switch
                    {
                        89 => "East",
                        -90 => "West",
                        180 => "North",
                        0 => "South",
                        _ => "",
                    });
                    if (i < count - 1) sb.Append(" -> ");
                }
                yield return sb.ToString();
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> M05SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DeepCut":
                foreach (var z in EwExBaitNavigation(viewer, rule, m05sDeepCutBaits, false))
                    yield return z;
                break;
            case "FlipToABSide" when m05sFlipBaits.Count != 0:
            {
                var vSlot = ViewerSlot(viewer);
                var isBaitTarget = m05sFlipBaits.Any(b => ReferenceEquals(b.Target, viewer));
                var joinShapes = new List<ISbExDistanceTemplate>(m05sFlipBaits.Count);
                for (var i = 0; i < m05sFlipBaits.Count; ++i)
                {
                    var b = m05sFlipBaits[i];
                    var origin = b.Source.Actor.Position;
                    var rot = DtSavAngleFromDir(b.Target.Actor.Position.X - origin.X, b.Target.Actor.Position.Z - origin.Z);
                    var (sin, cos) = ((float, float))Math.SinCos(rot);
                    if (!ReferenceEquals(b.Target, viewer) && !isBaitTarget)
                    {
                        var forb = vSlot < 0 || vSlot >= 64 || (b.ForbiddenMask & (1UL << vSlot)) != 0;
                        if (!forb)
                        {
                            if (b.Shape is FanTemplate cone)
                            {
                                var half = cone.AngleRadians * 0.5f;
                                joinShapes.Add(new DtSavInvertedConeSdfTemplate(origin, cone.Radius, rot, half));
                            }
                            else if (b.Shape is RayRectangleTemplate rect)
                            {
                                joinShapes.Add(new SbExInvertedRectSdfTemplate(origin, sin, cos, rect.Length, 0f, rect.MaxLocalX));
                            }
                        }
                        else
                        {
                            yield return new($"m05s/flip/forb/{i}", rule.Component, b.Activation, b.Shape, origin, rot);
                        }
                    }
                    else if (!ReferenceEquals(b.Target, viewer) && isBaitTarget)
                    {
                        if (b.Shape is FanTemplate cone)
                            yield return new($"m05s/flip/avoid/{i}", rule.Component, b.Activation, new FanTemplate(cone.Radius, cone.AngleRadians * 2f), origin, rot);
                        else if (b.Shape is RayRectangleTemplate rect)
                            yield return new($"m05s/flip/avoid/{i}", rule.Component, b.Activation, RayRectangleTemplate.Symmetric(rect.MaxLocalX * 4f, rect.Length), origin, rot);
                    }
                    else if (ReferenceEquals(b.Target, viewer))
                    {
                        var buddies = new List<ISbExDistanceTemplate>();
                        foreach (var (slot, a) in SbExLivingParty())
                        {
                            if (ReferenceEquals(a, b.Target)) continue;
                            if (slot is < 0 or >= 64 || (b.ForbiddenMask & (1UL << slot)) != 0) continue;
                            if (m05sFlipBaits.Any(x => ReferenceEquals(x.Target, a))) continue;
                            buddies.Add(new SbExInvertedCircleSdfTemplate(a.Actor.Position, 2f));
                        }
                        if (buddies.Count != 0)
                            yield return new($"m05s/flip/buddy/{i}", rule.Component, b.Activation, new FtbIntersectionSdfTemplate([.. buddies]), origin, 0f);
                    }
                }
                if (joinShapes.Count == 1)
                    yield return new("m05s/flip/join", rule.Component, m05sFlipBaits[0].Activation, (GeometryTemplate)joinShapes[0], m05sFlipBaits[0].Source.Actor.Position, 0f);
                else if (joinShapes.Count > 1)
                    yield return new("m05s/flip/join", rule.Component, m05sFlipBaits[0].Activation, new EwExOutsideOfUnionSdfTemplate([.. joinShapes]), m05sFlipBaits[0].Source.Actor.Position, 0f);
                break;
            }
            case "Spotlights1" or "Spotlights2" when m05sSpotlights.Count != 0:
            {
                var slot = ViewerSlot(viewer);
                if (slot is < 0 or >= 64) yield break;
                var inTower = false;
                for (var i = 0; i < m05sSpotlights.Count; ++i)
                {
                    var t = m05sSpotlights[i];
                    if (SbExInCircle(viewer.Actor.Position, t.Position, t.Radius) && DtSavTowerNumInside(t) == 1)
                    {
                        inTower = true;
                        break;
                    }
                }
                var forbiddenInverted = new List<ISbExDistanceTemplate>(m05sSpotlights.Count);
                var forbidden = new List<(Vector3 Pos, float Radius)>(m05sSpotlights.Count);
                for (var i = 0; i < m05sSpotlights.Count; ++i)
                {
                    var t = m05sSpotlights[i];
                    if ((t.ForbiddenMask & (1UL << slot)) != 0) continue;
                    if (Math.Max(0d, (t.Activation - Now).TotalSeconds) < 10d)
                    {
                        var inside = SbExInCircle(viewer.Actor.Position, t.Position, t.Radius);
                        var numInside = DtSavTowerNumInside(t);
                        var correct = numInside >= t.MinSoakers && numInside <= t.MaxSoakers;
                        if (numInside < t.MaxSoakers || (inside && correct))
                            forbiddenInverted.Add(new SbExInvertedCircleSdfTemplate(t.Position, t.Radius));
                        else if (numInside > t.MaxSoakers || (!inside && correct))
                            forbidden.Add((t.Position, t.Radius));
                    }
                }
                var missingSoakers = !inTower;
                if ((forbidden.Count == 0 || inTower || missingSoakers) && forbiddenInverted.Count != 0)
                    yield return new("m05s/spot/join", rule.Component, m05sSpotlights[0].Activation,
                        new FtbIntersectionSdfTemplate([.. forbiddenInverted]), m05sSpotlights[0].Position, 0f);
                else if (forbidden.Count != 0 && !inTower)
                    for (var i = 0; i < forbidden.Count; ++i)
                        yield return new($"m05s/spot/avoid/{i}", rule.Component, m05sSpotlights[0].Activation,
                            new CircleTemplate(forbidden[i].Radius), forbidden[i].Pos, 0f);
                break;
            }
            case "GetDownBait":
                foreach (var z in EwExBaitNavigation(viewer, rule, m05sGetDownBaits, false))
                    yield return z;
                break;
            case "QuarterBeats":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m05sQuarterStacks, []))
                    yield return z;
                break;
            case "EighthBeats":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m05sEighthSpreads))
                    yield return z;
                break;
            case "BackUpDance":
                foreach (var z in EwExBaitNavigation(viewer, rule, m05sBackUpBaits, false))
                    yield return z;
                break;
            case "TwoThreeFourSnapTwistDropTheNeedle"
                or "FunkyFloor"
                or "InsideOutOutsideIn"
                or "GetDownOutIn"
                or "GetDownCone"
                or "LetsDance"
                or "LetsDanceRemix"
                or "RideTheWaves"
                or "DoTheHustle":
            {
                var idx = 0;
                foreach (var aoe in M05SVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"m05s/aoe/{rule.Component}/{idx++}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> M05SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DeepCut" when m05sDeepCutBaits.Count != 0:
                ulong dcMask = 0;
                for (var i = 0; i < m05sDeepCutBaits.Count; ++i)
                    if (ViewerSlot(m05sDeepCutBaits[i].Target) is >= 0 and < 64 and var sl)
                        dcMask |= 1UL << sl;
                if (dcMask != 0) yield return new(dcMask, m05sDeepCutBaits[0].Activation, "Tankbuster");
                break;
            case "FlipToABSide" when m05sFlipBaits.Count != 0:
                ulong fbMask = 0;
                for (var i = 0; i < m05sFlipBaits.Count; ++i)
                    fbMask |= ~m05sFlipBaits[i].ForbiddenMask;
                if (fbMask != 0) yield return new(fbMask, m05sFlipBaits[0].Activation, "Shared");
                break;
            case "GetDownBait" when m05sGetDownBaits.Count != 0:
                ulong gdMask = 0;
                for (var i = 0; i < m05sGetDownBaits.Count; ++i)
                    if (ViewerSlot(m05sGetDownBaits[i].Target) is >= 0 and < 64 and var sl)
                        gdMask |= 1UL << sl;
                if (gdMask != 0) yield return new(gdMask, m05sGetDownBaits[0].Activation, "Raidwide");
                break;
            case "QuarterBeats":
                foreach (var d in EwExUniformStackSpreadDamage(m05sQuarterStacks, [], false)) yield return d;
                break;
            case "EighthBeats":
                foreach (var d in EwExUniformStackSpreadDamage([], m05sEighthSpreads, false)) yield return d;
                break;
            case "BackUpDance" when m05sBackUpBaits.Count != 0:
                ulong buMask = 0;
                for (var i = 0; i < m05sBackUpBaits.Count; ++i)
                    if (ViewerSlot(m05sBackUpBaits[i].Target) is >= 0 and < 64 and var sl)
                        buMask |= 1UL << sl;
                if (buMask != 0) yield return new(buMask, m05sBackUpBaits[0].Activation, "Raidwide");
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M05SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DeepCut":
                foreach (var o in EwExBaitOutlines(viewer, rule, m05sDeepCutBaits, false)) yield return o;
                break;
            case "FlipToABSide":
                break;
            case "Spotlights1" or "Spotlights2" when m05sSpotlights.Count != 0:
                var vSlot = ViewerSlot(viewer);
                if (vSlot is < 0 or >= 64) yield break;
                for (var i = 0; i < m05sSpotlights.Count; ++i)
                {
                    var t = m05sSpotlights[i];
                    var diffOrder = (t.ForbiddenMask & (1UL << vSlot)) != 0;
                    if (Math.Max(0d, (t.Activation - Now).TotalSeconds) >= 34f || diffOrder) continue;
                    var inside = SbExInCircle(viewer.Actor.Position, t.Position, t.Radius);
                    var numInside = DtSavTowerNumInside(t);
                    var safe = numInside < t.MaxSoakers || (inside && numInside <= t.MaxSoakers);
                    yield return (SbExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation), safe);
                }
                break;
            case "GetDownBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, m05sGetDownBaits, false)) yield return o;
                break;
            case "WavelengthAlphaBeta" when m05sWavelengthBaitCasts == 8:
            {
                var pSlot = ViewerSlot(viewer);
                if (pSlot is < 0 or >= 8) yield break;
                var pOrder = m05sWavelengthSlots[pSlot].Order;
                for (var i = 0; i < 8; ++i)
                {
                    var exp = m05sWavelengthSlots[i];
                    if (exp == default || pSlot == i) continue;
                    if (Math.Max(0d, (exp.Expiration - Now).TotalSeconds) >= 5d) continue;
                    yield return (SbExMakeCast(rule, exp.Actor, M05SWavePartnerCircle, exp.Actor.Actor.Position, 0f, exp.Expiration), exp.Order == pOrder);
                }
                break;
            }
            case "QuarterBeats":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m05sQuarterStacks, [])) yield return o;
                break;
            case "EighthBeats":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m05sEighthSpreads)) yield return o;
                break;
            case "BackUpDance":
                foreach (var o in EwExBaitOutlines(viewer, rule, m05sBackUpBaits, false)) yield return o;
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M05SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DeepCut":
                for (var i = 0; i < m05sDeepCutBaits.Count; ++i)
                {
                    var t = m05sDeepCutBaits[i].Target;
                    if (!ReferenceEquals(t, viewer) && !t.Destroyed && !t.Actor.Dead)
                        yield return (t, false, true);
                }
                break;
            case "FlipToABSide" when !m05sFlipLightParty && m05sFlipSource != null:
                foreach (var (_, a) in SbExLivingParty())
                    if (!ReferenceEquals(a, viewer))
                    {
                        var same = M05SIsSameRole(viewer, a);
                        yield return (a, !same, same ? true : (bool?)null);
                    }
                break;
            case "GetDownBait":
                for (var i = 0; i < m05sGetDownBaits.Count; ++i)
                {
                    var t = m05sGetDownBaits[i].Target;
                    if (!ReferenceEquals(t, viewer) && !t.Destroyed && !t.Actor.Dead)
                        yield return (t, false, true);
                }
                break;
            case "WavelengthAlphaBeta" when m05sWavelengthBaitCasts == 8:
            {
                var pSlot = ViewerSlot(viewer);
                if (pSlot is < 0 or >= 8) yield break;
                var pOrder = m05sWavelengthSlots[pSlot].Order;
                for (var i = 0; i < 8; ++i)
                {
                    var exp = m05sWavelengthSlots[i];
                    if (exp == default || pSlot == i) continue;
                    if (pOrder != 0 && pOrder == exp.Order)
                        yield return (exp.Actor, false, true);
                    else if (exp.Order != 0)
                        yield return (exp.Actor, true, null);
                }
                break;
            }
            case "QuarterBeats":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m05sQuarterStacks, [])) yield return p;
                break;
            case "EighthBeats":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m05sEighthSpreads)) yield return p;
                break;
            case "BackUpDance":
                for (var i = 0; i < m05sBackUpBaits.Count; ++i)
                {
                    var t = m05sBackUpBaits[i].Target;
                    if (!ReferenceEquals(t, viewer) && !t.Destroyed && !t.Actor.Dead)
                        yield return (t, false, true);
                }
                break;
        }
    }
}
