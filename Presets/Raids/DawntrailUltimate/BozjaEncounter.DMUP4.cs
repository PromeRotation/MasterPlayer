using System.Numerics;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private sealed class DmuP4OrderSet(bool? tellingTruth, int set)
    {
        internal readonly bool? TellingTruth = tellingTruth;
        internal readonly int Set = set;
        internal readonly List<(uint Buff, DateTime ExpireAt)>[] PlayerBuffs =
            Enumerable.Range(0, 8).Select(_ => new List<(uint, DateTime)>()).ToArray();
    }

    // P4 state
    private readonly List<DmuP4OrderSet> dmuP4GrandCross = [];
    private bool dmuP4GcTruthCaught;
    private int dmuP4GcNumCasts;

    private readonly List<DmuP4OrderSet> dmuP4TsunamiInferno = [];
    private bool dmuP4TiTruthCaught;
    private int dmuP4TiNumCasts;

    private readonly List<(bool TellingTruth, bool IsThunder)> dmuP4KefkaOrder = [];

    private BozjaActor? dmuP4WhiteAntiLight;
    private BozjaActor? dmuP4BlackAntiLight;
    private bool? dmuP4AntiLightTruth;
    private uint? dmuP4AntiLightSpellId;
    private bool dmuP4AntiLightSwapped;

    private bool dmuP4TsunamiActive;

    private void ClearDmuP4State()
    {
        DmuP4GrandCrossCurrent = 0;
        DmuP4TsunamiInfernoCurrent = 0;
        DmuP4AntiLightCasts = 0;
        DmuP4AccelCasts = 0;
        DmuP4ForkedWaterCasts = 0;
        DmuP4ForkedWaterActive = true;
        DmuP4CursedShriekCasts = 0;
        DmuP4InfernoActive = false;
        DmuP4UltimaUpsurgeCasts = 0;
        DmuP4InfernoBaitsCasts = 0;
        DmuP4TsunamiBaitsCasts = 0;
        DmuP4LightningCasts = 0;

        dmuP4GrandCross.Clear();
        dmuP4GcTruthCaught = false;
        dmuP4GcNumCasts = 0;
        dmuP4TsunamiInferno.Clear();
        dmuP4TiTruthCaught = false;
        dmuP4TiNumCasts = 0;
        dmuP4KefkaOrder.Clear();
        dmuP4WhiteAntiLight = null;
        dmuP4BlackAntiLight = null;
        dmuP4AntiLightTruth = null;
        dmuP4AntiLightSpellId = null;
        dmuP4AntiLightSwapped = false;
        dmuP4TsunamiActive = false;
    }

    private bool ClearDmuP4Component(string name)
    {
        switch (name)
        {
            case "GrandCrossRaidwide" or "TsunamiRaidwide" or "InfernoRaidwide" or "EdgeOfDeath":
                return true;
            case "GrandCrossOrder":
                dmuP4GrandCross.Clear();
                dmuP4GcTruthCaught = false;
                dmuP4GcNumCasts = 0;
                DmuP4GrandCrossCurrent = 0;
                return true;
            case "TsunamiInfernoOrder":
                dmuP4TsunamiInferno.Clear();
                dmuP4TiTruthCaught = false;
                dmuP4TiNumCasts = 0;
                DmuP4TsunamiInfernoCurrent = 0;
                return true;
            case "KefkaOrder":
                dmuP4KefkaOrder.Clear();
                return true;
            case "AntiLight":
                dmuP4WhiteAntiLight = null;
                dmuP4BlackAntiLight = null;
                dmuP4AntiLightTruth = null;
                dmuP4AntiLightSpellId = null;
                dmuP4AntiLightSwapped = false;
                DmuP4AntiLightCasts = 0;
                return true;
            case "ForkedWater":
                DmuP4ForkedWaterCasts = 0;
                DmuP4ForkedWaterActive = true;
                return true;
            case "AccelerationBomb":
                DmuP4AccelCasts = 0;
                return true;
            case "CursedShriek":
                DmuP4CursedShriekCasts = 0;
                return true;
            case "Inferno":
                DmuP4InfernoActive = false;
                return true;
            case "InfernoBaits":
                DmuP4InfernoBaitsCasts = 0;
                return true;
            case "Tsunami":
                dmuP4TsunamiActive = false;
                return true;
            case "TsunamiBaits":
                DmuP4TsunamiBaitsCasts = 0;
                return true;
            case "UltimaUpsurge":
                DmuP4UltimaUpsurgeCasts = 0;
                return true;
            case "P4LightningSafeSpots":
                DmuP4LightningCasts = 0;
                dmuP1LightningAoes.Clear();
                dmuP1LightningQuestionMark = false;
                return true;
            default:
                return false;
        }
    }

    private static List<(int Slot, DateTime ExpireAt, bool? TellingTruth)> DmuP4GetNextBuffPlayers(
        List<DmuP4OrderSet> list, uint status, int count)
    {
        var result = new List<(int Slot, DateTime ExpireAt, bool? TellingTruth)>();
        foreach (var entry in list)
            for (var s = 0; s < entry.PlayerBuffs.Length; ++s)
                foreach (var b in entry.PlayerBuffs[s])
                    if (b.Buff == status)
                        result.Add((s, b.ExpireAt, entry.TellingTruth));
        return [.. result.OrderBy(x => x.ExpireAt).Take(count)];
    }

    private void ObserveDmuP4Status(BozjaActor actor, ReplayStatus status, bool gain)
    {
        var slot = SbExSlot(actor);
        if (SbUltHas("GrandCrossOrder"))
        {
            if (gain)
            {
                if (actor.Actor.Oid == 0x4C36u && status.Id == 2056u && status.Param is 0x461 or 0x462 && !dmuP4GcTruthCaught)
                {
                    dmuP4GrandCross.Add(new(status.Param == 0x462, dmuP4GcNumCasts++));
                    dmuP4GcTruthCaught = true;
                }
                if (slot is >= 0 and < 8 && status.Id is 1382u or 5464u or 454u or 4887u or 5541u or 4888u or 5542u
                    or 5544u or 5545u or 5546u or 5543u)
                {
                    var idx = dmuP4GrandCross.FindIndex(e => e.Set == dmuP4GcNumCasts - 1);
                    if (idx >= 0) dmuP4GrandCross[idx].PlayerBuffs[slot].Add((status.Id, status.ExpiresAt));
                }
            }
            else if (slot is >= 0 and < 8 && status.Id is 1382u or 5464u or 454u or 4887u or 5541u or 4888u or 5542u
                or 5544u or 5545u or 5546u or 5543u)
            {
                foreach (var entry in dmuP4GrandCross)
                    entry.PlayerBuffs[slot].RemoveAll(b => b.Buff == status.Id);
            }
        }

        if (SbUltHas("TsunamiInfernoOrder"))
        {
            if (gain)
            {
                if (actor.Actor.Oid == 0x4C33u && status.Id == 2056u && status.Param is 0x45F or 0x460 && !dmuP4TiTruthCaught)
                {
                    dmuP4TsunamiInferno.Add(new(status.Param == 0x460, dmuP4TiNumCasts++));
                    dmuP4TiTruthCaught = true;
                }
                if (slot is >= 0 and < 8 && status.Id is 5548u or 5547u)
                {
                    var idx = dmuP4TsunamiInferno.FindIndex(e => e.Set == dmuP4TiNumCasts - 1);
                    if (idx >= 0) dmuP4TsunamiInferno[idx].PlayerBuffs[slot].Add((status.Id, status.ExpiresAt));
                }
            }
            else if (slot is >= 0 and < 8 && status.Id is 5548u or 5547u)
            {
                foreach (var entry in dmuP4TsunamiInferno)
                    entry.PlayerBuffs[slot].RemoveAll(b => b.Buff == status.Id && b.ExpireAt == status.ExpiresAt);
            }
        }

        if (SbUltHas("AntiLight") && gain && status.Id == 2056u)
        {
            if (status.Param == 0x462) dmuP4AntiLightTruth = true;
            else if (status.Param == 0x461) dmuP4AntiLightTruth = false;
        }

        if (SbUltHas("AccelerationBomb") && !gain && status.Id == 5546u && slot is >= 0 and < 8)
            ++DmuP4AccelCasts;
    }

    private void ObserveDmuP4Icon(BozjaActor actor, uint icon)
    {
        if (!SbUltHas("KefkaOrder") || actor.Actor.Oid != 0x482Bu) return;
        switch (icon)
        {
            case 678u: dmuP4KefkaOrder.Add((true, true)); break;
            case 677u: dmuP4KefkaOrder.Add((false, true)); break;
            case 676u: dmuP4KefkaOrder.Add((true, false)); break;
            case 675u: dmuP4KefkaOrder.Add((false, false)); break;
        }
        if (SbUltHas("P4LightningSafeSpots"))
        {
            var lightning = dmuP4KefkaOrder.Where(e => e.IsThunder).ToList();
            if (lightning.Count == 2)
                dmuP1LightningQuestionMark = lightning[0].TellingTruth != lightning[1].TellingTruth;
        }
    }

    private bool StartDmuP4(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } spell) return false;
        switch (rule.Component)
        {
            case "GrandCrossRaidwide" when spell.ActionId == 47892u:
            case "TsunamiRaidwide" when spell.ActionId == 47905u:
            case "InfernoRaidwide" when spell.ActionId == 47904u:
            case "EdgeOfDeath" when spell.ActionId == 50070u:
            case "UltimaUpsurge" when spell.ActionId == 49738u:
                Casts.Add(EwExMakeCast(rule, actor, rule.Shape ?? DmuCatalog.Circle1, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "AntiLight":
                if (spell.ActionId == 50068u) dmuP4WhiteAntiLight = actor;
                else if (spell.ActionId == 50069u) dmuP4BlackAntiLight = actor;
                else if (spell.ActionId is 50066u or 50067u or 50081u or 50082u) dmuP4AntiLightSpellId = spell.ActionId;
                if (dmuP4WhiteAntiLight != null && dmuP4BlackAntiLight != null && !dmuP4AntiLightSwapped
                    && dmuP4AntiLightSpellId is 50066u or 50067u)
                {
                    (dmuP4WhiteAntiLight, dmuP4BlackAntiLight) = (dmuP4BlackAntiLight, dmuP4WhiteAntiLight);
                    dmuP4AntiLightSwapped = true;
                }
                return true;
            case "InfernoBaits":
                if (spell.ActionId == 47906u) Casts.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle6, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                else if (spell.ActionId == 47907u) Casts.Add(EwExMakeCast(rule, actor, DmuCatalog.Donut6_40, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "Inferno" when spell.ActionId is 47906u or 47907u:
                DmuP4InfernoActive = true;
                return true;
            case "TsunamiBaits":
                if (spell.ActionId == 47909u) Casts.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle6, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                else if (spell.ActionId == 47908u) Casts.Add(EwExMakeCast(rule, actor, DmuCatalog.Donut6_40, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "Tsunami" when spell.ActionId is 47909u or 47908u:
                dmuP4TsunamiActive = true;
                return true;
            case "P4LightningSafeSpots" when spell.ActionId is 47775u or 47776u or 47777u:
                dmuP1LightningAoes.Add((spell.ActionId, EwExMakeCast(rule, actor, DmuCatalog.Rect40x10,
                    spell.Location, spell.Rotation ?? actor.Actor.Rotation, default)));
                var lightning = dmuP4KefkaOrder.Where(e => e.IsThunder).ToList();
                if (lightning.Count == 2)
                    dmuP1LightningQuestionMark = lightning[0].TellingTruth != lightning[1].TellingTruth;
                return true;
            default:
                return false;
        }
    }

    private bool FinishDmuP4(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "GrandCrossRaidwide" when spell.ActionId == 47892u:
            case "TsunamiRaidwide" when spell.ActionId == 47905u:
            case "InfernoRaidwide" when spell.ActionId == 47904u:
            case "EdgeOfDeath" when spell.ActionId == 50070u:
            case "UltimaUpsurge" when spell.ActionId == 49738u:
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                return true;
            case "GrandCrossOrder" when spell.ActionId == 47892u:
                if (++DmuP4GrandCrossCurrent < 3) dmuP4GcTruthCaught = false;
                return true;
            case "TsunamiInfernoOrder" when spell.ActionId is 47904u or 47905u:
                dmuP4TiTruthCaught = false;
                ++DmuP4TsunamiInfernoCurrent;
                return true;
            case "AntiLight" when spell.ActionId is 50068u or 50069u or 50066u or 50067u or 50081u or 50082u or 50070u:
                if (spell.ActionId == 50068u) dmuP4WhiteAntiLight = null;
                else if (spell.ActionId == 50069u) dmuP4BlackAntiLight = null;
                ++DmuP4AntiLightCasts;
                return true;
            default:
                return false;
        }
    }

    private void ObserveDmuP4Effect(BozjaActor caster, uint action)
    {
        switch (action)
        {
            case 47896u or 47897u or 47898u or 47899u when SbUltHas("ForkedWater"):
                ++DmuP4ForkedWaterCasts;
                break;
            case 47894u or 47895u when SbUltHas("CursedShriek"):
                ++DmuP4CursedShriekCasts;
                break;
            case 49738u when SbUltHas("UltimaUpsurge"):
                ++DmuP4UltimaUpsurgeCasts;
                break;
            case 47906u or 47907u when SbUltHas("InfernoBaits"):
                Casts.RemoveAll(c => c.Rule.Component == "InfernoBaits" && ReferenceEquals(c.Source, caster));
                ++DmuP4InfernoBaitsCasts;
                break;
            case 47908u or 47909u when SbUltHas("TsunamiBaits"):
                Casts.RemoveAll(c => c.Rule.Component == "TsunamiBaits" && ReferenceEquals(c.Source, caster));
                ++DmuP4TsunamiBaitsCasts;
                break;
            case 47775u or 47776u or 47777u when SbUltHas("P4LightningSafeSpots"):
                ++DmuP4LightningCasts;
                dmuP1LightningAoes.Clear();
                break;
        }
    }

    private void DmuP4ForkedWaterBuild(List<EwExStackEntry> stacks, List<EwExSpreadEntry> spreads)
    {
        if (DmuP4ForkedWaterCasts >= 4) return;
        foreach (var (s, exp, truth) in DmuP4GetNextBuffPlayers(dmuP4GrandCross, 5545u, 2))
            if (Party.FirstOrDefault(p => p.Slot == s)?.EntityId is { } id && Actors.GetValueOrDefault(id) is { } p)
            {
                if (truth == true) stacks.Add(new(p, 8f, exp, 3, 3, 0UL));
                else if (truth == false) spreads.Add(new(p, 8f, exp));
            }
        foreach (var (s, exp, truth) in DmuP4GetNextBuffPlayers(dmuP4GrandCross, 5544u, 2))
            if (Party.FirstOrDefault(p => p.Slot == s)?.EntityId is { } id && Actors.GetValueOrDefault(id) is { } p)
            {
                if (truth == true) spreads.Add(new(p, 8f, exp));
                else if (truth == false) stacks.Add(new(p, 8f, exp, 3, 3, 0UL));
            }
    }

    private List<(int Slot, BozjaActor Player, DateTime ExpireAt, bool Inverted)> DmuP4ShriekEyes()
    {
        var list = new List<(int, BozjaActor, DateTime, bool)>(2);
        if (DmuP4CursedShriekCasts >= 2) return list;
        var players = DmuP4GetNextBuffPlayers(dmuP4GrandCross, 5543u, 2);
        if (players.Count != 2) return list;
        foreach (var (s, exp, truth) in players)
        {
            if ((exp - Now).TotalSeconds > 8.0d) continue;
            if (Party.FirstOrDefault(p => p.Slot == s)?.EntityId is { } id && Actors.GetValueOrDefault(id) is { } p)
                list.Add((s, p, exp, truth == false));
        }
        return list;
    }

    private List<EwExBait> DmuP4TiProximityBaits(bool inferno)
    {
        var list = new List<EwExBait>(8);
        if ((inferno && DmuP4InfernoActive) || (!inferno && dmuP4TsunamiActive)) return list;
        var sid = inferno ? 5547u : 5548u;
        foreach (var (s, exp, truth) in DmuP4GetNextBuffPlayers(dmuP4TsunamiInferno, sid, 8))
            if (Party.FirstOrDefault(p => p.Slot == s)?.EntityId is { } id && Actors.GetValueOrDefault(id) is { } p)
            {
                if (truth == true) list.Add(new(p, p, inferno ? DmuCatalog.Circle6 : DmuCatalog.Donut6_40, exp));
                else if (truth == false) list.Add(new(p, p, inferno ? DmuCatalog.Donut6_40 : DmuCatalog.Circle6, exp));
            }
        return list;
    }

    private IEnumerable<BozjaAoe> DmuP4Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "EdgeOfDeath":
            case "InfernoBaits":
            case "TsunamiBaits":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false);
                break;
            case "P4LightningSafeSpots":
                foreach (var (aid, c) in dmuP1LightningAoes)
                    if ((dmuP1LightningQuestionMark && aid == 47777u) || (!dmuP1LightningQuestionMark && aid is 47775u or 47776u))
                        yield return new(c, false);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> DmuP4ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "AntiLight" when dmuP4WhiteAntiLight != null && dmuP4BlackAntiLight != null && dmuP4AntiLightTruth != null && dmuP4AntiLightSpellId != null:
            {
                var slot = SbExSlot(viewer);
                if (slot is < 0 or >= 8) yield break;
                var entry = dmuP4GrandCross.FirstOrDefault(e => e.Set == 2);
                if (entry == null) yield break;
                var buffs = entry.PlayerBuffs[slot];
                var hasBd = buffs.Any(b => b.Buff is 1382u or 5464u);
                var hasAf = buffs.Any(b => b.Buff == 454u);
                if (!hasBd && !hasAf) yield break;
                var reqWhite = buffs.Any(b => b.Buff is 4888u or 5542u);
                var correct = hasBd ? (reqWhite ? dmuP4WhiteAntiLight : dmuP4BlackAntiLight)
                    : (reqWhite ? dmuP4BlackAntiLight : dmuP4WhiteAntiLight);
                var wrong = ReferenceEquals(correct, dmuP4WhiteAntiLight) ? dmuP4BlackAntiLight : dmuP4WhiteAntiLight;
                if (dmuP4AntiLightTruth == false) (correct, wrong) = (wrong, correct);
                yield return (EwExMakeCast(rule, correct, DmuCatalog.Rect47x21, correct.Actor.Position, correct.Actor.Rotation, default), true, false);
                yield return (EwExMakeCast(rule, wrong, DmuCatalog.Rect47x21, wrong.Actor.Position, wrong.Actor.Rotation, default), false, false);
                break;
            }
            case "ForkedWater":
            {
                var stacks = new List<EwExStackEntry>(2);
                var spreads = new List<EwExSpreadEntry>(2);
                DmuP4ForkedWaterBuild(stacks, spreads);
                if (DmuP4ForkedWaterActive)
                    foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, stacks, spreads))
                        yield return (o.Cast, o.Safe, false);
                var isSpread = spreads.Any(s => ReferenceEquals(s.Target, viewer));
                var supp = !FruIsDD(viewer);
                var pos = isSpread ? (supp ? new Vector3(88f, 0f, 100f) : new Vector3(112f, 0f, 100f))
                    : (supp ? new Vector3(100f, 0f, 88f) : new Vector3(100f, 0f, 112f));
                yield return (EwExMakeCast(rule, viewer, DmuCatalog.Circle1, pos, 0f, default), DmuP4ForkedWaterActive, false);
                break;
            }
            case "Inferno" when !DmuP4InfernoActive:
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP4TiProximityBaits(true), true, onlyShowOutlines: true))
                    yield return (o.Cast, o.Safe, false);
                yield return (EwExMakeCast(rule, viewer, DmuCatalog.Circle1, Center, 0f, default), true, false);
                break;
            case "Tsunami" when !dmuP4TsunamiActive:
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP4TiProximityBaits(false), true, onlyShowOutlines: true))
                    yield return (o.Cast, o.Safe, false);
                yield return (EwExMakeCast(rule, viewer, DmuCatalog.Circle1, Center, 0f, default), true, false);
                break;
        }
    }

    private IEnumerable<BozjaHint> DmuP4Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ForkedWater" when DmuP4ForkedWaterActive:
            {
                var stacks = new List<EwExStackEntry>(2);
                var spreads = new List<EwExSpreadEntry>(2);
                DmuP4ForkedWaterBuild(stacks, spreads);
                foreach (var h in EwExUniformStackSpreadHints(viewer, stacks, spreads)) yield return h;
                break;
            }
            case "CursedShriek" when DmuP4CursedShriekCasts < 2:
            {
                var players = DmuP4GetNextBuffPlayers(dmuP4GrandCross, 5543u, 2);
                var slot = SbExSlot(viewer);
                if (players.Count == 2 && players.Any(p => p.Slot == slot))
                    yield return new("You're Gaze");
                break;
            }
            case "Inferno" when !DmuP4InfernoActive:
                foreach (var h in DmuP3ProximityHints(viewer, DmuP4TiProximityBaits(true))) yield return h;
                break;
            case "Tsunami" when !dmuP4TsunamiActive:
                foreach (var h in DmuP3ProximityHints(viewer, DmuP4TiProximityBaits(false))) yield return h;
                break;
        }
    }

    private IEnumerable<string> DmuP4GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "GrandCrossRaidwide" or "TsunamiRaidwide" or "InfernoRaidwide" or "UltimaUpsurge"
                when Casts.Any(c => c.Rule == rule):
                yield return "Raidwide";
                break;
            case "CursedShriek":
            {
                var eyes = DmuP4ShriekEyes();
                if (eyes.Count > 0)
                    yield return eyes[0].Inverted ? "Look at gaze players" : "Look away from gaze players";
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> DmuP4Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "EdgeOfDeath":
            case "InfernoBaits":
            case "TsunamiBaits":
            case "P4LightningSafeSpots":
                foreach (var aoe in DmuP4Visible(viewer, rule))
                    yield return new($"dmu/p4/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "ForkedWater":
            {
                var stacks = new List<EwExStackEntry>(2);
                var spreads = new List<EwExSpreadEntry>(2);
                DmuP4ForkedWaterBuild(stacks, spreads);
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, stacks, spreads)) yield return z;
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> DmuP4Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "GrandCrossRaidwide" or "TsunamiRaidwide" or "InfernoRaidwide" or "UltimaUpsurge"
                when Casts.FirstOrDefault(c => c.Rule == rule) is { } rw:
                yield return new(PartyMask(_ => true), rw.Activation, "Raidwide");
                break;
            case "ForkedWater":
            {
                var stacks = new List<EwExStackEntry>(2);
                var spreads = new List<EwExSpreadEntry>(2);
                DmuP4ForkedWaterBuild(stacks, spreads);
                foreach (var d in EwExUniformStackSpreadDamage(stacks, spreads)) yield return d;
                break;
            }
        }
    }

    private IEnumerable<(float Center, float HalfWidth, DateTime Activation)> DmuP4Directions(ReplayActorState viewer)
    {
        if (!SbUltHas("CursedShriek")) yield break;
        foreach (var (_, p, exp, inverted) in DmuP4ShriekEyes())
        {
            if (p.Actor.Id == viewer.Id) continue;
            var delta = inverted ? viewer.Position - p.Actor.Position : p.Actor.Position - viewer.Position;
            yield return (MathF.Atan2(delta.X, delta.Z), (inverted ? 135f : 45f) * MathConstants.DegToRad, exp);
        }
    }

    private (string Mode, DateTime Activation)? DmuP4SpecialMode(BozjaActor viewer)
    {
        if (!SbUltHas("AccelerationBomb")) return null;
        var slot = SbExSlot(viewer);
        if (slot is < 0 or >= 8) return null;
        foreach (var (s, exp, truth) in DmuP4GetNextBuffPlayers(dmuP4GrandCross, 5546u, 4))
            if (s == slot && (exp - Now).TotalSeconds <= 7.0d)
                return truth == true ? ("Pyretic", exp) : truth == false ? ("Freezing", exp) : null;
        return null;
    }
}
