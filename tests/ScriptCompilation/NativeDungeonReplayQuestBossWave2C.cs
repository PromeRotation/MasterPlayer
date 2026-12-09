using System.Numerics;
using System.Reflection;
using System.Text.Json;
using ECommons.DalamudServices;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunQuestBossWave2C(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        var sqpack = Environment.GetEnvironmentVariable("FFXIV_SQPACK");
        Check(!string.IsNullOrWhiteSpace(sqpack) && Directory.Exists(sqpack), "QuestBossWave2C requires actual client tables.");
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
            QuestBossWave2CReplayBody(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);
        }
        finally
        {
            typeof(Svc).GetProperty(nameof(Svc.Data))!.SetValue(null, savedData);
            territory.SetValue(null, savedTerritory);
            cfc.SetValue(null, savedCfc);
        }
    }

    private static void QuestBossWave2CReplayBody(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        _ = runtimeObject;
        dynamic manager = managerObject;
        dynamic controller = controllerObject;

        object? MakeCast(uint action, double at, float total, Vector3 point, float rot = 0f, ulong target = 100)
        {
            if (action == 0)
            {
                return null;
            }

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

        void VerifyStandard(string id, uint territory, uint primaryOid, Vector3 center, uint castAction)
        {
            Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
            var playerPos0 = center + new Vector3(0f, 0f, 5f);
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
            Seek(id, 9.0);
            Check(previews().Length == 0 && dangers() == 0, $"{id} death releases outputs");
            Seek(id, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{id} reverse seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, $"{id} stop cleans owner");
            Console.WriteLine($"PASS production {id}");
        }

        // Ranjit: exits on 0x295D gaining DownForTheCount (SID 783)
        {
            const string ID = "masterplayer.quest.ranjit";
            var center = new Vector3(-203f, 0f, 395f);
            var playerPos = center + new Vector3(0f, 0f, 3f);
            Check((bool)manager.IsScriptEnabled(ID), $"{ID} default enabled");
            load(ID,
            [
                Header(860u),
                Frame(860u, 0, [
                    Actor(1, 0x295Cu, center, combat: false, isEnemy: true),
                    Actor(2, 0x295Du, center + new Vector3(3f, 0f, 0f), combat: false, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, isEnemy: true),
                    Actor(100, 0, playerPos, combat: false),
                ], true, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(860u, 1.0, [
                    Actor(1, 0x295Cu, center, combat: true, isEnemy: true),
                    Actor(2, 0x295Du, center + new Vector3(3f, 0f, 0f), combat: true, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, cast: MakeCast(16430u, 1.0, 5.0f, playerPos), isEnemy: true),
                    Actor(100, 0, playerPos, combat: true),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(860u, 8.0, [
                    Actor(1, 0x295Cu, center, combat: true, dead: true, targetable: false, isEnemy: true),
                    Actor(2, 0x295Du, center + new Vector3(3f, 0f, 0f), combat: true, stackedStatus: 783u, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, isEnemy: true),
                    Actor(100, 0, playerPos, combat: true),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
            ]);
            Seek(ID, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{ID} preview + danger: p={previews().Length} d={dangers()}");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)16430u })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)16430u }),
                $"{ID} generic dodge suppression");
            Seek(ID, 9.0);
            Check(previews().Length == 0 && dangers() == 0, $"{ID} DownForTheCount releases outputs");
            Seek(ID, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{ID} reverse seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, $"{ID} stop cleans owner");
            Console.WriteLine($"PASS production {ID}");
        }

        VerifyStandard("masterplayer.quest.archultima", 893u, 0x2C85u, new(240f, 0f, 230f), 18959u);
        VerifyStandard("masterplayer.quest.bovian", 876u, 0x2977u, new(-440f, 0f, -691f), 16595u);
        VerifyStandard("masterplayer.quest.tadricthevainglorious", 873u, 0x2919u, new(100f, 0f, 100f), 15539u);
        VerifyStandard("masterplayer.quest.balamquitz", 875u, 0x29EEu, new(-247.11f, 0f, 688.33f), 17148u);
        VerifyStandard("masterplayer.quest.yxtlilton", 874u, 0x29B0u, new(-120f, 0f, -770f), 17014u);
    }
}
