using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsCh01CloudOfDarkness => Definition == DawntrailChaoticCatalog.Ch01CloudOfDarkness;
    internal bool IsDawntrailChaotic => IsCh01CloudOfDarkness;
    internal bool HasDawntrailChaoticDrawing => IsDawntrailChaotic && !Completed && Primary != null;

    internal BozjaDelubrumTimeline? DawntrailChaoticTimeline { get; private set; }
    private readonly List<BozjaRule> dtChActiveRules = [];
    private float dtChSampleRadius;

    private bool DtChHas(string name) => dtChActiveRules.Any(r => r.Component == name);
    private BozjaRule? DtChRule(string name) => Definition.Rules.FirstOrDefault(r => r.Component == name);
    private DateTime DtChCastFinish(BozjaActor actor, double extraDelay = 0d) => Activation(actor, extraDelay);

    // ArenaChanges
    private (GeometryTemplate Shape, Vector3 Origin, DateTime Activation)? ch01ArenaAoe;

    // BladeOfDarkness
    internal int Ch01BladeCasts { get; private set; }

    // GrimEmbraceBait
    private readonly (bool Forward, DateTime Activation)[] ch01GrimStates = new (bool, DateTime)[64];
    private readonly List<EwExBait> ch01GrimBaits = [];

    // RazingVolleyParticleBeam
    private DateTime ch01RazingNextBundle;
    internal int Ch01RazingCastersCount => Casts.Count(c => c.Rule.Component == "RazingVolleyParticleBeam");
    internal int Ch01RazingCasts { get; private set; }

    // EnaeroEndeath / EnaeroAOE / EndeathAOE
    private int ch01KbKind; // 0=None, 1=AwayFromOrigin, 2=TowardsOrigin
    private int ch01KbDelayed;
    private DateTime ch01KbActivation;
    internal int Ch01KnockbackCasts { get; private set; }
    private DateTime ch01EnaeroAct;
    private bool ch01EnaeroDelayed;
    private readonly List<(bool Out, DateTime Activation)> ch01EndeathAoes = [];
    private bool ch01EndeathDelayed;

    // Flare / UnholyDarkness
    private readonly List<EwExSpreadEntry> ch01FlareSpreads = [];
    internal int Ch01FlareSpreadsCount => ch01FlareSpreads.Count;
    internal int Ch01FlareFinishedSpreads { get; private set; }
    private readonly List<EwExStackEntry> ch01UnholyStacks = [];
    internal int Ch01UnholyStacksCount => ch01UnholyStacks.Count;
    internal int Ch01UnholyFinishedStacks { get; private set; }

    // Break
    private readonly List<(Vector3 Position, DateTime Activation)> ch01BreakEyes = [];
    internal int Ch01BreakEyesCount => ch01BreakEyes.Count;

    // RapidSequenceParticleBeam / ChaosCondensedParticleBeam
    private BozjaActor? ch01RapidSource;
    private DateTime ch01RapidAct;
    private readonly int[] ch01RapidRoles = new int[64];
    internal int Ch01RapidSequenceCasts { get; private set; }

    private BozjaActor? ch01ChaosSource;
    private DateTime ch01ChaosAct;
    private readonly int[] ch01ChaosRoles = new int[64];
    internal int Ch01ChaosCondensedCasts { get; private set; }

    // Phase 2 adds & inside/outside tracking
    internal int Ch01StygianCount => Actors.Values.Count(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Oid == 0x461Fu);
    private ulong ch01Phase2Inside;
    private readonly DateTime[] ch01InnerCellsBreak = new DateTime[28];

    // DarkEnergyParticleBeam
    private readonly DateTime[] ch01DarkEnergyAct = new DateTime[64];
    private readonly List<EwExBait> ch01DarkEnergyBaits = [];

    // ThirdArtOfDarkness
    private enum Ch01ArtMechanic { None, Left, Right, Stack, Spread }
    private readonly Dictionary<BozjaActor, List<(Ch01ArtMechanic Mechanic, DateTime Activation)>> ch01ThirdArt = [];
    private ulong ch01PlatformPlayers;
    private readonly List<EwExBait> ch01ThirdArtBaits = [];
    private readonly List<EwExStackEntry> ch01ThirdArtStacks = [];
    internal int Ch01ThirdArtCount => ch01ThirdArt.Count;
    internal int Ch01ThirdArtCasts { get; private set; }

    // ParticleConcentration
    private ulong ch01InnerPlayers;
    private ulong ch01OuterPlayers;
    private readonly List<Vector3> ch01OuterTowers = [];
    private readonly List<DtSavTower> ch01Towers = [];
    internal int Ch01TowersCount => ch01Towers.Count;

    // GhastlyGloom
    internal int Ch01GhastlyCrossCasts { get; private set; }
    internal int Ch01GhastlyDonutCasts { get; private set; }

    // CurseOfDarkness / FloodOfDarknessAdd / EvilSeed / ThornyVine / LoomingChaos
    internal int Ch01CurseCasts { get; private set; }
    internal int Ch01FloodAddCastersCount => Casts.Count(c => c.Rule.Component == "FloodOfDarknessAdd");
    private ulong ch01EvilSeedBaiters;
    internal bool Ch01EvilSeedBaitersAny => ch01EvilSeedBaiters != 0;
    internal int Ch01EvilSeedCastersCount => Casts.Count(c => c.Rule.Component == "EvilSeedAOE");
    private ulong ch01ThornyTargets;
    private bool ch01ThornyAssigned;
    private readonly BozjaActor?[] ch01ThornyPartners = new BozjaActor?[64];
    internal bool Ch01ThornyTargetsAny => ch01ThornyTargets != 0;
    internal bool Ch01ThornyTethersAssigned => ch01ThornyAssigned;
    internal int Ch01LoomingChaosCasts { get; private set; }

    // DiffusiveForceParticleBeam
    private readonly List<EwExSpreadEntry> ch01DiffusiveSpreads = [];
    internal int Ch01DiffusiveForceCasts { get; private set; }

    // ActivePivotParticleBeam
    private (Vector3 Origin, float Rotation, float Increment, DateTime NextAct, int Remaining)? ch01PivotSeq;
    internal int Ch01ActivePivotCasts { get; private set; }

    // Phaser
    internal int Ch01PhaserCastersCount => Casts.Count(c => c.Rule.Component == "Phaser");
    internal int Ch01PhaserCasts { get; private set; }

    // Excruciate
    private readonly List<EwExBait> ch01ExcruciateBaits = [];
    internal int Ch01ExcruciateBaitsCount => ch01ExcruciateBaits.Count;
    internal int Ch01ExcruciateCasts { get; private set; }

    // FeintParticleBeam
    private sealed class Ch01FeintChaser(BozjaActor target, Vector3 prevPos, float moveDist, int remaining, DateTime nextActivation)
    {
        internal BozjaActor Target = target;
        internal Vector3 PrevPos = prevPos;
        internal float MoveDist = moveDist;
        internal int Remaining = remaining;
        internal DateTime NextActivation = nextActivation;

        internal Vector3 PredictedPosition()
        {
            var loc = Target.Actor.Position;
            if (MoveDist == 0f) return PrevPos;
            var dx = loc.X - PrevPos.X;
            var dz = loc.Z - PrevPos.Z;
            var dist = MathF.Sqrt(dx * dx + dz * dz);
            var pos = dist > MoveDist
                ? PrevPos + new Vector3(dx * (MoveDist / dist), 0f, dz * (MoveDist / dist))
                : loc;
            return SbExQuantized(pos);
        }
    }

    private readonly List<BozjaActor> ch01FeintTargets = [];
    private readonly List<Ch01FeintChaser> ch01FeintChasers = [];
    internal int Ch01FeintChasersCount => ch01FeintChasers.Count;
    internal int Ch01FeintCasts { get; private set; }

    private void BeginDawntrailChaotic()
    {
        ClearDawntrailChaoticStateOnly();
        DawntrailChaoticTimeline = new(this);
        DawntrailChaoticTimeline.Begin();
    }

    private void ClearDawntrailChaotic()
    {
        DawntrailChaoticTimeline?.Stop();
        DawntrailChaoticTimeline = null;
        ClearDawntrailChaoticStateOnly();
    }

    private void ClearDawntrailChaoticStateOnly()
    {
        dtChActiveRules.Clear();
        Arena = Definition.Arena;
        Center = Definition.Center;
        dtChSampleRadius = Definition.SampleRadius;
        Casts.Clear();
        ch01ArenaAoe = null;
        Ch01BladeCasts = 0;
        Array.Clear(ch01GrimStates);
        ch01GrimBaits.Clear();
        ch01RazingNextBundle = default;
        Ch01RazingCasts = 0;
        ch01KbKind = ch01KbDelayed = 0;
        ch01KbActivation = default;
        Ch01KnockbackCasts = 0;
        ch01EnaeroAct = default;
        ch01EnaeroDelayed = false;
        ch01EndeathAoes.Clear();
        ch01EndeathDelayed = false;
        ch01FlareSpreads.Clear();
        Ch01FlareFinishedSpreads = 0;
        ch01UnholyStacks.Clear();
        Ch01UnholyFinishedStacks = 0;
        ch01BreakEyes.Clear();
        ch01RapidSource = null;
        ch01RapidAct = default;
        Array.Clear(ch01RapidRoles);
        Ch01RapidSequenceCasts = 0;
        ch01ChaosSource = null;
        ch01ChaosAct = default;
        Array.Clear(ch01ChaosRoles);
        Ch01ChaosCondensedCasts = 0;
        ch01Phase2Inside = 0;
        Array.Clear(ch01InnerCellsBreak);
        Array.Clear(ch01DarkEnergyAct);
        ch01DarkEnergyBaits.Clear();
        ch01ThirdArt.Clear();
        ch01PlatformPlayers = 0;
        ch01ThirdArtBaits.Clear();
        ch01ThirdArtStacks.Clear();
        Ch01ThirdArtCasts = 0;
        ch01InnerPlayers = 0;
        ch01OuterPlayers = 0;
        ch01OuterTowers.Clear();
        ch01Towers.Clear();
        Ch01GhastlyCrossCasts = 0;
        Ch01GhastlyDonutCasts = 0;
        Ch01CurseCasts = 0;
        ch01EvilSeedBaiters = 0;
        ch01ThornyTargets = 0;
        ch01ThornyAssigned = false;
        Array.Clear(ch01ThornyPartners);
        Ch01LoomingChaosCasts = 0;
        ch01DiffusiveSpreads.Clear();
        Ch01DiffusiveForceCasts = 0;
        ch01PivotSeq = null;
        Ch01ActivePivotCasts = 0;
        Ch01PhaserCasts = 0;
        ch01ExcruciateBaits.Clear();
        Ch01ExcruciateCasts = 0;
        ch01FeintTargets.Clear();
        ch01FeintChasers.Clear();
        Ch01FeintCasts = 0;
    }

    internal void ActivateDawntrailChaoticRule(string name)
    {
        DeactivateDawntrailChaoticRule(name);
        var rule = DtChRule(name);
        if (rule == null) return;
        ClearDawntrailChaoticComponent(name);
        dtChActiveRules.Add(rule);
        ReplayDawntrailChaoticRule(rule);
    }

    internal void DeactivateDawntrailChaoticRule(string name)
    {
        var rule = dtChActiveRules.FirstOrDefault(r => r.Component == name);
        if (rule == null) return;
        dtChActiveRules.Remove(rule);
        Casts.RemoveAll(c => c.Rule == rule);
        ClearDawntrailChaoticComponent(name);
    }

    private void ClearDawntrailChaoticComponent(string name)
    {
        switch (name)
        {
            case "ArenaChanges": ch01ArenaAoe = null; break;
            case "BladeOfDarkness": Ch01BladeCasts = 0; break;
            case "GrimEmbraceBait": Array.Clear(ch01GrimStates); ch01GrimBaits.Clear(); break;
            case "RazingVolleyParticleBeam": ch01RazingNextBundle = default; Ch01RazingCasts = 0; break;
            case "EnaeroEndeath": ch01KbKind = ch01KbDelayed = 0; ch01KbActivation = default; Ch01KnockbackCasts = 0; break;
            case "EnaeroAOE": ch01EnaeroAct = default; ch01EnaeroDelayed = false; break;
            case "EndeathAOE": ch01EndeathAoes.Clear(); ch01EndeathDelayed = false; break;
            case "Flare": ch01FlareSpreads.Clear(); Ch01FlareFinishedSpreads = 0; break;
            case "UnholyDarkness": ch01UnholyStacks.Clear(); Ch01UnholyFinishedStacks = 0; break;
            case "Break": ch01BreakEyes.Clear(); break;
            case "RapidSequenceParticleBeam": ch01RapidSource = null; ch01RapidAct = default; Array.Clear(ch01RapidRoles); Ch01RapidSequenceCasts = 0; break;
            case "Phase2AIHints": ch01Phase2Inside = 0; break;
            case "Phase2InnerCells": Array.Clear(ch01InnerCellsBreak); break;
            case "DarkEnergyParticleBeam": Array.Clear(ch01DarkEnergyAct); ch01DarkEnergyBaits.Clear(); break;
            case "ThirdArtOfDarknessCleave": ch01ThirdArt.Clear(); ch01PlatformPlayers = 0; Ch01ThirdArtCasts = 0; break;
            case "ThirdArtOfDarknessHyperFocusedParticleBeam": ch01ThirdArtBaits.Clear(); break;
            case "ThirdArtOfDarknessMultiProngedParticleBeam": ch01ThirdArtStacks.Clear(); break;
            case "ParticleConcentration": ch01InnerPlayers = 0; ch01OuterPlayers = 0; ch01OuterTowers.Clear(); ch01Towers.Clear(); break;
            case "GhastlyGloomCross": Ch01GhastlyCrossCasts = 0; break;
            case "GhastlyGloomDonut": Ch01GhastlyDonutCasts = 0; break;
            case "CurseOfDarkness": Ch01CurseCasts = 0; break;
            case "EvilSeedBait": ch01EvilSeedBaiters = 0; break;
            case "ThornyVine": ch01ThornyTargets = 0; ch01ThornyAssigned = false; Array.Clear(ch01ThornyPartners); break;
            case "ChaosCondensedParticleBeam": ch01ChaosSource = null; ch01ChaosAct = default; Array.Clear(ch01ChaosRoles); Ch01ChaosCondensedCasts = 0; break;
            case "DiffusiveForceParticleBeam": ch01DiffusiveSpreads.Clear(); Ch01DiffusiveForceCasts = 0; break;
            case "ActivePivotParticleBeam": ch01PivotSeq = null; Ch01ActivePivotCasts = 0; break;
            case "Phaser": Ch01PhaserCasts = 0; break;
            case "Excruciate": ch01ExcruciateBaits.Clear(); Ch01ExcruciateCasts = 0; break;
            case "LoomingChaos": Ch01LoomingChaosCasts = 0; break;
            case "FeintParticleBeam": ch01FeintTargets.Clear(); ch01FeintChasers.Clear(); Ch01FeintCasts = 0; break;
        }
    }

    private void ReplayDawntrailChaoticRule(BozjaRule rule)
    {
        foreach (var actor in Actors.Values)
        {
            if (actor.NativeNpc && actor.Cast != null && rule.Actions.Contains(actor.Cast.ActionId))
                StartDawntrailChaotic(actor, rule);
            foreach (var status in actor.Statuses.OfType<ReplayStatus>())
                ObserveDawntrailChaoticStatus(actor, status, true, rule);
            if (actor.ObservedTether.Target != 0)
                ObserveDawntrailChaoticTether(actor, actor.ObservedTether, false, rule);
        }
    }

    private void UpdateDawntrailChaotic()
    {
        if (!IsDawntrailChaotic) return;
        if (Primary == null || Primary.Destroyed || Primary.Actor.Dead)
        {
            DawntrailChaoticTimeline?.Stop();
            Active = false;
            Completed = true;
            return;
        }
        DawntrailChaoticTimeline?.Update();

        if (DtChHas("GrimEmbraceBait"))
        {
            ch01GrimBaits.Clear();
            var deadline = Now.AddSeconds(7d);
            foreach (var (slot, p) in SbExLivingParty(true))
            {
                var (forward, act) = ch01GrimStates[slot];
                if (act != default && act < deadline)
                {
                    var shape = forward ? DawntrailChaoticCatalog.GrimEmbraceForward : DawntrailChaoticCatalog.GrimEmbraceBackward;
                    var off = default(Vector3);
                    if (!forward)
                    {
                        var (sin, cos) = EwExDir(p.Actor.Rotation);
                        off = new(-4f * sin, 0f, -4f * cos);
                    }
                    ch01GrimBaits.Add(new(p, p, shape, act, Offset: off));
                }
            }
        }

        if (DtChHas("DarkEnergyParticleBeam"))
        {
            ch01DarkEnergyBaits.Clear();
            var deadline = Now.AddSeconds(7d);
            foreach (var (slot, p) in SbExLivingParty(true))
            {
                var act = ch01DarkEnergyAct[slot];
                if (act != default && act < deadline)
                    ch01DarkEnergyBaits.Add(new(p, p, DawntrailChaoticCatalog.DarkEnergyCone, act));
            }
        }

        if (DtChHas("ThirdArtOfDarknessHyperFocusedParticleBeam"))
        {
            ch01ThirdArtBaits.Clear();
            foreach (var (a, m) in ch01ThirdArt)
                if (m.Count > 0 && m[0].Mechanic == Ch01ArtMechanic.Spread)
                    foreach (var p in Ch01SortedByRange(Ch01AllAllianceLiving(), a.Actor.Position).Take(6))
                        ch01ThirdArtBaits.Add(new(a, p, DawntrailChaoticCatalog.ThirdArtSpreadRect, m[0].Activation));
        }

        if (DtChHas("ThirdArtOfDarknessMultiProngedParticleBeam"))
        {
            ch01ThirdArtStacks.Clear();
            foreach (var (a, m) in ch01ThirdArt)
                if (m.Count > 0 && m[0].Mechanic == Ch01ArtMechanic.Stack)
                    foreach (var p in Ch01SortedByRange(Ch01AllAllianceLiving(), a.Actor.Position).Take(3))
                        ch01ThirdArtStacks.Add(new(p, 3f, m[0].Activation, 2, int.MaxValue, ~ch01PlatformPlayers));
        }

        if (DtChHas("Flare"))
            ch01FlareSpreads.RemoveAll(s => s.Target.Actor.Dead || s.Target.Destroyed);
        if (DtChHas("UnholyDarkness"))
            ch01UnholyStacks.RemoveAll(s => s.Target.Actor.Dead || s.Target.Destroyed);

        if (DtChHas("FeintParticleBeam"))
        {
            for (var i = ch01FeintChasers.Count - 1; i >= 0; --i)
            {
                var c = ch01FeintChasers[i];
                if ((c.Target.Destroyed || c.Target.Actor.Dead) && c.Remaining < 18)
                    ch01FeintChasers.RemoveAt(i);
            }
        }
    }

    internal void Ch01ShowOuterTowers()
    {
        if (!DtChHas("ParticleConcentration")) return;
        var activation = ch01Towers.Count != 0 ? ch01Towers[0].Activation : default;
        for (var i = 0; i < ch01OuterTowers.Count; ++i)
            ch01Towers.Add(new(ch01OuterTowers[i], 3f, 3, 3, ch01InnerPlayers, activation));
    }

    internal int? Ch01TargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (!DtChHas("Phase2AIHints")) return null;
        var slot = SbExSlot(viewer);
        var inside = slot is >= 0 and < 64 && (ch01Phase2Inside & (1UL << slot)) != 0;
        switch (actor.Oid)
        {
            case 0x4620u: // Atomos
                if (inside) return -100;
                if (Ch01IsRanged(viewer)) return 5;
                return null;
            case 0x461Fu: // StygianShadow
                return inside ? -100 : null;
            case DawntrailChaoticCatalog.Ch01PrimaryOid: // Boss
                return !inside ? -100 : null;
            default:
                return null;
        }
    }

    private static bool Ch01IsTank(BozjaActor a) => JobRoleHelper.IsTank(a.Actor.ClassJob);
    private static bool Ch01IsHealer(BozjaActor a) => JobRoleHelper.IsHealer(a.Actor.ClassJob);
    private static bool Ch01IsRanged(BozjaActor a) => a.Actor.ClassJob is 5 or 7 or 23 or 25 or 26 or 27 or 31 or 35 or 36 or 38 or 42;

    private IEnumerable<BozjaActor> Ch01AllAllianceLiving()
    {
        foreach (var (slot, a) in SbExLivingParty(true))
            if (slot is >= 0 and < 24)
                yield return a;
    }

    private IEnumerable<BozjaActor> Ch01AllAlliancePlayers()
    {
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 24).OrderBy(p => p.Slot))
            if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false } actor)
                yield return actor;
    }

    private static List<BozjaActor> Ch01SortedByRange(IEnumerable<BozjaActor> source, Vector3 origin)
    {
        var list = new List<(BozjaActor Actor, float DistSq)>();
        foreach (var a in source)
        {
            var dx = a.Actor.Position.X - origin.X;
            var dz = a.Actor.Position.Z - origin.Z;
            list.Add((a, dx * dx + dz * dz));
        }
        list.Sort(static (a, b) => a.DistSq.CompareTo(b.DistSq));
        var result = new List<BozjaActor>(list.Count);
        for (var i = 0; i < list.Count; ++i)
            result.Add(list[i].Actor);
        return result;
    }

    internal IEnumerable<BozjaActor> DawntrailChaoticInterruptTargets()
        => Active && IsDawntrailChaotic && DtChHas("FloodOfDarknessAdd")
            ? Casts.Where(c => c.Rule.Component == "FloodOfDarknessAdd").Select(c => c.Source)
            : [];

    internal IEnumerable<(BozjaActor Actor, bool Primary)> DawntrailChaoticDrawEnemies()
    {
        if (!HasDawntrailChaoticDrawing || Primary == null) yield break;
        yield return (Primary, true);
        if (DtChHas("StygianShadow"))
            foreach (var add in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x461Fu))
                yield return (add, false);
        if (DtChHas("Atomos"))
            foreach (var add in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x4620u))
                yield return (add, false);
    }

    private void ObserveDawntrailChaoticMapEffect(byte index, uint state)
    {
        if (!IsDawntrailChaotic || !Active) return;

        if (DtChHas("ArenaChanges"))
        {
            if (index == 0x00)
            {
                if (state == 0x00200010u)
                    ch01ArenaAoe = (new JeunoClipperPolygonTemplate(DawntrailChaoticCatalog.P1TransitionPoly, Center), Center, Now.AddSeconds(9d));
                else if (state == 0x00020001u)
                    ch01ArenaAoe = (new JeunoClipperPolygonTemplate(DawntrailChaoticCatalog.P2TransitionPoly, Center), Center, Now.AddSeconds(9d));
            }
            else if (index == 0x02)
            {
                if (state == 0x00020001u)
                {
                    Arena = DawntrailChaoticCatalog.Phase2ArenaND;
                    Center = DawntrailChaoticCatalog.DefaultCenter;
                    dtChSampleRadius = DawntrailChaoticCatalog.Phase2RadiusND;
                    ch01ArenaAoe = null;
                }
                else if (state == 0x00080004u)
                {
                    Arena = DawntrailChaoticCatalog.Phase2ArenaWD;
                    Center = DawntrailChaoticCatalog.DefaultCenter;
                    dtChSampleRadius = DawntrailChaoticCatalog.Phase2RadiusWD;
                    ch01ArenaAoe = null;
                }
            }
        }

        if (DtChHas("Phase2InnerCells") && index is >= 0x03 and <= 0x1E)
        {
            ch01InnerCellsBreak[index - 3] = state switch
            {
                0x00200010u => Now.AddSeconds(44d),
                0x00800040u => Now.AddSeconds(6d),
                0x00080004u => Now,
                _ => default,
            };
        }

        if (DtChHas("ParticleConcentration") && state == 0x00020001u && Ch01TowerOffset(index) is { Count: > 0 } tower)
        {
            var pos = Arena.Position + new Vector3(tower.Offset.X, 0f, tower.Offset.Y);
            if (tower.Count == 3)
                ch01OuterTowers.Add(pos);
            else
                ch01Towers.Add(new(pos, 3f, tower.Count, tower.Count, ch01OuterPlayers, Now.AddSeconds(10.1d)));
        }
    }

    private void DawntrailChaoticDirector(uint command, uint param1, uint param2)
    {
        if (!IsDawntrailChaotic || !Active || !DtChHas("ArenaChanges") || command != 0x8000000Du) return;
        switch (param1)
        {
            case 0x10000000u:
                Arena = DawntrailChaoticCatalog.DefaultArena;
                Center = DawntrailChaoticCatalog.DefaultCenter;
                dtChSampleRadius = 40f;
                break;
            case 0x20000000u:
                Arena = DawntrailChaoticCatalog.Phase2ArenaWD;
                Center = DawntrailChaoticCatalog.DefaultCenter;
                dtChSampleRadius = DawntrailChaoticCatalog.Phase2RadiusWD;
                ch01ArenaAoe = null;
                break;
            case 0x40000000u:
                Arena = DawntrailChaoticCatalog.Phase1Arena;
                Center = DawntrailChaoticCatalog.Phase1ArenaCenter;
                dtChSampleRadius = DawntrailChaoticCatalog.Phase1Radius;
                ch01ArenaAoe = null;
                break;
        }
    }

    private void ObserveDawntrailChaoticActorDestroyed(BozjaActor actor) { }
    private void ObserveDawntrailChaoticActorCreated(BozjaActor actor) { }

    private void ObserveDawntrailChaoticStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? filter = null)
    {
        if (!IsDawntrailChaotic || !Active) return;
        bool Match(string name) => filter == null ? DtChHas(name) : filter.Component == name;
        var slot = SbExSlot(actor);
        if (slot is < 0 or >= 64) return;

        if (Match("GrimEmbraceBait") && status.Id == 4181u)
        {
            if (gain)
                ch01GrimStates[slot] = (ch01GrimStates[slot].Forward, status.ExpiresAt);
            else
                ch01GrimStates[slot] = default;
        }
        if (Match("Phase2AIHints"))
        {
            if (status.Id == 4177u && gain) ch01Phase2Inside |= 1UL << slot;
            else if (status.Id == 4178u && gain) ch01Phase2Inside &= ~(1UL << slot);
        }
        if (Match("DarkEnergyParticleBeam") && status.Id == 2387u)
            ch01DarkEnergyAct[slot] = gain ? status.ExpiresAt : default;
        if (Match("ThirdArtOfDarknessCleave") && status.Id == 4178u)
        {
            if (gain) ch01PlatformPlayers |= 1UL << slot;
            else ch01PlatformPlayers &= ~(1UL << slot);
        }
        if (Match("ParticleConcentration"))
        {
            if (status.Id == 4177u)
            {
                if (gain) ch01InnerPlayers |= 1UL << slot;
                else ch01InnerPlayers &= ~(1UL << slot);
            }
            else if (status.Id == 4178u)
            {
                if (gain) ch01OuterPlayers |= 1UL << slot;
                else ch01OuterPlayers &= ~(1UL << slot);
            }
        }
    }

    private void ObserveDawntrailChaoticIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!IsDawntrailChaotic || !Active) return;
        var slot = SbExSlot(actor);

        if (icon == 346u && DtChHas("Flare"))
            ch01FlareSpreads.Add(new(actor, 25f, Now.AddSeconds(8.1d)));

        if (icon == 100u && DtChHas("UnholyDarkness"))
            ch01UnholyStacks.Add(new(actor, 6f, Now.AddSeconds(8.1d), 4, int.MaxValue, 0UL));

        if (icon is 239u or 240u or 241u or 242u && actor.Actor.Oid == 0x461Fu && DtChHas("ThirdArtOfDarknessCleave"))
        {
            var mech = icon switch
            {
                239u => Ch01ArtMechanic.Left,
                240u => Ch01ArtMechanic.Right,
                241u => Ch01ArtMechanic.Stack,
                242u => Ch01ArtMechanic.Spread,
                _ => Ch01ArtMechanic.None,
            };
            if (mech != Ch01ArtMechanic.None)
            {
                if (!ch01ThirdArt.TryGetValue(actor, out var list))
                    ch01ThirdArt[actor] = list = [];
                list.Add((mech, Now.AddSeconds(9.5d)));
            }
        }

        if (icon == 551u && DtChHas("EvilSeedBait") && slot is >= 0 and < 64)
            ch01EvilSeedBaiters |= 1UL << slot;

        if (icon == 12u && DtChHas("ThornyVine") && slot is >= 0 and < 64)
            ch01ThornyTargets |= 1UL << slot;

        if (icon == 197u && DtChHas("FeintParticleBeam"))
            ch01FeintTargets.Add(actor);
    }

    private void ObserveDawntrailChaoticTether(BozjaActor source, (uint Id, ulong Target) tether, bool remove, BozjaRule? filter = null)
    {
        if (!IsDawntrailChaotic || !Active) return;
        bool Match(string name) => filter == null ? DtChHas(name) : filter.Component == name;

        if (!remove && tether.Id is 300u or 301u && Match("GrimEmbraceBait"))
        {
            var slot = SbExSlot(source);
            if (slot is >= 0 and < 64)
                ch01GrimStates[slot] = (tether.Id == 300u, ch01GrimStates[slot].Activation);
        }

        if (tether.Id == 18u && Match("ThornyVine"))
        {
            if (remove)
            {
                SetThornyPartner(source.Actor.Id, null);
                SetThornyPartner(tether.Target, null);
            }
            else if (Actors.TryGetValue(tether.Target, out var target))
            {
                ch01ThornyAssigned = true;
                SetThornyPartner(source.Actor.Id, target);
                SetThornyPartner(target.Actor.Id, source);
            }
        }

        void SetThornyPartner(ulong actorId, BozjaActor? partner)
        {
            var slot = Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot)
                .FirstOrDefault(p => p.EntityId == actorId)?.Slot ?? -1;
            if (slot >= 0) ch01ThornyPartners[slot] = partner;
        }
    }

    private bool StartDawntrailChaotic(BozjaActor actor, BozjaRule rule)
    {
        if (!IsDawntrailChaotic || actor.Cast is not { } spell || !dtChActiveRules.Contains(rule))
            return IsDawntrailChaotic;

        switch (rule.Component)
        {
            case "ArenaChanges" when spell.ActionId == 40456u:
                ch01ArenaAoe = (DawntrailChaoticCatalog.DarkDominionDonut, Center, Now.AddSeconds(9d));
                return true;
            case "BladeOfDarkness" when spell.ActionId is 40444u or 40446u or 40448u:
                var bShape = spell.ActionId == 40448u ? DawntrailChaoticCatalog.BladeOfDarknessCone : DawntrailChaoticCatalog.BladeOfDarknessDonutCone;
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtChCastFinish(actor)) { ShapeOverride = bShape });
                return true;
            case "RazingVolleyParticleBeam" when spell.ActionId == 40511u:
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtChCastFinish(actor))
                {
                    ShapeOverride = RayRectangleTemplate.Symmetric(8f, 45f),
                });
                Ch01RazingCasts = 0;
                return true;
            case "EnaeroEndeath":
                switch (spell.ActionId)
                {
                    case 40524u: // Aero
                        ch01KbKind = 1;
                        ch01KbActivation = DtChCastFinish(actor, 0.5d);
                        Ch01KnockbackCasts = 0;
                        break;
                    case 40515u: // Death
                        ch01KbKind = 2;
                        ch01KbActivation = DtChCastFinish(actor, 0.5d);
                        Ch01KnockbackCasts = 0;
                        break;
                    case 40532u: // Enaero
                        ch01KbDelayed = 1;
                        break;
                    case 40531u: // Endeath
                        ch01KbDelayed = 2;
                        break;
                    case 40444u or 40446u or 40448u when ch01KbDelayed != 0:
                        ch01KbKind = ch01KbDelayed;
                        ch01KbActivation = DtChCastFinish(actor, 2.2d);
                        Ch01KnockbackCasts = 0;
                        break;
                }
                return true;
            case "EnaeroAOE":
                if (spell.ActionId == 40524u)
                {
                    ch01EnaeroAct = DtChCastFinish(actor, 0.5d);
                    ch01EnaeroDelayed = false;
                }
                else if (spell.ActionId == 40532u)
                    ch01EnaeroDelayed = true;
                return true;
            case "EndeathAOE":
                if (spell.ActionId == 40515u)
                    StartCh01Endeath(DtChCastFinish(actor, 0.5d));
                else if (spell.ActionId == 40531u)
                    ch01EndeathDelayed = true;
                return true;
            case "Break" when spell.ActionId is 40527u or 40529u:
                ch01BreakEyes.Add((spell.Location, DtChCastFinish(actor, 0.9d)));
                return true;
            case "RapidSequenceParticleBeam" when spell.ActionId == 40512u:
                ch01RapidSource = null;
                Ch01RapidSequenceCasts = 0;
                ch01RapidSource = actor;
                ch01RapidAct = DtChCastFinish(actor, 0.8d);
                Array.Clear(ch01RapidRoles);
                var allianceMask = 0;
                foreach (var (slot, p) in SbExLivingParty(true))
                {
                    var group = slot >> 3;
                    if (Ch01IsHealer(p) && (allianceMask & (1 << group)) == 0)
                    {
                        ch01RapidRoles[slot] = 2;
                        allianceMask |= 1 << group;
                    }
                    else
                        ch01RapidRoles[slot] = Ch01IsTank(p) ? 3 : 4;
                }
                return true;
            case "ChaosCondensedParticleBeam" when spell.ActionId == 40461u:
                ch01ChaosSource = actor;
                ch01ChaosAct = DtChCastFinish(actor, 0.7d);
                Array.Clear(ch01ChaosRoles);
                foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
                    if (Actors.GetValueOrDefault(member.EntityId) is { Destroyed: false } p)
                        ch01ChaosRoles[member.Slot] = Ch01IsTank(p) ? 1 : 4;
                return true;
            case "DiffusiveForceParticleBeam" when spell.ActionId == 40464u:
                var actDiff = DtChCastFinish(actor, 0.7d);
                foreach (var p in Ch01AllAlliancePlayers())
                    ch01DiffusiveSpreads.Add(new(p, 7f, actDiff));
                return true;
            case "ActivePivotParticleBeam" when spell.ActionId is 40467u or 40469u:
                var inc = spell.ActionId == 40467u ? -22.5f * (MathF.PI / 180f) : 22.5f * (MathF.PI / 180f);
                ch01PivotSeq = (spell.Location, spell.Rotation ?? actor.Actor.Rotation, inc, DtChCastFinish(actor, 0.6d), 5);
                return true;
            case "Phaser" when spell.ActionId == 40497u:
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtChCastFinish(actor))
                {
                    ShapeOverride = DawntrailChaoticCatalog.PhaserCone,
                });
                Casts.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                return true;
            case "Excruciate" when spell.ActionId == 40502u:
                if (Actors.GetValueOrDefault(spell.TargetId) is { } tbTarget)
                    ch01ExcruciateBaits.Add(new(actor, tbTarget, new CircleTemplate(4f), DtChCastFinish(actor)));
                return true;
            case "FeintParticleBeam" when spell.ActionId == 40478u:
                var fPos = spell.Location;
                BozjaActor? nearest = null;
                var minDistSq = float.MaxValue;
                for (var i = 0; i < ch01FeintTargets.Count; ++i)
                {
                    var t = ch01FeintTargets[i];
                    var dSq = DistanceSquared(t.Actor.Position, fPos);
                    if (dSq < minDistSq) { minDistSq = dSq; nearest = t; }
                }
                if (nearest != null)
                {
                    ch01FeintTargets.Remove(nearest);
                    ch01FeintChasers.Add(new(nearest, fPos, 0f, 18, DtChCastFinish(actor)));
                }
                return true;
            case "FloodOfDarknessAdd" when spell.ActionId == 40503u:
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtChCastFinish(actor)));
                return true;
            case "GrimEmbraceAOE" or "GhastlyGloomCross" or "GhastlyGloomDonut" or "EvilSeedAOE":
                Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtChCastFinish(actor)));
                return true;
            default:
                return true;
        }
    }

    private void StartCh01Endeath(DateTime activation)
    {
        ch01EndeathAoes.Clear();
        ch01EndeathAoes.Add((true, activation.AddSeconds(2d)));
        ch01EndeathAoes.Add((false, activation.AddSeconds(4d)));
        ch01EndeathDelayed = false;
    }

    private bool FinishDawntrailChaotic(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsDawntrailChaotic || !dtChActiveRules.Contains(rule))
            return IsDawntrailChaotic;

        switch (rule.Component)
        {
            case "BladeOfDarkness" when spell.ActionId is 40444u or 40446u or 40448u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                ++Ch01BladeCasts;
                return true;
            case "RazingVolleyParticleBeam":
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "EnaeroEndeath":
                if (spell.ActionId is 40522u or 40525u or 40516u or 40519u)
                {
                    ++Ch01KnockbackCasts;
                    ch01KbKind = 0;
                    ch01KbActivation = default;
                }
                else if (spell.ActionId is 40444u or 40446u or 40448u)
                    ch01KbDelayed = 0;
                return true;
            case "EnaeroAOE":
                if (spell.ActionId is 40523u or 40526u)
                    ch01EnaeroAct = default;
                else if (spell.ActionId is 40444u or 40446u or 40448u && ch01EnaeroDelayed)
                {
                    ch01EnaeroAct = Now.AddSeconds(2.2d);
                    ch01EnaeroDelayed = false;
                }
                return true;
            case "EndeathAOE":
                if (spell.ActionId is 40517u or 40518u or 40520u or 40521u)
                {
                    if (ch01EndeathAoes.Count != 0) ch01EndeathAoes.RemoveAt(0);
                }
                else if (spell.ActionId is 40444u or 40446u or 40448u && ch01EndeathDelayed)
                    StartCh01Endeath(Now.AddSeconds(2.2d));
                return true;
            case "Break" when spell.ActionId is 40528u or 40530u:
                for (var i = 0; i < ch01BreakEyes.Count; ++i)
                {
                    if (ch01BreakEyes[i].Position == spell.Location)
                    {
                        ch01BreakEyes.RemoveAt(i);
                        break;
                    }
                }
                return true;
            case "GhastlyGloomCross" when spell.ActionId == 40458u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "GhastlyGloomDonut" when spell.ActionId == 40460u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "Phaser" when spell.ActionId == 40497u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "Excruciate" when spell.ActionId == 40502u:
                ch01ExcruciateBaits.RemoveAll(b => b.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "FloodOfDarknessAdd" when spell.ActionId == 40503u:
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "GrimEmbraceAOE" or "EvilSeedAOE":
                Casts.RemoveAll(c => c.Rule == rule && c.Source.Actor.Id == actor.Actor.Id);
                return true;
            default:
                return true;
        }
    }

    private void ObserveDawntrailChaoticEffect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (!IsDawntrailChaotic || !Active) return;

        if (action == 40511u && DtChHas("RazingVolleyParticleBeam") && Now > ch01RazingNextBundle)
        {
            ++Ch01RazingCasts;
            ch01RazingNextBundle = Now.AddSeconds(1d);
        }

        if (action == 40537u && DtChHas("Flare"))
        {
            var count = ch01FlareSpreads.Count;
            var removed = false;
            for (var i = 0; i < count; ++i)
            {
                if (ch01FlareSpreads[i].Target.Actor.Id == target)
                {
                    ch01FlareSpreads.RemoveAt(i);
                    ++Ch01FlareFinishedSpreads;
                    removed = true;
                    break;
                }
            }
            if (!removed && count != 0)
            {
                ++Ch01FlareFinishedSpreads;
                ch01FlareSpreads.RemoveAt(0);
            }
        }

        if (action == 41262u && DtChHas("UnholyDarkness"))
        {
            var count = ch01UnholyStacks.Count;
            var removed = false;
            for (var i = 0; i < count; ++i)
            {
                if (ch01UnholyStacks[i].Target.Actor.Id == target)
                {
                    ++Ch01UnholyFinishedStacks;
                    ch01UnholyStacks.RemoveAt(i);
                    removed = true;
                    break;
                }
            }
            if (!removed && count != 0)
            {
                ++Ch01UnholyFinishedStacks;
                ch01UnholyStacks.RemoveAt(0);
            }
        }

        if (action == 40514u && DtChHas("RapidSequenceParticleBeam"))
        {
            if (++Ch01RapidSequenceCasts >= 12)
                ch01RapidSource = null;
        }

        if (action is 40462u or 40463u && DtChHas("ChaosCondensedParticleBeam"))
        {
            ++Ch01ChaosCondensedCasts;
            ch01ChaosSource = null;
        }

        if (action is 40465u or 40466u && DtChHas("DiffusiveForceParticleBeam"))
        {
            ++Ch01DiffusiveForceCasts;
            ch01DiffusiveSpreads.RemoveAll(s => s.Target.Actor.Id == target);
        }

        if (action == 40458u && DtChHas("GhastlyGloomCross"))
            ++Ch01GhastlyCrossCasts;
        if (action == 40460u && DtChHas("GhastlyGloomDonut"))
            ++Ch01GhastlyDonutCasts;
        if (action == 40497u && DtChHas("Phaser"))
            ++Ch01PhaserCasts;
        if (action == 40502u && DtChHas("Excruciate"))
            ++Ch01ExcruciateCasts;

        if (action == 40499u && DtChHas("CurseOfDarkness"))
            ++Ch01CurseCasts;

        if (action == 41675u && DtChHas("LoomingChaos"))
            ++Ch01LoomingChaosCasts;

        if (action == 40471u && DtChHas("ActivePivotParticleBeam"))
        {
            ++Ch01ActivePivotCasts;
            if (ch01PivotSeq is { } seq)
            {
                if (seq.Remaining > 1)
                    ch01PivotSeq = (seq.Origin, seq.Rotation + seq.Increment, seq.Increment, Now.AddSeconds(1.6d), seq.Remaining - 1);
                else
                    ch01PivotSeq = null;
            }
        }

        if (action is 40482u or 40485u or 40487u or 40489u && DtChHas("ThirdArtOfDarknessCleave"))
        {
            var mech = action switch
            {
                40485u => Ch01ArtMechanic.Left,
                40482u => Ch01ArtMechanic.Right,
                40487u => Ch01ArtMechanic.Spread,
                40489u => Ch01ArtMechanic.Stack,
                _ => Ch01ArtMechanic.None,
            };
            if (mech != Ch01ArtMechanic.None)
            {
                BozjaActor? foundActor = null;
                List<(Ch01ArtMechanic Mechanic, DateTime Activation)>? foundList = null;
                foreach (var (a, m) in ch01ThirdArt)
                {
                    if (DistanceSquared(a.Actor.Position, caster.Actor.Position) <= 1f && m.Count > 0 && m[0].Mechanic == mech)
                    {
                        foundActor = a;
                        foundList = m;
                        break;
                    }
                }
                if (foundActor != null && foundList != null)
                {
                    ++Ch01ThirdArtCasts;
                    foundList.RemoveAt(0);
                    if (foundList.Count == 0) ch01ThirdArt.Remove(foundActor);
                }
            }
        }

        if (action is 40474u or 40475u or 40476u && DtChHas("ParticleConcentration"))
        {
            var cPos = caster.Actor.Position;
            for (var i = 0; i < ch01Towers.Count; ++i)
            {
                if (ch01Towers[i].Position.X == cPos.X && ch01Towers[i].Position.Z == cPos.Z)
                {
                    ch01Towers.RemoveAt(i);
                    break;
                }
            }
        }

        if (action is 40478u or 40479u && DtChHas("FeintParticleBeam"))
        {
            var pos = target == caster.Actor.Id
                ? SbExQuantized(caster.Actor.Position)
                : Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? caster.Actor.Position;
            ++Ch01FeintCasts;
            Ch01FeintChaser? best = null;
            var minDistSq = float.MaxValue;
            for (var i = 0; i < ch01FeintChasers.Count; ++i)
            {
                var ch = ch01FeintChasers[i];
                var dSq = DistanceSquared(ch.PredictedPosition(), pos);
                if (dSq < minDistSq) { minDistSq = dSq; best = ch; }
            }
            if (best != null)
            {
                if (--best.Remaining <= 0)
                    ch01FeintChasers.Remove(best);
                else
                {
                    best.PrevPos = pos;
                    best.MoveDist = 2.1f;
                    best.NextActivation = Now.AddSeconds(0.4d);
                }
            }
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> DawntrailChaoticForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailChaotic || !dtChActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "GrimEmbraceBait":
                foreach (var item in EwExBaitOutlines(viewer, rule, ch01GrimBaits, false)) yield return item;
                break;
            case "Flare":
                foreach (var item in EwExUniformStackSpreadOutlines(viewer, rule, [], ch01FlareSpreads)) yield return item;
                break;
            case "UnholyDarkness":
                foreach (var item in EwExUniformStackSpreadOutlines(viewer, rule, ch01UnholyStacks, [])) yield return item;
                break;
            case "DarkEnergyParticleBeam":
                foreach (var item in EwExBaitOutlines(viewer, rule, ch01DarkEnergyBaits, false)) yield return item;
                break;
            case "ThirdArtOfDarknessHyperFocusedParticleBeam":
                foreach (var item in EwExBaitOutlines(viewer, rule, ch01ThirdArtBaits, false)) yield return item;
                break;
            case "ThirdArtOfDarknessMultiProngedParticleBeam":
                foreach (var item in EwExUniformStackSpreadOutlines(viewer, rule, ch01ThirdArtStacks, [])) yield return item;
                break;
            case "ParticleConcentration":
                foreach (var item in DtSavTowerOutlines(viewer, rule, ch01Towers)) yield return item;
                break;
            case "EvilSeedBait":
                foreach (var (slot, p) in SbExLivingParty(true))
                    if (slot is >= 0 and < 64 && (ch01EvilSeedBaiters & (1UL << slot)) != 0)
                        yield return (EwExMakeCast(rule, p, new CircleTemplate(5f), p.Actor.Position, 0f, default), false);
                break;
            case "DiffusiveForceParticleBeam":
                foreach (var item in EwExUniformStackSpreadOutlines(viewer, rule, [], ch01DiffusiveSpreads)) yield return item;
                break;
            case "Excruciate":
                foreach (var item in EwExBaitOutlines(viewer, rule, ch01ExcruciateBaits, true)) yield return item;
                break;
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> DawntrailChaoticForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailChaotic || !dtChActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "ThornyVine":
                if (slot is >= 0 and < 64 && ch01ThornyPartners[slot] is { } partner)
                    yield return (viewer.Actor.Position, partner.Actor.Position, false);
                break;
            case "FeintParticleBeam":
                for (var i = 0; i < ch01FeintChasers.Count; ++i)
                    yield return (ch01FeintChasers[i].PrevPos, ch01FeintChasers[i].Target.Actor.Position, false);
                break;
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> DawntrailChaoticMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailChaotic || !dtChActiveRules.Contains(rule) || rule.Component != "EnaeroEndeath")
            yield break;
        if (ch01KbKind == 0 || EwExIsKnockbackImmune(viewer, ch01KbActivation))
            yield break;
        var from = viewer.Actor.Position;
        var origin = DawntrailChaoticCatalog.Phase1BoundsCenter;
        var dx = from.X - origin.X;
        var dz = from.Z - origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        if (len <= 0f) yield break;
        var sign = ch01KbKind == 1 ? 1f : -1f;
        var dist = ch01KbKind == 2 ? MathF.Min(15f, len) : 15f;
        if (dist <= 0f) yield break;
        var scale = sign * dist / len;
        var to = new Vector3(from.X + dx * scale, from.Y, from.Z + dz * scale);
        if (from != to) yield return (from, to);
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> DawntrailChaoticImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailChaotic || !dtChActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "Flare":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], ch01FlareSpreads)) yield return p;
                break;
            case "UnholyDarkness":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, ch01UnholyStacks, [])) yield return p;
                break;
            case "ThirdArtOfDarknessMultiProngedParticleBeam":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, ch01ThirdArtStacks, [])) yield return p;
                break;
            case "DiffusiveForceParticleBeam":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], ch01DiffusiveSpreads)) yield return p;
                break;
            case "GrimEmbraceBait":
                foreach (var p in EwExBaitImportantPlayers(ch01GrimBaits)) yield return p;
                break;
            case "DarkEnergyParticleBeam":
                foreach (var p in EwExBaitImportantPlayers(ch01DarkEnergyBaits)) yield return p;
                break;
            case "ThirdArtOfDarknessHyperFocusedParticleBeam":
                foreach (var p in EwExBaitImportantPlayers(ch01ThirdArtBaits)) yield return p;
                break;
            case "Excruciate":
                foreach (var p in EwExBaitImportantPlayers(ch01ExcruciateBaits)) yield return p;
                break;
            case "ThornyVine":
                var slot = SbExSlot(viewer);
                if (slot is >= 0 and < 64 && ch01ThornyPartners[slot] is { } partner)
                    yield return (partner, true, null);
                break;
            case "FeintParticleBeam":
                for (var i = 0; i < ch01FeintChasers.Count; ++i)
                    yield return (ch01FeintChasers[i].Target, false, null);
                break;
        }
    }

    private IEnumerable<BozjaAoe> DawntrailChaoticVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsDawntrailChaotic || !dtChActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "ArenaChanges" when ch01ArenaAoe is { } arenaAoe && Primary != null:
                yield return new(EwExMakeCast(rule, Primary, arenaAoe.Shape, arenaAoe.Origin, 0f, arenaAoe.Activation), false);
                break;
            case "BladeOfDarkness":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    yield return new(c, false);
                break;
            case "GrimEmbraceBait":
                foreach (var item in EwExBaitVisible(viewer, rule, ch01GrimBaits, false, alwaysDrawOtherBaits: false)) yield return item;
                break;
            case "RazingVolleyParticleBeam":
                var razings = Casts.Where(c => c.Rule == rule).ToArray();
                if (razings.Length != 0)
                {
                    var deadline = razings[0].Activation.AddSeconds(3d);
                    for (var i = 0; i < razings.Length && razings[i].Activation < deadline; ++i)
                        yield return new(razings[i], false);
                }
                break;
            case "EnaeroAOE" when ch01EnaeroAct != default && Primary != null:
                yield return new(EwExMakeCast(rule, Primary, new CircleTemplate(8f), DawntrailChaoticCatalog.Phase1BoundsCenter, 0f, ch01EnaeroAct), false);
                break;
            case "EndeathAOE" when ch01EndeathAoes.Count != 0 && Primary != null:
                var ed = ch01EndeathAoes[0];
                yield return new(EwExMakeCast(rule, Primary, ed.Out ? new CircleTemplate(6f) : new DonutTemplate(6f, 40f),
                    DawntrailChaoticCatalog.Phase1BoundsCenter, 0f, ed.Activation), false);
                break;
            case "RapidSequenceParticleBeam":
                foreach (var item in EwExWildChargeVisible(viewer, rule, ch01RapidSource, ch01RapidRoles, 3f, 50f)) yield return item;
                break;
            case "ChaosCondensedParticleBeam":
                foreach (var item in EwExWildChargeVisible(viewer, rule, ch01ChaosSource, ch01ChaosRoles, 3f, 50f)) yield return item;
                break;
            case "Phase2InnerCells" when viewer != null && Primary != null:
                var vCell = Ch01CellIndex(viewer.Actor.Position.X - Arena.Position.X, viewer.Actor.Position.Z - Arena.Position.Z) - 3;
                for (var i = 0; i < 28; ++i)
                {
                    var bt = ch01InnerCellsBreak[i];
                    if (bt == default) continue;
                    var pos = Ch01CellCenter(i);
                    if (i == vCell)
                    {
                        if ((bt - Now).TotalSeconds < 6d)
                            yield return new(EwExMakeCast(rule, Primary, DawntrailChaoticCatalog.InnerCellSquare, pos, 0f, default), false);
                    }
                    else
                    {
                        yield return new(EwExMakeCast(rule, Primary, DawntrailChaoticCatalog.InnerCellSquare, pos, 0f, default), false, FutureColor: true);
                    }
                }
                break;
            case "DarkEnergyParticleBeam":
                foreach (var item in EwExBaitVisible(viewer, rule, ch01DarkEnergyBaits, false, alwaysDrawOtherBaits: false)) yield return item;
                break;
            case "ThirdArtOfDarknessCleave":
                foreach (var (a, m) in ch01ThirdArt)
                {
                    if (m.Count == 0) continue;
                    var offsetRot = m[0].Mechanic switch
                    {
                        Ch01ArtMechanic.Left => 90f * (MathF.PI / 180f),
                        Ch01ArtMechanic.Right => -90f * (MathF.PI / 180f),
                        _ => 0f,
                    };
                    if (offsetRot != 0f)
                        yield return new(EwExMakeCast(rule, a, DawntrailChaoticCatalog.ThirdArtCleaveCone, SbExQuantized(a.Actor.Position), a.Actor.Rotation + offsetRot, m[0].Activation), false);
                }
                break;
            case "ThirdArtOfDarknessHyperFocusedParticleBeam":
                foreach (var item in EwExBaitVisible(viewer, rule, ch01ThirdArtBaits, false, alwaysDrawOtherBaits: false)) yield return item;
                break;
            case "ParticleConcentration" when viewer != null && Primary != null:
                foreach (var item in DtSavTowerVisible(viewer, rule, ch01Towers)) yield return item;
                break;
            case "EvilSeedVoidzone":
                foreach (var zone in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E9B3Bu && a.Actor.EventState != 7))
                    yield return new(EwExMakeCast(rule, zone, new CircleTemplate(5f), zone.Actor.Position, 0f, default), false);
                break;
            case "ActivePivotParticleBeam" when Primary != null && ch01PivotSeq is { } seq:
                if (seq.Remaining > 1)
                    yield return new(EwExMakeCast(rule, Primary, DawntrailChaoticCatalog.ActivePivotRect, seq.Origin,
                        seq.Rotation + seq.Increment, seq.NextAct.AddSeconds(1.6d)), false, Risky: false, FutureColor: true);
                yield return new(EwExMakeCast(rule, Primary, DawntrailChaoticCatalog.ActivePivotRect, seq.Origin, seq.Rotation, seq.NextAct), false);
                break;
            case "Phaser":
                var phasers = Casts.Where(c => c.Rule == rule).ToArray();
                if (phasers.Length != 0)
                {
                    var cutoff = phasers[0].Activation.AddSeconds(1d);
                    for (var i = 0; i < phasers.Length; ++i)
                    {
                        var immediate = phasers[i].Activation <= cutoff;
                        yield return new(phasers[i], false, Risky: immediate, FutureColor: !immediate);
                    }
                }
                break;
            case "Excruciate":
                foreach (var item in EwExBaitVisible(viewer, rule, ch01ExcruciateBaits, true, alwaysDrawOtherBaits: true)) yield return item;
                break;
            case "FeintParticleBeam":
                for (var i = 0; i < ch01FeintChasers.Count; ++i)
                {
                    var c = ch01FeintChasers[i];
                    var pred = c.PredictedPosition();
                    var dx = pred.X - c.PrevPos.X;
                    var dz = pred.Z - c.PrevPos.Z;
                    var rot = dx * dx + dz * dz > 0f ? SbExAngleFromDirection(dx, dz) : 0f;
                    yield return new(EwExMakeCast(rule, c.Target, new CircleTemplate(3f), pred, rot, c.NextActivation), false);
                }
                break;
        }
    }

    private IEnumerable<BozjaHint> DawntrailChaoticHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailChaotic || !dtChActiveRules.Contains(rule)) yield break;
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "GrimEmbraceBait":
                if (slot is >= 0 and < 64 && ch01GrimStates[slot] is { Activation: var gAct } && gAct != default)
                    yield return new($"Dodge {(ch01GrimStates[slot].Forward ? "backward" : "forward")} in {Math.Max(0d, (gAct - Now).TotalSeconds):F1}s", false);
                foreach (var h in EwExBaitHints(viewer, ch01GrimBaits, false, 0UL)) yield return h;
                break;
            case "EnaeroEndeath":
                if (ch01KbDelayed == 0)
                {
                    foreach (var m in DawntrailChaoticMovements(viewer, rule))
                    {
                        var unsafeDest = ch01KbKind == 2
                            ? DistanceSquared(m.To, DawntrailChaoticCatalog.Phase1BoundsCenter) <= 36f
                            : !Arena.Contains(m.To, 0f);
                        if (unsafeDest)
                        {
                            yield return new("About to be knocked into danger!", true);
                            break;
                        }
                    }
                }
                break;
            case "Flare":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ch01FlareSpreads)) yield return h;
                break;
            case "UnholyDarkness":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ch01UnholyStacks, [])) yield return h;
                break;
            case "Break":
                foreach (var eye in ch01BreakEyes)
                {
                    var dx = eye.Position.X - viewer.Actor.Position.X;
                    var dz = eye.Position.Z - viewer.Actor.Position.Z;
                    var dSq = dx * dx + dz * dz;
                    if (dSq > 1e-6f)
                    {
                        var inv = 1f / MathF.Sqrt(dSq);
                        var (fx, fz) = MathF.SinCos(viewer.Actor.Rotation);
                        if (fx * dx * inv + fz * dz * inv >= 0.70710677f)
                        {
                            yield return new("Turn away from gaze!", true);
                            break;
                        }
                    }
                }
                break;
            case "RapidSequenceParticleBeam":
                foreach (var h in EwExWildChargeHints(viewer, ch01RapidSource, ch01RapidRoles, 3f, 50f)) yield return h;
                break;
            case "Phase2InnerCells":
                var cell = Ch01CellIndex(viewer.Actor.Position.X - Arena.Position.X, viewer.Actor.Position.Z - Arena.Position.Z) - 3;
                if (cell is >= 0 and < 28 && ch01InnerCellsBreak[cell] != default)
                {
                    var rem = Math.Max(0d, (ch01InnerCellsBreak[cell] - Now).TotalSeconds);
                    yield return new($"Cell breaks in {rem:F1}s", rem < 10d);
                }
                break;
            case "DarkEnergyParticleBeam":
                foreach (var h in EwExBaitHints(viewer, ch01DarkEnergyBaits, false, 0UL)) yield return h;
                break;
            case "ThirdArtOfDarknessCleave":
                if (slot is >= 0 and < 64 && (ch01PlatformPlayers & (1UL << slot)) != 0)
                {
                    var playerSide = viewer.Actor.Position.X - Arena.Position.X;
                    foreach (var (a, m) in ch01ThirdArt)
                    {
                        var actorSide = a.Actor.Position.X - Arena.Position.X;
                        if (actorSide * playerSide > 0f && m.Count > 0)
                        {
                            yield return new($"Order: {string.Join(" > ", m.Select(x => x.Mechanic.ToString()))}", false);
                            break;
                        }
                    }
                }
                foreach (var item in DawntrailChaoticVisible(viewer, rule))
                    if (item.Cast.Contains(viewer.Actor.Position))
                    {
                        yield return new("GTFO from aoe!", true);
                        break;
                    }
                break;
            case "ThirdArtOfDarknessHyperFocusedParticleBeam":
                foreach (var h in EwExBaitHints(viewer, ch01ThirdArtBaits, false, 0UL)) yield return h;
                break;
            case "ThirdArtOfDarknessMultiProngedParticleBeam":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ch01ThirdArtStacks, [])) yield return h;
                break;
            case "ParticleConcentration":
                foreach (var h in DtSavTowerHints(viewer, ch01Towers)) yield return h;
                break;
            case "ThornyVine":
                if (slot is >= 0 and < 64 && ch01ThornyPartners[slot] != null)
                    yield return new("Break the chains!", true);
                break;
            case "ChaosCondensedParticleBeam":
                foreach (var h in EwExWildChargeHints(viewer, ch01ChaosSource, ch01ChaosRoles, 3f, 50f)) yield return h;
                break;
            case "DiffusiveForceParticleBeam":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ch01DiffusiveSpreads)) yield return h;
                break;
            case "Excruciate":
                foreach (var h in EwExBaitHints(viewer, ch01ExcruciateBaits, true, 0UL)) yield return h;
                break;
        }
    }

    private IEnumerable<string> DawntrailChaoticGlobalHints(BozjaRule rule)
    {
        if (!Active || !IsDawntrailChaotic || !dtChActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "EnaeroEndeath" when ch01KbDelayed != 0:
                yield return $"Delayed {(ch01KbDelayed == 2 ? "attract" : "knockback")}";
                break;
            case "FloodOfDarknessAdd":
                if (Casts.Any(c => c.Rule == rule))
                    yield return "Interrupt!";
                break;
            case "Excruciate" when ch01ExcruciateBaits.Count != 0:
                yield return "Tankbuster cleave";
                break;
        }
    }

    private IEnumerable<BozjaZone> DawntrailChaoticNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !IsDawntrailChaotic || !dtChActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "ArenaChanges" or "BladeOfDarkness" or "RazingVolleyParticleBeam" or "EnaeroAOE" or "EndeathAOE"
                or "ThirdArtOfDarknessCleave":
                foreach (var aoe in DawntrailChaoticVisible(viewer, rule))
                    yield return new($"dtch/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "EvilSeedVoidzone":
                foreach (var zone in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E9B3Bu && a.Actor.EventState != 7))
                    yield return new($"dtch/EvilSeedVoidzone/{zone.Actor.Id}", rule.Component, default, new CircleTemplate(5f), zone.Actor.Position, 0f, Obstacle: true);
                break;
            case "Phase2InnerCells":
                var navCellIdx = 0;
                foreach (var aoe in DawntrailChaoticVisible(viewer, rule))
                    yield return new($"dtch/Phase2InnerCells/{navCellIdx++}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "ActivePivotParticleBeam" or "Phaser":
                foreach (var aoe in DawntrailChaoticVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"dtch/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                            aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "GrimEmbraceBait":
                foreach (var z in EwExBaitNavigation(viewer, rule, ch01GrimBaits, false)) yield return z;
                break;
            case "DarkEnergyParticleBeam":
                foreach (var z in EwExBaitNavigation(viewer, rule, ch01DarkEnergyBaits, false)) yield return z;
                break;
            case "ThirdArtOfDarknessHyperFocusedParticleBeam":
                foreach (var z in EwExBaitNavigation(viewer, rule, ch01ThirdArtBaits, false)) yield return z;
                break;
            case "Excruciate":
                foreach (var z in EwExBaitNavigation(viewer, rule, ch01ExcruciateBaits, true)) yield return z;
                break;
            case "Flare":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ch01FlareSpreads)) yield return z;
                break;
            case "UnholyDarkness":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ch01UnholyStacks, [])) yield return z;
                break;
            case "ThirdArtOfDarknessMultiProngedParticleBeam":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ch01ThirdArtStacks, [])) yield return z;
                break;
            case "DiffusiveForceParticleBeam":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ch01DiffusiveSpreads)) yield return z;
                break;
            case "RapidSequenceParticleBeam":
                foreach (var z in EwExWildChargeNavigation(viewer, rule, ch01RapidSource, ch01RapidRoles, 3f, 50f, ch01RapidAct)) yield return z;
                break;
            case "ChaosCondensedParticleBeam":
                foreach (var z in EwExWildChargeNavigation(viewer, rule, ch01ChaosSource, ch01ChaosRoles, 3f, 50f, ch01ChaosAct)) yield return z;
                break;
            case "ParticleConcentration":
                foreach (var z in DtSavTowerNavigation(viewer, rule, ch01Towers, "dtch/towers")) yield return z;
                break;
            case "ThornyVine":
                var slot = SbExSlot(viewer);
                if (slot is >= 0 and < 64 && ch01ThornyPartners[slot] is { } partner)
                {
                    var d = MathF.Sqrt(DistanceSquared(viewer.Actor.Position, partner.Actor.Position)) + 1f;
                    yield return new("dtch/thorny", rule.Component, Now.AddSeconds(10d),
                        new CircleTemplate(d), partner.Actor.Position, 0f);
                }
                break;
            case "FeintParticleBeam":
                for (var i = 0; i < ch01FeintChasers.Count; ++i)
                {
                    var c = ch01FeintChasers[i];
                    var isTarget = ReferenceEquals(c.Target, viewer);
                    var rad = isTarget ? 2.1f + 3f : 4f;
                    var pred = c.PredictedPosition();
                    var pos = isTarget
                        ? pred - new Vector3(3f * MathF.Sin(viewer.Actor.Rotation), 0f, 3f * MathF.Cos(viewer.Actor.Rotation))
                        : pred;
                    yield return new($"dtch/feint/{i}", rule.Component, c.NextActivation, new CircleTemplate(rad), pos, 0f);
                }
                break;
        }
    }

    private IEnumerable<(float Center, float HalfWidth, DateTime Activation)> DawntrailChaoticDirections(BozjaActor viewer)
    {
        if (!Active || !IsDawntrailChaotic || !DtChHas("Break")) yield break;
        foreach (var eye in ch01BreakEyes)
        {
            var dx = eye.Position.X - viewer.Actor.Position.X;
            var dz = eye.Position.Z - viewer.Actor.Position.Z;
            yield return (MathF.Atan2(dx, dz) - viewer.Actor.Rotation, 45f * (MathF.PI / 180f), eye.Activation);
        }
    }

    private IEnumerable<BozjaDamage> DawntrailChaoticDamage(BozjaRule rule)
    {
        if (!Active || !IsDawntrailChaotic || !dtChActiveRules.Contains(rule)) yield break;
        switch (rule.Component)
        {
            case "Flare":
                foreach (var d in EwExUniformStackSpreadDamage([], ch01FlareSpreads)) yield return d;
                break;
            case "UnholyDarkness":
                foreach (var d in EwExUniformStackSpreadDamage(ch01UnholyStacks, [])) yield return d;
                break;
            case "ThirdArtOfDarknessMultiProngedParticleBeam":
                foreach (var d in EwExUniformStackSpreadDamage(ch01ThirdArtStacks, [])) yield return d;
                break;
            case "DiffusiveForceParticleBeam":
                foreach (var d in EwExUniformStackSpreadDamage([], ch01DiffusiveSpreads)) yield return d;
                break;
            case "RapidSequenceParticleBeam":
                foreach (var d in EwExWildChargeDamage(ch01RapidSource, ch01RapidRoles, 3f, 50f, ch01RapidAct)) yield return d;
                break;
            case "ChaosCondensedParticleBeam":
                foreach (var d in EwExWildChargeDamage(ch01ChaosSource, ch01ChaosRoles, 3f, 50f, ch01ChaosAct)) yield return d;
                break;
            case "ParticleConcentration":
                foreach (var d in DtSavTowerDamage(ch01Towers)) yield return d;
                break;
            case "Excruciate":
                foreach (var d in EwExBaitDamage(ch01ExcruciateBaits, true, "Tankbuster")) yield return d;
                break;
        }
    }

    private static int Ch01CellIndex(float offX, float offZ)
    {
        var x = (int)Math.Floor(offX / 6f);
        var y = (int)Math.Floor(offZ / 6f);
        return (x, y) switch
        {
            (-4, -3) => 0x03, (-3, -4) => 0x04, (-3, -3) => 0x05, (-2, -3) => 0x06, (-1, -3) => 0x07,
            (-3, -2) => 0x08, (-3, -1) => 0x09, (+3, -3) => 0x0A, (+2, -4) => 0x0B, (+2, -3) => 0x0C,
            (+1, -3) => 0x0D, (0, -3) => 0x0E, (+2, -2) => 0x0F, (+2, -1) => 0x10,
            (-4, +2) => 0x11, (-3, +3) => 0x12, (-3, +2) => 0x13, (-2, +2) => 0x14, (-1, +2) => 0x15,
            (-3, +1) => 0x16, (-3, 0) => 0x17, (+3, +2) => 0x18, (+2, +3) => 0x19, (+2, +2) => 0x1A,
            (+1, +2) => 0x1B, (0, +2) => 0x1C, (+2, +1) => 0x1D, (+2, 0) => 0x1E,
            _ => 0,
        };
    }

    private static readonly (int X, int Z)[] Ch01CellCoords = BuildCh01CellCoords();

    private static (int X, int Z)[] BuildCh01CellCoords()
    {
        var map = new (int X, int Z)[28];
        for (var x = -4; x <= 3; ++x)
            for (var z = -4; z <= 3; ++z)
            {
                var idx = Ch01CellIndex((x + 0.5f) * 6f, (z + 0.5f) * 6f) - 3;
                if (idx is >= 0 and < 28)
                    map[idx] = (x, z);
            }
        return map;
    }

    private static Vector3 Ch01CellCenter(int breakTimeIndex)
    {
        var (x, z) = Ch01CellCoords[breakTimeIndex];
        return new(DawntrailChaoticCatalog.DefaultCenter.X + (x + 0.5f) * 6f, 0f,
            DawntrailChaoticCatalog.DefaultCenter.Z + (z + 0.5f) * 6f);
    }

    private static (Vector2 Offset, int Count) Ch01TowerOffset(byte index) => index switch
    {
        0x1F => (new(-9f, -15f), 1), 0x20 => (new(9f, -15f), 1), 0x21 => (new(-21f, -15f), 1), 0x22 => (new(21f, -15f), 1),
        0x23 => (new(-15f, -9f), 1), 0x24 => (new(15f, -9f), 1), 0x25 => (new(-15f, -21f), 1), 0x26 => (new(15f, -21f), 1),
        0x27 => (new(-9f, 15f), 1), 0x28 => (new(9f, 15f), 1), 0x29 => (new(-21f, 15f), 1), 0x2A => (new(21f, 15f), 1),
        0x2B => (new(-15f, 9f), 1), 0x2C => (new(15f, 9f), 1), 0x2D => (new(-15f, 21f), 1), 0x2E => (new(15f, 21f), 1),
        0x2F => (new(-12f, -15f), 2), 0x30 => (new(12f, -15f), 2), 0x31 => (new(-18f, -15f), 2), 0x32 => (new(18f, -15f), 2),
        0x33 => (new(-15f, -12f), 2), 0x34 => (new(15f, -12f), 2), 0x35 => (new(-15f, -18f), 2), 0x36 => (new(15f, -18f), 2),
        0x37 => (new(-12f, 15f), 2), 0x38 => (new(12f, 15f), 2), 0x39 => (new(-18f, 15f), 2), 0x3A => (new(18f, 15f), 2),
        0x3B => (new(-15f, 12f), 2), 0x3C => (new(15f, 12f), 2), 0x3D => (new(-15f, 18f), 2), 0x3E => (new(15f, 18f), 2),
        0x3F => (new(-26.5f, -4.5f), 3), 0x40 => (new(-22f, 0f), 3), 0x41 => (new(-26.5f, +4.5f), 3), 0x42 => (new(-31f, 0f), 3),
        0x43 => (new(+26.5f, -4.5f), 3), 0x44 => (new(+22f, 0f), 3), 0x45 => (new(+26.5f, +4.5f), 3), 0x46 => (new(+31f, 0f), 3),
        _ => (default, 0),
    };
}
