using System.Numerics;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private enum DmuP3Element { None, Water, Fire, Wind }
    private enum DmuP3BhRole { None, Dps, Support, Accretion }

    // P3 state
    private BozjaActor? dmuP3DecisiveChaos;
    private BozjaActor? dmuP3DecisiveExdeath;

    private readonly List<(BozjaActor Actor, DmuP3Element Element)> dmuP3Crystals = [];
    private readonly List<(BozjaActor Actor, uint Sid, DateTime ExpiresAt)> dmuP3CrystalDebuffs = [];
    private DmuP3Element dmuP3CrystalNext = DmuP3Element.None;

    private readonly List<BozjaCast> dmuP3ImplosionAoes = [];
    private BozjaActor? dmuP3ThunderTbCaster;
    private bool dmuP3UmbraCastStarted;

    private Vector3 dmuP3LcStartPos;
    private float dmuP3LcAngleRotate;
    private readonly List<(Vector3 SourcePos, BozjaActor Target, DateTime Activation)> dmuP3LcBaits = [];

    private readonly uint[] dmuP3WindDirections = new uint[8];
    private (Vector3 Origin, DateTime Activation, bool EventHappened) dmuP3WindWave;

    private BozjaActor? dmuP3KefkaMaxBoss;
    private readonly List<BozjaCast> dmuP3SlapAoes = [];
    private readonly List<EwExStackEntry> dmuP3SlapBaits = [];

    private readonly List<(BozjaActor BlackHole, ulong TargetId)> dmuP3BlackHoleTethers = [];
    private readonly (DmuP3BhRole Role, int Order)[] dmuP3BhRoles = new (DmuP3BhRole, int)[8];
    private (DmuP3BhRole Role, int Order)[] dmuP3BhCurrentSet = [];

    private BozjaActor? dmuP3BlizzardBaitBoss;
    private readonly DateTime[] dmuP3BlizzardMoveStates = new DateTime[64];

    private readonly List<EwExStackEntry> dmuP3KnockDownStacks = [];
    private readonly List<Vector3> dmuP3StackLocations = [];
    private bool dmuP3KnockDownWasSupport;
    private bool dmuP3KnockDownWasDd;
    private bool dmuP3BigBangActive;

    private readonly List<(DtSavTower Tower, int Wave)> dmuP3StompTowers = [];

    internal void DmuP3ActivateNextCrystal()
    {
        if (dmuP3CrystalNext == DmuP3Element.Fire) ActivateStormbloodUltimateRule("FireCrystal");
        else if (dmuP3CrystalNext == DmuP3Element.Water) ActivateStormbloodUltimateRule("WaterCrystal");
    }

    internal void DmuP3DeactivateCurrentCrystal()
    {
        if (dmuP3CrystalNext == DmuP3Element.Fire) DeactivateStormbloodUltimateRule("FireCrystal");
        else if (dmuP3CrystalNext == DmuP3Element.Water) DeactivateStormbloodUltimateRule("WaterCrystal");
    }

    private void ClearDmuP3State()
    {
        DmuP3CrystalActiveCasts = 0;
        DmuP3ThunderTbCasts = 0;
        DmuP3ImplosionCasts = 0;
        DmuP3UltimaBlasterCasts = 0;
        DmuP3UmbraSmashCasts = 0;
        DmuP3HeadTailWindCasts = 0;
        DmuP3CycloneCasts = 0;
        DmuP3LimitCutCasts = 0;
        DmuP3EarthquakeCasts = 0;
        DmuP3SlapHappyCasts = 0;
        DmuP3BlackHoleCasts = 0;
        DmuP3DamningEdictCasts = 0;
        DmuP3LookUponCasts = 0;
        DmuP3WhiteHoleCasts = 0;
        DmuP3BlizzardCasts = 0;
        DmuP3BlizzardBaitCasts = 0;
        DmuP3StompCasts = 0;
        DmuP3KnockDownActive = false;
        DmuP3BlizzardMoveCasts = 0;
        DmuP3BigBangCasts = 0;
        DmuP3EnrageActive = false;

        dmuP3DecisiveChaos = null;
        dmuP3DecisiveExdeath = null;
        dmuP3Crystals.Clear();
        dmuP3CrystalDebuffs.Clear();
        dmuP3CrystalNext = DmuP3Element.None;
        dmuP3ImplosionAoes.Clear();
        dmuP3ThunderTbCaster = null;
        dmuP3UmbraCastStarted = false;
        dmuP3LcStartPos = default;
        dmuP3LcAngleRotate = 0f;
        dmuP3LcBaits.Clear();
        Array.Clear(dmuP3WindDirections);
        dmuP3WindWave = default;
        dmuP3KefkaMaxBoss = null;
        dmuP3SlapAoes.Clear();
        dmuP3SlapBaits.Clear();
        dmuP3BlackHoleTethers.Clear();
        Array.Clear(dmuP3BhRoles);
        dmuP3BhCurrentSet = [];
        dmuP3BlizzardBaitBoss = null;
        Array.Clear(dmuP3BlizzardMoveStates);
        dmuP3KnockDownStacks.Clear();
        dmuP3StackLocations.Clear();
        dmuP3KnockDownWasSupport = false;
        dmuP3KnockDownWasDd = false;
        dmuP3BigBangActive = false;
        dmuP3StompTowers.Clear();
    }

    private bool ClearDmuP3Component(string name)
    {
        switch (name)
        {
            case "AeroIIIAssault" or "BowelsOfAgony" or "ThunderIII" or "UltimaBlaster" or "Cyclone"
                or "DamningEdict" or "LookUponMeAndDespairAOE" or "WhiteHole" or "EarthquakeRaidwide"
                or "BlackHoleActors" or "P3BlizzardBaits":
                if (name == "UltimaBlaster") DmuP3UltimaBlasterCasts = 0;
                else if (name == "Cyclone") DmuP3CycloneCasts = 0;
                else if (name == "DamningEdict") DmuP3DamningEdictCasts = 0;
                else if (name == "LookUponMeAndDespairAOE") DmuP3LookUponCasts = 0;
                else if (name == "WhiteHole") DmuP3WhiteHoleCasts = 0;
                else if (name == "EarthquakeRaidwide") DmuP3EarthquakeCasts = 0;
                else if (name == "P3BlizzardBaits") DmuP3BlizzardBaitCasts = 0;
                return true;
            case "TheDecisiveBattle":
                dmuP3DecisiveChaos = null;
                dmuP3DecisiveExdeath = null;
                return true;
            case "Crystals":
                dmuP3Crystals.Clear();
                dmuP3CrystalDebuffs.Clear();
                return true;
            case "WaterCrystal" or "FireCrystal":
                DmuP3CrystalActiveCasts = 0;
                return true;
            case "LongitudinalLatitudinalImplosion":
                dmuP3ImplosionAoes.Clear();
                DmuP3ImplosionCasts = 0;
                return true;
            case "ThunderIIITB":
                dmuP3ThunderTbCaster = null;
                DmuP3ThunderTbCasts = 0;
                return true;
            case "UmbraSmash":
                dmuP3UmbraCastStarted = false;
                DmuP3UmbraSmashCasts = 0;
                return true;
            case "UltimaBlasterLimitCut":
                dmuP3LcStartPos = default;
                dmuP3LcAngleRotate = 0f;
                dmuP3LcBaits.Clear();
                DmuP3LimitCutCasts = 0;
                return true;
            case "HeadTailWind":
                Array.Clear(dmuP3WindDirections);
                dmuP3WindWave = default;
                DmuP3HeadTailWindCasts = 0;
                return true;
            case "KefkaMax":
                dmuP3KefkaMaxBoss = null;
                return true;
            case "SlapHappy":
                dmuP3SlapAoes.Clear();
                DmuP3SlapHappyCasts = 0;
                return true;
            case "SlapHappyBaits":
                dmuP3SlapBaits.Clear();
                return true;
            case "BlackHole":
                dmuP3BlackHoleTethers.Clear();
                Array.Clear(dmuP3BhRoles);
                dmuP3BhCurrentSet = [];
                DmuP3BlackHoleCasts = 0;
                return true;
            case "P3Blizzard":
                dmuP3BlizzardBaitBoss = null;
                DmuP3BlizzardCasts = 0;
                return true;
            case "P3BlizzardMove":
                Array.Clear(dmuP3BlizzardMoveStates);
                DmuP3BlizzardMoveCasts = 0;
                return true;
            case "KnockDown":
                dmuP3KnockDownStacks.Clear();
                dmuP3StackLocations.Clear();
                dmuP3KnockDownWasSupport = false;
                dmuP3KnockDownWasDd = false;
                DmuP3KnockDownActive = false;
                return true;
            case "BigBang":
                dmuP3BigBangActive = false;
                DmuP3BigBangCasts = 0;
                return true;
            case "StompAMole":
                dmuP3StompTowers.Clear();
                DmuP3StompCasts = 0;
                return true;
            case "P3Enrage":
                DmuP3EnrageActive = false;
                return true;
            default:
                return false;
        }
    }

    private void ObserveDmuP3ActorCreated(BozjaActor actor)
    {
        if (!SbUltHas("Crystals")) return;
        var el = actor.Actor.Oid switch
        {
            0x1EC03Au => DmuP3Element.Fire,
            0x1EC03Bu => DmuP3Element.Water,
            0x1EC03Cu => DmuP3Element.Wind,
            _ => DmuP3Element.None,
        };
        if (el != DmuP3Element.None)
            dmuP3Crystals.Add((actor, el));
    }

    private void ObserveDmuP3ActorDestroyed(BozjaActor actor)
    {
        if (!SbUltHas("Crystals")) return;
        if (dmuP3Crystals.RemoveAll(c => ReferenceEquals(c.Actor, actor)) > 0)
        {
            dmuP3CrystalNext = actor.Actor.Oid switch
            {
                0x1EC03Au => DmuP3Element.Water,
                0x1EC03Bu => DmuP3Element.Fire,
                0x1EC03Cu => DmuP3Element.None,
                _ => dmuP3CrystalNext,
            };
            if (dmuP3Crystals.Count == 1)
                dmuP3CrystalNext = DmuP3Element.Wind;
        }
    }

    private void ObserveDmuP3Status(BozjaActor actor, ReplayStatus status, bool gain)
    {
        var slot = SbExSlot(actor);
        if (SbUltHas("Crystals") && status.Id is 1601u or 1600u)
        {
            if (gain)
            {
                dmuP3CrystalDebuffs.Add((actor, status.Id, status.ExpiresAt));
                if (dmuP3CrystalDebuffs.Count == 4)
                {
                    dmuP3CrystalDebuffs.Sort(static (a, b) => a.ExpiresAt.CompareTo(b.ExpiresAt));
                    dmuP3CrystalNext = dmuP3CrystalDebuffs[0].Sid == 1601u ? DmuP3Element.Water : DmuP3Element.Fire;
                }
            }
            else
            {
                dmuP3CrystalDebuffs.RemoveAll(d => ReferenceEquals(d.Actor, actor));
            }
        }

        if (SbUltHas("HeadTailWind") && status.Id is 1602u or 1603u && slot is >= 0 and < 8)
            dmuP3WindDirections[slot] = gain ? status.Id : 0u;

        if (SbUltHas("KefkaMax") && gain && status.Id == 2536u)
            dmuP3KefkaMaxBoss = actor;

        if (SbUltHas("BlackHole") && gain && slot is >= 0 and < 8)
        {
            var order = status.Id switch { 3004u => 1, 3005u => 2, 3006u => 3, _ => 0 };
            if (order != 0)
            {
                dmuP3BhRoles[slot].Order = order;
                if (dmuP3BhRoles[slot].Role == DmuP3BhRole.None)
                    dmuP3BhRoles[slot].Role = !FruIsDD(actor) ? DmuP3BhRole.Support : DmuP3BhRole.Dps;
            }
            if (status.Id == 1604u)
                dmuP3BhRoles[slot].Role = DmuP3BhRole.Accretion;
        }
    }

    private void ObserveDmuP3Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost)
    {
        if (!SbUltHas("BlackHole") || tether.Id != 84u) return;
        if (lost)
        {
            dmuP3BlackHoleTethers.RemoveAll(t => t.BlackHole.Actor.Id == source.Actor.Id);
            return;
        }
        dmuP3BlackHoleTethers.Add((source, tether.Target));
        if (dmuP3KefkaMaxBoss != null)
        {
            var (sin, cos) = MathF.SinCos(dmuP3KefkaMaxBoss.Actor.Rotation);
            var startPos = dmuP3KefkaMaxBoss.Actor.Position - new Vector3(sin, 0f, cos) * 20f;
            var startAngle = MathF.Atan2(startPos.X - Center.X, startPos.Z - Center.Z) + 5f * MathConstants.DegToRad;
            dmuP3BlackHoleTethers.Sort((a, b) =>
            {
                var angA = MathF.Atan2(a.BlackHole.Actor.Position.X - Center.X, a.BlackHole.Actor.Position.Z - Center.Z);
                if (angA > startAngle) angA -= MathF.Tau;
                var angB = MathF.Atan2(b.BlackHole.Actor.Position.X - Center.X, b.BlackHole.Actor.Position.Z - Center.Z);
                if (angB > startAngle) angB -= MathF.Tau;
                return angB.CompareTo(angA);
            });
        }
    }

    private void ObserveDmuP3Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (SbUltHas("UltimaBlasterLimitCut"))
        {
            var idx = icon switch
            {
                336u => 0, 337u => 1, 338u => 2, 339u => 3,
                437u => 4, 438u => 5, 439u => 6, 440u => 7,
                _ => -1,
            };
            if (idx >= 0 && dmuP3LcStartPos != default && dmuP3LcAngleRotate != 0f
                && Actors.GetValueOrDefault(target) is { } tgt)
            {
                var off = dmuP3LcStartPos - Center;
                var ang = dmuP3LcAngleRotate * idx;
                var (sin, cos) = MathF.SinCos(ang);
                var srcPos = Center + new Vector3(off.X * cos + off.Z * sin, 0f, -off.X * sin + off.Z * cos);
                dmuP3LcBaits.Add((srcPos, tgt, Now.AddSeconds(12.1d + 0.2d * idx)));
                dmuP3LcBaits.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
            }
        }

        if (SbUltHas("KnockDown") && icon == 161u && Actors.GetValueOrDefault(target) is { } stTgt)
        {
            var isSupp = !FruIsDD(stTgt);
            dmuP3KnockDownWasSupport = isSupp;
            dmuP3KnockDownWasDd = !isSupp;
            ulong forbidden = 0;
            foreach (var (s, p) in SbExLivingParty(true))
                if (s is >= 0 and < 64 && (!FruIsDD(p) != isSupp))
                    forbidden |= 1UL << s;
            dmuP3KnockDownStacks.Add(new(stTgt, 6f, default, 4, 4, forbidden));
            DmuP3KnockDownActive = dmuP3KnockDownStacks.Count > 0;
        }
    }

    private void DmuP3BlackHoleUpdateSet()
    {
        dmuP3BhCurrentSet = DmuP3BlackHoleCasts switch
        {
            0 => [(DmuP3BhRole.Dps, 1)],
            1 => [(DmuP3BhRole.Dps, 1), (DmuP3BhRole.Support, 1)],
            3 => [(DmuP3BhRole.Dps, 1), (DmuP3BhRole.Support, 1), (DmuP3BhRole.Accretion, 1)],
            6 => [(DmuP3BhRole.Dps, 2), (DmuP3BhRole.Support, 1), (DmuP3BhRole.Accretion, 1)],
            9 => [(DmuP3BhRole.Dps, 2), (DmuP3BhRole.Support, 2), (DmuP3BhRole.Accretion, 1)],
            12 => [(DmuP3BhRole.Dps, 2), (DmuP3BhRole.Support, 2), (DmuP3BhRole.Accretion, 2)],
            15 => [(DmuP3BhRole.Dps, 3), (DmuP3BhRole.Support, 2), (DmuP3BhRole.Accretion, 2)],
            18 => [(DmuP3BhRole.Dps, 3), (DmuP3BhRole.Support, 3), (DmuP3BhRole.Accretion, 2)],
            21 => [(DmuP3BhRole.Dps, 3), (DmuP3BhRole.Support, 3)],
            23 => [(DmuP3BhRole.Support, 3)],
            _ => [],
        };
    }

    private bool StartDmuP3(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } spell) return false;
        switch (rule.Component)
        {
            case "AeroIIIAssault" when spell.ActionId == 50167u:
            case "BowelsOfAgony" when spell.ActionId == 47858u:
            case "ThunderIII" when spell.ActionId == 47890u:
            case "DamningEdict" when spell.ActionId == 47873u:
            case "LookUponMeAndDespairAOE" when spell.ActionId == 47854u:
            case "WhiteHole" when spell.ActionId == 48486u:
            case "EarthquakeRaidwide" when spell.ActionId == 50545u:
            case "P3BlizzardBaits" when spell.ActionId == 47885u:
                Casts.Add(EwExMakeCast(rule, actor, rule.Shape!, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "TheDecisiveBattle":
                if (spell.ActionId == 49890u) dmuP3DecisiveChaos = actor;
                else if (spell.ActionId == 49891u) dmuP3DecisiveExdeath = actor;
                return true;
            case "LongitudinalLatitudinalImplosion" when spell.ActionId is 47869u or 47870u:
            {
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var act = SbUltCastFinish(actor);
                float[] offsets = spell.ActionId == 47869u
                    ? [0f, MathF.PI, MathF.PI * 0.5f, -MathF.PI * 0.5f]
                    : [MathF.PI * 0.5f, -MathF.PI * 0.5f, 0f, MathF.PI];
                foreach (var off in offsets)
                    dmuP3ImplosionAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Cone40_90, spell.Location, rot + off, act));
                return true;
            }
            case "ThunderIIITB" when spell.ActionId == 47881u:
                dmuP3ThunderTbCaster = actor;
                return true;
            case "UmbraSmash" when spell.ActionId == 47872u:
                dmuP3UmbraCastStarted = true;
                return true;
            case "HeadTailWind" when spell.ActionId == 47891u:
                dmuP3WindWave = (actor.Actor.Position, SbUltCastFinish(actor), false);
                return true;
            case "SlapHappy" when spell.ActionId is 47846u or 47847u:
            {
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var (sin, cos) = MathF.SinCos(rot);
                var fwd = new Vector3(sin, 0f, cos);
                var side = spell.ActionId == 47846u ? new Vector3(-cos, 0f, sin) : new Vector3(cos, 0f, -sin);
                var side10 = side * 10f;
                var ortho10 = spell.ActionId == 47846u ? new Vector3(-side10.Z, 0f, side10.X) : new Vector3(side10.Z, 0f, -side10.X);
                dmuP3SlapAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle13, Center + side10 + ortho10, 0f, default));
                dmuP3SlapAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle13, Center + side10, 0f, default));
                dmuP3SlapAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle13, Center + side10 - ortho10, 0f, default));
                dmuP3SlapAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle6, Center, 0f, default));
                return true;
            }
            case "SlapHappyBaits" when spell.ActionId is 47846u or 47847u:
                dmuP3SlapBaits.Clear();
                if (spell.ActionId == 47847u)
                {
                    ulong tanks = 0, healers = 0, dds = 0;
                    foreach (var (s, p) in SbExLivingParty(true))
                    {
                        if (s is < 0 or >= 64) continue;
                        if (AlthykTank(p)) tanks |= 1UL << s;
                        else if (EwExHealer(p)) healers |= 1UL << s;
                        else dds |= 1UL << s;
                    }
                    var addedT = false;
                    var addedH = false;
                    var addedD = false;
                    foreach (var (_, p) in SbExLivingParty(false))
                    {
                        if (AlthykTank(p) && !addedT) { dmuP3SlapBaits.Add(new(p, 100f, default, 1, 8, ~tanks)); addedT = true; }
                        else if (EwExHealer(p) && !addedH) { dmuP3SlapBaits.Add(new(p, 100f, default, 1, 8, ~healers)); addedH = true; }
                        else if (FruIsDD(p) && !addedD) { dmuP3SlapBaits.Add(new(p, 100f, default, 1, 8, ~dds)); addedD = true; }
                    }
                }
                else if (Actors.GetValueOrDefault(actor.Actor.TargetId) is { } tgt)
                {
                    dmuP3SlapBaits.Add(new(tgt, 100f, default, 1, 8, 0UL));
                }
                return true;
            case "BlackHole" when spell.ActionId == 47867u:
                DmuP3BlackHoleUpdateSet();
                return true;
            case "P3Blizzard" when spell.ActionId == 47887u:
                dmuP3BlizzardBaitBoss = actor;
                return true;
            case "P3BlizzardMove" when spell.ActionId == 47889u:
            {
                var exp = SbUltCastFinish(actor);
                foreach (var (s, _) in SbExLivingParty(true))
                    if (s is >= 0 and < 64)
                        dmuP3BlizzardMoveStates[s] = exp;
                return true;
            }
            case "BigBang" when spell.ActionId == 47877u:
                dmuP3BigBangActive = true;
                return true;
            case "StompAMole" when spell.ActionId == 47855u:
            {
                ulong soakers = 0;
                foreach (var (s, p) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && ((dmuP3KnockDownWasSupport && FruIsDD(p)) || (dmuP3KnockDownWasDd && !FruIsDD(p))))
                        soakers |= 1UL << s;
                if (soakers != 0)
                {
                    var (sin, cos) = MathF.SinCos(actor.Actor.Rotation);
                    var orthoL = new Vector3(cos, 0f, -sin) * 10f;
                    dmuP3StompTowers.Add((new(actor.Actor.Position + orthoL, 5f, 2, 2, ~soakers, default), 0));
                    dmuP3StompTowers.Add((new(actor.Actor.Position - orthoL, 5f, 2, 2, ~soakers, default), 0));
                    dmuP3StompTowers.Add((new(actor.Actor.Position + orthoL, 5f, 2, 2, soakers, default), 1));
                    dmuP3StompTowers.Add((new(actor.Actor.Position - orthoL, 5f, 2, 2, soakers, default), 1));
                }
                return true;
            }
            case "P3Enrage" when spell.ActionId is 50718u or 50719u:
                DmuP3EnrageActive = true;
                return true;
            default:
                return false;
        }
    }

    private bool FinishDmuP3(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "AeroIIIAssault" when spell.ActionId == 50167u:
            case "BowelsOfAgony" when spell.ActionId == 47858u:
            case "ThunderIII" when spell.ActionId == 47890u:
            case "DamningEdict" when spell.ActionId == 47873u:
            case "LookUponMeAndDespairAOE" when spell.ActionId == 47854u:
            case "WhiteHole" when spell.ActionId == 48486u:
            case "EarthquakeRaidwide" when spell.ActionId == 50545u:
            case "P3BlizzardBaits" when spell.ActionId == 47885u:
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                return true;
            case "TheDecisiveBattle" when spell.ActionId is 49890u or 49891u:
                dmuP3DecisiveChaos = null;
                dmuP3DecisiveExdeath = null;
                return true;
            case "P3BlizzardMove" when spell.ActionId == 47889u:
                Array.Clear(dmuP3BlizzardMoveStates);
                ++DmuP3BlizzardMoveCasts;
                return true;
            case "P3Enrage" when spell.ActionId is 50718u or 50719u:
                DmuP3EnrageActive = false;
                return true;
            default:
                return false;
        }
    }

    private void ObserveDmuP3Effect(BozjaActor caster, uint action, ulong target, Vector3 position)
    {
        switch (action)
        {
            case 47861u when SbUltHas("WaterCrystal"):
            case 47860u when SbUltHas("FireCrystal"):
                ++DmuP3CrystalActiveCasts;
                break;
            case 47871u when SbUltHas("LongitudinalLatitudinalImplosion"):
                ++DmuP3ImplosionCasts;
                if (dmuP3ImplosionAoes.Count > 0) dmuP3ImplosionAoes.RemoveAt(0);
                break;
            case 47884u when SbUltHas("ThunderIIITB"):
                if (++DmuP3ThunderTbCasts >= 2) dmuP3ThunderTbCaster = null;
                break;
            case 47872u when SbUltHas("UmbraSmash"):
                ++DmuP3UmbraSmashCasts;
                break;
            case 47843u:
                if (SbUltHas("UltimaBlaster")) ++DmuP3UltimaBlasterCasts;
                if (SbUltHas("UltimaBlasterLimitCut"))
                {
                    if (dmuP3LcStartPos == default) dmuP3LcStartPos = caster.Actor.Position;
                    else if (dmuP3LcAngleRotate == 0f)
                    {
                        var d0 = dmuP3LcStartPos - Center;
                        var d1 = caster.Actor.Position - Center;
                        dmuP3LcAngleRotate = (-d0.Z * d1.X + d0.X * d1.Z) > 0f ? -45f * MathConstants.DegToRad : 45f * MathConstants.DegToRad;
                    }
                }
                break;
            case 47844u when SbUltHas("UltimaBlasterLimitCut"):
                ++DmuP3LimitCutCasts;
                if (dmuP3LcBaits.Count > 0) dmuP3LcBaits.RemoveAt(0);
                break;
            case 47891u when SbUltHas("HeadTailWind"):
                ++DmuP3HeadTailWindCasts;
                dmuP3WindWave.EventHappened = true;
                break;
            case 47864u when SbUltHas("Cyclone"):
                ++DmuP3CycloneCasts;
                break;
            case 47848u or 47849u when SbUltHas("SlapHappy"):
                ++DmuP3SlapHappyCasts;
                if (dmuP3SlapAoes.Count > 0) dmuP3SlapAoes.RemoveAt(0);
                break;
            case 47850u or 47851u when SbUltHas("SlapHappyBaits"):
                if (dmuP3SlapBaits.Count > 0) dmuP3SlapBaits.RemoveAt(0);
                break;
            case 47873u when SbUltHas("DamningEdict"):
                ++DmuP3DamningEdictCasts;
                break;
            case 47854u when SbUltHas("LookUponMeAndDespairAOE"):
                ++DmuP3LookUponCasts;
                break;
            case 48486u when SbUltHas("WhiteHole"):
                ++DmuP3WhiteHoleCasts;
                break;
            case 50545u when SbUltHas("EarthquakeRaidwide"):
                ++DmuP3EarthquakeCasts;
                break;
            case 47868u when SbUltHas("BlackHole"):
                ++DmuP3BlackHoleCasts;
                DmuP3BlackHoleUpdateSet();
                break;
            case 47885u:
                if (SbUltHas("P3BlizzardBaits")) ++DmuP3BlizzardBaitCasts;
                if (SbUltHas("P3Blizzard") && ++DmuP3BlizzardCasts >= 16) dmuP3BlizzardBaitBoss = null;
                break;
            case 47875u when SbUltHas("KnockDown") && dmuP3KnockDownStacks.Count > 0:
                dmuP3StackLocations.Add(dmuP3KnockDownStacks[0].Target.Actor.Position);
                dmuP3KnockDownStacks.RemoveAt(0);
                DmuP3KnockDownActive = dmuP3KnockDownStacks.Count > 0;
                break;
            case 47878u when SbUltHas("BigBang"):
                ++DmuP3BigBangCasts;
                if (dmuP3StackLocations.Count > 0) dmuP3StackLocations.RemoveAt(0);
                break;
            case 47856u when SbUltHas("StompAMole"):
                var wave = DmuP3StompCasts < 2 ? 0 : 1;
                dmuP3StompTowers.RemoveAll(t => t.Wave == wave && DistanceSquared(t.Tower.Position, caster.Actor.Position) <= 1f);
                ++DmuP3StompCasts;
                break;
        }
    }

    private List<EwExBait> DmuP3ThunderTbBaits()
    {
        var list = new List<EwExBait>(1);
        if (dmuP3ThunderTbCaster == null) return list;
        var tgt = SbExLivingParty(false).MinBy(x => DistanceSquared(x.Actor.Actor.Position, dmuP3ThunderTbCaster.Actor.Position)).Actor;
        if (tgt != null) list.Add(new(dmuP3ThunderTbCaster, tgt, DmuCatalog.Circle5, default));
        return list;
    }

    private List<EwExBait> DmuP3CrystalProximityBaits(BozjaRule rule)
    {
        var list = new List<EwExBait>(4);
        if (rule.Component == "WaterCrystal" && dmuP3CrystalNext == DmuP3Element.Water)
        {
            var wc = dmuP3Crystals.FirstOrDefault(c => c.Element == DmuP3Element.Water).Actor;
            if (wc == null) return list;
            var near = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, wc.Actor.Position)).Take(2);
            foreach (var (_, p) in near) list.Add(new(p, p, DmuCatalog.Circle5, default));
            foreach (var d in dmuP3CrystalDebuffs.Where(d => d.Sid == 1601u).Take(2))
                list.Add(new(d.Actor, d.Actor, DmuCatalog.Donut4_10, default));
        }
        else if (rule.Component == "FireCrystal" && dmuP3CrystalNext == DmuP3Element.Fire)
        {
            var fc = dmuP3Crystals.FirstOrDefault(c => c.Element == DmuP3Element.Fire).Actor;
            if (fc == null) return list;
            var near = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, fc.Actor.Position)).Take(2);
            foreach (var (_, p) in near) list.Add(new(p, p, DmuCatalog.Donut4_10, default));
            foreach (var d in dmuP3CrystalDebuffs.Where(d => d.Sid == 1600u).Take(2))
                list.Add(new(d.Actor, d.Actor, DmuCatalog.Circle5, default));
        }
        return list;
    }

    private List<EwExBait> DmuP3UmbraBaits()
    {
        var list = new List<EwExBait>(1);
        if (dmuP3Crystals.Count != 1 || dmuP3UmbraCastStarted || DmuChaosP3() is not { } chaos) return list;
        var far = SbExLivingParty(false).MaxBy(x => DistanceSquared(x.Actor.Actor.Position, chaos.Actor.Position)).Actor;
        if (far != null) list.Add(new(far, far, DmuCatalog.Circle15, default));
        return list;
    }

    private List<EwExBait> DmuP3LcBaits()
    {
        var list = new List<EwExBait>(dmuP3LcBaits.Count);
        foreach (var (srcPos, tgt, act) in dmuP3LcBaits)
            if (DmuBossP3() is { } boss)
            {
                var rot = MathF.Atan2(tgt.Actor.Position.X - srcPos.X, tgt.Actor.Position.Z - srcPos.Z);
                list.Add(new(boss, tgt, DmuCatalog.Rect100x6, act, CustomRotation: rot, Offset: srcPos - boss.Actor.Position));
            }
        return list;
    }

    private List<EwExStackEntry> DmuP3CycloneStacks()
    {
        var list = new List<EwExStackEntry>(4);
        foreach (var (s, p) in SbExLivingParty(true))
            if (s is >= 0 and < 8 && dmuP3WindDirections[s] is 1602u or 1603u)
                list.Add(new(p, 6f, default, 4, 8, 0UL));
        return list;
    }

    private List<EwExBait> DmuP3BlackHoleBaits()
    {
        var list = new List<EwExBait>(dmuP3BlackHoleTethers.Count);
        foreach (var (bh, tid) in dmuP3BlackHoleTethers)
            if (Actors.GetValueOrDefault(tid) is { } tgt)
                list.Add(new(bh, tgt, DmuCatalog.Rect125x6, default));
        return list;
    }

    private List<EwExBait> DmuP3BlizzardBaits()
    {
        var list = new List<EwExBait>(8);
        if (dmuP3BlizzardBaitBoss == null) return list;
        foreach (var (_, p) in SbExLivingParty(false))
            list.Add(new(dmuP3BlizzardBaitBoss, p, DmuCatalog.Circle6, default));
        return list;
    }

    private List<DtSavTower> DmuP3CurrentStompTowers()
    {
        var wave = DmuP3StompCasts < 2 ? 0 : 1;
        var list = new List<DtSavTower>(2);
        foreach (var (t, w) in dmuP3StompTowers)
            if (w == wave) list.Add(t);
        return list;
    }

    private float DmuP3WindKnockDistance(int slot, BozjaActor viewer, Vector3 source)
    {
        var dir = slot is >= 0 and < 8 ? dmuP3WindDirections[slot] : 0u;
        if (dir is not 1602u and not 1603u) return 20f;
        var toSource = source - viewer.Actor.Position;
        var len = MathF.Sqrt(toSource.X * toSource.X + toSource.Z * toSource.Z);
        if (len <= 0.0001f) return 20f;
        toSource /= len;
        var safeFacing = dir == 1602u ? -toSource : toSource;
        var (sin, cos) = MathF.SinCos(viewer.Actor.Rotation);
        var rel = safeFacing.X * sin + safeFacing.Z * cos;
        return rel > 0.7071067f ? 10f : rel < -0.7071068f ? 40f : 20f;
    }

    private IEnumerable<BozjaHint> DmuP3ProximityHints(BozjaActor viewer, List<EwExBait> baits)
    {
        foreach (var h in EwExBaitHints(viewer, baits, true, 0))
            yield return h.Text == "GTFO from baited aoe!" ? h with { Text = "GTFO from baited AOE!" } : h;
    }

    private IEnumerable<BozjaAoe> DmuP3Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "WaterCrystal" or "FireCrystal":
                foreach (var a in EwExBaitVisible(viewer, rule, DmuP3CrystalProximityBaits(rule), true)) yield return a;
                break;
            case "UmbraSmash":
                foreach (var a in EwExBaitVisible(viewer, rule, DmuP3UmbraBaits(), true)) yield return a;
                break;
            case "ThunderIIITB":
                foreach (var a in EwExBaitVisible(viewer, rule, DmuP3ThunderTbBaits(), true)) yield return a;
                break;
            case "UltimaBlasterLimitCut":
                foreach (var a in EwExBaitVisible(viewer, rule, DmuP3LcBaits(), false)) yield return a;
                break;
            case "BlackHole":
                foreach (var a in EwExBaitVisible(viewer, rule, DmuP3BlackHoleBaits(), false)) yield return a;
                break;
            case "ThunderIII":
            case "DamningEdict":
            case "LookUponMeAndDespairAOE":
            case "P3BlizzardBaits":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false);
                break;
            case "LongitudinalLatitudinalImplosion":
                foreach (var c in dmuP3ImplosionAoes.Take(2)) yield return new(c, false);
                break;
            case "SlapHappy":
                foreach (var c in dmuP3SlapAoes) yield return new(c, false);
                break;
            case "BlackHoleActors":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x4C38u && !a.Actor.Dead)
                        yield return new(EwExMakeCast(rule, a, DmuCatalog.Circle2, a.Actor.Position, 0f, default), false);
                break;
            case "BigBang" when dmuP3BigBangActive:
                foreach (var loc in dmuP3StackLocations)
                    yield return new(EwExMakeCast(rule, viewer, DmuCatalog.Circle6, loc, 0f, default), false);
                break;
            case "StompAMole":
                foreach (var aoe in DtSavTowerVisible(viewer, rule, DmuP3CurrentStompTowers())) yield return aoe;
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> DmuP3ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "WaterCrystal" or "FireCrystal":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP3CrystalProximityBaits(rule), true)) yield return (o.Cast, o.Safe, false);
                break;
            case "ThunderIIITB":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP3ThunderTbBaits(), true)) yield return (o.Cast, o.Safe, false);
                break;
            case "UmbraSmash":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP3UmbraBaits(), true)) yield return (o.Cast, o.Safe, false);
                break;
            case "UltimaBlasterLimitCut":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP3LcBaits(), false)) yield return (o.Cast, o.Safe, false);
                break;
            case "Cyclone":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, DmuP3CycloneStacks(), [])) yield return (o.Cast, o.Safe, false);
                break;
            case "BlackHole":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP3BlackHoleBaits(), false)) yield return (o.Cast, o.Safe, false);
                break;
            case "P3Blizzard":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP3BlizzardBaits(), true, onlyShowOutlines: true)) yield return (o.Cast, o.Safe, false);
                break;
            case "KnockDown":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dmuP3KnockDownStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "StompAMole":
                foreach (var (cast, safe) in DtSavTowerOutlines(viewer, rule, DmuP3CurrentStompTowers())) yield return (cast, safe, true);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> DmuP3ForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "TheDecisiveBattle" && dmuP3DecisiveChaos != null && dmuP3DecisiveExdeath != null)
        {
            foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, dmuP3DecisiveChaos.Actor.Position)).Take(4))
                yield return (dmuP3DecisiveChaos.Actor.Position, p.Actor.Position, false, false);
            foreach (var (_, p) in SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, dmuP3DecisiveExdeath.Actor.Position)).Take(4))
                yield return (dmuP3DecisiveExdeath.Actor.Position, p.Actor.Position, false, false);
        }
        else if (rule.Component == "BlackHole")
        {
            var slot = SbExSlot(viewer);
            for (var i = 0; i < dmuP3BlackHoleTethers.Count; ++i)
            {
                var (bh, tid) = dmuP3BlackHoleTethers[i];
                if (Actors.GetValueOrDefault(tid) is not { } tgt) continue;
                var assigned = slot is >= 0 and < 8 && i < dmuP3BhCurrentSet.Length
                    && dmuP3BhRoles[slot].Role == dmuP3BhCurrentSet[i].Role
                    && dmuP3BhRoles[slot].Order == dmuP3BhCurrentSet[i].Order;
                yield return (bh.Actor.Position, tgt.Actor.Position, assigned, false);
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> DmuP3Movements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "AeroIIIAssault")
        {
            foreach (var c in Casts.Where(c => c.Rule == rule))
                foreach (var m in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, null,
                    [(c.Origin, 15f, c.Activation, null, 0f, FruKbKind.AwayFromOrigin, false)]))
                    yield return (m.From, m.To, false);
        }
        else if (rule.Component == "HeadTailWind" && dmuP3WindWave.Origin != default)
        {
            var dist = DmuP3WindKnockDistance(SbExSlot(viewer), viewer, dmuP3WindWave.Origin);
            foreach (var m in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, null,
                [(dmuP3WindWave.Origin, dist, dmuP3WindWave.Activation, null, 0f, FruKbKind.AwayFromOrigin, false)]))
                yield return (m.From, m.To, false);
        }
    }

    private IEnumerable<BozjaHint> DmuP3Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AeroIIIAssault":
                foreach (var c in Casts.Where(c => c.Rule == rule))
                    foreach (var m in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, null,
                        [(c.Origin, 15f, c.Activation, null, 0f, FruKbKind.AwayFromOrigin, false)]))
                        if (DistanceSquared(m.To, Center) > 20f * 20f)
                        {
                            yield return new("About to be knocked into danger!");
                            yield break;
                        }
                break;
            case "HeadTailWind" when dmuP3WindWave.Origin != default:
            {
                var dist = DmuP3WindKnockDistance(SbExSlot(viewer), viewer, dmuP3WindWave.Origin);
                foreach (var m in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, null,
                    [(dmuP3WindWave.Origin, dist, dmuP3WindWave.Activation, null, 0f, FruKbKind.AwayFromOrigin, false)]))
                    if (DistanceSquared(m.To, Center) > 20f * 20f)
                    {
                        yield return new("About to be knocked into danger!");
                        yield break;
                    }
                break;
            }
            case "WaterCrystal" or "FireCrystal":
                foreach (var h in DmuP3ProximityHints(viewer, DmuP3CrystalProximityBaits(rule))) yield return h;
                break;
            case "UmbraSmash":
                foreach (var h in DmuP3ProximityHints(viewer, DmuP3UmbraBaits())) yield return h;
                break;
            case "ThunderIIITB":
                foreach (var h in EwExBaitHints(viewer, DmuP3ThunderTbBaits(), true, 0)) yield return h;
                break;
            case "UltimaBlasterLimitCut":
                foreach (var h in EwExBaitHints(viewer, DmuP3LcBaits(), false, 0)) yield return h;
                break;
            case "Cyclone":
                foreach (var h in EwExUniformStackSpreadHints(viewer, DmuP3CycloneStacks(), [])) yield return h;
                break;
            case "BlackHole":
                foreach (var h in EwExBaitHints(viewer, DmuP3BlackHoleBaits(), false, 0)) yield return h;
                break;
            case "P3Blizzard":
                foreach (var h in EwExBaitHints(viewer, DmuP3BlizzardBaits(), true, 0)) yield return h;
                break;
            case "KnockDown":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dmuP3KnockDownStacks, [])) yield return h;
                break;
            case "StompAMole":
                foreach (var h in DtSavTowerHints(viewer, DmuP3CurrentStompTowers())) yield return h;
                break;
        }
    }

    private IEnumerable<string> DmuP3GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BowelsOfAgony" or "WhiteHole" or "EarthquakeRaidwide" when Casts.Any(c => c.Rule == rule):
                yield return "Raidwide";
                break;
            case "WaterCrystal" or "FireCrystal":
                yield return $"Element: {dmuP3CrystalNext}";
                break;
        }
    }

    private IEnumerable<BozjaZone> DmuP3Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ThunderIII":
            case "DamningEdict":
            case "LookUponMeAndDespairAOE":
            case "P3BlizzardBaits":
            case "LongitudinalLatitudinalImplosion":
            case "SlapHappy":
            case "BlackHoleActors":
            case "BigBang":
                foreach (var aoe in DmuP3Visible(viewer, rule))
                    yield return new($"dmu/p3/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "ThunderIIITB":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP3ThunderTbBaits(), true)) yield return z;
                break;
            case "UltimaBlasterLimitCut":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP3LcBaits(), false)) yield return z;
                break;
            case "Cyclone":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, DmuP3CycloneStacks(), [])) yield return z;
                break;
            case "BlackHole":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP3BlackHoleBaits(), false)) yield return z;
                break;
            case "P3Blizzard":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP3BlizzardBaits(), true)) yield return z;
                break;
            case "KnockDown":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dmuP3KnockDownStacks, [])) yield return z;
                break;
            case "StompAMole":
                foreach (var z in DtSavTowerNavigation(viewer, rule, DmuP3CurrentStompTowers(), "dmu/p3/stomp")) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> DmuP3Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BowelsOfAgony" or "WhiteHole" or "EarthquakeRaidwide" when Casts.FirstOrDefault(c => c.Rule == rule) is { } rw:
                yield return new(PartyMask(_ => true), rw.Activation, "Raidwide");
                break;
            case "ThunderIIITB":
                foreach (var d in EwExBaitDamage(DmuP3ThunderTbBaits(), true, "Tankbuster")) yield return d;
                break;
            case "Cyclone":
                foreach (var d in EwExUniformStackSpreadDamage(DmuP3CycloneStacks(), [])) yield return d;
                break;
            case "KnockDown":
                foreach (var d in EwExUniformStackSpreadDamage(dmuP3KnockDownStacks, [])) yield return d;
                break;
            case "StompAMole":
                foreach (var d in DtSavTowerDamage(DmuP3CurrentStompTowers())) yield return d;
                break;
        }
    }

    private IEnumerable<(float Center, float HalfWidth, DateTime Activation)> DmuP3Directions(ReplayActorState viewer)
    {
        if (!SbUltHas("HeadTailWind") || dmuP3WindWave.Origin == default) yield break;
        var slot = Party.FirstOrDefault(p => p.EntityId == viewer.Id)?.Slot ?? -1;
        if (slot is < 0 or >= 8) yield break;
        var dir = dmuP3WindDirections[slot];
        if (dir is not 1602u and not 1603u) yield break;
        var delta = dir == 1602u ? viewer.Position - dmuP3WindWave.Origin : dmuP3WindWave.Origin - viewer.Position;
        yield return (MathF.Atan2(delta.X, delta.Z), 45f * MathConstants.DegToRad, dmuP3WindWave.Activation);
    }

    private (string Mode, DateTime Activation)? DmuP3SpecialMode(BozjaActor viewer)
    {
        if (!SbUltHas("P3BlizzardMove")) return null;
        var slot = SbExSlot(viewer);
        return slot is >= 0 and < 64 && dmuP3BlizzardMoveStates[slot] != default ? ("Freezing", dmuP3BlizzardMoveStates[slot]) : null;
    }
}
