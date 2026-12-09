using System.Numerics;
using System.Reflection;
using System.Text.Json;
using ECommons.DalamudServices;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunQuestBossWave2A(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        var sqpack = Environment.GetEnvironmentVariable("FFXIV_SQPACK");
        Check(!string.IsNullOrWhiteSpace(sqpack) && Directory.Exists(sqpack), "QuestBossWave2A requires actual client tables.");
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
            QuestBossWave2AReplayBody(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers);
        }
        finally
        {
            typeof(Svc).GetProperty(nameof(Svc.Data))!.SetValue(null, savedData);
            territory.SetValue(null, savedTerritory);
            cfc.SetValue(null, savedCfc);
        }
    }

    private static void QuestBossWave2AReplayBody(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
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

        void VerifyStandard(string id, uint territory, uint primaryOid, Vector3 center, uint castAction, bool verifyDeathRelease = true)
        {
            Check((bool)manager.IsScriptEnabled(id), $"{id} default enabled");
            var playerPos = center + new Vector3(0f, 0f, 3f);
            load(id,
            [
                Header(territory),
                Frame(territory, 0, [
                    Actor(1, primaryOid, center, combat: false, isEnemy: true),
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
            Seek(id, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{id} preview + danger: p={previews().Length} d={dangers()}");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)castAction })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)castAction }),
                $"{id} generic dodge suppression");
            if (verifyDeathRelease)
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

        VerifyStandard("masterplayer.quest.ff15garuda", 834u, 0x257Au, Vector3.Zero, 14616u);
        VerifyStandard("masterplayer.quest.grynewaht", 633u, 0x195Eu, Vector3.Zero, 7617u, verifyDeathRelease: false);
        VerifyStandard("masterplayer.quest.saduheavensflame", 797u, 0x24A0u, new(-223f, 0f, 519f), 13228u, verifyDeathRelease: false);
        VerifyStandard("masterplayer.quest.furcas", 1120u, 0x3D71u, new(97.85f, 0f, 286f), 33007u);

        // HostileSkyArmor: enemy preview active while combat in T=769, clean stop
        {
            const string ID = "masterplayer.quest.hostileskyarmor";
            Check((bool)manager.IsScriptEnabled(ID), $"{ID} default enabled");
            load(ID,
            [
                Header(769u),
                Frame(769u, 0, [
                    Actor(1, 0x234Bu, Vector3.Zero, combat: false, isEnemy: true),
                    Actor(100, 0, new(0f, 0f, 3f), combat: false),
                ], true, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(769u, 1.0, [
                    Actor(1, 0x234Bu, Vector3.Zero, combat: true, isEnemy: true),
                    Actor(100, 0, new(0f, 0f, 3f), combat: true),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
            ]);
            Seek(ID, 2.0);
            Check(previews().Length >= 1, $"{ID} active enemy preview");
            Seek(ID, 0.2);
            Check(previews().Length == 0 && dangers() == 0, $"{ID} pre-combat clean");
            Seek(ID, 2.0);
            Check(previews().Length >= 1, $"{ID} forward seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, $"{ID} stop cleans owner");
            Console.WriteLine($"PASS production {ID}");
        }

        // TakingAStand: Fireshower AOE + HP == 1 release
        {
            const string ID = "masterplayer.quest.takingastand";
            var center = new Vector3(500f, 0f, -175f);
            var playerPos = center + new Vector3(0f, 0f, 3f);
            Check((bool)manager.IsScriptEnabled(ID), $"{ID} default enabled");
            load(ID,
            [
                Header(1211u),
                Frame(1211u, 0, [
                    Actor(1, 0x4211u, center, combat: false, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, isEnemy: true),
                    Actor(100, 0, playerPos, combat: false),
                ], true, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
                Frame(1211u, 1.0, [
                    Actor(1, 0x4211u, center, combat: true, isEnemy: true),
                    Actor(20, 0x233Cu, center, combat: true, cast: MakeCast(37802u, 1.0, 4.0f, playerPos), isEnemy: true),
                    Actor(100, 0, playerPos, combat: true),
                ], false, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100),
            ]);
            Seek(ID, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{ID} preview + danger");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)37802u }),
                $"{ID} generic dodge suppression");
            Seek(ID, 0.2);
            Check(previews().Length == 0 && dangers() == 0, $"{ID} pre-combat clean");
            Seek(ID, 2.0);
            Check(previews().Length >= 1 && dangers() >= 1, $"{ID} forward seek reconstructs");
            stop();
            Check(previews().Length == 0 && dangers() == 0, $"{ID} stop cleans owner");
            Console.WriteLine($"PASS production {ID}");
        }
    }
}
