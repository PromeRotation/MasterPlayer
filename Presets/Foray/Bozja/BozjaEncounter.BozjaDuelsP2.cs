using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsDuel1Gabriel => Definition == Duel1GabrielCatalog.Definition;
    internal bool IsDuel4Dabog => Definition == Duel4DabogCatalog.Definition;
    internal bool IsDuel5Menenius => Definition == Duel5MeneniusCatalog.Definition;
    internal bool IsBozjaDuelP2 => IsDuel1Gabriel || IsDuel4Dabog || IsDuel5Menenius;

    internal BozjaDelubrumTimeline? DuelTimeline { get; private set; }

    private sealed class DuelChaserState(long generation, BozjaRule rule, BozjaActor source, BozjaActor target,
        Vector3 previous, float moveDistance, float radius, double interval, int remaining, int maxCasts, DateTime activation)
    {
        internal long Generation { get; } = generation;
        internal BozjaRule Rule { get; } = rule;
        internal BozjaActor Source { get; } = source;
        internal BozjaActor Target { get; } = target;
        internal Vector3 Previous { get; set; } = previous;
        internal float MoveDistance { get; set; } = moveDistance;
        internal float Radius { get; } = radius;
        internal double Interval { get; } = interval;
        internal int Remaining { get; set; } = remaining;
        internal int MaxCasts { get; } = maxCasts;
        internal DateTime Activation { get; set; } = activation;

        internal Vector3 Predicted()
        {
            var loc = Target.Actor.Position with { Y = 0 };
            var dx = loc.X - Previous.X;
            var dz = loc.Z - Previous.Z;
            var dist = MathF.Sqrt(dx * dx + dz * dz);
            var pos = dist > MoveDistance ? Previous + (MoveDistance / dist) * new Vector3(dx, 0f, dz) : loc;
            return DungeonEncounter.QuantizedDungeonPosition(pos);
        }
    }

    private sealed class DuelMarchPlayer
    {
        internal readonly List<(float Dir, float Duration, DateTime Activation)> PendingMoves = [];
        internal DateTime ForcedEnd;
    }

    private static readonly GeometryTemplate DuelCannonVoidzoneShape = new CircleTemplate(3f);
    private static readonly GeometryTemplate DuelRayVoidzoneShape = new CircleTemplate(5f);
    private static readonly GeometryTemplate DuelCutterConeShape = new FanTemplate(40f, MathF.PI * 0.5f);
    private static readonly GeometryTemplate DuelCometShape = new CircleTemplate(5f);
    private static readonly GeometryTemplate DuelRayCrossShape = new DungeonCrossTemplate(16f, 3f);
    private static readonly GeometryTemplate DuelBlueMineShape = new CircleTemplate(3.6f);
    private static readonly GeometryTemplate DuelRedTriggerShape = new CircleTemplate(3.6f);
    private static readonly GeometryTemplate DuelRedExplosionShape = new CircleTemplate(8f);
    private static readonly GeometryTemplate DuelSmallTempestShape = RayRectangleTemplate.Symmetric(13f, 10f);
    private static readonly GeometryTemplate DuelLargeTempestShape = RayRectangleTemplate.Symmetric(13f, 35f);
    private static readonly GeometryTemplate DuelRuinationExaShape = new CircleTemplate(4f);
    private static readonly GeometryTemplate DuelGabrielCenterForbidden = new CircleTemplate(13.5f);

    private readonly List<BozjaRule> duelActiveRules = [];
    private readonly Dictionary<string, int> duelCounts = [];

    // VoidzoneAtCastTarget shared state (MagitekCannonVoidzone, RightArmRayVoidzone)
    private readonly List<(BozjaActor Caster, BozjaRule Rule, DateTime Activation)> duelVoidzonePredCast = [];
    private readonly List<(Vector3 Pos, DateTime Activation, long Gen, BozjaRule Rule)> duelVoidzonePredEvent = [];

    // StandardChasingAOEs state (MagitekCannonChase, ProactiveMunition)
    private readonly List<DuelChaserState> duelChasers = [];
    private readonly List<BozjaActor> duelChaserTargets = [];
    private ulong duelChaserTargetsMask;

    // StayMove state (DynamicSensoryJammer / ReactiveMunition vs SenseWeakness)
    private readonly DateTime[] duelStayExpire = new DateTime[64];
    private readonly DateTime[] duelMoveExpire = new DateTime[64];
    private readonly float[] duelPrevY = new float[64];

    // Gabriel EnhancedMobility & Weakpoint & InfraredHomingMissileBait
    private (Vector3 Origin, DateTime Activation)? duelGabrielKb;
    private Vector3 duelGabrielTower;
    private readonly List<BozjaActor> duelGabrielWeakpointCasters = [];
    private readonly Dictionary<ulong, float> duelGabrielWeakpoints = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, long Gen)> duelGabrielBaits = [];

    // Dabog state
    private int duelDabogCutterState;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation, long Gen)> duelDabogCutterAoes = [];
    private (Vector3 Origin, float Distance, DateTime Activation)? duelDabogCutterKb;
    private readonly List<(BozjaActor Caster, Vector3 Origin, float Distance, DateTime Activation, long Gen)> duelDabogComets = [];
    private DateTime duelDabogRayActivation;
    private readonly List<(BozjaActor Sphere, float RotNext, float Increment, int Left)> duelDabogRaySpheres = [];
    private readonly List<(Vector3 Origin, float Rotation, float Increment, DateTime NextAct, int Remaining, long Gen)> duelDabogRaySeqs = [];
    private readonly List<BozjaAoe> duelDabogRayAoes = [];
    private int duelDabogRayLastCount, duelDabogRayLastVersion;

    // Menenius state
    private BozjaActor? duelGunberdCaster;
    private bool duelDarkLoaded, duelWindslicerLoaded, duelGunberding;
    private readonly Dictionary<ulong, DuelMarchPlayer> duelMarchStates = [];
    private readonly List<(Vector3 Origin, long Gen)> duelBlueMines = [];
    private readonly List<(Vector3 Origin, float Radius, bool Detonating, long Gen)> duelRedMines = [];
    private sealed class DuelExaChannel
    {
        public readonly List<BozjaExaflare> Lines = [];
        public readonly List<BozjaAoe> Published = [];
        public int Version, LastVersion, LastCount;
    }

    private readonly Dictionary<string, DuelExaChannel> duelP2Exa = [];
    private DuelExaChannel GetDuelExa(string component)
        => duelP2Exa.TryGetValue(component, out var ch) ? ch : (duelP2Exa[component] = new());

    internal bool DuelHas(string component) => duelActiveRules.Any(r => r.Component == component);
    internal int DuelCount(string component) => duelCounts.GetValueOrDefault(component);
    internal int DuelCasters(string component) => Casts.Count(c => c.Rule.Component == component);
    internal int DuelStayRequirement(int slot) => slot is >= 0 and < 64 && duelStayExpire[slot] != default ? 1 : 0;
    internal bool DuelGabrielHasBait => duelGabrielBaits.Count != 0;
    internal int DabogCutterState => duelDabogCutterState;
    internal bool DabogRayBuffedActive => duelDabogRaySeqs.Count != 0;

    internal void ResetDuelCount(string component) => duelCounts[component] = 0;

    internal void ActivateDuelRule(string name)
    {
        DeactivateDuelRule(name);
        var rule = Definition.Rules.Single(r => r.Component == name);
        duelActiveRules.Add(rule);
        duelCounts[name] = 0;
        ResetDuelRuleState(name);
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null)
                Start(actor, rule);
            if (name is "EnhancedMobility" or "RightArmCometShort" or "RightArmCometLong" or "LeftArmMetalCutterKnockbackShort" or "LeftArmMetalCutterKnockbackLong")
                foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>()) DuelP2Status(actor, status, true);
        }
    }

    internal void DeactivateDuelRule(string name)
    {
        var rule = Definition.Rules.Single(r => r.Component == name);
        duelActiveRules.Remove(rule);
        duelCounts.Remove(name);
        Casts.RemoveAll(c => c.Rule == rule);
        ResetDuelRuleState(name, rule);
    }

    private void ResetDuelRuleState(string name, BozjaRule? rule = null)
    {
        switch (name)
        {
            case "MagitekCannonVoidzone":
            case "RightArmRayVoidzone":
                duelVoidzonePredCast.RemoveAll(v => v.Rule.Component == name);
                duelVoidzonePredEvent.RemoveAll(v => v.Rule.Component == name);
                break;
            case "MagitekCannonChase":
            case "ProactiveMunition":
                duelChasers.RemoveAll(c => c.Rule.Component == name);
                duelChaserTargets.Clear();
                duelChaserTargetsMask = 0;
                break;
            case "DynamicSensoryJammer":
            case "ReactiveMunition":
                Array.Clear(duelStayExpire);
                break;
            case "SenseWeakness":
                Array.Clear(duelMoveExpire);
                break;
            case "EnhancedMobility":
                duelGabrielKb = null;
                duelGabrielTower = default;
                break;
            case "EnhancedMobilityWeakpoint":
                duelGabrielWeakpointCasters.Clear();
                duelGabrielWeakpoints.Clear();
                break;
            case "InfraredHomingMissileBait":
                duelGabrielBaits.Clear();
                break;
            case "LeftArmMetalCutterAOE":
                duelDabogCutterState = 0;
                duelDabogCutterAoes.Clear();
                break;
            case "LeftArmMetalCutterKnockbackShort":
            case "LeftArmMetalCutterKnockbackLong":
                duelDabogCutterKb = null;
                break;
            case "RightArmCometShort":
            case "RightArmCometLong":
                duelDabogComets.Clear();
                break;
            case "RightArmRayBuffed":
                duelDabogRayActivation = default;
                duelDabogRaySpheres.Clear();
                duelDabogRaySeqs.Clear();
                duelDabogRayAoes.Clear();
                duelDabogRayLastCount = 0;
                duelDabogRayLastVersion = 0;
                break;
            case "GunberdShot":
                duelGunberdCaster = null;
                duelDarkLoaded = duelWindslicerLoaded = duelGunberding = false;
                break;
            case "MagitekImpetus":
                duelMarchStates.Clear();
                break;
            case "BlueHiddenMines":
                duelBlueMines.Clear();
                break;
            case "RedHiddenMines":
                duelRedMines.Clear();
                break;
            case "LargeGigaTempest":
            case "SmallGigaTempest":
            case "RuinationExaflare":
                duelP2Exa.Remove(name);
                break;
        }
    }

    internal void ClearDuelTimelineComponents()
    {
        duelActiveRules.Clear();
        duelCounts.Clear();
        Casts.Clear();
        ResetDuelP2Fields();
    }

    private void ClearBozjaDuelsP2()
    {
        DuelTimeline?.Stop();
        DuelTimeline = null;
        duelActiveRules.Clear();
        duelCounts.Clear();
        ResetDuelP2Fields();
    }

    private void ResetDuelP2Fields()
    {
        duelVoidzonePredCast.Clear();
        duelVoidzonePredEvent.Clear();
        duelChasers.Clear();
        duelChaserTargets.Clear();
        duelChaserTargetsMask = 0;
        Array.Clear(duelStayExpire);
        Array.Clear(duelMoveExpire);
        Array.Clear(duelPrevY);
        duelGabrielKb = null;
        duelGabrielTower = default;
        duelGabrielWeakpointCasters.Clear();
        duelGabrielWeakpoints.Clear();
        duelGabrielBaits.Clear();
        duelDabogCutterState = 0;
        duelDabogCutterAoes.Clear();
        duelDabogCutterKb = null;
        duelDabogComets.Clear();
        duelDabogRayActivation = default;
        duelDabogRaySpheres.Clear();
        duelDabogRaySeqs.Clear();
        duelDabogRayAoes.Clear();
        duelDabogRayLastCount = duelDabogRayLastVersion = 0;
        duelGunberdCaster = null;
        duelDarkLoaded = duelWindslicerLoaded = duelGunberding = false;
        duelMarchStates.Clear();
        duelBlueMines.Clear();
        duelRedMines.Clear();
        duelP2Exa.Clear();
    }

    private void DuelP2Status(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsBozjaDuelP2 || !Active)
            return;
        var sid = status.Id;
        if (IsDuel1Gabriel)
        {
            if (sid == 1269u && DuelHas("DynamicSensoryJammer") && ViewerSlot(actor) is >= 0 and < 64 and var dSlot)
                duelStayExpire[dSlot] = gain ? status.ExpiresAt : default;
            else if (sid == 1253u && gain && DuelHas("InfraredHomingMissileBait") && Primary != null)
                duelGabrielBaits.Add((Primary, actor, status.ExpiresAt, ++serial));
            else if (sid is 1707u or 1708u or 1709u && DuelHas("EnhancedMobilityWeakpoint"))
            {
                var idx = sid switch { 1708u => 1, 1709u => 2, 1707u => 3, _ => -1 };
                if (idx >= 0)
                {
                    if (gain) duelGabrielWeakpoints[actor.Actor.Id] = idx * 90f * (MathF.PI / 180f);
                    else duelGabrielWeakpoints.Remove(actor.Actor.Id);
                }
            }
        }
        else if (IsDuel5Menenius)
        {
            if (sid == 1072u && DuelHas("ReactiveMunition") && ViewerSlot(actor) is >= 0 and < 64 and var rSlot)
                duelStayExpire[rSlot] = gain ? status.ExpiresAt : default;
            else if (sid is 1293u or 1295u or 1294u or 1296u or 1257u or 3629u && DuelHas("MagitekImpetus"))
            {
                if (!duelMarchStates.TryGetValue(actor.Actor.Id, out var st))
                    duelMarchStates[actor.Actor.Id] = st = new();
                var kind = sid switch { 1293u => 0, 1295u => 1, 1294u => 2, 1296u => 3, 1257u => 4, _ => 5 };
                if (gain)
                {
                    if (kind >= 4) st.ForcedEnd = status.ExpiresAt;
                    else
                    {
                        st.PendingMoves.Add((kind * 90f * (MathF.PI / 180f), 3f, status.ExpiresAt));
                        st.PendingMoves.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                    }
                }
                else
                {
                    if (kind >= 4) st.ForcedEnd = default;
                    else
                    {
                        var dir = kind * 90f * (MathF.PI / 180f);
                        for (var i = 0; i < st.PendingMoves.Count; ++i)
                            if (MathF.Abs(st.PendingMoves[i].Dir - dir) < 1e-4f)
                            {
                                st.PendingMoves.RemoveAt(i);
                                break;
                            }
                    }
                }
            }
        }
    }

    private bool StartDuelP2(BozjaActor actor, BozjaRule rule)
    {
        if (!IsBozjaDuelP2 || actor.Cast == null)
            return false;
        var aid = actor.Cast.ActionId;
        switch (rule.Component)
        {
            case "MagitekCannonVoidzone":
            case "RightArmRayVoidzone":
                duelVoidzonePredCast.Add((actor, rule, Activation(actor)));
                return true;
            case "MagitekCannonChase":
            case "ProactiveMunition":
                if (aid == rule.Actions[0])
                {
                    var pos = actor.Cast.Location with { Y = 0 };
                    BozjaActor? target = null;
                    var minDistSq = float.MaxValue;
                    foreach (var cand in duelChaserTargets)
                    {
                        var d = DistanceSquared(cand.Actor.Position, pos);
                        if (d < minDistSq) { minDistSq = d; target = cand; }
                    }
                    if (target != null)
                    {
                        duelChaserTargets.Remove(target);
                        if (ViewerSlot(target) is >= 0 and < 64 and var tSlot)
                            duelChaserTargetsMask &= ~(1UL << tSlot);
                        var isGabriel = rule.Component == "MagitekCannonChase";
                        duelChasers.Add(new(++serial, rule, actor, target, pos, 0f,
                            isGabriel ? 3f : 6f, isGabriel ? 3.2d : 1d, 5, 5, Activation(actor)));
                    }
                    if (rule.Component == "MagitekCannonChase")
                        AdvanceDuelChaser(rule, pos, 30f);
                }
                else if (rule.Component == "MagitekCannonChase" && aid == rule.Actions[1])
                    AdvanceDuelChaser(rule, actor.Cast.Location with { Y = 0 }, 30f);
                return true;
            case "DynamicSensoryJammer":
            case "ReactiveMunition":
            case "MagitekImpetus":
            case "BlueHiddenMines":
                return true;
            case "EnhancedMobility":
                if (aid == 20111u)
                    duelGabrielKb = (actor.Actor.Position with { Y = 0 }, Activation(actor));
                else if (aid == 21480u)
                    duelGabrielTower = actor.Cast.Location with { Y = 0 };
                return true;
            case "EnhancedMobilityWeakpoint":
                if (aid == 20111u && !duelGabrielWeakpointCasters.Contains(actor))
                    duelGabrielWeakpointCasters.Add(actor);
                return true;
            case "InfraredHomingMissileBait":
                if (aid == 21398u) duelGabrielBaits.Clear();
                return true;
            case "LeftArmMetalCutterAOE":
                if (aid == 24253u)
                    duelDabogCutterAoes.Add((actor.Cast.Location with { Y = 0 }, actor.Cast.Rotation ?? actor.Actor.Rotation,
                        Activation(actor), ++serial));
                return true;
            case "LeftArmMetalCutterKnockbackShort":
            case "LeftArmMetalCutterKnockbackLong":
                if (aid is 24251u or 24261u)
                    duelDabogCutterKb = (actor.Actor.Position with { Y = 0 },
                        rule.Component == "LeftArmMetalCutterKnockbackShort" ? 5f : 15f, Activation(actor, 0.6d));
                return true;
            case "RightArmCometShort":
            case "RightArmCometLong":
                duelDabogComets.Add((actor, actor.Cast.Location with { Y = 0 },
                    rule.Component == "RightArmCometShort" ? 12f : 25f, Activation(actor), ++serial));
                return true;
            case "RightArmRayBuffed":
                if (aid == 24273u) duelDabogRayActivation = Activation(actor);
                return true;
            case "SenseWeakness":
                if (aid == 23893u && Actors.GetValueOrDefault(actor.Actor.TargetId) is { } swTgt
                    && ViewerSlot(swTgt) is >= 0 and < 64 and var swSlot)
                    duelMoveExpire[swSlot] = Activation(actor);
                return true;
            case "RedHiddenMines":
                if (aid == 23892u)
                {
                    for (var i = 0; i < duelRedMines.Count; ++i)
                        duelRedMines[i] = (duelRedMines[i].Origin, 8f, true, ++serial);
                }
                return true;
            case "SmallGigaTempest":
            case "LargeGigaTempest":
            {
                var advance = MeneniusTempestAdvance(actor.Actor.Position);
                var ch = GetDuelExa(rule.Component);
                if (advance != null)
                    ch.Lines.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 },
                        actor.Actor.Rotation, Activation(actor))
                    {
                        ShapeOverride = rule.Component == "SmallGigaTempest" ? DuelSmallTempestShape : DuelLargeTempestShape,
                    }, advance.Value, 5, 5, 0.9d));
                ++ch.Version;
                return true;
            }
            case "RuinationExaflare":
            {
                var rot = actor.Cast.Rotation ?? actor.Actor.Rotation;
                var (s, c) = ((float, float))Math.SinCos(rot);
                var ch = GetDuelExa(rule.Component);
                ch.Lines.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0f, Activation(actor))
                {
                    ShapeOverride = DuelRuinationExaShape,
                }, 4f * new Vector3(s, 0f, c), 6, 6, 1.1d));
                ++ch.Version;
                return true;
            }
            case "GunberdShot":
                if (aid == 23884u) duelDarkLoaded = true;
                else if (aid == 23883u) duelWindslicerLoaded = true;
                else if (aid is 23886u or 23885u) { duelGunberding = true; duelGunberdCaster = actor; }
                return true;
        }
        return false;
    }

    private bool FinishDuelP2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsBozjaDuelP2)
            return false;
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "MagitekCannonVoidzone":
            case "RightArmRayVoidzone":
                duelVoidzonePredCast.RemoveAll(v => v.Rule == rule && v.Caster.Actor.Id == actor.Actor.Id);
                return true;
            case "MagitekCannonChase":
            case "ProactiveMunition":
            case "DynamicSensoryJammer":
            case "ReactiveMunition":
            case "SenseWeakness":
            case "MagitekImpetus":
            case "BlueHiddenMines":
            case "RedHiddenMines":
            case "SmallGigaTempest":
            case "LargeGigaTempest":
            case "RuinationExaflare":
            case "LeftArmMetalCutterKnockbackShort":
            case "LeftArmMetalCutterKnockbackLong":
            case "RightArmRayBuffed":
            case "InfraredHomingMissileBait":
                return true;
            case "EnhancedMobility":
                if (aid == 20111u) duelGabrielKb = null;
                return true;
            case "EnhancedMobilityWeakpoint":
                if (aid == 20111u) duelGabrielWeakpointCasters.Remove(actor);
                return true;
            case "LeftArmMetalCutterAOE":
                if (aid == 24253u && duelDabogCutterState == 0)
                {
                    var act = Now.AddSeconds(5.1d);
                    for (var i = 0; i < duelDabogCutterAoes.Count; ++i)
                    {
                        var c = duelDabogCutterAoes[i];
                        duelDabogCutterAoes[i] = (c.Origin, c.Rotation + MathF.PI, act, ++serial);
                    }
                    duelDabogCutterState = 1;
                }
                else if (aid == 24254u)
                {
                    duelDabogCutterState = 2;
                    duelDabogCutterAoes.Clear();
                }
                return true;
            case "RightArmCometShort":
            case "RightArmCometLong":
                for (var i = 0; i < duelDabogComets.Count; ++i)
                    if (duelDabogComets[i].Caster.Actor.Id == actor.Actor.Id)
                    {
                        duelDabogComets.RemoveAt(i);
                        break;
                    }
                return true;
            case "GunberdShot":
                if (aid == 23886u) { duelDarkLoaded = false; duelGunberding = false; }
                else if (aid == 23885u) { duelWindslicerLoaded = false; duelGunberding = false; }
                return true;
        }
        return false;
    }

    private void DuelP2Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsBozjaDuelP2 || !Active)
            return;
        if (icon == 197u && (DuelHas("MagitekCannonChase") || DuelHas("ProactiveMunition")))
        {
            duelChaserTargets.Add(actor);
            if (Party.FirstOrDefault(p => p.EntityId == target)?.Slot is >= 0 and < 64 and var slot)
                duelChaserTargetsMask |= 1UL << slot;
        }
        else if (IsDuel4Dabog && icon is 156u or 157u && DuelHas("RightArmRayBuffed"))
        {
            var inc = (icon == 156u ? -15f : 15f) * (MathF.PI / 180f);
            var pos = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position);
            duelDabogRaySeqs.Add((pos, actor.Actor.Rotation, inc, duelDabogRayActivation, 11, ++serial));
            duelDabogRaySpheres.Add((actor, actor.Actor.Rotation, inc, 11));
        }
    }

    private void DuelP2Effect(BozjaActor? caster, uint action, ulong target, Vector3 position)
    {
        if (!IsBozjaDuelP2 || !Active)
            return;
        foreach (var rule in duelActiveRules)
        {
            switch (rule.Component)
            {
                case "MissileLauncher" when action == 20115u:
                case "EnhancedMobility" when action == 20111u:
                case "Burst" when action == 21480u:
                case "InfraredHomingMissile" when action == 21398u:
                case "LeftArmMetalCutterKnockbackShort" when action == 24255u:
                case "LeftArmMetalCutterKnockbackLong" when action == 24256u:
                case "RightArmCometShort" when action == 24258u:
                case "RightArmCometLong" when action == 24259u:
                case "RightArmRayNormal" when action == 24271u:
                case "LeftArmWave" when action == 24269u:
                    duelCounts[rule.Component] = duelCounts.GetValueOrDefault(rule.Component) + 1;
                    break;
                case "MagitekCannonVoidzone" when action is 20109u or 20110u:
                case "RightArmRayVoidzone" when action == 24275u:
                {
                    duelCounts[rule.Component] = duelCounts.GetValueOrDefault(rule.Component) + 1;
                    var pos = (Actors.GetValueOrDefault(target)?.Actor.Position ?? position) with { Y = 0 };
                    duelVoidzonePredEvent.Add((pos, Now.AddSeconds(0.9f), ++serial, rule));
                    break;
                }
                case "RightArmRayBuffed" when action is 24273u or 24274u && caster != null:
                    duelCounts[rule.Component] = duelCounts.GetValueOrDefault(rule.Component) + 1;
                    for (var i = 0; i < duelDabogRaySpheres.Count; ++i)
                    {
                        var s = duelDabogRaySpheres[i];
                        if (DistanceSquared(s.Sphere.Actor.Position, caster.Actor.Position) <= 1f)
                        {
                            if (s.Left - 1 == 0) duelDabogRaySpheres.RemoveAt(i);
                            else duelDabogRaySpheres[i] = (s.Sphere, s.RotNext + s.Increment, s.Increment, s.Left - 1);
                            break;
                        }
                    }
                    break;
                case "ProactiveMunition" when action is 23897u or 23898u && caster != null:
                {
                    var pos = target == caster.Actor.Id
                        ? DungeonEncounter.QuantizedDungeonPosition(caster.Actor.Position)
                        : (Actors.GetValueOrDefault(target)?.Actor.Position ?? position) with { Y = 0 };
                    AdvanceDuelChaser(rule, pos, 6f);
                    break;
                }
                case "SenseWeakness" when action == 23893u && caster != null:
                    if (Actors.GetValueOrDefault(caster.Actor.TargetId) is { } swTgt && ViewerSlot(swTgt) is >= 0 and < 64 and var slot)
                        duelMoveExpire[slot] = default;
                    break;
                case "BlueHiddenMines" when caster != null:
                    if (action == 23888u)
                        duelBlueMines.Add((caster.Actor.Position with { Y = 0 }, ++serial));
                    else if (action == 23890u)
                    {
                        for (var i = 0; i < duelBlueMines.Count; ++i)
                            if (DistanceSquared(duelBlueMines[i].Origin, caster.Actor.Position) <= 1f)
                            {
                                duelBlueMines.RemoveAt(i);
                                break;
                            }
                    }
                    break;
                case "RedHiddenMines" when caster != null:
                    if (action == 23889u)
                        duelRedMines.Add((DungeonEncounter.QuantizedDungeonPosition(caster.Actor.Position), 3.6f, false, ++serial));
                    else if (action == 23873u)
                    {
                        for (var i = 0; i < duelRedMines.Count; ++i)
                            if (DistanceSquared(duelRedMines[i].Origin, caster.Actor.Position) <= 1f)
                            {
                                duelRedMines.RemoveAt(i);
                                break;
                            }
                    }
                    break;
                case "SmallGigaTempest" when action is 23877u or 23879u && caster != null:
                case "LargeGigaTempest" when action is 23876u or 23878u && caster != null:
                case "RuinationExaflare" when action is 23881u or 23882u && caster != null:
                    AdvanceDuelExaflare(rule, caster.Actor.Position with { Y = 0 });
                    break;
            }
        }
    }

    private void AdvanceDuelChaser(BozjaRule rule, Vector3 pos, float moveDist)
    {
        DuelChaserState? selected = null;
        var minDistSq = float.MaxValue;
        foreach (var chaser in duelChasers)
        {
            if (chaser.Rule != rule) continue;
            var d = DistanceSquared(chaser.Predicted(), pos);
            if (d < minDistSq) { minDistSq = d; selected = chaser; }
        }
        if (selected == null) return;
        if (--selected.Remaining <= 0)
            duelChasers.Remove(selected);
        else
        {
            selected.Previous = pos;
            selected.MoveDistance = moveDist;
            selected.Activation = Now.AddSeconds(selected.Interval);
        }
        if (duelChasers.All(c => c.Rule != rule))
        {
            duelChaserTargets.Clear();
            duelCounts[rule.Component] = 0;
        }
    }

    private void AdvanceDuelExaflare(BozjaRule rule, Vector3 pos)
    {
        if (!duelP2Exa.TryGetValue(rule.Component, out var ch))
            return;
        for (var i = 0; i < ch.Lines.Count; ++i)
        {
            var line = ch.Lines[i];
            if (DistanceSquared(line.Cast.Origin, pos) <= 1f)
            {
                var rem = line.Left - 1;
                if (rem <= 0) ch.Lines.RemoveAt(i);
                else
                {
                    line.Cast = line.Cast with { Origin = pos + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                    line.Left = rem;
                }
                ++ch.Version;
                return;
            }
        }
    }

    private static Vector3? MeneniusTempestAdvance(Vector3 pos)
    {
        float? angle = null;
        if (pos.Z == 536f) angle = MathF.PI;
        else if (pos.Z == 504f) angle = null; // mirrors upstream GigaTempest.cs:46 (forwardAngle = default on Angle?)
        else if (pos.X == -82f) angle = MathF.PI * 0.5f;
        else if (pos.X == -794f) angle = MathF.PI * 1.5f;
        if (angle == null) return null;
        var (s, c) = ((float, float))Math.SinCos(angle.Value);
        return 8f * new Vector3(s, 0f, c);
    }

    private IEnumerable<BozjaActor> DuelVoidzoneActors(string component)
    {
        var oid = component == "MagitekCannonVoidzone" ? 0x1EB054u : 0x1EB1A4u;
        return Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid && a.Actor.EventState != 7);
    }

    private void UpdateBozjaDuelsP2()
    {
        if (!IsBozjaDuelP2 || !Active)
            return;

        if (duelVoidzonePredEvent.Count != 0)
        {
            foreach (var comp in new[] { "MagitekCannonVoidzone", "RightArmRayVoidzone" })
            {
                if (!DuelHas(comp)) continue;
                foreach (var z in DuelVoidzoneActors(comp))
                    for (var i = 0; i < duelVoidzonePredEvent.Count; ++i)
                        if (duelVoidzonePredEvent[i].Rule.Component == comp
                            && DistanceSquared(duelVoidzonePredEvent[i].Pos, z.Actor.Position) <= 4f)
                        {
                            duelVoidzonePredEvent.RemoveAt(i);
                            break;
                        }
            }
        }

        duelChasers.RemoveAll(c => (c.Target.Destroyed || c.Target.Actor.Dead) && c.Remaining < c.MaxCasts);

        if (IsDuel4Dabog && DuelHas("RightArmRayBuffed"))
        {
            var ver = DuelCount("RightArmRayBuffed");
            if (duelDabogRayLastCount != duelDabogRaySeqs.Count || duelDabogRayLastVersion != ver)
            {
                duelDabogRayLastCount = duelDabogRaySeqs.Count;
                duelDabogRayLastVersion = ver;
                duelDabogRayAoes.Clear();
                if (duelDabogRaySeqs.Count != 0)
                {
                    var rule = Definition.Rules.Single(r => r.Component == "RightArmRayBuffed");
                    foreach (var s in duelDabogRaySeqs)
                    {
                        var remaining = s.Remaining;
                        var num = Math.Min(remaining, 2);
                        var rot = s.Rotation;
                        var time = s.NextAct > Now ? s.NextAct : Now;
                        for (var i = 1; i < num; ++i)
                        {
                            rot += s.Increment;
                            time = time.AddSeconds(1.6d);
                            duelDabogRayAoes.Add(new(new(++serial, rule, Primary!, s.Origin, rot, time)
                            {
                                ShapeOverride = DuelRayCrossShape,
                            }, false));
                        }
                        if (remaining != 0)
                            duelDabogRayAoes.Add(new(new(++serial, rule, Primary!, s.Origin, s.Rotation, s.NextAct)
                            {
                                ShapeOverride = DuelRayCrossShape,
                            }, remaining > 1));
                    }
                }
            }
        }

        if (IsDuel5Menenius)
            foreach (var ch in duelP2Exa.Values)
                if (ch.LastCount != ch.Lines.Count || ch.LastVersion != ch.Version)
                {
                    ch.LastCount = ch.Lines.Count;
                    ch.LastVersion = ch.Version;
                    ch.Published.Clear();
                    BozjaExaflarePublication.Publish(ch.Lines, Now, ch.Published, ref serial);
                }

        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64))
            if (Actors.GetValueOrDefault(member.EntityId) is { } actor)
                duelPrevY[member.Slot] = actor.Actor.Position.Y;
    }

    internal (string Mode, DateTime Activation)? DuelP2SpecialMode(BozjaActor? viewer)
    {
        if (!IsBozjaDuelP2 || !Active || viewer == null)
            return null;
        var slot = ViewerSlot(viewer);
        if (slot is < 0 or >= 64) return null;
        if (duelMoveExpire[slot] != default) return ("Freezing", duelMoveExpire[slot]);
        if (duelStayExpire[slot] != default) return ("Pyretic", duelStayExpire[slot]);
        return null;
    }

    internal IEnumerable<BozjaEye> DuelEyes(BozjaActor? viewer)
    {
        if (!Active || !IsDuel1Gabriel || viewer == null || !DuelHas("EnhancedMobilityWeakpoint"))
            yield break;
        BozjaActor? selected = null;
        var minRem = float.MaxValue;
        foreach (var caster in duelGabrielWeakpointCasters)
        {
            if (DistanceSquared(viewer.Actor.Position, caster.Actor.Position) <= 1600f)
            {
                var rem = caster.Cast != null ? Total(caster.Cast) - caster.Elapsed : 0f;
                if (rem < minRem) { minRem = rem; selected = caster; }
            }
        }
        if (selected != null && duelGabrielWeakpoints.TryGetValue(viewer.Actor.Id, out var angle))
        {
            var rule = Definition.Rules.Single(r => r.Component == "EnhancedMobilityWeakpoint");
            yield return new(-300000 - selected.BirthOrder, selected.Actor.Position, Activation(selected),
                Inverted: true, Forward: angle, Precise: true, Range: 10000f, Rule: rule);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Direction)> DuelP2Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBozjaDuelP2 || !Active)
            yield break;
        switch (rule.Component)
        {
            case "EnhancedMobility" when duelGabrielKb is { } kb && !WindImmune(viewer, kb.Activation):
                foreach (var to in SimpleAway(viewer.Actor.Position, kb.Origin, 12f))
                    yield return (viewer.Actor.Position, to, viewer.Actor.Rotation);
                break;
            case "LeftArmMetalCutterKnockbackShort":
            case "LeftArmMetalCutterKnockbackLong":
                if (duelDabogCutterKb is { } cutKb && !WindImmune(viewer, cutKb.Activation))
                    foreach (var to in SimpleAway(viewer.Actor.Position, cutKb.Origin, cutKb.Distance))
                        yield return (viewer.Actor.Position, to, viewer.Actor.Rotation);
                break;
            case "RightArmCometShort":
            case "RightArmCometLong":
                foreach (var (_, origin, dist, act, _) in duelDabogComets)
                {
                    if (WindImmune(viewer, act) || DistanceSquared(viewer.Actor.Position, origin) > 25f) continue;
                    foreach (var to in SimpleAway(viewer.Actor.Position, origin, dist))
                        yield return (viewer.Actor.Position, to, viewer.Actor.Rotation);
                }
                break;
            case "GunberdShot" when duelGunberding && duelWindslicerLoaded && duelGunberdCaster != null:
                foreach (var to in SimpleAway(viewer.Actor.Position, duelGunberdCaster.Actor.Position, 10f))
                    yield return (viewer.Actor.Position, to, viewer.Actor.Rotation);
                break;
            case "MagitekImpetus" when duelMarchStates.TryGetValue(viewer.Actor.Id, out var st):
            {
                var from = viewer.Actor.Position;
                var dir = viewer.Actor.Rotation;
                if (st.ForcedEnd > Now)
                {
                    var d = 6.6f * (float)(st.ForcedEnd - Now).TotalSeconds;
                    var (s, c) = ((float, float))Math.SinCos(dir);
                    var to = from + d * new Vector3(s, 0f, c);
                    yield return (from, to, dir);
                    from = to;
                }
                var limit = Now.AddSeconds(1d);
                foreach (var m in st.PendingMoves)
                {
                    if (m.Activation > limit) break;
                    dir += m.Dir;
                    var (s, c) = ((float, float))Math.SinCos(dir);
                    var to = from + (6.6f * m.Duration) * new Vector3(s, 0f, c);
                    yield return (from, to, dir);
                    from = to;
                }
                break;
            }
        }
        static IEnumerable<Vector3> SimpleAway(Vector3 pos, Vector3 origin, float distance)
        {
            var dx = pos.X - origin.X;
            var dz = pos.Z - origin.Z;
            var lenSq = dx * dx + dz * dz;
            if (lenSq > 0f)
            {
                var inv = distance / MathF.Sqrt(lenSq);
                yield return new(pos.X + dx * inv, pos.Y, pos.Z + dz * inv);
            }
        }
    }

    internal IEnumerable<(BozjaActor Target, float Radius)> DuelP2BaitOutlines()
    {
        if (!IsDuel1Gabriel || !Active)
            yield break;
        foreach (var (source, target, _, _) in duelGabrielBaits)
            if (!source.Actor.Dead)
                yield return (target, 15f);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> DuelP2ChaserLines()
    {
        if (!IsBozjaDuelP2 || !Active)
            yield break;
        foreach (var chaser in duelChasers)
            yield return (chaser.Previous, chaser.Target.Actor.Position);
    }

    internal IEnumerable<(Vector3 Origin, float Radius, bool Safe, bool Outline, bool Background)> DuelP2TowerViews(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsBozjaDuelP2 || !Active)
            yield break;
        if (rule.Component is "RightArmCometShort" or "RightArmCometLong" && viewer != null)
        {
            foreach (var (_, origin, _, _, _) in duelDabogComets)
                yield return (origin, 5f, DistanceSquared(viewer.Actor.Position, origin) <= 25f, true, false);
        }
        else if (rule.Component == "BlueHiddenMines" && viewer != null)
        {
            var members = Party.Where(p => p.Slot is >= 0 and < 64)
                .Select(p => Actors.GetValueOrDefault(p.EntityId)).OfType<BozjaActor>().ToArray();
            foreach (var (origin, _) in duelBlueMines)
            {
                var isInside = DistanceSquared(viewer.Actor.Position, origin) <= 3.6f * 3.6f;
                var numInside = members.Count(m => DistanceSquared(m.Actor.Position, origin) <= 3.6f * 3.6f);
                var safe = numInside < 1 || (isInside && numInside <= 1);
                var bg = !isInside && numInside >= 1;
                var fg = safe || (isInside && numInside > 1);
                yield return (origin, 3.6f, safe, fg, bg);
            }
        }
    }

    internal IEnumerable<Vector3> DuelDabogRaySafeCircles()
    {
        if (!IsDuel4Dabog || !Active || duelDabogRaySpheres.Count != 4 || DuelCount("RightArmRayBuffed") != 0)
            yield break;
        for (var i = 0; i < duelDabogRaySpheres.Count; ++i)
        {
            var ccw = duelDabogRaySpheres[i];
            if (!(ccw.Increment > 0f)) continue;
            var ccwX = ccw.Sphere.Actor.Position.X - Center.X;
            var ccwZ = ccw.Sphere.Actor.Position.Z - Center.Z;
            for (var j = 0; j < duelDabogRaySpheres.Count; ++j)
            {
                var cw = duelDabogRaySpheres[j];
                if (!(cw.Increment < 0f)) continue;
                var cwX = cw.Sphere.Actor.Position.X - Center.X;
                var cwZ = cw.Sphere.Actor.Position.Z - Center.Z;
                var dx = ccwX - cwX;
                var dz = ccwZ - cwZ;
                if (dx * dx + dz * dz < 500f)
                {
                    var midX = (ccwX + cwX) * 0.5f;
                    var midZ = (ccwZ + cwZ) * 0.5f;
                    if (midZ * ccwX - midX * ccwZ < 0f)
                        yield return new(Center.X + midX, 0f, Center.Z + midZ);
                }
            }
        }
    }

    private IEnumerable<BozjaAoe> DuelP2Visible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsBozjaDuelP2)
            yield break;
        switch (rule.Component)
        {
            case "MagitekCannonVoidzone":
            case "RightArmRayVoidzone":
            {
                var shape = rule.Component == "MagitekCannonVoidzone" ? DuelCannonVoidzoneShape : DuelRayVoidzoneShape;
                foreach (var (caster, r, act) in duelVoidzonePredCast)
                    if (r == rule && caster.Cast != null)
                    {
                        var p = (Actors.GetValueOrDefault(caster.Cast.TargetId)?.Actor.Position ?? caster.Cast.Location) with { Y = 0 };
                        yield return new(new(-400000 - caster.BirthOrder, rule, caster, p, 0f, act) { ShapeOverride = shape }, false);
                    }
                foreach (var (pos, act, gen, r) in duelVoidzonePredEvent)
                    if (r == rule)
                        yield return new(new(gen, rule, Primary!, pos, 0f, act) { ShapeOverride = shape }, false);
                foreach (var z in DuelVoidzoneActors(rule.Component))
                    yield return new(new(-450000 - z.BirthOrder, rule, z, DungeonEncounter.QuantizedDungeonPosition(z.Actor.Position), 0f, default)
                    {
                        ShapeOverride = shape,
                    }, false);
                break;
            }
            case "MagitekCannonChase":
            case "ProactiveMunition":
                foreach (var c in duelChasers)
                    if (c.Rule == rule)
                    {
                        var pos = c.Predicted();
                        var dx = pos.X - c.Previous.X;
                        var dz = pos.Z - c.Previous.Z;
                        var rot = dx * dx + dz * dz > 0f ? MathF.Atan2(dx, dz) : 0f;
                        yield return new(new(c.Generation, rule, c.Source, pos, rot, c.Activation), false);
                    }
                break;
            case "LeftArmMetalCutterAOE":
                foreach (var (origin, rot, act, gen) in duelDabogCutterAoes)
                    yield return new(new(gen, rule, Primary!, origin, rot, act) { ShapeOverride = DuelCutterConeShape }, false);
                break;
            case "RightArmRayBuffed":
                foreach (var a in duelDabogRayAoes)
                    yield return a;
                break;
            case "RedHiddenMines":
                foreach (var (origin, radius, detonating, gen) in duelRedMines)
                    yield return new(new(gen, rule, Primary!, origin, 0f, default)
                    {
                        ShapeOverride = detonating ? DuelRedExplosionShape : DuelRedTriggerShape,
                    }, false, TrapColor: !detonating);
                break;
            case "SmallGigaTempest":
            case "LargeGigaTempest":
            case "RuinationExaflare":
                if (duelP2Exa.TryGetValue(rule.Component, out var ch))
                    foreach (var a in ch.Published)
                        yield return a;
                break;
        }
    }

    private IEnumerable<BozjaHint> DuelP2Hints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBozjaDuelP2)
            yield break;
        switch (rule.Component)
        {
            case "DynamicSensoryJammer":
            case "ReactiveMunition":
                if (ViewerSlot(viewer) is >= 0 and < 64 and var staySlot && duelStayExpire[staySlot] != default)
                {
                    var stayAct = duelStayExpire[staySlot];
                    if (viewer.Actor.Dead)
                    {
                        duelStayExpire[staySlot] = default;
                        yield break;
                    }
                    var maxHint = rule.Component == "DynamicSensoryJammer" ? 3d : 1e3d;
                    if (stayAct <= Now.AddSeconds(maxHint))
                        yield return new("Stop everything!", viewer.Actor.Cast != null || viewer.Actor.TargetId != 0);
                }
                break;
            case "SenseWeakness":
                if (ViewerSlot(viewer) is >= 0 and < 64 and var moveSlot && duelMoveExpire[moveSlot] != default)
                {
                    var moveAct = duelMoveExpire[moveSlot];
                    if (viewer.Actor.Dead)
                    {
                        duelMoveExpire[moveSlot] = default;
                        yield break;
                    }
                    if (moveAct <= Now.AddSeconds(1e3d))
                        yield return new("Move!", viewer.Actor.Position.Y == duelPrevY[moveSlot]);
                }
                break;
            case "InfraredHomingMissileBait" when duelGabrielBaits.Count != 0:
                yield return new("Bait away!");
                break;
            case "EnhancedMobilityWeakpoint" when DuelEyes(viewer).Any(e => EyeDanger(e, viewer.Actor)):
                yield return new("Face open weakpoint to eye!");
                break;
            case "EnhancedMobility":
                if (duelGabrielKb is { } kb && !WindImmune(viewer, kb.Activation))
                {
                    var voidzones = DuelHas("MagitekCannonVoidzone")
                        ? DuelP2Visible(viewer, Definition.Rules.Single(r => r.Component == "MagitekCannonVoidzone")).ToArray()
                        : [];
                    foreach (var (_, to, _) in DuelP2Movements(viewer, rule))
                        if (!Arena.Contains(to, 0f) || voidzones.Any(v => v.Cast.Contains(to)))
                        {
                            yield return new("About to be knocked into danger!");
                            break;
                        }
                }
                break;
            case "LeftArmMetalCutterKnockbackShort":
            case "LeftArmMetalCutterKnockbackLong":
                if (DuelP2Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                break;
            case "RightArmCometShort":
            case "RightArmCometLong":
                if (DuelP2Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                foreach (var (_, origin, _, _, _) in duelDabogComets)
                    if (DistanceSquared(viewer.Actor.Position, origin) > 25f)
                    {
                        yield return new("Soak the tower!");
                        break;
                    }
                break;
            case "MagitekImpetus":
            {
                var last = DuelP2Movements(viewer, rule).LastOrDefault();
                if (last != default && last.From != last.To && !Arena.Contains(last.To, 0f))
                    yield return new("Aim for safe spot!");
                break;
            }
            case "BlueHiddenMines" when duelBlueMines.Count > 0:
                yield return new("Soak the mine!");
                break;
        }
    }

    private IEnumerable<string> DuelP2GlobalHints(BozjaRule rule)
    {
        if (!IsDuel5Menenius || rule.Component != "GunberdShot")
            yield break;
        if (duelGunberding)
        {
            if (duelDarkLoaded) yield return "Maintain Distance";
            if (duelWindslicerLoaded) yield return "Knockback";
        }
        else
        {
            if (duelDarkLoaded) yield return "Dark Loaded";
            if (duelWindslicerLoaded) yield return "Windslicer Loaded";
        }
    }

    private IEnumerable<BozjaZone> DuelP2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsBozjaDuelP2)
            yield break;
        switch (rule.Component)
        {
            case "MagitekCannonVoidzone":
            case "RightArmRayVoidzone":
                foreach (var aoe in DuelP2Visible(viewer, rule))
                    yield return new($"duel/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "MagitekCannonChase":
            case "ProactiveMunition":
            {
                foreach (var c in duelChasers)
                {
                    if (c.Rule != rule || !ReferenceEquals(c.Target, viewer)) continue;
                    var pred = c.Predicted();
                    var (s, cs) = ((float, float))Math.SinCos(viewer.Actor.Rotation);
                    var p = new Vector3(pred.X - c.Radius * s, 0f, pred.Z - c.Radius * cs);
                    var moveStep = rule.Chase?.MoveDistance ?? c.MoveDistance;
                    yield return new($"duel/chase/{c.Generation}/self", rule.Component, c.Activation,
                        new CircleTemplate(moveStep + c.Radius), p, 0f);
                }
                foreach (var c in duelChasers)
                {
                    if (c.Rule != rule || ReferenceEquals(c.Target, viewer)) continue;
                    yield return new($"duel/chase/{c.Generation}/other", rule.Component, c.Activation,
                        new CircleTemplate(c.Radius + 1f), c.Predicted(), 0f);
                }
                if (rule.Component == "MagitekCannonChase" && ViewerSlot(viewer) is >= 0 and < 64 and var slot
                    && (duelChaserTargetsMask & (1UL << slot)) != 0)
                    yield return new("duel/gabriel/chasertarget", rule.Component, default, DuelGabrielCenterForbidden, Center, 0f);
                break;
            }
            case "EnhancedMobility" when duelGabrielKb is { } kb && !WindImmune(viewer, kb.Activation) && Primary != null:
            {
                var dx = Primary.Actor.Position.X - Center.X;
                var dz = Primary.Actor.Position.Z - Center.Z;
                var lenSq = dx * dx + dz * dz;
                var inv = lenSq > 0f ? 1f / MathF.Sqrt(lenSq) : 0f;
                var dirX = dx * inv;
                var dirZ = dz * inv;
                var orig = new Vector3(duelGabrielTower.X + 12f * dirX, 0f, duelGabrielTower.Z + 12f * dirZ);
                yield return new("duel/gabriel/mobility", rule.Component, kb.Activation,
                    new JeunoInvertedRectTemplate(orig, MathF.Atan2(dirX, dirZ), 4f, 0f, 1f, new(dirX, dirZ)), orig, 0f);
                break;
            }
            case "InfraredHomingMissileBait" when duelGabrielBaits.Count != 0:
                yield return new("duel/gabriel/bait", rule.Component, default, DuelGabrielCenterForbidden, Center, 0f);
                break;
            case "LeftArmMetalCutterAOE":
            case "RightArmRayBuffed":
            case "RedHiddenMines":
            case "SmallGigaTempest":
            case "LargeGigaTempest":
            case "RuinationExaflare":
                foreach (var aoe in DuelP2Visible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"duel/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                            aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "BlueHiddenMines" when duelBlueMines.Count > 0:
            {
                var members = Party.Where(p => p.Slot is >= 0 and < 64)
                    .Select(p => Actors.GetValueOrDefault(p.EntityId)).OfType<BozjaActor>().ToArray();
                var inTower = duelBlueMines.Any(m =>
                    DistanceSquared(viewer.Actor.Position, m.Origin) <= 3.6f * 3.6f
                    && members.Count(p => DistanceSquared(p.Actor.Position, m.Origin) <= 3.6f * 3.6f) == 1);
                var join = new List<Vector3>();
                var avoid = new List<(Vector3 Origin, long Gen)>();
                foreach (var (origin, gen) in duelBlueMines)
                {
                    var inside = DistanceSquared(viewer.Actor.Position, origin) <= 3.6f * 3.6f;
                    var count = members.Count(p => DistanceSquared(p.Actor.Position, origin) <= 3.6f * 3.6f);
                    var correct = count == 1;
                    if (count < 1 || (inside && correct)) join.Add(origin);
                    else if (count > 1 || (!inside && correct)) avoid.Add((origin, gen));
                }
                if (join.Count > 0)
                    yield return new("duel/bluemines/join", rule.Component, default, null, default, 0f,
                        join.ToArray(), JoinRadius: 3.6f);
                else if (!inTower)
                    foreach (var (origin, gen) in avoid)
                        yield return new($"duel/bluemines/avoid/{gen}", rule.Component, default, DuelBlueMineShape, origin, 0f);
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> DuelP2Damage(BozjaRule rule)
    {
        if (!IsDuel5Menenius || rule.Component != "BlueHiddenMines" || duelBlueMines.Count == 0)
            yield break;
        var mask = PartyMask(a => duelBlueMines.Any(m => DistanceSquared(a.Actor.Position, m.Origin) <= 3.6f * 3.6f));
        yield return new(mask, default, "Raidwide");
    }
}
