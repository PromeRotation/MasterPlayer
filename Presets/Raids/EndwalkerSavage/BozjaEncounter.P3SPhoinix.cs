using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P3SHeatCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate P3SBrandCross = new DungeonCrossTemplate(40f, 5f);
    private static readonly GeometryTemplate P3SPlumeBig = new CircleTemplate(15f);
    private static readonly GeometryTemplate P3SPlumeSmall = new CircleTemplate(10f);
    private static readonly GeometryTemplate P3SFlamesCone = new FanTemplate(60f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P3STwisterVoid = new CircleTemplate(5f);
    private static readonly GeometryTemplate P3SSafeSpot = new CircleTemplate(1f);
    private static readonly GeometryTemplate P3SBirdDistCircle = new CircleTemplate(13f);
    private static readonly GeometryTemplate P3SDarkMinCircle = new CircleTemplate(11f);
    private static readonly GeometryTemplate P3SDarkMaxCircle = new CircleTemplate(13f);
    private static readonly GeometryTemplate P3SBrightCircle = new CircleTemplate(7f);
    private static readonly GeometryTemplate P3SAshStackCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate P3SAshSpreadCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate P3STrailCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate P3SStormsCone = new FanTemplate(50f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P3SStormsBeacon = new CircleTemplate(6f);
    private static readonly GeometryTemplate P3SFledglingTri = new LocalPolygonTemplate([new(0f, 0f), new(50f, 50f), new(-50f, 50f)]);

    // HeatOfCondemnation
    internal int p3sHeatNumCasts;
    private readonly List<(BozjaActor Player, BozjaActor Enemy)> p3sHeatTethers = [];
    private ulong p3sHeatTethered;
    private ulong p3sHeatInAoe;
    private DateTime p3sHeatActivation;

    // DevouringBrand / Fireplume / FlamesOfAsphodelos
    private (Vector3 Origin, DateTime Activation)? p3sDevouringBrand;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> p3sFireplumes = [];
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> p3sFlames = [];

    // DarkTwister / BurningTwister
    internal readonly List<(BozjaActor Source, Vector3 Origin, DateTime Activation)> p3sDarkTwisters = [];
    internal int p3sBurningTwisterNumCasts;

    // Ashplume (0=UnknownGlory, 1=Stack, 2=Spread, 3=Done)
    internal int p3sAshplumeState;

    // BirdDistance
    private uint p3sSmallBirdsAtRisk;
    private uint p3sLargeBirdsAtRisk;

    // BirdTether
    internal int p3sBirdFinishedChains;
    internal int p3sSunBirdFinishedTethers;
    private readonly (BozjaActor? P1, BozjaActor? P2, int Charges)[] p3sBirdChains = new (BozjaActor?, BozjaActor?, int)[4];
    private ulong p3sBirdPlayersInAoe;

    // DarkenedFire / BrightenedFire
    internal int p3sBrightNumCasts;
    private readonly int[] p3sBrightOrder = new int[8];

    // FledglingFlight
    internal bool p3sFledglingPlacementDone;
    internal bool p3sFledglingCastsDone;
    private readonly List<(BozjaActor Source, float Dir)> p3sFledglingSources = [];
    private readonly int[] p3sDeathTollStacks = new int[8];
    private readonly int[] p3sFledglingAoeCount = new int[8];

    // StormsOfAsphodelos
    private readonly List<BozjaActor> p3sStormTwisterTargets = [];
    private ulong p3sStormTetherTargets;
    private ulong p3sStormBossTargets;
    private ulong p3sStormCloseToTether;
    private ulong p3sStormHitMultiple;

    // SunshadowTether
    internal readonly HashSet<ulong> p3sSunshadowCharged = [];
    private ulong p3sSunshadowInAoe;

    // TrailOfCondemnation
    private bool p3sTrailCenter;
    internal bool p3sTrailDone;

    private void ClearP3S()
    {
        ClearP3SRule("HeatOfCondemnation");
        ClearP3SRule("DevouringBrand");
        ClearP3SRule("Fireplume");
        ClearP3SRule("FlamesOfAsphodelos");
        ClearP3SRule("DarkTwister");
        ClearP3SRule("BurningTwister");
        ClearP3SRule("Ashplume");
        ClearP3SRule("SmallBirdDistance");
        ClearP3SRule("LargeBirdDistance");
        ClearP3SRule("SunBirdLarge");
        ClearP3SRule("BirdTether");
        ClearP3SRule("BrightenedFire");
        ClearP3SRule("FledglingFlight");
        ClearP3SRule("StormsOfAsphodelos");
        ClearP3SRule("SunshadowTether");
        ClearP3SRule("TrailOfCondemnation");
    }

    private void ClearP3SRule(string name)
    {
        switch (name)
        {
            case "HeatOfCondemnation":
                p3sHeatNumCasts = 0;
                p3sHeatTethers.Clear();
                p3sHeatTethered = p3sHeatInAoe = 0ul;
                p3sHeatActivation = default;
                break;
            case "DevouringBrand":
                p3sDevouringBrand = null;
                break;
            case "Fireplume":
                p3sFireplumes.Clear();
                break;
            case "FlamesOfAsphodelos":
                p3sFlames.Clear();
                break;
            case "DarkTwister":
                p3sDarkTwisters.Clear();
                break;
            case "BurningTwister":
                p3sBurningTwisterNumCasts = 0;
                break;
            case "Ashplume":
                p3sAshplumeState = 0;
                break;
            case "SmallBirdDistance":
                p3sSmallBirdsAtRisk = 0u;
                break;
            case "LargeBirdDistance":
                p3sLargeBirdsAtRisk = 0u;
                break;
            case "SunBirdLarge":
                p3sSunBirdFinishedTethers = 0;
                break;
            case "BirdTether":
                p3sBirdFinishedChains = 0;
                Array.Clear(p3sBirdChains);
                p3sBirdPlayersInAoe = 0ul;
                break;
            case "BrightenedFire":
                p3sBrightNumCasts = 0;
                Array.Clear(p3sBrightOrder);
                break;
            case "FledglingFlight":
                p3sFledglingPlacementDone = p3sFledglingCastsDone = false;
                p3sFledglingSources.Clear();
                Array.Clear(p3sDeathTollStacks);
                Array.Clear(p3sFledglingAoeCount);
                break;
            case "StormsOfAsphodelos":
                p3sStormTwisterTargets.Clear();
                p3sStormTetherTargets = p3sStormBossTargets = p3sStormCloseToTether = p3sStormHitMultiple = 0ul;
                break;
            case "SunshadowTether":
                p3sSunshadowCharged.Clear();
                p3sSunshadowInAoe = 0ul;
                break;
            case "TrailOfCondemnation":
                p3sTrailCenter = p3sTrailDone = false;
                break;
        }
    }

    private void ReplayP3SRule(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Ashplume":
                p3sAshplumeState = Primary?.Cast?.ActionId switch
                {
                    26306u => 1,
                    26308u => 2,
                    26310u or 26314u => 0,
                    _ => 3,
                };
                break;
            case "TrailOfCondemnation":
                p3sTrailCenter = Primary?.Cast?.ActionId == 26363u;
                break;
        }
    }

    internal int P3SActiveSmallBirdsCount()
        => Actors.Values.Count(a => !a.Destroyed && a.Actor.Oid == 0x3541u && a.Actor.Targetable && !a.Actor.Dead);

    internal int P3SActiveLargeBirdsCount()
        => Actors.Values.Count(a => !a.Destroyed && a.Actor.Oid == 0x3543u && a.Actor.Targetable && !a.Actor.Dead);

    private IEnumerable<BozjaActor> P3SEnemies(uint oid)
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid).OrderBy(a => a.BirthOrder);

    private static bool P3SInCone(Vector3 p, Vector3 origin, float centerDirRad, float halfAngleRad)
    {
        var dx = p.X - origin.X;
        var dz = p.Z - origin.Z;
        var len = MathF.Sqrt(dx * dx + dz * dz);
        var (s, c) = EwExDir(centerDirRad);
        var nx = len > 0f ? dx / len : 0f;
        var nz = len > 0f ? dz / len : 0f;
        return nx * s + nz * c >= MathF.Cos(halfAngleRad);
    }

    private IEnumerable<BozjaActor> P3STwisterVoidzones()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EA1FAu && a.Actor.EventState != 7).OrderBy(a => a.BirthOrder);

    private void UpdateP3S()
    {
        if (EwSavHas("HeatOfCondemnation"))
        {
            p3sHeatInAoe = 0ul;
            if (p3sHeatTethers.Count > 0)
                foreach (var (slot, p) in SbExLivingParty())
                    if (slot is >= 0 and < 64)
                        for (var j = 0; j < p3sHeatTethers.Count; ++j)
                        {
                            var t = p3sHeatTethers[j];
                            if (!ReferenceEquals(t.Player, p) && SbExInCircle(p.Actor.Position, t.Player.Actor.Position, 6f))
                                p3sHeatInAoe |= 1UL << slot;
                        }
        }

        if (EwSavHas("SmallBirdDistance")) p3sSmallBirdsAtRisk = P3SComputeBirdsAtRisk(0x3541u);
        if (EwSavHas("LargeBirdDistance")) p3sLargeBirdsAtRisk = P3SComputeBirdsAtRisk(0x3543u);

        if (EwSavHas("SunBirdLarge") && EwSavHas("BirdTether"))
            p3sSunBirdFinishedTethers = p3sBirdFinishedChains;

        if (EwSavHas("BirdTether"))
        {
            p3sBirdPlayersInAoe = 0ul;
            var birds = P3SEnemies(0x3543u).ToArray();
            for (var i = 0; i < Math.Min(birds.Length, p3sBirdChains.Length); ++i)
            {
                if (p3sBirdChains[i].Charges == 2) continue;
                var bird = birds[i];
                if (p3sBirdChains[i].P1 == null && bird.ObservedTether.Target != 0)
                    p3sBirdChains[i].P1 = Actors.GetValueOrDefault(bird.ObservedTether.Target);
                if (p3sBirdChains[i].P2 == null && (p3sBirdChains[i].P1?.ObservedTether.Target ?? 0) != 0)
                    p3sBirdChains[i].P2 = Actors.GetValueOrDefault(p3sBirdChains[i].P1!.ObservedTether.Target);
                if (p3sBirdChains[i].Charges == 0 && p3sBirdChains[i].P1 != null && bird.ObservedTether.Target == 0)
                    p3sBirdChains[i].Charges = 1;
                if (p3sBirdChains[i].Charges == 1 && (p3sBirdChains[i].P1?.ObservedTether.Target ?? 0) == 0)
                {
                    p3sBirdChains[i].Charges = 2;
                    ++p3sBirdFinishedChains;
                    continue;
                }
                var nextTarget = p3sBirdChains[i].Charges > 0 ? p3sBirdChains[i].P2 : p3sBirdChains[i].P1;
                if (nextTarget != null && nextTarget.Actor.Position != bird.Actor.Position)
                {
                    var dx = nextTarget.Actor.Position.X - bird.Actor.Position.X;
                    var dz = nextTarget.Actor.Position.Z - bird.Actor.Position.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    foreach (var (j, player) in SbExLivingParty())
                        if (j is >= 0 and < 64 && !ReferenceEquals(player, nextTarget)
                            && SbExRectCheck(player.Actor.Position, bird.Actor.Position, dx / len, dz / len, len, 0f, 3f))
                            p3sBirdPlayersInAoe |= 1UL << j;
                }
            }
        }

        if (EwSavHas("FledglingFlight") && p3sFledglingSources.Count != 0)
        {
            foreach (var (i, player) in SbExLivingParty())
            {
                if (i is < 0 or >= 8) continue;
                p3sDeathTollStacks[i] = player.Statuses.OfType<ReplayStatus>().FirstOrDefault(s => s.Id == 2762u)?.Param ?? 0;
                p3sFledglingAoeCount[i] = p3sFledglingSources.Count(src => P3SInCone(player.Actor.Position, src.Source.Actor.Position, src.Dir, 45f * MathConstants.DegToRad));
            }
        }

        if (EwSavHas("StormsOfAsphodelos") && Primary != null)
        {
            p3sStormTwisterTargets.Clear();
            p3sStormTetherTargets = p3sStormBossTargets = p3sStormCloseToTether = p3sStormHitMultiple = 0ul;
            var aoes = new int[64];
            var livingAll = SbExLivingParty().ToArray();
            foreach (var (slot, player) in SbExLivingParty(true))
                if (slot is >= 0 and < 64 && player.ObservedTether.Target == Primary.Actor.Id)
                {
                    p3sStormTetherTargets |= 1UL << slot;
                    ++aoes[slot];
                    foreach (var (j, other) in livingAll)
                        if (j is >= 0 and < 64 && !ReferenceEquals(other, player) && SbExInCircle(other.Actor.Position, player.Actor.Position, 6f))
                        {
                            ++aoes[j];
                            p3sStormCloseToTether |= 1UL << j;
                        }
                }
            foreach (var (slot, player) in livingAll.OrderBy(x => DistanceSquared(x.Actor.Actor.Position, Primary.Actor.Position)).Take(3))
            {
                if (slot is < 0 or >= 64) continue;
                p3sStormBossTargets |= 1UL << slot;
                var ang = SbExAngleFromDirection(player.Actor.Position.X - Primary.Actor.Position.X, player.Actor.Position.Z - Primary.Actor.Position.Z);
                foreach (var (j, other) in livingAll)
                    if (j is >= 0 and < 64 && SbExConeCheck(other.Actor.Position, Primary.Actor.Position, 50f, ang, 30f * MathConstants.DegToRad))
                        ++aoes[j];
            }
            foreach (var twister in P3SEnemies(0x3547u))
            {
                var target = livingAll.OrderBy(x => DistanceSquared(x.Actor.Actor.Position, twister.Actor.Position)).Select(x => x.Actor).FirstOrDefault();
                if (target == null) continue;
                p3sStormTwisterTargets.Add(target);
                var ang = SbExAngleFromDirection(target.Actor.Position.X - twister.Actor.Position.X, target.Actor.Position.Z - twister.Actor.Position.Z);
                foreach (var (j, other) in livingAll)
                    if (j is >= 0 and < 64 && SbExConeCheck(other.Actor.Position, twister.Actor.Position, 50f, ang, 30f * MathConstants.DegToRad))
                        ++aoes[j];
            }
            for (var i = 0; i < 64; ++i)
                if (aoes[i] > 1) p3sStormHitMultiple |= 1UL << i;
        }

        if (EwSavHas("SunshadowTether"))
        {
            p3sSunshadowInAoe = 0ul;
            foreach (var bird in P3SActiveSunshadows())
            {
                var tid = P3SSunshadowTarget(bird);
                var target = tid != 0 ? Actors.GetValueOrDefault(tid) : null;
                if (target != null && target.Actor.Position != bird.Actor.Position)
                {
                    var dx = target.Actor.Position.X - bird.Actor.Position.X;
                    var dz = target.Actor.Position.Z - bird.Actor.Position.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    foreach (var (i, player) in SbExLivingParty())
                        if (i is >= 0 and < 64 && !ReferenceEquals(player, target)
                            && SbExRectCheck(player.Actor.Position, bird.Actor.Position, dx / len, dz / len, 50f, 0f, 3f))
                            p3sSunshadowInAoe |= 1UL << i;
                }
            }
        }
    }

    private uint P3SComputeBirdsAtRisk(uint oid)
    {
        uint mask = 0u;
        var birds = P3SEnemies(oid).ToArray();
        for (var i = 0; i < birds.Length; ++i)
            if (!birds[i].Actor.Dead && birds.Any(o => o.Actor.Dead && SbExInCircle(o.Actor.Position, birds[i].Actor.Position, 13f)))
                mask |= 1u << i;
        return mask;
    }

    private IEnumerable<BozjaActor> P3SActiveSunshadows()
        => P3SEnemies(0x3544u).Where(b => !p3sSunshadowCharged.Contains(b.Actor.Id));

    private static ulong P3SSunshadowTarget(BozjaActor bird)
        => bird.ObservedTether.Target != 0 ? bird.ObservedTether.Target : bird.Actor.TargetId;

    private void P3SMapEffect(byte index, uint state)
    {
        if (EwSavHas("DevouringBrand") && index == 0x00 && state == 0x00080004u)
            p3sDevouringBrand = null;
    }

    private void P3SIcon(BozjaActor actor, uint icon)
    {
        if (EwSavHas("BrightenedFire") && icon is >= 268u and <= 275u)
        {
            var slot = SbExSlot(actor);
            if (slot is >= 0 and < 8) p3sBrightOrder[slot] = (int)(icon - 267u);
        }
        if (EwSavHas("FledglingFlight") && icon is >= 296u and <= 299u && !p3sFledglingPlacementDone)
        {
            var dir = icon switch
            {
                296u => 90f * MathConstants.DegToRad,
                297u => 270f * MathConstants.DegToRad,
                298u => 0f,
                299u => 180f * MathConstants.DegToRad,
                _ => 0f,
            };
            p3sFledglingSources.Add((actor, dir));
        }
    }

    private void P3STether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        if (!EwSavHas("HeatOfCondemnation") || (onlyRule != null && onlyRule.Component != "HeatOfCondemnation") || tether.Id != 89u)
            return;
        var target = Actors.GetValueOrDefault(tether.Target);
        if (target == null) return;
        var partySet = SbExLivingParty(true).Select(x => x.Actor).ToHashSet();
        var (player, enemy) = partySet.Contains(source) ? (source, target) : (target, source);
        var slot = SbExSlot(player);
        if (!cancel)
        {
            p3sHeatTethers.Add((player, enemy));
            if (slot is >= 0 and < 64) p3sHeatTethered |= 1UL << slot;
            if (p3sHeatActivation == default) p3sHeatActivation = Now;
        }
        else
        {
            p3sHeatTethers.Remove((player, enemy));
            if (slot is >= 0 and < 64) p3sHeatTethered &= ~(1UL << slot);
        }
    }

    private bool StartP3S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "HeatOfCondemnation":
                return true;
            case "DevouringBrand":
                if (spell.ActionId == 28035u)
                    p3sDevouringBrand = (spell.Location, Activation(actor, 2.2d));
                return true;
            case "Fireplume":
                if (spell.ActionId is 26303u or 26311u)
                    p3sFireplumes.Add((P3SPlumeBig, spell.Location, Activation(actor)));
                else if (spell.ActionId is 26305u or 26315u && p3sFireplumes.Count == 0)
                {
                    var startDir = SbExAngleFromDirection(actor.Actor.Position.X - Center.X, actor.Actor.Position.Z - Center.Z);
                    for (var i = 0; i < 4; ++i)
                    {
                        var act = Activation(actor, i * 1d);
                        var (s, c) = EwExDir(startDir - i * 45f * MathConstants.DegToRad);
                        var dx = 15f * s;
                        var dz = 15f * c;
                        p3sFireplumes.Add((P3SPlumeSmall, new(Center.X + dx, 0f, Center.Z + dz), act));
                        p3sFireplumes.Add((P3SPlumeSmall, new(Center.X - dx, 0f, Center.Z - dz), act));
                    }
                    p3sFireplumes.Add((P3SPlumeSmall, Center, Activation(actor, 4d)));
                }
                return true;
            case "FlamesOfAsphodelos":
                if (spell.ActionId is 26354u or 26355u or 26356u)
                {
                    p3sFlames.Add((actor.Actor.Position, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                    if (p3sFlames.Count == 6)
                    {
                        var sorted = p3sFlames.ToArray();
                        SortActivations(sorted, 0, sorted.Length - 1, f => f.Activation);
                        p3sFlames.Clear();
                        p3sFlames.AddRange(sorted);
                    }
                }
                return true;
            case "DarkTwister":
                if (spell.ActionId == 26361u)
                    p3sDarkTwisters.Add((actor, spell.Location, Activation(actor)));
                return true;
            case "FledglingFlight":
                if (spell.ActionId == 26282u || spell.ActionId == 26342u)
                {
                    if (spell.ActionId == 26342u)
                    {
                        if (!p3sFledglingPlacementDone)
                        {
                            p3sFledglingPlacementDone = true;
                            p3sFledglingSources.Clear();
                        }
                        p3sFledglingSources.Add((actor, actor.Actor.Rotation));
                    }
                }
                return true;
        }
        return false;
    }

    private bool FinishP3S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Fireplume":
                if (p3sFireplumes.Count != 0 && spell.ActionId is 26303u or 26311u or 26305u or 26315u)
                    p3sFireplumes.RemoveAt(0);
                return true;
            case "FlamesOfAsphodelos":
                if (p3sFlames.Count != 0 && spell.ActionId is 26354u or 26355u or 26356u)
                    p3sFlames.RemoveAt(0);
                return true;
            case "DarkTwister":
                if (spell.ActionId == 26361u)
                {
                    var idx = p3sDarkTwisters.FindIndex(k => ReferenceEquals(k.Source, actor));
                    if (idx >= 0) p3sDarkTwisters.RemoveAt(idx);
                }
                return true;
            case "FledglingFlight":
                if (spell.ActionId == 26342u)
                {
                    p3sFledglingSources.RemoveAll(x => ReferenceEquals(x.Source, actor));
                    p3sFledglingCastsDone = p3sFledglingSources.Count == 0;
                }
                return true;
        }
        return false;
    }

    private void P3SEffect(BozjaActor caster, uint action)
    {
        if (action == 26369u && EwSavHas("HeatOfCondemnation"))
        {
            ++p3sHeatNumCasts;
            p3sHeatActivation = default;
        }
        if (EwSavHas("Ashplume"))
        {
            if (action == 26312u) p3sAshplumeState = 2;
            else if (action == 26316u) p3sAshplumeState = 1;
            else if (action is 26313u or 26317u or 26309u or 26307u) p3sAshplumeState = 3;
        }
        if (action == 26301u && EwSavHas("BrightenedFire"))
            ++p3sBrightNumCasts;
        if (action == 26348u && EwSavHas("SunshadowTether"))
            p3sSunshadowCharged.Add(caster.Actor.Id);
        if (action is 26366u or 26367u && EwSavHas("TrailOfCondemnation"))
            p3sTrailDone = true;
        if (action == 26362u && EwSavHas("BurningTwister"))
            ++p3sBurningTwisterNumCasts;
    }

    private IEnumerable<(Vector3 From, Vector3 To)> P3SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component != "DarkTwister" || p3sDarkTwisters.Count == 0) yield break;
        var from = viewer.Actor.Position;
        for (var i = 0; i < p3sDarkTwisters.Count; ++i)
        {
            var kb = p3sDarkTwisters[i];
            var dx = from.X - kb.Origin.X;
            var dz = from.Z - kb.Origin.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            if (len <= 0f) continue;
            var to = new Vector3(from.X + 17f * (dx / len), from.Y, from.Z + 17f * (dz / len));
            yield return (from, to);
            from = to;
        }
    }

    private bool P3SDarkTwisterDestUnsafe(Vector3 pos)
    {
        if (EwSavHas("TwisterVoidzone") && P3STwisterVoidzones().Any(z => SbExInCircle(pos, z.Actor.Position, 5f)))
            return true;
        if (EwSavHas("BurningTwister") && Casts.Any(c => c.Rule.Component == "BurningTwister" && c.Contains(pos)))
            return true;
        return !Arena.Contains(pos, 0f);
    }

    private IEnumerable<BozjaAoe> P3SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HeatOfCondemnation":
                for (var i = 0; i < p3sHeatTethers.Count; ++i)
                    if (!ReferenceEquals(p3sHeatTethers[i].Player, viewer))
                        yield return new(SbExMakeCast(rule, p3sHeatTethers[i].Enemy, P3SHeatCircle, p3sHeatTethers[i].Player.Actor.Position, 0f, p3sHeatActivation), false, false);
                yield break;
            case "DevouringBrand":
                if (p3sDevouringBrand is { } brand)
                    yield return new(SbExMakeCast(rule, Primary!, P3SBrandCross, brand.Origin, 0f, brand.Activation), false, true);
                yield break;
            case "Fireplume":
            {
                var count = p3sFireplumes.Count;
                var max = Math.Min(count, 8);
                for (var i = 0; i < max; ++i)
                {
                    var p = p3sFireplumes[i];
                    var risky = i < 2;
                    var danger = i < 2 && count > 2;
                    yield return new(SbExMakeCast(rule, Primary!, p.Shape, p.Origin, 0f, p.Activation), danger, risky);
                }
                yield break;
            }
            case "FlamesOfAsphodelos":
            {
                var count = p3sFlames.Count;
                var max = Math.Min(count, 4);
                var min = Math.Min(count, 2);
                for (var i = 0; i < max; ++i)
                {
                    var f = p3sFlames[i];
                    var risky = i < min;
                    var danger = risky && max > 2;
                    yield return new(SbExMakeCast(rule, Primary!, P3SFlamesCone, f.Origin, f.Rotation, f.Activation), danger, risky);
                }
                yield break;
            }
            case "TwisterVoidzone":
                foreach (var z in P3STwisterVoidzones())
                    yield return new(SbExMakeCast(rule, z, P3STwisterVoid, z.Actor.Position, z.Actor.Rotation, default), false, true);
                yield break;
            case "BirdTether":
                if (p3sBirdPlayersInAoe != default || true)
                {
                    var birds = P3SEnemies(0x3543u).ToArray();
                    for (var i = 0; i < Math.Min(birds.Length, p3sBirdChains.Length); ++i)
                    {
                        var (p1, p2, charges) = p3sBirdChains[i];
                        if (charges == 2) continue;
                        var nextTarget = charges > 0 ? p2 : p1;
                        if (nextTarget != null && !ReferenceEquals(nextTarget, viewer) && nextTarget.Actor.Position != birds[i].Actor.Position)
                        {
                            var dx = nextTarget.Actor.Position.X - birds[i].Actor.Position.X;
                            var dz = nextTarget.Actor.Position.Z - birds[i].Actor.Position.Z;
                            var len = MathF.Sqrt(dx * dx + dz * dz);
                            yield return new(SbExMakeCast(rule, birds[i], new RayRectangleTemplate(-3f, 3f, len), birds[i].Actor.Position, SbExAngleFromDirection(dx, dz), default), false, false);
                        }
                    }
                }
                yield break;
            case "FledglingFlight":
                foreach (var (src, dir) in p3sFledglingSources)
                    yield return new(SbExMakeCast(rule, src, P3SFledglingTri, src.Actor.Position, dir, default), false, false);
                yield break;
            case "StormsOfAsphodelos":
                if (Primary == null) yield break;
                foreach (var (i, player) in SbExLivingParty())
                {
                    if (i is >= 0 and < 64 && (p3sStormTetherTargets & (1UL << i)) != 0ul)
                        yield return new(SbExMakeCast(rule, player, P3SStormsBeacon, player.Actor.Position, 0f, default), false, false);
                    if (i is >= 0 and < 64 && (p3sStormBossTargets & (1UL << i)) != 0ul && player.Actor.Position != Primary.Actor.Position)
                        yield return new(SbExMakeCast(rule, Primary, P3SStormsCone, Primary.Actor.Position,
                            SbExAngleFromDirection(player.Actor.Position.X - Primary.Actor.Position.X, player.Actor.Position.Z - Primary.Actor.Position.Z), default), false, false);
                }
                foreach (var (twister, target) in P3SEnemies(0x3547u).Zip(p3sStormTwisterTargets))
                    yield return new(SbExMakeCast(rule, twister, P3SStormsCone, twister.Actor.Position,
                        SbExAngleFromDirection(target.Actor.Position.X - twister.Actor.Position.X, target.Actor.Position.Z - twister.Actor.Position.Z), default), false, false);
                yield break;
            case "SunshadowTether":
                foreach (var bird in P3SActiveSunshadows())
                {
                    var tid = P3SSunshadowTarget(bird);
                    var target = tid != 0 ? Actors.GetValueOrDefault(tid) : null;
                    if (target != null && !ReferenceEquals(target, viewer) && target.Actor.Position != bird.Actor.Position)
                        yield return new(SbExMakeCast(rule, bird, new RayRectangleTemplate(-3f, 3f, 50f), bird.Actor.Position,
                            SbExAngleFromDirection(target.Actor.Position.X - bird.Actor.Position.X, target.Actor.Position.Z - bird.Actor.Position.Z), default), false, false);
                }
                yield break;
        }
    }

    private Vector3? P3SFledglingPlacement(int slot, BozjaActor player)
    {
        if (p3sFledglingPlacementDone || slot is < 0 or >= 8) return null;
        foreach (var (src, rot) in p3sFledglingSources)
            if (ReferenceEquals(src, player))
            {
                var (s, c) = EwExDir(rot);
                var off = new Vector3(10f * s, 0f, 10f * c);
                return p3sDeathTollStacks[slot] > 0 ? Center - off : Center + off;
            }
        return null;
    }

    private IEnumerable<BozjaHint> P3SHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "HeatOfCondemnation":
                if (p3sHeatTethered == 0ul) yield break;
                if (EwExTank(viewer))
                {
                    if (slot < 0 || slot >= 64 || (p3sHeatTethered & (1UL << slot)) == 0ul)
                        yield return new("Grab the tether!", true);
                    else if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer)
                        && p3sHeatTethers.Any(t => !ReferenceEquals(t.Player, viewer) && SbExInCircle(x.Actor.Actor.Position, x.Actor.Actor.Position, 6f))))
                        yield return new("GTFO from raid!", true);
                }
                else
                {
                    if (slot is >= 0 and < 64 && (p3sHeatTethered & (1UL << slot)) != 0ul)
                        yield return new("Hit by tankbuster", true);
                    if (slot is >= 0 and < 64 && (p3sHeatInAoe & (1UL << slot)) != 0ul)
                        yield return new("GTFO from tankbuster!", true);
                }
                yield break;
            case "DarkTwister":
                foreach (var m in P3SMovements(viewer, rule))
                    if (P3SDarkTwisterDestUnsafe(m.To))
                    {
                        yield return new("About to be knocked into danger!", true);
                        break;
                    }
                yield break;
            case "Ashplume":
                if (p3sAshplumeState == 1)
                {
                    var num = 0;
                    var haveTank = EwExTank(viewer);
                    var haveHeal = EwExHealer(viewer);
                    foreach (var (_, p) in SbExLivingParty())
                        if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, viewer.Actor.Position, 8f))
                        {
                            ++num;
                            haveTank |= EwExTank(p);
                            haveHeal |= EwExHealer(p);
                        }
                    if (num != 3) yield return new("Stack in fours!", true);
                    else if (haveTank && haveHeal) yield return new("Incorrect stack!", true);
                }
                else if (p3sAshplumeState == 2 && SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 6f)))
                    yield return new("Spread!", true);
                yield break;
            case "SmallBirdDistance":
            case "LargeBirdDistance":
            {
                var oid = rule.Component == "SmallBirdDistance" ? 0x3541u : 0x3543u;
                var risk = rule.Component == "SmallBirdDistance" ? p3sSmallBirdsAtRisk : p3sLargeBirdsAtRisk;
                var birds = P3SEnemies(oid).ToArray();
                for (var i = 0; i < birds.Length; ++i)
                    if (!birds[i].Actor.Dead && birds[i].Actor.TargetId == viewer.Actor.Id && (risk & (1u << i)) != 0u)
                    {
                        yield return new("Drag bird away!", true);
                        yield break;
                    }
                yield break;
            }
            case "BirdTether":
                var large = P3SEnemies(0x3543u).ToArray();
                for (var i = 0; i < Math.Min(large.Length, p3sBirdChains.Length); ++i)
                {
                    var (p1, p2, charges) = p3sBirdChains[i];
                    if (charges == 2) continue;
                    var next = charges > 0 ? p2 : p1;
                    if (ReferenceEquals(viewer, next))
                    {
                        var src = charges > 0 ? p1 : large[i];
                        if (src?.ObservedTether.Id != 1u)
                            yield return new("Too close!", true);
                    }
                }
                if (slot is >= 0 and < 64 && (p3sBirdPlayersInAoe & (1UL << slot)) != 0ul)
                    yield return new("GTFO from charge zone!", true);
                yield break;
            case "BrightenedFire":
                if (slot is >= 0 and < 8 && p3sBrightOrder[slot] > EwSavCount("BrightenedFire"))
                {
                    if (!SbExInCircle(viewer.Actor.Position, Center, 5f))
                        yield return new($"Get to correct position {p3sBrightOrder[slot]}!", true);
                    if (P3SEnemies(0x3545u).Count(a => SbExInCircle(a.Actor.Position, viewer.Actor.Position, 7f)) < 2)
                        yield return new("Get closer to adds!", true);
                }
                yield break;
            case "DarkenedFire":
            {
                var tooClose = false;
                var inRange = 0;
                foreach (var (_, p) in SbExLivingParty())
                    if (!ReferenceEquals(p, viewer) && EwExSupport(p) == EwExSupport(viewer))
                    {
                        tooClose |= SbExInCircle(p.Actor.Position, viewer.Actor.Position, 11f);
                        if (SbExInCircle(p.Actor.Position, viewer.Actor.Position, 13f)) ++inRange;
                    }
                if (tooClose) yield return new("Too close to other players!", true);
                else if (inRange < 2) yield return new("Too far from other players!", true);
                yield break;
            }
            case "FledglingFlight":
                if (p3sFledglingSources.Count == 0 || slot is < 0 or >= 8) yield break;
                if (P3SFledglingPlacement(slot, viewer) is { } eyePos && !SbExInCircle(viewer.Actor.Position, eyePos, 5f))
                    yield return new("Get closer to eye placement position!", true);
                if (p3sFledglingAoeCount[slot] < p3sDeathTollStacks[slot])
                    yield return new($"Enter more aoes ({p3sFledglingAoeCount[slot]}/{p3sDeathTollStacks[slot]})!", true);
                else if (p3sFledglingAoeCount[slot] > p3sDeathTollStacks[slot])
                    yield return new($"GTFO from eyes ({p3sFledglingAoeCount[slot]}/{p3sDeathTollStacks[slot]})!", true);
                yield break;
            case "StormsOfAsphodelos":
                if (slot is < 0 or >= 64) yield break;
                var bit = 1UL << slot;
                if (EwExTank(viewer))
                {
                    if ((p3sStormTetherTargets & bit) == 0ul) yield return new("Intercept tether!", true);
                    if ((p3sStormHitMultiple & bit) != 0ul) yield return new("Press invul!", true);
                }
                else
                {
                    if ((p3sStormTetherTargets & bit) != 0ul) yield return new("Pass the tether!", true);
                    if ((p3sStormHitMultiple & bit) != 0ul) yield return new("GTFO from aoes!", true);
                }
                if ((p3sStormCloseToTether & bit) != 0ul) yield return new("GTFO from tether!", true);
                yield break;
            case "SunshadowTether":
                foreach (var bird in P3SActiveSunshadows())
                    if (P3SSunshadowTarget(bird) == viewer.Actor.Id && bird.ObservedTether.Id != 1u)
                        yield return new("Too close!", true);
                if (slot is >= 0 and < 64 && (p3sSunshadowInAoe & (1UL << slot)) != 0ul)
                    yield return new("GTFO from charge zone!", true);
                yield break;
            case "TrailOfCondemnation":
                if (Primary == null || Primary.Actor.Position == Center) yield break;
                if (p3sTrailCenter)
                {
                    if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 6f)))
                        yield return new("Spread!", true);
                }
                else
                {
                    var num = 0;
                    var good = false;
                    foreach (var (_, p) in SbExLivingParty())
                        if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, viewer.Actor.Position, 6f))
                        {
                            ++num;
                            good = EwExSupport(viewer) != EwExSupport(p);
                        }
                    if (num != 1) yield return new("Stack in pairs!", true);
                    else if (!good) yield return new("Incorrect pairing!", true);
                }
                yield break;
        }
    }

    private IEnumerable<string> P3SGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "Ashplume")
        {
            if (p3sAshplumeState == 1) yield return "Stack!";
            else if (p3sAshplumeState == 2) yield return "Spread!";
        }
    }

    private IEnumerable<BozjaZone> P3SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HeatOfCondemnation":
                for (var i = 0; i < p3sHeatTethers.Count; ++i)
                {
                    var t = p3sHeatTethers[i];
                    if (!ReferenceEquals(t.Player, viewer))
                        yield return new($"p3s/heat/{i}", rule.Component, p3sHeatActivation, P3SHeatCircle, t.Player.Actor.Position, 0f);
                    else if (EwExTank(t.Player))
                    {
                        var j = 0;
                        foreach (var (_, p) in SbExLivingParty())
                            if (!ReferenceEquals(p, t.Player))
                                yield return new($"p3s/heat/self/{i}/{j++}", rule.Component, p3sHeatActivation, P3SHeatCircle, p.Actor.Position, 0f);
                    }
                }
                yield break;
            case "DevouringBrand":
                if (p3sDevouringBrand is { } brand)
                    yield return new("p3s/brand", rule.Component, brand.Activation, P3SBrandCross, brand.Origin, 0f);
                yield break;
            case "Fireplume":
                for (var i = 0; i < Math.Min(p3sFireplumes.Count, 2); ++i)
                    yield return new($"p3s/plume/{i}", rule.Component, p3sFireplumes[i].Activation, p3sFireplumes[i].Shape, p3sFireplumes[i].Origin, 0f);
                yield break;
            case "FlamesOfAsphodelos":
                for (var i = 0; i < Math.Min(p3sFlames.Count, 2); ++i)
                    yield return new($"p3s/flames/{i}", rule.Component, p3sFlames[i].Activation, P3SFlamesCone, p3sFlames[i].Origin, p3sFlames[i].Rotation);
                yield break;
            case "TwisterVoidzone":
                foreach (var z in P3STwisterVoidzones())
                    yield return new($"p3s/void/{z.BirthOrder}", rule.Component, default, P3STwisterVoid, z.Actor.Position, 0f, Obstacle: true);
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P3SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HeatOfCondemnation":
                foreach (var t in p3sHeatTethers)
                    yield return (t.Enemy.Actor.Position, t.Player.Actor.Position, EwExTank(t.Player), false);
                yield break;
            case "BirdTether":
                var birds = P3SEnemies(0x3543u).ToArray();
                for (var i = 0; i < Math.Min(birds.Length, p3sBirdChains.Length); ++i)
                {
                    var (p1, p2, charges) = p3sBirdChains[i];
                    if (charges == 2) continue;
                    var bird = birds[i];
                    if (ReferenceEquals(p1, viewer) && charges == 0)
                    {
                        yield return (bird.Actor.Position, viewer.Actor.Position, bird.ObservedTether.Id == 1u, bird.ObservedTether.Id != 1u);
                        if (p2 != null)
                            yield return (viewer.Actor.Position, p2.Actor.Position, viewer.ObservedTether.Id == 1u, viewer.ObservedTether.Id != 1u);
                    }
                    else if (ReferenceEquals(p2, viewer) && p1 != null)
                    {
                        if (charges == 0)
                        {
                            yield return (bird.Actor.Position, p1.Actor.Position, bird.ObservedTether.Id == 1u, bird.ObservedTether.Id != 1u);
                            yield return (p1.Actor.Position, viewer.Actor.Position, p1.ObservedTether.Id == 1u, p1.ObservedTether.Id != 1u);
                        }
                        else
                        {
                            yield return (bird.Actor.Position, viewer.Actor.Position, p1.ObservedTether.Id == 1u, p1.ObservedTether.Id != 1u);
                        }
                    }
                }
                yield break;
            case "StormsOfAsphodelos":
                if (Primary == null) yield break;
                foreach (var (i, player) in SbExLivingParty())
                    if (i is >= 0 and < 64 && (p3sStormTetherTargets & (1UL << i)) != 0ul)
                        yield return (Primary.Actor.Position, player.Actor.Position, EwExTank(player), !EwExTank(player));
                yield break;
            case "SunshadowTether":
                if (P3SActiveSunshadows().FirstOrDefault(b => P3SSunshadowTarget(b) == viewer.Actor.Id) is { } myBird)
                    yield return (myBird.Actor.Position, viewer.Actor.Position, myBird.ObservedTether.Id == 1u, myBird.ObservedTether.Id != 1u);
                yield break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P3SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "HeatOfCondemnation":
                foreach (var t in p3sHeatTethers)
                    if (ReferenceEquals(t.Player, viewer))
                        yield return (SbExMakeCast(rule, viewer, P3SHeatCircle, viewer.Actor.Position, 0f, default), false, true);
                yield break;
            case "DarkTwister":
                if (p3sDarkTwisters.Count == 0) yield break;
                var origin = p3sDarkTwisters[0].Origin;
                foreach (var t in P3SEnemies(0x3547u))
                    if (t.Cast?.ActionId == 26362u)
                    {
                        var dx = t.Actor.Position.X - origin.X;
                        var dz = t.Actor.Position.Z - origin.Z;
                        var len = MathF.Sqrt(dx * dx + dz * dz);
                        if (len > 0f)
                            yield return (SbExMakeCast(rule, t, P3SSafeSpot, origin + new Vector3(dx, 0f, dz) / len * (len - 23f), 0f, default), true, false);
                    }
                yield break;
            case "Ashplume":
                if (p3sAshplumeState is 1 or 2)
                    yield return (SbExMakeCast(rule, viewer, p3sAshplumeState == 1 ? P3SAshStackCircle : P3SAshSpreadCircle, viewer.Actor.Position, 0f, default), false, true);
                yield break;
            case "SmallBirdDistance":
            case "LargeBirdDistance":
                var oid = rule.Component == "SmallBirdDistance" ? 0x3541u : 0x3543u;
                foreach (var b in P3SEnemies(oid))
                    if (b.Actor.Dead)
                        yield return (SbExMakeCast(rule, b, P3SBirdDistCircle, b.Actor.Position, 0f, default), false, true);
                yield break;
            case "BirdTether":
                var large = P3SEnemies(0x3543u).ToArray();
                for (var i = 0; i < Math.Min(large.Length, p3sBirdChains.Length); ++i)
                {
                    var (p1, p2, charges) = p3sBirdChains[i];
                    if (charges == 2) continue;
                    var bird = large[i];
                    if ((ReferenceEquals(p1, viewer) && charges == 0) || (ReferenceEquals(p2, viewer) && charges > 0))
                    {
                        if (bird.Actor.Position != Center)
                        {
                            var dx = Center.X - bird.Actor.Position.X;
                            var dz = Center.Z - bird.Actor.Position.Z;
                            var len = MathF.Sqrt(dx * dx + dz * dz);
                            yield return (SbExMakeCast(rule, bird, P3SSafeSpot, bird.Actor.Position + new Vector3(dx, 0f, dz) / len * 30f, 0f, default), true, false);
                        }
                    }
                    else if (ReferenceEquals(p2, viewer) && p1 != null && charges == 0)
                    {
                        yield return (SbExMakeCast(rule, bird, P3SSafeSpot, bird.Actor.Position, 0f, default), true, false);
                    }
                }
                yield break;
            case "BrightenedFire":
                if (slot is >= 0 and < 8 && p3sBrightOrder[slot] > EwSavCount("BrightenedFire"))
                {
                    yield return (SbExMakeCast(rule, viewer, P3SSafeSpot, Center, 0f, default), true, false);
                    yield return (SbExMakeCast(rule, viewer, P3SBrightCircle, viewer.Actor.Position, 0f, default), false, true);
                }
                yield break;
            case "DarkenedFire":
                yield return (SbExMakeCast(rule, viewer, P3SDarkMinCircle, viewer.Actor.Position, 0f, default), false, true);
                yield return (SbExMakeCast(rule, viewer, P3SDarkMaxCircle, viewer.Actor.Position, 0f, default), true, false);
                yield break;
            case "FledglingFlight":
                if (p3sFledglingSources.Count != 0 && P3SFledglingPlacement(slot, viewer) is { } pos)
                    yield return (SbExMakeCast(rule, viewer, P3SSafeSpot, pos, 0f, default), true, false);
                yield break;
            case "TrailOfCondemnation":
                yield return (SbExMakeCast(rule, viewer, P3STrailCircle, viewer.Actor.Position, 0f, default), false, true);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P3SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "HeatOfCondemnation":
                if (p3sHeatTethered == 0ul) yield break;
                foreach (var (i, p) in SbExLivingParty())
                    if (i is >= 0 and < 64)
                    {
                        if ((p3sHeatTethered & (1UL << i)) != 0ul) yield return (p, true, null);
                        else if (EwExTank(viewer) && (p3sHeatInAoe & (1UL << i)) != 0ul) yield return (p, false, null);
                    }
                yield break;
            case "Ashplume":
                if (p3sAshplumeState is 1 or 2)
                {
                    var r = p3sAshplumeState == 1 ? 8f : 6f;
                    foreach (var (_, p) in SbExLivingParty())
                        if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, viewer.Actor.Position, r))
                            yield return (p, false, null);
                }
                yield break;
            case "BirdTether":
                foreach (var (i, p) in SbExLivingParty())
                    if (i is >= 0 and < 64 && (p3sBirdPlayersInAoe & (1UL << i)) != 0ul)
                        yield return (p, false, null);
                yield break;
            case "DarkenedFire":
                foreach (var (_, p) in SbExLivingParty())
                    if (!ReferenceEquals(p, viewer) && EwExSupport(p) == EwExSupport(viewer) && SbExInCircle(p.Actor.Position, viewer.Actor.Position, 13f))
                        yield return (p, SbExInCircle(p.Actor.Position, viewer.Actor.Position, 11f), null);
                yield break;
            case "FledglingFlight":
                if (p3sFledglingSources.Count != 0)
                    foreach (var (i, p) in SbExLivingParty())
                        if (i is >= 0 and < 8 && p3sFledglingAoeCount[i] != p3sDeathTollStacks[i])
                            yield return (p, false, null);
                yield break;
            case "StormsOfAsphodelos":
                foreach (var (i, p) in SbExLivingParty())
                {
                    if (i is < 0 or >= 64) continue;
                    var b = 1UL << i;
                    if (((p3sStormTetherTargets | p3sStormBossTargets) & b) != 0ul || p3sStormTwisterTargets.Contains(p))
                        yield return (p, true, null);
                    else if (((p3sStormHitMultiple | p3sStormCloseToTether) & b) != 0ul)
                        yield return (p, false, null);
                }
                yield break;
            case "SunshadowTether":
                if (P3SActiveSunshadows().Any())
                    foreach (var (i, p) in SbExLivingParty())
                        if (i is >= 0 and < 64 && (p3sSunshadowInAoe & (1UL << i)) != 0ul)
                            yield return (p, false, null);
                yield break;
            case "TrailOfCondemnation":
                foreach (var (_, p) in SbExLivingParty())
                    if (!ReferenceEquals(p, viewer) && SbExInCircle(p.Actor.Position, viewer.Actor.Position, 6f))
                        yield return (p, false, null);
                yield break;
        }
    }
}
