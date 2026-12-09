using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private List<BozjaActor> Pheromones => pheromones ??= Actors.Values.Where(a =>
        a.Actor.Oid == Definition.Rules.Single(r => r.Kind == BozjaRuleKind.Pheromones).EnemyOid).ToList();

    internal IEnumerable<BozjaAoe> Visible(BozjaActor? viewer = null)
    {
        if (IsForkedNormalSword) { foreach (var aoe in ForkedSwordVisible()) yield return aoe; yield break; }
        if (IsForkedNormalIndex) { foreach (var aoe in ForkedNormalIndexVisible()) yield return aoe; yield break; }
        if (IsEndwalkerMsqSolo) { foreach (var aoe in EndwalkerMsqSoloVisible(viewer)) yield return aoe; yield break; }
        if (IsQuestBossWave1) { foreach (var aoe in QuestBossWave1Visible(viewer)) yield return aoe; yield break; }
        if (IsQuestBossWave2A) { foreach (var aoe in QuestBossWave2AVisible(viewer)) yield return aoe; yield break; }
        if (IsQuestBossWave2B) { foreach (var aoe in QuestBossWave2BVisible(viewer)) yield return aoe; yield break; }
        if (IsQuestBossWave2C) { foreach (var aoe in QuestBossWave2CVisible(viewer)) yield return aoe; yield break; }
        foreach (var cast in ConstructionCasts) yield return new(cast, false, true);
        if (!Active) yield break;
        foreach (var rule in ActiveRules)
        {
            if (!Cll1OutputEnabled(rule) || !Cll4OutputEnabled(rule)) continue;
            if (IsCriterionTrash && rule.Component == "BladeOfTheTengu")
                foreach (var cast in Casts.Where(c => c.Rule == rule)) yield return new(cast, false, true);
            foreach (var aoe in CriterionFrontVisible(rule)) yield return aoe;
            foreach (var aoe in AegisAoes(rule)) yield return aoe;
            foreach (var aoe in SuperiorVisible(rule)) yield return aoe;
            foreach (var aoe in LightAoes(rule)) yield return aoe;
            foreach (var aoe in HeavyAoes(rule)) yield return aoe;
            foreach (var aoe in XunVisible(rule)) yield return aoe;
            foreach (var aoe in HeavyFlightVisible(rule)) yield return aoe;
            foreach (var aoe in MateusVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in FalseIdolVisible(rule)) yield return aoe;
            foreach (var aoe in ByregotVisible(rule)) yield return aoe;
            foreach (var aoe in AzeymaVisible(rule)) yield return aoe;
            foreach (var aoe in NaldthalVisible(rule)) yield return aoe;
            foreach (var aoe in MenphinaVisible(rule)) yield return aoe;
            foreach (var aoe in HaloneVisible(rule)) yield return aoe;
            foreach (var aoe in ThaliakVisible(rule)) yield return aoe;
            foreach (var aoe in AlthykVisible(rule)) yield return aoe;
            foreach (var aoe in NophicaVisible(rule)) yield return aoe;
            foreach (var aoe in FatherVisible(rule)) yield return aoe;
            foreach (var aoe in DawntrailQuestVisible(rule)) yield return aoe;
            foreach (var aoe in QuestControlVisible(rule)) yield return aoe;
            foreach (var aoe in ForkedNormalAevisVisible(rule)) yield return aoe;
            foreach (var aoe in ForkedNormalVisible(rule)) yield return aoe;
            foreach (var aoe in ForkedMagicExtremeVisible(rule)) yield return aoe;
            foreach (var aoe in ZelessVisible(rule)) yield return aoe;
            foreach (var aoe in GladiatorVisible(rule)) yield return aoe;
            foreach (var aoe in SilkieVisible(rule)) yield return aoe;
            foreach (var aoe in GeryonVisible(rule)) yield return aoe;
            foreach (var aoe in MokoVisible(rule)) yield return aoe;
            foreach (var aoe in ShishioVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in GoraiVisible(rule)) yield return aoe;
            foreach (var aoe in YozakuraVisible(rule)) yield return aoe;
            foreach (var aoe in EnenraVisible(rule)) yield return aoe;
            foreach (var aoe in ShishuChochinVisible(rule)) yield return aoe;
            foreach (var aoe in MerchantsVisible(rule)) yield return aoe;
            foreach (var aoe in HoneyVisible(rule)) yield return aoe;
            foreach (var aoe in VampVisible(rule)) yield return aoe;
            foreach (var aoe in SugarVisible(rule)) yield return aoe;
            foreach (var aoe in DaringVisible(rule)) yield return aoe;
            foreach (var aoe in BlackCatVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in TyrantVisible(rule)) yield return aoe;
            foreach (var aoe in LindwurmVisible(rule)) yield return aoe;
            foreach (var aoe in ShantotoVisible(rule)) yield return aoe;
            foreach (var aoe in AlexanderVisible(rule)) yield return aoe;
            foreach (var aoe in PromathiaVisible(rule)) yield return aoe;
            foreach (var aoe in ShinryuVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in UltimaVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in KamlanautVisible(rule)) yield return aoe;
            foreach (var aoe in KirinVisible(rule)) yield return aoe;
            foreach (var aoe in EaldVisible(rule)) yield return aoe;
            foreach (var aoe in PrisheVisible(rule)) yield return aoe;
            foreach (var aoe in FafnirVisible(rule)) yield return aoe;
            foreach (var aoe in ArkAngelsVisible(rule)) yield return aoe;
            foreach (var aoe in ShadowLordVisible(rule)) yield return aoe;
            foreach (var aoe in DuelVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in C01AssVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in C02AmrVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in C03AaiVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in C01AmtVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in Ad01PariVisible(rule)) yield return aoe;
            foreach (var aoe in Ad01DaryaVisible(rule)) yield return aoe;
            foreach (var aoe in Ad01SwordVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in AllianceFinishVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in DrsPart1Visible(viewer, rule)) yield return aoe;
            foreach (var aoe in DrsPart2Visible(viewer, rule)) yield return aoe;
            foreach (var aoe in StormbloodExtremeVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in EndwalkerExtremeVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in ForkedBloodVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in DawntrailSavageVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in DawntrailChaoticVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in StormbloodUltimateVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in EndwalkerSavageVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in DancingVisible(rule)) yield return aoe;
            foreach (var aoe in InfernalVisible(rule)) yield return aoe;
            foreach (var aoe in BruteVisible(rule)) yield return aoe;
            foreach (var aoe in HowlingVisible(rule)) yield return aoe;
            foreach (var aoe in BomberVisible(rule)) yield return aoe;
            foreach (var aoe in SwordVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in AlZahbiVisible(rule)) yield return aoe;
            foreach (var aoe in VanguardVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in CrescentSouthHornVisible(viewer, rule)) yield return aoe;
            foreach (var aoe in CrescentCEVisible(rule, viewer)) yield return aoe;
            foreach (var aoe in DestroyerVisible(rule)) yield return aoe;
            foreach (var aoe in CompoundVisible(rule)) yield return aoe;
            foreach (var aoe in Cll1Aoes(rule)) yield return aoe;
            foreach (var aoe in Cll4Aoes(rule)) yield return aoe;
            foreach (var aoe in ArtAoes(rule)) yield return aoe;
            if (rule.Kind == BozjaRuleKind.EngelsArena)
                foreach (var cast in Casts.Where(c => c.Rule == rule)) yield return new(cast, false, true, true);
            if (viewer != null)
                foreach (var aoe in VirtueAoes(viewer, rule)) yield return aoe;
            if (rule.Kind == BozjaRuleKind.OwainElemental)
                foreach (var aoe in OwainElements) yield return aoe;
            if (rule.Kind is BozjaRuleKind.RaidenArena or BozjaRuleKind.RaidenLancing)
                foreach (var cast in Casts.Where(c => c.Rule == rule)) yield return new(cast, false, true);
            if (rule.Kind == BozjaRuleKind.Cll3Arena)
                foreach (var cast in Casts.Where(c => c.Rule == rule)) yield return new(cast, false, true);
            foreach (var aoe in QueenAoes(viewer, rule)) yield return aoe;
            foreach (var aoe in BurnAoes(rule)) yield return aoe;
            foreach (var aoe in GraveAoes(rule)) yield return aoe;
            foreach (var aoe in RobotAoes(viewer, rule)) yield return aoe;
            foreach (var aoe in CuchAoes(viewer, rule)) yield return aoe;
            foreach (var aoe in SaunionAoes(viewer, rule)) yield return aoe;
            foreach (var aoe in DiabloAoes(rule)) yield return aoe;
            foreach (var aoe in GauntletAoes(rule)) yield return aoe;
            if (IsDiablo && rule.Component is "Explosion" or "PillarOfShamash") continue;
            if (rule.Kind == BozjaRuleKind.ColossusRotation)
                foreach (var aoe in colossusPublished) yield return aoe;
            if (rule.Kind is BozjaRuleKind.GuardArena or BozjaRuleKind.GuardAboveBoard or BozjaRuleKind.GuardTurrets)
                foreach (var cast in Casts.Where(c => c.Rule == rule)) yield return new(cast, false, true);
            if (rule.Kind == BozjaRuleKind.SeekerMercy)
                foreach (var aoe in SeekerMercies.Take(2)) yield return aoe;
            if (rule.Kind is BozjaRuleKind.SeekerArena or BozjaRuleKind.SeekerBlade or BozjaRuleKind.SeekerSplitter)
                foreach (var cast in Casts.Where(c => c.Rule == rule)) yield return new(cast, false, true);
            if (rule.Kind == BozjaRuleKind.PhantomCreeping)
                foreach (var cast in Casts.Where(c => c.Rule == rule).Take(2)) yield return new(cast, false, true);
            if (rule.Kind == BozjaRuleKind.PhantomArena)
                foreach (var cast in Casts.Where(c => c.Rule == rule)) yield return new(cast, false);
            if (rule.Kind == BozjaRuleKind.PhantomExaflare)
                foreach (var aoe in HashmalAoes(rule)) yield return aoe;
            if (rule.Kind is BozjaRuleKind.DahuShockwave or BozjaRuleKind.DahuRotation)
                foreach (var aoe in DahuAoes(rule)) yield return aoe;
            if (rule.Kind is BozjaRuleKind.LunarCry or BozjaRuleKind.ThermalGust or BozjaRuleKind.EndlessFrost)
                foreach (var aoe in FrostAoes(rule)) yield return aoe;
            if (rule.Kind is BozjaRuleKind.LightningClap or BozjaRuleKind.Burn)
                foreach (var aoe in AidaAoes(rule)) yield return aoe;
            if (rule.Kind is BozjaRuleKind.ControlTower or BozjaRuleKind.Exaflare or BozjaRuleKind.Hammer)
                foreach (var aoe in HashmalAoes(rule)) yield return aoe;
            if (rule.Kind is BozjaRuleKind.CrystalSight or BozjaRuleKind.Earthbreaker)
                foreach (var aoe in CrystalAoes(rule)) yield return aoe;
            if (rule.Kind == BozjaRuleKind.Time)
                foreach (var aoe in TimeAoes(rule)) yield return aoe;
            if (rule.Kind == BozjaRuleKind.Countdown)
                foreach (var cast in PublishedCountdowns) yield return new(cast, false, true);
            if (rule.Kind == BozjaRuleKind.TooHot)
                foreach (var cast in FireHotViews()) yield return new(cast, false, true);
            if (rule.Kind == BozjaRuleKind.Meteor && Meteors.Count > 0) yield return new(Meteors[0], false, true);
            if (rule.Kind == BozjaRuleKind.Juice)
                foreach (var cast in JuiceAoes(rule)) yield return new(cast, false, true);
            if (rule.Kind == BozjaRuleKind.MagitekBitLasers)
                foreach (var aoe in BitLasers(rule)) yield return aoe;
            if (rule.Kind == BozjaRuleKind.Glimmer)
                foreach (var burst in Bursts.Where(b => b.Cast.Rule == rule)) yield return new(burst.Cast, false, true);
            if (rule.Kind == BozjaRuleKind.Pheromones)
                foreach (var actor in Pheromones.Where(a => !IsZenosP2 || !a.Actor.Dead))
                    yield return new(new(-actor.BirthOrder, rule, actor,
                        actor.Actor.Position, actor.Actor.Rotation, default), false, true);
            if (rule.Kind == BozjaRuleKind.DeadLeaves)
            {
                var action = LeavesAction(viewer);
                foreach (var cast in Casts.Where(c => c.Rule == rule && c.Action == action))
                    yield return new(cast, false, true);
            }
            if (rule.Kind is not (BozjaRuleKind.Aoe or BozjaRuleKind.Charge or BozjaRuleKind.Hellpounce or BozjaRuleKind.VoidQuake or BozjaRuleKind.ArenaChange or BozjaRuleKind.ArenaOnFinish or BozjaRuleKind.ElectrochemicalReaction or BozjaRuleKind.Thunderbolt or BozjaRuleKind.Stormcall or BozjaRuleKind.Foreshadowing)) continue;
            var list = Casts.Where(c => c.Rule == rule).ToArray();
            if (IsKnave && rule.Component == "ColossalImpact") list = list.Take(KnaveVisibleImpacts(list)).ToArray();
            if (IsEternalWatch && rule.Component == "AncientStoneAncientAeroIIIFast" && CrescentSpheres.Pending.Count != 0
                && list.Length != 0 && (CrescentSpheres.Pending[0].Aoe.Activation - list[0].Activation).TotalSeconds < 1.5d) continue;
            for (var i = 0; i < list.Length; ++i)
            {
                if (i >= (IsArdbert && rule.Component == "OvercomeAllOdds" ? ArdbertOddsMaxCasts : rule.MaxCasts) || !Cll1TimewindowVisible(rule, list, i) || !DawntrailTimewindowVisible(rule, list, i)
                    || (IsDreams && rule.Component == "KeenTempest" || IsUnbridled && rule.Component == "HeatedOutburst") && list[i].Activation >= list[0].Activation.AddSeconds(1d)) break;
                if (rule.Kind == BozjaRuleKind.VoidQuake && i != 0) break;
                if (rule.Kind == BozjaRuleKind.Stormcall && i >= 2) break;
                if (rule.Kind == BozjaRuleKind.Foreshadowing && list.Length == 5 && i != 0) break;
                var risky = !rule.Safe && (rule.MaxRisky == null || i < rule.MaxRisky);
                if (rule.RiskyWithSecondsLeft is { } secondsLeft)
                    risky &= list[i].Activation.AddSeconds(-secondsLeft) <= Now;
                if (IsCll3 && rule.Kind == BozjaRuleKind.Charge) risky = list[i].Activation.AddSeconds(-1d) <= Now;
                yield return new(list[i], IsScarmiglioneP2 && rule.Component == "VoidSlash" || rule.MaxDangerColor is { } max && list.Length > max && i < max, risky);
            }
        }
    }

    internal BozjaCast[] Towers => Active ? Casts.Where(c => c.Rule.Kind == BozjaRuleKind.Tower).ToArray() : [];

    internal HashSet<BozjaActor> Soakers(BozjaCast tower)
        => IsShinryuParadox
            ? Party.Where(p => p.Slot is >= 0 and < 64).Select(p => Actors.GetValueOrDefault(p.EntityId))
                .OfType<BozjaActor>().Where(a => ShinryuCanSoak(tower, a)).ToHashSet()
            : IsFaithboundKirin
            ? Party.Where(p => p.Slot is >= 0 and < 64).Select(p => Actors.GetValueOrDefault(p.EntityId))
                .OfType<BozjaActor>().Where(KirinCanSoak).ToHashSet()
            : IsVampNormal || IsDaringNormal || IsTyrantNormal || IsDreams || IsAndromalius || IsFatherFirst || IsHalone || IsAllianceNox || IsHeavyFlight || IsCompound || IsCrescentFolios || IsPromathia
            ? Party.Where(p => p.Slot is >= 0 and < 64).Select(p => Actors.GetValueOrDefault(p.EntityId))
                .OfType<BozjaActor>().Where(a => !a.Destroyed && !a.Actor.Dead).ToHashSet()
            : tower.AllowedSoakers ??= Actors.Values.Where(a => a.Actor.Oid == 0).ToHashSet();

    internal int NumInside(BozjaCast tower)
        => IsHoneyNormal ? Party.Count(p => p.Slot is >= 0 and < 64 && Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } a && HoneyCanSoak(tower, a) && Inside(tower, a))
            : IsShinryuParadox ? Party.Count(p => p.Slot is >= 0 and < 64 && Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } a && ShinryuCanSoak(tower, a) && Inside(tower, a))
            : IsFaithboundKirin ? Party.Count(p => p.Slot is >= 0 and < 64 && Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } a && KirinCanSoak(a) && Inside(tower, a))
            : IsVampNormal || IsDaringNormal || IsTyrantNormal || IsDreams || IsAndromalius || IsFatherFirst || IsHalone || IsHeavyFlight || IsCompound || IsCrescentFolios || IsPromathia || IsBozjaDuel
            ? Party.Where(p => p.Slot is >= 0 and < 64).Count(p =>
                Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } actor && Inside(tower, actor))
            : Soakers(tower).Count(a => Inside(tower, a));

    private bool CanSoak(BozjaCast tower, BozjaActor actor)
        // CastTowers has an empty ForbiddenSoakers mask. Membership and life
        // affect the current count, not the queried viewer's permission.
        => IsHoneyNormal ? HoneyCanSoak(tower, actor) : IsShinryuParadox ? ShinryuCanSoak(tower, actor) : IsFaithboundKirin ? KirinCanSoak(actor) : IsVampNormal || IsDaringNormal || IsTyrantNormal || IsDreams || IsAndromalius || IsFatherFirst || IsHalone || IsAllianceNox || IsHeavyFlight || IsCompound || IsCrescentFolios || IsPromathia || IsBozjaDuel || Soakers(tower).Contains(actor);

    internal static bool Inside(BozjaCast tower, BozjaActor actor)
        => DistanceSquared(tower.Origin, actor.Actor.Position) <= TowerRadius(tower) * TowerRadius(tower);

    internal static float TowerRadius(BozjaCast tower) => ((CircleTemplate)tower.Shape).Radius;

    internal IEnumerable<BozjaTowerView> TowerViews(BozjaActor viewer)
    {
        if (IsCrescentFolios)
        {
            foreach (var tower in Towers)
                if (!Inside(tower, viewer) && NumInside(tower) >= TowerMaximum(tower))
                    yield return new(tower, true, false, false);
            foreach (var tower in crescentBookVisible) yield return new(tower, false, true, true);
            yield break;
        }
        foreach (var tower in Towers)
        {
            if (VirtueInvalidTower(tower.Rule))
            {
                // Source's background short-circuits before counting for a
                // forbidden viewer. Its foreground has no valid outline.
                yield return new(tower, !Soakers(tower).Contains(viewer), false, false);
                continue;
            }
            var allowed = CanSoak(tower, viewer);
            var inside = Inside(tower, viewer);
            var count = NumInside(tower);
            var max = TowerMaximum(tower);
            var safe = count < max || inside && count <= max;
            yield return new(tower, !allowed || !inside && count >= max,
                allowed && (safe || inside && count > max), safe);
        }
    }

    internal IEnumerable<BozjaHint> Hints(BozjaActor viewer, bool consumeOzmaState = true)
    {
        if (IsForkedNormalSword) { foreach (var hint in ForkedSwordHints(viewer)) yield return hint; yield break; }
        if (IsForkedNormalIndex) { foreach (var hint in ForkedNormalIndexHints(viewer)) yield return hint; yield break; }
        if (IsEndwalkerMsqSolo) { foreach (var hint in EndwalkerMsqSoloHints(viewer)) yield return hint; yield break; }
        if (IsQuestBossWave1) { foreach (var hint in QuestBossWave1Hints(viewer)) yield return hint; yield break; }
        if (IsQuestBossWave2A) { foreach (var hint in QuestBossWave2AHints(viewer)) yield return hint; yield break; }
        if (IsQuestBossWave2B) { foreach (var hint in QuestBossWave2BHints(viewer)) yield return hint; yield break; }
        if (IsQuestBossWave2C) { foreach (var hint in QuestBossWave2CHints(viewer)) yield return hint; yield break; }
        if (ConstructionCasts.Any(c => c.Contains(viewer.Actor.Position))) yield return new("GTFO from aoe!");
        if (!Active) yield break;
        if (IsSuperiorFlight)
        {
            PrepareSuperiorOutputs(viewer);
            if (SuperiorOutputError != null) yield break;
        }
        if (IsRobots && RobotHintError != null) yield break;
        if (IsFire)
        {
            _ = FireHotViews().ToArray();
            if (fireMissingMater) yield break;
        }
        foreach (var rule in ActiveRules)
        {
            if (!Cll1OutputEnabled(rule) || !Cll4OutputEnabled(rule)) continue;
            foreach (var hint in MerchantObjectHints(viewer, rule)) yield return hint;
            foreach (var hint in DancingHints(viewer, rule)) yield return hint;
            foreach (var hint in VampHints(viewer, rule)) yield return hint;
            foreach (var hint in SugarHints(viewer, rule)) yield return hint;
            foreach (var hint in DaringHints(viewer, rule)) yield return hint;
            foreach (var hint in BlackCatHints(viewer, rule)) yield return hint;
            foreach (var hint in TyrantHints(viewer, rule)) yield return hint;
            foreach (var hint in LindwurmHints(viewer, rule)) yield return hint;
            foreach (var hint in InfernalHints(rule)) yield return hint;
            foreach (var hint in BruteHints(viewer, rule)) yield return hint;
            foreach (var hint in HowlingHints(viewer, rule)) yield return hint;
            foreach (var hint in ShantotoHints(viewer, rule)) yield return hint;
            foreach (var hint in AlexanderHints(viewer, rule)) yield return hint;
            foreach (var hint in PromathiaHints(viewer, rule)) yield return hint;
            foreach (var hint in ShinryuHints(viewer, rule)) yield return hint;
            foreach (var hint in UltimaHints(viewer, rule)) yield return hint;
            foreach (var hint in KamlanautHints(viewer, rule)) yield return hint;
            foreach (var hint in EaldHints(viewer, rule)) yield return hint;
            foreach (var hint in PrisheHints(viewer, rule)) yield return hint;
            foreach (var hint in FafnirHints(viewer, rule)) yield return hint;
            foreach (var hint in ArkAngelsHints(viewer, rule)) yield return hint;
            foreach (var hint in ShadowLordHints(viewer, rule)) yield return hint;
            foreach (var hint in DuelHints(viewer, rule)) yield return hint;
            foreach (var hint in C01AssHints(viewer, rule)) yield return hint;
            foreach (var hint in C02AmrHints(viewer, rule)) yield return hint;
            foreach (var hint in C03AaiHints(viewer, rule)) yield return hint;
            foreach (var hint in C01AmtHints(viewer, rule)) yield return hint;
            foreach (var hint in CrescentSouthHornHints(viewer, rule)) yield return hint;
            foreach (var hint in Ad01PariHints(viewer, rule)) yield return hint;
            foreach (var hint in Ad01DaryaHints(viewer, rule)) yield return hint;
            foreach (var hint in Ad01SwordHints(viewer, rule)) yield return hint;
            foreach (var hint in AllianceFinishHints(viewer, rule)) yield return hint;
            foreach (var hint in DrsPart1Hints(viewer, rule)) yield return hint;
            foreach (var hint in DrsPart2Hints(viewer, rule)) yield return hint;
            foreach (var hint in StormbloodExtremeHints(viewer, rule)) yield return hint;
            foreach (var hint in EndwalkerExtremeHints(viewer, rule)) yield return hint;
            foreach (var hint in ForkedBloodHints(viewer, rule)) yield return hint;
            foreach (var hint in DawntrailSavageHints(viewer, rule)) yield return hint;
            foreach (var hint in DawntrailChaoticHints(viewer, rule)) yield return hint;
            foreach (var hint in StormbloodUltimateHints(viewer, rule)) yield return hint;
            foreach (var hint in EndwalkerSavageHints(viewer, rule)) yield return hint;
            foreach (var hint in BomberHints(viewer, rule)) yield return hint;
            foreach (var hint in DaryaHints(viewer, rule)) yield return hint;
            foreach (var hint in AlthykHints(viewer, rule)) yield return hint;
            foreach (var hint in ZelessHints(viewer, rule)) yield return hint;
            foreach (var hint in GladiatorHints(viewer, rule)) yield return hint;
            foreach (var hint in SilkieHints(viewer, rule)) yield return hint;
            foreach (var hint in GeryonHints(viewer, rule)) yield return hint;
            foreach (var hint in MokoHints(viewer, rule)) yield return hint;
            foreach (var hint in ShishioHints(viewer, rule)) yield return hint;
            foreach (var hint in GoraiHints(viewer, rule)) yield return hint;
            foreach (var hint in YozakuraHints(viewer, rule)) yield return hint;
            foreach (var hint in SwordHints(viewer, rule)) yield return hint;
            foreach (var hint in CrescentTinyHints(viewer, rule)) yield return hint;
            foreach (var hint in Cll1Hints(viewer, rule)) yield return hint;
            foreach (var hint in Cll3Hints(viewer, rule)) yield return hint;
            foreach (var hint in OzmaHints(viewer, rule, consumeOzmaState)) yield return hint;
            foreach (var hint in DeathgazeHints(viewer, rule)) yield return hint;
            foreach (var hint in MateusHints(viewer, rule)) yield return hint;
            foreach (var hint in FalseIdolHints(viewer, rule)) yield return hint;
            foreach (var hint in NaldthalHints(viewer, rule)) yield return hint;
            if (IsNophica && rule.Component == "FloralHaze" && NophicaMarchUnsafe(viewer))
                yield return new("Aim for safe spot!");
            if (IsThaliak && rule.Component == "RheognosisKnockback" && ThaliakMovements(viewer).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
            if (IsRhalgrDestroyer && rule.Component == "RhalgrBeaconKnockback"
                && DestroyerMovements(viewer).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
            foreach (var hint in SuperiorHints(viewer, rule)) yield return hint;
            foreach (var hint in ArtHints(viewer, rule)) yield return hint;
            foreach (var hint in DawntrailQuestHints(viewer, rule)) yield return hint;
            foreach (var hint in QuestControlHints(viewer, rule)) yield return hint;
            foreach (var hint in OwainHints(viewer, rule)) yield return hint;
            foreach (var hint in RaidenHints(viewer, rule)) yield return hint;
            if (IsFatherFirst && rule.Component == "BrawlEnder" && FatherBrawlUnsafe(viewer))
                yield return new("About to be knocked into danger!");
            foreach (var hint in CircleBaitHints(viewer, rule)) yield return hint;
            foreach (var hint in VirtueHints(viewer, rule)) yield return hint;
            if (rule.Kind == BozjaRuleKind.AllianceKnockback && (!rule.KnockbackStopAtWall || IsEnenra)
                && AllianceSimpleMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
            if (rule.Kind == BozjaRuleKind.AlliancePull && AlliancePullMovements(viewer).Any(m => AlliancePullUnsafe(m.To)))
                yield return new("About to be knocked into danger!");
            if (rule.Kind == BozjaRuleKind.Cll4Wind && Cll4Movements(viewer).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
            foreach (var hint in DahuHints(viewer, rule)) yield return hint;
            foreach (var hint in PhantomHints(viewer, rule)) yield return hint;
            foreach (var hint in SavageDahuHints(viewer, rule)) yield return hint;
            foreach (var hint in SeekerHints(viewer, rule)) yield return hint;
            if (IsKnave && rule.Kind == BozjaRuleKind.KnaveLunge && KnaveMovements(viewer).Any(m => KnaveDestinationUnsafe(m.To)))
                yield return new("About to be knocked into danger!");
            if (rule.Kind == BozjaRuleKind.CompoundKnockback && CompoundMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
            foreach (var hint in QueenHints(viewer, rule)) yield return hint;
            foreach (var hint in RobotHints(viewer, rule)) yield return hint;
            foreach (var hint in CuchHints(viewer, rule)) yield return hint;
            foreach (var hint in SaunionHints(viewer, rule)) yield return hint;
            foreach (var hint in DiabloHints(viewer, rule)) yield return hint;
            foreach (var hint in GauntletHints(viewer, rule)) yield return hint;
            if (rule.Kind == BozjaRuleKind.GallowsMarch && GraveMarchUnsafe(viewer))
                yield return new("Aim for safe spot!");
            if (rule.Kind == BozjaRuleKind.BurnWeakpoint && BurnEyes(viewer).Any(e => EyeDanger(e, viewer.Actor)))
                yield return new("Face open weakpoint to eye!");
            if (rule.Kind == BozjaRuleKind.GuardParry)
                foreach (var hint in GuardHints(viewer)) yield return hint;
            var list = Casts.Where(c => c.Rule == rule).ToArray();
            if (rule.Kind is not (BozjaRuleKind.SaunionBait or BozjaRuleKind.CuchFlesh or BozjaRuleKind.RobotOrder or BozjaRuleKind.QueenChess or BozjaRuleKind.Meteor or BozjaRuleKind.CrystalSight or BozjaRuleKind.LunarCry or BozjaRuleKind.SeekerBlade)
                && !(IsBruteNormal && rule.Component == "QuarrySwamp")
                && !(IsSugarNormal && rule.Component == "ArenaChanges")
                && !(IsBlackCatNormal && rule.Component == "ElevateAndEviscerateImpact")
                && !(IsLindwurmNormal && rule.Component == "CruelCoil")
                && !(IsCll1 && rule.Component == "WildCharges")
                && !(IsBrotherhood && rule.Component == "HeartOfTural")
                && !(IsAlthyk && rule.Component == "Axioma")
                && !(IsGladiator && rule.Component is "ShatteringSteelMeteor" or "BitingWindUpdraftVoidzone")
                && !(IsQuestControl && rule.Component == "Shield")
                && !(IsMerchantSword && rule.Component is "ConcentravityMagnetFloor" or "WillOfTheUnderworldRocks" or "HeavensConfluenceIcon" or "UnyieldingWill")
                && !(IsPhronesis && rule.Component == "LightningGlobe")
                && !(IsDreams && rule.Component == "CradleOfTheSleepless")
                && !(IsRokkonShishio && rule.Component == "FocusedTremorYokiUzu" && shishioFocus?.Shape is DonutTemplate)
                && !(IsPrishe && rule.Component is "ArenaChanges" or "CrystallineThornsHint" or "AuroralUppercutHint")
                && !(IsCE115 && rule.Component == "WhatreYouBuying")
                && !(IsRedGirl && rule.Component is "WipeBlackWhite" or "ShockWhiteBaitSlow" or "ShockWhiteBaitFast" or "ShockBlackBait" or "ManipulateEnergy")
                && !(IsDrs1 && rule.Component == "BalefulBlade")
                && !(IsStormbloodExtreme && rule.Component is "HeavenlyStrike" or "GaleForce" or "ScathingNet" or "ScarletPlumeTailFeather" or "Cursekeeper" or "ForbiddenArts" or "BlueBolt" or "RedRush")
                && !IsEndwalkerUnreal
                && !(IsEndwalkerExtreme && rule.Component is "Adikia" or "Algedon" or "AstralEclipse" or "Exoterikos" or "Paradeigma" or "HerosSundering" or "MousaScorn" or "Lightwave1" or "Lightwave2" or "Lightwave3" or "Planets" or "ImpactKnockback" or "SecretBreezeProteans" or "RadialFlagration" or "ShatteringHeatAdd" or "GhastlyWind" or "ScaldingFleetFirst" or "Dualfire" or "FlamespireClaw" or "VoidMeteor" or "FlamesOfEventide" or "Cauterize" or "SableThread" or "DarkMatter" or "BlackHole" or "MeteorImpactCharge"
                    or "MountainFire" or "MountainFireCone" or "CharringCataclysm" or "FireScourgeOfFire" or "FireScourgeOfFireVoidzone" or "FireScourgeOfIce" or "FreezingDust" or "IceScourgeOfFireIce" or "FireIceScourgeOfThunder" or "ThunderScourgeOfFire" or "ThunderScourgeOfIceThunder" or "ThunderPlatform" or "BlightedBolt" or "IceTalon" or "RuinfallTower" or "RuinfallKnockback" or "CalamitousCry"
                    or "RegicidalRage" or "ChasmOfVollokPlayer" or "ForgedTrackKnockback" or "DrumOfVollok" or "DrumOfVollokKnockback" or "AeroIII" or "BitterWhirlwind" or "DutysEdge" or "BurningChains"
                    or "Retribute" or "ProsecutionOfWar" or "DivideAndConquerBait" or "Aeroquell" or "MissingLink" or "WindOfChange" or "VirtualShiftEarth" or "LawsOfEarthBurst1" or "LawsOfEarthBurst2" or "GravityPillar" or "GravityRay" or "MeteorImpact" or "WeightyBlow" or "AtomicRay" or "AbsoluteAuthorityExpansionBoot" or "AbsoluteAuthorityHeel" or "AbsoluteAuthorityKnockback" or "LawsOfIce" or "Rush" or "IceDart" or "RaisedTribute" or "RadicalShiftAOE" or "TyrannysGraspTowers" or "RoyalBanishment"
                    or "Towers1" or "ShockSpread" or "SpecterOfTheLost" or "EscelonsFall" or "StockBreak" or "RosebloodDrop" or "Towers2" or "SpearpointPushBait" or "AlexandrianThunderIIISpread" or "DonutSectorTowers" or "Emblazon" or "AlexandrianBanishII" or "ThornyVine" or "AlexandrianBanishIII"
                    or "BlueShockwave" or "ChokingGraspBait1" or "SmiteOfGloom" or "Shockwave" or "TheEndsEmbrace" or "ChokingGraspBait2" or "GrandCross" or "GrandCrossSpread" or "Shock" or "GrandCrossRW" or "NeutronRing" or "FearOfDeath" or "MutedStruggle" or "DarknessOfEternity" or "SpreadingFearEnrage" or "SpreadingFearInterrupt" or "ChokingGraspTB" or "ChokingGraspHealer" or "ChillingFingers" or "MassMacabre"
                    or "DeadMansOverdraught" or "DeadMansExpress" or "DeadMansWindpipe" or "UnlimitedExpress" or "LightningBurst" or "AetherocharAetherosote" or "AetherialRay" or "RunawayTrain"
                    or "Meteorain" or "NaughtGrowsWildCharge" or "MeltdownSpread" or "MeltdownWait" or "DenseAiryEmptiness" or "GazeOfTheVoidSoaks" or "DeepFreezeFlares" or "DeepFreeze" or "LoomingEmptinessKB" or "EmptyShadowTower" or "VoidalTurbulanceCone" or "DemonEye" or "DrainTouch" or "WeightofNothing" or "CurseoftheFlesh" or "LightlessWorld" or "Almagest" or "ShroudedHoly" or "DimensionZero")
                && !(IsEx6GuardianArkveld && rule.Kind == BozjaRuleKind.Artillery)
                && !(IsForkedBlood && rule.Component is "OccultChisel" or "EraseGravity" or "DecisiveBattleAOEs" or "SliceNDice" or "PrimordialChaos" or "Snowboulder" or "FireSpread" or "FlameThrower" or "Firestrike1" or "Firestrike2" or "DraconiformMotionBait" or "ImitationBlizzard" or "ArcaneReaction" or "SagesStaff" or "AutoAttacksCube" or "AutoAttacksPyramid" or "Tornado" or "Ozmaspheres")
                && !(IsDawntrailSavage && rule.Component is "QuadrupleCrossingProtean" or "TempestuousTear" or "Overshadow" or "ElevateAndEviscerateHint" or "StingingSlash" or "KillerSting" or "Fracture1" or "Fracture2" or "Fracture3" or "PoisonStingBait" or "KnuckleSandwich" or "BarbarousBarrageTowers" or "TagTeamLariatCombo"
                    or "WickedJolt" or "CannonboltKB" or "ElectrifyingWitchHuntSpread" or "ElectrifyingWitchHuntResolve" or "WideningNarrowingWitchHuntBait" or "ElectropeEdgeStar" or "LightningCage" or "LightningCageWitchgleam" or "WickedBolt" or "ElectronStream" or "ElectronStreamCurrent" or "ConductionPoint" or "ForkedFissures" or "WickedBlaze" or "MustardBomb" or "AetherialConversionSwitchOfTides" or "ConcentratedScatteredBurst" or "RainingSwords" or "SunriseSabbath" or "SunriseSabbathSoaringSoulpress" or "SunriseSabbathElectronStream" or "SwordQuiverLaceration"
                    or "DeepCut" or "FlipToABSide" or "Spotlights1" or "Spotlights2" or "GetDownBait" or "WavelengthAlphaBeta" or "BackUpDance" or "EighthBeats" or "QuarterBeats"
                    or "ColorRiot" or "Wingmark" or "ColorClash" or "StickyMousse" or "HeatingBurningUp" or "QuicksandDoubleStylePaintBomb" or "QuicksandDoubleStyleHeavenBomb" or "PuddingGraf" or "WaterIIIBait" or "ArenaChanges" or "TasteOfThunderFire" or "LightningStorm" or "LightningStormHint" or "PuddingParty" or "Moussacre" or "MousseDripStack" or "MousseDripTowers"
                    or "Slaminator" or "BrutalSmash" or "QuarrySwamp" or "TendrilsOfTerrorBait" or "Impact" or "PulpSmash" or "TheUnpotted" or "ElectrogeneticForce" or "ThornsOfDeath" or "AbominableBlink" or "SinisterSeedsSpread" or "StrangeSeeds" or "KillerSeeds" or "NeoBombarianSpecialKB"
                    or "GreatDivide" or "StonefangBait" or "WindfangBait" or "SovereignScar" or "ReignsEnd" or "AeroIII" or "ProwlingGale" or "Gust" or "WindsOfDecayTether" or "WindsOfDecayBait" or "TrackingTremors" or "Adds" or "EarthWindborneEnd" or "StalkingStoneWind" or "AlphaWindStone" or "HeavensearthSuspendedStone" or "QuakeIII" or "UltraviolentRay" or "Twinbite" or "HuntersHarvestBait" or "GeotemporalBlast" or "AerotemporalBlast" or "ProwlingGaleP2" or "TwofoldTempestTetherAOE" or "TwofoldTempestTetherVoidzone" or "TwofoldTempestRect" or "LamentOfTheCloseDistant" or "ProwlingGaleLast" or "HowlingEight" or "Teleporters"
                    or "Hardcore" or "BombpyreRing" or "CurseOfTheBombpyre" or "BrutalRain" or "AetherlettingPuddle" or "Plummet" or "BloodyBondage" or "UltrasonicSpreadTank" or "UltrasonicSpreadRest" or "UltrasonicAmp" or "BloodyBondageUndeadDeathmatch" or "BreakdownWing"
                    or "HotImpact" or "HotImpact2" or "FlameFloater" or "AlleyOopInferno" or "CutbackBlaze" or "Pyrorotation" or "FreakyPyrotation" or "AwesomeSplashSlab" or "AwesomeSplashSlabAerial" or "HotAerial" or "AlleyOopWater" or "DeepImpact" or "InsaneAirTest" or "DeepAerial" or "RedTether" or "BlueTether"
                    or "RawSteelTrophyAxe" or "RawSteelTrophyScythe" or "AssaultEvolvedSword" or "AssaultEvolvedScythe" or "Comet" or "CrushingComet" or "EyeOfTheHurricane" or "GreatWallOfFire" or "FearsomeFireball" or "TripleTyrannhilation" or "ExplosionTowers" or "CosmicKiss" or "Tether1" or "Tether2" or "FireBreath" or "MassiveMeteor" or "AtomicImpact" or "CosmicKissTowers" or "WeightyImpactTowers" or "HeartBreakerTower" or "TwoWayFireball" or "FourWayFireball"
                    or "BurstingGrotesquerieAct1" or "SharedGrotesquerieAct1" or "DirectedGrotesquerieAct1" or "VisceralBurst" or "FourthWallFusion1" or "FourthWallFusion2" or "GrotesquerieAct2" or "CruelCoil" or "GrotesquerieCurtainCall" or "DramaticLysis" or "MightyMagic1" or "SerpentineScourge" or "RaptorKnuckles"
                    or "MightyMagicTopTierSlamFirstBait" or "Replication1SecondBait" or "Replication1Guidance" or "MightyMagicTopTierSlamSecondBait" or "DoubleSobatBuster" or "EsotericFinisher" or "Replication2Staging" or "Replication2FirefallSplash" or "Replication2ScaldingWaves" or "Replication2ManaBurst" or "Replication2HeavySlam" or "Replication2HemorrhagicProjection" or "Replication2ReenactmentOrder" or "Replication2ReenactmentScaldingWaves" or "Replication2ReenactmentTowers" or "Replication2TimelessSpite" or "ManaSphere" or "Netherworld" or "IdyllicDreamStaging" or "IdyllicDreamArena" or "IdyllicDreamElementalMeteor" or "ArcadianArcanum" or "IdyllicDreamWurmStackSpread" or "IdyllicDreamSharedState" or "IdyllicDreamLindwurmsDarkII" or "IdyllicDreamWindTower" or "IdyllicDreamHotBlooded" or "IdyllicDreamDoom" or "LindwurmsPortent" or "IdyllicDreamHeavySlamPlayer"
                    || (IsM12SLindwurm && rule.Component == "RaptorKnuckles2"))
                && !(IsDawntrailChaotic && rule.Component is "GrimEmbraceBait" or "Phase2InnerCells" or "DarkEnergyParticleBeam" or "ThirdArtOfDarknessCleave" or "ThirdArtOfDarknessHyperFocusedParticleBeam" or "ParticleConcentration" or "Excruciate" or "RapidSequenceParticleBeam" or "ChaosCondensedParticleBeam" or "FeintParticleBeam")
                && !(IsStormbloodUltimate && rule.Component is "P1MistralSongBoss" or "P1MistralSongAdds" or "Hatch" or "P3TempestWing" or "P3MegaflareTower" or "P3HeavensfallTowers" or "P5AhkMorn" or "P2HeavensfallDalamudDive" or "QuoteDalamudDive" or "P3EarthShaker")
                && !(IsTOP && rule.Component is "P1DiffuseWaveCannonKyrios" or "P1WaveCannonKyrios" or "SolarRayM" or "SolarRayF" or "P2OptimizedBladedance" or "P3HelloWorld" or "P3OversampledWaveCannon" or "P4WaveCannonProtean" or "P5SolarRay" or "P5DeltaOversampledWaveCannon" or "P5SigmaWaveCannon" or "P5SigmaHyperPulse" or "P5SigmaTowers" or "P5OmegaOversampledWaveCannon" or "P5OmegaBlaster" or "P6FlashGale" or "P6WaveCannonProteans" or "P6WaveCannonWildCharge")
                && !(IsDSW1 && rule.Component is "HolyShieldBash" or "HolyBladedance" or "HyperdimensionalSlash" or "ShiningBladeKnockback" or "ShiningBladeFlares" or "PureOfHeartBrightwing")
                && !(IsDSW2 && rule.Component is "AscalonMight" or "P2StrengthOfTheWard1LightningStorm" or "P2StrengthOfTheWard2SpreadStack" or "P2StrengthOfTheWard2Charges" or "P2StrengthOfTheWard2Towers" or "P2SanctityOfTheWard1Gaze" or "P2SanctityOfTheWard1Sever" or "P2SanctityOfTheWard1Hints" or "P2SanctityOfTheWard2HiemalStorm" or "P2SanctityOfTheWard2Towers1" or "P2SanctityOfTheWard2Towers2" or "P2SanctityOfTheWard2Knockback" or "P2UltimateEnd" or "P2Discomposed" or "P3DiveFromGrace" or "P3DarkdragonDiveCounter" or "P3SoulTether" or "P4Resentment" or "P4Hatebound" or "P4MirageDive" or "P4IntermissionBrightwing" or "P4IntermissionSkyblindBait" or "P4Haurchefant" or "P5Surrender" or "P5WrathOfTheHeavensSkywardLeap" or "P5WrathOfTheHeavensSpiralPierce" or "P5WrathOfTheHeavensChainLightning" or "P5WrathOfTheHeavensCauterizeBait" or "P5WrathOfTheHeavensAscalonsMercyRevealed" or "P5DeathOfTheHeavensGaze" or "P5DeathOfTheHeavensDooms" or "P5DeathOfTheHeavensLightningStorm" or "P5DeathOfTheHeavensHeavensflame" or "P5DeathOfTheHeavensMeteorCircle" or "P6HPCheck" or "P6Wyrmsbreath1" or "P6Wyrmsbreath2" or "P6WyrmsbreathTankbusterShared" or "P6WyrmsbreathTankbusterSolo" or "P6MortalVow" or "P6AkhAfah" or "P6HallowedPlume1" or "P6HallowedPlume2" or "P7PhaseChange" or "P6AkhMorn" or "P6SpreadingEntangledFlames" or "P6TouchdownCauterize" or "P6TouchdownPyretic" or "P6Enrage" or "P7Shockwave" or "P7AlternativeEnd" or "P7Trinity" or "P7AkhMornsEdge" or "P7MornAfahsEdge")
                && !(IsTEA && rule.Component is "P1FluidSwing" or "P1FluidStrike" or "P1Cascade" or "P1Embolus" or "P1ProteanWaveLiquidInvisFixed" or "P1ProteanWaveLiquidInvisBaited" or "P1ProteanWaveTornadoVisBait" or "P1ProteanWaveTornadoInvis" or "P1JagdDolls" or "P1Drainage" or "P2IntermissionLimitCut" or "P3WormholeLimitCut" or "P2Drainage" or "P2Flarethrower" or "P2PropellerWind" or "P2SuperJump" or "P3ChasteningHeat" or "P3DivineSpear" or "P3TemporalStasis" or "P3Inception1" or "P3Inception2" or "P3Inception4Cleaves" or "P3WormholeRepentance" or "P4FinalWordDebuffs" or "P4OrdainedPunishment" or "P4FateCalibrationBetaJJump" or "P4FateCalibrationBetaDebuffs" or "P2DoubleRocketPunch" or "P4OrdainedCapitalPunishment")
                && !(IsEndwalkerSavage && rule.Component is "AetherExplosion" or "Flails" or "Intemperance" or "DoubledImpact" or "Cataract" or "ChannelingFlow" or "Coherence" or "Dissociation" or "HeatOfCondemnation" or "BirdTether" or "FledglingFlight" or "StormsOfAsphodelos" or "SunshadowTether" or "ElementalBelone" or "Pinax" or "Shift" or "HellsSting" or "WreathOfThorns1" or "WreathOfThorns2" or "WreathOfThorns3" or "WreathOfThorns4" or "DemigodDouble" or "RubyGlow4" or "RubyGlow6" or "Synergy" or "Transmission" or "PteraIxou" or "DispersedCondensedAero" or "ForbiddenFruit1" or "ForbiddenFruit2" or "ForbiddenFruit3" or "ForbiddenFruit4" or "ForbiddenFruit5" or "ForbiddenFruit6" or "ForbiddenFruit7" or "ForbiddenFruit8" or "ForbiddenFruit9" or "ForbiddenFruit10" or "SunforgeCenterHint" or "SunforgeSidesHint" or "BlazingFootfalls" or "EndOfDaysTethered"
                    or "DualityOfDeath" or "DualspellFire" or "DualspellLightning" or "ArchaicRockbreakerPairs" or "ArchaicDemolish" or "LevinstrikeSummoningIcemeld" or "LevinstrikeSummoningFiremeld" or "BeastlyBile" or "Thunderbolt" or "EclipticMeteor" or "ChimericSuccession"
                    or "SoulGrasp" or "DividingWings" or "SteelWebStack" or "Silkspit" or "DaemoniacBonds" or "PandaemoniacMeltdown"
                    or "Styx" or "JuryOverrulingProtean" or "InevitableLawSentence" or "UpheldOverruling" or "BlindingLight"
                    or "Glaukopis" or "WhiteFlame" or "EngravementOfSoulsTethers" or "EngravementOfSoulsTowers" or "EngravementOfSouls1Spread"
                    or "SuperchainTheory1" or "SuperchainTheory2A" or "SuperchainTheory2B"
                    or "EngravementOfSouls2Lines" or "EngrameventOfSouls2Spread" or "Dialogos"
                    or "EngravementOfSouls3Shock" or "EngravementOfSouls3Spread" or "EngravementOfSouls3Hints"
                    or "Palladion" or "PalladionArena" or "PalladionShockwave" or "PalladionStack" or "PalladionWhiteFlame"
                    or "PalladianGrasp" or "MissingLink" or "DivineExcoriation" or "UltimaBlow"
                    or "ClassicalConcepts1" or "ClassicalConcepts2" or "PalladianRayBait"
                    or "CaloricTheory1Part1" or "CaloricTheory1Part2" or "CaloricTheory1Part3"
                    or "CaloricTheory2Part1" or "CaloricTheory2Part2" or "EkpyrosisSpread" or "Pangenesis" or "FactorIn")
                && !(IsFRU && rule.Component is "P1CyclonicBreakSpreadStack" or "P1CyclonicBreakProtean" or "P1CyclonicBreakAIBait" or "P1CyclonicBreakAIDodgeSpreadStack" or "P1CyclonicBreakAIDodgeRest" or "P1PowderMarkTrail" or "P1UtopianSkySpreadStack" or "P1UtopianSkyAIInitial" or "P1UtopianSkyAIResolve" or "P1Blastburn" or "P1BoundOfFaith" or "P1BoundOfFaithAIKnockback" or "P1BoundOfFaithAIStack" or "P1FallOfFaith" or "P1Explosion"
                    or "P2QuadrupleSlap" or "P2FrigidStone" or "P2DiamondDustHouseOfLight" or "P2DiamondDustSafespots" or "P2HeavenlyStrike" or "P2ThinIce" or "P2SinboundHoly" or "P2ShiningArmor" or "P2HallowedRay" or "P2MirrorMirrorHouseOfLight" or "P2MirrorMirrorBanish" or "P2LightRampant" or "P2LuminousHammer" or "P2BrightHunger1" or "P2LightRampantAITowers" or "P2PowerfulLight" or "P2LightRampantAIStackPrepos" or "P2LightRampantAIStackResolve" or "P2LightRampantAIOrbs" or "P2BrightHunger2" or "P2LightRampantBanish" or "P2HouseOfLightBoss" or "P2AbsoluteZero" or "P2SwellingFrost" or "P2Intermission"
                    or "P3Junction" or "P3UltimateRelativity" or "P3UltimateRelativityDarkFireUnholyDarkness" or "P3UltimateRelativitySinboundMeltdownBait" or "P3UltimateRelativityShadoweye" or "P3ShellCrusher" or "P3BlackHalo" or "P3ApocalypseDarkWater" or "P3ApocalypseSpiritTaker" or "P3ApocalypseDarkEruption" or "P3ApocalypseAIWater1" or "P3ApocalypseAIWater2" or "P3ApocalypseAIWater3" or "P3DarkestDanceBait" or "P3DarkestDanceKnockback"
                    or "P4Preposition" or "P4FragmentOfFate" or "P4MornAfahHPCheck" or "P4DarklitDragonsong" or "P4DarklitDragonsongBrightHunger" or "P4DarklitDragonsongPathOfLight" or "P4DarklitDragonsongSpiritTaker" or "P4DarklitDragonsongDarkWater" or "P4SomberDance" or "P4AkhMorn" or "P4MornAfah" or "P4CrystallizeTime" or "P4CrystallizeTimeDragonHead" or "P4CrystallizeTimeDarkWater" or "P4CrystallizeTimeDarkEruption" or "P4CrystallizeTimeDarkAero" or "P4CrystallizeTimeUnholyDarkness" or "P4CrystallizeTimeQuietus" or "P4CrystallizeTimeHints" or "P4CrystallizeTimeRewind" or "P4CrystallizeTimeSpiritTaker"
                    or "P5AkhMorn" or "P5ParadiseRegainedTowers" or "P5ParadiseRegainedBaits" or "P5ParadiseLost")
                && !(IsDMU && rule.Component is "RevoltingRuinIII" or "GravenImage" or "StackSpreadOrbs" or "WaveCannon" or "WaveCannonTowers" or "DoubleTroubleTrapStacks" or "DoubleTroubleTrapKnockback" or "LightOfJudgment" or "HyperDrive" or "Gravitas" or "GravitasPuddles" or "TeleTrouncing" or "GravenImage3" or "Gaze"
                    or "UltimateEmbrace" or "Forsaken" or "ForsakenShapes" or "PathOfLight" or "ForsakenBaitsSpreadStacks" or "ForsakenBaitsBossClones" or "ForsakenBaitsCone" or "ForsakenSolverSet1" or "ForsakenSolverSet2" or "AllThingsEnding" or "LightOfJudgmentP2" or "WingsOfDestructionTB"
                    or "AeroIIIAssault" or "TheDecisiveBattle" or "BowelsOfAgony" or "Crystals" or "FireCrystal" or "WaterCrystal" or "ThunderIIITB" or "UmbraSmash" or "UltimaBlaster" or "UltimaBlasterLimitCut" or "HeadTailWind" or "Cyclone" or "EarthquakeRaidwide" or "KefkaMax" or "SlapHappyBaits" or "BlackHole" or "WhiteHole" or "P3Blizzard" or "KnockDown" or "StompAMole" or "P3BlizzardMove" or "P3Enrage"
                    or "GrandCrossOrder" or "TsunamiInfernoOrder" or "GrandCrossRaidwide" or "TsunamiRaidwide" or "InfernoRaidwide" or "AntiLight" or "ForkedWater" or "AccelerationBomb" or "CursedShriek" or "KefkaOrder" or "Inferno" or "UltimaUpsurge" or "Tsunami"
                    or "UltimaRepeater" or "FellForces" or "ChaoticFloodStack" or "MaddeningOrchestra" or "ChaoticFlareTB" or "ChaoticHolyFlareDiffusion" or "Celestriad" or "StrayEntropy" or "P5ForsakenBait" or "P5ForsakenRaidWide" or "P5ForsakenStack")
                && Visible(viewer).Any(a => a.Cast.Rule == rule && a.Risky && a.Cast.Contains(viewer.Actor.Position)))
                yield return new(IsByregot && rule.Component == "HammersCells" ? "GTFO from dangerous tile!"
                    : IsEx3QueenEternal && rule.Component == "VirtualShiftIce" ? "GTFO from broken bridge!"
                    : IsP12S1Athena && rule.Component == "PalladionDestroyPlatforms" ? "Go to safe platform!"
                    : (IsEx3QueenEternal && rule.Component == "DimensionalDistortion")
                        || (IsNophica && rule.Component == "SowingCircle" || IsMerchantsTale && rule.Component is "Pyromagicks" or "CeaselessCurrent" || (IsAd01Darya || IsC01AmtDarya) && rule.Component == "CeaselessCurrent" || (IsLlymlaen && rule.Component == "SurgingWaveFrothingSea") || (IsOschon && rule.Component == "P2ArrowTrail") || (IsEulogia && rule.Component == "AsAboveSoBelow")) ? "GTFO from exaflare!"
                    : IsByregot && rule.Component == "Reproduce" || IsThaliak && rule.Component == "RheognosisCrash" ? "GTFO from exaflare!"
                    : rule.Kind == BozjaRuleKind.ArtChase || (IsBozjaDuelP2 && rule.Component is "MagitekCannonChase" or "ProactiveMunition") || (IsEx7Zeromus && rule.Component == "Nox") || (IsEx8Enuo && rule.Component == "NaughtHunts") ? "GTFO from chasing aoe!"
                    : rule.Kind == BozjaRuleKind.DeadLeaves ? "Go to different color!"
                    : rule.Kind is BozjaRuleKind.Exaflare or BozjaRuleKind.PhantomExaflare or BozjaRuleKind.DiabloNox || IsFalseIdol && rule.Component == "LighterNoteExaflare" || IsBlackRegiment && rule.Component == "ChocoSlaughter" || IsCompanyOfStone && rule.Component == "DualfistFlurry" || IsAlZahbi && rule.Component == "DanceToDust" || IsSilkie && rule.Component is "EasternEwers" or "PuffAndTumble" || IsGeryon && rule.Component == "RollingBoulder" || IsRokkonMoko && rule.Component is "SpearmanOrdersFast" or "SpearmanOrdersSlow" or "UpwellRest" || IsEaldnarche && rule.Component == "GaeaStream" || IsPrishe && rule.Component == "BanishStorm" || IsShadowLord && rule.Component == "UmbraSmash" || IsBozjaDuel && rule.Component is "NaturesBlood" or "SmallGigaTempest" or "LargeGigaTempest" or "RuinationExaflare" || IsC02Amr && rule.Component == "CloudToGround" || IsEx6Byakko && rule.Component == "HundredfoldHavoc" || (IsP7SAgdistis && rule.Component == "BladesOfAttis") || (IsP12S2PallasAthena && rule.Component == "EkpyrosisExaflare") || (IsUCOB && rule.Component == "P5Exaflare") || (IsTOP && rule.Component == "P6WaveCannonExaflare") || (IsDSW2 && rule.Component == "P7ExaflaresEdge") || (IsFRU && rule.Component is "P4CrystallizeTimeTidalLight" or "P5FulgentBlade") || (IsDMU && rule.Component == "StrayApocalypse") ? "GTFO from exaflare!"
                    : IsMightiest && rule.Component == "MagitekMissile" || IsMustadio && rule.Component == "LegShot"
                        || IsSuperiorFlight && rule.Component is "IncendiaryBombing" or "IncendiaryBarrage"
                        || (IsLightArtillery || IsFatherFirst || IsImmaculateWarrior) && rule.Component == "FireVoidzone"
                        || IsPhronesis && rule.Component == "Hollow"
                        || IsGladiator && rule.Component == "BitingWindSmall" || IsSilkie && rule.Component == "SpotRemover" || IsGeryon && rule.Component == "RunawaySludge"
                        || IsVampNormal && rule.Component is "NeckBiter" or "CoffinMaker"
                        || IsRokkonYozakura && rule.Component is "Mudrain" or "AccursedSeedling" or "Witherwind"
                        || IsRokkonShishio && rule.Component == "Reisho2"
                        || IsMerchantsTale && rule.Component is "AiryBubbles" or "SirenSphere"
                        || IsCrescentMouths && rule.Component == "VenomPuddles"
                        || IsCrescentCursed && rule.Component == "ZombieGas"
                        || IsEaldnarche && rule.Component == "Tornado"
                        || IsAd01Pari && rule.Component == "SparkPuddle"
                        || IsAd01Sword && rule.Component == "EchoingHushPuddle"
                        || IsDuel3Sartauvoir && rule.Component == "SearingWind"
                        || IsBozjaDuelP2 && rule.Component is "MagitekCannonVoidzone" or "RightArmRayVoidzone"
                        || IsEx6Byakko && rule.Component is "UnrelentingAnguish" or "AratamaPuddleVoidzone" or "VacuumClaw"
                        || (IsEx4Barbariccia && rule.Component == "StiffBreeze")
                        || (IsEx5Rubicante && rule.Component == "ArchInferno")
                        || (IsEx3QueenEternal && rule.Component == "AeroquellTwister")
                        || (IsEx8Enuo && rule.Component == "VacuumAOE")
                        || (IsM02SHoneyBLovely && rule.Component == "PoisonStingVoidzone")
                        || (IsM10STheXtremes && rule.Component is "FlameFloaterPuddle" or "AlleyOopInfernoPuddle" or "CutbackBlazePuddle" or "PyrorotationPuddle" or "BlastingSnapPuddle")
                        || (IsM11STheTyrant && rule.Component == "AtomicImpactVoidZones")
                        || (IsP3SPhoinix && rule.Component == "TwisterVoidzone")
                        || (IsP9SKokytos && rule.Component == "Charibdys")
                        || (IsP10SPandaemonium && rule.Component == "PartedPlumesVoidzone")
                        || (IsP12S1Athena && rule.Component == "PalladionVoidzone")
                        || (IsUCOB && rule.Component is "P1LiquidHell" or "LiquidHell" or "P2Hypernova" or "P3EarthShakerVoidzone")
                        || (IsTOP && rule.Component == "P3IntermissionVoidzone")
                        || (IsDSW2 && rule.Component is "P2SanctityOfTheWard2VoidzoneFire" or "P2SanctityOfTheWard2VoidzoneIce" or "P5WrathOfTheHeavensLiquidHeaven" or "P6AkhMornVoidzone")
                        || (IsFRU && rule.Component is "P2HiemalRay" or "P2SinboundHolyVoidzone")
                        || (IsDMU && rule.Component == "BlackHoleActors")
                        || rule.Kind is BozjaRuleKind.Pheromones or BozjaRuleKind.Juice or BozjaRuleKind.ShockSphere ? "GTFO from voidzone!"
                        : IsM01SBlackCat && rule.Component == "ElevateAndEviscerateShockwave" ? "GTFO from shockwave!"
                        : (IsUCOB && rule.Component is "P1Twister" or "Twister" or "P3Twister") || (IsDSW2 && rule.Component == "P5WrathOfTheHeavensTwister") ? "GTFO from twister!"
                        : IsDSW2 && rule.Component == "P2StrengthOfTheWard1SpiralThrust" ? "GTFO from charge aoe!"
                        : IsDSW2 && rule.Component == "P2SanctityOfTheWard1Flares" ? "GTFO from charges and spheres!" : "GTFO from aoe!");
            foreach (var hint in CrescentCursedHints(viewer, rule)) yield return hint;
            foreach (var hint in CrescentFoliosHints(viewer, rule)) yield return hint;
            foreach (var hint in CrescentProjectionHints(viewer, rule)) yield return hint;
            foreach (var hint in ForkedNormalAevisHints(viewer, rule)) yield return hint;
            foreach (var hint in CrescentDisplacementHints(viewer, rule)) yield return hint;
            if (rule.Kind == BozjaRuleKind.Meteor && Meteors.Count > 0 && meteorOrigin is { } origin
                && !Meteors[0].Contains(viewer.Actor.Position) && DistanceSquared(viewer.Actor.Position, origin) < 900)
                yield return new("Hide behind obstacle!");
            if (rule.Kind == BozjaRuleKind.CrystalSight && crystalSights.TryGetValue(rule, out var sight)
                && sight.Safezones.FirstOrDefault() is { } safe && sight.Origin is { } sightOrigin
                && !safe.Contains(viewer.Actor.Position) && DistanceSquared(viewer.Actor.Position, sightOrigin) < (IsIrminsul ? 4900 : 3600))
                yield return new("Hide behind obstacle!");
            if (rule.Kind == BozjaRuleKind.LunarCry && lunarSight.Safezones.FirstOrDefault() is { } lunarSafe
                && lunarSight.Origin is { } lunarOrigin && !lunarSafe.Contains(viewer.Actor.Position)
                && DistanceSquared(viewer.Actor.Position, lunarOrigin) < 6400)
                yield return new("Hide behind obstacle!");
            if (rule.Kind == BozjaRuleKind.BracingWind && BracingMovements(viewer).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
            if (rule.Kind == BozjaRuleKind.CrystalSpread && IsCrystalSpreadTarget(viewer))
                yield return new("Spread, avoid intersecting cage hitboxes!");
            if (rule.Kind == BozjaRuleKind.Spread)
                foreach (var hint in SpreadHints(viewer, rule)) yield return hint;
            if (rule.Kind == BozjaRuleKind.Hailfire)
            {
                var active = Hailfires.Where(b => !b.Source.Actor.Dead).ToArray();
                if (active.Any(b => b.Target.Actor.Id == viewer.Actor.Id
                    && Party.Any(p => p.EntityId != b.Target.Actor.Id
                        && Actors.GetValueOrDefault(p.EntityId) is { Actor.Dead: false } member
                        && HornView(b).Contains(member.Actor.Position))))
                    yield return new("Bait away from raid!");
                if (active.Any(b => b.Target.Actor.Id != viewer.Actor.Id && HornView(b).Contains(viewer.Actor.Position)))
                    yield return new("GTFO from baited aoe!");
            }
            if (rule.Component == "GraspingRancor" && list.Length > 0 && Hand(viewer) is { } hand)
            {
                var shouldFreeze = DungeonSourceGeometry.Contains(rule.Shape!, list[0].Origin, 0, hand.Actor.Position);
                var frozen = hand.Tether?.Id == 2;
                yield return new(shouldFreeze ? "Face the hand!" : "Look away from hand and kite into safezone!",
                    shouldFreeze != frozen);
            }
            if (rule.Kind == BozjaRuleKind.Stack)
                foreach (var hint in StackHints(viewer, rule)) yield return hint;
            if (rule.Kind == BozjaRuleKind.BombStack)
            {
                if (list.Any(s => DistanceSquared(s.Target!.Actor.Position, StackCenter(s)) <= 36))
                    yield return new("Touch bomb when ready to resolve stack!");
                else
                    foreach (var hint in StackHints(viewer, rule)) yield return hint;
            }
            if (rule.Kind == BozjaRuleKind.Cleave && FireCleaves().Any(c => !ReferenceEquals(c.Target, viewer)
                && c.Contains(DungeonEncounter.QuantizedDungeonPosition(viewer.Actor.Position))))
                yield return new("GTFO from cleave!");
            if (rule.Kind == BozjaRuleKind.LightningRod)
                foreach (var hint in MineHints(viewer)) yield return hint;
            if (rule.Kind == BozjaRuleKind.Rush)
                foreach (var hint in RushHints(viewer)) yield return hint;
            if (rule.Kind == BozjaRuleKind.Horn)
                foreach (var hint in HornHints(viewer)) yield return hint;
            if (rule.Kind == BozjaRuleKind.ChargeTether)
                foreach (var hint in SteelHints(viewer)) yield return hint;
            if (rule.Kind is BozjaRuleKind.ForwardKnockback or BozjaRuleKind.SideKnockback
                && CavalryMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
            if (rule.Kind is BozjaRuleKind.Gaze or BozjaRuleKind.CastGaze or BozjaRuleKind.SeekerMoon && Eyes.FirstOrDefault(e =>
                (rule.Kind != BozjaRuleKind.CastGaze || e.Rule == rule) &&
                DistanceSquared(e.Position, viewer.Actor.Position) <= e.Range * e.Range && EyeDanger(e, viewer.Actor)) is { } eye)
                yield return new(eye.Inverted ? "Face the eye!" : "Turn away from gaze!");
            if (rule.Kind == BozjaRuleKind.Wind && WindMovements(viewer).Any(m => !Arena.Contains(m.To, 0)))
                yield return new("About to be knocked into danger!");
            if (!IsFire && !rule.GlobalHint && list.Length > 0 && rule.Kind == BozjaRuleKind.Raidwide) yield return new(rule.Hint ?? "Raidwide", false);
            if (!IsMerchantSword && !rule.GlobalHint && list.Length > 0 && rule.Kind == BozjaRuleKind.Tankbuster) yield return new("Tankbuster", false);
            if (rule.Kind != BozjaRuleKind.Tower || list.Length == 0) continue;
            if (IsVirtue && (VirtueTethers(rule).Count == 0
                || VirtueTethers(rule).Any(t => ReferenceEquals(t.Target, viewer)))) continue;
            if (VirtueInvalidTower(rule))
            {
                if (list.Any(t => !Soakers(t).Contains(viewer) && Inside(t, viewer)))
                    yield return new("GTFO from tower!");
                continue;
            }
            if (list.Any(t => !CanSoak(t, viewer) && Inside(t, viewer)))
                yield return new("GTFO from tower!");
            else if (list.FirstOrDefault(t => CanSoak(t, viewer) && Inside(t, viewer)) is { } own)
            {
                var count = NumInside(own);
                if (count < TowerMinimum(own)) yield return new("Too few soakers in the tower!");
                else if (count > TowerMaximum(own)) yield return new("Too many soakers in the tower!");
                else yield return new("Soak the tower!", false);
            }
            else if (list.Any(t => CanSoak(t, viewer) && NumInside(t) < TowerMaximum(t)))
                yield return new("Soak the tower!");
        }
    }

    internal IEnumerable<string> GlobalHints()
    {
        if (!Active) yield break;
        if (IsEndwalkerMsqSolo) { foreach (var hint in EndwalkerMsqSoloGlobalHints()) yield return hint; yield break; }
        if (IsQuestBossWave1) { foreach (var hint in QuestBossWave1GlobalHints()) yield return hint; yield break; }
        if (IsQuestBossWave2A) { foreach (var hint in QuestBossWave2AGlobalHints()) yield return hint; yield break; }
        if (IsQuestBossWave2B) { foreach (var hint in QuestBossWave2BGlobalHints()) yield return hint; yield break; }
        if (IsQuestBossWave2C) { foreach (var hint in QuestBossWave2CGlobalHints()) yield return hint; yield break; }
        if (IsThorneKnight && ThorneInputError != null) yield return ThorneInputError;
        if (IsVariantDrakes) yield return "Order: Fater -> mother -> brother -> sister -> drakeling";
        if (IsArdbert && ArdbertInputError is { } ardbertError) yield return ardbertError;
        if (IsSuperiorFlight && (SuperiorOutputError ?? SuperiorInputError) is { } superiorError) yield return superiorError;
        if (IsRobots && (RobotNavigationError ?? RobotHintError) is { } robotError) yield return robotError;
        if (IsFire)
        {
            _ = FireHotViews().ToArray();
            if (FireNavigationError != null) yield return FireNavigationError;
            if (FireDrawingError != null && FireDrawingError != FireNavigationError) yield return FireDrawingError;
        }
        foreach (var rule in ActiveRules)
        {
            if (!Cll1OutputEnabled(rule) || !Cll4OutputEnabled(rule)) continue;
            if (IsZeless && rule.Component == "FiresteelFracture" && zelessBaits.Count != 0) yield return "Tankbuster cleave";
            if (IsAlexanderA32 && rule.Component == "DivineBolt" && alexanderBolts.Count != 0) yield return "Tankbuster cleave";
            if (IsShinryuParadox && rule.Component == "GyreCharge" && shinryuGyreChargeActivation != default) yield return "Raidwide";
            if (IsKamlanaut && rule.Component == "PrincelyBlow" && kamlanautPrincelyBaits.Count != 0) yield return "Tankbuster cleave";
            if (IsKamlanaut && rule.Component == "TranscendentUnion" && kamlanautTranscendentActivation != default) yield return "Raidwide x7";
            if (IsFaithboundKirin && rule.Component == "Bury" && kirinBuryTargets.Count != 0) yield return "Tankbuster";
            if (IsFaithboundKirin && rule.Component == "Shockwave" && kirinShockwaveActivation != default) yield return "Raidwide";
            if (IsEaldnarche && rule.Component == "UranosCascade" && ealdUranosBaits.Count != 0) yield return "Tankbuster cleave";
            if (IsEaldnarche && rule.Component == "EmpyrealVortexRW" && ealdEmpyrealRwActivation != default) yield return "Raidwide x5";
            if (IsArkAngels && rule.Component == "Cloudsplitter" && arkCloudsplitters.Count != 0) yield return "Tankbuster cleave";
            foreach (var hint in Cll1GlobalHints(rule)) yield return hint;
            foreach (var hint in CrescentAppallingHints(rule)) yield return hint;
            if (IsNoiseComplaint && rule.Component == "RushingRumbleRampage" && CrescentNoise.ShowBait) yield return "Follow the charge!";
            if (IsCrescentCE && CrescentRaidwides.ContainsKey(rule)) yield return rule.Hint ?? "Raidwide";
            if (IsFlameOfDusk && rule.Component == "MoltKB" && CrescentMolt.Order is { } moltOrder) yield return moltOrder;
            if (IsFlameOfDusk && rule.Component == "MoltAOEs" && CrescentMolt.InputError is { } moltError) yield return moltError;
            if (IsQuestControl && rule.Component is "NinefoldCurse" or "VoidEvocation" or "CursedNoise" or "AethericBurst" && ControlRaidwide != default) yield return "Raidwide";
            if (IsAndromalius && rule.Component == "Decay" && Casts.FirstOrDefault(c => c.Rule == rule) is { } decay)
            {
                var remaining = decay.Source.RawCast is { } raw ? BurnRawTotal(raw) + .3f - decay.Source.RawElapsed : 0;
                yield return $"Kill the Voidskipper! {remaining:f1}s left";
            }
            if (IsHunterQuest && rule.Component == "Fetters" && ControlEnemies(0x4204).FirstOrDefault() is { Actor.Dead: false }) yield return "Destroy fetters on Kuiyki!";
            if (IsTturuhhetso && rule.Component == "OrbCollecting" && TturuhhetsoOrbs.Any()) yield return "Soak the orbs!";
            if (IsNaldthal && rule.Component == "FortuneFluxOrder" && NaldthalOrder.Order() is { } naldthalOrder) yield return naldthalOrder;
            if (IsNaldthal && rule.Component == "TippedScales" && NaldthalScales.Hint(Center) is { } naldthalScales) yield return naldthalScales;
            if (IsSuperiorFlight && rule.Component == "ManeuverMissileCommand" && SuperiorRaidwideActivation != default) yield return "Raidwide x3";
            if (rule.Kind == BozjaRuleKind.OwainCastHint && Casts.FirstOrDefault(c => c.Rule == rule) is { } timed)
            {
                var remaining = timed.Source.Cast is { } cast ? Total(cast) + .3f - timed.Source.Elapsed : 0;
                yield return $"Ivory Palm is enraging! {remaining:f1}s left";
            }
            if (rule.Kind == BozjaRuleKind.TimedCastHint && Casts.FirstOrDefault(c => c.Rule == rule) is { } raidenEnrage)
            {
                var remaining = raidenEnrage.Source.Cast is { } cast ? Total(cast) + .3f - raidenEnrage.Source.Elapsed : 0;
                yield return $"{rule.Hint} {remaining:f1}s left";
            }
            if (rule.Kind == BozjaRuleKind.DiabloOrbs && DiabloOrbs.Count > 0) yield return "Soak the orbs!";
            if (rule.Kind == BozjaRuleKind.SaunionMind && saunionOneMind)
                yield return $"Pull {Primary!.Actor.Name} & {Dawon?.Actor.Name} further apart!";
            if (rule.Kind == BozjaRuleKind.SaunionBait && Casts.Any(c => c.Rule == rule))
                yield return "Tankbuster cleave";
            if (rule.Kind == BozjaRuleKind.GallowsMarch && Primary?.Cast?.ActionId == 24096)
                yield return "Apply doom & march debuffs";
            if (rule.Kind == BozjaRuleKind.DahuBait && DahuBaits.Count > 0 && !IsByregot) yield return "Tankbuster cleave";
            if (IsByregot && rule.Component == "HammersSpire" && ByregotSpire?.Safespot != null)
                yield return "Prepare to go to upcoming safespot!";
            if ((IsRokkonGorai || IsEnenra || IsAlZahbi || IsTimesBygone || IsNaldthal || IsRhalgrDestroyer || IsAzeyma || IsFalseIdol || IsKnave || IsSuperiorFlight || IsVirtue || IsAegis || IsCompound && rule.Component == "R012LaserTB") && rule.Kind == BozjaRuleKind.CircleBait && Casts.Any(c => c.Rule == rule)) yield return "Tankbuster cleave";
            if (rule.Kind == BozjaRuleKind.SeekerIconBait && (IsDancingNormal || IsHoneyNormal || IsRokkonShishio || rule.Component == "MercifulArc" || IsHeavyFlight && rule.Component == "ManeuverHighPoweredLaser")
                && SeekerBaits.Any(b => b.Rule == rule)) yield return "Tankbuster cleave";
            if (IsRokkonYozakura && rule.Component == "GloryNeverlasting" && yozakuraTankbusters.Count != 0) yield return "Tankbuster";
            if (IsRokkonGorai && rule.Component == "Unenlightenment" && goraiRaidwide != default) yield return "Raidwide";
            if (IsHoneyNormal && rule.Component == "HoneyBLive" && HoneyLiveActivation != default) yield return "Raidwide";
            foreach (var hint in SugarGlobalHints(rule)) yield return hint;
            foreach (var hint in DaringGlobalHints(rule)) yield return hint;
            foreach (var hint in BlackCatGlobalHints(rule)) yield return hint;
            foreach (var hint in TyrantGlobalHints(rule)) yield return hint;
            foreach (var hint in LindwurmGlobalHints(rule)) yield return hint;
            foreach (var hint in DuelGlobalHints(rule)) yield return hint;
            foreach (var hint in CrescentSouthHornGlobalHints(rule)) yield return hint;
            foreach (var hint in C02AmrGlobalHints(rule)) yield return hint;
            foreach (var hint in C03AaiGlobalHints(rule)) yield return hint;
            foreach (var hint in C01AmtGlobalHints(rule)) yield return hint;
            foreach (var hint in AllianceFinishGlobalHints(rule)) yield return hint;
            foreach (var hint in DrsPart1GlobalHints(rule)) yield return hint;
            foreach (var hint in DrsPart2GlobalHints(rule)) yield return hint;
            foreach (var hint in StormbloodExtremeGlobalHints(rule)) yield return hint;
            foreach (var hint in EndwalkerExtremeGlobalHints(rule)) yield return hint;
            foreach (var hint in ForkedNormalIndexGlobalHints(rule)) yield return hint;
            foreach (var hint in ForkedBloodGlobalHints(rule)) yield return hint;
            foreach (var hint in DawntrailSavageGlobalHints(rule)) yield return hint;
            foreach (var hint in DawntrailChaoticGlobalHints(rule)) yield return hint;
            foreach (var hint in StormbloodUltimateGlobalHints(rule)) yield return hint;
            foreach (var hint in EndwalkerSavageGlobalHints(rule)) yield return hint;
            if (IsShishuChochin && rule.Component == "Lanterns")
                yield return "To unlock path 12, pull the ghosts to the marked spots\nand kill them one at a time while they face a lantern.";
            if (IsFafnir && rule.Component == "HurricaneWingRW" && fafnirHurricaneRwAct != default) yield return "Raidwide x9";
            if (IsInfernalShadow && rule.Component == "Hellfire" && InfernalHellfire != default) yield return "Raidwide";
            if (IsBomberNormal && rule.Component == "LitFuse" && bomberFuses.Count != 0
                && Towers.Any(t => t.Rule.Component == "BarbarousBarrageTower"))
                yield return "Don't panic! AOEs start resolving 3.8s after towers.";
            if (rule.GlobalHint && Casts.Any(c => c.Rule == rule))
                yield return rule.Hint ?? (rule.Kind == BozjaRuleKind.Tankbuster ? "Tankbuster" : "Raidwide");
            if (IsFire && rule.Kind == BozjaRuleKind.Raidwide && Casts.Any(c => c.Rule == rule))
                yield return rule.Hint ?? "Raidwide";
            if (rule.Kind == BozjaRuleKind.DelayedTankbuster && DelayedHits.Count > 0) yield return "Tankbuster";
            if (rule.Kind == BozjaRuleKind.DelayedRaidwide && WildBoltActivation != default) yield return "Raidwide";
            if (rule.Kind == BozjaRuleKind.Horn && Horns.Count > 0) yield return "Tankbuster cleave";
            if (rule.Kind == BozjaRuleKind.Juice && MissingJuicePositionCount > 0)
                yield return "地面效果缺少目标位置，未生成预测";
            if (rule.Kind == BozjaRuleKind.Exaflare && ExaflareErrors > 0)
                yield return $"地火效果未匹配队列：{ExaflareErrors}";
            if (rule.Kind == BozjaRuleKind.Exaflare && MissingExaflarePosition > 0)
                yield return $"地火效果缺少区域坐标：{MissingExaflarePosition}";
            if (rule.Kind == BozjaRuleKind.LightningClap && MissingLightningPosition > 0)
                yield return $"落雷效果缺少区域坐标：{MissingLightningPosition}";
            if (rule.Kind is BozjaRuleKind.CastHint or BozjaRuleKind.Interrupt && Casts.Any(c => c.Rule == rule))
                yield return rule.Kind == BozjaRuleKind.Interrupt ? interruptHints.GetValueOrDefault(rule, "Interrupt!") : rule.Hint ?? "Set hp to 1";
            if (rule.Kind == BozjaRuleKind.Enrage && Casts.FirstOrDefault(c => c.Rule == rule) is { } enrage)
            {
                var remaining = enrage.Source.Cast is { } spell ? Total(spell) + .3f - enrage.Source.Elapsed : 0;
                yield return $"Enrage! {remaining:f1}s left";
            }
        }
    }

    internal IEnumerable<BozjaZone> Navigation(BozjaActor viewer)
    {
        if (IsForkedNormalSword) { foreach (var zone in ForkedSwordNavigation()) yield return zone; yield break; }
        if (IsForkedNormalIndex) { foreach (var zone in ForkedNormalIndexNavigation(viewer)) yield return zone; yield break; }
        if (IsEndwalkerMsqSolo) { foreach (var zone in EndwalkerMsqSoloNavigation(viewer)) yield return zone; yield break; }
        if (IsQuestBossWave1) { foreach (var zone in QuestBossWave1Navigation(viewer)) yield return zone; yield break; }
        if (IsQuestBossWave2A) { foreach (var zone in QuestBossWave2ANavigation(viewer)) yield return zone; yield break; }
        if (IsQuestBossWave2B) { foreach (var zone in QuestBossWave2BNavigation(viewer)) yield return zone; yield break; }
        if (IsQuestBossWave2C) { foreach (var zone in QuestBossWave2CNavigation(viewer)) yield return zone; yield break; }
        if (!Active) yield break;
        if (IsSuperiorFlight)
        {
            PrepareSuperiorOutputs(viewer);
            if (SuperiorOutputError != null) yield break;
        }
        if (IsRobots && RobotNavigationError != null) yield break;
        if (IsFire && FireNavigationError != null) yield break;
        foreach (var rule in ActiveRules)
        {
            if (!Cll1OutputEnabled(rule) || !Cll4OutputEnabled(rule)) continue;
            if (IsCriterionTrash && rule.Component == "BladeOfTheTengu")
                foreach (var cast in Casts.Where(c => c.Rule == rule))
                    yield return new($"criterion/blade/{cast.Generation}", rule.Component, cast.Activation,
                        cast.Shape, cast.Origin, cast.Rotation);
            foreach (var aoe in CriterionFrontVisible(rule))
                yield return new($"criterion/front/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                    aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            foreach (var zone in ForkedNormalAevisNavigation(viewer, rule)) yield return zone;
            foreach (var zone in AlthykNavigation(viewer, rule)) yield return zone;
            foreach (var zone in ZelessNavigation(viewer, rule)) yield return zone;
            foreach (var zone in GladiatorNavigation(rule)) yield return zone;
            foreach (var zone in SilkieNavigation(viewer, rule)) yield return zone;
            foreach (var zone in GeryonNavigation(viewer, rule)) yield return zone;
            foreach (var zone in MokoNavigation(rule)) yield return zone;
            foreach (var zone in ShishioNavigation(viewer, rule)) yield return zone;
            foreach (var zone in GoraiNavigation(viewer, rule)) yield return zone;
            foreach (var zone in YozakuraNavigation(viewer, rule)) yield return zone;
            foreach (var zone in EnenraNavigation(rule)) yield return zone;
            foreach (var zone in MerchantObjectNavigation(viewer, rule)) yield return zone;
            foreach (var zone in MerchantsNavigation(rule)) yield return zone;
            foreach (var zone in HoneyNavigation(rule)) yield return zone;
            foreach (var zone in VampNavigation(rule)) yield return zone;
            foreach (var zone in SugarNavigation(rule)) yield return zone;
            foreach (var zone in DaringNavigation(viewer, rule)) yield return zone;
            foreach (var zone in BlackCatNavigation(viewer, rule)) yield return zone;
            foreach (var zone in TyrantNavigation(viewer, rule)) yield return zone;
            foreach (var zone in LindwurmNavigation(viewer, rule)) yield return zone;
            foreach (var zone in ShantotoNavigation(viewer, rule)) yield return zone;
            foreach (var zone in AlexanderNavigation(viewer, rule)) yield return zone;
            foreach (var zone in PromathiaNavigation(viewer, rule)) yield return zone;
            foreach (var zone in ShinryuNavigation(viewer, rule)) yield return zone;
            foreach (var zone in UltimaNavigation(viewer, rule)) yield return zone;
            foreach (var zone in KamlanautNavigation(viewer, rule)) yield return zone;
            foreach (var zone in KirinNavigation(rule)) yield return zone;
            foreach (var zone in EaldNavigation(viewer, rule)) yield return zone;
            foreach (var zone in PrisheNavigation(viewer, rule)) yield return zone;
            foreach (var zone in FafnirNavigation(viewer, rule)) yield return zone;
            foreach (var zone in ArkAngelsNavigation(viewer, rule)) yield return zone;
            foreach (var zone in ShadowLordNavigation(viewer, rule)) yield return zone;
            foreach (var zone in DuelNavigation(viewer, rule)) yield return zone;
            foreach (var zone in CrescentSouthHornNavigation(viewer, rule)) yield return zone;
            foreach (var zone in Ad01PariNavigation(viewer, rule)) yield return zone;
            foreach (var zone in Ad01DaryaNavigation(viewer, rule)) yield return zone;
            foreach (var zone in Ad01SwordNavigation(viewer, rule)) yield return zone;
            foreach (var zone in AllianceFinishNavigation(viewer, rule)) yield return zone;
            foreach (var zone in DrsPart1Navigation(viewer, rule)) yield return zone;
            foreach (var zone in DrsPart2Navigation(viewer, rule)) yield return zone;
            foreach (var zone in StormbloodExtremeNavigation(viewer, rule)) yield return zone;
            foreach (var zone in EndwalkerExtremeNavigation(viewer, rule)) yield return zone;
            foreach (var zone in ForkedBloodNavigation(viewer, rule)) yield return zone;
            foreach (var zone in DawntrailSavageNavigation(viewer, rule)) yield return zone;
            foreach (var zone in DawntrailChaoticNavigation(viewer, rule)) yield return zone;
            foreach (var zone in StormbloodUltimateNavigation(viewer, rule)) yield return zone;
            foreach (var zone in EndwalkerSavageNavigation(viewer, rule)) yield return zone;
            foreach (var zone in DancingNavigation(rule)) yield return zone;
            foreach (var zone in BruteNavigation(viewer, rule)) yield return zone;
            foreach (var zone in HowlingNavigation(viewer, rule)) yield return zone;
            foreach (var zone in BomberNavigation(viewer, rule)) yield return zone;
            foreach (var aoe in InfernalVisible(rule).Where(a => a.Risky))
                yield return new($"infernal/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            foreach (var zone in SwordNavigation(viewer, rule)) yield return zone;
            foreach (var zone in LightNavigation(rule)) yield return zone;
            foreach (var zone in HeavyNavigation(rule)) yield return zone;
            foreach (var aoe in XunVisible(rule).Where(a => a.Risky))
                yield return new($"xun/laser/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                    aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            foreach (var zone in CompoundNavigation(viewer, rule)) yield return zone;
            foreach (var zone in DawntrailQuestNavigation(viewer, rule)) yield return zone;
            foreach (var zone in QuestControlNavigation(viewer, rule)) yield return zone;
            foreach (var aoe in AlZahbiVisible(rule))
                yield return new($"alzahbi/exaflare/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                    aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            foreach (var zone in CrescentCENavigation(viewer, rule)) yield return zone;
            foreach (var zone in FalseIdolNavigation(viewer, rule)) yield return zone;
            foreach (var zone in ByregotNavigation(viewer, rule)) yield return zone;
            foreach (var zone in AzeymaNavigation(viewer, rule)) yield return zone;
            foreach (var zone in NaldthalNavigation(viewer, rule)) yield return zone;
            foreach (var aoe in MenphinaVisible(rule).Where(a => a.Risky))
                yield return new($"menphina/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            foreach (var aoe in FatherVisible(rule).Where(a => a.Risky))
                yield return new($"father/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation, Obstacle: rule.Component == "FireVoidzone");
            foreach (var aoe in NophicaVisible(rule).Where(a => a.Risky))
                yield return new($"nophica/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            foreach (var aoe in ThaliakVisible(rule).Where(a => a.Risky))
                yield return new($"thaliak/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            foreach (var aoe in HaloneVisible(rule).Where(a => a.Risky))
                yield return new($"halone/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            foreach (var zone in DestroyerNavigation(rule)) yield return zone;
            if (rule.Kind != BozjaRuleKind.Rush)
                foreach (var zone in MateusNavigation(viewer, rule)) yield return zone;
            foreach (var zone in KnaveNavigation(viewer, rule)) yield return zone;
            foreach (var aoe in HeavyFlightVisible(rule).Where(a => a.Risky))
                yield return new($"heavyflight/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                    aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            foreach (var zone in Cll1Navigation(viewer, rule)) yield return zone;
            foreach (var zone in C01AssNavigation(viewer, rule)) yield return zone;
            foreach (var zone in C02AmrNavigation(viewer, rule)) yield return zone;
            foreach (var zone in C03AaiNavigation(viewer, rule)) yield return zone;
            foreach (var zone in C01AmtNavigation(viewer, rule)) yield return zone;
            foreach (var zone in Cll3Navigation(rule)) yield return zone;
            foreach (var zone in Cll4Navigation(rule)) yield return zone;
            foreach (var zone in ArtNavigation(viewer, rule)) yield return zone;
            foreach (var zone in EngelsNavigation(rule)) yield return zone;
            foreach (var zone in SuperiorNavigation(viewer, rule)) yield return zone;
            foreach (var zone in OwainNavigation(viewer, rule)) yield return zone;
            foreach (var zone in RaidenNavigation(viewer, rule)) yield return zone;
            foreach (var zone in CircleBaitNavigation(viewer, rule)) yield return zone;
            foreach (var zone in VirtueNavigation(viewer, rule)) yield return zone;
            if (rule.Kind == BozjaRuleKind.AlliancePull && Casts.FirstOrDefault(c => c.Rule == rule) is { } pull)
                yield return new($"alliance/pull/{pull.Generation}", rule.Component, pull.Activation,
                    new CircleTemplate(rule.Component == "Sucker" ? 23 : 20), pull.Origin, 0);
            foreach (var zone in GauntletNavigation(viewer, rule)) yield return zone;
            foreach (var zone in SaunionNavigation(viewer, rule)) yield return zone;
            if (IsDiablo)
            {
                foreach (var zone in DiabloNavigation(rule)) yield return zone;
                if (rule.Component is "Explosion" or "PillarOfShamash") continue;
            }
            foreach (var zone in SeekerNavigation(viewer, rule)) yield return zone;
            foreach (var zone in QueenNavigation(viewer, rule)) yield return zone;
            foreach (var zone in BurnNavigation(viewer, rule)) yield return zone;
            foreach (var zone in RobotNavigation(viewer, rule)) yield return zone;
            foreach (var aoe in CuchAoes(viewer, rule))
                yield return new($"cuch/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                    aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            if (rule.Kind == BozjaRuleKind.ColossusRotation)
                foreach (var zone in ColossusNavigation(rule)) yield return zone;
            if (rule.Kind == BozjaRuleKind.ShockSphere)
                foreach (var actor in GraveSpheres)
                    yield return new($"grave/sphere/{actor.BirthOrder}", rule.Component, default,
                        rule.Shape!, actor.Actor.Position, 0, Obstacle: true);
            if (rule.Kind is BozjaRuleKind.GraveArena or BozjaRuleKind.SoulPurge)
                foreach (var aoe in GraveAoes(rule).Where(a => a.Risky))
                    yield return new($"grave/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            if (rule.Kind == BozjaRuleKind.GuardParry)
                foreach (var zone in GuardNavigation(viewer)) yield return zone;
            if (rule.Kind is BozjaRuleKind.GuardArena or BozjaRuleKind.GuardAboveBoard or BozjaRuleKind.GuardTurrets)
                foreach (var aoe in Visible(viewer).Where(a => a.Cast.Rule == rule))
                    yield return new($"guard/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            if (rule.Kind is BozjaRuleKind.SeekerArena or BozjaRuleKind.SeekerSplitter or BozjaRuleKind.SeekerMercy)
                foreach (var aoe in Visible(viewer).Where(a => a.Cast.Rule == rule && a.Risky))
                    yield return new($"seeker/aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            if (rule.Kind == BozjaRuleKind.PhantomKnockback)
            {
                foreach (var zone in PhantomNavigation(rule)) yield return zone;
                continue;
            }
            if (rule.Kind is BozjaRuleKind.PhantomArena or BozjaRuleKind.PhantomExaflare or BozjaRuleKind.PhantomCreeping)
                foreach (var aoe in Visible(viewer).Where(a => a.Cast.Rule == rule))
                    yield return new($"phantom/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            if (rule.Kind is BozjaRuleKind.DahuSpit or BozjaRuleKind.DahuBurn)
            {
                foreach (var zone in SavageDahuNavigation(viewer, rule)) yield return zone;
                continue;
            }
            if (rule.Kind is BozjaRuleKind.DahuShockwave or BozjaRuleKind.DahuRotation or BozjaRuleKind.DahuKnockback or BozjaRuleKind.DahuBait or BozjaRuleKind.DahuSavageKnockback)
            {
                foreach (var zone in DahuNavigation(viewer, rule)) yield return zone;
                continue;
            }
            if (rule.Kind is BozjaRuleKind.BracingWind or BozjaRuleKind.LunarCry or BozjaRuleKind.ThermalGust or BozjaRuleKind.EndlessFrost)
            {
                foreach (var zone in FrostNavigation(viewer, rule)) yield return zone;
                continue;
            }
            var list = Casts.Where(c => c.Rule == rule).ToArray();
            if (rule.Kind == BozjaRuleKind.Pheromones)
                foreach (var actor in Pheromones.Where(a => !IsZenosP2 || !a.Actor.Dead))
                {
                    var capsule = (BozjaCapsuleTemplate)rule.Shape!;
                    float[] lengths = [capsule.Length * .5f, capsule.Length, 2 * capsule.Length, 3 * capsule.Length];
                    DateTime[] clocks = [Now.AddSeconds(1.1d), Now.AddSeconds(3d), Now.AddSeconds(10d), DateTime.MaxValue];
                    for (var i = 0; i < lengths.Length; ++i)
                        yield return new($"pheromone/{actor.BirthOrder}/{i}", rule.Component, clocks[i],
                            new BozjaCapsuleTemplate(capsule.Radius, lengths[i]), actor.Actor.Position, actor.Actor.Rotation);
                    yield return new($"pheromone/{actor.BirthOrder}/obstacle", rule.Component, default,
                        new CircleTemplate(capsule.Radius), actor.Actor.Position, 0, Obstacle: true);
                }
            if (rule.Kind == BozjaRuleKind.Wind)
                foreach (var zone in WindNavigation(viewer)) yield return zone;
            if (rule.Kind == BozjaRuleKind.LightningRod)
                foreach (var zone in MineNavigation(viewer)) yield return zone;
            if (rule.Kind == BozjaRuleKind.Rush)
            {
                foreach (var zone in RushNavigation(viewer)) yield return zone;
                foreach (var zone in MateusNavigation(viewer, rule)) yield return zone;
            }
            if (rule.Kind == BozjaRuleKind.Horn)
                foreach (var zone in HornNavigation(viewer)) yield return zone;
            if (rule.Kind == BozjaRuleKind.Hailfire)
                foreach (var zone in HailfireNavigation(viewer)) yield return zone;
            if (rule.Kind == BozjaRuleKind.ChargeTether)
                foreach (var zone in SteelNavigation(viewer)) yield return zone;
            if (rule.Kind is BozjaRuleKind.CrystalSpread or BozjaRuleKind.Spread)
                foreach (var zone in CrystalSpreadNavigation(viewer, rule)) yield return zone;
            if (rule.Kind is BozjaRuleKind.ControlTower or BozjaRuleKind.Exaflare or BozjaRuleKind.Hammer)
                foreach (var aoe in HashmalAoes(rule).Where(a => a.Risky))
                    yield return new($"aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            if (rule.Kind is BozjaRuleKind.LightningClap or BozjaRuleKind.Burn)
                foreach (var aoe in AidaAoes(rule))
                    yield return new($"aoe/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
            if (rule.Kind == BozjaRuleKind.Cleave)
                foreach (var zone in FireCleaveNavigation(viewer)) yield return zone;
            if (rule.Kind == BozjaRuleKind.ElectrochemicalReaction
                && Mines.Count > 0 && MineForbidden(Mines[0], ViewerSlot(viewer)))
                foreach (var cast in list)
                    yield return new($"aoe/{cast.Generation}", rule.Component, cast.Activation, cast.Shape, cast.Origin, cast.Rotation);
            if (rule.Kind is BozjaRuleKind.AegisCannon or BozjaRuleKind.Aoe or BozjaRuleKind.Charge or BozjaRuleKind.Hellpounce or BozjaRuleKind.VoidQuake or BozjaRuleKind.DeadLeaves or BozjaRuleKind.ArenaChange or BozjaRuleKind.ArenaOnFinish or BozjaRuleKind.MagitekBitLasers or BozjaRuleKind.Glimmer or BozjaRuleKind.Meteor or BozjaRuleKind.Juice or BozjaRuleKind.Thunderbolt or BozjaRuleKind.Countdown or BozjaRuleKind.TooHot or BozjaRuleKind.Stormcall or BozjaRuleKind.Foreshadowing or BozjaRuleKind.Time or BozjaRuleKind.CrystalSight or BozjaRuleKind.Earthbreaker)
            {
                foreach (var aoe in Visible(viewer).Where(a => a.Cast.Rule == rule && a.Risky && ControlGenericNavigation(rule)))
                {
                    var cast = aoe.Cast;
                    yield return new($"aoe/{cast.Generation}", rule.Component, IsFamiliarTactics && rule.Component == "SpinningSweep" ? Now : cast.Activation, cast.Shape, cast.Origin, cast.Rotation);
                }
                if (rule.Component == "CoffinNails" && list.Length > 2)
                    yield return new($"near/{list[0].Generation}", rule.Component, list[0].Activation,
                        new CircleTemplate(4), list[0].Origin, 0, Goal: true);
            }
            if (rule.Kind is BozjaRuleKind.Stack or BozjaRuleKind.BombStack)
                foreach (var zone in StackNavigation(viewer, rule)) yield return zone;
            foreach (var zone in PhronesisFlareNavigation(rule)) yield return zone;
            if (rule.Kind != BozjaRuleKind.Tower || list.Length == 0) continue;
            if (VirtueInvalidTower(rule)) continue;
            var inTower = list.Any(t => Inside(t, viewer) && NumInside(t) >= TowerMinimum(t) && NumInside(t) <= TowerMaximum(t));
            var join = new List<Vector3>();
            var forbidden = new List<BozjaCast>();
            foreach (var tower in list)
            {
                var inside = Inside(tower, viewer);
                var count = NumInside(tower);
                var correct = count >= TowerMinimum(tower) && count <= TowerMaximum(tower);
                if (CanSoak(tower, viewer) && (count < TowerMaximum(tower) || inside && correct)) join.Add(TowerNavigationOrigin(tower));
                else if (!CanSoak(tower, viewer) || count > TowerMaximum(tower) || !inside && correct) forbidden.Add(tower);
            }
            // Source missingSoakers starts as !inTower and never becomes false.
            // Any join therefore suppresses all separately collected hazards.
            if (join.Count > 0)
                yield return new($"tower/{list[0].Generation}/join", rule.Component, list[0].Activation, null, default, 0, join.ToArray(),
                    JoinRadius: TowerRadius(list[0]));
            else if (!inTower)
                foreach (var tower in forbidden)
                    yield return new($"tower/{tower.Generation}/avoid", rule.Component, list[0].Activation, tower.Shape, TowerNavigationOrigin(tower), 0);
        }
    }

    internal BozjaZone[] NavigationForHost(BozjaActor viewer)
    {
        var raw = Navigation(viewer).ToArray();
        if (IsFamiliarTactics || IsWhatGoesAround || IsCrescentDisplacementBatch)
        {
            var forbidden = raw.Where(z => !z.Goal && !z.Obstacle).ToArray();
            SortActivations(forbidden, 0, forbidden.Length - 1, z => z.Activation);
            return [.. forbidden, .. CrescentHostPreferences(raw), .. raw.Where(z => z.Obstacle)];
        }
        if (IsForkedNormalSword || IsForkedNormalIndex || IsByregot)
        {
            // Source GoalZones are not part of ForbiddenZones.Normalize.
            var forbidden = raw.Where(z => !z.Goal).ToArray();
            SortActivations(forbidden, 0, forbidden.Length - 1, z => z.Activation);
            return [.. forbidden, .. raw.Where(z => z.Goal)];
        }
        if (IsCrescentCursed || IsAd01Sword || IsCE115 || IsStormbloodExtreme || IsForkedBlood || IsDawntrailSavage || IsDawntrailChaotic || IsStormbloodUltimate || IsEndwalkerSavage)
        {
            var forbidden = raw.Where(z => !z.Goal && !z.Obstacle).ToArray();
            SortActivations(forbidden, 0, forbidden.Length - 1, z => z.Activation);
            return [.. forbidden, .. raw.Where(z => z.Goal), .. raw.Where(z => z.Obstacle)];
        }
        if (IsVampNormal || IsCriterionAloaloFront || IsCriterionAloalo || IsC01Ass || IsC02Amr || IsC03Aai || IsC01Amt || IsDawntrailQuest || IsEndwalkerMsqSolo || IsQuestBossWave1 || IsQuestBossWave2A || IsQuestBossWave2B || IsQuestBossWave2C || IsCrescentCE || IsSanguineRecluse || IsAd01Pari || IsFafnir || IsArkAngels || IsShadowLord || IsBozjaDuel)
        {
            var forbidden = raw.Where(z => !z.Obstacle).ToArray();
            SortActivations(forbidden, 0, forbidden.Length - 1, z => z.Activation);
            return [.. forbidden, .. raw.Where(z => z.Obstacle)];
        }
        if (IsAllianceTrash)
        {
            SortActivations(raw, 0, raw.Length - 1, z => z.Activation);
            return raw;
        }
        if (!IsBaldesion && !IsCll1 && !IsSkirmish && !IsGauntlet && Definition.Key != "DAL1Sartauvoir" && !IsDiablo && !IsSaunion && !IsCuchulainn && !IsRobots && !IsGrave && !IsBurn && !IsQueen && !IsGuard && !IsSeeker && !Definition.Rules.Any(r => r.Kind is BozjaRuleKind.Pheromones or BozjaRuleKind.MagitekBitLasers or BozjaRuleKind.Gaze or BozjaRuleKind.CastGaze or BozjaRuleKind.Meteor or BozjaRuleKind.Countdown or BozjaRuleKind.Stormcall or BozjaRuleKind.Foreshadowing or BozjaRuleKind.Time or BozjaRuleKind.CrystalSight or BozjaRuleKind.ControlTower or BozjaRuleKind.Burn or BozjaRuleKind.ChargeTether or BozjaRuleKind.EndlessFrost or BozjaRuleKind.DahuRotation or BozjaRuleKind.PhantomExaflare or BozjaRuleKind.ColossusRotation)) return raw;
        // AIHints.Normalize sorts all forbidden zones, including complements;
        // temporary obstacles have their own list and preserve source order.
        var zones = raw.Where(z => !z.Obstacle).ToArray();
        SortActivations(zones, 0, zones.Length - 1, z => z.Activation);
        return [.. zones, .. raw.Where(z => z.Obstacle)];
    }

    internal IEnumerable<BozjaDamage> Damage(BozjaActor viewer)
    {
        if (!Active) yield break;
        if (IsEndwalkerMsqSolo) { foreach (var damage in EndwalkerMsqSoloDamage()) yield return damage; yield break; }
        if (IsQuestBossWave1) { foreach (var damage in QuestBossWave1Damage()) yield return damage; yield break; }
        if (IsQuestBossWave2A) { foreach (var damage in QuestBossWave2ADamage()) yield return damage; yield break; }
        if (IsQuestBossWave2B) { foreach (var damage in QuestBossWave2BDamage()) yield return damage; yield break; }
        if (IsQuestBossWave2C) { foreach (var damage in QuestBossWave2CDamage()) yield return damage; yield break; }
        if (IsSuperiorFlight)
        {
            PrepareSuperiorOutputs(viewer);
            if (SuperiorOutputError != null) yield break;
        }
        foreach (var rule in ActiveRules)
        {
            if (!Cll1OutputEnabled(rule) || !Cll4OutputEnabled(rule)) continue;
            if (IsQuestControl && rule.Component is "NinefoldCurse" or "VoidEvocation" or "CursedNoise" or "AethericBurst" && ControlRaidwide != default)
                yield return new(PartyMask(_ => true), ControlRaidwide, "Raidwide");
            if (IsTerminusVanquisher && rule.Component == "ForcefulImpactKB" && Casts.FirstOrDefault(c => c.Rule == rule) is { } controlKb)
                yield return new(PartyMask(_ => true), controlKb.Activation, "Raidwide");
            if (IsCrescentCE && CrescentRaidwides.TryGetValue(rule, out var crescentActivation))
                yield return new(PartyMask(_ => true), crescentActivation, "Raidwide");
            foreach (var damage in CrescentSouthHornDamage(rule)) yield return damage;
            foreach (var damage in BruteDamage(rule)) yield return damage;
            foreach (var damage in SugarDamage(rule)) yield return damage;
            foreach (var damage in DaringDamage(rule)) yield return damage;
            foreach (var damage in BlackCatDamage(rule)) yield return damage;
            foreach (var damage in TyrantDamage(rule)) yield return damage;
            foreach (var damage in LindwurmDamage(rule)) yield return damage;
            foreach (var damage in ShantotoDamage(rule)) yield return damage;
            foreach (var damage in AlexanderDamage(rule)) yield return damage;
            foreach (var damage in PromathiaDamage(rule)) yield return damage;
            foreach (var damage in ShinryuDamage(rule)) yield return damage;
            foreach (var damage in KamlanautDamage(rule)) yield return damage;
            foreach (var damage in KirinDamage(rule)) yield return damage;
            foreach (var damage in EaldDamage(rule)) yield return damage;
            foreach (var damage in PrisheDamage(rule)) yield return damage;
            foreach (var damage in FafnirDamage(rule)) yield return damage;
            foreach (var damage in ArkAngelsDamage(rule)) yield return damage;
            foreach (var damage in ShadowLordDamage(rule)) yield return damage;
            foreach (var damage in DuelP2Damage(rule)) yield return damage;
            foreach (var damage in C01AssDamage(rule)) yield return damage;
            foreach (var damage in C02AmrDamage(rule)) yield return damage;
            foreach (var damage in C03AaiDamage(rule)) yield return damage;
            foreach (var damage in C01AmtDamage(rule)) yield return damage;
            foreach (var damage in Ad01PariDamage(rule)) yield return damage;
            foreach (var damage in Ad01DaryaDamage(rule)) yield return damage;
            foreach (var damage in Ad01SwordDamage(rule)) yield return damage;
            foreach (var damage in SaunionDamage(rule)) yield return damage;
            foreach (var damage in SeekerDamage(rule)) yield return damage;
            foreach (var damage in GoraiDamage(viewer, rule)) yield return damage;
            foreach (var damage in YozakuraDamage(rule)) yield return damage;
            foreach (var damage in MerchantObjectDamage(rule)) yield return damage;
            if (IsHoneyNormal && rule.Component == "HoneyBLive" && HoneyLiveActivation != default)
                yield return new(PartyMask(_ => true), HoneyLiveActivation, "Raidwide");
            if (IsInfernalShadow && rule.Component == "Hellfire" && InfernalHellfire != default)
                yield return new(PartyMask(_ => true), InfernalHellfire, "Raidwide");
            if (IsBomberNormal && rule.Component == "KnuckleSandwich" && bomberTankSource != null)
            {
                ulong mask = 0;
                foreach (var (slot, actor) in AlthykMembers())
                    if (!actor.Actor.Dead && AlthykTank(actor)) mask |= 1UL << slot;
                if (mask != 0) yield return new(mask, bomberTankActivation, "Tankbuster");
            }
            if (IsHowlingNormal && rule.Component == "GreatDivide" && howlingTankSource != null)
            {
                ulong mask = 0;
                foreach (var (slot, actor) in AlthykMembers())
                    if (!actor.Actor.Dead && AlthykTank(actor)) mask |= 1UL << slot;
                if (mask != 0) yield return new(mask, howlingTankActivation, "Tankbuster");
            }
            foreach (var damage in SwordDamage(rule)) yield return damage;
            foreach (var damage in AllianceFinishDamage(rule)) yield return damage;
            foreach (var damage in DrsPart1Damage(rule)) yield return damage;
            foreach (var damage in DrsPart2Damage(rule)) yield return damage;
            foreach (var damage in StormbloodExtremeDamage(rule)) yield return damage;
            foreach (var damage in EndwalkerExtremeDamage(rule)) yield return damage;
            foreach (var damage in ForkedNormalIndexDamage(rule)) yield return damage;
            foreach (var damage in ForkedBloodDamage(rule)) yield return damage;
            foreach (var damage in DawntrailSavageDamage(rule)) yield return damage;
            foreach (var damage in DawntrailChaoticDamage(rule)) yield return damage;
            foreach (var damage in StormbloodUltimateDamage(rule)) yield return damage;
            foreach (var damage in EndwalkerSavageDamage(rule)) yield return damage;
            foreach (var damage in RaidenDamage(rule)) yield return damage;
            if (IsAlthyk && rule.Component == "Petrai")
                foreach (var damage in AlthykPetrai.Damage(AlthykMembers())) yield return damage;
            foreach (var damage in ZelessDamage(rule)) yield return damage;
            foreach (var damage in CircleBaitDamage(rule)) yield return damage;
            foreach (var damage in NaldthalDamage(rule)) yield return damage;
            if (IsMateus && rule.Component == MateusTowers.COMPONENT && MateusTowerState.Damage(MateusParty()) is { } towersDamage)
                yield return towersDamage;
            foreach (var damage in AegisStackSpreadDamage(rule)) yield return damage;
            if (IsTturuhhetso && rule.Component == "TriceraSnare")
            {
                var spreads = Spreads(rule).ToArray();
                ulong mask = 0;
                foreach (var spread in spreads)
                    if (Party.FirstOrDefault(p => p.EntityId == spread.Target!.Actor.Id)?.Slot is >= 0 and < 64 and var slot)
                        mask |= 1UL << slot;
                if (mask != 0) yield return new(mask, spreads.Min(c => c.Activation), "Raidwide");
            }
            if (IsSuperiorFlight && rule.Component == "ManeuverHighPoweredLaser" && SuperiorLines.Damage() is { } superiorLine) yield return superiorLine;
            if (IsSuperiorFlight && rule.Component == "ManeuverMissileCommand" && SuperiorRaidwideActivation != default)
                yield return new(PartyMask(_ => true), SuperiorRaidwideActivation, "Raidwide");
            var list = Casts.Where(c => c.Rule == rule).ToArray();
            if (rule.Kind == BozjaRuleKind.Tankbuster)
                foreach (var cast in list)
                {
                    // SingleTargetCast retains original caster references after
                    // duplicate Start; its current CastInfo can be non-Spell.
                    var spell = IsAllianceTrash || IsDawntrailQuest ? cast.Source.RawCast : cast.Source.Cast;
                    if (spell == null) continue;
                    var target = spell.TargetId == cast.Source.Actor.Id ? cast.Source.Actor.TargetId : spell.TargetId;
                    var slot = Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot)
                        .FirstOrDefault(p => p.EntityId == target)?.Slot;
                    var activation = IsAllianceTrash || IsDawntrailQuest
                        ? Now.AddSeconds(BurnRawTotal(spell) + .3f - cast.Source.RawElapsed)
                        : Activation(cast.Source);
                    yield return new(slot is { } i ? 1UL << i : 0, activation, "Tankbuster");
                }
            if (rule.Kind == BozjaRuleKind.Raidwide)
                foreach (var cast in list)
                {
                    var activation = IsAllianceTrash || IsDawntrailQuest
                        ? AllianceRaidwideActivation(cast.Source)
                        : Activation(cast.Source);
                    yield return new(PartyMask(_ => true), activation, "Raidwide");
                }
            if (rule.Kind == BozjaRuleKind.Tower && list.Length > 0 && !VirtueInvalidTower(rule))
                yield return new(PartyMask(a => list.Any(t => (IsHoneyNormal ? HoneyCanSoak(t, a) : IsShinryuParadox ? ShinryuCanSoak(t, a) : IsFaithboundKirin ? KirinCanSoak(a) : IsVampNormal || IsDaringNormal || IsTyrantNormal || IsDreams || IsAndromalius || IsFatherFirst || IsHalone || IsHeavyFlight || IsCompound || IsCrescentFolios || IsPromathia || IsBozjaDuel || Soakers(t).Contains(IsAllianceNox ? a : viewer)) && Inside(t, a))),
                    list[0].Activation, "Raidwide");
            if (rule.Kind == BozjaRuleKind.LightningRod && Mines.Count > 0) yield return MineDamage(viewer);
            if (rule.Kind == BozjaRuleKind.Rush)
                foreach (var damage in RushDamage()) yield return damage;
            if (rule.Kind == BozjaRuleKind.Horn)
                foreach (var damage in HornDamage()) yield return damage;
            if (rule.Kind == BozjaRuleKind.DahuBait)
                foreach (var damage in DahuDamage()) yield return damage;
            if (rule.Kind == BozjaRuleKind.DahuBurn)
                foreach (var damage in SavageDahuBurnDamage()) yield return damage;
            if (rule.Kind == BozjaRuleKind.ChargeTether && SteelDamage() is { } steel) yield return steel;
            if (rule.Kind == BozjaRuleKind.DelayedRaidwide && WildBoltActivation != default)
                yield return new(PartyMask(_ => true), WildBoltActivation, "Raidwide");
            if (rule.Kind == BozjaRuleKind.DelayedTankbuster)
                foreach (var hit in DelayedHits)
                    yield return new(hit.Slot is >= 0 and < 64 ? 1UL << hit.Slot : 0, hit.Activation, "Tankbuster");
        }
    }

    internal BozjaDamage[] DamageForHost(BozjaActor viewer)
    {
        var damage = Damage(viewer).ToList();
        if (IsCll1 || IsGauntlet || Definition.Key == "DAL1Sartauvoir" || IsDiablo || IsSaunion || IsCuchulainn || IsQueen || IsSeeker || Definition.Rules.Any(r => r.Kind is BozjaRuleKind.ControlTower or BozjaRuleKind.Burn or BozjaRuleKind.ChargeTether))
            damage.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
        if (IsCll3 || IsCll4 || IsBaldesion || IsAllianceTrash || IsDawntrailQuest || IsForkedBlood || IsDawntrailSavage || IsDawntrailChaotic || IsStormbloodUltimate || IsEndwalkerSavage || IsForkedNormalIndex || IsEndwalkerMsqSolo || IsQuestBossWave1 || IsQuestBossWave2A || IsQuestBossWave2B || IsQuestBossWave2C) damage.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
        return damage.ToArray();
    }

    private ulong PartyMask(Func<BozjaActor, bool> predicate)
    {
        ulong mask = 0;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64))
            if (Actors.GetValueOrDefault(member.EntityId) is { Actor.Dead: false } actor && predicate(actor))
                mask |= 1UL << member.Slot;
        return mask;
    }
}
