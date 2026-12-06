using System.Numerics;
using System.Reflection;
using System.Text.Json;
using ECommons.DalamudServices;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunQuestBossWave1(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        var sqpack = Environment.GetEnvironmentVariable("FFXIV_SQPACK");
        Check(!string.IsNullOrWhiteSpace(sqpack) && Directory.Exists(sqpack), "QuestBossWave1 requires actual client tables.");
        using var game = new Lumina.GameData(sqpack!, new Lumina.LuminaOptions
        {
            DefaultExcelLanguage = Lumina.Data.Language.ChineseSimplified,
        });
        var sampler = runtimeObject.GetType().Assembly.GetType("MasterPlayer.MechanicHost.LiveWorldSampler")!;
        var territory = sampler.GetField("_cachedTerritory", BindingFlags.Static | BindingFlags.NonPublic)!;
        var cfc = sampler.GetField("_cachedCfc", BindingFlags.Static | BindingFlags.NonPublic)!;
        var savedTerritory = territory.GetValue(null);
        var savedCfc = cfc.GetValue(null);
        var savedData = Svc.Data;
        typeof(Svc).GetProperty(nameof(Svc.Data))!.SetValue(null, new PalaceGameData(game));
        territory.SetValue(null, ushort.MaxValue);
        try
        {
            QuestBossWave1ReplayBody(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);
        }
        finally
        {
            typeof(Svc).GetProperty(nameof(Svc.Data))!.SetValue(null, savedData);
            territory.SetValue(null, savedTerritory);
            cfc.SetValue(null, savedCfc);
        }
    }

    private static void QuestBossWave1ReplayBody(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;

        object? MakeCast(uint action, double at, float total, Vector3 point, float rot = 0f, ulong target = 100)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, rot, target, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }

        void Seek(string scriptId, double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(scriptId)
                && (string)manager.ErrorMessage == "", $"{scriptId} actual routing {at}: {manager.ErrorMessage}");
        }

        void VerifyStandard(string id, uint territory, uint primaryOid, Vector3 center, uint castAction, bool pullByPosition = false)
        {
            Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
            var playerPos0 = pullByPosition ? center + new Vector3(0f, 0f, 20f) : center + new Vector3(0f, 0f, 5f);
            var playerPos1 = center + new Vector3(0f, 0f, 3f);
            load(id,
            [
                Header(territory),
                Frame(territory, 0, [
                    Actor(1, primaryOid, center, combat: false, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, isEnemy: true),
                    Actor(100, 0, playerPos0, combat: false),
                ], true, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(territory, 1.0, [
                    Actor(1, primaryOid, center, combat: true, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, cast: MakeCast(castAction, 1.0, 5.0f, playerPos1), isEnemy: true),
                    Actor(100, 0, playerPos1, combat: true),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(territory, 8.0, [
                    Actor(1, primaryOid, center, combat: true, dead: true, targetable: false, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, isEnemy: true),
                    Actor(100, 0, playerPos1, combat: true),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
            ]);
            Seek(id, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{id} preview + danger: p={previews().Length} d={dangers()}");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)castAction })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)castAction }),
                $"{id} generic dodge suppression");
            if (!pullByPosition)
            {
                Seek(id, 9.0);
                Check(previews().Length == 0 && dangers() == 0, $"{id} death releases outputs");
            }
            Seek(id, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{id} reverse seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, $"{id} stop cleans owner");
            Console.WriteLine($"PASS production {id}");
        }

        VerifyStandard("masterplayer.quest.warriorofdarkness", 592u, 0x17CDu, Vector3.Zero, 6685u);
        VerifyStandard("masterplayer.quest.faunehm", 714u, 0x1CDDu, new(4f, 0f, 248.5f), 8935u);
        VerifyStandard("masterplayer.quest.lakshmi", 403u, 0x1FD2u, new(250f, 0f, -353f), 9875u);
        VerifyStandard("masterplayer.quest.fordolaremlupis", 684u, 0x1B7Du, Vector3.Zero, 9110u);
        VerifyStandard("masterplayer.quest.aethericshadow", 868u, 0x2AC7u, new(73.6f, 0f, -743.6f), 17476u);

        // Ovoo: proximity pull (P0 -> P1 via 0x1B38 targetable)
        {
            const string ID = "masterplayer.quest.ovoo";
            var center = new Vector3(354f, 0f, 296.5f);
            Check((bool)manager.IsScriptEnabled(ID), $"{ID} default enabled");
            load(ID,
            [
                Header(688u),
                Frame(688u, 0, [
                    Actor(1, 0x1EA4E1u, center, targetable: false, isEnemy: true),
                    Actor(21, 0x1B38u, center, targetable: true, isEnemy: true),
                    Actor(20, 0x233Cu, center, isEnemy: true),
                    Actor(100, 0, center + new Vector3(0f, 0f, 10f)),
                ], true, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(688u, 1.0, [
                    Actor(1, 0x1EA4E1u, center, targetable: false, isEnemy: true),
                    Actor(21, 0x1B38u, center, targetable: true, isEnemy: true),
                    Actor(20, 0x233Cu, center, cast: MakeCast(8389u, 1.0, 5.0f, center), isEnemy: true),
                    Actor(100, 0, center + new Vector3(0f, 0f, 3f)),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
            ]);
            Seek(ID, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{ID} P1 preview + danger");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)8389u }),
                $"{ID} generic dodge suppression");
            stop();
            Check(previews().Length == 0 && dangers() == 0, $"{ID} stop cleans owner");
            Console.WriteLine($"PASS production {ID}");
        }

        // SecondOrderRocksplitter: viewer InCombat pull, TunnelShaker, HP == 1 completion
        {
            const string ID = "masterplayer.quest.secondorderrocksplitter";
            Check((bool)manager.IsScriptEnabled(ID), $"{ID} default enabled");
            load(ID,
            [
                Header(954u),
                Frame(954u, 0, [
                    Actor(1, 0x3187u, Vector3.Zero, combat: false, isEnemy: true),
                    Actor(2, 0x3107u, Vector3.Zero, combat: false, isEnemy: true),
                    Actor(20, 0x233Cu, Vector3.Zero, isEnemy: true),
                    Actor(100, 0, new(0f, 0f, 3f), combat: false),
                ], true, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(954u, 1.0, [
                    Actor(1, 0x3187u, Vector3.Zero, combat: false, isEnemy: true),
                    Actor(2, 0x3107u, Vector3.Zero, combat: true, isEnemy: true),
                    Actor(20, 0x233Cu, Vector3.Zero, cast: MakeCast(22949u, 1.0, 6.0f, Vector3.Zero), isEnemy: true),
                    Actor(100, 0, new(0f, 0f, 3f), combat: true),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
            ]);
            Seek(ID, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{ID} preview + danger");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)22949u }),
                $"{ID} generic dodge suppression");
            Seek(ID, 0.2);
            Check(previews().Length == 0 && dangers() == 0, $"{ID} pre-combat clean");
            Seek(ID, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{ID} seek forward reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, $"{ID} stop cleans owner");
            Console.WriteLine($"PASS production {ID}");
        }

        // Sophrosyne: P0 -> P1 via 0x29D0 targetable + death release
        {
            const string ID = "masterplayer.quest.sophrosyne";
            var center = new Vector3(-651.8f, 0f, -127.25f);
            Check((bool)manager.IsScriptEnabled(ID), $"{ID} default enabled");
            load(ID,
            [
                Header(870u),
                Frame(870u, 0, [
                    Actor(1, 0x29CEu, center, combat: false, isEnemy: true),
                    Actor(2, 0x29D0u, center, targetable: false, isEnemy: true),
                    Actor(20, 0x233Cu, center, isEnemy: true),
                    Actor(100, 0, center + new Vector3(0f, 0f, 3f)),
                ], true, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(870u, 1.0, [
                    Actor(1, 0x29CEu, center, combat: true, isEnemy: true),
                    Actor(2, 0x29D0u, center, targetable: true, isEnemy: true),
                    Actor(20, 0x233Cu, center, cast: MakeCast(16909u, 1.0, 5.0f, center), isEnemy: true),
                    Actor(100, 0, center + new Vector3(0f, 0f, 3f)),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(870u, 8.0, [
                    Actor(1, 0x29CEu, center, combat: true, dead: true, targetable: false, isEnemy: true),
                    Actor(2, 0x29D0u, center, dead: true, targetable: false, isEnemy: true),
                    Actor(20, 0x233Cu, center, isEnemy: true),
                    Actor(100, 0, center + new Vector3(0f, 0f, 3f)),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
            ]);
            Seek(ID, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{ID} P1 preview + danger");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)16909u }),
                $"{ID} generic dodge suppression");
            Seek(ID, 9.0);
            Check(previews().Length == 0 && dangers() == 0, $"{ID} BossP2 death releases outputs");
            Seek(ID, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{ID} reverse seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, $"{ID} stop cleans owner");
            Console.WriteLine($"PASS production {ID}");
        }
    }
}
