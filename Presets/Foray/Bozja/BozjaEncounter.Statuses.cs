using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private void ObserveStatuses(BozjaActor actor)
    {
        if (!IsC01Ass && !IsC02Amr && !IsC03Aai && !IsC01Amt && !IsStormbloodExtreme && !IsEndwalkerExtreme && !IsForkedBlood && !IsForkedNormalIndex && !IsEndwalkerMsqSolo && !IsQuestBossWave1 && !IsQuestBossWave2A && !IsQuestBossWave2B && !IsQuestBossWave2C && !IsDawntrailSavage && !IsDawntrailChaotic && !IsStormbloodUltimate && !IsEndwalkerSavage && !IsCriterionMonk && !IsCrescentCE && !IsSanguineRecluse && !IsDawntrailQuest && !IsAllianceTrash && !IsBlackCatNormal && !IsLindwurmNormal && !IsShantoto && !IsAlexanderA32 && !IsShinryuParadox && !IsFaithboundKirin && !IsEaldnarche && !IsPrishe && !IsBozjaDuel && !IsVirtue && !IsOwain && !IsCll4 && !IsCll3 && !IsCll1 && !IsGauntlet && !IsDiablo && !IsSaunion && !IsCuchulainn && !IsRobots && !IsQueen && !IsBurn && !IsGrave && !Definition.Rules.Any(r => r.Kind is BozjaRuleKind.DeadLeaves or BozjaRuleKind.Wind or BozjaRuleKind.BracingWind or BozjaRuleKind.BombStack or BozjaRuleKind.Stormcall or BozjaRuleKind.SeekerMercy or BozjaRuleKind.GuardParry)) return;
        var next = new ReplayStatus?[60];
        for (var i = 0; i < actor.Actor.Statuses.Length; ++i)
        {
            var status = actor.Actor.Statuses[i];
            var slot = status.SlotIndex ?? i;
            if (slot is >= 0 and < 60 && status.Id != 0)
                next[slot] = status with
                {
                    SourceId = status.SourceId == 0xE0000000 ? 0 : status.SourceId,
                    ExpiresAt = status.ZeroRemainingTime == true ? Now
                        : status.ExpiresAt == DateTime.MaxValue ? Now.AddSeconds(100000)
                        : Now.AddSeconds(Math.Clamp((float)(status.ExpiresAt - Now).TotalSeconds, 0f, 100000f)),
                };
        }
        if (IsSuperiorFlight)
        {
            ObserveSuperiorStatuses(actor, next);
            return;
        }
        for (var i = 0; i < 60; ++i)
        {
            var old = actor.Statuses[i];
            var value = next[i];
            actor.Statuses[i] = value;
            if (!Active || actor.IsPet) continue;
            var identityChanged = old?.Id != value?.Id || old?.SourceId != value?.SourceId;
            if (old != null && identityChanged) Status(actor, old, false);
            if (value != null && (identityChanged || old?.Param != value.Param
                || old == null || (value.ExpiresAt - old.ExpiresAt).TotalSeconds > 1d))
                Status(actor, value, true);
        }
    }

    private void ObserveSuperiorStatuses(BozjaActor actor, ReplayStatus?[] next)
    {
        var tracked = actor.SuperiorTrackedStatuses ??= new ReplayStatus?[60];
        for (var i = 0; i < 60; ++i)
        {
            var old = actor.Statuses[i];
            var previous = tracked[i];
            var value = next[i];
            if (value == null)
            {
                // Deletion clears Feed's tracked slot only after Lose succeeds.
                if (old != null && Active && !actor.IsPet) Status(actor, old, false);
                actor.Statuses[i] = tracked[i] = null;
                continue;
            }
            if (previous != null && previous.Id == value.Id && previous.SourceId == value.SourceId
                && previous.Param == value.Param && (value.ExpiresAt - previous.ExpiresAt).TotalSeconds <= 1d)
            {
                tracked[i] = value;
                if (old != null) actor.Statuses[i] = old with { ExpiresAt = value.ExpiresAt };
                continue;
            }
            // A nonempty replacement commits Feed's tracked value before the
            // physical OpStatus. Failed Lose keeps the old physical identity,
            // but an unchanged next snapshot does not dispatch it again.
            tracked[i] = value;
            var identityChanged = old?.Id != value.Id || old?.SourceId != value.SourceId;
            if (old != null && identityChanged && Active && !actor.IsPet) Status(actor, old, false);
            actor.Statuses[i] = value;
            if (Active && !actor.IsPet) Status(actor, value, true);
        }
    }

    private void Status(BozjaActor actor, ReplayStatus status, bool gain)
    {
        ZelessStatus(actor, status, gain);
        CrescentCEStatus(actor, status, gain);
        CrescentSouthHornStatus(actor, status, gain);
        ForkedNormalAevisStatus(actor, status, gain);
        ForkedNormalIndexStatus(actor, status, gain);
        GoraiStatus(actor, status, gain);
        MokoStatus(status, gain);
        if (IsCrescentCursed) CrescentBarrier.Status(actor, status, gain, Now);
        if (IsCrescentMage) CrescentMadeMagic.Status(actor, status, gain, Center, Now);
        if (IsCrescentDisplacementBatch) ImmuneStatus(actor, status, gain);
        RoleDefenseStatus(actor, status, gain);
        QuestBossWave1Status(actor, status, gain);
        QuestBossWave2AStatus(actor, status, gain);
        QuestBossWave2BStatus(actor, status, gain);
        QuestBossWave2CStatus(actor, status, gain);
        NaldthalStatus(actor, status, gain);
        ThaliakStatus(actor, status, gain);
        AlthykStatus(actor, status, gain);
        NophicaStatus(actor, status, gain);
        if (IsFatherFirst || IsGwyddrud) ImmuneStatus(actor, status, gain);
        XunStatus(actor, status, gain);
        MerchantsStatus(actor, status, gain);
        SuperiorStatus(actor, status, gain);
        OzmaStatus(actor, status, gain);
        Cll1Status(actor, status, gain);
        Cll3Status(actor, status, gain);
        OwainStatus(status, gain);
        FireStatus(actor, status, gain);
        SaunionStatus(status, gain);
        DiabloStatus(actor, status, gain);
        GauntletStatus(actor, status, gain);
        ShadowStatus(actor, status, gain);
        SeekerStatus(actor, status, gain);
        GuardStatus(actor, status, gain);
        QueenStatus(actor, status, gain);
        BurnStatus(actor, status, gain, BozjaRuleKind.BurnEscort);
        BurnStatus(actor, status, gain, BozjaRuleKind.BurnWeakpoint);
        GraveStatus(actor, status, gain);
        RobotStatus(actor, status, gain);
        if (IsCuchulainn)
            foreach (var rule in ActiveRules) CuchStatus(actor, status, gain, rule);
        ImmuneStatus(actor, status, gain);
        BomberStatus(actor, status, gain);
        BlackCatStatus(actor, status, gain);
        LindwurmStatus(actor, status, gain);
        ShantotoStatus(actor, status, gain);
        AlexanderStatus(actor, status, gain);
        ShinryuStatus(actor, status, gain);
        KirinStatus(actor, status, gain);
        EaldStatus(actor, status, gain);
        PrisheStatus(actor, status, gain);
        ArkAngelsStatus(actor, status, gain);
        DuelStatus(actor, status, gain);
        DuelP2Status(actor, status, gain);
        C01AssStatus(actor, status, gain);
        C02AmrStatus(actor, status, gain);
        C03AaiStatus(actor, status, gain);
        C01AmtStatus(actor, status, gain);
        Ad01PariStatus(actor, status, gain);
        Ad01DaryaStatus(actor, status, gain);
        Ad01SwordStatus(actor, status, gain);
        ObserveAllianceFinishStatus(actor, status, gain);
        ObserveDrsPart1Status(actor, status, gain);
        ObserveDrsPart2Status(actor, status, gain);
        ObserveStormbloodExtremeStatus(actor, status, gain);
        ObserveEndwalkerExtremeStatus(actor, status, gain);
        ObserveForkedBloodStatus(actor, status, gain);
        ObserveDawntrailSavageStatus(actor, status, gain);
        ObserveDawntrailChaoticStatus(actor, status, gain);
        ObserveStormbloodUltimateStatus(actor, status, gain);
        ObserveEndwalkerSavageStatus(actor, status, gain);
        var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
        if (slot is < 0 or >= 64) return;
        if (!Definition.Rules.Any(r => r.Kind == BozjaRuleKind.DeadLeaves)) return;
        var bit = 1UL << slot;
        if (status.Id == 2301)
            tenderStatuses = gain ? tenderStatuses | bit : tenderStatuses & ~bit;
        if (status.Id == 2302)
            jealousStatuses = gain ? jealousStatuses | bit : jealousStatuses & ~bit;
    }

    private void ImmuneStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsC01Ass && !IsC02Amr && !IsC03Aai && !IsC01Amt && !IsStormbloodExtreme && !IsEndwalkerExtreme && !IsForkedBlood && !IsDawntrailSavage && !IsDawntrailChaotic && !IsStormbloodUltimate && !IsEndwalkerSavage && !IsCriterionMonk && !IsCrescentHair && !IsCrescentDisplacementBatch && !IsCompanyOfStone && !IsFlameOfDusk && !IsCE115 && !IsDawntrailQuest && !IsEndwalkerMsqSolo && !IsAllianceTrash && !IsShantoto && !IsPromathia && !IsShinryuParadox && !IsUltimaOmega && !IsKamlanaut && !IsFaithboundKirin && !IsEaldnarche && !IsBozjaDuel && !IsCll4 && !IsCll3 && !IsGauntlet && !IsDiablo && !IsQueen && !IsSaunion && !Definition.Rules.Any(r => r.Kind is BozjaRuleKind.Wind or BozjaRuleKind.BracingWind)) return;
        var slot = Party.FirstOrDefault(p => p.EntityId == actor.Actor.Id)?.Slot ?? -1;
        if (slot is < 0 or >= 64) return;
        var kind = status.Id switch
        {
            3054 or 160 or 1209 => 0,
            1722 or 2663 => 1,
            2345 => 2,
            _ => -1,
        };
        if (kind >= 0) immunity[slot, kind] = gain ? status.ExpiresAt : default;
    }

    private uint LeavesAction(BozjaActor? viewer)
    {
        var slot = Party.FirstOrDefault(p => p.EntityId == viewer?.Actor.Id)?.Slot ?? -1;
        if (slot is < 0 or >= 64) return 0;
        var bit = 1UL << slot;
        if ((tenderStatuses & bit) != 0) return 20518;
        return (jealousStatuses & bit) != 0 ? 20519u : 0;
    }
}
