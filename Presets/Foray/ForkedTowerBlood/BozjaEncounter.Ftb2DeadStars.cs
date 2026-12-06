using System.Numerics;
using Clipper2Lib;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate Ftb2SliceCone = new FanTemplate(70f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate Ftb2FalloutCircle = new CircleTemplate(22f);
    private static readonly GeometryTemplate Ftb2AvalaunchCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate Ftb2CollateralCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate Ftb2ArenaDonut = new DonutTemplate(30f, 40f);

    private BozjaActor? ftb2Phobos;
    internal BozjaActor? ftb2Nereid;
    private BozjaActor? ftb2LiqTriton;
    private BozjaActor? ftb2LiqNereid;
    private BozjaActor? ftb2FrozenTriton;
    private BozjaActor? ftb2FrozenPhobos;
    private BozjaActor? ftb2GaseousNereid;
    private BozjaActor? ftb2GaseousPhobos;
    private BozjaActor? ftb2BossDeadStars;
    private BozjaActor? ftb2DeathWall;
    private bool ftb2PhaseChanged;

    // ArenaChange & SixHandedArena
    private DateTime ftb2ArenaChangeAct;

    // DecisiveBattle
    private readonly BozjaActor?[] ftb2AssignedBoss = new BozjaActor?[64];
    internal bool ftb2AssignedActive;
    private readonly List<Vector3> ftb2DecisiveCircles = [];
    private ClipperPolygon? ftb2DecisivePoly;
    private DateTime ftb2DecisiveAct;
    internal int ftb2DecisiveCasts;

    // SliceNDice
    private readonly List<EwExBait> ftb2SliceBaits = [];

    // PrimordialChaos
    private readonly int[] ftb2Temps = new int[64];
    private readonly int[] ftb2ChaosSnapTemps = new int[64];
    private readonly List<Vector3> ftb2BlueCircles = [];
    private readonly List<Vector3> ftb2RedCircles = [];
    private ClipperPolygon? ftb2BlueMinusRed;
    private ClipperPolygon? ftb2RedMinusBlue;
    private Vector3 ftb2CurBlue;
    private Vector3 ftb2CurRed;
    private DateTime ftb2ChaosAct;
    private bool ftb2ChaosInit;
    internal int ftb2ChaosTelegraphs;
    internal int ftb2ChaosCasts;

    // Raidwides / Enrage
    private DateTime ftb2NoxiousAct;
    internal int ftb2NoxiousCasts;
    private DateTime ftb2ChaosRwAct;
    internal int ftb2ChaosRwCasts;
    private DateTime ftb2DeltaRwAct;
    private int ftb2DeltaRwCasts;
    internal int ftb2DeltaCounter;
    private bool ftb2SelfDestructCasting;

    // Snowboulder + ChillingCollision + Avalaunch
    private readonly List<(Vector3 Start, Vector3 End, DateTime Act)> ftb2SnowRects = [];
    private readonly List<(Vector3 Start, Vector3 End, DateTime Act)> ftb2SnowComputedRects = [];
    private readonly List<ClipperPolygon> ftb2SnowSafePolys = [];
    private readonly List<ClipperPolygon> ftb2SnowRectPolys = [];
    private ClipperPolygon? ftb2SnowUnionSafePoly;
    private bool ftb2SnowInit;
    private ulong ftb2SnowVulnerable;
    private ulong ftb2SnowComputedVuln;
    internal int ftb2SnowCasts;
    private readonly List<(Vector3 Origin, float Length, float DirRad, DateTime Act)> ftb2SnowKbs = [];
    private int ftb2SnowKbCasts;
    private readonly List<(BozjaActor Source, BozjaActor Target)> ftb2AvalaunchTethers = [];
    private readonly List<EwExStackEntry> ftb2AvalaunchStacks = [];
    internal int ftb2AvalaunchFinished;
    private (Vector3 Origin, DateTime Act)? ftb2ChillingKb;
    internal int ftb2ChillingCasts;

    // ElementalImpact + FireSpread + FlameThrower + Firestrike
    private readonly List<FtbOpenWorldTower> ftb2Towers = [];
    internal int ftb2TowerCasts;
    private readonly List<(Vector3 Pos, DateTime Act)> ftb2FireSpreadTowers = [];
    private readonly List<EwExBait> ftb2FireSpreadBaits = [];
    internal int ftb2FireSpreadCasts;
    internal readonly FtbLineStackState ftb2FlameThrower = new(42444u, 42445u, 5d, 40f, 4f, 24, 24, 1, markerIsFinalTarget: false);
    internal readonly FtbLineStackState ftb2Firestrike1 = new(42500u, 42502u, 5.1d, 70f, 5f, 16, 24, 1, markerIsFinalTarget: true);
    internal readonly FtbLineStackState ftb2Firestrike2 = new(42503u, 42502u, 6.2d, 70f, 5f, 16, 24, 1, markerIsFinalTarget: true);

    // Phase 2 CollateralDamage
    private readonly List<EwExSpreadEntry> ftb2CollateralSpreads = [];
    internal int ftb2CollateralCasts;

    private void ClearFtb2(bool phaseTransition = false)
    {
        if (!phaseTransition)
        {
            ftb2Phobos = null;
            ftb2Nereid = null;
            ftb2LiqTriton = null;
            ftb2LiqNereid = null;
            ftb2FrozenTriton = null;
            ftb2FrozenPhobos = null;
            ftb2GaseousNereid = null;
            ftb2GaseousPhobos = null;
            ftb2BossDeadStars = null;
            ftb2DeathWall = null;
            ftb2PhaseChanged = false;
        }
        ftb2ArenaChangeAct = default;
        Array.Clear(ftb2AssignedBoss);
        ftb2AssignedActive = false;
        ftb2DecisiveCircles.Clear();
        ftb2DecisivePoly = null;
        ftb2DecisiveAct = default;
        ftb2DecisiveCasts = 0;
        ftb2SliceBaits.Clear();
        Array.Clear(ftb2Temps);
        Array.Clear(ftb2ChaosSnapTemps);
        ftb2BlueCircles.Clear();
        ftb2RedCircles.Clear();
        ftb2BlueMinusRed = null;
        ftb2RedMinusBlue = null;
        ftb2CurBlue = default;
        ftb2CurRed = default;
        ftb2ChaosAct = default;
        ftb2ChaosInit = false;
        ftb2ChaosTelegraphs = 0;
        ftb2ChaosCasts = 0;
        ftb2NoxiousAct = default;
        ftb2NoxiousCasts = 0;
        ftb2ChaosRwAct = default;
        ftb2ChaosRwCasts = 0;
        ftb2DeltaRwAct = default;
        ftb2DeltaRwCasts = 0;
        ftb2DeltaCounter = 0;
        ftb2SelfDestructCasting = false;
        ftb2SnowRects.Clear();
        ftb2SnowComputedRects.Clear();
        ftb2SnowSafePolys.Clear();
        ftb2SnowRectPolys.Clear();
        ftb2SnowUnionSafePoly = null;
        ftb2SnowInit = false;
        ftb2SnowVulnerable = 0;
        ftb2SnowComputedVuln = 0;
        ftb2SnowCasts = 0;
        ftb2SnowKbs.Clear();
        ftb2SnowKbCasts = 0;
        ftb2AvalaunchTethers.Clear();
        ftb2AvalaunchStacks.Clear();
        ftb2AvalaunchFinished = 0;
        ftb2ChillingKb = null;
        ftb2ChillingCasts = 0;
        ftb2Towers.Clear();
        ftb2TowerCasts = 0;
        ftb2FireSpreadTowers.Clear();
        ftb2FireSpreadBaits.Clear();
        ftb2FireSpreadCasts = 0;
        ftb2FlameThrower.Clear();
        ftb2Firestrike1.Clear();
        ftb2Firestrike2.Clear();
        ftb2CollateralSpreads.Clear();
        ftb2CollateralCasts = 0;
    }

    private void ClearFtb2Rule(string name)
    {
        switch (name)
        {
            case "ArenaChange": ftb2ArenaChangeAct = default; break;
            case "DecisiveBattleStatus": Array.Clear(ftb2AssignedBoss); ftb2AssignedActive = false; break;
            case "DecisiveBattleAOEs": ftb2DecisiveCircles.Clear(); ftb2DecisivePoly = null; ftb2DecisiveAct = default; ftb2DecisiveCasts = 0; break;
            case "SliceNDice": ftb2SliceBaits.Clear(); break;
            case "PrimordialChaos":
                Array.Clear(ftb2Temps);
                Array.Clear(ftb2ChaosSnapTemps);
                ftb2BlueCircles.Clear();
                ftb2RedCircles.Clear();
                ftb2BlueMinusRed = null;
                ftb2RedMinusBlue = null;
                ftb2ChaosAct = default;
                ftb2ChaosInit = false;
                ftb2ChaosTelegraphs = 0;
                ftb2ChaosCasts = 0;
                break;
            case "NoxiousNova": ftb2NoxiousAct = default; ftb2NoxiousCasts = 0; break;
            case "PrimordialChaosRaidwide": ftb2ChaosRwAct = default; ftb2ChaosRwCasts = 0; break;
            case "DeltaAttackRaidwide": ftb2DeltaRwAct = default; ftb2DeltaRwCasts = 0; break;
            case "DeltaAttack": ftb2DeltaCounter = 0; break;
            case "SelfDestruct": ftb2SelfDestructCasting = false; break;
            case "Snowboulder":
                ftb2SnowRects.Clear(); ftb2SnowComputedRects.Clear(); ftb2SnowSafePolys.Clear(); ftb2SnowRectPolys.Clear(); ftb2SnowUnionSafePoly = null; ftb2SnowInit = false; ftb2SnowVulnerable = 0; ftb2SnowComputedVuln = 0; ftb2SnowCasts = 0; break;
            case "SnowBoulderKnockback": ftb2SnowKbs.Clear(); ftb2SnowKbCasts = 0; break;
            case "Avalaunch": ftb2AvalaunchStacks.Clear(); ftb2AvalaunchFinished = 0; break;
            case "AvalaunchTether": ftb2AvalaunchTethers.Clear(); break;
            case "ChillingCollision": ftb2ChillingKb = null; ftb2ChillingCasts = 0; break;
            case "ElementalImpact": ftb2Towers.Clear(); ftb2TowerCasts = 0; break;
            case "FireSpread": ftb2FireSpreadTowers.Clear(); ftb2FireSpreadBaits.Clear(); ftb2FireSpreadCasts = 0; break;
            case "FlameThrower": ftb2FlameThrower.Clear(); break;
            case "Firestrike1": ftb2Firestrike1.Clear(); break;
            case "Firestrike2": ftb2Firestrike2.Clear(); break;
            case "CollateralDamage": ftb2CollateralSpreads.Clear(); ftb2CollateralCasts = 0; break;
        }
    }

    private void ReplayFtb2Rule(BozjaRule rule) { }

    private void RefreshFtb2Actors()
    {
        foreach (var a in Actors.Values)
        {
            if (a.Destroyed) continue;
            switch (a.Actor.Oid)
            {
                case 0x4788u: ftb2Phobos ??= a; break;
                case 0x4787u: ftb2Nereid ??= a; break;
                case 0x478Bu: ftb2LiqTriton ??= a; break;
                case 0x478Cu: ftb2LiqNereid ??= a; break;
                case 0x4816u: ftb2FrozenTriton ??= a; break;
                case 0x4817u: ftb2FrozenPhobos ??= a; break;
                case 0x4814u: ftb2GaseousNereid ??= a; break;
                case 0x4815u: ftb2GaseousPhobos ??= a; break;
                case 0x478Du: ftb2BossDeadStars ??= a; break;
                case 0x1EBDACu: ftb2DeathWall ??= a; break;
            }
        }
    }

    private void UpdateFtb2()
    {
        RefreshFtb2Actors();
        if (ForkedBloodPhase == 0
            && (Primary == null || Primary.Destroyed || (ftb2DeathWall != null && ftb2DeathWall.Destroyed) || ftb2PhaseChanged))
            TransitionForkedBloodPhase(1);
        if (ForkedBloodPhase == 1
            && ((ftb2BossDeadStars != null && ftb2BossDeadStars.Actor.Hp <= 1) || (ftb2DeathWall != null && ftb2DeathWall.Destroyed)))
            TransitionForkedBloodPhase(2);
        if (ForkedBloodPhase != 0)
            return;

        if (FbHas("FireSpread") && ftb2FireSpreadTowers.Count != 0)
        {
            ftb2FireSpreadBaits.Clear();
            var fan60 = new FanTemplate(60f, 120f * MathConstants.DegToRad);
            var players = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0u && !a.Actor.Dead && !EwExTank(a)).ToArray();
            for (var i = 0; i < ftb2FireSpreadTowers.Count; ++i)
            {
                var (towerPos, act) = ftb2FireSpreadTowers[i];
                BozjaActor? closestHealer = null;
                BozjaActor? closestDD = null;
                var minHealer = float.MaxValue;
                var minDD = float.MaxValue;
                foreach (var p in players)
                {
                    var dSq = DistanceSquared(p.Actor.Position, towerPos);
                    if (EwExHealer(p) && dSq < minHealer)
                    {
                        minHealer = dSq;
                        closestHealer = p;
                    }
                    else if (!EwExHealer(p) && p.Actor.ClassJob != 0 && dSq < minDD)
                    {
                        minDD = dSq;
                        closestDD = p;
                    }
                }
                if (closestDD != null)
                    ftb2FireSpreadBaits.Add(new(Primary!, closestDD, fan60, act, Offset: towerPos - Primary!.Actor.Position)
                    {
                        CustomRotation = SbExAngleFromDirection(closestDD.Actor.Position.X - towerPos.X, closestDD.Actor.Position.Z - towerPos.Z),
                    });
                if (closestHealer != null)
                    ftb2FireSpreadBaits.Add(new(Primary!, closestHealer, fan60, act, Offset: towerPos - Primary!.Actor.Position)
                    {
                        CustomRotation = SbExAngleFromDirection(closestHealer.Actor.Position.X - towerPos.X, closestHealer.Actor.Position.Z - towerPos.Z),
                    });
            }
        }
    }

    private void Ftb2ActorCreated(BozjaActor actor)
    {
        RefreshFtb2Actors();
        if (actor.Actor.Oid == 0x1EBDACu && FbHas("ArenaChange"))
        {
            Arena = ForkedBloodCatalog.Ftb2DefaultArena;
            Center = ForkedBloodCatalog.Ftb2QuantizedCenter;
            fbSampleRadius = 30f;
            ftb2ArenaChangeAct = default;
        }
    }

    private void Ftb2ActorDestroyed(BozjaActor actor)
    {
        if (ReferenceEquals(ftb2Phobos, actor)) ftb2Phobos = null;
        else if (ReferenceEquals(ftb2Nereid, actor)) ftb2Nereid = null;
        else if (ReferenceEquals(ftb2LiqTriton, actor)) ftb2LiqTriton = null;
        else if (ReferenceEquals(ftb2LiqNereid, actor)) ftb2LiqNereid = null;
        else if (ReferenceEquals(ftb2FrozenTriton, actor)) ftb2FrozenTriton = null;
        else if (ReferenceEquals(ftb2FrozenPhobos, actor)) ftb2FrozenPhobos = null;
        else if (ReferenceEquals(ftb2GaseousNereid, actor)) ftb2GaseousNereid = null;
        else if (ReferenceEquals(ftb2GaseousPhobos, actor)) ftb2GaseousPhobos = null;
        else if (ReferenceEquals(ftb2BossDeadStars, actor)) ftb2BossDeadStars = null;
    }

    private void Ftb2ActorDeath(BozjaActor actor)
    {
        var slot = SbExSlot(actor);
        if (slot is >= 0 and < 64 && FbHas("PrimordialChaos"))
        {
            if (actor.Statuses.Any(s => s != null && s.Id is 4441u or 4442u))
                ftb2Temps[slot] = 0;
        }
    }

    private void Ftb2NpcYell(ulong source, ushort id)
    {
        if (id == 18519 && FbHas("PhaseChange"))
            ftb2PhaseChanged = true;
    }

    private void Ftb2Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (!FbHas("PrimordialChaos") || (onlyRule != null && onlyRule.Component != "PrimordialChaos"))
            return;
        var slot = SbExSlot(actor);
        if (slot is < 0 or >= 64) return;
        if (status.Id is 4441u or 4442u)
        {
            if (gain && ftb2ChaosTelegraphs == 0)
                ftb2Temps[slot] = (status.Id == 4441u ? 1 : -1) * status.Param;
            else if (!gain && actor.Actor.Dead)
                ftb2Temps[slot] = 0;
        }
    }

    private void Ftb2Tether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        bool Wants(string c) => (onlyRule == null || onlyRule.Component == c) && FbHas(c);
        if (tether.Id == 249u && !cancel && Wants("DecisiveBattleStatus"))
        {
            var slot = SbExSlot(source);
            if (slot is >= 0 and < 64)
            {
                ftb2AssignedBoss[slot] = Actors.GetValueOrDefault(tether.Target);
                ftb2AssignedActive = true;
            }
        }
        else if (tether.Id == 246u && Wants("AvalaunchTether"))
        {
            if (cancel)
                ftb2AvalaunchTethers.RemoveAll(t => ReferenceEquals(t.Source, source));
            else if (Actors.GetValueOrDefault(tether.Target) is { } target)
                ftb2AvalaunchTethers.Add((source, target));
        }
    }

    private void Ftb2Icon(BozjaActor actor, uint icon)
    {
        if (icon == 100u && FbHas("Avalaunch"))
            ftb2AvalaunchStacks.Add(new(actor, 8f, Now.AddSeconds(7.8d), 24, 24, 0));
    }

    private bool StartFtb2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "ArenaChange" when spell.ActionId == 42490u:
                ftb2ArenaChangeAct = FbCastFinish(actor, 1.1d);
                return true;
            case "DecisiveBattleAOEs" when spell.ActionId is 42490u or 42491u or 42492u:
                ftb2DecisiveCircles.Add(spell.Location with { Y = 0f });
                if (ftb2DecisiveCircles.Count == 3)
                {
                    BuildFtb2DecisivePoly();
                    ftb2DecisiveAct = FbCastFinish(actor);
                }
                return true;
            case "SliceNDice" when spell.ActionId == 42498u && Actors.GetValueOrDefault(spell.TargetId) is { } sliceTarg:
                ftb2SliceBaits.Add(new(actor, sliceTarg, Ftb2SliceCone, FbCastFinish(actor)));
                return true;
            case "PrimordialChaos":
                if (spell.ActionId == 42464u) { ++ftb2ChaosTelegraphs; ftb2BlueCircles.Add(spell.Location with { Y = 0f }); Ftb2InitChaosIfReady(); }
                else if (spell.ActionId == 42463u) { ftb2RedCircles.Add(spell.Location with { Y = 0f }); Ftb2InitChaosIfReady(); }
                return true;
            case "NoxiousNova" when spell.ActionId == 42469u:
                ftb2NoxiousAct = FbCastFinish(actor, 0.8d);
                return true;
            case "PrimordialChaosRaidwide" when spell.ActionId == 42457u:
                ftb2ChaosRwAct = FbCastFinish(actor, 1.2d);
                return true;
            case "DeltaAttackRaidwide" when spell.ActionId == 42493u:
                ftb2DeltaRwAct = FbCastFinish(actor, 0.5d);
                return true;
            case "Snowboulder" when spell.ActionId == 42447u:
                ftb2SnowRects.Add((actor.Actor.Position with { Y = 0f }, spell.Location with { Y = 0f }, FbCastFinish(actor, 0.1d)));
                if ((ftb2SnowRects.Count & 1) == 0) BuildFtb2SnowPolys();
                return true;
            case "SnowBoulderKnockback" when spell.ActionId == 42447u:
                var dirVec = (spell.Location with { Y = 0f }) - (actor.Actor.Position with { Y = 0f });
                ftb2SnowKbs.Add((actor.Actor.Position with { Y = 0f }, MathF.Sqrt(dirVec.X * dirVec.X + dirVec.Z * dirVec.Z),
                    SbExAngleFromDirection(dirVec.X, dirVec.Z), FbCastFinish(actor, 0.1d)));
                return true;
            case "ChillingCollision" when spell.ActionId == 42422u:
                ftb2ChillingKb = (spell.Location with { Y = 0f }, FbCastFinish(actor, 1.2d));
                return true;
            case "SelfDestruct" when spell.ActionId == 42454u:
                ftb2SelfDestructCasting = true;
                return true;
            case "ElementalImpact" when spell.ActionId is 42432u or 42433u or 42434u:
                ftb2Towers.Add(new(spell.Location with { Y = 0f }, 5f, 1, 1, FtbTankOpenWorldSoakerIds(), FbCastFinish(actor)));
                return true;
            case "FireSpread" when spell.ActionId is 42432u or 42433u or 42434u:
                ftb2FireSpreadTowers.Add((spell.Location with { Y = 0f }, FbCastFinish(actor, 0.5d)));
                return true;
            case "SixHandedFistfightArenaChange" when spell.ActionId == 42472u:
                return false;
        }
        return true;
    }

    private bool FinishFtb2(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DecisiveBattleAOEs" when spell.ActionId == 42490u:
                ++ftb2DecisiveCasts;
                return true;
            case "SliceNDice" when spell.ActionId == 42498u:
                ftb2SliceBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
                return true;
            case "SelfDestruct" when spell.ActionId == 42454u:
                ftb2SelfDestructCasting = false;
                return true;
            case "ElementalImpact" when spell.ActionId is 42432u or 42433u or 42434u:
                ++ftb2TowerCasts;
                ftb2Towers.Clear();
                return true;
            case "SixHandedFistfightArenaChange" when spell.ActionId == 42472u:
                Arena = ForkedBloodCatalog.Ftb2FistFightArena;
                Center = ForkedBloodCatalog.Ftb2QuantizedCenter;
                fbSampleRadius = ForkedBloodCatalog.Ftb2FistFightRadius;
                return true;
            case "CollateralDamage" when spell.ActionId == 42477u:
                if (ftb2CollateralSpreads.Count == 0)
                {
                    var act = FbCastFinish(actor, 7.2d);
                    foreach (var a in Actors.Values.OrderBy(a => a.BirthOrder))
                        if (!a.Destroyed && a.Actor.Oid == 0u)
                            ftb2CollateralSpreads.Add(new(a, 4f, act));
                }
                return true;
        }
        return true;
    }

    private void Ftb2Effect(BozjaActor caster, uint action, ulong mainTarget, Vector3 position, ReadOnlySpan<ulong> targets)
    {
        if (FbHas("SliceNDice") && action == 42498u) IncFbCount("SliceNDice");
        if (FbHas("NoxiousNova")) FtbRaidwideEffect(ref ftb2NoxiousAct, ref ftb2NoxiousCasts, action, 42470u);
        if (FbHas("PrimordialChaosRaidwide")) FtbRaidwideEffect(ref ftb2ChaosRwAct, ref ftb2ChaosRwCasts, action, 42460u);
        if (FbHas("DeltaAttackRaidwide")) FtbRaidwideEffect(ref ftb2DeltaRwAct, ref ftb2DeltaRwCasts, action, 42558u);
        if (FbHas("DeltaAttack") && action is 42558u or 42559u) ++ftb2DeltaCounter;
        if (FbHas("ChillingCollision") && action == 42452u) { ++ftb2ChillingCasts; ftb2ChillingKb = null; }
        if (FbHas("SelfDestruct") && action == 42440u) ftb2SelfDestructCasting = false;
        if (FbHas("FireSpread") && action == 43272u)
        {
            ftb2FireSpreadBaits.Clear();
            ftb2FireSpreadTowers.Clear();
            ++ftb2FireSpreadCasts;
        }
        if (FbHas("FlameThrower")) FtbLineStackEffect(caster, action, mainTarget, ftb2FlameThrower);
        if (FbHas("Firestrike1")) FtbLineStackEffect(caster, action, mainTarget, ftb2Firestrike1);
        if (FbHas("Firestrike2")) FtbLineStackEffect(caster, action, mainTarget, ftb2Firestrike2);
        if (FbHas("Avalaunch") && action == 42450u)
        {
            if (ftb2AvalaunchStacks.RemoveAll(s => s.Target.Actor.Id == mainTarget) == 0)
                ftb2AvalaunchStacks.Clear();
            ++ftb2AvalaunchFinished;
        }
        if (FbHas("PrimordialChaos") && action is 42467u or 42468u)
        {
            var isBlue = action == 42468u;
            for (var i = 0; i < targets.Length; ++i)
                if (Actors.GetValueOrDefault(targets[i]) is { } t && SbExSlot(t) is >= 0 and var slot)
                    ftb2Temps[slot] += isBlue ? -1 : 1;
            if ((++ftb2ChaosCasts & 3) == 0)
            {
                ftb2ChaosInit = false;
                Ftb2InitChaosIfReady();
            }
        }
        if (action == 42448u)
        {
            if (FbHas("Snowboulder"))
            {
                if (ftb2SnowRects.Count > 0) ftb2SnowRects.RemoveAt(0);
                for (var i = 0; i < targets.Length; ++i)
                    if (Actors.GetValueOrDefault(targets[i]) is { } t && SbExSlot(t) is >= 0 and < 64 and var s)
                        ftb2SnowVulnerable |= 1UL << s;
                if ((++ftb2SnowCasts & 1) == 0 && ftb2SnowCasts < 6)
                    BuildFtb2SnowPolys();
                else if (ftb2SnowCasts >= 6)
                    ftb2SnowSafePolys.Clear();
            }
            if (FbHas("SnowBoulderKnockback"))
            {
                ++ftb2SnowKbCasts;
                if (ftb2SnowKbs.Count > 0) ftb2SnowKbs.RemoveAt(0);
            }
        }
        if (FbHas("CollateralDamage") && action is 42481u or 42482u or 42483u)
        {
            ++ftb2CollateralCasts;
            ftb2CollateralSpreads.RemoveAll(s => s.Target.Actor.Id == mainTarget);
        }
    }

    private void BuildFtb2DecisivePoly()
    {
        var clipper = new Clipper64 { PreserveCollinear = false };
        var cPaths = new Paths64[3];
        var unionOp = new Paths64();
        for (var i = 0; i < 3; ++i)
        {
            cPaths[i] = ClipperPolygon.Simplify([JeunoClipperHelper.RelPolygonContour(ftb2DecisiveCircles[i], Center, 35f, 64)]);
            unionOp.AddRange(cPaths[i]);
        }
        var union = new Clipper64 { PreserveCollinear = false };
        union.AddSubject(unionOp);
        var uTree = new PolyTree64();
        union.Execute(ClipType.Union, FillRule.NonZero, uTree);
        var cur = CollectClipperTree(uTree);

        for (var i = 0; i < 3; ++i)
        {
            for (var j = i + 1; j < 3; ++j)
            {
                var inter = new Clipper64 { PreserveCollinear = false };
                inter.AddSubject(ToPaths(cur));
                var interTool = new Clipper64 { PreserveCollinear = false };
                interTool.AddSubject(cPaths[i]);
                interTool.AddClip(cPaths[j]);
                var olTree = new PolyTree64();
                interTool.Execute(ClipType.Intersection, FillRule.NonZero, olTree);
                var olPoly = CollectClipperTree(olTree);
                if (!olPoly.IsEmpty)
                    cur = FtbClipperDiff(cur, olPoly);
            }
        }
        var outerRing = JeunoClipperHelper.RelPolygonContour(Center, Center, 100f, 64);
        var innerHole = JeunoClipperHelper.RelPolygonContour(Center, Center, 30f, 64);
        var donutPoly = JeunoClipperHelper.BuildFromRelative([outerRing], [innerHole]);
        ftb2DecisivePoly = FtbClipperDiff(cur, donutPoly);
    }

    private void Ftb2InitChaosIfReady()
    {
        if (ftb2ChaosInit || ftb2BlueCircles.Count == 0 || ftb2RedCircles.Count == 0)
            return;
        ftb2CurBlue = ftb2BlueCircles[0];
        ftb2CurRed = ftb2RedCircles[0];
        ftb2BlueCircles.RemoveAt(0);
        ftb2RedCircles.RemoveAt(0);
        var blueContour = JeunoClipperHelper.RelPolygonContour(ftb2CurBlue, Center, 22f, 64);
        var redContour = JeunoClipperHelper.RelPolygonContour(ftb2CurRed, Center, 22f, 64);
        ftb2BlueMinusRed = JeunoClipperHelper.BuildFromRelative([blueContour], [redContour]);
        ftb2RedMinusBlue = JeunoClipperHelper.BuildFromRelative([redContour], [blueContour]);
        ftb2ChaosAct = Now.AddSeconds(ftb2ChaosCasts == 0 ? 9d : 5.6d);
        Array.Copy(ftb2Temps, ftb2ChaosSnapTemps, ftb2Temps.Length);
        ftb2ChaosInit = true;
    }

    private void BuildFtb2SnowPolys()
    {
        ftb2SnowSafePolys.Clear();
        ftb2SnowRectPolys.Clear();
        ftb2SnowComputedRects.Clear();
        ftb2SnowComputedRects.AddRange(ftb2SnowRects);
        ftb2SnowComputedVuln = ftb2SnowVulnerable;
        var relRects = new List<Vector2[]>(ftb2SnowRects.Count);
        for (var i = 0; i < ftb2SnowRects.Count; ++i)
            relRects.Add(JeunoClipperHelper.RelRectSEContour(ftb2SnowRects[i].Start, ftb2SnowRects[i].End, Center, 5f));
        var unionPaths = new Paths64();
        for (var i = 0; i < relRects.Count; ++i)
        {
            var diffs = new List<Vector2[]>(relRects.Count - 1);
            for (var j = 0; j < relRects.Count; ++j)
                if (i != j) diffs.Add(relRects[j]);
            var safePoly = JeunoClipperHelper.BuildFromRelative([relRects[i]], diffs);
            ftb2SnowSafePolys.Add(safePoly);
            ftb2SnowRectPolys.Add(JeunoClipperHelper.BuildFromRelative([relRects[i]], []));
            unionPaths.AddRange(ToPaths(safePoly));
        }
        var c = new Clipper64 { PreserveCollinear = false };
        c.AddSubject(unionPaths);
        var tree = new PolyTree64();
        c.Execute(ClipType.Union, FillRule.NonZero, tree);
        ftb2SnowUnionSafePoly = CollectClipperTree(tree);
        ftb2SnowInit = true;
    }

    private static Paths64 ToPaths(ClipperPolygon poly)
    {
        var paths = new Paths64();
        foreach (var part in poly.Parts)
        {
            var ext = new Path64(part.Exterior.Length);
            foreach (var v in part.Exterior)
                ext.Add(new Point64(v.X * ClipperPolygon.Scale, v.Y * ClipperPolygon.Scale));
            paths.Add(ext);
            foreach (var h in part.Holes)
            {
                var hp = new Path64(h.Length);
                foreach (var v in h)
                    hp.Add(new Point64(v.X * ClipperPolygon.Scale, v.Y * ClipperPolygon.Scale));
                paths.Add(hp);
            }
        }
        return paths;
    }

    private static ClipperPolygon FtbClipperDiff(ClipperPolygon subject, ClipperPolygon clip)
    {
        var c = new Clipper64 { PreserveCollinear = false };
        c.AddSubject(ToPaths(subject));
        c.AddClip(ToPaths(clip));
        var tree = new PolyTree64();
        c.Execute(ClipType.Difference, FillRule.NonZero, tree);
        return CollectClipperTree(tree);
    }

    private static ClipperPolygon CollectClipperTree(PolyTree64 root)
    {
        var parts = new List<ClipperPolygon.Part>();
        Walk(root, parts);
        return new([.. parts]);
        static void Walk(PolyPath64 parent, List<ClipperPolygon.Part> parts)
        {
            for (var i = 0; i < parent.Count; ++i)
            {
                var ext = parent[i];
                if (ext.Polygon == null || ext.Polygon.Count == 0) continue;
                var extPts = new Vector2[ext.Polygon.Count];
                for (var j = 0; j < ext.Polygon.Count; ++j)
                    extPts[j] = new(ext.Polygon[j].X * ClipperPolygon.InvScale, ext.Polygon[j].Y * ClipperPolygon.InvScale);
                var holes = new List<Vector2[]>();
                for (var j = 0; j < ext.Count; ++j)
                {
                    var h = ext[j];
                    if (h.Polygon == null || h.Polygon.Count == 0) continue;
                    var hp = new Vector2[h.Polygon.Count];
                    for (var k = 0; k < h.Polygon.Count; ++k)
                        hp[k] = new(h.Polygon[k].X * ClipperPolygon.InvScale, h.Polygon[k].Y * ClipperPolygon.InvScale);
                    holes.Add(hp);
                    Walk(h, parts);
                }
                parts.Add(new(extPts, [.. holes]));
            }
        }
    }

    private IEnumerable<BozjaAoe> Ftb2Visible(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "ArenaChange" when ftb2ArenaChangeAct != default:
                yield return new(SbExMakeCast(rule, Primary!, Ftb2ArenaDonut, Center, 0f, ftb2ArenaChangeAct), false);
                break;
            case "DecisiveBattleAOEs" when ftb2DecisivePoly != null:
                yield return new(SbExMakeCast(rule, Primary!, new JeunoClipperPolygonTemplate(ftb2DecisivePoly, Center), Center, 0f, ftb2DecisiveAct), false, SafeColor: true);
                break;
            case "SliceNDice":
                foreach (var a in EwExBaitVisible(viewer, rule, ftb2SliceBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "PrimordialChaos" when ftb2ChaosInit:
                var temp = slot is >= 0 and < 64 ? ftb2ChaosSnapTemps[slot] : 0;
                if (temp != 0)
                {
                    var poly = temp > 0 ? ftb2BlueMinusRed! : ftb2RedMinusBlue!;
                    yield return new(SbExMakeCast(rule, Primary!, new JeunoClipperPolygonTemplate(poly, Center), Center, 0f, ftb2ChaosAct), false, SafeColor: true);
                }
                else
                {
                    yield return new(SbExMakeCast(rule, Primary!, Ftb2FalloutCircle, ftb2CurBlue, 0f, ftb2ChaosAct), false);
                    yield return new(SbExMakeCast(rule, Primary!, Ftb2FalloutCircle, ftb2CurRed, 0f, ftb2ChaosAct), false);
                }
                break;
            case "Snowboulder" when ftb2SnowInit:
                var vuln = slot is >= 0 and < 64 && (ftb2SnowComputedVuln & (1UL << slot)) != 0;
                if (vuln)
                {
                    for (var i = 0; i < ftb2SnowRectPolys.Count && i < ftb2SnowComputedRects.Count; ++i)
                        yield return new(SbExMakeCast(rule, Primary!, new JeunoClipperPolygonTemplate(ftb2SnowRectPolys[i], Center),
                            Center, 0f, ftb2SnowComputedRects[i].Act), false);
                }
                else
                {
                    for (var i = 0; i < ftb2SnowSafePolys.Count && i < ftb2SnowComputedRects.Count; ++i)
                        yield return new(SbExMakeCast(rule, Primary!, new JeunoClipperPolygonTemplate(ftb2SnowSafePolys[i], Center),
                            Center, 0f, ftb2SnowComputedRects[i].Act), false, SafeColor: i >= 2, BrightSafeColor: i < 2);
                }
                break;
            case "FireSpread":
                foreach (var a in EwExBaitVisible(viewer, rule, ftb2FireSpreadBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "FlameThrower":
                foreach (var a in FtbLineStackVisible(viewer, rule, ftb2FlameThrower)) yield return a;
                break;
            case "Firestrike1":
                foreach (var a in FtbLineStackVisible(viewer, rule, ftb2Firestrike1)) yield return a;
                break;
            case "Firestrike2":
                foreach (var a in FtbLineStackVisible(viewer, rule, ftb2Firestrike2)) yield return a;
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ftb2ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SliceNDice":
                foreach (var o in EwExBaitOutlines(viewer, rule, ftb2SliceBaits, false, false)) yield return o;
                break;
            case "Avalaunch":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, ftb2AvalaunchStacks, [])) yield return o;
                break;
            case "ElementalImpact":
                foreach (var o in FtbOpenWorldTowerOutlines(viewer, rule, ftb2Towers)) yield return o;
                break;
            case "FireSpread":
                foreach (var o in EwExBaitOutlines(viewer, rule, ftb2FireSpreadBaits, false, false)) yield return o;
                break;
            case "CollateralDamage":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], ftb2CollateralSpreads)) yield return o;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> Ftb2ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "AvalaunchTether")
            yield break;
        foreach (var (s, t) in ftb2AvalaunchTethers)
        {
            var distSq = DistanceSquared(s.Actor.Position, t.Actor.Position);
            yield return (s.Actor.Position with { Y = 0f }, t.Actor.Position with { Y = 0f }, distSq >= 58f * 58f);
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> Ftb2ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "AvalaunchTether")
            foreach (var (_, t) in ftb2AvalaunchTethers)
                if (ReferenceEquals(t, viewer))
                    yield return (t, false, false);
    }

    private IEnumerable<BozjaHint> Ftb2Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "DecisiveBattleStatus":
                if (slot is >= 0 and < 64 && ftb2AssignedBoss[slot] is { } assigned
                    && Actors.GetValueOrDefault(viewer.Actor.TargetId) is { } target
                    && !ReferenceEquals(target, assigned) && target.Actor.Oid is 0x4786u or 0x4788u or 0x4787u)
                    yield return new($"Target {assigned.Actor.Name}!", true);
                break;
            case "DecisiveBattleAOEs" when ftb2DecisivePoly != null:
                var relX = viewer.Actor.Position.X - Center.X;
                var relZ = viewer.Actor.Position.Z - Center.Z;
                yield return new("Stand inside AOE of assigned boss!", !ftb2DecisivePoly.Contains(relX, relZ));
                break;
            case "SliceNDice":
                foreach (var h in EwExBaitHints(viewer, ftb2SliceBaits, false, 0)) yield return h;
                break;
            case "PrimordialChaos" when ftb2ChaosInit:
                var liveTemp = slot is >= 0 and < 64 ? ftb2Temps[slot] : 0;
                var snapTemp = slot is >= 0 and < 64 ? ftb2ChaosSnapTemps[slot] : 0;
                if (liveTemp != 0)
                {
                    var poly = snapTemp > 0 ? ftb2BlueMinusRed! : snapTemp < 0 ? ftb2RedMinusBlue! : null;
                    var inSafe = poly != null
                        ? poly.Contains(viewer.Actor.Position.X - Center.X, viewer.Actor.Position.Z - Center.Z)
                        : SbExInCircle(viewer.Actor.Position, ftb2CurBlue, 22f);
                    yield return new("Get hit by AOE of correct temperature!", !inSafe);
                }
                else
                {
                    var inDanger = snapTemp != 0
                        ? (snapTemp > 0 ? ftb2BlueMinusRed! : ftb2RedMinusBlue!).Contains(
                            viewer.Actor.Position.X - Center.X, viewer.Actor.Position.Z - Center.Z)
                        : SbExInCircle(viewer.Actor.Position, ftb2CurBlue, 22f) || SbExInCircle(viewer.Actor.Position, ftb2CurRed, 22f);
                    if (inDanger)
                        yield return new("GTFO from aoe!", true);
                }
                break;
            case "Snowboulder" when ftb2SnowInit && ftb2SnowComputedRects.Count > 0:
                var vuln = slot is >= 0 and < 64 && (ftb2SnowVulnerable & (1UL << slot)) != 0;
                var snapVuln = slot is >= 0 and < 64 && (ftb2SnowComputedVuln & (1UL << slot)) != 0;
                var rx = viewer.Actor.Position.X - Center.X;
                var rz = viewer.Actor.Position.Z - Center.Z;
                if (!vuln)
                {
                    var polys = snapVuln ? [] : ftb2SnowSafePolys;
                    var insideSafe = false;
                    if (!snapVuln)
                    {
                        insideSafe = ftb2SnowSafePolys.Any(p => p.Contains(rx, rz));
                    }
                    else
                    {
                        foreach (var r in ftb2SnowComputedRects)
                        {
                            var dir = r.End - r.Start;
                            var len = MathF.Sqrt(dir.X * dir.X + dir.Z * dir.Z);
                            var ang = SbExAngleFromDirection(dir.X, dir.Z);
                            var (sin, cos) = EwExDir(ang);
                            if (SbExRectCheck(viewer.Actor.Position, r.Start, sin, cos, len, 0f, 5f)) { insideSafe = true; break; }
                        }
                    }
                    yield return new("Share damage inside wild charge!", !insideSafe);
                }
                else
                {
                    var inAny = false;
                    if (snapVuln)
                    {
                        foreach (var r in ftb2SnowComputedRects)
                        {
                            var dir = r.End - r.Start;
                            var len = MathF.Sqrt(dir.X * dir.X + dir.Z * dir.Z);
                            var ang = SbExAngleFromDirection(dir.X, dir.Z);
                            var (sin, cos) = EwExDir(ang);
                            if (SbExRectCheck(viewer.Actor.Position, r.Start, sin, cos, len, 0f, 5f)) { inAny = true; break; }
                        }
                    }
                    else
                    {
                        inAny = ftb2SnowSafePolys.Any(p => p.Contains(rx, rz));
                    }
                    if (inAny) yield return new("GTFO from aoe!", true);
                }
                break;
            case "Avalaunch":
                foreach (var h in EwExUniformStackSpreadHints(viewer, ftb2AvalaunchStacks, [])) yield return h;
                break;
            case "AvalaunchTether":
                foreach (var (s, t) in ftb2AvalaunchTethers)
                    if (ReferenceEquals(t, viewer) && DistanceSquared(s.Actor.Position, t.Actor.Position) < 58f * 58f)
                        yield return new("Stretch tether!", true);
                break;
            case "ElementalImpact":
                foreach (var h in FtbOpenWorldTowerHints(viewer, ftb2Towers)) yield return h;
                break;
            case "FlameThrower":
                foreach (var h in FtbLineStackHints(viewer, ftb2FlameThrower)) yield return h;
                break;
            case "Firestrike1":
                foreach (var h in FtbLineStackHints(viewer, ftb2Firestrike1)) yield return h;
                break;
            case "Firestrike2":
                foreach (var h in FtbLineStackHints(viewer, ftb2Firestrike2)) yield return h;
                break;
            case "CollateralDamage":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], ftb2CollateralSpreads)) yield return h;
                break;
            case "SnowBoulderKnockback":
            case "ChillingCollision":
                if (Ftb2Movements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!", true);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> Ftb2Movements(BozjaActor viewer, BozjaRule rule)
    {
        var from = viewer.Actor.Position with { Y = 0f };
        switch (rule.Component)
        {
            case "SnowBoulderKnockback" when ftb2SnowKbs.Count > 0:
                var max = Math.Min(2, ftb2SnowKbs.Count);
                for (var i = 0; i < max; ++i)
                {
                    var kb = ftb2SnowKbs[i];
                    if (EwExIsKnockbackImmune(viewer, kb.Act)) continue;
                    var (sin, cos) = EwExDir(kb.DirRad);
                    if (!SbExRectCheck(from, kb.Origin, sin, cos, kb.Length, 0f, 5f)) continue;
                    var to = from + 10f * new Vector3(sin, 0f, cos);
                    yield return (from, to);
                    from = to;
                }
                break;
            case "ChillingCollision" when ftb2ChillingKb is { } ck && !EwExIsKnockbackImmune(viewer, ck.Act):
                var d = from - ck.Origin;
                var len = MathF.Sqrt(d.X * d.X + d.Z * d.Z);
                if (len > 0f)
                {
                    var to = from + 21f * (d / len);
                    yield return (from, to);
                }
                break;
        }
    }

    private IEnumerable<string> Ftb2GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "NoxiousNova" when ftb2NoxiousAct != default: yield return "Raidwide"; break;
            case "SliceNDice" when ftb2SliceBaits.Count > 0: yield return "Tankbuster cleave"; break;
            case "PrimordialChaosRaidwide" when ftb2ChaosRwAct != default: yield return "Raidwide"; break;
            case "DeltaAttackRaidwide" when ftb2DeltaRwAct != default: yield return "Raidwide"; break;
            case "SelfDestruct" when ftb2SelfDestructCasting: yield return "Enrage!"; break;
            case "Snowboulder" when ftb2SnowInit: yield return "Wild charges -> Tanks infront!"; break;
        }
    }

    private IEnumerable<BozjaZone> Ftb2Navigation(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "ArenaChange" when ftb2ArenaChangeAct != default:
                yield return new("fb/ArenaChange", rule.Component, ftb2ArenaChangeAct, Ftb2ArenaDonut, Center, 0f);
                break;
            case "DecisiveBattleAOEs" when ftb2DecisivePoly != null:
                yield return new("fb/DecisiveBattleAOEs", rule.Component, ftb2DecisiveAct,
                    new JeunoInvertedPolygonTemplate(ftb2DecisivePoly, Center, fbSampleRadius), Center, 0f);
                break;
            case "SliceNDice":
                foreach (var z in EwExBaitNavigation(viewer, rule, ftb2SliceBaits, false)) yield return z;
                break;
            case "PrimordialChaos" when ftb2ChaosInit:
                var temp = slot is >= 0 and < 64 ? ftb2ChaosSnapTemps[slot] : 0;
                if (temp != 0)
                {
                    var poly = temp > 0 ? ftb2BlueMinusRed! : ftb2RedMinusBlue!;
                    yield return new("fb/PrimordialChaos/safe", rule.Component, ftb2ChaosAct,
                        new JeunoInvertedPolygonTemplate(poly, Center, fbSampleRadius), Center, 0f);
                }
                else
                {
                    yield return new("fb/PrimordialChaos/blue", rule.Component, ftb2ChaosAct, Ftb2FalloutCircle, ftb2CurBlue, 0f);
                    yield return new("fb/PrimordialChaos/red", rule.Component, ftb2ChaosAct, Ftb2FalloutCircle, ftb2CurRed, 0f);
                }
                break;
            case "Snowboulder" when ftb2SnowInit:
                var vuln = slot is >= 0 and < 64 && (ftb2SnowVulnerable & (1UL << slot)) != 0;
                if (!vuln)
                {
                    if (ftb2SnowUnionSafePoly != null && !ftb2SnowUnionSafePoly.IsEmpty && ftb2SnowRects.Count > 0)
                        yield return new("fb/Snowboulder/safe", rule.Component, ftb2SnowRects[0].Act,
                            new JeunoInvertedPolygonTemplate(ftb2SnowUnionSafePoly, Center, fbSampleRadius), Center, 0f);
                }
                else
                {
                    var snapVuln = slot is >= 0 and < 64 && (ftb2SnowComputedVuln & (1UL << slot)) != 0;
                    var polys = snapVuln ? ftb2SnowRectPolys : ftb2SnowSafePolys;
                    for (var i = 0; i < polys.Count && i < ftb2SnowComputedRects.Count; ++i)
                        yield return new($"fb/Snowboulder/avoid/{i}", rule.Component, ftb2SnowComputedRects[i].Act,
                            new JeunoClipperPolygonTemplate(polys[i], Center), Center, 0f);
                }
                break;
            case "SnowBoulderKnockback" when ftb2SnowKbs.Count > 0:
                var vulnKb = slot is >= 0 and < 64 && (ftb2SnowVulnerable & (1UL << slot)) != 0;
                if (!vulnKb && !EwExIsKnockbackImmune(viewer, ftb2SnowKbs[0].Act))
                    yield return new("fb/SnowBoulderKnockback", rule.Component, ftb2SnowKbs[0].Act,
                        new SbExInvertedCircleSdfTemplate(Center, 20f), Center, 0f);
                break;
            case "ChillingCollision" when ftb2ChillingKb is { } ck && !EwExIsKnockbackImmune(viewer, ck.Act):
                yield return new("fb/ChillingCollision", rule.Component, ck.Act,
                    new SbExInvertedCircleSdfTemplate(ck.Origin, 9f), ck.Origin, 0f);
                break;
            case "Avalaunch":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, ftb2AvalaunchStacks, [])) yield return z;
                break;
            case "AvalaunchTether":
                foreach (var (s, t) in ftb2AvalaunchTethers)
                    if (ReferenceEquals(t, viewer))
                        yield return new("fb/AvalaunchTether", rule.Component, Now.AddSeconds(1d),
                            new CircleTemplate(58f), s.Actor.Position with { Y = 0f }, 0f);
                break;
            case "ElementalImpact":
                foreach (var z in FtbOpenWorldTowerNavigation(viewer, rule, ftb2Towers, "fb/ElementalImpact")) yield return z;
                break;
            case "FireSpread" when EwExTank(viewer):
                foreach (var z in EwExBaitNavigation(viewer, rule, ftb2FireSpreadBaits, false)) yield return z;
                break;
            case "FlameThrower":
                foreach (var z in FtbLineStackNavigation(viewer, rule, ftb2FlameThrower)) yield return z;
                break;
            case "Firestrike1":
                foreach (var z in FtbLineStackNavigation(viewer, rule, ftb2Firestrike1)) yield return z;
                break;
            case "Firestrike2":
                foreach (var z in FtbLineStackNavigation(viewer, rule, ftb2Firestrike2)) yield return z;
                break;
            case "CollateralDamage":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], ftb2CollateralSpreads)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> Ftb2Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "SliceNDice":
                foreach (var d in EwExBaitDamage(ftb2SliceBaits, false, "Tankbuster")) yield return d;
                break;
            case "NoxiousNova" when ftb2NoxiousAct != default:
                yield return new(PartyMask(_ => true), ftb2NoxiousAct, "Raidwide");
                break;
            case "PrimordialChaosRaidwide" when ftb2ChaosRwAct != default:
                yield return new(PartyMask(_ => true), ftb2ChaosRwAct, "Raidwide");
                break;
            case "DeltaAttackRaidwide" when ftb2DeltaRwAct != default:
                yield return new(PartyMask(_ => true), ftb2DeltaRwAct, "Raidwide");
                break;
            case "Avalaunch":
                foreach (var d in EwExUniformStackSpreadDamage(ftb2AvalaunchStacks, [])) yield return d;
                break;
            case "ElementalImpact":
                foreach (var d in FtbOpenWorldTowerDamage(ftb2Towers)) yield return d;
                break;
            case "FireSpread":
                foreach (var d in EwExBaitDamage(ftb2FireSpreadBaits, false, "Raidwide")) yield return d;
                break;
            case "FlameThrower":
                foreach (var d in FtbLineStackDamage(ftb2FlameThrower)) yield return d;
                break;
            case "Firestrike1":
                foreach (var d in FtbLineStackDamage(ftb2Firestrike1)) yield return d;
                break;
            case "Firestrike2":
                foreach (var d in FtbLineStackDamage(ftb2Firestrike2)) yield return d;
                break;
            case "CollateralDamage":
                foreach (var d in EwExUniformStackSpreadDamage([], ftb2CollateralSpreads)) yield return d;
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool Danger)> Ftb2DrawEnemies()
    {
        if (ftb2BossDeadStars != null) yield return (ftb2BossDeadStars, false, false);
        if (ftb2Nereid != null) yield return (ftb2Nereid, false, false);
        if (ftb2Phobos != null) yield return (ftb2Phobos, false, false);
        if (ftb2GaseousPhobos != null) yield return (ftb2GaseousPhobos, false, false);
        if (ftb2FrozenPhobos != null) yield return (ftb2FrozenPhobos, false, false);
        if (ftb2FrozenTriton != null) yield return (ftb2FrozenTriton, false, false);
        if (ftb2GaseousNereid != null) yield return (ftb2GaseousNereid, false, false);
        if (ftb2LiqNereid != null) yield return (ftb2LiqNereid, false, false);
        if (ftb2LiqTriton != null) yield return (ftb2LiqTriton, false, false);
        if (Primary != null) yield return (Primary, false, false);
    }

    private int? Ftb2TargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (FbHas("DecisiveBattleStatus") && SbExSlot(viewer) is >= 0 and < 64 and var s && ftb2AssignedBoss[s] is { } assigned)
        {
            if (actor.Id != assigned.Actor.Id)
                return -2;
        }
        if (FbHas("IceboundBuffoonery") && actor.Oid != 0x4787u)
            return -2;
        return null;
    }
}
