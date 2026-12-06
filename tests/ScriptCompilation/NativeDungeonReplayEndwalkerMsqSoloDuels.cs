using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunEndwalkerQuest(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.quest.endwalker";
        var center = new Vector3(100f, 0f, 100f);
        object? MakeCast(uint action, double at, float total, Vector3 point)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, 100, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(bool combat = true, bool dead = false, bool targetable = true)
            => Actor(1, 0x3364u, center, combat: combat, dead: dead, targetable: targetable, isEnemy: true);
        object P2Boss(bool targetable = true, int hp = 1000) => new
        {
            Id = 2UL, Oid = 0x3365u, Kind = (byte)2, SubKind = (byte)0,
            Position = Pose(center), Hp = hp, MaxHp = 1000, Dead = false, Targetable = targetable,
            TargetId = 100UL, InCombat = true, Hostile = true, Cast = (object?)null,
            Rotation = 0f, HitboxRadius = 2f, EventState = (byte)0,
            AnimationState1 = (byte)0, AnimationState2 = (byte)0, ClassJob = 0u, ModelState = (byte)0,
            NameId = 0u, IsEnemy = (bool?)true, Statuses = Array.Empty<object>(), Tethers = Array.Empty<object>(),
        };
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233Cu, center, combat: true, cast: MakeCast(action, at, 7.5f, new(100f, 0f, 105f)), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1013u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"EndwalkerQuest actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "EndwalkerQuest default enabled");
        load(ID,
        [
            Header(1013u),
            World(0, [Boss(combat: false), Helper(), Actor(100, 0, center + new Vector3(0f, 0f, 5f), classJob: 19)], true),
            World(1.0, [Boss(combat: true), Helper(26919u, 1.0)]),
            World(10.0, [Boss(combat: true, dead: true, targetable: false), Helper(), P2Boss(targetable: true, hp: 1000)]),
            World(12.0, [Boss(combat: true, dead: true, targetable: false), Helper(), P2Boss(targetable: false, hp: 1)]),
        ]);
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, $"EndwalkerQuest preview + danger: p={previews().Length} d={dangers()}");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)26919u })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)26919u }),
            "EndwalkerQuest generic dodge suppression");
        Seek(13.0);
        Check(previews().Length == 0 && dangers() == 0, "EndwalkerQuest P2 completion releases outputs");
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, "EndwalkerQuest reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "EndwalkerQuest stop cleans owner");
        Console.WriteLine("PASS production EndwalkerQuest");
    }

    private static void RunWorthyOfHisBack(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.quest.worthyofhisback";
        var center = new Vector3(-630f, 0f, 72f);
        object? MakeCast(uint action, double at, float total, Vector3 point)
        {
            if (action == 0) return null;
            var node = JsonSerializer.SerializeToNode(Cast(action, total, point, 0f, 100, at))!;
            node["IsSpell"] = true;
            node["TotalTime"] = total;
            return node;
        }
        object Boss(bool combat = true, bool dead = false)
            => Actor(1, 0x342Cu, center, combat: combat, dead: dead, targetable: !dead, isEnemy: true);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233Cu, center, combat: true, cast: MakeCast(action, at, 5.0f, center), isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1014u, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"WorthyOfHisBack actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(ID), "WorthyOfHisBack default enabled");
        load(ID,
        [
            Header(1014u),
            World(0, [Boss(combat: false), Helper(), Actor(100, 0, center + new Vector3(0f, 0f, 6f), classJob: 19)], true),
            World(1.0, [Boss(combat: true), Helper(25602u, 1.0)]),
            World(8.0, [Boss(combat: false, dead: true), Helper()]),
        ]);
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, $"WorthyOfHisBack preview + danger: p={previews().Length} d={dangers()}");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)25602u })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)25602u }),
            "WorthyOfHisBack generic dodge suppression");
        Seek(9.0);
        Check(previews().Length == 0 && dangers() == 0, "WorthyOfHisBack death releases outputs");
        Seek(2.0);
        Check(previews().Length >= 1 && dangers() >= 1, "WorthyOfHisBack reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "WorthyOfHisBack stop cleans owner");
        Console.WriteLine("PASS production WorthyOfHisBack");
    }
}
