using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunAwaern(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.awaern";
        var center = new Vector3(-720, 0, 720);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => ((IEnumerable)Read(Read(Script(), "region")!, "Encounters")!).Cast<object>()
            .Single(e => (string)Read(Read(e, "Definition")!, "Key")! == "A33Awaern");
        object Enemy(ulong id, uint oid, Vector3 position, bool combat = false, bool dead = false,
            uint action = 0, double at = 1)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 4, position, .47f, action == 50502 ? 101UL : 100UL, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 4; }
            return Actor(id, oid, position, combat: combat, dead: dead, cast: cast, subKind: 5,
                objectIndex: (ushort)(id * 2), isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(1368, at, actors, full, removed: removed,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 63, EntityId = 101UL }], sourcePlayerId: 100);
        int Markers() => previews().Count(p => ((string)Read(p, "Id")!).Contains("/awaern/enemy/"));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Awaern routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(ID), "Awaern discovered and default enabled");
        load(ID, [Header(1368), World(0, [Enemy(1, 0x4DB6, center), Enemy(30, 0x4DB7, center + Vector3.UnitX * 5),
                Actor(100, 0, center + Vector3.UnitX * 10), Actor(101, 0, center + Vector3.UnitZ * 10)], true),
            World(1, [Enemy(1, 0x4DB6, center, true), Enemy(20, 0x233C, center, action: 50105),
                Enemy(21, 0x233C, center, action: 50502), Enemy(22, 0x233C, center, action: 50486)]),
            World(2, [Enemy(20, 0x233C, center), Enemy(21, 0x233C, center), Enemy(22, 0x233C, center)]),
            World(3, [], removed: [30]), World(4, [Enemy(30, 0x4DB7, center + Vector3.UnitX * 40)]),
            World(5, [Enemy(1, 0x4DB6, center, true, true)]), World(7, [])]);
        Seek(.1);
        Check(Markers() == 2 && dangers() == 0, "Awaern pre-pull enemy drawing");
        Seek(1.1);
        Console.WriteLine($"INFO Awaern active markers={Markers()} dangers={dangers()} previews={previews().Length}");
        Check(Markers() == 3 && dangers() == 2, "Awaern active Adds duplicate layer cone and other-player spread");
        Check((ulong)Read(Script(), "PlannedTargetId")! == 30, "Awaern production target consumes Adds priority zero");
        Check(previews().Count(p => ((string)Read(p, "Id")!).Contains("/awaern/priority/63")) == 1,
            "Awaern AuroralWind target retains source Danger player marker");
        var damage = ((IEnumerable)Read(Script(), "PredictedDamage")!).Cast<object>().Single();
        Check((ulong)Read(damage, "Mask")! == (1UL | 1UL << 63),
            "Awaern raidwide diagnostic preserves explicit recorded slot 63");
        foreach (var action in new ushort[] { 50105, 50106, 50487, 50502, 50486 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Awaern consumed action takeover " + action);
        foreach (var action in new ushort[] { 50104, 50501, 50485 })
            Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Awaern visual action remains outside takeover " + action);
        Seek(3.1);
        Check(Markers() == 1 && dangers() == 0, "Awaern Finish removes casts and destruction removes both add markers");
        Seek(4.1);
        Check(Markers() == 3 && (ulong)Read(Script(), "PlannedTargetId")! == 30, "Awaern same-ID replacement is drawn and selected");
        Seek(5.1);
        Check((bool)Read(Model(), "Completed")! && Markers() == 0, "Awaern trivial phase completion");
        Seek(1.1);
        Check(Markers() == 3 && dangers() == 2, "Awaern reverse Seek restores active outputs");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "Awaern replay execution gate");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(previews().Length == 0 && dangers() == 0 && Read(snapshot, "ArenaBoundary") == null,
            "Awaern owner releases outputs");
        Console.WriteLine("PASS native Awaern actual DLL six source components");
    }
}
