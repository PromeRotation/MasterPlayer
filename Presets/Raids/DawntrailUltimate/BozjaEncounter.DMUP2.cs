using System.Numerics;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly float dmuTrineRadius = 10f * MathF.Sqrt(3f) / 3f;

    // P2 timeline condition properties
    internal int DmuP2CurrentTowerSet { get; private set; } = 1;
    internal bool DmuP2AllThingsAoesLocked { get; set; } = true;
    internal int DmuP2AllThingsCasts { get; private set; }
    internal int DmuP2TrineCasts { get; private set; }
    internal int DmuP2WingsTbCasts { get; private set; }

    // P2 state
    private readonly DtSavSharedTbState dmuP2EmbraceState = new();

    private readonly List<DtSavTower> dmuP2Towers = [];
    private DtSavTower? dmuP2TowerSw;
    private DtSavTower? dmuP2TowerSe;

    private bool dmuP2TowerSetLocked;
    private DateTime? dmuP2LastTowerSetChange;
    private readonly int[] dmuP2Shapes = new int[8]; // 0=None,1=Spread,2=Cone,3=Stack
    private bool dmuP2SolverColorDanger;

    private readonly List<BozjaActor> dmuP2CloneBaitSources = [];
    private int dmuP2CloneBaitCasts;

    private int dmuP2AllThingsBaitType; // 0=None,1=Far,2=Close
    private readonly List<BozjaActor> dmuP2AllThingsClones = [];
    private Vector3? dmuP2LastTowerMidpoint;

    private BozjaActor? dmuP2WingsTbCaster;
    private readonly List<BozjaCast> dmuP2TrineAoes = [];

    internal void DmuP2SetSolverColorDanger(bool danger) => dmuP2SolverColorDanger = danger;

    private void ClearDmuP2State()
    {
        DmuP2CurrentTowerSet = 1;
        DmuP2AllThingsAoesLocked = true;
        DmuP2AllThingsCasts = 0;
        DmuP2TrineCasts = 0;
        DmuP2WingsTbCasts = 0;
        dmuP2EmbraceState.Source = null;
        dmuP2EmbraceState.Target = null;
        dmuP2EmbraceState.Activation = default;
        dmuP2Towers.Clear();
        dmuP2TowerSw = null;
        dmuP2TowerSe = null;
        dmuP2TowerSetLocked = false;
        dmuP2LastTowerSetChange = null;
        Array.Clear(dmuP2Shapes);
        dmuP2SolverColorDanger = false;
        dmuP2CloneBaitSources.Clear();
        dmuP2CloneBaitCasts = 0;
        dmuP2AllThingsBaitType = 0;
        dmuP2AllThingsClones.Clear();
        dmuP2LastTowerMidpoint = null;
        dmuP2WingsTbCaster = null;
        dmuP2TrineAoes.Clear();
    }

    private bool ClearDmuP2Component(string name)
    {
        switch (name)
        {
            case "UltimateEmbrace":
                dmuP2EmbraceState.Source = null;
                dmuP2EmbraceState.Target = null;
                dmuP2EmbraceState.Activation = default;
                return true;
            case "Forsaken" or "LightOfJudgmentP2" or "ForsakenBaitsSpreadStacks" or "ForsakenBaitsCone"
                or "ForsakenSolverSet1" or "ForsakenSolverSet2" or "WingsOfDestructionLeftRight":
                return true;
            case "ForsakenShapes":
                DmuP2CurrentTowerSet = 1;
                dmuP2TowerSetLocked = false;
                dmuP2LastTowerSetChange = null;
                Array.Clear(dmuP2Shapes);
                return true;
            case "PathOfLight":
                dmuP2Towers.Clear();
                dmuP2TowerSw = null;
                dmuP2TowerSe = null;
                return true;
            case "ForsakenBaitsBossClones":
                dmuP2CloneBaitSources.Clear();
                dmuP2CloneBaitCasts = 0;
                return true;
            case "AllThingsEnding":
                dmuP2AllThingsBaitType = 0;
                dmuP2AllThingsClones.Clear();
                DmuP2AllThingsAoesLocked = true;
                return true;
            case "AllThingsEndingCasts":
                DmuP2AllThingsCasts = 0;
                return true;
            case "Trine":
                DmuP2TrineCasts = 0;
                dmuP2TrineAoes.Clear();
                return true;
            case "WingsOfDestructionTB":
                dmuP2WingsTbCaster = null;
                DmuP2WingsTbCasts = 0;
                return true;
            default:
                return false;
        }
    }

    private bool ActivateDmuP2Rule(BozjaRule rule, string name) => false;

    private void UpdateDmuP2()
    {
        if (SbUltHas("ForsakenShapes") && dmuP2TowerSetLocked && dmuP2LastTowerSetChange is { } ch && (Now - ch).TotalSeconds > 1.0d)
            dmuP2TowerSetLocked = false;

        if (SbUltHas("PathOfLight") && dmuP2Towers.Count == 2)
        {
            var t1 = dmuP2Towers[0].Position;
            var t2 = dmuP2Towers[1].Position;
            var mid = (t1 + t2) * 0.5f;
            var south = mid - Center;
            var len = MathF.Sqrt(south.X * south.X + south.Z * south.Z);
            if (len > 0f)
            {
                var southDir = south / len;
                var orthoL = new Vector3(southDir.Z, 0f, -southDir.X);
                var d1 = t1 - mid;
                var d2 = t2 - mid;
                if (d1.X * orthoL.X + d1.Z * orthoL.Z <= d2.X * orthoL.X + d2.Z * orthoL.Z)
                {
                    dmuP2TowerSw = dmuP2Towers[0];
                    dmuP2TowerSe = dmuP2Towers[1];
                }
                else
                {
                    dmuP2TowerSw = dmuP2Towers[1];
                    dmuP2TowerSe = dmuP2Towers[0];
                }
            }
        }
    }

    private void ObserveDmuP2ActorCreated(BozjaActor actor)
    {
        if (!SbUltHas("Trine") || SbUltRule("Trine") is not { } rule) return;
        if (actor.Actor.Oid == 0x1EBFB2u)
        {
            dmuP2TrineAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle6, actor.Actor.Position + new Vector3(dmuTrineRadius, 0f, 0f), 0f, default));
            dmuP2TrineAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle6, actor.Actor.Position + new Vector3(-dmuTrineRadius * 0.5f, 0f, 5f), 0f, default));
            dmuP2TrineAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle6, actor.Actor.Position + new Vector3(-dmuTrineRadius * 0.5f, 0f, -5f), 0f, default));
        }
        else if (actor.Actor.Oid == 0x1EBFB3u)
        {
            dmuP2TrineAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle6, actor.Actor.Position + new Vector3(-dmuTrineRadius, 0f, 0f), 0f, default));
            dmuP2TrineAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle6, actor.Actor.Position + new Vector3(dmuTrineRadius * 0.5f, 0f, 5f), 0f, default));
            dmuP2TrineAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle6, actor.Actor.Position + new Vector3(dmuTrineRadius * 0.5f, 0f, -5f), 0f, default));
        }
    }

    private void ObserveDmuP2EAnim(ulong source, uint state)
    {
        if (SbUltHas("Trine") && state == 262152u
            && Actors.GetValueOrDefault(source) is { Actor.Oid: 0x1EBFB2u or 0x1EBFB3u })
        {
            var rem = Math.Min(3, dmuP2TrineAoes.Count);
            if (rem > 0) dmuP2TrineAoes.RemoveRange(0, rem);
            DmuP2TrineCasts += 3;
        }
    }

    private void ObserveDmuP2MapEffect(byte index, uint state)
    {
        if (SbUltHas("PathOfLight") && index is >= 1 and <= 8 && state == 131073u)
        {
            var angle = (180f - (index - 1) * 45f) * MathConstants.DegToRad;
            var (sin, cos) = MathF.SinCos(angle);
            var pos = Center + new Vector3(8f * sin, 0f, 8f * cos);
            dmuP2Towers.Add(new(pos, 4f, 2, 2, 0UL, Now.AddSeconds(10d)));
        }
    }

    private void ObserveDmuP2Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (!SbUltHas("ForsakenShapes")) return;
        var shape = icon switch { 716u => 1, 717u => 2, 715u => 3, _ => 0 };
        if (shape != 0 && SbExSlot(actor) is >= 0 and < 8 and var s)
            dmuP2Shapes[s] = shape;
    }

    private bool StartDmuP2(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } spell) return false;
        switch (rule.Component)
        {
            case "UltimateEmbrace" when spell.ActionId == 49740u:
                dmuP2EmbraceState.Source = actor;
                dmuP2EmbraceState.Target = Actors.GetValueOrDefault(spell.TargetId);
                dmuP2EmbraceState.Activation = SbUltCastFinish(actor);
                return true;
            case "ForsakenBaitsBossClones" when spell.ActionId is 47826u or 47827u:
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid is 0x4C32u or 0x4C39u)
                        dmuP2CloneBaitSources.Add(a);
                return true;
            case "AllThingsEnding":
                if (spell.ActionId == 47826u) dmuP2AllThingsBaitType = 1;
                else if (spell.ActionId == 47827u) dmuP2AllThingsBaitType = 2;
                else if (spell.ActionId is 47837u or 47836u) DmuP2AllThingsAoesLocked = true;
                return true;
            case "AllThingsEndingCasts" when spell.ActionId is 47837u or 47836u:
                Casts.Add(EwExMakeCast(rule, actor, DmuCatalog.Cone100_180, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "WingsOfDestructionLeftRight" when spell.ActionId is 47821u or 47822u:
                Casts.Add(EwExMakeCast(rule, actor, DmuCatalog.Rect80x40, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "WingsOfDestructionTB" when spell.ActionId == 50311u:
                dmuP2WingsTbCaster = actor;
                return true;
            default:
                return false;
        }
    }

    private bool FinishDmuP2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "UltimateEmbrace" when spell.ActionId == 49740u:
                dmuP2EmbraceState.Source = null;
                dmuP2EmbraceState.Target = null;
                dmuP2EmbraceState.Activation = default;
                return true;
            case "AllThingsEndingCasts" when spell.ActionId is 47837u or 47836u:
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                ++DmuP2AllThingsCasts;
                return true;
            case "WingsOfDestructionLeftRight" when spell.ActionId is 47821u or 47822u:
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                return true;
            default:
                return false;
        }
    }

    private void ObserveDmuP2Effect(BozjaActor caster, uint action, ulong target, Vector3 position, ulong[]? targets, ushort? rotationInt)
    {
        if (action == 47806u)
        {
            if (SbUltHas("PathOfLight"))
                dmuP2Towers.RemoveAll(t => DistanceSquared(t.Position, caster.Actor.Position) <= 1f);
            if (SbUltHas("ForsakenShapes") && !dmuP2TowerSetLocked)
            {
                dmuP2LastTowerSetChange = Now;
                dmuP2TowerSetLocked = true;
                DmuP2CurrentTowerSet++;
            }
        }
        if (action is 47830u or 47831u or 47832u or 47833u)
        {
            if (SbUltHas("ForsakenBaitsBossClones") && ++dmuP2CloneBaitCasts == 4)
            {
                dmuP2CloneBaitSources.Clear();
                dmuP2CloneBaitCasts = 0;
            }
            if (SbUltHas("AllThingsEnding"))
                dmuP2AllThingsClones.Add(caster);
        }
        if (action == 47823u && SbUltHas("WingsOfDestructionTB"))
        {
            dmuP2WingsTbCaster = null;
            ++DmuP2WingsTbCasts;
        }
    }

    private void DmuP2ForsakenTowerPlayers(List<EwExStackEntry> stacks, List<EwExSpreadEntry> spreads, List<EwExBait> cones)
    {
        if (dmuP2Towers.Count == 0) return;
        foreach (var (i, p) in SbExLivingParty(true))
        {
            if (i is < 0 or >= 8) continue;
            if (!dmuP2Towers.Any(t => DistanceSquared(p.Actor.Position, t.Position) <= 16f)) continue;
            var shape = dmuP2Shapes[i];
            if (shape == 3) stacks.Add(new(p, 5f, default, 3, 8, 0UL));
            else if (shape == 1) spreads.Add(new(p, 5f, default));
            else if (shape == 2)
            {
                var closest = SbExLivingParty(false).Where(x => !ReferenceEquals(x.Actor, p))
                    .MinBy(x => DistanceSquared(x.Actor.Actor.Position, p.Actor.Position)).Actor;
                if (closest != null) cones.Add(new(p, closest, DmuCatalog.Cone40_90, default));
            }
        }
    }

    private List<EwExSpreadEntry> DmuP2CloneSpreads()
    {
        var list = new List<EwExSpreadEntry>(dmuP2CloneBaitSources.Count);
        if (dmuP2CloneBaitSources.Count == 0) return list;
        var used = new HashSet<BozjaActor>();
        foreach (var clone in dmuP2CloneBaitSources)
        {
            var baiter = SbExLivingParty(false).Where(x => !used.Contains(x.Actor))
                .MinBy(x => DistanceSquared(x.Actor.Actor.Position, clone.Actor.Position)).Actor;
            if (baiter == null) continue;
            used.Add(baiter);
            list.Add(new(baiter, 5f, default));
        }
        return list;
    }

    private List<EwExBait> DmuP2AllThingsBaits()
    {
        var list = new List<EwExBait>(dmuP2AllThingsClones.Count);
        if (DmuP2AllThingsAoesLocked || dmuP2AllThingsClones.Count == 0) return list;
        var used = new HashSet<BozjaActor>();
        foreach (var clone in dmuP2AllThingsClones)
        {
            var baiter = SbExLivingParty(false).Where(x => !used.Contains(x.Actor))
                .MinBy(x => DistanceSquared(x.Actor.Actor.Position, clone.Actor.Position)).Actor;
            if (baiter == null) continue;
            used.Add(baiter);
            var rot = MathF.Atan2(baiter.Actor.Position.X - clone.Actor.Position.X, baiter.Actor.Position.Z - clone.Actor.Position.Z);
            if (dmuP2AllThingsBaitType == 2) rot += MathF.PI;
            list.Add(new(clone, baiter, DmuCatalog.Cone25_180, default, CustomRotation: rot));
        }
        return list;
    }

    private List<EwExBait> DmuP2WingsTbBaits()
    {
        var list = new List<EwExBait>(2);
        if (dmuP2WingsTbCaster == null) return list;
        var sorted = SbExLivingParty(false)
            .OrderBy(x => DistanceSquared(x.Actor.Actor.Position, dmuP2WingsTbCaster.Actor.Position))
            .Select(x => x.Actor).ToList();
        if (sorted.Count > 1)
        {
            list.Add(new(dmuP2WingsTbCaster, sorted[0], DmuCatalog.Circle7, default));
            list.Add(new(dmuP2WingsTbCaster, sorted[^1], DmuCatalog.Circle7, default));
        }
        return list;
    }

    private IEnumerable<BozjaAoe> DmuP2Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "UltimateEmbrace":
                foreach (var aoe in DtSavSharedTbVisible(viewer, rule, dmuP2EmbraceState, 5.0f)) yield return aoe;
                break;
            case "AllThingsEndingCasts":
            case "WingsOfDestructionLeftRight":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false);
                break;
            case "PathOfLight":
                foreach (var aoe in DtSavTowerVisible(viewer, rule, dmuP2Towers)) yield return aoe;
                break;
            case "Trine" when dmuP2TrineAoes.Count > 0:
                (int currentWave, int nextWave)[] waves = [(9, 3), (3, 9), (9, 0)];
                var (curr, next) = waves[DmuP2TrineCasts < 9 ? 0 : DmuP2TrineCasts < 12 ? 1 : 2];
                var count = Math.Min(curr + next, dmuP2TrineAoes.Count);
                for (var i = 0; i < count; ++i)
                    yield return new(dmuP2TrineAoes[i], i < curr, Risky: i < curr);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> DmuP2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "UltimateEmbrace":
                foreach (var (cast, safe) in DtSavSharedTbOutlines(viewer, rule, dmuP2EmbraceState, 5.0f)) yield return (cast, safe, false);
                break;
            case "PathOfLight":
                foreach (var (cast, safe) in DtSavTowerOutlines(viewer, rule, dmuP2Towers)) yield return (cast, safe, true);
                break;
            case "ForsakenBaitsSpreadStacks":
            {
                var stacks = new List<EwExStackEntry>();
                var spreads = new List<EwExSpreadEntry>();
                DmuP2ForsakenTowerPlayers(stacks, spreads, []);
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, stacks, spreads)) yield return (o.Cast, o.Safe, false);
                break;
            }
            case "ForsakenBaitsCone":
            {
                var cones = new List<EwExBait>();
                DmuP2ForsakenTowerPlayers([], [], cones);
                foreach (var o in EwExBaitOutlines(viewer, rule, cones, false)) yield return (o.Cast, o.Safe, false);
                break;
            }
            case "ForsakenBaitsBossClones":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], DmuP2CloneSpreads())) yield return (o.Cast, o.Safe, false);
                break;
            case "AllThingsEnding" when !DmuP2AllThingsAoesLocked:
                foreach (var b in DmuP2AllThingsBaits())
                    yield return (EwExMakeCast(rule, b.Source, b.Shape, b.Source.Actor.Position, b.CustomRotation ?? 0f, b.Activation), false, false);
                if (DmuP2CurrentTowerSet % 2 != 0 && DmuP2CurrentTowerSet != 9
                    && dmuP2Towers.Count == 2 && dmuP2TowerSw is { } sw && dmuP2TowerSe is { } se)
                {
                    var mid = (sw.Position + se.Position) * 0.5f;
                    dmuP2LastTowerMidpoint = mid;
                    if (DmuP2CurrentTowerSet != 8)
                    {
                        var off = mid - Center;
                        var len = MathF.Sqrt(off.X * off.X + off.Z * off.Z);
                        if (len > 0f)
                        {
                            var south = off / len;
                            var spot = dmuP2AllThingsBaitType == 2 ? mid + south * 2f
                                : dmuP2AllThingsBaitType == 1 ? mid - south * 13f : default;
                            if (spot != default)
                                yield return (EwExMakeCast(rule, viewer, DmuCatalog.Circle1, spot, 0f, default), true, true);
                        }
                    }
                }
                break;
            case "WingsOfDestructionTB":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP2WingsTbBaits(), true)) yield return (o.Cast, o.Safe, false);
                break;
        }
    }

    private IEnumerable<BozjaHint> DmuP2Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "UltimateEmbrace":
                foreach (var h in DtSavSharedTbHints(viewer, dmuP2EmbraceState, 5.0f)) yield return h;
                break;
            case "PathOfLight":
                foreach (var h in DtSavTowerHints(viewer, dmuP2Towers)) yield return h;
                break;
            case "ForsakenBaitsSpreadStacks":
            {
                var stacks = new List<EwExStackEntry>();
                var spreads = new List<EwExSpreadEntry>();
                DmuP2ForsakenTowerPlayers(stacks, spreads, []);
                foreach (var h in EwExUniformStackSpreadHints(viewer, stacks, spreads)) yield return h;
                break;
            }
            case "ForsakenBaitsCone":
            {
                var cones = new List<EwExBait>();
                DmuP2ForsakenTowerPlayers([], [], cones);
                foreach (var h in EwExBaitHints(viewer, cones, false, 0)) yield return h;
                break;
            }
            case "ForsakenBaitsBossClones":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], DmuP2CloneSpreads())) yield return h;
                break;
            case "AllThingsEnding" when !DmuP2AllThingsAoesLocked:
                foreach (var h in EwExBaitHints(viewer, DmuP2AllThingsBaits(), false, 0)) yield return h;
                break;
            case "WingsOfDestructionTB":
                foreach (var h in EwExBaitHints(viewer, DmuP2WingsTbBaits(), true, 0)) yield return h;
                break;
        }
    }

    private IEnumerable<string> DmuP2GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Forsaken" or "LightOfJudgmentP2" when Casts.Any(c => c.Rule == rule):
                yield return "Raidwide";
                break;
            case "WingsOfDestructionTB" when DmuP2WingsTbBaits().Count != 0:
                yield return "Tankbuster cleave";
                break;
        }
    }

    private IEnumerable<BozjaZone> DmuP2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "UltimateEmbrace":
                foreach (var z in DtSavSharedTbNavigation(viewer, rule, dmuP2EmbraceState, 5.0f, "dmu/p2/embrace")) yield return z;
                break;
            case "PathOfLight":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dmuP2Towers, "dmu/p2/pol")) yield return z;
                break;
            case "ForsakenBaitsSpreadStacks":
            {
                var stacks = new List<EwExStackEntry>();
                var spreads = new List<EwExSpreadEntry>();
                DmuP2ForsakenTowerPlayers(stacks, spreads, []);
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, stacks, spreads)) yield return z;
                break;
            }
            case "ForsakenBaitsCone":
            {
                var cones = new List<EwExBait>();
                DmuP2ForsakenTowerPlayers([], [], cones);
                foreach (var z in EwExBaitNavigation(viewer, rule, cones, false)) yield return z;
                break;
            }
            case "ForsakenBaitsBossClones":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], DmuP2CloneSpreads())) yield return z;
                break;
            case "AllThingsEnding" when !DmuP2AllThingsAoesLocked:
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP2AllThingsBaits(), false)) yield return z;
                break;
            case "AllThingsEndingCasts":
            case "WingsOfDestructionLeftRight":
                foreach (var aoe in DmuP2Visible(viewer, rule))
                    yield return new($"dmu/p2/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "Trine":
                foreach (var aoe in DmuP2Visible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"dmu/p2/trine/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "WingsOfDestructionTB":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP2WingsTbBaits(), true)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> DmuP2Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "UltimateEmbrace":
                foreach (var d in DtSavSharedTbDamage(dmuP2EmbraceState)) yield return d;
                break;
            case "Forsaken" or "LightOfJudgmentP2" when Casts.FirstOrDefault(c => c.Rule == rule) is { } rw:
                yield return new(PartyMask(_ => true), rw.Activation, "Raidwide");
                break;
            case "ForsakenBaitsSpreadStacks":
            {
                var stacks = new List<EwExStackEntry>();
                var spreads = new List<EwExSpreadEntry>();
                DmuP2ForsakenTowerPlayers(stacks, spreads, []);
                foreach (var d in EwExUniformStackSpreadDamage(stacks, spreads)) yield return d;
                break;
            }
            case "ForsakenBaitsBossClones":
                foreach (var d in EwExUniformStackSpreadDamage([], DmuP2CloneSpreads())) yield return d;
                break;
            case "WingsOfDestructionTB":
                foreach (var d in EwExBaitDamage(DmuP2WingsTbBaits(), true, "Tankbuster")) yield return d;
                break;
            case "PathOfLight":
                foreach (var d in DtSavTowerDamage(dmuP2Towers)) yield return d;
                break;
        }
    }
}
