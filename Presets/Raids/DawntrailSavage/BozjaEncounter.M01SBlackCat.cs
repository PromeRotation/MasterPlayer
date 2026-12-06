using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private const float M01SMaxIntersectionError = 0.5f - 0.499f;

    private static readonly GeometryTemplate M01SProteanCone = new FanTemplate(100f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M01SOneTwoCone = new FanTemplate(100f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M01SMouserRect = RayRectangleTemplate.Symmetric(10f, 10f);
    private static readonly GeometryTemplate M01SElevateCross = new DungeonCrossTemplate(60f, 5f);
    private static readonly GeometryTemplate M01SElevateRect = new RectangleTemplate(10f, 10f);
    private static readonly GeometryTemplate M01SNailsCone = new FanTemplate(100f, 50f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M01SRainingCone = new FanTemplate(100f, 70f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M01SPounceCircle = new CircleTemplate(11f);
    private static readonly float[] M01SCardinals = [-90.004f * MathConstants.DegToRad, -0.003f * MathConstants.DegToRad, 180f * MathConstants.DegToRad, 89.999f * MathConstants.DegToRad];
    private static readonly float[] M01SLeapAngles = [M01SCardinals[3], M01SCardinals[0]];

    // ArenaChanges
    private ushort m01sDamagedMask;
    private ushort m01sDestroyedMask;
    private bool m01sCustomArena;
    private ClipperPolygon m01sPoly = ClipperPolygon.Empty;

    // BiscuitMaker
    private BozjaActor? m01sBiscuitSource;
    private ulong m01sBiscuitPrevTarget;
    internal int m01sBiscuitCasts;

    // QuadrupleCrossingProtean & AOE
    internal Vector3? m01sProteanOrigin;
    private DateTime m01sProteanAct;
    private BozjaActor? m01sProteanClone;
    private float m01sProteanJumpDir;
    private ulong m01sProteanForbidden;
    internal int m01sProteanCasts;
    private readonly List<EwExBait> m01sProteanBaits = [];
    private readonly List<(BozjaCast Cast, bool Danger)> m01sCrossingAoes = [];
    private bool m01sCrossingReady;
    internal int m01sCrossingAoeCasts;

    // OneTwoPaw / LeapingOneTwoPaw
    private readonly List<BozjaCast> m01sOneTwoBoss = [];
    internal int m01sOneTwoBossCasts;
    private readonly List<BozjaCast> m01sOneTwoShade = [];
    private float m01sOneTwoShadeFirstDir;
    internal int m01sOneTwoShadeCasts;
    internal readonly List<BozjaCast> m01sLeapingAoes = [];
    private float m01sLeapingJumpDir;
    private float m01sLeapingFirstDir;
    private BozjaActor? m01sLeapingClone;
    internal int m01sLeapingCasts;

    // Stacks / Spreads / LineStacks
    private readonly List<EwExStackEntry> m01sQuadBossStacks = [];
    internal int m01sQuadBossFinished;
    private readonly List<EwExStackEntry> m01sDoubleBossStacks = [];
    internal int m01sDoubleBossFinished;
    private readonly List<EwExStackEntry> m01sQuadShadeStacks = [];
    internal int m01sQuadShadeFinished;
    private readonly List<EwExStackEntry> m01sDoubleShadeStacks = [];
    internal int m01sDoubleShadeFinished;
    private readonly List<EwExSpreadEntry> m01sNailSpreads = [];
    internal int m01sNailFinished;
    private readonly FtbLineStackState m01sTearState = new(34722u, 38020u, 5d, 100f, 3f, 1, 4, 1);
    private readonly FtbLineStackState m01sOvershadowState = new(26708u, 38040u, 5.1d, 100f, 2.5f, 7, 8, 1);

    // Mouser
    private readonly List<(BozjaCast Cast, bool Danger)> m01sMouserAoes = [];
    private bool m01sMouserEnrage;
    internal int m01sMouserNumCasts;

    // ElevateAndEviscerate & Shockwave
    private BozjaActor? m01sElevateNextTarget;
    private BozjaActor? m01sElevateTarget;
    private BozjaActor? m01sElevateLastTarget;
    private DateTime m01sElevateDeadline;
    private float m01sElevateKbDist;
    private Vector3 m01sElevateCache;
    internal int m01sElevateCasts;
    private BozjaCast? m01sElevateImpactAoe;

    // GrimalkinGale / SplinteringNails / RainingCats / PredaceousPounce
    private readonly List<(BozjaActor Source, Vector3 Origin, DateTime Activation)> m01sGrimalkinKbs = [];
    internal int m01sGrimalkinKbCasts;
    private readonly List<EwExSpreadEntry> m01sGrimalkinSpreads = [];
    internal int m01sGrimalkinSpreadFinished;
    private BozjaActor? m01sNailsSource;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> m01sRainingTethers = [];
    private DateTime m01sRainingTetherAct;
    private ulong m01sRainingForbidden;
    internal int m01sRainingCasts;
    private readonly List<EwExStackEntry> m01sRainingStacks = [];
    private DateTime m01sRainingStackAct;
    internal readonly List<(BozjaCast Cast, bool Danger)> m01sPounceAoes = [];
    internal int m01sPounceCasts;

    private void ClearM01S()
    {
        m01sDamagedMask = 0;
        m01sDestroyedMask = 0;
        m01sCustomArena = false;
        m01sPoly = ClipperPolygon.Empty;
        m01sBiscuitSource = null;
        m01sBiscuitPrevTarget = 0;
        m01sBiscuitCasts = 0;
        m01sProteanOrigin = null;
        m01sProteanAct = default;
        m01sProteanClone = null;
        m01sProteanJumpDir = 0f;
        m01sProteanForbidden = 0;
        m01sProteanCasts = 0;
        m01sProteanBaits.Clear();
        m01sCrossingAoes.Clear();
        m01sCrossingReady = false;
        m01sCrossingAoeCasts = 0;
        m01sOneTwoBoss.Clear();
        m01sOneTwoBossCasts = 0;
        m01sOneTwoShade.Clear();
        m01sOneTwoShadeFirstDir = 0f;
        m01sOneTwoShadeCasts = 0;
        m01sLeapingAoes.Clear();
        m01sLeapingJumpDir = 0f;
        m01sLeapingFirstDir = 0f;
        m01sLeapingClone = null;
        m01sLeapingCasts = 0;
        m01sQuadBossStacks.Clear();
        m01sQuadBossFinished = 0;
        m01sDoubleBossStacks.Clear();
        m01sDoubleBossFinished = 0;
        m01sQuadShadeStacks.Clear();
        m01sQuadShadeFinished = 0;
        m01sDoubleShadeStacks.Clear();
        m01sDoubleShadeFinished = 0;
        m01sNailSpreads.Clear();
        m01sNailFinished = 0;
        m01sTearState.Clear();
        m01sOvershadowState.Clear();
        m01sMouserAoes.Clear();
        m01sMouserEnrage = false;
        m01sMouserNumCasts = 0;
        m01sElevateNextTarget = m01sElevateTarget = m01sElevateLastTarget = null;
        m01sElevateDeadline = default;
        m01sElevateKbDist = 0f;
        m01sElevateCache = default;
        m01sElevateCasts = 0;
        m01sElevateImpactAoe = null;
        m01sGrimalkinKbs.Clear();
        m01sGrimalkinKbCasts = 0;
        m01sGrimalkinSpreads.Clear();
        m01sGrimalkinSpreadFinished = 0;
        m01sNailsSource = null;
        m01sRainingTethers.Clear();
        m01sRainingTetherAct = default;
        m01sRainingForbidden = 0;
        m01sRainingCasts = 0;
        m01sRainingStacks.Clear();
        m01sRainingStackAct = default;
        m01sPounceAoes.Clear();
        m01sPounceCasts = 0;
    }

    private void ClearM01SRule(string name)
    {
        switch (name)
        {
            case "BiscuitMaker":
                m01sBiscuitSource = null;
                m01sBiscuitPrevTarget = 0;
                m01sBiscuitCasts = 0;
                break;
            case "QuadrupleCrossingProtean":
                m01sProteanOrigin = null;
                m01sProteanAct = default;
                m01sProteanClone = null;
                m01sProteanJumpDir = 0f;
                m01sProteanForbidden = 0;
                m01sProteanCasts = 0;
                m01sProteanBaits.Clear();
                break;
            case "QuadrupleCrossingAOE":
                m01sCrossingAoes.Clear();
                m01sCrossingReady = false;
                m01sCrossingAoeCasts = 0;
                break;
            case "OneTwoPawBoss":
                m01sOneTwoBoss.Clear();
                m01sOneTwoBossCasts = 0;
                break;
            case "OneTwoPawShade":
                m01sOneTwoShade.Clear();
                m01sOneTwoShadeFirstDir = 0f;
                m01sOneTwoShadeCasts = 0;
                break;
            case "LeapingOneTwoPaw":
                m01sLeapingAoes.Clear();
                m01sLeapingJumpDir = 0f;
                m01sLeapingFirstDir = 0f;
                m01sLeapingClone = null;
                m01sLeapingCasts = 0;
                break;
            case "QuadrupleSwipeBoss":
                m01sQuadBossStacks.Clear();
                m01sQuadBossFinished = 0;
                break;
            case "DoubleSwipeBoss":
                m01sDoubleBossStacks.Clear();
                m01sDoubleBossFinished = 0;
                break;
            case "QuadrupleSwipeShade":
                m01sQuadShadeStacks.Clear();
                m01sQuadShadeFinished = 0;
                break;
            case "DoubleSwipeShade":
                m01sDoubleShadeStacks.Clear();
                m01sDoubleShadeFinished = 0;
                break;
            case "Nailchipper":
                m01sNailSpreads.Clear();
                m01sNailFinished = 0;
                break;
            case "TempestuousTear":
                m01sTearState.Clear();
                break;
            case "Overshadow":
                m01sOvershadowState.Clear();
                break;
            case "Mouser":
                m01sMouserAoes.Clear();
                m01sMouserEnrage = false;
                m01sMouserNumCasts = 0;
                break;
            case "ElevateAndEviscerate":
                m01sElevateNextTarget = m01sElevateTarget = m01sElevateLastTarget = null;
                m01sElevateDeadline = default;
                m01sElevateKbDist = 0f;
                m01sElevateCache = default;
                m01sElevateCasts = 0;
                break;
            case "ElevateAndEviscerateShockwave":
                m01sElevateImpactAoe = null;
                break;
            case "GrimalkinGaleShockwave":
                m01sGrimalkinKbs.Clear();
                m01sGrimalkinKbCasts = 0;
                break;
            case "GrimalkinGaleSpread":
                m01sGrimalkinSpreads.Clear();
                m01sGrimalkinSpreadFinished = 0;
                break;
            case "SplinteringNails":
                m01sNailsSource = null;
                break;
            case "RainingCatsTether":
                m01sRainingTethers.Clear();
                m01sRainingTetherAct = default;
                m01sRainingForbidden = 0;
                m01sRainingCasts = 0;
                break;
            case "RainingCatsStack":
                m01sRainingStacks.Clear();
                m01sRainingStackAct = default;
                break;
            case "PredaceousPounce":
                m01sPounceAoes.Clear();
                m01sPounceCasts = 0;
                break;
        }
    }

    private void ReplayM01SRule(BozjaRule rule)
    {
        if (rule.Component == "OneTwoPawShade" && Primary != null && Primary.Cast is { ActionId: 37942u or 37945u } pc)
            StartM01S(Primary, rule, pc);
        if (rule.Component == "ElevateAndEviscerateShockwave" && m01sElevateTarget != null)
        {
            // No delayed init needed beyond existing m01sElevate* fields
        }
        if (rule.Component == "RainingCatsTether")
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.ObservedTether.Id == 89u && a.ObservedTether.Target != 0)
                    M01STether(a, a.ObservedTether, false, rule);
    }

    private void M01SUpdateArenaBounds()
    {
        var mask = m01sDestroyedMask == 0xFFFFu ? 0u : (uint)m01sDestroyedMask;
        var (shape, center, radius, poly, _) = BlackCatNormalArena.Build(mask);
        Arena = shape;
        Center = center;
        dtSavSampleRadius = radius;
        m01sPoly = poly;
        m01sCustomArena = mask != 0u;
    }

    private Vector3 M01SStopAfterWallEnd(Vector3 from, float dirX, float dirZ, float maxDist)
    {
        var ray = m01sCustomArena
            ? m01sPoly.Raycast(from.X - Center.X, from.Z - Center.Z, dirX, dirZ)
            : DtSavRaycastSquare(from.X - Center.X, from.Z - Center.Z, dirX, dirZ, 20f);
        var dist = MathF.Min(maxDist, ray + M01SMaxIntersectionError);
        return from + new Vector3(dist * dirX, 0f, dist * dirZ);
    }

    private void UpdateM01S()
    {
        if (DtSavHas("QuadrupleCrossingProtean"))
        {
            m01sProteanBaits.Clear();
            if (m01sProteanOrigin is { } origin && m01sProteanAct != default && Primary != null)
            {
                var living = SbExLivingParty().ToArray();
                var len = living.Length;
                var distances = new (BozjaActor Actor, float DistSq)[len];
                for (var i = 0; i < len; ++i)
                    distances[i] = (living[i].Actor, DistanceSquared(living[i].Actor.Actor.Position, origin));
                var count = Math.Min(4, len);
                for (var i = 0; i < count; ++i)
                {
                    var sel = i;
                    for (var j = i + 1; j < len; ++j)
                        if (distances[j].DistSq < distances[sel].DistSq)
                            sel = j;
                    if (sel != i) (distances[sel], distances[i]) = (distances[i], distances[sel]);
                    var target = distances[i].Actor;
                    var dx = target.Actor.Position.X - origin.X;
                    var dz = target.Actor.Position.Z - origin.Z;
                    m01sProteanBaits.Add(new(Primary, target, M01SProteanCone, m01sProteanAct,
                        CustomRotation: DtSavAngleFromDir(dx, dz),
                        Offset: origin - Primary.Actor.Position));
                }
            }
        }

        if (DtSavHas("ElevateAndEviscerate"))
        {
            if (m01sElevateTarget != null && m01sElevateKbDist > 0f)
            {
                var from = m01sElevateTarget.Actor.Position with { Y = 0f };
                var (sin, cos) = ((float, float))Math.SinCos(m01sElevateTarget.Actor.Rotation);
                m01sElevateCache = M01SStopAfterWallEnd(from, sin, cos, m01sElevateKbDist);
            }
            else if (m01sElevateTarget != null)
            {
                m01sElevateCache = m01sElevateTarget.Actor.Position;
            }
        }

        if (DtSavHas("ElevateAndEviscerateShockwave") && m01sElevateImpactAoe != null && m01sElevateTarget is { Actor.Dead: true })
            m01sElevateImpactAoe = null;

        if (DtSavHas("RainingCatsStack"))
        {
            m01sRainingStacks.Clear();
            if (m01sRainingStackAct != default && Primary != null)
            {
                var tetherMask = m01sRainingTethers.Aggregate(0UL, (mask, t) =>
                {
                    var s = ViewerSlot(t.Target);
                    return s is >= 0 and < 64 ? mask | (1UL << s) : mask;
                });
                BozjaActor? closest = null, farthest = null;
                var minD = float.MaxValue;
                var maxD = float.MinValue;
                var bossPos = Primary.Actor.Position;
                foreach (var (_, a) in SbExLivingParty())
                {
                    var d = DistanceSquared(a.Actor.Position, bossPos);
                    if (d < minD) { minD = d; closest = a; }
                    if (d > maxD) { maxD = d; farthest = a; }
                }
                if (closest != null) m01sRainingStacks.Add(new(closest, 4f, m01sRainingStackAct, 3, int.MaxValue, tetherMask));
                if (farthest != null) m01sRainingStacks.Add(new(farthest, 4f, m01sRainingStackAct, 3, int.MaxValue, tetherMask));
            }
        }
    }

    private void M01SActorCreated(BozjaActor actor)
    {
        if (DtSavHas("QuadrupleCrossingProtean") && actor.Actor.Oid == 0x432Bu
            && Primary != null && Primary.ObservedTether.Target == actor.Actor.Id)
        {
            m01sProteanOrigin = actor.Actor.Position;
            var dx = actor.Actor.Position.X - Primary.Actor.Position.X;
            var dz = actor.Actor.Position.Z - Primary.Actor.Position.Z;
            var facing = Primary.Cast?.Rotation ?? Primary.Actor.Rotation;
            m01sProteanJumpDir = DtSavAngleFromDir(dx, dz) - facing;
        }
    }

    private void M01STether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        if (cancel)
        {
            if ((onlyRule == null || onlyRule.Component == "RainingCatsTether")
                && DtSavHas("RainingCatsTether") && tether.Id == 89u)
                m01sRainingTethers.RemoveAll(x => x.Source.Actor.Id == source.Actor.Id && x.Target.Actor.Id == tether.Target);
            return;
        }
        if ((onlyRule == null || onlyRule.Component == "QuadrupleCrossingProtean")
            && DtSavHas("QuadrupleCrossingProtean") && m01sProteanCasts >= 8 && tether.Id == 102u)
        {
            if (m01sProteanClone == null)
            {
                m01sProteanClone = source;
            }
            else if (ReferenceEquals(m01sProteanClone, source))
            {
                var (sin, cos) = ((float, float))Math.SinCos(source.Actor.Rotation + m01sProteanJumpDir);
                var origin = source.Actor.Position + new Vector3(10f * sin, 0f, 10f * cos);
                m01sProteanOrigin = origin with { Y = 0f };
                m01sProteanAct = Now.AddSeconds(17d);
            }
        }

        if ((onlyRule == null || onlyRule.Component == "OneTwoPawShade")
            && DtSavHas("OneTwoPawShade") && m01sOneTwoShade.Count < 4 && tether.Id == 102u)
        {
            var rule = DtSavRule("OneTwoPawShade")!;
            var pos = SbExQuantized(source.Actor.Position);
            m01sOneTwoShade.Add(SbExMakeCast(rule, source, M01SOneTwoCone, pos, source.Actor.Rotation + m01sOneTwoShadeFirstDir, Now.AddSeconds(20.3d)));
            m01sOneTwoShade.Add(SbExMakeCast(rule, source, M01SOneTwoCone, pos, source.Actor.Rotation - m01sOneTwoShadeFirstDir, Now.AddSeconds(23.3d)));
            m01sOneTwoShade.Sort((a, b) => a.Activation.CompareTo(b.Activation));
        }

        if ((onlyRule == null || onlyRule.Component == "LeapingOneTwoPaw")
            && DtSavHas("LeapingOneTwoPaw") && tether.Id == 102u)
        {
            if (m01sLeapingClone == null)
            {
                m01sLeapingClone = source;
            }
            else if (ReferenceEquals(m01sLeapingClone, source))
            {
                var act = Now.AddSeconds(16d);
                var (sin, cos) = ((float, float))Math.SinCos(source.Actor.Rotation + m01sLeapingJumpDir);
                var origin = source.Actor.Position + new Vector3(10f * sin, 0f, 10f * cos);
                var rule = DtSavRule("LeapingOneTwoPaw")!;
                m01sLeapingAoes.Add(SbExMakeCast(rule, source, M01SOneTwoCone, origin, source.Actor.Rotation + m01sLeapingFirstDir, act));
                m01sLeapingAoes.Add(SbExMakeCast(rule, source, M01SOneTwoCone, origin, source.Actor.Rotation - m01sLeapingFirstDir, act.AddSeconds(2d)));
            }
        }

        if ((onlyRule == null || onlyRule.Component == "RainingCatsTether")
            && DtSavHas("RainingCatsTether") && tether.Id == 89u && Actors.GetValueOrDefault(tether.Target) is { } target)
        {
            if (m01sRainingTetherAct == default) m01sRainingTetherAct = Now;
            m01sRainingTethers.RemoveAll(x => ReferenceEquals(x.Source, source));
            m01sRainingTethers.Add((source, target, m01sRainingTetherAct));
        }
    }

    private void M01SMapEffect(byte index, uint state)
    {
        if (DtSavHas("ArenaChanges") && index <= 0x0F)
        {
            var bit = (ushort)(1u << index);
            switch (state)
            {
                case 0x00020001u:
                    m01sDamagedMask |= bit;
                    break;
                case 0x00200010u:
                    m01sDamagedMask &= (ushort)~bit;
                    m01sDestroyedMask |= bit;
                    break;
                case 0x01000004u or 0x00800004u or 0x00080004u:
                    m01sDamagedMask &= (ushort)~bit;
                    m01sDestroyedMask &= (ushort)~bit;
                    break;
            }
            M01SUpdateArenaBounds();
        }

        if (DtSavHas("Mouser") && index <= 0x0F && state is 0x00020001u or 0x00200010u && m01sMouserAoes.Count != 0)
            m01sMouserAoes.RemoveAt(0);
    }

    private void M01SIcon(BozjaActor actor, uint icon)
    {
        if (DtSavHas("ElevateAndEviscerate") && icon == 538u)
        {
            m01sElevateNextTarget = actor;
            if (m01sElevateDeadline != default)
            {
                m01sElevateTarget = m01sElevateNextTarget;
                m01sElevateNextTarget = null;
            }
        }
    }

    private bool StartM01S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "BiscuitMaker" when spell.ActionId == 38037u:
                m01sBiscuitSource = actor;
                break;

            case "QuadrupleCrossingProtean":
                switch (spell.ActionId)
                {
                    case 37948u:
                        m01sProteanOrigin = spell.Location;
                        m01sProteanAct = DtSavCastFinish(actor, 0.8d);
                        break;
                    case 37975u or 38959u:
                        m01sProteanAct = DtSavCastFinish(actor, 1.8d);
                        break;
                    case 38022u when m01sProteanCasts == 8:
                        var s = Actors.TryGetValue(spell.TargetId, out var ts) ? SbExSlot(ts) : -1;
                        if (s is >= 0 and < 64) m01sProteanForbidden |= 1UL << s;
                        break;
                }
                break;

            case "OneTwoPawBoss" when spell.ActionId is 37943u or 37944u or 37947u or 37946u:
                m01sOneTwoBoss.Add(SbExMakeCast(rule, actor, M01SOneTwoCone, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                if (m01sOneTwoBoss.Count == 2 && m01sOneTwoBoss[0].Activation > m01sOneTwoBoss[1].Activation)
                    (m01sOneTwoBoss[0], m01sOneTwoBoss[1]) = (m01sOneTwoBoss[1], m01sOneTwoBoss[0]);
                break;

            case "OneTwoPawShade" when spell.ActionId is 37942u or 37945u:
                m01sOneTwoShadeFirstDir = spell.ActionId == 37942u ? M01SCardinals[0] : M01SCardinals[3];
                break;

            case "LeapingOneTwoPaw" when spell.ActionId is >= 37965u and <= 37968u:
                (m01sLeapingJumpDir, m01sLeapingFirstDir) = spell.ActionId switch
                {
                    37965u => (M01SLeapAngles[0], M01SLeapAngles[1]),
                    37966u => (M01SLeapAngles[0], M01SLeapAngles[0]),
                    37967u => (M01SLeapAngles[1], M01SLeapAngles[1]),
                    _ => (M01SLeapAngles[1], M01SLeapAngles[0]),
                };
                var actLeap = DtSavCastFinish(actor, 1.8f);
                var (lsin, lcos) = ((float, float))Math.SinCos((spell.Rotation ?? actor.Actor.Rotation) + m01sLeapingJumpDir);
                var lOrigin = actor.Actor.Position + new Vector3(10f * lsin, 0f, 10f * lcos);
                m01sLeapingAoes.Add(SbExMakeCast(rule, actor, M01SOneTwoCone, lOrigin, (spell.Rotation ?? actor.Actor.Rotation) + m01sLeapingFirstDir, actLeap));
                m01sLeapingAoes.Add(SbExMakeCast(rule, actor, M01SOneTwoCone, lOrigin, (spell.Rotation ?? actor.Actor.Rotation) - m01sLeapingFirstDir, actLeap.AddSeconds(2d)));
                break;

            case "QuadrupleSwipeBoss" when spell.ActionId == 37982u && Actors.GetValueOrDefault(spell.TargetId) is { } qb:
                m01sQuadBossStacks.Add(new(qb, 4f, DtSavCastFinish(actor), 2, 2, 0));
                break;
            case "DoubleSwipeBoss" when spell.ActionId == 37984u && Actors.GetValueOrDefault(spell.TargetId) is { } db:
                m01sDoubleBossStacks.Add(new(db, 5f, DtSavCastFinish(actor), 4, 4, 0));
                break;
            case "QuadrupleSwipeShade" when spell.ActionId == 38016u && Actors.GetValueOrDefault(spell.TargetId) is { } qs:
                m01sQuadShadeStacks.Add(new(qs, 4f, DtSavCastFinish(actor), 2, 2, 0));
                break;
            case "DoubleSwipeShade" when spell.ActionId == 38018u && Actors.GetValueOrDefault(spell.TargetId) is { } ds:
                m01sDoubleShadeStacks.Add(new(ds, 5f, DtSavCastFinish(actor), 4, 4, 0));
                break;
            case "Nailchipper" when spell.ActionId == 38022u && Actors.GetValueOrDefault(spell.TargetId) is { } nt:
                m01sNailSpreads.Add(new(nt, 5f, DtSavCastFinish(actor)));
                break;

            case "Mouser":
                if (spell.ActionId is 37955u or 39276u)
                    m01sMouserAoes.Add((SbExMakeCast(rule, actor, M01SMouserRect, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Now.AddSeconds(9.7d)), false));
                else if (spell.ActionId == 39822u)
                    m01sMouserEnrage = true;
                break;

            case "ElevateAndEviscerate" when spell.ActionId is 37958u or 37960u:
                m01sElevateDeadline = DtSavCastFinish(actor, 1.8d);
                m01sElevateKbDist = spell.ActionId == 37958u ? 10f : 0f;
                if (m01sElevateNextTarget != null)
                {
                    m01sElevateTarget = m01sElevateNextTarget;
                    m01sElevateNextTarget = null;
                }
                break;

            case "GrimalkinGaleShockwave" when spell.ActionId == 37964u:
                m01sGrimalkinKbs.Add((actor, spell.Location with { Y = 0f }, DtSavCastFinish(actor)));
                break;
            case "GrimalkinGaleSpread" when spell.ActionId == 39812u && Actors.GetValueOrDefault(spell.TargetId) is { } gs:
                m01sGrimalkinSpreads.Add(new(gs, 5f, DtSavCastFinish(actor)));
                break;

            case "SplinteringNails" when spell.ActionId == 38041u:
                m01sNailsSource = actor;
                break;

            case "RainingCatsStack" when spell.ActionId is 39611u or 39612u or 39613u:
                m01sRainingStackAct = DtSavCastFinish(actor, 0.8f);
                break;

            case "PredaceousPounce":
                void AddPounce(GeometryTemplate shape, Vector3 pos, float rot)
                {
                    m01sPounceAoes.Add((SbExMakeCast(rule, actor, shape, pos, rot, DtSavCastFinish(actor)), false));
                    if (m01sPounceAoes.Count == 12)
                    {
                        m01sPounceAoes.Sort((a, b) => a.Cast.Activation.CompareTo(b.Cast.Activation));
                        for (var i = 0; i < 12; ++i)
                            m01sPounceAoes[i] = (m01sPounceAoes[i].Cast with { Activation = Now.AddSeconds(13.5d + i * 0.5d) }, false);
                    }
                }
                switch (spell.ActionId)
                {
                    case >= 38026u and <= 38034u when (spell.ActionId & 1u) == 0u:
                    case 39632u:
                        var dir = spell.Location - actor.Actor.Position;
                        var len = MathF.Sqrt(dir.X * dir.X + dir.Z * dir.Z);
                        AddPounce(RayRectangleTemplate.Symmetric(6f, len), actor.Actor.Position, DtSavAngleFromDir(dir.X, dir.Z));
                        break;
                    case >= 38027u and <= 38035u when (spell.ActionId & 1u) == 1u:
                    case 39633u:
                        AddPounce(M01SPounceCircle, spell.Location, 0f);
                        break;
                }
                break;
        }
        return true;
    }

    private bool FinishM01S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "OneTwoPawBoss" when spell.ActionId is 37943u or 37944u or 37947u or 37946u:
                ++m01sOneTwoBossCasts;
                if (m01sOneTwoBoss.Count != 0) m01sOneTwoBoss.RemoveAt(0);
                break;
            case "OneTwoPawShade" when spell.ActionId is 37989u or 37990u or 37993u or 37992u:
                ++m01sOneTwoShadeCasts;
                if (m01sOneTwoShade.Count != 0) m01sOneTwoShade.RemoveAt(0);
                break;
            case "LeapingOneTwoPaw" when spell.ActionId is 37970u or 37971u or 37974u or 37973u or 38004u or 38005u or 38008u or 38007u:
                ++m01sLeapingCasts;
                if (m01sLeapingAoes.Count != 0) m01sLeapingAoes.RemoveAt(0);
                break;
            case "QuadrupleSwipeBoss" when spell.ActionId == 37982u:
                var iqb = m01sQuadBossStacks.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (iqb >= 0) { ++m01sQuadBossFinished; m01sQuadBossStacks.RemoveAt(iqb); }
                break;
            case "DoubleSwipeBoss" when spell.ActionId == 37984u:
                var idb = m01sDoubleBossStacks.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (idb >= 0) { ++m01sDoubleBossFinished; m01sDoubleBossStacks.RemoveAt(idb); }
                break;
            case "QuadrupleSwipeShade" when spell.ActionId == 38016u:
                var iqs = m01sQuadShadeStacks.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (iqs >= 0) { ++m01sQuadShadeFinished; m01sQuadShadeStacks.RemoveAt(iqs); }
                break;
            case "DoubleSwipeShade" when spell.ActionId == 38018u:
                var ids = m01sDoubleShadeStacks.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (ids >= 0) { ++m01sDoubleShadeFinished; m01sDoubleShadeStacks.RemoveAt(ids); }
                break;
            case "Nailchipper" when spell.ActionId == 38022u:
                var ins = m01sNailSpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (ins >= 0) { ++m01sNailFinished; m01sNailSpreads.RemoveAt(ins); }
                break;
            case "GrimalkinGaleShockwave" when spell.ActionId == 37964u:
                ++m01sGrimalkinKbCasts;
                m01sGrimalkinKbs.RemoveAll(k => ReferenceEquals(k.Source, actor));
                break;
            case "GrimalkinGaleSpread" when spell.ActionId == 39812u:
                if (DtSavHas("ArenaChanges"))
                {
                    m01sDamagedMask = 0;
                    m01sDestroyedMask = 0;
                    M01SUpdateArenaBounds();
                }
                var igs = m01sGrimalkinSpreads.FindIndex(s => s.Target.Actor.Id == spell.TargetId);
                if (igs >= 0) { ++m01sGrimalkinSpreadFinished; m01sGrimalkinSpreads.RemoveAt(igs); }
                break;
        }
        return true;
    }

    private void M01SEffect(BozjaActor caster, uint action, ulong[] targets)
    {
        if (DtSavHas("BiscuitMaker") && action is 38037u or 38038u)
        {
            ++m01sBiscuitCasts;
            m01sBiscuitPrevTarget = targets.Length != 0 ? targets[0] : m01sBiscuitPrevTarget;
        }

        if (DtSavHas("QuadrupleCrossingProtean") && action is 37951u or 37979u or 38013u)
        {
            if (m01sProteanCasts == 8) m01sProteanForbidden = 0;
            m01sProteanAct = Now.AddSeconds(3d);
            foreach (var tid in targets)
            {
                var s = Actors.TryGetValue(tid, out var ta) ? SbExSlot(ta) : -1;
                if (s is >= 0 and < 64) m01sProteanForbidden |= 1UL << s;
            }
            if (++m01sProteanCasts is 8 or 16)
            {
                m01sProteanOrigin = null;
                m01sProteanForbidden = 0;
            }
        }

        if (DtSavHas("QuadrupleCrossingAOE"))
        {
            if (action is 37951u or 37979u or 38013u)
            {
                var rule = DtSavRule("QuadrupleCrossingAOE")!;
                m01sCrossingAoes.Add((SbExMakeCast(rule, caster, M01SProteanCone,
                    SbExQuantized(caster.Actor.Position), caster.Actor.Rotation, Now.AddSeconds(5.9d)), m01sCrossingAoes.Count < 4));
                if (m01sCrossingAoes.Count == 8) m01sCrossingReady = true;
            }
            else if (action is 37952u or 37980u or 38014u)
            {
                ++m01sCrossingAoeCasts;
                if (m01sCrossingAoes.Count != 0) m01sCrossingAoes.RemoveAt(0);
            }
        }

        if (DtSavHas("TempestuousTear"))
            FtbLineStackEffect(caster, action, targets.Length != 0 ? targets[0] : 0, m01sTearState);
        if (DtSavHas("Overshadow"))
            FtbLineStackEffect(caster, action, targets.Length != 0 ? targets[0] : 0, m01sOvershadowState);

        if (DtSavHas("Mouser") && action == 37956u)
            ++m01sMouserNumCasts;

        if (DtSavHas("ElevateAndEviscerateShockwave"))
        {
            if (action is 37961u or 37959u && Arena.Contains(m01sElevateCache, 0f))
            {
                var rule = DtSavRule("ElevateAndEviscerateShockwave")!;
                var cellIdx = BlackCatNormalArena.CellIndex(m01sElevateCache);
                m01sElevateImpactAoe = SbExMakeCast(rule, caster, M01SElevateRect, BlackCatNormalArena.CellCenter(cellIdx), 0f,
                    Now.AddSeconds(m01sElevateKbDist == 0f ? 1.4d : 3.6d));
            }
            else if (action is 39252u or 39251u)
            {
                m01sElevateImpactAoe = null;
            }
        }

        if (DtSavHas("ElevateAndEviscerate"))
        {
            if (action is 37961u or 37959u)
                m01sElevateLastTarget = m01sElevateTarget;
            else if (action == 37962u)
            {
                ++m01sElevateCasts;
                m01sElevateTarget = null;
                m01sElevateDeadline = default;
                m01sElevateKbDist = 0f;
            }
        }

        if (DtSavHas("SplinteringNails") && action == 38042u)
            m01sNailsSource = null;

        if (DtSavHas("RainingCatsTether") && action == 38045u)
        {
            ++m01sRainingCasts;
            foreach (var tid in targets)
            {
                var s = Actors.TryGetValue(tid, out var tr) ? SbExSlot(tr) : -1;
                if (s is >= 0 and < 64) m01sRainingForbidden |= 1UL << s;
            }
        }

        if (DtSavHas("RainingCatsStack") && action == 38047u)
            m01sRainingStackAct = default;

        if (DtSavHas("PredaceousPounce") && action is 39704u or 39270u or 39709u or 38025u)
        {
            ++m01sPounceCasts;
            if (m01sPounceAoes.Count != 0) m01sPounceAoes.RemoveAt(0);
        }
    }

    private int M01SEffectiveRole(BozjaActor a) => EwExTank(a) ? 0 : EwExHealer(a) ? 1 : 2;

    private IEnumerable<BozjaAoe> M01SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "QuadrupleCrossingProtean":
                foreach (var a in EwExBaitVisible(viewer, rule, m01sProteanBaits, false, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "QuadrupleCrossingAOE" when m01sCrossingReady:
                var max = Math.Min(4, m01sCrossingAoes.Count);
                for (var i = 0; i < m01sCrossingAoes.Count; ++i)
                    yield return new(m01sCrossingAoes[i].Cast, m01sCrossingAoes[i].Danger, i < max);
                break;
            case "OneTwoPawBoss" when m01sOneTwoBoss.Count != 0:
                var pounce = DtSavHas("PredaceousPounce") && m01sPounceAoes.Count != 0;
                var otMax = pounce ? 1 : Math.Min(2, m01sOneTwoBoss.Count);
                for (var i = 0; i < otMax; ++i)
                    yield return new(m01sOneTwoBoss[i], i == 0 && m01sOneTwoBoss.Count == 2, i == 0);
                break;
            case "OneTwoPawShade" when m01sOneTwoShade.Count != 0:
                var otsMax = Math.Min(2, m01sOneTwoShade.Count);
                for (var i = 0; i < otsMax; ++i)
                    yield return new(m01sOneTwoShade[i], false);
                break;
            case "LeapingOneTwoPaw":
                for (var i = 0; i < m01sLeapingAoes.Count; ++i)
                    yield return new(m01sLeapingAoes[i], i == 0 && m01sLeapingAoes.Count == 2, i == 0);
                break;
            case "TempestuousTear":
                foreach (var a in FtbLineStackVisible(viewer, rule, m01sTearState))
                    yield return a;
                break;
            case "Overshadow":
                foreach (var a in FtbLineStackVisible(viewer, rule, m01sOvershadowState))
                    yield return a;
                break;
            case "Mouser" when m01sMouserAoes.Count != 0:
                var mDanger = m01sMouserEnrage ? 4 : m01sMouserNumCasts > 23 ? 2 : 3;
                var mAoe = m01sMouserEnrage ? 4 : m01sMouserNumCasts > 20 ? 4 : 6;
                var mMax = Math.Min(mDanger + mAoe, m01sMouserAoes.Count);
                if (m01sMouserAoes.Count > mDanger)
                    for (var i = 0; i < mDanger; ++i)
                        m01sMouserAoes[i] = (m01sMouserAoes[i].Cast, true);
                for (var i = 0; i < mMax; ++i)
                    yield return new(m01sMouserAoes[i].Cast, m01sMouserAoes[i].Danger);
                break;
            case "ElevateAndEviscerateShockwave":
                if (m01sElevateTarget != null && !ReferenceEquals(m01sElevateTarget, viewer) && Primary != null)
                {
                    var cell = BlackCatNormalArena.CellCenter(BlackCatNormalArena.CellIndex(m01sElevateTarget.Actor.Position));
                    yield return new(SbExMakeCast(rule, Primary, M01SElevateCross, cell, 0f, m01sElevateDeadline.AddSeconds(3.2d)), false);
                    if (m01sElevateKbDist == 0f)
                        yield return new(SbExMakeCast(rule, Primary, M01SElevateRect, cell, 0f, m01sElevateDeadline.AddSeconds(2d)), false);
                    else if (m01sElevateKbDist == 10f && Arena.Contains(m01sElevateCache, 0f))
                        yield return new(SbExMakeCast(rule, Primary, M01SElevateRect,
                            BlackCatNormalArena.CellCenter(BlackCatNormalArena.CellIndex(m01sElevateCache)), 0f, m01sElevateDeadline.AddSeconds(4.2d)), false);
                }
                if (m01sElevateImpactAoe != null && !ReferenceEquals(m01sElevateLastTarget, viewer))
                    yield return new(m01sElevateImpactAoe, false);
                break;
            case "ElevateAndEviscerateHint":
                if (m01sElevateTarget != null && ReferenceEquals(m01sElevateTarget, viewer) && Primary != null)
                {
                    for (var i = 0; i < 16; ++i)
                        if ((m01sDamagedMask & (1 << i)) != 0)
                            yield return new(SbExMakeCast(rule, Primary, M01SElevateRect, BlackCatNormalArena.CellCenter(i), 0f, default), false, Risky: false);
                }
                break;
            case "RainingCatsTether":
                foreach (var (s, t, act) in m01sRainingTethers)
                    if (!s.Actor.Dead && !ReferenceEquals(t, viewer))
                        yield return new(SbExMakeCast(rule, s, M01SRainingCone, s.Actor.Position,
                            DtSavAngleFromDir(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z), act), false);
                break;
            case "PredaceousPounce":
                var pDanger = m01sPounceAoes.Count >= 3;
                for (var i = 0; i < m01sPounceAoes.Count; ++i)
                    yield return new(m01sPounceAoes[i].Cast, pDanger && i < 2);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M01SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "QuadrupleCrossingProtean":
                foreach (var o in EwExBaitOutlines(viewer, rule, m01sProteanBaits, false, false))
                    yield return o;
                break;
            case "QuadrupleSwipeBoss":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m01sQuadBossStacks, []))
                    yield return o;
                break;
            case "DoubleSwipeBoss":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m01sDoubleBossStacks, []))
                    yield return o;
                break;
            case "QuadrupleSwipeShade":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m01sQuadShadeStacks, []))
                    yield return o;
                break;
            case "DoubleSwipeShade":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m01sDoubleShadeStacks, []))
                    yield return o;
                break;
            case "Nailchipper":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m01sNailSpreads))
                    yield return o;
                break;
            case "TempestuousTear":
                break;
            case "Overshadow":
                break;
            case "GrimalkinGaleSpread":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m01sGrimalkinSpreads))
                    yield return o;
                break;
            case "SplinteringNails":
                if (m01sNailsSource != null && !ReferenceEquals(m01sElevateTarget, viewer))
                    yield return (SbExMakeCast(rule, m01sNailsSource, M01SNailsCone, m01sNailsSource.Actor.Position,
                        DtSavAngleFromDir(viewer.Actor.Position.X - m01sNailsSource.Actor.Position.X, viewer.Actor.Position.Z - m01sNailsSource.Actor.Position.Z), default), false);
                break;
            case "RainingCatsTether":
                foreach (var (s, t, act) in m01sRainingTethers)
                    if (!s.Actor.Dead && ReferenceEquals(t, viewer))
                        yield return (SbExMakeCast(rule, s, M01SRainingCone, s.Actor.Position,
                            DtSavAngleFromDir(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z), act), false);
                break;
            case "RainingCatsStack":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m01sRainingStacks, []))
                    yield return o;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M01SForegroundLines(BozjaRule rule)
    {
        if (rule.Component == "RainingCatsTether")
            foreach (var (s, t, _) in m01sRainingTethers)
                if (!s.Actor.Dead)
                    yield return (s.Actor.Position, t.Actor.Position, false);
    }

    private IEnumerable<(Vector3 Position, float Rotation, bool Safe, bool IsObject)> M01SForegroundObjects(BozjaRule rule)
    {
        if (rule.Component == "QuadrupleCrossingProtean" && m01sProteanClone != null && m01sProteanBaits.Count == 0)
        {
            var (sin, cos) = ((float, float))Math.SinCos(m01sProteanClone.Actor.Rotation + m01sProteanJumpDir);
            yield return (m01sProteanClone.Actor.Position + new Vector3(10f * sin, 0f, 10f * cos), m01sProteanClone.Actor.Rotation, false, true);
        }
        else if (rule.Component == "LeapingOneTwoPaw" && m01sLeapingClone != null && m01sLeapingCasts >= m01sLeapingAoes.Count)
        {
            var (sin, cos) = ((float, float))Math.SinCos(m01sLeapingClone.Actor.Rotation + m01sLeapingJumpDir);
            yield return (m01sLeapingClone.Actor.Position + new Vector3(10f * sin, 0f, 10f * cos), m01sLeapingClone.Actor.Rotation, false, true);
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M01SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "QuadrupleSwipeBoss":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m01sQuadBossStacks, [])) yield return p;
                break;
            case "DoubleSwipeBoss":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m01sDoubleBossStacks, [])) yield return p;
                break;
            case "QuadrupleSwipeShade":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m01sQuadShadeStacks, [])) yield return p;
                break;
            case "DoubleSwipeShade":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m01sDoubleShadeStacks, [])) yield return p;
                break;
            case "Nailchipper":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m01sNailSpreads)) yield return p;
                break;
            case "TempestuousTear":
                foreach (var p in DtSavLineStackImportantPlayers(viewer, m01sTearState)) yield return p;
                break;
            case "Overshadow":
                foreach (var p in DtSavLineStackImportantPlayers(viewer, m01sOvershadowState)) yield return p;
                break;
            case "ElevateAndEviscerate":
                if (m01sElevateTarget != null) yield return (m01sElevateTarget, true, false);
                break;
            case "GrimalkinGaleSpread":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m01sGrimalkinSpreads)) yield return p;
                break;
            case "SplinteringNails" when m01sNailsSource != null && !ReferenceEquals(m01sElevateTarget, viewer):
                var pcRole = M01SEffectiveRole(viewer);
                foreach (var (_, p) in SbExLivingParty())
                    if (!ReferenceEquals(p, viewer) && !ReferenceEquals(p, m01sElevateTarget) && M01SEffectiveRole(p) != pcRole)
                        yield return (p, false, true);
                break;
            case "RainingCatsTether":
                var vSlot = ViewerSlot(viewer);
                foreach (var (_, a) in SbExLivingParty())
                {
                    if (ReferenceEquals(a, viewer)) continue;
                    if (m01sRainingTethers.Any(t => ReferenceEquals(t.Target, a)))
                        yield return (a, true, false);
                    else if (vSlot >= 0 && vSlot < 64 && (m01sRainingForbidden & (1UL << vSlot)) != 0)
                        yield return (a, false, false);
                }
                break;
            case "RainingCatsStack":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m01sRainingStacks, [])) yield return p;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M01SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "ElevateAndEviscerate" && ReferenceEquals(viewer, m01sElevateTarget) && m01sElevateKbDist > 0f)
        {
            var from = viewer.Actor.Position with { Y = 0f };
            var (sin, cos) = ((float, float))Math.SinCos(viewer.Actor.Rotation);
            yield return (from, M01SStopAfterWallEnd(from, sin, cos, m01sElevateKbDist));
        }
        else if (rule.Component == "GrimalkinGaleShockwave" && m01sGrimalkinKbs.Count != 0)
        {
            var act = m01sGrimalkinKbs[0].Activation;
            if (EwExIsKnockbackImmune(viewer, act)) yield break;
            var from = viewer.Actor.Position with { Y = 0f };
            for (var i = 0; i < m01sGrimalkinKbs.Count; ++i)
            {
                var origin = m01sGrimalkinKbs[i].Origin;
                var dx = from.X - origin.X;
                var dz = from.Z - origin.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                if (len < 1e-4f) continue;
                yield return (from, M01SStopAfterWallEnd(from, dx / len, dz / len, 21f));
            }
        }
    }

    private IEnumerable<BozjaHint> M01SHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BiscuitMaker" when m01sBiscuitSource != null && EwExTank(viewer) && m01sBiscuitSource.Actor.TargetId == m01sBiscuitPrevTarget:
                yield return new(m01sBiscuitPrevTarget != viewer.Actor.Id ? "Provoke!" : "Pass aggro!", true);
                break;
            case "QuadrupleCrossingProtean":
                foreach (var h in EwExBaitHints(viewer, m01sProteanBaits, false, m01sProteanForbidden))
                    yield return h;
                break;
            case "QuadrupleSwipeBoss":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m01sQuadBossStacks, [])) yield return h;
                break;
            case "DoubleSwipeBoss":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m01sDoubleBossStacks, [])) yield return h;
                break;
            case "QuadrupleSwipeShade":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m01sQuadShadeStacks, [])) yield return h;
                break;
            case "DoubleSwipeShade":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m01sDoubleShadeStacks, [])) yield return h;
                break;
            case "Nailchipper":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m01sNailSpreads)) yield return h;
                break;
            case "TempestuousTear":
                foreach (var h in FtbLineStackHints(viewer, m01sTearState)) yield return h;
                break;
            case "Overshadow":
                foreach (var h in FtbLineStackHints(viewer, m01sOvershadowState)) yield return h;
                break;
            case "ElevateAndEviscerate":
                foreach (var m in M01SMovements(viewer, rule))
                    if (!Arena.Contains(m.To, 0f) || (DtSavHas("ElevateAndEviscerateHint")
                        && M01SVisible(viewer, DtSavRule("ElevateAndEviscerateHint")!).Any(a => a.Cast.Contains(m.To))))
                    {
                        yield return new("About to be knocked into danger!", true);
                        break;
                    }
                if (ReferenceEquals(viewer, m01sElevateTarget))
                {
                    var rem = Math.Max(0d, (m01sElevateDeadline - Now).TotalSeconds);
                    yield return new($"{(m01sElevateKbDist > 0f ? "Knockback" : "Hit")} in {rem:f1}s", false);
                }
                break;
            case "GrimalkinGaleShockwave":
                foreach (var m in M01SMovements(viewer, rule))
                    if (!Arena.Contains(m.To, 0f))
                    {
                        yield return new("About to be knocked into danger!", true);
                        break;
                    }
                break;
            case "GrimalkinGaleSpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m01sGrimalkinSpreads)) yield return h;
                break;
            case "SplinteringNails" when m01sNailsSource != null && !ReferenceEquals(m01sElevateTarget, viewer):
                var pcRole = M01SEffectiveRole(viewer);
                var pcRot = DtSavAngleFromDir(viewer.Actor.Position.X - m01sNailsSource.Actor.Position.X, viewer.Actor.Position.Z - m01sNailsSource.Actor.Position.Z);
                foreach (var (_, a) in SbExLivingParty())
                    if (!ReferenceEquals(a, viewer) && !ReferenceEquals(a, m01sElevateTarget) && M01SEffectiveRole(a) != pcRole
                        && SbExConeCheck(a.Actor.Position, m01sNailsSource.Actor.Position, 100f, pcRot, 25f * MathConstants.DegToRad))
                    {
                        yield return new("Spread by roles!", true);
                        break;
                    }
                break;
            case "RainingCatsTether" when m01sRainingTethers.Count != 0:
                var slot = ViewerSlot(viewer);
                var isTarget = m01sRainingTethers.Any(t => ReferenceEquals(t.Target, viewer));
                if (slot is >= 0 and < 64 && (m01sRainingForbidden & (1UL << slot)) != 0)
                {
                    yield return new(isTarget ? "Avoid baiting!" : "Bait away from raid!", isTarget);
                }
                else
                {
                    var hits = false;
                    foreach (var (s, t, _) in m01sRainingTethers)
                    {
                        if (s.Actor.Dead) continue;
                        var rot = DtSavAngleFromDir(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z);
                        if (ReferenceEquals(t, viewer))
                        {
                            foreach (var (_, p) in SbExLivingParty())
                                if (!ReferenceEquals(p, viewer) && SbExConeCheck(p.Actor.Position, s.Actor.Position, 100f, rot, 35f * MathConstants.DegToRad))
                                { hits = true; break; }
                        }
                        else if (SbExConeCheck(viewer.Actor.Position, s.Actor.Position, 100f, rot, 35f * MathConstants.DegToRad))
                            hits = true;
                        if (hits) break;
                    }
                    yield return new("Bait away from raid!", hits);
                }
                break;
            case "RainingCatsStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m01sRainingStacks, [])) yield return h;
                break;
        }
    }

    private IEnumerable<BozjaZone> M01SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "QuadrupleCrossingProtean":
                foreach (var z in EwExBaitNavigation(viewer, rule, m01sProteanBaits, false)) yield return z;
                break;
            case "QuadrupleCrossingAOE" when m01sCrossingReady:
                var max = Math.Min(4, m01sCrossingAoes.Count);
                for (var i = 0; i < max; ++i)
                {
                    var c = m01sCrossingAoes[i].Cast;
                    yield return new($"m01s/cross/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                }
                break;
            case "OneTwoPawBoss" when m01sOneTwoBoss.Count != 0:
                var c12 = m01sOneTwoBoss[0];
                yield return new("m01s/12b", rule.Component, c12.Activation, c12.Shape, c12.Origin, c12.Rotation);
                break;
            case "OneTwoPawShade" when m01sOneTwoShade.Count != 0:
                var otsMax = Math.Min(2, m01sOneTwoShade.Count);
                for (var i = 0; i < otsMax; ++i)
                {
                    var c = m01sOneTwoShade[i];
                    yield return new($"m01s/12s/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                }
                break;
            case "LeapingOneTwoPaw" when m01sLeapingAoes.Count != 0:
                var lc = m01sLeapingAoes[0];
                yield return new("m01s/12l", rule.Component, lc.Activation, lc.Shape, lc.Origin, lc.Rotation);
                break;
            case "QuadrupleSwipeBoss":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m01sQuadBossStacks, [])) yield return z;
                break;
            case "DoubleSwipeBoss":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m01sDoubleBossStacks, [])) yield return z;
                break;
            case "QuadrupleSwipeShade":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m01sQuadShadeStacks, [])) yield return z;
                break;
            case "DoubleSwipeShade":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m01sDoubleShadeStacks, [])) yield return z;
                break;
            case "Nailchipper":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m01sNailSpreads)) yield return z;
                break;
            case "TempestuousTear":
                foreach (var z in FtbLineStackNavigation(viewer, rule, m01sTearState)) yield return z;
                break;
            case "Overshadow":
                foreach (var z in FtbLineStackNavigation(viewer, rule, m01sOvershadowState)) yield return z;
                break;
            case "Mouser" when m01sMouserAoes.Count != 0:
                var mDanger = m01sMouserEnrage ? 4 : m01sMouserNumCasts > 23 ? 2 : 3;
                var mAoe = m01sMouserEnrage ? 4 : m01sMouserNumCasts > 20 ? 4 : 6;
                var mMax = Math.Min(mDanger + mAoe, m01sMouserAoes.Count);
                for (var i = 0; i < mMax; ++i)
                {
                    var c = m01sMouserAoes[i].Cast;
                    yield return new($"m01s/mouser/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                }
                break;
            case "ElevateAndEviscerateShockwave":
                if (m01sElevateTarget != null && !ReferenceEquals(m01sElevateTarget, viewer))
                {
                    var cell = BlackCatNormalArena.CellCenter(BlackCatNormalArena.CellIndex(m01sElevateTarget.Actor.Position));
                    yield return new("m01s/ees/cross", rule.Component, m01sElevateDeadline.AddSeconds(3.2d), M01SElevateCross, cell, 0f);
                    if (m01sElevateKbDist == 0f)
                        yield return new("m01s/ees/rect", rule.Component, m01sElevateDeadline.AddSeconds(2d), M01SElevateRect, cell, 0f);
                    else if (m01sElevateKbDist == 10f && Arena.Contains(m01sElevateCache, 0f))
                        yield return new("m01s/ees/rect", rule.Component, m01sElevateDeadline.AddSeconds(4.2d), M01SElevateRect,
                            BlackCatNormalArena.CellCenter(BlackCatNormalArena.CellIndex(m01sElevateCache)), 0f);
                }
                if (m01sElevateImpactAoe != null && !ReferenceEquals(m01sElevateLastTarget, viewer))
                    yield return new("m01s/ees/impact", rule.Component, m01sElevateImpactAoe.Activation, m01sElevateImpactAoe.Shape, m01sElevateImpactAoe.Origin, 0f);
                break;
            case "GrimalkinGaleSpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m01sGrimalkinSpreads)) yield return z;
                break;
            case "RainingCatsTether":
                var idx = 0;
                foreach (var (s, t, act) in m01sRainingTethers)
                {
                    if (s.Actor.Dead) continue;
                    if (!ReferenceEquals(t, viewer))
                    {
                        var rot = DtSavAngleFromDir(t.Actor.Position.X - s.Actor.Position.X, t.Actor.Position.Z - s.Actor.Position.Z);
                        yield return new($"m01s/rain/{idx++}", rule.Component, act, M01SRainingCone, s.Actor.Position, rot);
                    }
                    else
                    {
                        foreach (var (_, p) in SbExLivingParty())
                            if (!ReferenceEquals(p, viewer) && !m01sRainingTethers.Any(x => ReferenceEquals(x.Target, p)))
                            {
                                var rot = DtSavAngleFromDir(p.Actor.Position.X - s.Actor.Position.X, p.Actor.Position.Z - s.Actor.Position.Z);
                                yield return new($"m01s/rain/{idx++}", rule.Component, act, M01SRainingCone, s.Actor.Position, rot);
                            }
                    }
                }
                break;
            case "RainingCatsStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m01sRainingStacks, [])) yield return z;
                break;
            case "PredaceousPounce":
                for (var i = 0; i < m01sPounceAoes.Count; ++i)
                {
                    var c = m01sPounceAoes[i].Cast;
                    yield return new($"m01s/pounce/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> M01SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BiscuitMaker":
                foreach (var d in EwExBaitDamage([], false, "Tankbuster")) yield return d;
                break;
            case "TempestuousTear":
                foreach (var d in FtbLineStackDamage(m01sTearState)) yield return d;
                break;
            case "Overshadow":
                foreach (var d in FtbLineStackDamage(m01sOvershadowState)) yield return d;
                break;
            case "RainingCatsTether" when m01sRainingTethers.Count != 0:
                ulong mask = 0;
                foreach (var (s, t, _) in m01sRainingTethers)
                    if (!s.Actor.Dead && Actors.TryGetValue(t.Actor.Id, out var ts) && SbExSlot(ts) is >= 0 and < 64 and var slot)
                        mask |= 1UL << slot;
                if (mask != 0) yield return new(mask, m01sRainingTethers[0].Activation, "Tankbuster");
                break;
            case "RainingCatsStack":
                foreach (var d in EwExUniformStackSpreadDamage(m01sRainingStacks, [])) yield return d;
                break;
        }
    }
}
