using System.Numerics;
using System.Reflection;
using System.Text.Json;
using ECommons.DalamudServices;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunQuestBossWave2B(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        var sqpack = Environment.GetEnvironmentVariable("FFXIV_SQPACK");
        Check(!string.IsNullOrWhiteSpace(sqpack) && Directory.Exists(sqpack), "QuestBossWave2B requires actual client tables.");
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
            QuestBossWave2BReplayBody(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);
        }
        finally
        {
            typeof(Svc).GetProperty(nameof(Svc.Data))!.SetValue(null, savedData);
            territory.SetValue(null, savedTerritory);
            cfc.SetValue(null, savedCfc);
        }
    }

    private static void QuestBossWave2BReplayBody(object managerObject, object runtimeObject, object controllerObject,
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

        void VerifyBoss(string id, uint territory, uint primaryOid, Vector3 center, uint castAction, bool playerCombatPull = false)
        {
            Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
            var playerPos = center + new Vector3(0f, 0f, 3f);
            load(id,
            [
                Header(territory),
                Frame(territory, 0, [
                    Actor(1, primaryOid, center, combat: playerCombatPull, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, isEnemy: true),
                    Actor(100, 0, playerPos, combat: false),
                ], true, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(territory, 1.0, [
                    Actor(1, primaryOid, center, combat: true, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, cast: MakeCast(castAction, 1.0, 5.0f, playerPos), isEnemy: true),
                    Actor(100, 0, playerPos, combat: true),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(territory, 8.0, [
                    Actor(1, primaryOid, center, combat: true, dead: true, targetable: false, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, isEnemy: true),
                    Actor(100, 0, playerPos, combat: true),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
            ]);
            Seek(id, 0.2);
            Check(previews().Length == 0 && dangers() == 0, $"{id} pre-pull clean");
            Seek(id, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{id} preview + danger: p={previews().Length} d={dangers()}");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)castAction })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)castAction }),
                $"{id} generic dodge suppression");
            Seek(id, 9.0);
            Check(previews().Length == 0 && dangers() == 0, $"{id} death releases outputs");
            Seek(id, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{id} reverse seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, $"{id} stop cleans owner");
            Console.WriteLine($"PASS production {id}");
        }

        VerifyBoss("masterplayer.quest.terminusidolizer", 1012u, 0x35E9u, new(-300.75f, 0f, 151.46f), 27004u);
        VerifyBoss("masterplayer.quest.terminuslacerator", 1012u, 0x35ECu, new(-260.28f, 0f, 80.73f), 27014u);
        VerifyBoss("masterplayer.quest.telotekgamma", 977u, 0x3376u, new(0f, 0f, -180f), 24843u);
        VerifyBoss("masterplayer.quest.lunarodin", 977u, 0x3200u, new(146.5f, 0f, 84.5f), 24698u, playerCombatPull: true);
        VerifyBoss("masterplayer.quest.lunarravana", 977u, 0x3201u, new(-144f, 0f, 83f), 24046u, playerCombatPull: true);
        VerifyBoss("masterplayer.quest.guidancesystem", 925u, 0x2DFFu, new(-15f, 0f, 610f), 21492u);
        VerifyBoss("masterplayer.quest.thesapphireweapon", 926u, 0x2DFAu, new(-15f, 0f, 610f), 20341u);
    }
}
