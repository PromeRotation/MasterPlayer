using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.PilgrimsTraverse;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    // TrickReload
    private bool staticeReloadFirstStack;
    private int staticeReloadSafeSlice;
    private int staticeReloadNumLoads;

    // Trapshooting
    private int staticeTrapResolves;
    private readonly List<BozjaActor> staticeTrapStacks = [];
    private readonly List<BozjaActor> staticeTrapSpreads = [];
    private DateTime staticeTrapActivation;

    // RingARingOExplosions
    private readonly List<BozjaActor> staticeBombs = [];
    private readonly List<BozjaActor> staticeActiveBombs = [];
    private DateTime staticeBombsActivation;

    // Dartboard
    private enum StaticeDartColor { None, Red, Blue, Yellow }
    private StaticeDartColor staticeForbiddenColor;
    private ulong staticeBullseyeMask;

    // SurpriseBalloon
    private readonly List<(Vector3 Origin, DateTime Activation, long Gen)> staticeBalloonKbs = [];

    // BeguilingGlitter
    private static readonly uint[] StaticeGlitterStatuses = [3538u, 3540u, 3539u, 3541u, 1257u, 3629u];
    private readonly List<(float Dir, float Duration, DateTime Activation)>[] staticeGlitterPending = [[], [], [], []];
    private readonly DateTime[] staticeGlitterForcedEnd = new DateTime[4];
    private int staticeGlitterActiveMarches;

    // Fireworks
    private readonly BozjaActor?[] staticeTetheredAdds = new BozjaActor?[4];
    private readonly List<BozjaActor> staticeFireworkStacks = [];
    private readonly List<BozjaActor> staticeFireworkSpreads = [];
    private DateTime staticeFireworkStackAct;
    private DateTime staticeFireworkSpreadAct;

    // BurningChains
    private ulong staticeBurningChainsMask;

    // FireSpread
    private sealed class StaticeFireSeq
    {
        internal float NextRotation;
        internal int RemainingExplosions;
        internal DateTime NextActivation;
        internal long Gen;
    }
    private readonly List<StaticeFireSeq> staticeFireSeqs = [];
    private float staticeFireStepRot;

    // Fireworks1Hints
    private ulong staticeBombPattern;
    private readonly List<Vector3> staticeSafeSpotsClaw = [];
    private readonly List<Vector3> staticeSafeSpotsMissile = [];

    // Fireworks2Hints
    private float? staticeRelNorth;

    internal int StaticeTrapshootingResolves => staticeTrapResolves;
    internal bool StaticeChainsActive => staticeBurningChainsMask != 0;
    internal int StaticeFireworksSpreadsCount => staticeFireworkSpreads.Count;
    internal bool StaticeFireworksActive => staticeFireworkStacks.Count + staticeFireworkSpreads.Count > 0;
    internal int StaticeGlitterActiveForcedMarches => staticeGlitterActiveMarches;

    private static readonly CircleTemplate StaticeBombShape = new(12f);
    private static readonly GeometryTemplate StaticeFireSpreadShape = RayRectangleTemplate.Symmetric(5f, 12f);

    private void ResetC033StaticeState()
    {
        staticeReloadFirstStack = false;
        staticeReloadSafeSlice = 0;
        staticeReloadNumLoads = 0;
        staticeTrapResolves = 0;
        staticeTrapStacks.Clear();
        staticeTrapSpreads.Clear();
        staticeTrapActivation = default;
        staticeBombs.Clear();
        staticeActiveBombs.Clear();
        staticeBombsActivation = default;
        staticeForbiddenColor = StaticeDartColor.None;
        staticeBullseyeMask = 0;
        staticeBalloonKbs.Clear();
        foreach (var l in staticeGlitterPending) l.Clear();
        Array.Clear(staticeGlitterForcedEnd);
        staticeGlitterActiveMarches = 0;
        Array.Clear(staticeTetheredAdds);
        staticeFireworkStacks.Clear();
        staticeFireworkSpreads.Clear();
        staticeFireworkStackAct = default;
        staticeFireworkSpreadAct = default;
        staticeBurningChainsMask = 0;
        staticeFireSeqs.Clear();
        staticeFireStepRot = 0f;
        staticeBombPattern = 0;
        staticeSafeSpotsClaw.Clear();
        staticeSafeSpotsMissile.Clear();
        staticeRelNorth = null;
    }

    private void OnEnterC033StaticeRule(string component)
    {
        switch (component)
        {
            case "TrickReload":
                staticeReloadFirstStack = false;
                staticeReloadSafeSlice = 0;
                staticeReloadNumLoads = 0;
                break;
            case "Trapshooting":
                staticeTrapResolves = 0;
                staticeTrapStacks.Clear();
                staticeTrapSpreads.Clear();
                staticeTrapActivation = default;
                break;
            case "RingARingOExplosions":
                staticeBombs.Clear();
                staticeActiveBombs.Clear();
                staticeBombsActivation = default;
                break;
            case "Dartboard":
                staticeForbiddenColor = StaticeDartColor.None;
                staticeBullseyeMask = 0;
                break;
            case "SurpriseBalloon":
                staticeBalloonKbs.Clear();
                break;
            case "BeguilingGlitter":
                foreach (var l in staticeGlitterPending) l.Clear();
                Array.Clear(staticeGlitterForcedEnd);
                staticeGlitterActiveMarches = 0;
                break;
            case "Fireworks":
                Array.Clear(staticeTetheredAdds);
                staticeFireworkStacks.Clear();
                staticeFireworkSpreads.Clear();
                staticeFireworkStackAct = default;
                staticeFireworkSpreadAct = default;
                break;
            case "BurningChains":
                staticeBurningChainsMask = 0;
                break;
            case "FireSpread":
                staticeFireSeqs.Clear();
                staticeFireStepRot = 0f;
                break;
            case "Fireworks1Hints":
                staticeBombPattern = 0;
                staticeSafeSpotsClaw.Clear();
                staticeSafeSpotsMissile.Clear();
                break;
            case "Fireworks2Hints":
                staticeRelNorth = null;
                break;
        }
    }

    private void OnExitC033StaticeRule(string component) => OnEnterC033StaticeRule(component);

    private void C033StaticeCreated(BozjaActor actor, BozjaRule? singleRule)
    {
        var oid = actor.Actor.Oid;
        if (oid is 0x4061u or 0x4069u && (singleRule == null || singleRule.Component == "RingARingOExplosions") && C03AaiHas("RingARingOExplosions"))
        {
            if (!staticeBombs.Contains(actor))
                staticeBombs.Add(actor);
        }
        else if (oid is 0x405Eu or 0x4066u && (singleRule == null || singleRule.Component == "Dartboard") && C03AaiHas("Dartboard"))
        {
            staticeForbiddenColor = StaticePosToColor(actor.Actor.Position);
        }
    }

    private void C033StaticeTether(BozjaActor source, (uint Id, ulong Target) tether, bool untether, BozjaRule? singleRule)
    {
        if (untether || (singleRule != null && singleRule.Component != "Fireworks") || !C03AaiHas("Fireworks"))
            return;
        if (tether.Id == 17u && Actors.TryGetValue(tether.Target, out var targetActor)
            && ViewerSlot(targetActor) is >= 0 and < 4 and var slot)
            staticeTetheredAdds[slot] = source;
    }

    private void C033StaticeStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        var slot = ViewerSlot(actor);
        if (slot is < 0 or >= 4)
            return;

        if ((singleRule == null || singleRule.Component == "Dartboard") && C03AaiHas("Dartboard") && gain && status.Id == 3742u)
            staticeBullseyeMask |= 1UL << slot;

        if ((singleRule == null || singleRule.Component == "BurningChains") && C03AaiHas("BurningChains") && status.Id == 769u)
        {
            var bit = 1UL << slot;
            staticeBurningChainsMask = gain ? staticeBurningChainsMask | bit : staticeBurningChainsMask & ~bit;
        }

        if ((singleRule == null || singleRule.Component == "BeguilingGlitter") && C03AaiHas("BeguilingGlitter"))
        {
            var kind = Array.IndexOf(StaticeGlitterStatuses, status.Id);
            if (kind >= 4)
            {
                if (gain)
                {
                    staticeGlitterForcedEnd[slot] = status.ExpiresAt;
                    ++staticeGlitterActiveMarches;
                }
                else
                {
                    staticeGlitterForcedEnd[slot] = default;
                    --staticeGlitterActiveMarches;
                }
            }
            else if (kind >= 0)
            {
                var dir = kind * 90f * MathConstants.DegToRad;
                if (gain)
                {
                    staticeGlitterPending[slot].Add((dir, 2f, status.ExpiresAt));
                    staticeGlitterPending[slot].Sort((a, b) => a.Activation.CompareTo(b.Activation));
                }
                else
                {
                    var idx = staticeGlitterPending[slot].FindIndex(m => MathF.Abs(m.Dir - dir) < 0.001f);
                    if (idx >= 0)
                        staticeGlitterPending[slot].RemoveAt(idx);
                }
            }
        }
    }

    private void C033StaticeIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (C03AaiHas("Fireworks"))
        {
            if (icon == 97u)
            {
                if (!staticeFireworkSpreads.Contains(actor))
                    staticeFireworkSpreads.Add(actor);
                staticeFireworkSpreadAct = Now.AddSeconds(9.1d);
            }
            else if (icon == 347u)
            {
                if (!staticeFireworkStacks.Contains(actor))
                    staticeFireworkStacks.Add(actor);
                staticeFireworkStackAct = Now.AddSeconds(8.2d);
            }
        }
        if (C03AaiHas("FireSpread"))
        {
            var rot = icon switch
            {
                156u => -10f * MathConstants.DegToRad,
                157u => 10f * MathConstants.DegToRad,
                _ => 0f,
            };
            if (rot != 0f)
                staticeFireStepRot = rot;
        }
    }

    private bool StartC033Statice(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (C03AaiCanonical(rule.Component))
        {
            case "Trapshooting":
                if (aid is 36122u or 35161u or 36124u or 35190u && C03AaiHas("TrickReload"))
                {
                    var isStack = staticeTrapResolves == 0 ? staticeReloadFirstStack : !staticeReloadFirstStack;
                    staticeTrapActivation = Activation(actor, 4.1f);
                    if (isStack)
                    {
                        var first = C03AaiLivingParty().FirstOrDefault();
                        if (first != null && !staticeTrapStacks.Contains(first))
                            staticeTrapStacks.Add(first);
                    }
                    else
                    {
                        foreach (var p in Party.Where(m => m.Slot is >= 0 and < 64).OrderBy(m => m.Slot))
                            if (Actors.GetValueOrDefault(p.EntityId) is { } pa && !staticeTrapSpreads.Contains(pa))
                                staticeTrapSpreads.Add(pa);
                    }
                }
                return true;
            case "SurpriseBalloon":
                if (aid is 35150u or 35179u)
                    staticeBalloonKbs.Add((cast.Location with { Y = 0 }, Activation(actor), ++serial));
                return true;
            case "FireSpread":
                if (aid is 35154u or 35183u)
                    staticeFireSeqs.Add(new()
                    {
                        NextRotation = cast.Rotation ?? 0f,
                        RemainingExplosions = 12,
                        NextActivation = Activation(actor),
                        Gen = ++serial,
                    });
                return true;
        }
        return false;
    }

    private bool FinishC033Statice(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (C03AaiCanonical(rule.Component) == "SurpriseBalloon" && spell.ActionId is 35150u or 35179u)
        {
            staticeBalloonKbs.Clear();
            return true;
        }
        return false;
    }

    private void C033StaticeEffect(BozjaActor caster, uint action, ulong mainTarget, ulong[]? targets)
    {
        if (C03AaiHas("TrickReload"))
        {
            if (action == 35109u) ++staticeReloadNumLoads;
            else if (action == 35110u)
            {
                if (staticeReloadNumLoads == 0) staticeReloadFirstStack = true;
                else if (staticeReloadSafeSlice == 0) staticeReloadSafeSlice = staticeReloadNumLoads;
                ++staticeReloadNumLoads;
            }
        }

        if (C03AaiHas("Trapshooting"))
        {
            if (action is 36122u or 35161u or 36124u or 35190u)
                return;
            if (action is 35162u or 35191u && staticeTrapStacks.Count > 0)
            {
                staticeTrapStacks.Clear();
                ++staticeTrapResolves;
            }
            else if (action is 35163u or 35192u && staticeTrapSpreads.Count > 0)
            {
                staticeTrapSpreads.Clear();
                ++staticeTrapResolves;
            }
        }

        if (C03AaiHas("RingARingOExplosions") && action is 35165u or 35194u)
        {
            c03AaiCounts["RingARingOExplosions"] = C03AaiCount("RingARingOExplosions") + 1;
            staticeActiveBombs.Remove(caster);
        }

        if (C03AaiHas("SurpriseBalloon") && action is 35150u or 35179u)
            c03AaiCounts["SurpriseBalloon"] = C03AaiCount("SurpriseBalloon") + 1;

        if (C03AaiHas("Dartboard") && action is 35156u or 36034u or 35185u or 36035u)
        {
            staticeBullseyeMask = 0;
            c03AaiCounts["Dartboard"] = C03AaiCount("Dartboard") + 1;
        }

        if (C03AaiHas("Fireworks"))
        {
            if (action is 35167u or 35196u) staticeFireworkStacks.Clear();
            else if (action is 35168u or 35197u) staticeFireworkSpreads.Clear();
        }

        if (C03AaiHas("FireSpread") && action is 35154u or 35321u or 35183u or 35323u)
        {
            c03AaiCounts["FireSpread"] = C03AaiCount("FireSpread") + 1;
            var idx = staticeFireSeqs.FindIndex(s => MathF.Abs(NormalizeAngle(s.NextRotation - caster.Actor.Rotation)) <= 0.1f);
            if (idx >= 0)
            {
                var seq = staticeFireSeqs[idx];
                if (--seq.RemainingExplosions > 0)
                {
                    seq.NextRotation += staticeFireStepRot;
                    seq.NextActivation = Now.AddSeconds(1.1d);
                }
                else
                    staticeFireSeqs.RemoveAt(idx);
            }
        }
    }

    private static float NormalizeAngle(float rad)
    {
        rad %= 2f * MathF.PI;
        if (rad > MathF.PI) rad -= 2f * MathF.PI;
        else if (rad < -MathF.PI) rad += 2f * MathF.PI;
        return rad;
    }

    private void UpdateC033Statice()
    {
        if (C03AaiHas("RingARingOExplosions") && staticeBombs.Count == 6 && staticeActiveBombs.Count == 0)
        {
            var glowing = staticeBombs.FirstOrDefault(b => b.Actor.AnimationState1 == 1);
            if (glowing != null)
            {
                var cur = glowing;
                do
                {
                    staticeActiveBombs.Add(cur);
                    var nextId = cur.Tether?.TargetId ?? 0;
                    cur = nextId != 0 ? Actors.GetValueOrDefault(nextId) : null;
                } while (cur != null && !ReferenceEquals(cur, glowing) && !staticeActiveBombs.Contains(cur));
                staticeBombsActivation = Now.AddSeconds(17.4d);
            }
        }

        if (C03AaiHas("Fireworks1Hints") && staticeBombPattern == 0 && staticeActiveBombs.Count >= 3)
        {
            foreach (var b in staticeActiveBombs)
            {
                var off = b.Actor.Position - Center;
                if (off.Z < -14f) staticeBombPattern |= 1UL << 0;
                else if (off.Z < -4f) staticeBombPattern |= 1UL << (off.X > 0f ? 1 : 4);
                else if (off.Z > 12f) staticeBombPattern |= 1UL << (off.X > 0f ? 2 : 3);
            }
            Vector3 Spot(float deg) => Center + 19f * new Vector3(MathF.Sin(deg * MathConstants.DegToRad), 0f, MathF.Cos(deg * MathConstants.DegToRad));
            switch (staticeBombPattern)
            {
                case 0x3: staticeSafeSpotsClaw.Add(Spot(-45f)); staticeSafeSpotsMissile.Add(Spot(-135f)); staticeSafeSpotsMissile.Add(Spot(50f)); break;
                case 0x11: staticeSafeSpotsClaw.Add(Spot(45f)); staticeSafeSpotsMissile.Add(Spot(135f)); staticeSafeSpotsMissile.Add(Spot(-50f)); break;
                case 0x5: staticeSafeSpotsClaw.Add(Spot(-135f)); staticeSafeSpotsMissile.Add(Spot(125f)); staticeSafeSpotsMissile.Add(Spot(-35f)); break;
                case 0x9: staticeSafeSpotsClaw.Add(Spot(135f)); staticeSafeSpotsMissile.Add(Spot(-125f)); staticeSafeSpotsMissile.Add(Spot(35f)); break;
                case 0x6: staticeSafeSpotsClaw.Add(Spot(-135f)); staticeSafeSpotsMissile.Add(Spot(150f)); staticeSafeSpotsMissile.Add(Spot(-45f)); break;
                case 0x18: staticeSafeSpotsClaw.Add(Spot(135f)); staticeSafeSpotsMissile.Add(Spot(-150f)); staticeSafeSpotsMissile.Add(Spot(45f)); break;
                case 0xA: staticeSafeSpotsClaw.Add(Spot(150f)); staticeSafeSpotsMissile.Add(Spot(30f)); staticeSafeSpotsMissile.Add(Spot(-120f)); break;
                case 0x14: staticeSafeSpotsClaw.Add(Spot(-150f)); staticeSafeSpotsMissile.Add(Spot(-30f)); staticeSafeSpotsMissile.Add(Spot(120f)); break;
            }
        }

        if (C03AaiHas("Fireworks2Hints") && staticeRelNorth == null
            && staticeFireSeqs.Count == 3 && staticeForbiddenColor != StaticeDartColor.None)
        {
            foreach (var seq in staticeFireSeqs)
                if (StaticeDirToColor(seq.NextRotation - 5f * MathConstants.DegToRad, false) != staticeForbiddenColor
                    && StaticeDirToColor(seq.NextRotation + 5f * MathConstants.DegToRad, false) != staticeForbiddenColor)
                {
                    staticeRelNorth = seq.NextRotation;
                    break;
                }
        }
    }

    private static StaticeDartColor StaticeDirToColor(float dirRad, bool inner)
    {
        var deg = (double)dirRad * (180.0 / Math.PI);
        var segIndex = (int)Math.Floor(deg / 30.0);
        if (inner)
            --segIndex;
        if (segIndex < 0)
            segIndex += 9;
        return StaticeDartColor.Red + segIndex % 3;
    }

    private StaticeDartColor StaticePosToColor(Vector3 pos)
    {
        var dx = pos.X - Center.X;
        var dz = pos.Z - Center.Z;
        return StaticeDirToColor(MathF.Atan2(dx, dz), dx * dx + dz * dz < 144f);
    }

    private static bool StaticeIsDD(uint classJob)
        => classJob is 2u or 4u or 5u or 7u or 20u or 22u or 23u or 25u or 26u or 27u or 29u or 30u or 31u or 34u or 35u or 38u or 39u or 41u or 42u or 43u;

    internal IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, bool Safe)> C033StaticeDartboardBackground(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiStatice || !Active || rule.Component != "Dartboard")
            yield break;
        if (staticeForbiddenColor != StaticeDartColor.None)
        {
            var idx = (int)staticeForbiddenColor - 1;
            var dirOut = (15f + idx * 30f) * MathConstants.DegToRad;
            var innerShape = new FanTemplate(12f, 30f * MathConstants.DegToRad);
            var outerShape = new PtDonutSectorTemplate(12f, 20f, 30f * MathConstants.DegToRad);
            for (var i = 0; i < 4; ++i)
            {
                yield return (innerShape, Center, dirOut + 30f * MathConstants.DegToRad, false);
                yield return (outerShape, Center, dirOut, false);
                dirOut += 90f * MathConstants.DegToRad;
            }
        }
        var slot = ViewerSlot(viewer);
        if (slot is >= 0 and < 4 && (staticeBullseyeMask & (1UL << slot)) != 0)
        {
            var color = StaticePosToColor(viewer.Actor.Position);
            if (color != staticeForbiddenColor && color != StaticeDartColor.None)
            {
                var idx = (int)color - 1;
                var dirOut = (15f + idx * 30f) * MathConstants.DegToRad;
                var innerShape = new FanTemplate(12f, 30f * MathConstants.DegToRad);
                var outerShape = new PtDonutSectorTemplate(12f, 20f, 30f * MathConstants.DegToRad);
                for (var i = 0; i < 4; ++i)
                {
                    yield return (innerShape, Center, dirOut + 30f * MathConstants.DegToRad, true);
                    yield return (outerShape, Center, dirOut, true);
                    dirOut += 90f * MathConstants.DegToRad;
                }
            }
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Rotation, bool Safe)> C033StaticeKnockbacks(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiStatice || !Active || C03AaiCanonical(rule.Component) != "SurpriseBalloon")
            yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var (origin, act, _) in staticeBalloonKbs)
        {
            if (WindImmune(viewer, act))
                continue;
            var dx = from.X - origin.X;
            var dz = from.Z - origin.Z;
            if (dx == 0f && dz == 0f)
                continue;
            var inv = 1f / MathF.Sqrt(dx * dx + dz * dz);
            var to = new Vector3(from.X + 13f * dx * inv, 0f, from.Z + 13f * dz * inv);
            yield return (from, to, viewer.Actor.Rotation, Arena.Contains(to, 0f));
            from = to;
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Rotation)> C033StaticeGlitterMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiStatice || !Active || rule.Component != "BeguilingGlitter")
            yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 4)
            yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        var dir = viewer.Actor.Rotation;
        if (staticeGlitterForcedEnd[slot] > Now)
        {
            var dist = 6.6f * (float)(staticeGlitterForcedEnd[slot] - Now).TotalSeconds;
            var (sin, cos) = MathF.SinCos(dir);
            var to = new Vector3(from.X + dist * sin, 0f, from.Z + dist * cos);
            yield return (from, to, dir);
            from = to;
        }
        var limit = Now.AddSeconds(8d);
        foreach (var m in staticeGlitterPending[slot])
        {
            if (m.Activation > limit)
                break;
            dir += m.Dir;
            var dist = 6.6f * m.Duration;
            var (sin, cos) = MathF.SinCos(dir);
            var to = new Vector3(from.X + dist * sin, 0f, from.Z + dist * cos);
            yield return (from, to, dir);
            from = to;
        }
    }

    internal IEnumerable<(BozjaActor? Add, Vector3 From, Vector3 To)> C033StaticeFireworksTethers(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiStatice || !Active || rule.Component != "Fireworks")
            yield break;
        var slot = ViewerSlot(viewer);
        if (slot is >= 0 and < 4 && staticeTetheredAdds[slot] is { } add)
            yield return (add, add.Actor.Position, viewer.Actor.Position);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> C033StaticeChainLines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiStatice || !Active || rule.Component != "BurningChains")
            yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 4 || (staticeBurningChainsMask & (1UL << slot)) == 0)
            yield break;
        var other = staticeBurningChainsMask & ~(1UL << slot);
        if (other == 0)
            yield break;
        var partnerSlot = System.Numerics.BitOperations.TrailingZeroCount(other);
        var partner = Party.FirstOrDefault(p => p.Slot == partnerSlot) is { } ps ? Actors.GetValueOrDefault(ps.EntityId) : null;
        if (partner != null)
            yield return (viewer.Actor.Position, partner.Actor.Position);
    }

    internal IEnumerable<(Vector3 Pos, bool Safe)> C033StaticeSafespots(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC03AaiStatice || !Active)
            yield break;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 4)
            yield break;
        if (rule.Component == "Fireworks1Hints")
        {
            if (staticeTetheredAdds[slot] is { } add)
            {
                var list = add.Actor.Oid is 0x4064u or 0x406Cu ? staticeSafeSpotsClaw : staticeSafeSpotsMissile;
                foreach (var p in list)
                    yield return (p, true);
            }
            else
            {
                foreach (var p in staticeSafeSpotsClaw)
                    yield return (p, false);
            }
        }
        else if (rule.Component == "Fireworks2Hints")
        {
            if (staticeRelNorth is not { } relNorth)
                yield break;
            Vector3 Spot(float dir) => Center + 19f * new Vector3(MathF.Sin(dir), 0f, MathF.Cos(dir));
            if (staticeFireworkSpreads.Count > 0 && staticeForbiddenColor != StaticeDartColor.None)
            {
                if (staticeFireworkSpreads.Any(s => ReferenceEquals(s, viewer)))
                {
                    var west = StaticeIsDD(viewer.Actor.ClassJob);
                    yield return (Spot(relNorth + (west ? 95f : -95f) * MathConstants.DegToRad), true);
                }
                else if ((staticeBullseyeMask & (1UL << slot)) == 0)
                {
                    yield return (Spot(relNorth), true);
                }
                else
                {
                    var otherMask = staticeBullseyeMask & ~(1UL << slot);
                    if (otherMask != 0)
                    {
                        var pSlot = System.Numerics.BitOperations.TrailingZeroCount(otherMask);
                        var partner = Party.FirstOrDefault(p => p.Slot == pSlot) is { } ps ? Actors.GetValueOrDefault(ps.EntityId) : null;
                        if (partner != null)
                        {
                            var west = StaticeIsDD(viewer.Actor.ClassJob);
                            if (staticeFireworkSpreads.Any(s => ReferenceEquals(s, partner)) && StaticeIsDD(partner.Actor.ClassJob) == west)
                                west = !west;
                            yield return (Spot(relNorth + (west ? 5f : -5f) * MathConstants.DegToRad), true);
                        }
                    }
                }
            }
            else
            {
                yield return (Spot(relNorth), false);
            }
        }
    }

    private IEnumerable<BozjaAoe> C033StaticeVisible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (C03AaiCanonical(rule.Component))
        {
            case "RingARingOExplosions":
                foreach (var b in staticeActiveBombs)
                    yield return new(new BozjaCast(-803100 - b.BirthOrder, rule, b, b.Actor.Position with { Y = 0 }, 0f, staticeBombsActivation)
                        { ShapeOverride = StaticeBombShape }, false);
                yield break;
            case "FireSpread":
            {
                var qCenter = DungeonEncounter.QuantizedDungeonPosition(Center) with { Y = 0 };
                foreach (var seq in staticeFireSeqs)
                {
                    var max = Math.Min(seq.RemainingExplosions, 3);
                    var rot = seq.NextRotation + staticeFireStepRot;
                    var act = seq.NextActivation.AddSeconds(1.1d);
                    for (var j = 1; j < max; ++j)
                    {
                        var (s, c) = MathF.SinCos(rot);
                        yield return new(new BozjaCast(-803200 - seq.Gen * 10 - j, rule, Primary!,
                            new Vector3(qCenter.X + 8f * s, 0f, qCenter.Z + 8f * c), rot, act)
                        { ShapeOverride = StaticeFireSpreadShape }, false);
                        rot += staticeFireStepRot;
                        act = act.AddSeconds(1.1d);
                    }
                    if (seq.RemainingExplosions > 0)
                    {
                        var (s, c) = MathF.SinCos(seq.NextRotation);
                        yield return new(new BozjaCast(-803200 - seq.Gen * 10, rule, Primary!,
                            new Vector3(qCenter.X + 8f * s, 0f, qCenter.Z + 8f * c), seq.NextRotation, seq.NextActivation)
                        { ShapeOverride = StaticeFireSpreadShape }, true);
                    }
                }
                yield break;
            }
        }
    }

    private IEnumerable<BozjaHint> C033StaticeHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = ViewerSlot(viewer);
        switch (C03AaiCanonical(rule.Component))
        {
            case "Trapshooting":
            {
                var stacks = staticeTrapStacks.Where(a => !a.Actor.Dead).ToArray();
                var spreads = staticeTrapSpreads.Where(a => !a.Actor.Dead).ToArray();
                foreach (var h in C02AmrStackSpreadHints(viewer, spreads, 6f, stacks, 6f, 4, int.MaxValue))
                    yield return h;
                break;
            }
            case "Dartboard" when slot is >= 0 and < 4:
                if ((staticeBullseyeMask & (1UL << slot)) != 0 || staticeForbiddenColor != StaticeDartColor.None)
                {
                    var color = StaticePosToColor(viewer.Actor.Position);
                    if (color == staticeForbiddenColor && color != StaticeDartColor.None)
                        yield return new("GTFO from forbidden color!");
                    else if ((staticeBullseyeMask & (1UL << slot)) != 0
                        && C03AaiLivingParty().Any(p => !ReferenceEquals(p, viewer)
                            && ViewerSlot(p) is >= 0 and < 4 and var pSlot
                            && (staticeBullseyeMask & (1UL << pSlot)) != 0
                            && StaticePosToColor(p.Actor.Position) == color))
                        yield return new("Stay on different segments!");
                }
                break;
            case "SurpriseBalloon":
                if (C033StaticeKnockbacks(viewer, rule).Any(m => !m.Safe))
                    yield return new("About to be knocked into danger!");
                break;
            case "BeguilingGlitter":
            {
                Vector3? lastFrom = null;
                Vector3? lastTo = null;
                foreach (var m in C033StaticeGlitterMovements(viewer, rule))
                {
                    lastFrom = m.From;
                    lastTo = m.To;
                }
                if (lastFrom != null && lastTo != null && lastFrom.Value != lastTo.Value && !Arena.Contains(lastTo.Value, 0f))
                    yield return new("Aim for safe spot!");
                break;
            }
            case "Fireworks":
            {
                if (slot is >= 0 and < 4 && staticeTetheredAdds[slot] is { } add)
                    yield return new($"Tether: {(add.Actor.Oid is 0x4062u or 0x406Au ? "missile" : "claw")}", false);
                var stacks = staticeFireworkStacks.Where(a => !a.Actor.Dead).ToArray();
                var spreads = staticeFireworkSpreads.Where(a => !a.Actor.Dead).ToArray();
                foreach (var h in C02AmrStackSpreadHints(viewer, spreads, 20f, stacks, 3f, 2, 2))
                    yield return h;
                break;
            }
            case "BurningChains":
                if (slot is >= 0 and < 4 && (staticeBurningChainsMask & (1UL << slot)) != 0)
                    yield return new("Break chains!");
                break;
        }
    }

    private IEnumerable<string> C033StaticeGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "TrickReload")
        {
            if (staticeReloadSafeSlice > 0)
                yield return $"Order: {(staticeReloadFirstStack ? "stack" : "spread")} -> {staticeReloadSafeSlice} -> {(staticeReloadFirstStack ? "spread" : "stack")}";
            else if (staticeReloadNumLoads > 0)
                yield return $"Order: {(staticeReloadFirstStack ? "stack" : "spread")} -> ???";
        }
        else if (rule.Component == "Fireworks1Hints" && staticeBombPattern != 0)
        {
            yield return $"Pattern: {staticeBombPattern:X}";
        }
    }

    private IEnumerable<BozjaZone> C033StaticeNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (C03AaiCanonical(rule.Component))
        {
            case "Trapshooting":
            {
                var stacks = staticeTrapStacks.Where(a => !a.Actor.Dead).ToArray();
                var spreads = staticeTrapSpreads.Where(a => !a.Actor.Dead).ToArray();
                foreach (var z in C02AmrStackSpreadNavigation(viewer, "c03aai/statice/trap", rule,
                    spreads, 6f, staticeTrapActivation, stacks, 6f, 4, int.MaxValue, staticeTrapActivation))
                    yield return z;
                break;
            }
            case "RingARingOExplosions":
            case "FireSpread":
                foreach (var aoe in C033StaticeVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"c03aai/statice/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "Fireworks":
            {
                var stacks = staticeFireworkStacks.Where(a => !a.Actor.Dead).ToArray();
                var spreads = staticeFireworkSpreads.Where(a => !a.Actor.Dead).ToArray();
                foreach (var z in C02AmrStackSpreadNavigation(viewer, "c03aai/statice/fireworks", rule,
                    spreads, 20f, staticeFireworkSpreadAct, stacks, 3f, 2, 2, staticeFireworkStackAct))
                    yield return z;
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> C033StaticeDamage(BozjaRule rule)
    {
        if (rule.Component == "Trapshooting")
        {
            var spreads = staticeTrapSpreads.Where(a => !a.Actor.Dead).ToArray();
            if (spreads.Length > 0)
            {
                var mask = PartyMask(p => spreads.Contains(p));
                if (mask != 0)
                    yield return new(mask, staticeTrapActivation, "Raidwide");
            }
        }
        else if (rule.Component == "Fireworks")
        {
            var spreads = staticeFireworkSpreads.Where(a => !a.Actor.Dead).ToArray();
            if (spreads.Length > 0)
            {
                var mask = PartyMask(p => spreads.Contains(p));
                if (mask != 0)
                    yield return new(mask, staticeFireworkSpreadAct, "Raidwide");
            }
        }
    }
}
