using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAllianceStandard => IsVampNormal || IsSugarNormal || IsDaringNormal || IsBlackCatNormal || IsTyrantNormal || IsLindwurmNormal || IsBruteNormal || IsLakshmiExtreme || IsHowlingNormal || IsBomberNormal || IsInfernalShadow || IsDancingNormal || IsHoneyNormal || IsZeless || IsGladiator || IsSilkie || IsGeryon || IsRokkonMoko || IsRokkonShishio || IsRokkonGorai || IsRokkonYozakura || IsMerchantsTale || IsAd01MerchantsTale || IsForkedNormalSword || IsForkedNormalAevis || IsForkedNormalNecrophobia || IsForkedMagicExtreme || IsSlice || IsEnenra || IsThorneKnight || IsAlZahbi || IsAwaern || IsShantoto || IsAlexanderA32 || IsPromathia || IsShinryuParadox || IsUltimaOmega || IsKamlanaut || IsFaithboundKirin || IsEaldnarche || IsPrishe || IsFafnir || IsArkAngels || IsShadowLord || CriterionTrashCatalog.Definitions.Concat(AllianceStandardCatalog.Definitions).Concat(AllianceKnockbackCatalog.Definitions).Concat(RidoranaCatalog.Definitions)
        .Any(d => d.Key == Definition.Key);
    internal bool IsLions => Definition.Key == "A10Lions";
    internal bool IsAllianceNox => Definition.Key is "A34Scathach" or "A36DiabolosHollow";
    internal bool IsIrminsul => Definition.PrimaryOid == 0x13F1 && Definition.Territory == 508;
    internal bool IsAllianceTrash => IsAllianceFinish || IsDrsPart1 || IsDrsPart2 || IsStormbloodExtreme || IsEndwalkerExtreme || IsAlthyk || IsNophica || IsThaliak || IsHalone || IsMenphina || IsNaldthal || IsRhalgrDestroyer || IsAzeyma || IsByregot || IsFalseIdol || IsMateus || IsUltimaAlliance || IsMustadio || IsAgrias || IsThunderGod || IsXun || IsKnave || IsCompound || IsHeavyFlight || IsSuperiorFlight || IsAegis || IsEngels || IsAllianceNox || IsDeathgaze || IsArachne || IsIrminsul || IsOzma || IsAllianceStandard || IsLightArtillery || IsHeavyArtillery || IsRhalgr || IsLions || Definition.Territory is 1248 or 1178 or 1304
        && AllianceTrashCatalog.Definitions.Any(d => d.Key == Definition.Key);
    internal bool UsesRawNpcClock => IsForkedBlood || IsDawntrailSavage || IsDawntrailChaotic || IsStormbloodUltimate || IsC01Ass || IsC02Amr || IsC03Aai || IsC01Amt || IsCriterionAloaloFront || IsCriterionAloalo || IsBaldesion || IsAllianceTrash || IsDawntrailQuest || IsCrescentCE || IsEndwalkerMsqSolo || IsQuestBossWave1 || IsQuestBossWave2A || IsQuestBossWave2B || IsQuestBossWave2C;
    internal BozjaActor? AllianceLioness { get; private set; }
    internal BozjaDelubrumTimeline? LionsTimeline { get; private set; }
    private DateTime AllianceRaidwideActivation(BozjaActor actor, double extra = 0)
    {
        if (actor.RawCast is not { } raw) return default;
        return Now.AddSeconds(BurnRawTotal(raw) + .3f - actor.RawElapsed + extra);
    }
    internal int AlliancePhase { get; private set; }
    private IEnumerable<BozjaActor> AllianceEnemies(IEnumerable<uint> oids)
        => Actors.Values.Where(a => oids.Contains(a.Actor.Oid));
    private bool AllianceAllDead(IEnumerable<uint> oids)
        => AllianceEnemies(oids).All(a => a.Destroyed || a.Actor.Dead);
    private bool AlliancePullReady => IsForkedNormalAevis ? ForkedNormalAevisPull : IsForkedAevis ? ForkedAevisPull : IsSlice ? true : IsCriterionTrash
        ? AllianceEnemies(CriterionTrashCatalog.Trash(Definition.Key)).Any(a => a.Actor.InCombat)
        : IsHeavyArtillery
        ? Actors.Values.Any(a => a.Actor.Oid == 0x2E85 && a.Actor.Targetable || a.Actor.Oid == 0x2E83 && a.Actor.InCombat)
        : Definition.Key == "A10Despot"
        ? AllianceEnemies(AllianceTrashCatalog.Trash(Definition.Key)).Any(a => a.Actor.InCombat)
        : IsAlZahbi ? Primary is { Actor.InCombat: true }
        : Primary is { Actor.Targetable: true, Actor.InCombat: true };
    private IEnumerable<BozjaRule> AllianceRules => IsFalseIdol ? FalseIdolRules : IsCompound ? CompoundRules : Definition.Key == "A30Trash1"
        ? Definition.Rules.Where(r => (r.Component == "WaterIII") == (AlliancePhase == 0)) : Definition.Rules;

    private void UpdateAllianceTrash()
    {
        if (!IsAllianceTrash || !Active) return;
        if (IsAllianceFinish) { UpdateAllianceFinish(); return; }
        if (IsDrsPart1) { UpdateDrsPart1(); return; }
        if (IsDrsPart2) { UpdateDrsPart2(); return; }
        if (IsStormbloodExtreme) { UpdateStormbloodExtreme(); return; }
        if (IsEndwalkerExtreme) { UpdateEndwalkerExtreme(); return; }
        if (IsForkedNormalSword) { UpdateForkedSword(); return; }
        if (IsFalseIdol) { UpdateFalseIdol(); return; }
        if (IsCompound) { UpdateCompoundPhase(); return; }
        if (IsRhalgr) { UpdateRhalgr(); return; }
        if (IsByregot) { UpdateByregot(); return; }
        if (IsNaldthal) { UpdateNaldthal(); return; }
        if (IsMenphina) { UpdateMenphina(); return; }
        if (IsHalone) { UpdateHalone(); return; }
        if (IsThaliak) { UpdateThaliak(); return; }
        if (IsAlthyk) { UpdateAlthyk(); return; }
        if (IsNophica) { UpdateNophica(); return; }
        if (IsAzeyma) { UpdateAzeyma(); return; }
        if (IsRhalgrDestroyer) { UpdateDestroyer(); return; }
        UpdateCriterionRokkon();
        if (Definition.Key == "A30Trash1" && AlliancePhase == 0 && AllianceAllDead([0x4010]))
        {
            AlliancePhase = 1;
            Casts.Clear();
            interruptHints.Clear();
            // New phase components replay current casts in component order.
            foreach (var rule in AllianceRules)
                foreach (var actor in Actors.Values)
                    if (actor.Cast != null) Start(actor, rule);
        }
        var complete = Definition.Key switch
        {
            _ when IsSlice => Primary is { } slice && (slice.Destroyed || slice.Actor.Dead)
                || Actors.GetValueOrDefault(Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0) is { } participant
                && !Arena.Contains(participant.Actor.Position, 0),
            _ when IsCriterionTrash => AllianceAllDead(CriterionTrashCatalog.Trash(Definition.Key)),
            "A24Ozma" => OzmaComplete(),
            "A34XunZiMengZi" => Primary is { } xun && (xun.Destroyed || xun.Actor.Dead)
                && (XunMengZi == null || XunMengZi.Destroyed || XunMengZi.Actor.Dead),
            "A22SuperiorFlightUnits" => SuperiorComplete(),
            _ when IsMateus || IsUltimaAlliance || IsMustadio || IsAgrias || IsThunderGod || IsKnave || IsHeavyFlight || IsAegis || IsIrminsul || IsArachne || IsDeathgaze || IsAllianceNox || IsEngels => Primary is { } tree && PrimaryPhaseComplete(tree),
            "A30Trash" when IsAllianceStandard => AllianceEnemies([0x3193, 0x3194]).All(a => a.Destroyed),
            "A31AlZahbi" => AllianceAllDead(AlZahbiCatalog.EnemyOids),
            _ when IsDaringNormal => Primary is { } red && (red.Actor.Dead || red.Destroyed) && (daringDeepBlue == null || daringDeepBlue.Actor.Dead || daringDeepBlue.Destroyed),
            _ when IsShinryuParadox => ShinryuCombatCompleted(),
            _ when IsArkAngels => ArkAngelsCompleted(),
            _ when IsAllianceStandard => Primary is { } standard && PrimaryPhaseComplete(standard),
            "A20LightArtilleryUnit" => LightSelfDestructCount == 3 || AllianceEnemies([0x2EE4]).All(a => a.Destroyed),
            "A20HeavyArtilleryUnit" => HeavyComplete(),
            "A10Lions" => Primary is { } lion && (lion.Destroyed || lion.Actor.Dead)
                && (AllianceLioness == null || AllianceLioness.Destroyed || AllianceLioness.Actor.Dead),
            "A20Kraken" => AllianceEnemies([0x4885, 0x4888, 0x488A, 0x4887, 0x4886, 0x4889]).All(a => a.Destroyed)
                && AllianceAllDead([0x488B, 0x488D, 0x488C]),
            "A30Trash1" => AlliancePhase == 1 && AllianceAllDead(AllianceTrashCatalog.Trash(Definition.Key))
                && !AllianceEnemies([0x4010]).Any(),
            "A30Trash2Pack1" => Primary is { } primary && (primary.Destroyed || primary.Actor.Dead)
                && AllianceAllDead([0x4014]),
            _ => AllianceAllDead(AllianceTrashCatalog.Trash(Definition.Key)),
        };
        if (!complete)
        {
            // UpdateModule runs only after the state machine's completion check.
            // Keep the first original Actor even if it is later destroyed.
            if (IsLions) AllianceLioness ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x38DB);
            if (IsSuperiorFlight) UpdateSuperiorFlight();
            UpdateCriterionRokkonActors();
            UpdateAlZahbi();
            UpdateEnenra();
            UpdateYozakura();
            UpdateGorai();
            UpdateShishio();
            UpdateMoko();
            UpdateGeryon();
            UpdateSilkie();
            UpdateGladiator();
            UpdateZeless();
            UpdateMerchants();
            UpdateAd01Pari();
            UpdateAd01Darya();
            UpdateAd01Sword();
            UpdatePrishe();
            UpdateFafnir();
            UpdateArkAngels();
            UpdateShadowLord();
            UpdateHoneyNormal();
            UpdateVampNormal();
            UpdateSugarNormal();
            UpdateDaringNormal();
            UpdateBlackCatNormal();
            UpdateTyrantNormal();
            UpdateLindwurmNormal();
            UpdateAlexanderA32();
            UpdatePromathia();
            UpdateShinryu();
            UpdateUltimaOmega();
            UpdateKamlanaut();
            UpdateFaithboundKirin();
            UpdateEaldnarche();
            UpdateDancingNormal();
            UpdateInfernalShadow();
            UpdateBruteNormal();
            UpdateBomberNormal();
            UpdateForkedMagicExtreme();
            UpdateForkedNormal();
            UpdateForkedNormalAevis();
            return;
        }
        Active = false;
        Completed = true;
        LionsTimeline?.Stop();
        CriterionRokkonTimeline?.Stop();
        HeavyEnergy.Clear();
        if (IsXun) ClearXunLasers();
        Casts.Clear();
        Eyes.Clear();
    }

    private bool StartAllianceTrash(BozjaActor actor, BozjaRule rule)
    {
        if (IsForkedNormalSword) return true;
        if (StartForkedNormalAevis(actor, rule)) return true;
        if (StartForkedNormal(actor, rule)) return true;
        if (StartForkedMagicExtreme(actor, rule)) return true;
        if (StartSlice(actor, rule)) return true;
        if (IsThorneKnight && rule.Component == "SpringToLife") return true;
        if (StartMerchants(actor, rule)) return true;
        if (StartZeless(actor, rule)) return true;
        if (StartGladiator(actor, rule)) return true;
        if (StartSilkie(actor, rule)) return true;
        if (StartGeryon(actor, rule)) return true;
        if (StartMoko(actor, rule)) return true;
        if (StartShishio(actor, rule)) return true;
        if (StartGorai(actor, rule)) return true;
        if (StartYozakura(actor, rule)) return true;
        if (StartEnenra(actor, rule)) return true;
        if (StartAlZahbi(actor, rule)) return true;
        if (IsEngels && rule.Kind == BozjaRuleKind.EngelsArena)
        {
            Casts.RemoveAll(c => c.Rule == rule);
            Casts.Add(new(++serial, rule, actor, EngelsCatalog.TransitionSpot, 0, default));
            return true;
        }
        if (IsLightArtillery && rule.Kind is BozjaRuleKind.Artillery or BozjaRuleKind.CastCounter) return true;
        if (IsHeavyArtillery && rule.Kind == BozjaRuleKind.Artillery) return true;
        if (IsLions && rule.Component is "SlashAndBurn" or "RoaringBlaze")
        {
            var spell = actor.Cast!;
            var shape = rule.Shape;
            if (rule.Component == "SlashAndBurn")
                shape = spell.ActionId is 29138 or 29142 or 29377 ? new DonutTemplate(6, 30) : new CircleTemplate(14);
            Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? 0, Activation(actor))
                { ShapeOverride = shape, Action = spell.ActionId });
            var sorted = Casts.Where(c => c.Rule == rule).ToArray();
            SortActivations(sorted, 0, sorted.Length - 1, c => c.Activation);
            var index = 0;
            for (var i = 0; i < Casts.Count; ++i)
                if (Casts[i].Rule == rule) Casts[i] = sorted[index++];
            return true;
        }
        if (IsAllianceTrash && rule.Component == "Flood")
        {
            if (actor.Cast?.ActionId == 43791)
            {
                Casts.RemoveAll(c => c.Rule == rule);
                Casts.Add(new(++serial, rule, actor, actor.Cast.Location, 0, Activation(actor, 3.5d)));
            }
            return true;
        }
        if (!IsAllianceTrash || rule.Component != "ScraplineTyphoon") return false;
        if (actor.Cast?.ActionId == 40650)
        {
            Casts.Add(new(++serial, rule, actor, actor.Cast.Location, 0, Activation(actor, 2.1d))
                { ShapeOverride = new CircleTemplate(10) });
            Casts.Add(new(++serial, rule, actor, actor.Cast.Location, 0, Activation(actor, 5.6d))
                { ShapeOverride = new DonutTemplate(8, 40) });
        }
        return true;
    }

    private bool FinishAllianceTrash(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (FinishForkedNormalAevis(actor, rule, spell.ActionId)) return true;
        if (FinishForkedNormal(actor, rule, spell.ActionId)) return true;
        if (FinishForkedMagicExtreme(actor, rule, spell.ActionId)) return true;
        if (IsSlice && rule.Component == "BambooSplits") return true;
        if (IsThorneKnight && rule.Component == "SpringToLife") return true;
        if (FinishMerchants(actor, rule, spell)) return true;
        if (FinishZeless(actor, rule, spell)) return true;
        if (FinishGladiator(actor, rule, spell)) return true;
        if (FinishSilkie(actor, rule, spell)) return true;
        if (FinishGeryon(actor, rule, spell)) return true;
        if (FinishMoko(actor, rule, spell)) return true;
        if (FinishShishio(rule, spell)) return true;
        if (FinishGorai(actor, rule, spell)) return true;
        if (FinishYozakura(actor, rule, spell)) return true;
        if (FinishEnenra(actor, rule, spell)) return true;
        if (IsAlZahbi && rule.Component == "DanceToDust") return true;
        if (IsCriterionTrash && rule.Component == "BladeOfTheTengu") return true;
        if (FinishSuperiorFlight(actor, rule, spell)) return true;
        if (IsAegis && (rule.Kind == BozjaRuleKind.AegisCannon
            || rule.Component is "SurfaceLaserSpread" or "AntiPersonnelLaser" or "HighPoweredLaser")) return true;
        if (IsEngels && rule.Kind == BozjaRuleKind.EngelsArena) return true;
        if (IsLightArtillery && rule.Kind is BozjaRuleKind.Artillery or BozjaRuleKind.CastCounter) return true;
        if (IsHeavyArtillery && rule.Kind == BozjaRuleKind.Artillery) return true;
        if (IsLions && rule.Component is "SlashAndBurn" or "RoaringBlaze")
        {
            if (rule.Actions.Contains(spell.ActionId))
            {
                var head = Casts.FindIndex(c => c.Rule == rule
                    && (rule.Component == "SlashAndBurn" || c.Source.Actor.Id == actor.Actor.Id));
                if (head >= 0) Casts.RemoveAt(head);
            }
            return true;
        }
        if (IsAllianceTrash && rule.Component == "Flood")
        {
            if (spell.ActionId == 43792) Casts.RemoveAll(c => c.Rule == rule);
            return true;
        }
        if (!IsAllianceTrash || rule.Component != "ScraplineTyphoon") return false;
        if (spell.ActionId is 41393 or 41902)
        {
            var head = Casts.FindIndex(c => c.Rule == rule);
            if (head >= 0) Casts.RemoveAt(head);
        }
        return true;
    }

    internal IEnumerable<(BozjaCast Cast, Vector3 From, Vector3 To)> AlliancePullMovements(BozjaActor viewer)
    {
        if (!IsAllianceTrash || !Active) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        foreach (var cast in Casts.Where(c => c.Rule.Kind == BozjaRuleKind.AlliancePull))
        {
            if (WindImmune(viewer, cast.Activation)) continue;
            var delta = cast.Origin - from;
            var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
            if (!(length > 0)) continue;
            var inverse = 1f / length;
            var distance = cast.Rule.Component == "Sucker" ? 15 : 10;
            var to = from + Math.Min(distance, length) * new Vector3(delta.X * inverse, 0, delta.Z * inverse);
            yield return (cast, from, to);
            from = to;
        }
    }

    private bool AlliancePullUnsafe(Vector3 point)
        => Casts.FirstOrDefault(c => c.Rule.Component == (Definition.Key == "A20Kraken" ? "Flood" : "ScraplineTyphoon"))
            ?.Contains(point) == true;
}
