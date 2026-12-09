using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private void Created(BozjaActor actor)
    {
        NophicaCreated(actor);
        KamlanautActorCreated(actor);
        KirinActorCreated(actor);
        FatherCreated(actor);
        DawntrailQuestCreated(actor);
        QuestControlCreated(actor);
        CrescentCEActorCreated(actor);
        AzeymaCreated(actor);
        DestroyerCreated(actor);
        HeavyCreated(actor);
        LightCreated(actor);
        CompoundCreated(actor);
        KnaveCreated(actor);
        RaidenCreated(actor);
        GraveCreated(actor);
        RobotCreated(actor);
        foreach (var rule in ActiveRules.Where(r => r.Kind == BozjaRuleKind.Tower && r.EnemyOid != 0))
            CreatedTower(actor, rule);
        HoofCreated(actor);
        HashmalCreated(actor);
        if (actor.NativeNpc)
        {
            SeekerCreated(actor);
            if (IsP12S2PallasAthena) P12S2Created(actor);
        }
        foreach (var rule in Definition.Rules) FrostCreated(actor, rule);
        if (!Active || !actor.NativeNpc || actor.Actor.Oid != 0x1EB02E
            || !Definition.Rules.Any(r => r.Kind == BozjaRuleKind.ArenaChange)) return;
        Center = DungeonEncounter.QuantizedDungeonPosition(Center);
        Arena = new CircleGeometry(Center, 25);
        Casts.RemoveAll(c => c.Rule.Kind == BozjaRuleKind.ArenaChange);
    }

    internal void Effect(ulong source, uint action, ulong target = 0, Vector3? position = null, uint globalSequence = 0, ushort? rotationInt = null, int targetCount = 0, ulong[]? targets = null)
    {
        PyromancerThermalEffect(source, action);
        PatriotEffect(source, action);
        MetalFoxEffect(source, action);
        if (Active && Actors.GetValueOrDefault(source) is { NativeNpc: true } caster)
        {
            CriterionTrashEffect(action);
            CriterionFrontEffect(action);
            HeavyFlightEffect(caster, action);
            MateusEffect(caster, action);
            FalseIdolEffect(caster, action, position);
            ByregotEffect(caster, action);
            NaldthalEffect(caster, action, target);
            MenphinaEffect(action);
            HaloneEffect(action);
            ThaliakEffect(caster, action);
            AlthykEffect(action);
            NophicaEffect(action);
            FatherEffect(action);
            DawntrailQuestEffect(caster, action, target);
            ArdbertEffect(caster, action, rotationInt);
            AlZahbiEffect(caster, action);
            ThorneEffect(caster, action, rotationInt);
            SliceEffect(caster, action);
            ForkedMagicExtremeEffect(caster, action, globalSequence);
            ForkedNormalEffect(caster, action, globalSequence);
            ForkedNormalAevisEffect(caster, action, globalSequence);
            ForkedNormalIndexEffect(caster, action, target, globalSequence);
            EndwalkerMsqSoloEffect(caster, action, target, position);
            QuestBossWave1Effect(caster, action, target, position);
            QuestBossWave2AEffect(caster, action, target, position);
            QuestBossWave2BEffect(caster, action, target, position);
            QuestBossWave2CEffect(caster, action, target, position);
            ForkedSwordEffect(caster, action, position);
            MerchantsEffect(caster, action, target);
            HoneyEffect(caster, action, position);
            VampEffect(action, target);
            SugarEffect(action);
            DaringEffect(caster, action, target, position, targets);
            BlackCatEffect(caster, action, target);
            TyrantEffect(caster, action, target);
            LindwurmEffect(caster, action, target);
            ShantotoEffect(action);
            AlexanderEffect(action, target);
            PromathiaEffect(action, target);
            ShinryuEffect(source, action);
            UltimaEffect(action);
            KamlanautEffect(action);
            KirinEffect(action, target);
            EaldEffect(action);
            Ad01PariEffect(action, target);
            Ad01DaryaEffect(caster, action);
            Ad01SwordEffect(action);
            PrisheEffect(caster, action);
            FafnirEffect(action);
            ArkAngelsEffect(caster, action, target, targets, rotationInt);
            ShadowLordEffect(caster, action, targets);
            DuelEffect(caster, action, target, position ?? default);
            C01AssEffect(caster, action, target, targets);
            C02AmrEffect(caster, action, target, targets);
            C03AaiEffect(caster, action, target, targets);
            C01AmtEffect(caster, action, target, targets);
            AllianceFinishEffect(caster, action, target);
            DrsPart1Effect(caster, action, target, position);
            DrsPart2Effect(caster, action, target, position);
            StormbloodExtremeEffect(caster, action, target, position, targets);
            EndwalkerExtremeEffect(caster, action, target, position, targets, rotationInt);
            if (ForkedBloodEffect(caster, action, target, position ?? default, targets)) return;
            if (IsDawntrailSavage) { ObserveDawntrailSavageEffect(caster, action, target, position, targets ?? [], rotationInt); return; }
            if (IsDawntrailChaotic) { ObserveDawntrailChaoticEffect(caster, action, target, position); return; }
            if (IsStormbloodUltimate) { ObserveStormbloodUltimateEffect(caster, action, target, position, targets, rotationInt); return; }
            if (IsEndwalkerSavage) { ObserveEndwalkerSavageEffect(caster, action, target, position ?? default, targets); return; }
            BruteEffect(action, target);
            HowlingEffect(action);
            DancingEffect(action);
            if (IsBomberNormal && action == 37811) Casts.RemoveAll(c => c.Rule.Component == "BarbarousBarrageTower");
            if (IsInfernalShadow && action == 35082) InfernalHellfire = default;
            YozakuraEffect(caster, action, target, position);
            GoraiEffect(action);
            ShishioEffect(caster, action);
            MokoEffect(caster, action);
            GeryonEffect(caster, action, target, position);
            SilkieEffect(caster, action, target, position);
            GladiatorEffect(caster, action, target, position);
            ZelessEffect(caster, action);
            QuestControlEffect(caster, action, target, position);
            CrescentCEEffect(caster, action, target, position, globalSequence, rotationInt, targetCount);
            CrescentSouthHornEffect(caster, action);
            AzeymaEffect(caster, action, position);
            DestroyerEffect(caster, action);
            XunEffect(caster, action);
            CompoundEffect(action);
            AegisEffect(caster, action, target);
            SuperiorEffect(caster, action, target, position);
            DeathgazeEffect(action, target);
            Cll1Effect(caster, action);
            Cll4Effect(action);
            ArtEffect(caster, action, target, position);
            OwainEffect(action);
            RaidenEffect(action, target);
            VirtueEffect(action);
            HoofEffect(caster, action, target);
            BehemothEffect(caster, action, target, position);
            FireEffect(caster, action);
            BurnEffect(caster, action);
            GraveEffect(action);
            RobotEffect(action);
            CreatedTowerEffect(caster, action);
            ColossusEffect(action);
            CuchEffect(caster, action, position);
            SaunionEffect(action);
            DiabloEffect(caster, action);
            GauntletEffect(action, target);
            TimeEffect(caster, action);
            HashmalEffect(caster, action, position);
            AidaEffect(caster, action, position);
            CavalryEffect(action, target);
            if (IsHeavyArtillery && action == 20658) HeavyEnergy.Remove(caster);
            if (IsKnave && action == 24244) HeavyEnergy.Remove(caster);
            LightEffect(action);
            RhalgrEffect(action);
            DahuEffect(caster, action);
            PhantomSavageEffect(action);
            DahuSavageEffect(action, target);
            SeekerEffect(caster, action, target);
            GuardEffect(caster, action);
            if (action == 24089 && Hailfires.Count > 0) Hailfires.RemoveAt(0);
        }
        // Wind consumes the four actual spell effects from any NPC source.
        // Its visual Finish, destruction and elapsed prediction do not clear it.
        if (Active && Actors.GetValueOrDefault(source) is { NativeNpc: true }
            && action is 20184 or 20185 or 20186 or 20187)
            Casts.RemoveAll(c => c.Rule.Kind == BozjaRuleKind.Wind);
    }

    private void UpdateInterruptHint(BozjaRule rule)
    {
        if ((IsRoleDefense || IsAllianceTrash) && rule.Hint != null)
        {
            interruptHints[rule] = rule.Hint;
            return;
        }
        var casters = Casts.Where(c => c.Rule == rule).ToArray();
        interruptHints[rule] = !IsAlbeleo && casters.Length == 1 ? $"Interrupt {casters[0].Source.Actor.Name}!" : "Interrupt!";
    }

    internal IEnumerable<BozjaActor> InterruptTargets
        => Active ? Casts.Where(c => c.Rule.Kind == BozjaRuleKind.Interrupt).Select(c => c.Source)
            .Concat(IsEndwalkerExtreme ? EndwalkerExtremeInterruptTargets() : [])
            .Concat(IsDawntrailSavage ? DawntrailSavageInterruptTargets() : [])
            .Concat(IsDawntrailChaotic ? DawntrailChaoticInterruptTargets() : []) : [];

    internal bool ImmuneAt(int slot, DateTime activation)
        => slot is >= 0 and < 64 && (immunity[slot, 0] > activation
            || immunity[slot, 1] > activation || immunity[slot, 2] > activation);

    private bool WindImmune(BozjaActor viewer, DateTime activation)
        => ImmuneAt(Party.FirstOrDefault(p => p.EntityId == viewer.Actor.Id)?.Slot ?? -1, activation);

    internal IEnumerable<(BozjaCast Cast, Vector3 From, Vector3 To)> WindMovements(BozjaActor viewer)
    {
        if (!Active) yield break;
        foreach (var cast in Casts.Where(c => c.Rule.Kind == BozjaRuleKind.Wind))
        {
            if (WindImmune(viewer, cast.Activation)) continue;
            var (sin, cos) = Math.SinCos(cast.Rotation);
            var from = viewer.Actor.Position;
            yield return (cast, from, from + 30 * new Vector3((float)sin, 0, (float)cos));
        }
    }

    private IEnumerable<BozjaZone> WindNavigation(BozjaActor viewer)
    {
        foreach (var cast in Casts.Where(c => c.Rule.Kind == BozjaRuleKind.Wind))
        {
            if (WindImmune(viewer, cast.Activation)) continue;
            var (sin, cos) = Math.SinCos(cast.Rotation);
            var origin = Center - 10 * new Vector3((float)sin, 0, (float)cos);
            yield return new($"wind/{cast.Generation}", cast.Rule.Component, cast.Activation,
                new FanTemplate(30, 2 * (135 * MathF.PI / 180)), origin, cast.Rotation);
        }
    }
}
