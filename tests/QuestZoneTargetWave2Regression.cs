using System.Numerics;
using BossMod;
using BossMod.QuestBattle;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;

internal static class QuestZoneTargetWave2Regression
{
    private static readonly DateTime startTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static Lumina.GameData? oracleData;

    private readonly record struct ZoneCase(
        uint Territory,
        uint CfcId,
        string SourceTypeName,
        bool ExpectedPartialOverride,
        uint[] SpecialOids);

    private static readonly ZoneCase[] wave2Zones =
    [
        new(287, 347, "BossMod.QuestBattle.ARealmReborn.ClassJobQuests.ACN.PincerManeuver", false, []),
        new(228, 302, "BossMod.QuestBattle.ARealmReborn.ClassJobQuests.ARC.ViolatorsWillBeShot", true, [0x5AB]),
        new(237, 307, "BossMod.QuestBattle.ARealmReborn.ClassJobQuests.LNC.ADangerousProposition", false, []),
        new(257, 318, "BossMod.QuestBattle.ARealmReborn.ClassJobQuests.PLD.TheRematch", true, [0x52C]),
        new(329, 378, "BossMod.QuestBattle.ARealmReborn.ClassJobQuests.SCH.TheBeastWithin", true, [0x5F3]),
        new(266, 324, "BossMod.QuestBattle.ARealmReborn.ClassJobQuests.THM.TheThreatOfSuperiority", false, []),
        new(301, 343, "BossMod.QuestBattle.ARealmReborn.MSQ.InTheEyesOfGodsAndMen", false, [0x6C9, 0x6C4]),
        new(270, 335, "BossMod.QuestBattle.ARealmReborn.MSQ.UnderneathTheSultantree", true, [0x3A5, 0x375]),
        new(473, 411, "BossMod.QuestBattle.Heavensward.ClassJobQuests.AST.FortuneFavorsTheBole", true, [0x10D0]),
        new(502, 439, "BossMod.QuestBattle.Heavensward.ClassJobQuests.SMN.ICouldHaveTrancedAllNight", false, [0x1321]),
        new(862, 663, "BossMod.QuestBattle.Shadowbringers.MSQ.WhenItRains", false, []),
        new(659, 464, "BossMod.QuestBattle.Stormblood.MSQ.InCrimsonItBegan", false, []),
    ];

    private static readonly uint[] pendingExcludedTerritories =
    [
        253, 254, 305, 313, 455, 460, 486, 658, 664, 667, 686, 690, 721, 726, 757, 859, 867, 932, 1020, 1022,
    ];

    internal static void Run(Action<string, Action> run)
    {
        run("Quest zone target Wave 2 BMR source oracle differential across all twelve territories", SourceOracleDifferential);
        run("Quest zone target Wave 2 FortuneFavorsTheBole combat gating and partial base preservation", FortuneCombatGating);
        run("Quest zone target Wave 2 TheRematch forbidden and TheBeastWithin/Eyes explicit pointless", NegativeAndForbidden);
        run("Quest zone target Wave 2 ownership excludes all twenty pending territories", PendingTerritoriesExcluded);
    }

    private static void Initialize()
    {
        if (MasterPlayer.MechanicRuntime.MechanicRuntimeEnvironment.IsInitialized)
        {
            return;
        }

        var path = Environment.GetEnvironmentVariable("FFXIV_SQPACK");
        Check(Directory.Exists(path), "Set FFXIV_SQPACK for real Quest Zone Wave 2 BMR source oracle.");
        oracleData = new(path!, new Lumina.LuminaOptions { DefaultExcelLanguage = Lumina.Data.Language.ChineseSimplified });
        MasterPlayer.MechanicRuntime.MechanicRuntimeEnvironment.Initialize(
            oracleData,
            ScriptServiceProxy.Create<Dalamud.Plugin.Services.IPluginLog>((_, _) => null));
    }

    private static void SourceOracleDifferential()
    {
        Initialize();
        var party = new HashSet<ulong> { 100UL, 101UL };

        foreach (var zone in wave2Zones)
        {
            Check(QuestZoneTargetWave2Rules.OwnsTerritory(zone.Territory)
                && QuestTargetPriority.OwnsTerritory(zone.Territory),
                $"Wave 2 territory {zone.Territory} is not registered in OwnsTerritory.");
            Check(QuestZoneTargetWave2Rules.PartialOverride(zone.Territory) == zone.ExpectedPartialOverride
                && QuestTargetPriority.PartialOverride(zone.Territory) == zone.ExpectedPartialOverride,
                $"Wave 2 territory {zone.Territory} PartialOverride mismatch.");

            var (legalActors, illegalActors) = BuildScenarioActors(zone.SpecialOids);
            var allActors = legalActors.Concat(illegalActors).ToArray();
            var oraclePriorities = EvaluateBmrOracle(zone.CfcId, zone.SourceTypeName, allActors);

            foreach (var illegal in illegalActors)
            {
                Check(!oraclePriorities.ContainsKey(illegal.Id),
                    $"BMR oracle unexpectedly admitted illegal actor {illegal.Id} in CFC {zone.CfcId}.");
                Check(QuestTargetPriority.Select(zone.Territory, [illegal], 0, Vector3.Zero, party, 0) == 0,
                    $"MP admitted illegal actor {illegal.Id} in territory {zone.Territory}.");
            }

            foreach (var actor in legalActors)
            {
                Check(oraclePriorities.TryGetValue(actor.Id, out var expectedPriority),
                    $"BMR oracle omitted legal actor {actor.Id} (OID 0x{actor.Oid:X}) in CFC {zone.CfcId}.");

                var selectedSingle = QuestTargetPriority.Select(zone.Territory, [actor], 0, Vector3.Zero, party, 0);
                var expectedSingle = expectedPriority >= 0 ? actor.Id : 0UL;
                Check(selectedSingle == expectedSingle,
                    $"Territory {zone.Territory} actor {actor.Id} (OID 0x{actor.Oid:X}) single select {selectedSingle} != {expectedSingle} (BMR priority {expectedPriority}).");

                var forbidden = QuestTargetPriority.ForbiddenTargets(zone.Territory, [actor], Vector3.Zero, party, 0).ToArray();
                var expectedForbidden = expectedPriority == AIHints.Enemy.PriorityForbidden;
                Check(forbidden.Contains(actor.Id) == expectedForbidden,
                    $"Territory {zone.Territory} actor {actor.Id} forbidden={forbidden.Contains(actor.Id)} != {expectedForbidden} (BMR priority {expectedPriority}).");

                var expectedAssigned = QuestZoneTargetWave2Rules.AssignedPriority(zone.Territory, actor);
                Check(QuestTargetPriority.Priority(zone.Territory, actor) == (expectedAssigned ?? 0),
                    $"Territory {zone.Territory} actor {actor.Id} Priority() mismatch with AssignedPriority.");
                Check(QuestTargetPriority.ExplicitlyPointless(zone.Territory, actor) == (expectedAssigned == -1),
                    $"Territory {zone.Territory} actor {actor.Id} ExplicitlyPointless mismatch.");
            }

            // Pairwise priority differential for every non-negative candidate pair against BMR oracle.
            var selectable = legalActors.Where(a => oraclePriorities[a.Id] >= 0).ToArray();
            for (var i = 0; i < selectable.Length; ++i)
            {
                for (var j = i + 1; j < selectable.Length; ++j)
                {
                    var left = selectable[i];
                    var right = selectable[j];
                    var leftPriority = oraclePriorities[left.Id];
                    var rightPriority = oraclePriorities[right.Id];

                    var pickNoCurrent = QuestTargetPriority.Select(zone.Territory, [left, right], 0, Vector3.Zero, party, 0);
                    var expectedNoCurrent = ExpectedBestTarget([left, right], oraclePriorities, 0, Vector3.Zero);
                    Check(pickNoCurrent == expectedNoCurrent,
                        $"Territory {zone.Territory} pair ({left.Id}:{leftPriority}, {right.Id}:{rightPriority}) pick {pickNoCurrent} != {expectedNoCurrent}.");

                    var pickKeepRight = QuestTargetPriority.Select(zone.Territory, [left, right], right.Id, Vector3.Zero, party, 0);
                    var expectedKeepRight = rightPriority >= leftPriority ? right.Id : left.Id;
                    Check(pickKeepRight == expectedKeepRight,
                        $"Territory {zone.Territory} pair keep-current ({left.Id}:{leftPriority}, {right.Id}:{rightPriority}) pick {pickKeepRight} != {expectedKeepRight}.");
                }
            }

            // Full-batch selection differential against BMR oracle.
            var fullSelected = QuestTargetPriority.Select(zone.Territory, allActors, 0, Vector3.Zero, party, 0);
            var fullExpected = ExpectedBestTarget(legalActors, oraclePriorities, 0, Vector3.Zero);
            Check(fullSelected == fullExpected,
                $"Territory {zone.Territory} full-batch select {fullSelected} != {fullExpected}.");

            var fullForbidden = QuestTargetPriority.ForbiddenTargets(zone.Territory, allActors, Vector3.Zero, party, 0).OrderBy(x => x).ToArray();
            var expectedForbiddenAll = legalActors.Where(a => oraclePriorities[a.Id] == AIHints.Enemy.PriorityForbidden).Select(a => a.Id).OrderBy(x => x).ToArray();
            Check(fullForbidden.SequenceEqual(expectedForbiddenAll),
                $"Territory {zone.Territory} full-batch forbidden targets mismatch.");
        }
    }

    private static void FortuneCombatGating()
    {
        var party = new HashSet<ulong> { 100UL, 101UL };
        var bossPassive = Enemy(1, 0x10D0, 4);
        var bossAggro = Enemy(2, 0x10D0, 6) with { AggroPlayer = true };
        var bossCombat = Enemy(3, 0x10D0, 8) with { InCombat = true };
        var addCombatOutsider = Enemy(4, 0x9999, 10) with { InCombat = true, TargetId = 999 };
        var addPassive = Enemy(5, 0x9999, 12);
        var addAggro = Enemy(6, 0x9999, 14) with { AggroPlayer = true };
        var bossCombatInvincible = Enemy(7, 0x10D0, 16) with { InCombat = true, Statuses = [new(671, 0, 1, DateTime.MaxValue)] };
        var addAggroInvincible = Enemy(8, 0x9999, 18) with { AggroPlayer = true, Statuses = [new(671, 0, 1, DateTime.MaxValue)] };

        Check(QuestTargetPriority.Select(473, [bossPassive, addPassive], 0, Vector3.Zero, party, 0) == 0,
            "FortuneFavorsTheBole must not promote out-of-combat passive 0x10D0.");
        Check(QuestTargetPriority.Select(473, [bossPassive, addAggro], 0, Vector3.Zero, party, 0) == 6,
            "FortuneFavorsTheBole out-of-combat enemy must retain base enmity priority.");
        Check(QuestTargetPriority.Select(473, [bossAggro, addCombatOutsider], 0, Vector3.Zero, party, 0) == 2,
            "FortuneFavorsTheBole out-of-combat aggro 0x10D0 ties at base 0 with in-combat ordinary add.");
        Check(QuestTargetPriority.Select(473, [bossCombat, addCombatOutsider], 4, Vector3.Zero, party, 0) == 3,
            "FortuneFavorsTheBole in-combat 0x10D0 must receive priority 1 over in-combat ordinary enemy.");
        Check(QuestTargetPriority.Select(473, [addCombatOutsider], 0, Vector3.Zero, party, 0) == 4,
            "FortuneFavorsTheBole in-combat ordinary enemy must receive priority 0 even without party target.");
        Check(QuestTargetPriority.Select(473, [bossCombatInvincible, addAggroInvincible], 0, Vector3.Zero, party, 0) == 7,
            "FortuneFavorsTheBole in-combat override must beat invincibility while out-of-combat keeps invincibility.");
        Check(QuestTargetPriority.Select(473, [bossCombat with { Hp = 1 }, addCombatOutsider], 3, Vector3.Zero, party, 0) == 4,
            "FortuneFavorsTheBole must preserve Pointless protection on in-combat 0x10D0.");
    }

    private static void NegativeAndForbidden()
    {
        var party = new HashSet<ulong> { 100UL, 101UL };

        // TheRematch (T257): 0x52C is PriorityForbidden (-4), unless PendingDead (-1).
        var leavold = Enemy(1, 0x52C, 4) with { AggroPlayer = true, InCombat = true };
        var leavoldDying = Enemy(2, 0x52C, 6) with { Hp = 1, AggroPlayer = true };
        var leavoldHighDying = Enemy(3, 0x52C, 8) with { Hp = 1, Position = new(0, 13, 0) };
        var ordinaryAggro = Enemy(4, 0x290, 10) with { AggroPlayer = true };
        var ordinaryPassive = Enemy(5, 0x290, 12);

        Check(QuestTargetPriority.Priority(257, leavold) == -4, "TheRematch 0x52C must have assigned priority -4.");
        Check(QuestTargetPriority.Select(257, [leavold, ordinaryPassive], 1, Vector3.Zero, party, 0) == 0,
            "TheRematch must never select forbidden 0x52C or passive ordinary enemy.");
        Check(QuestTargetPriority.Select(257, [leavold, ordinaryAggro], 1, Vector3.Zero, party, 0) == 4,
            "TheRematch must select ordinary aggro enemy while excluding 0x52C.");
        Check(QuestTargetPriority.ForbiddenTargets(257, [leavold, leavoldDying, leavoldHighDying, ordinaryAggro], Vector3.Zero, party, 0)
            .OrderBy(x => x).SequenceEqual([1UL, 3UL]),
            "TheRematch ForbiddenTargets must include viable/height-masked 0x52C and preserve sticky Pointless on dying 0x52C.");
        Check(!QuestTargetPriority.ExplicitlyPointless(257, leavold),
            "TheRematch -4 forbidden must remain distinct from -1 ExplicitlyPointless.");

        // TheBeastWithin (T329): 0x5F3 is ExplicitlyPointless (-1), partial override.
        var pointlessMob = Enemy(10, 0x5F3, 4) with { AggroPlayer = true };
        var beastOrdinary = Enemy(11, 0x5F4, 6) with { AggroPlayer = true };
        var beastPassive = Enemy(12, 0x5F4, 8);
        Check(QuestTargetPriority.ExplicitlyPointless(329, pointlessMob)
            && !QuestTargetPriority.ExplicitlyPointless(329, pointlessMob with { IsEnemy = false })
            && !QuestTargetPriority.ExplicitlyPointless(329, pointlessMob with { ObjectIndex = null }),
            "TheBeastWithin ExplicitlyPointless must require legal enemy classification.");
        Check(QuestTargetPriority.Select(329, [pointlessMob, beastPassive], 10, Vector3.Zero, party, 0) == 0
            && QuestTargetPriority.Select(329, [pointlessMob, beastOrdinary], 10, Vector3.Zero, party, 0) == 11,
            "TheBeastWithin must exclude 0x5F3 while preserving partial base priorities.");

        // InTheEyesOfGodsAndMen (T301): 0x6C9 => -1, 0x6C4 => 1, _ => 0 (full override).
        var ignored = Enemy(20, 0x6C9, 4) with { AggroPlayer = true };
        var favored = Enemy(21, 0x6C4, 6);
        var otherPassive = Enemy(22, 0x6C5, 8);
        Check(QuestTargetPriority.ExplicitlyPointless(301, ignored) && !QuestTargetPriority.ExplicitlyPointless(301, otherPassive),
            "InTheEyesOfGodsAndMen must mark 0x6C9 ExplicitlyPointless.");
        Check(QuestTargetPriority.Select(301, [ignored, favored, otherPassive], 20, Vector3.Zero, party, 0) == 21
            && QuestTargetPriority.Select(301, [ignored, otherPassive], 20, Vector3.Zero, party, 0) == 22
            && QuestTargetPriority.Select(301, [ignored], 20, Vector3.Zero, party, 0) == 0,
            "InTheEyesOfGodsAndMen priority tiers (0x6C4=1 > other=0 > 0x6C9=-1) failed.");
    }

    private static void PendingTerritoriesExcluded()
    {
        foreach (var territory in pendingExcludedTerritories)
        {
            Check(!QuestZoneTargetWave2Rules.OwnsTerritory(territory)
                && !QuestZoneTargetWave2Rules.PartialOverride(territory)
                && QuestZoneTargetWave2Rules.AssignedPriority(territory, Enemy(1, 0x1, 4)) == null,
                $"Pending/conflicting territory {territory} leaked into QuestZoneTargetWave2Rules.");
        }
    }

    private static (ReplayActorState[] Legal, ReplayActorState[] Illegal) BuildScenarioActors(uint[] specialOids)
    {
        var oids = specialOids.Append(0x9999u).Distinct().ToArray();
        var legal = new List<ReplayActorState>();
        ulong nextId = 1000;
        ushort nextIndex = 4;

        ReplayActorState Add(uint oid, Func<ReplayActorState, ReplayActorState> transform)
        {
            var id = nextId++;
            var index = nextIndex;
            nextIndex += 2;
            var actor = transform(Enemy(id, oid, index) with { Position = new((id - 1000) * 0.5f, 0, 0) });
            legal.Add(actor);
            return actor;
        }

        foreach (var oid in oids)
        {
            Add(oid, a => a); // passive
            Add(oid, a => a with { AggroPlayer = true }); // aggro without combat
            Add(oid, a => a with { InCombat = true, TargetId = 101 }); // combat attacking party
            Add(oid, a => a with { InCombat = true, TargetId = 999 }); // combat attacking non-party
            Add(oid, a => a with { AggroPlayer = true, Statuses = [new(671, 0, 1, startTime.AddSeconds(30))] }); // invincible
            Add(oid, a => a with { InCombat = true, Statuses = [new(671, 0, 1, startTime.AddSeconds(30))] }); // combat + invincible
            Add(oid, a => a with { AggroPlayer = true, Position = a.Position with { Y = 12.01f } }); // height > 12
            Add(oid, a => a with { AggroPlayer = true, Hp = 1, Position = a.Position with { Y = 12f } }); // inclusive height 12 -> Pointless
            Add(oid, a => a with { AggroPlayer = true, Hp = 1 }); // PendingDead
            Add(oid, a => a with { AggroPlayer = true, Hp = 1, NameId = 541 }); // Striking dummy (not PendingDead)
            Add(oid, a => a with { Hp = 1, Position = a.Position with { Y = 13f } }); // height > 12 before PendingDead
            Add(oid, a => a with { AggroPlayer = true, Hp = 100, IncomingEffects = [new(0, 1, 0, false, false) { HpDelta = -99 }] }); // incoming lethal
            Add(oid, a => a with { AggroPlayer = true, Hp = 1, IncomingEffects = [new(0, 1, 0, false, false) { HpDelta = 10 }] }); // incoming heal
            Add(oid, a => a with { AggroPlayer = true, FateId = 55 }); // mismatched fate
            Add(oid, a => a with { Hp = 1, FateId = 55 }); // fate mismatch before PendingDead
        }

        var probeOid = specialOids.Length > 0 ? specialOids[0] : 0x9999u;
        var illegal = new ReplayActorState[]
        {
            Enemy(9001, probeOid, nextIndex) with { Dead = true, Hp = 0 },
            Enemy(9002, probeOid, (ushort)(nextIndex + 2)) with { Targetable = false },
            Enemy(9003, probeOid, (ushort)(nextIndex + 4)) with { IsEnemy = false },
            Enemy(9004, probeOid, 3),
            Enemy(9005, probeOid, 200),
            Enemy(0xE0000000, probeOid, (ushort)(nextIndex + 6)),
        };

        return (legal.ToArray(), illegal);
    }

    private static Dictionary<ulong, int> EvaluateBmrOracle(uint cfcId, string expectedSourceType, ReplayActorState[] actors)
    {
        var ws = new WorldState(1, $"quest-zone-wave2-{cfcId}");
        ws.Frame.Timestamp = startTime;

        using var bmm = new BossModuleManager(ws);
        using var zmm = new ZoneModuleManager(ws);
        using var builder = new AIHintsBuilder(ws, bmm, zmm, null);

        ws.Execute(new ActorState.OpCreate(100, 0, 0, 0, "Player", 0, ActorType.Player, Class.PLD, 90,
            new(0, 0, 0, 0), 0.5f, new(1000, 1000, 0, 10000, 10000), true, true, 0, 0, 0));
        ws.Execute(new ActorState.OpCreate(101, 0, 2, 0, "Ally", 0, ActorType.Player, Class.WHM, 90,
            new(1, 0, 0, 0), 0.5f, new(1000, 1000, 0, 10000, 10000), true, true, 0, 0, 0));
        ws.Execute(new PartyState.OpModify(0, new(1000, 100, false, "Player")));
        ws.Execute(new PartyState.OpModify(1, new(1001, 101, false, "Ally")));

        foreach (var state in actors)
        {
            if (state.Id is 0 or 0xE0000000)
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

        using var zoneModule = ZoneModuleRegistry.CreateModule(ws, cfcId, BossModuleInfo.Maturity.Contributed);
        Check(zoneModule is QuestBattle qb && qb.GetType().FullName == expectedSourceType,
            $"CFC {cfcId} resolved unexpected BMR type {zoneModule?.GetType().FullName ?? "<null>"} (expected {expectedSourceType}).");

        var questBattle = (QuestBattle)zoneModule!;
        var player = ws.Party.Player()!;

        Dictionary<ulong, int> RunPass(QuestObjective? objective)
        {
            var hints = new AIHints();
            builder.Update(hints, 0, false);
            objective?.AddAIHints?.Invoke(player, hints);
            questBattle.AddQuestAIHints(player, hints);
            hints.Normalize();
            return hints.PotentialTargets.ToDictionary(e => e.Actor.InstanceID, e => e.Priority);
        }

        if (questBattle.Objectives.Count == 0)
        {
            return RunPass(null);
        }

        var baseline = RunPass(questBattle.Objectives[0]);
        for (var i = 1; i < questBattle.Objectives.Count; ++i)
        {
            var pass = RunPass(questBattle.Objectives[i]);
            Check(pass.Count == baseline.Count && pass.All(kv => baseline.TryGetValue(kv.Key, out var v) && v == kv.Value),
                $"CFC {cfcId} ({expectedSourceType}) objective #{i} produced different target priorities than objective #0.");
        }

        return baseline;
    }

    private static ulong ExpectedBestTarget(
        IEnumerable<ReplayActorState> actors,
        Dictionary<ulong, int> priorities,
        ulong current,
        Vector3 position)
        => actors
            .Where(a => priorities.TryGetValue(a.Id, out var p) && p >= 0)
            .OrderByDescending(a => priorities[a.Id])
            .ThenByDescending(a => a.Id == current)
            .ThenBy(a => Vector3.DistanceSquared(a.Position, position))
            .ThenBy(a => a.Id)
            .FirstOrDefault()?.Id ?? 0UL;

    private static ReplayActorState Enemy(ulong id, uint oid, ushort index) => new()
    {
        Id = id,
        Oid = oid,
        Kind = 2,
        ObjectIndex = index,
        Targetable = true,
        Hostile = true,
        IsEnemy = true,
        Hp = 100,
    };

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
