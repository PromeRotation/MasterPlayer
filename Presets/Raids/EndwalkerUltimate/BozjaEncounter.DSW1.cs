using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDSW1 => Definition == EndwalkerUltimateCatalog.DSW1;

    private BozjaActor? dsw1Grinnaux;
    private BozjaActor? dsw1Charibert;

    internal BozjaActor? Dsw1Adelphel() => Primary is { Destroyed: false } p ? p : null;
    internal BozjaActor? Dsw1Grinnaux() => dsw1Grinnaux;
    internal BozjaActor? Dsw1Charibert() => dsw1Charibert;

    // HolyShieldBash / HolyBladedance / Heavensblaze
    private readonly List<EwExBait> dsw1ShieldBashBaits = [];
    private DateTime dsw1ShieldBashAct;
    private ulong dsw1ShieldBashForbidden;
    private readonly List<EwExBait> dsw1BladedanceBaits = [];
    private readonly List<EwExStackEntry> dsw1HeavensblazeStacks = [];

    // HyperdimensionalSlash
    internal int Dsw1SlashCasts { get; private set; }
    private ulong dsw1SlashLaserTargets;
    private float dsw1SlashConeDir;
    private readonly List<(Vector3 Pos, BozjaActor? Source, bool Risky)> dsw1SlashTears = [];

    // ShiningBlade (Knockback / Flares / Execution)
    private Vector3 dsw1DirToAdelphel;
    private readonly List<(BozjaActor Source, Vector3 Origin, DateTime Activation)> dsw1ShiningKbCasters = [];
    private readonly List<Vector3> dsw1ShiningFlares = []; // offset from DSW1Center
    internal int Dsw1FlareCasts { get; private set; }
    internal bool Dsw1FlaresDone => Dsw1FlareCasts > 0 && dsw1ShiningFlares.Count == 0;
    private BozjaActor? dsw1ExecutionTarget;
    internal int Dsw1ExecutionCasts { get; private set; }

    // HoliestHallowing
    private readonly List<BozjaActor> dsw1HallowCasters = [];

    // Heavensflame
    internal int Dsw1HeavensflameCasts { get; private set; }
    private readonly List<(BozjaActor Source, Vector3 Origin, DateTime Activation)> dsw1HeavensflameKbCasters = [];
    private readonly Vector3[] dsw1HfAdjPos = new Vector3[64];
    private readonly int[] dsw1HfIcons = new int[64]; // 0=none, 1=circle, 2=triangle, 3=cross, 4=square
    private ulong dsw1HfBrokenTethers;

    // PureOfHeart
    private readonly List<EwExBait> dsw1BrightwingBaits = [];
    private ulong dsw1BrightwingForbidden;
    internal int Dsw1BrightwingCasts { get; private set; }
    private ulong dsw1SkyblindBaiters;

    private static bool Dsw1ActorKilled(BozjaActor? actor)
        => actor == null || actor.Destroyed || (actor.Actor.Hp < actor.Actor.MaxHp && !actor.Actor.Targetable);

    private static bool Dsw1InBounds(Vector3 p)
        => MathF.Abs(p.X - EndwalkerUltimateCatalog.DSW1Center.X) <= 22f
            && MathF.Abs(p.Z - EndwalkerUltimateCatalog.DSW1Center.Z) <= 22f;

    private static Vector3 Dsw1ClampSquare22(Vector3 offset) => new(
        Math.Clamp(offset.X, -22f, 22f),
        0f,
        Math.Clamp(offset.Z, -22f, 22f));

    private static Vector3 Dsw1TearPosition(BozjaActor target)
    {
        var dx = target.Actor.Position.X - EndwalkerUltimateCatalog.DSW1Center.X;
        var dz = target.Actor.Position.Z - EndwalkerUltimateCatalog.DSW1Center.Z;
        var lenSq = dx * dx + dz * dz;
        if (lenSq <= 0f) return EndwalkerUltimateCatalog.DSW1Center;
        var scale = 50f / MathF.Sqrt(lenSq);
        return EndwalkerUltimateCatalog.DSW1Center + Dsw1ClampSquare22(new(dx * scale, 0f, dz * scale));
    }

    private static bool Dsw1CheckShieldBashRect(Vector3 p, Vector3 origin, float sin, float cos)
        => SbExRectCheck(p, origin, sin, cos, 80f, 0f, 4f);

    private void ClearDsw1State()
    {
        dsw1Grinnaux = null;
        dsw1Charibert = null;
        ClearDsw1PhaseComponents();
    }

    private void ClearDsw1PhaseComponents()
    {
        dsw1ShieldBashBaits.Clear(); dsw1ShieldBashAct = default; dsw1ShieldBashForbidden = 0;
        dsw1BladedanceBaits.Clear();
        dsw1HeavensblazeStacks.Clear();
        Dsw1SlashCasts = 0; dsw1SlashLaserTargets = 0; dsw1SlashConeDir = 0f; dsw1SlashTears.Clear();
        dsw1DirToAdelphel = default; dsw1ShiningKbCasters.Clear();
        dsw1ShiningFlares.Clear(); Dsw1FlareCasts = 0;
        dsw1ExecutionTarget = null; Dsw1ExecutionCasts = 0;
        dsw1HallowCasters.Clear();
        Dsw1HeavensflameCasts = 0;
        dsw1HeavensflameKbCasters.Clear(); Array.Clear(dsw1HfAdjPos); Array.Clear(dsw1HfIcons); dsw1HfBrokenTethers = 0;
        dsw1BrightwingBaits.Clear(); dsw1BrightwingForbidden = 0; Dsw1BrightwingCasts = 0;
        dsw1SkyblindBaiters = 0;
    }

    private void ActivateDsw1Rule(BozjaRule rule, string name)
    {
        switch (name)
        {
            case "HolyShieldBash":
                dsw1ShieldBashForbidden = 0;
                foreach (var (slot, p) in SbExLivingParty(true))
                    if (slot is >= 0 and < 64 && !AlthykTank(p))
                        dsw1ShieldBashForbidden |= 1UL << slot;
                break;
            case "ShiningBladeKnockback":
                dsw1DirToAdelphel = (Dsw1Adelphel()?.Actor.Position ?? EndwalkerUltimateCatalog.DSW1Center)
                    - EndwalkerUltimateCatalog.DSW1Center;
                break;
        }
    }

    private void ClearDsw1Component(string name)
    {
        switch (name)
        {
            case "HolyShieldBash":
                dsw1ShieldBashBaits.Clear();
                dsw1ShieldBashAct = default;
                dsw1ShieldBashForbidden = 0;
                break;
            case "HolyBladedance":
                dsw1BladedanceBaits.Clear();
                break;
            case "Heavensblaze":
                dsw1HeavensblazeStacks.Clear();
                break;
            case "HyperdimensionalSlash":
                Dsw1SlashCasts = 0;
                dsw1SlashLaserTargets = 0;
                dsw1SlashConeDir = 0f;
                dsw1SlashTears.Clear();
                break;
            case "ShiningBladeKnockback":
                dsw1DirToAdelphel = default;
                dsw1ShiningKbCasters.Clear();
                break;
            case "ShiningBladeFlares":
                dsw1ShiningFlares.Clear();
                Dsw1FlareCasts = 0;
                break;
            case "ShiningBladeExecution":
                dsw1ExecutionTarget = null;
                Dsw1ExecutionCasts = 0;
                break;
            case "HoliestHallowing":
                dsw1HallowCasters.Clear();
                break;
            case "HeavensflameAOE":
                Dsw1HeavensflameCasts = 0;
                break;
            case "HeavensflameKnockback":
                dsw1HeavensflameKbCasters.Clear();
                Array.Clear(dsw1HfAdjPos);
                Array.Clear(dsw1HfIcons);
                dsw1HfBrokenTethers = 0;
                break;
            case "PureOfHeartBrightwing":
                dsw1BrightwingBaits.Clear();
                dsw1BrightwingForbidden = 0;
                Dsw1BrightwingCasts = 0;
                break;
            case "PureOfHeartSkyblindBait":
                dsw1SkyblindBaiters = 0;
                break;
        }
    }

    private void RefreshDsw1Actors()
    {
        dsw1Grinnaux ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x313Au);
        dsw1Charibert ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x313Bu);
    }

    private void UpdateDSW1()
    {
        RefreshDsw1Actors();
        while (Active)
        {
            var transition = StormbloodUltimatePhase switch
            {
                0 => Dsw1ActorKilled(Dsw1Adelphel()) && Dsw1ActorKilled(Dsw1Grinnaux()),
                1 => Dsw1ActorKilled(Dsw1Charibert()),
                _ => false,
            };
            if (!transition) break;
            if (StormbloodUltimatePhase == 1)
            {
                StormbloodUltimateTimeline?.Stop();
                foreach (var r in sbUltActiveRules.ToArray())
                    DeactivateStormbloodUltimateRule(r.Component);
                Active = false;
                Completed = true;
                return;
            }
            StormbloodUltimateTimeline?.Stop();
            foreach (var r in sbUltActiveRules.ToArray())
                DeactivateStormbloodUltimateRule(r.Component);
            StormbloodUltimatePhase = 1;
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        RefreshDsw1Actors();
        StormbloodUltimateTimeline?.Update();

        // HyperdimensionalSlash component update
        if (SbUltHas("HyperdimensionalSlash"))
        {
            var rawTears = new List<(Vector3 Pos, BozjaActor? Source)>();
            foreach (var tear in Actors.Values)
                if (!tear.Destroyed && tear.Actor.Oid == 0x330Fu)
                    rawTears.Add((tear.Actor.Position, null));
            foreach (var (slot, target) in SbExLivingParty(true))
                if (slot is >= 0 and < 64 && (dsw1SlashLaserTargets & (1UL << slot)) != 0)
                    rawTears.Add((Dsw1TearPosition(target), target));

            var risky = new bool[rawTears.Count];
            for (var i = 0; i < rawTears.Count; ++i)
            {
                for (var j = i + 1; j < rawTears.Count; ++j)
                {
                    if (SbExInCircle(rawTears[i].Pos, rawTears[j].Pos, 9f))
                    {
                        risky[i] = true;
                        risky[j] = true;
                    }
                }
            }
            dsw1SlashTears.Clear();
            for (var i = 0; i < rawTears.Count; ++i)
                dsw1SlashTears.Add((rawTears[i].Pos, rawTears[i].Source, risky[i]));

            BozjaActor? coneTarget = null;
            var minDistSq = float.MaxValue;
            foreach (var (slot, p) in SbExLivingParty(false))
            {
                if (slot is >= 0 and < 64 && (dsw1SlashLaserTargets & (1UL << slot)) != 0) continue;
                var d = DistanceSquared(p.Actor.Position, EndwalkerUltimateCatalog.DSW1Center);
                if (d < minDistSq) { minDistSq = d; coneTarget = p; }
            }
            dsw1SlashConeDir = coneTarget != null
                ? SbExAngleFromDirection(
                    coneTarget.Actor.Position.X - EndwalkerUltimateCatalog.DSW1Center.X,
                    coneTarget.Actor.Position.Z - EndwalkerUltimateCatalog.DSW1Center.Z)
                : 0f;
        }

        // HeavensflameKnockback component update
        if (SbUltHas("HeavensflameKnockback") && dsw1HeavensflameKbCasters.Count > 0)
        {
            var origin = dsw1HeavensflameKbCasters[0].Origin;
            foreach (var (slot, player) in SbExLivingParty(false))
                if (slot is >= 0 and < 64)
                    dsw1HfAdjPos[slot] = UwuKbPoint(player.Actor.Position, origin, 16f);
        }

        // PureOfHeartBrightwing component update
        if (SbUltHas("PureOfHeartBrightwing"))
        {
            dsw1BrightwingBaits.Clear();
            if (Dsw1BrightwingCasts < 8 && Dsw1Charibert() is { } charibert)
            {
                foreach (var (_, target) in SbExLivingParty(false)
                    .OrderBy(x => DistanceSquared(x.Actor.Actor.Position, charibert.Actor.Position))
                    .Take(2))
                {
                    dsw1BrightwingBaits.Add(new(charibert, target, EndwalkerUltimateCatalog.Dsw1BrightwingCone, default));
                }
            }
        }
    }

    private void ObserveDsw1PlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (actor.Actor.Oid == 0x3139u && id == 0x1E43u && SbUltHas("ShiningBladeFlares") && dsw1ShiningFlares.Count == 0)
        {
            dsw1ShiningFlares.Add(actor.Actor.Position - EndwalkerUltimateCatalog.DSW1Center);
        }
    }

    private void ObserveDsw1Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, BozjaRule? onlyRule = null)
    {
        if (!Active) return;
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (tether.Id == 84u && Match("HolyShieldBash"))
        {
            if (Actors.GetValueOrDefault(tether.Target) is not { } target) return;
            var sourceIsPlayer = Party.Any(p => p.EntityId == source.Actor.Id);
            var (player, enemy) = sourceIsPlayer ? (source, target) : (target, source);
            var playerValid = Party.Any(p => p.EntityId == player.Actor.Id);
            var enemyValid = !Party.Any(p => p.EntityId == enemy.Actor.Id);
            if (!playerValid || !enemyValid) return;

            if (!lost)
            {
                if (dsw1ShieldBashAct == default) dsw1ShieldBashAct = Now;
                dsw1ShieldBashBaits.Add(new(enemy, player, EndwalkerUltimateCatalog.Dsw1ShieldBashRect, dsw1ShieldBashAct));
            }
            else
            {
                var idx = dsw1ShieldBashBaits.FindIndex(b => b.Source.Actor.Id == enemy.Actor.Id && b.Target.Actor.Id == player.Actor.Id);
                if (idx >= 0) dsw1ShieldBashBaits.RemoveAt(idx);
            }
        }

        if (lost && Match("HeavensflameKnockback"))
        {
            if (SbExSlot(source) is >= 0 and < 64 and var sSlot)
                dsw1HfBrokenTethers |= 1UL << sSlot;
            if (Actors.GetValueOrDefault(tether.Target) is { } target && SbExSlot(target) is >= 0 and < 64 and var tSlot)
                dsw1HfBrokenTethers |= 1UL << tSlot;
        }
    }

    private void ObserveDsw1Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule = null)
    {
        if (!Active) return;
        bool Match(string name) => SbUltHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (status.Id == 2661u && Match("PureOfHeartSkyblindBait"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64)
            {
                if (gain) dsw1SkyblindBaiters |= 1UL << slot;
                else dsw1SkyblindBaiters &= ~(1UL << slot);
            }
        }
    }

    private void ObserveDsw1Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (icon == 234u && SbUltHas("HyperdimensionalSlash"))
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 64) dsw1SlashLaserTargets |= 1UL << slot;
        }
        else if (SbUltHas("HeavensflameKnockback"))
        {
            var iconIdx = icon switch
            {
                281u => 1,
                282u => 2,
                283u => 3,
                284u => 4,
                _ => 0,
            };
            if (iconIdx != 0)
            {
                var slot = SbExSlot(actor);
                if (slot is >= 0 and < 64) dsw1HfIcons[slot] = iconIdx;
            }
        }
    }

    private bool StartDsw1(BozjaActor actor, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule) || actor.Cast is not { } spell)
            return true;

        switch (rule.Component)
        {
            case "EmptyDimension" when spell.ActionId == 25306u:
            case "FullDimension" when spell.ActionId == 25307u:
            case "PureOfHeartSkyblind" when spell.ActionId == 25370u:
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "HoliestHallowing" when spell.ActionId == 25296u:
                dsw1HallowCasters.Add(actor);
                return true;
            case "Heavensblaze" when spell.ActionId == 25309u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } stackTarget)
                    dsw1HeavensblazeStacks.Add(new(stackTarget, 4f, SbUltCastFinish(actor), 7, 7, 0));
                return true;
            case "ShiningBladeKnockback" when spell.ActionId == 25308u:
                dsw1ShiningKbCasters.Add((actor, spell.Location, SbUltCastFinish(actor)));
                return true;
            case "HeavensflameKnockback" when spell.ActionId == 25308u:
                dsw1HeavensflameKbCasters.Add((actor, spell.Location, SbUltCastFinish(actor)));
                return true;
            default:
                return true;
        }
    }

    private bool FinishDsw1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!sbUltActiveRules.Contains(rule))
            return true;

        switch (rule.Component)
        {
            case "EmptyDimension" when spell.ActionId == 25306u:
            case "FullDimension" when spell.ActionId == 25307u:
            case "PureOfHeartSkyblind" when spell.ActionId == 25370u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "HoliestHallowing" when spell.ActionId == 25296u:
                dsw1HallowCasters.Remove(actor);
                return true;
            case "Heavensblaze" when spell.ActionId == 25309u:
                dsw1HeavensblazeStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            case "ShiningBladeKnockback" when spell.ActionId == 25308u:
                dsw1ShiningKbCasters.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "HeavensflameKnockback" when spell.ActionId == 25308u:
                dsw1HeavensflameKbCasters.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "ShiningBladeFlares" when spell.ActionId == 25295u:
                if (dsw1ShiningFlares.Count > 0) dsw1ShiningFlares.RemoveAt(0);
                return true;
            default:
                return true;
        }
    }

    private void ObserveDsw1Effect(BozjaActor caster, uint action, ulong target, Vector3? position, ulong[]? targets = null)
    {
        switch (action)
        {
            case 25297u: // HolyShieldBash
                if (SbUltHas("HolyShieldBash") && dsw1ShieldBashBaits.Count == 0)
                    dsw1ShieldBashAct = default;
                if (SbUltHas("HolyBladedance") && Actors.GetValueOrDefault(target) is { } bdTarget)
                    dsw1BladedanceBaits.Add(new(caster, bdTarget, EndwalkerUltimateCatalog.Dsw1BladedanceCone, default));
                if (SbUltHas("Heavensblaze") && Actors.GetValueOrDefault(target) is { } hbForb)
                {
                    var slot = SbExSlot(hbForb);
                    if (slot is >= 0 and < 64)
                    {
                        for (var i = 0; i < dsw1HeavensblazeStacks.Count; ++i)
                            dsw1HeavensblazeStacks[i] = dsw1HeavensblazeStacks[i] with
                            {
                                ForbiddenMask = dsw1HeavensblazeStacks[i].ForbiddenMask | (1UL << slot),
                            };
                    }
                }
                break;
            case 25582u when SbUltHas("HyperdimensionalSlash"):
                dsw1SlashLaserTargets = 0;
                ++Dsw1SlashCasts;
                break;
            case 25294u: // ShiningBlade charge
                if (SbUltHas("ShiningBladeFlares") && dsw1ShiningFlares.Count <= 1)
                {
                    var startOffset = caster.Actor.Position - EndwalkerUltimateCatalog.DSW1Center;
                    var endOffset = (position ?? EndwalkerUltimateCatalog.DSW1Center) - EndwalkerUltimateCatalog.DSW1Center;
                    void AddShortFlares(Vector3 s, Vector3 e)
                    {
                        dsw1ShiningFlares.Add((s + e) * 0.5f);
                        dsw1ShiningFlares.Add(e);
                    }
                    void AddLongFlares(Vector3 s, Vector3 e)
                    {
                        const float frac = 7.5f / 22f;
                        dsw1ShiningFlares.Add(s * frac);
                        dsw1ShiningFlares.Add(e * frac);
                        dsw1ShiningFlares.Add(e);
                    }
                    dsw1ShiningFlares.Clear();
                    dsw1ShiningFlares.Add(startOffset);
                    AddShortFlares(startOffset, endOffset);
                    AddLongFlares(endOffset, -endOffset);
                    AddShortFlares(-endOffset, -startOffset);
                    AddLongFlares(-startOffset, startOffset);
                }
                if (SbUltHas("ShiningBladeExecution"))
                    dsw1ExecutionTarget = Actors.GetValueOrDefault(Dsw1Adelphel()?.Actor.TargetId ?? 0);
                break;
            case 25295u when SbUltHas("ShiningBladeFlares"):
                ++Dsw1FlareCasts;
                break;
            case 25301u when SbUltHas("ShiningBladeExecution"):
                dsw1ExecutionTarget = null;
                ++Dsw1ExecutionCasts;
                break;
            case 25311u when SbUltHas("HeavensflameAOE"):
                ++Dsw1HeavensflameCasts;
                break;
            case 25369u when SbUltHas("PureOfHeartBrightwing"):
                ++Dsw1BrightwingCasts;
                if (targets != null)
                {
                    foreach (var tid in targets)
                        if (Actors.GetValueOrDefault(tid) is { } pt && SbExSlot(pt) is >= 0 and < 64 and var pSlot)
                            dsw1BrightwingForbidden |= 1UL << pSlot;
                }
                else if (Actors.GetValueOrDefault(target) is { } single && SbExSlot(single) is >= 0 and < 64 and var sSlot)
                {
                    dsw1BrightwingForbidden |= 1UL << sSlot;
                }
                break;
        }
    }

    private IEnumerable<BozjaAoe> Dsw1Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "HolyShieldBash":
                foreach (var a in EwExBaitVisible(viewer, rule, dsw1ShieldBashBaits, false)) yield return a;
                break;
            case "HolyBladedance":
                foreach (var a in EwExBaitVisible(viewer, rule, dsw1BladedanceBaits, false)) yield return a;
                break;
            case "HyperdimensionalSlash" when dsw1SlashLaserTargets != 0:
                foreach (var (slot, t) in SbExLivingParty(false))
                {
                    if (slot is < 0 or >= 64 || (dsw1SlashLaserTargets & (1UL << slot)) == 0) continue;
                    var ang = SbExAngleFromDirection(
                        t.Actor.Position.X - EndwalkerUltimateCatalog.DSW1Center.X,
                        t.Actor.Position.Z - EndwalkerUltimateCatalog.DSW1Center.Z);
                    yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw1SlashLaserRect, EndwalkerUltimateCatalog.DSW1Center, ang, default), false);
                }
                yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw1SlashCone, EndwalkerUltimateCatalog.DSW1Center, dsw1SlashConeDir, default), false);
                break;
            case "ShiningBladeKnockback":
                foreach (var tear in Actors.Values)
                    if (!tear.Destroyed && tear.Actor.Oid == 0x330Fu)
                        yield return new(EwExMakeCast(rule, tear, EndwalkerUltimateCatalog.Dsw1Circle9, tear.Actor.Position, 0f, default), false);
                break;
            case "ShiningBladeFlares":
                var max = Math.Min(dsw1ShiningFlares.Count, 7);
                for (var i = 0; i < max; ++i)
                    yield return new(EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw1Circle9,
                        SbExQuantized(EndwalkerUltimateCatalog.DSW1Center + dsw1ShiningFlares[i]), 0f, default), false);
                break;
            case "PureOfHeartBrightwing":
                foreach (var a in EwExBaitVisible(viewer, rule, dsw1BrightwingBaits, false)) yield return a;
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> Dsw1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "HolyShieldBash":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw1ShieldBashBaits, false))
                    yield return (c, safe, false);
                break;
            case "HolyBladedance":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw1BladedanceBaits, false))
                    yield return (c, safe, false);
                break;
            case "Heavensblaze":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, dsw1HeavensblazeStacks, []))
                    yield return (c, safe, false);
                break;
            case "HyperdimensionalSlash":
                foreach (var (pos, _, risky) in dsw1SlashTears)
                    yield return (EwExMakeCast(rule, Primary!, EndwalkerUltimateCatalog.Dsw1Circle9, pos, 0f, default), !risky, false);
                break;
            case "ShiningBladeExecution" when dsw1ExecutionTarget != null:
                yield return (EwExMakeCast(rule, dsw1ExecutionTarget, EndwalkerUltimateCatalog.Dsw1Circle5, dsw1ExecutionTarget.Actor.Position, 0f, default), false, false);
                break;
            case "HeavensflameKnockback":
                var vSlot = SbExSlot(viewer);
                if (vSlot is >= 0 and < 64 && dsw1HfIcons[vSlot] != 0)
                {
                    foreach (var (slot, _) in SbExLivingParty(false))
                        if (slot is >= 0 and < 64 && slot != vSlot)
                            yield return (EwExMakeCast(rule, viewer, EndwalkerUltimateCatalog.Dsw1Circle10, dsw1HfAdjPos[slot], 0f, default), false, false);
                }
                break;
            case "PureOfHeartBrightwing":
                foreach (var (c, safe) in EwExBaitOutlines(viewer, rule, dsw1BrightwingBaits, false))
                    yield return (c, safe, false);
                break;
            case "PureOfHeartSkyblindBait":
                foreach (var (slot, p) in SbExLivingParty(false))
                    if (slot is >= 0 and < 64 && (dsw1SkyblindBaiters & (1UL << slot)) != 0)
                        yield return (EwExMakeCast(rule, p, EndwalkerUltimateCatalog.Dsw1Circle3, p.Actor.Position, 0f, default), false, false);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> Dsw1ForegroundLines(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var viewerId = Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? SourcePlayerId;
        var viewer = Actors.GetValueOrDefault(viewerId);
        var vSlot = viewer != null ? SbExSlot(viewer) : -1;
        switch (rule.Component)
        {
            case "HolyShieldBash":
                foreach (var b in dsw1ShieldBashBaits)
                    if (!b.Source.Actor.Dead)
                        yield return (b.Source.Actor.Position, b.Target.Actor.Position, false, true);
                break;
            case "HyperdimensionalSlash":
                if (viewer != null && vSlot is >= 0 and < 64 && (dsw1SlashLaserTargets & (1UL << vSlot)) != 0)
                    yield return (EndwalkerUltimateCatalog.DSW1Center, Dsw1TearPosition(viewer), false, true);
                break;
            case "HeavensflameKnockback":
                if (viewer != null && Dsw1HfFindPartner(vSlot) is >= 0 and var pSlot && SbExPartyMemberActor(pSlot) is { } partner)
                    yield return (viewer.Actor.Position, partner.Actor.Position, true, false);
                break;
        }
    }

    private int Dsw1HfFindPartner(int slot)
    {
        if (slot is < 0 or >= 64) return -1;
        if ((dsw1HfBrokenTethers & (1UL << slot)) != 0 || dsw1HfIcons[slot] == 0) return -1;
        for (var i = 0; i < 64; ++i)
            if (i != slot && dsw1HfIcons[i] == dsw1HfIcons[slot])
                return i;
        return -1;
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Dsw1Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "ShiningBladeKnockback" when dsw1ShiningKbCasters.Count > 0:
                if (!EwExIsKnockbackImmune(viewer, dsw1ShiningKbCasters[0].Activation))
                {
                    var from = viewer.Actor.Position;
                    var to = UwuKbPoint(from, dsw1ShiningKbCasters[0].Origin, 16f);
                    if (to != from) yield return (from, to, false);
                }
                break;
            case "HeavensflameKnockback" when dsw1HeavensflameKbCasters.Count > 0:
                if (!EwExIsKnockbackImmune(viewer, dsw1HeavensflameKbCasters[0].Activation))
                {
                    var from = viewer.Actor.Position;
                    var to = UwuKbPoint(from, dsw1HeavensflameKbCasters[0].Origin, 16f);
                    if (to != from) yield return (from, to, false);
                }
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool ImportantCyan)> Dsw1ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "HolyShieldBash":
                foreach (var b in dsw1ShieldBashBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                        yield return (b.Target, true, false, false);
                break;
            case "HolyBladedance":
                foreach (var b in dsw1BladedanceBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                        yield return (b.Target, false, false, true);
                break;
            case "Heavensblaze":
                foreach (var s in dsw1HeavensblazeStacks)
                    if (!ReferenceEquals(s.Target, viewer))
                        yield return (s.Target, false, false, true);
                break;
            case "ShiningBladeExecution" when dsw1ExecutionTarget != null && !ReferenceEquals(dsw1ExecutionTarget, viewer):
                yield return (dsw1ExecutionTarget, true, false, false);
                break;
            case "HeavensflameKnockback":
                var vSlot = SbExSlot(viewer);
                if (vSlot is >= 0 and < 64 && dsw1HfIcons[vSlot] != 0 && (dsw1HfBrokenTethers & (1UL << vSlot)) == 0)
                {
                    foreach (var (slot, p) in SbExLivingParty(true))
                        if (slot is >= 0 and < 64 && !ReferenceEquals(p, viewer) && dsw1HfIcons[slot] == dsw1HfIcons[vSlot])
                            yield return (p, false, false, true);
                }
                break;
            case "PureOfHeartBrightwing":
                foreach (var b in dsw1BrightwingBaits)
                    if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                        yield return (b.Target, false, false, true);
                break;
            case "PureOfHeartSkyblindBait":
                foreach (var (slot, p) in SbExLivingParty(true))
                    if (slot is >= 0 and < 64 && !ReferenceEquals(p, viewer) && (dsw1SkyblindBaiters & (1UL << slot)) != 0)
                        yield return (p, true, false, false);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool IsDanger)> Dsw1DrawActors()
    {
        if (Primary is { Destroyed: false } p) yield return (p, false, true);
        if (dsw1Grinnaux is { Destroyed: false } g) yield return (g, false, true);
        if (dsw1Charibert is { Destroyed: false } c) yield return (c, false, true);
    }

    private IEnumerable<BozjaHint> Dsw1Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "HolyShieldBash":
                foreach (var h in EwExBaitHints(viewer, dsw1ShieldBashBaits, false, dsw1ShieldBashForbidden)) yield return h;
                break;
            case "HolyBladedance":
                foreach (var h in EwExBaitHints(viewer, dsw1BladedanceBaits, false, 0)) yield return h;
                break;
            case "Heavensblaze":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dsw1HeavensblazeStacks, [])) yield return h;
                break;
            case "HyperdimensionalSlash" when dsw1SlashLaserTargets != 0:
                var tearIndex = dsw1SlashTears.FindIndex(t => ReferenceEquals(t.Source, viewer));
                yield return new(tearIndex >= 0 ? "Next: laser" : "Next: cone", false);
                if (tearIndex >= 0)
                {
                    if (dsw1SlashTears[tearIndex].Risky) yield return new("Aim away from other tears!", true);
                    if (SbExInCircle(viewer.Actor.Position, dsw1SlashTears[tearIndex].Pos, 9f))
                        yield return new("Stay closer to center!", true);
                }
                foreach (var (tSlot, t) in SbExLivingParty(false))
                {
                    if (tSlot is < 0 or >= 64 || tSlot == slot || (dsw1SlashLaserTargets & (1UL << tSlot)) == 0) continue;
                    var ang = SbExAngleFromDirection(
                        t.Actor.Position.X - EndwalkerUltimateCatalog.DSW1Center.X,
                        t.Actor.Position.Z - EndwalkerUltimateCatalog.DSW1Center.Z);
                    var (sin, cos) = EwExDir(ang);
                    if (SbExRectCheck(viewer.Actor.Position, EndwalkerUltimateCatalog.DSW1Center, sin, cos, 70f, 0f, 4f))
                    {
                        yield return new("GTFO from laser aoe!", true);
                        break;
                    }
                }
                var hitByCone = SbExConeCheck(viewer.Actor.Position, EndwalkerUltimateCatalog.DSW1Center, 40f, dsw1SlashConeDir, 60f * (MathF.PI / 180f));
                if (tearIndex >= 0 && hitByCone) yield return new("GTFO from cone aoe!", true);
                else if (tearIndex < 0 && !hitByCone) yield return new("Stack with others!", true);
                break;
            case "ShiningBladeKnockback" when dsw1ShiningKbCasters.Count > 0:
                if (!EwExIsKnockbackImmune(viewer, dsw1ShiningKbCasters[0].Activation))
                {
                    var from = viewer.Actor.Position;
                    var to = UwuKbPoint(from, dsw1ShiningKbCasters[0].Origin, 16f);
                    if (to != from)
                    {
                        if (!Dsw1InBounds(to)) yield return new("About to be knocked into wall!", true);
                        if (Actors.Values.Any(t => !t.Destroyed && t.Actor.Oid == 0x330Fu && SbExInCircle(t.Actor.Position, to, 9f)))
                            yield return new("About to be knocked into tear!", true);
                        var ox = to.X - EndwalkerUltimateCatalog.DSW1Center.X;
                        var oz = to.Z - EndwalkerUltimateCatalog.DSW1Center.Z;
                        if (dsw1DirToAdelphel.X * ox + dsw1DirToAdelphel.Z * oz > 0f)
                            yield return new("Aim away from boss!", true);
                    }
                }
                break;
            case "ShiningBladeFlares":
                var flareMax = Math.Min(dsw1ShiningFlares.Count, 7);
                for (var i = 0; i < flareMax; ++i)
                {
                    if (SbExInCircle(viewer.Actor.Position, SbExQuantized(EndwalkerUltimateCatalog.DSW1Center + dsw1ShiningFlares[i]), 9f))
                    {
                        yield return new("GTFO from explosion!", true);
                        break;
                    }
                }
                break;
            case "ShiningBladeExecution" when dsw1ExecutionTarget != null:
                if (ReferenceEquals(dsw1ExecutionTarget, viewer))
                {
                    if (SbExLivingParty(false).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 5f)))
                        yield return new("GTFO from raid!", true);
                }
                else if (SbExInCircle(viewer.Actor.Position, dsw1ExecutionTarget.Actor.Position, 5f))
                {
                    yield return new("GTFO from tank!", true);
                }
                break;
            case "HeavensflameKnockback" when slot is >= 0 and < 64 && dsw1HfIcons[slot] != 0:
                if (dsw1HeavensflameKbCasters.Count > 0 && EwExIsKnockbackImmune(viewer, Now))
                    yield return new("Cancel knockback immunity!", true);
                var adjPos = dsw1HfAdjPos[slot];
                if (!Dsw1InBounds(adjPos))
                    yield return new("About to be knocked into wall!", true);
                if (SbExLivingParty(false).Any(p => p.Slot != slot && p.Slot is >= 0 and < 64 && SbExInCircle(dsw1HfAdjPos[p.Slot], adjPos, 10f)))
                    yield return new("Spread!", true);
                if (Dsw1HfFindPartner(slot) is >= 0 and var partnerSlot && SbExInCircle(dsw1HfAdjPos[partnerSlot], adjPos, 32f))
                    yield return new("Aim to break tether!", true);
                break;
            case "PureOfHeartBrightwing":
                foreach (var h in EwExBaitHints(viewer, dsw1BrightwingBaits, false, dsw1BrightwingForbidden)) yield return h;
                break;
            case "PureOfHeartSkyblindBait" when slot is >= 0 and < 64 && (dsw1SkyblindBaiters & (1UL << slot)) != 0:
                if (SbExLivingParty(false).Any(p => p.Slot is >= 0 and < 64 && (dsw1SkyblindBaiters & (1UL << p.Slot)) == 0
                    && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 3f)))
                {
                    yield return new("GTFO from raid!", true);
                }
                break;
        }
    }

    private IEnumerable<string> Dsw1GlobalHints(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        if (rule.Component == "HoliestHallowing" && dsw1HallowCasters.Count > 0)
            yield return "Interrupt!";
    }

    private IEnumerable<BozjaZone> Dsw1Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "HolyShieldBash":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw1ShieldBashBaits, false)) yield return z;
                break;
            case "HolyBladedance":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw1BladedanceBaits, false)) yield return z;
                break;
            case "Heavensblaze":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dsw1HeavensblazeStacks, [])) yield return z;
                break;
            case "ShiningBladeFlares":
                foreach (var aoe in Dsw1Visible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"sbult/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                            aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "PureOfHeartBrightwing":
                foreach (var z in EwExBaitNavigation(viewer, rule, dsw1BrightwingBaits, false)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> Dsw1Damage(BozjaRule rule)
    {
        if (!sbUltActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "HolyShieldBash":
                foreach (var d in EwExBaitDamage(dsw1ShieldBashBaits, true, "Tankbuster")) yield return d;
                break;
            case "Heavensblaze":
                foreach (var d in EwExUniformStackSpreadDamage(dsw1HeavensblazeStacks, [], raidwideOnResolve: false)) yield return d;
                break;
        }
    }
}
