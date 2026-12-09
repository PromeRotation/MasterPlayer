using System.Numerics;
using BossMod;
using BossMod.QuestBattle;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;

internal static class QuestZoneWave3Regression
{
    private static readonly DateTime startTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static Lumina.GameData? oracleData;

    internal static void Run(Action<string, Action> run)
    {
        run("Quest zone Wave 3 CN Lumina metadata and action cast tables", LuminaMetadata);
        run("Quest zone Wave 3 ASpectacleForTheAges BMR oracle differential", ASpectacleForTheAgesDifferential);
        run("Quest zone Wave 3 RiseOfTheMachinists BMR oracle differential", RiseOfTheMachinistsDifferential);
        run("Quest zone Wave 3 AnUnforeseenBargain BMR oracle differential", AnUnforeseenBargainDifferential);
    }

    private static void Initialize()
    {
        if (oracleData != null && MasterPlayer.MechanicRuntime.MechanicRuntimeEnvironment.IsInitialized)
        {
            return;
        }

        var path = Environment.GetEnvironmentVariable("FFXIV_SQPACK");
        Check(Directory.Exists(path), "Set FFXIV_SQPACK for real Quest Zone Wave 3 BMR source oracle.");
        oracleData ??= new(path!, new Lumina.LuminaOptions { DefaultExcelLanguage = Lumina.Data.Language.ChineseSimplified });
        if (!MasterPlayer.MechanicRuntime.MechanicRuntimeEnvironment.IsInitialized)
        {
            MasterPlayer.MechanicRuntime.MechanicRuntimeEnvironment.Initialize(
                oracleData,
                ScriptServiceProxy.Create<Dalamud.Plugin.Services.IPluginLog>((_, _) => null));
        }
    }

    private static void LuminaMetadata()
    {
        Initialize();
        var cfcs = oracleData!.GetExcelSheet<Lumina.Excel.Sheets.ContentFinderCondition>()!;
        var territories = oracleData.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>()!;
        var actions = oracleData.GetExcelSheet<Lumina.Excel.Sheets.Action>()!;

        foreach (var (cfcId, territoryId) in new[] { (167u, 533u), (426u, 489u), (910u, 1120u) })
        {
            Check(cfcs.GetRowOrDefault(cfcId) is { } cfc && cfc.TerritoryType.RowId == territoryId,
                $"CN CFC {cfcId} expected territory {territoryId}.");
            Check(territories.GetRowOrDefault(territoryId) is { } territory && territory.ContentFinderCondition.RowId == cfcId,
                $"CN Territory {territoryId} expected CFC {cfcId}.");
        }

        Check(actions.GetRowOrDefault(AnUnforeseenBargainGazeRules.GazeActionId) is { } gazeAction
            && gazeAction.Cast100ms == 60 && gazeAction.ExtraCastTime100ms == 0,
            $"Action {AnUnforeseenBargainGazeRules.GazeActionId} mismatch.");
    }

    private static void ASpectacleForTheAgesDifferential()
    {
        Initialize();
        var center = new Vector3(-35.75f, 0f, -205.5f);
        ReplayActorState[] actors =
        [
            new() { Id = 100, Oid = 0, Kind = 1, Targetable = true, Hp = 1000, MaxHp = 1000, Position = center },
            new() { Id = 2, Oid = 0x1550, Kind = 2, ObjectIndex = 2, Targetable = true, IsEnemy = true, Hostile = true, Hp = 1000, MaxHp = 1000, Position = center + new Vector3(4f, 0f, 0f), AggroPlayer = true },
            new() { Id = 3, Oid = 0x1551, Kind = 2, ObjectIndex = 4, Targetable = true, IsEnemy = true, Hostile = true, Hp = 1000, MaxHp = 1000, Position = center + new Vector3(12f, 0f, 0f), Statuses = [new(350u, 0, 0, startTime.AddSeconds(30))] },
            new() { Id = 4, Oid = 0x1551, Kind = 2, ObjectIndex = 6, Targetable = true, IsEnemy = true, Hostile = true, Hp = 1, MaxHp = 1000, Position = center + new Vector3(2f, 0f, 0f), Statuses = [new(350u, 0, 0, startTime.AddSeconds(30))] },
        ];

        var oraclePriorities = EvaluateZoneOracle(167u, "BossMod.QuestBattle.Heavensward.MSQ.ASpectacleForTheAges", actors);
        Check(oraclePriorities[2] == 0 && oraclePriorities[3] == 1 && oraclePriorities[4] == -1,
            $"ASpectacleForTheAges BMR oracle mismatch: 2={oraclePriorities[2]}, 3={oraclePriorities[3]}, 4={oraclePriorities[4]}.");

        var encounter = new DungeonEncounter(533);
        DungeonActor[] preAldynn =
        [
            new(100, 0, center, PartySlot: 0, Hostile: false, Player: true, Hp: 1000, MaxHp: 1000),
            new(2, 0x1550, center + new Vector3(4f, 0f, 0f), Hostile: true, Targetable: true, Hp: 1000, MaxHp: 1000, AggroPlayer: true, IsEnemy: true, ObjectIndex: 2),
            new(3, 0x1551, center + new Vector3(12f, 0f, 0f), Hostile: true, Targetable: true, Statuses: [350u], Hp: 1000, MaxHp: 1000, IsEnemy: true, ObjectIndex: 4),
            new(4, 0x1551, center + new Vector3(2f, 0f, 0f), Hostile: true, Targetable: true, Statuses: [350u], Hp: 1, MaxHp: 1000, IsEnemy: true, ObjectIndex: 6),
        ];
        encounter.Synchronize(preAldynn, center, startTime, playerId: 100);
        Check(encounter.PriorityTarget(0, center) == 3, "Pre-Aldynn should prioritize status 350 enemy (3) over non-status enemy (2) and PendingDead (4).");

        DungeonActor[] withAldynn =
        [
            .. preAldynn,
            new(1, 0x154E, center, InCombat: true, TargetId: 100, Hostile: true, Targetable: true, Hp: 1000, MaxHp: 1000, IsEnemy: true, ObjectIndex: 8),
            new(5, 0x1552, center + new Vector3(20f, 0f, 0f), Hostile: true, Targetable: true, Hp: 1000, MaxHp: 1000, IsEnemy: true, ObjectIndex: 10),
        ];
        encounter.Synchronize(withAldynn, center, startTime.AddSeconds(1), playerId: 100);
        Check(encounter.PriorityTarget(0, center) == 5, "During Aldynn, Tizona (0x1552) must out-prioritize status 350 enemies.");
    }

    private static void RiseOfTheMachinistsDifferential()
    {
        Initialize();
        ReplayActorState player = new() { Id = 100, Oid = 0, Kind = 1, Targetable = true, Hp = 1000, MaxHp = 1000 };
        ReplayActorState tedal1 = new() { Id = 10, Oid = 0x1158u, Kind = 2, SubKind = 5, Targetable = true, IsEnemy = false, Hostile = false, Hp = 1000, MaxHp = 1000 };
        ReplayActorState tedal2 = new() { Id = 11, Oid = 0x1158u, Kind = 2, SubKind = 5, Targetable = true, IsEnemy = false, Hostile = false, Hp = 1000, MaxHp = 1000 };
        ReplayActorState aggroEnemy = new() { Id = 1, Oid = 0x1159u, Kind = 2, ObjectIndex = 2, Targetable = true, IsEnemy = true, Hostile = true, Hp = 1000, MaxHp = 1000, AggroPlayer = true, TargetId = 100, Position = new(2f, 0f, 0f) };
        ReplayActorState tedal1Attacker = new() { Id = 2, Oid = 0x115Au, Kind = 2, ObjectIndex = 4, Targetable = true, IsEnemy = true, Hostile = true, Hp = 1000, MaxHp = 1000, TargetId = 10, Position = new(10f, 0f, 0f) };
        ReplayActorState tedal2Attacker = new() { Id = 3, Oid = 0x115Bu, Kind = 2, ObjectIndex = 6, Targetable = true, IsEnemy = true, Hostile = true, Hp = 1000, MaxHp = 1000, TargetId = 11, Position = new(1f, 0f, 0f) };

        var state = new RiseOfTheMachinistsPriorityState();
        ReplayActorState[] preTedal = [player, aggroEnemy, tedal1Attacker];
        state.Observe(preTedal, startTime);
        var mpPre = QuestTargetPriority.Select(489u, preTedal, 0, Vector3.Zero, new HashSet<ulong> { 100UL }, 0, state.PriorityFor);
        var bmrPre = EvaluateZoneOracle(426u, "BossMod.QuestBattle.Heavensward.ClassJobQuests.MCH.RiseOfTheMachinists", preTedal, createFirstTedal: false);
        Check(bmrPre[1] == 0 && bmrPre[2] == -3 && mpPre == 1,
            $"RiseOfTheMachinists pre-Tedal mismatch: BMR(1={bmrPre[1]},2={bmrPre[2]}), MP={mpPre}.");

        ReplayActorState[] withTedal = [player, tedal1, aggroEnemy, tedal1Attacker, tedal2Attacker];
        state.Observe(withTedal, startTime.AddSeconds(1));
        var mpWith = QuestTargetPriority.Select(489u, withTedal, 0, Vector3.Zero, new HashSet<ulong> { 100UL }, 0, state.PriorityFor);
        var bmrWith = EvaluateZoneOracle(426u, "BossMod.QuestBattle.Heavensward.ClassJobQuests.MCH.RiseOfTheMachinists", withTedal, createFirstTedal: true);
        Check(bmrWith[2] == 5 && bmrWith[1] == 0 && bmrWith[3] == -3 && mpWith == 2,
            $"RiseOfTheMachinists latched-Tedal mismatch: BMR(1={bmrWith[1]},2={bmrWith[2]},3={bmrWith[3]}), MP={mpWith}.");

        ReplayActorState[] secondTedalLater = [player, tedal2, aggroEnemy, tedal2Attacker];
        state.Observe(secondTedalLater, startTime.AddSeconds(2));
        var mpLater = QuestTargetPriority.Select(489u, secondTedalLater, 0, Vector3.Zero, new HashSet<ulong> { 100UL }, 0, state.PriorityFor);
        Check(state.TedalId == 10 && mpLater == 1, "Latched Tedal ID must not be overwritten on forward frames.");

        state.Observe(secondTedalLater, startTime.AddSeconds(0.5));
        Check(state.TedalId == 11, "Reverse Seek must clear and re-latch Tedal.");
    }

    private static void AnUnforeseenBargainDifferential()
    {
        Initialize();
        var playerPos = new Vector3(0f, 0f, 0f);
        var casterPos = new Vector3(0f, 0f, 10f);
        var castFinish = startTime.AddSeconds(0.5);

        ReplayActorState player = new() { Id = 100, Oid = 0, Kind = 1, Targetable = true, Hp = 1000, MaxHp = 1000, Position = playerPos };
        ReplayActorState caster = new()
        {
            Id = 1,
            Oid = 0x3D70u,
            Kind = 2,
            ObjectIndex = 2,
            Targetable = true,
            IsEnemy = true,
            Hostile = true,
            Hp = 1000,
            MaxHp = 1000,
            Position = casterPos,
            Cast = new(AnUnforeseenBargainGazeRules.GazeActionId, 100, casterPos, 0f, startTime, castFinish, false, false),
        };
        ReplayActorState otherCaster = new()
        {
            Id = 2,
            Oid = 0x3D72u,
            Kind = 2,
            ObjectIndex = 4,
            Targetable = true,
            IsEnemy = true,
            Hostile = true,
            Hp = 1000,
            MaxHp = 1000,
            Position = new(10f, 0f, 0f),
            Cast = new(12345u, 100, new(10f, 0f, 0f), 0f, startTime, castFinish, false, false),
        };

        var ws = new WorldState(1, "oracle-unforeseen-bargain");
        ws.Frame.Timestamp = startTime;
        using var bmm = new BossModuleManager(ws);
        using var zmm = new ZoneModuleManager(ws);
        using var builder = new AIHintsBuilder(ws, bmm, zmm, null);
        ws.Execute(new ActorState.OpCreate(100, 0x1, -1, 0, "Player", 0, ActorType.Player, Class.RPR, 90,
            new(playerPos, 0f), 0.5f, new(1000, 1000, 0, 10000, 10000), true, true, 0, 0, 0));
        ws.Actors.Find(100)!.InCombat = true;
        ws.Execute(new PartyState.OpModify(0, new(1000, 100, false, "Player")));
        ws.Execute(new ActorState.OpCreate(1, caster.Oid, 2, 0, "Caster", 0, ActorType.Enemy, Class.None, 90,
            new(casterPos, 0f), 1f, new(1000, 1000, 0, 0, 0), true, false, 0, 0, 0));
        ws.Execute(new ActorState.OpCastInfo(1, new ActorCastInfo
        {
            Action = new(ActionType.Spell, AnUnforeseenBargainGazeRules.GazeActionId),
            TargetID = 100,
            Location = casterPos,
            TotalTime = 6f,
            ElapsedTime = 5.8f,
        }));
        ws.Execute(new ActorState.OpCreate(2, otherCaster.Oid, 4, 0, "Other", 0, ActorType.Enemy, Class.None, 90,
            new(otherCaster.Position, 0f), 1f, new(1000, 1000, 0, 0, 0), true, false, 0, 0, 0));
        ws.Execute(new ActorState.OpCastInfo(2, new ActorCastInfo
        {
            Action = new(ActionType.Spell, 12345u),
            TargetID = 100,
            Location = otherCaster.Position,
            TotalTime = 6f,
            ElapsedTime = 5.8f,
        }));

        using var zoneModule = ZoneModuleRegistry.CreateModule(ws, 910u, BossModuleInfo.Maturity.Contributed);
        Check(zoneModule is QuestBattle qb && qb.GetType().FullName == "BossMod.QuestBattle.Endwalker.MSQ.AnUnforeseenBargain",
            $"CFC 910 resolved unexpected BMR type {zoneModule?.GetType().FullName ?? "<null>"}.");

        var hints = new AIHints();
        builder.Update(hints, 0, false);
        hints.ForbiddenDirections.Clear();
        ((QuestBattle)zoneModule!).AddQuestAIHints(ws.Party.Player()!, hints);

        var mpGazes = AnUnforeseenBargainGazeRules.Collect([player, caster, otherCaster], playerPos);
        Check(hints.ForbiddenDirections.Count == 1 && mpGazes.Count == 1,
            $"Gaze count mismatch: BMR={hints.ForbiddenDirections.Count}, MP={mpGazes.Count}.");

        var bmrDir = hints.ForbiddenDirections[0];
        var mpDir = mpGazes[0];
        Check(MathF.Abs(bmrDir.center.Rad - mpDir.CenterAngle) < 1e-4f
            && MathF.Abs(bmrDir.halfWidth.Rad - mpDir.HalfWidth) < 1e-4f
            && Math.Abs((bmrDir.activation - mpDir.FinishAt).TotalSeconds) < 1e-4,
            $"Gaze parameters mismatch: BMR=({bmrDir.center.Rad},{bmrDir.halfWidth.Rad},{bmrDir.activation:O}), MP=({mpDir.CenterAngle},{mpDir.HalfWidth},{mpDir.FinishAt:O}).");

        Check(AnUnforeseenBargainGazeRules.IsLookingAtGaze(mpGazes, 0f), "Player facing +Z toward caster should trigger gaze warning.");
        var facingTooEarly = AnUnforeseenBargainGazeRules.SolveFacing(mpGazes, 0f, startTime.AddSeconds(-1.0));
        Check(facingTooEarly == null, "SolveFacing should not lock facing before 0.75s lead window.");
        var facingNow = AnUnforeseenBargainGazeRules.SolveFacing(mpGazes, 0f, startTime);
        Check(facingNow is { } f && !AnUnforeseenBargainGazeRules.IsLookingAtGaze(mpGazes, f),
            $"SolveFacing returned invalid facing {facingNow}.");
    }

    private static Dictionary<ulong, int> EvaluateZoneOracle(
        uint cfcId,
        string expectedSourceType,
        ReplayActorState[] actors,
        bool createFirstTedal = false)
    {
        var ws = new WorldState(1, $"oracle-{cfcId}");
        ws.Frame.Timestamp = startTime;
        using var bmm = new BossModuleManager(ws);
        using var zmm = new ZoneModuleManager(ws);
        using var builder = new AIHintsBuilder(ws, bmm, zmm, null);

        var playerState = actors.First(a => a.Id == 100);
        ws.Execute(new ActorState.OpCreate(100, 0x1, -1, 0, "Player", 0, ActorType.Player, Class.MCH, 50,
            new(playerState.Position, 0), 0.5f, new(1000, 1000, 0, 10000, 10000), true, true, 0, 0, 0));
        ws.Execute(new PartyState.OpModify(0, new(1000, 100, false, "Player")));

        using var zoneModule = ZoneModuleRegistry.CreateModule(ws, cfcId, BossModuleInfo.Maturity.Contributed);
        Check(zoneModule is QuestBattle qb && qb.GetType().FullName == expectedSourceType,
            $"CFC {cfcId} resolved unexpected BMR type {zoneModule?.GetType().FullName ?? "<null>"}.");

        foreach (var state in actors)
        {
            if (state.Id is 0 or 0xE0000000 or 100)
            {
                continue;
            }

            if (state.Oid == 0x1158u && !createFirstTedal)
            {
                continue;
            }

            var spawnIndex = state.ObjectIndex ?? -1;
            var isAlly = state.IsEnemy != true;
            ws.Execute(new ActorState.OpCreate(
                state.Id,
                state.Oid,
                spawnIndex,
                0,
                $"E{state.Id}",
                state.NameId,
                ActorType.Enemy,
                Class.None,
                50,
                new(state.Position, 0),
                1f,
                new(state.Hp, Math.Max(state.Hp, 100u), 0, 0, 0),
                state.Targetable,
                isAlly,
                0,
                state.FateId ?? 0,
                0));

            var actor = ws.Actors.Find(state.Id)!;
            actor.IsDead = state.Dead;
            actor.InCombat = state.InCombat;
            actor.AggroPlayer = state.AggroPlayer;
            actor.TargetID = state.TargetId;

            for (var s = 0; s < state.Statuses.Length; ++s)
            {
                var status = state.Statuses[s];
                ws.Execute(new ActorState.OpStatus(state.Id, s, new(status.Id, status.Param, status.ExpiresAt, status.SourceId)));
            }

            foreach (var incoming in state.IncomingEffects)
            {
                actor.PendingHPDifferences.Add(new(default, incoming.HpDelta));
            }
        }

        var questBattle = (QuestBattle)zoneModule!;
        var player = ws.Party.Player()!;
        var hints = new AIHints();
        builder.Update(hints, 0, false);
        if (questBattle.Objectives.Count > 0)
        {
            questBattle.Objectives[0].AddAIHints?.Invoke(player, hints);
        }

        questBattle.AddQuestAIHints(player, hints);
        hints.Normalize();
        return hints.PotentialTargets.ToDictionary(e => e.Actor.InstanceID, e => e.Priority);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
