using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunArdbert(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.quest.ardbert";
        var center = new Vector3(-392, 0, 780);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Boss(bool dead = false) => Actor(1, 0x2F2E, center, combat: true, dead: dead, subKind: 5);
        object Helper(ulong id, uint action = 0, double at = 0, float rotation = 0, Vector3? point = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, point ?? center, rotation, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(id, 0x233C, point ?? center, cast: cast, subKind: 5);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(932, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Icon(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = 1UL, TargetId = 1UL, MarkerId = 168U },
        });
        string Effect(double at, ulong source, uint action, ushort rotation = 32767) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionType = (byte)1, ActionId = action, MainTargetId = 100UL,
                GlobalSequence = (uint)(at * 1000), RotationInt = rotation, Targets = new[] { 100UL }, Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                $"Ardbert routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(ID), "Ardbert discovered and enabled");
        load(ID, [Header(932), World(0, [Boss(), Helper(20, 21140, rotation: 0), Helper(21, 21140, rotation: 1),
                Actor(100, 0, center + Vector3.UnitX * 10)], true),
            Icon(1), World(2, [Helper(20)]), Effect(2, 20, 21140),
            World(12, [Helper(30, 21130, 12), Helper(31, 21130, 12), Helper(32, 21130, 12)]),
            World(13, [Helper(30)]), Effect(13, 30, 21130),
            World(14, [Helper(20, 21127, 14)]), World(15, [Helper(20)]),
            World(16, [Helper(40, 21563, 16), Helper(41, 21563, 16)]),
            World(17, [Helper(40), Helper(41)]), Effect(20, 40, 21563),
            World(100, []), World(102, [Boss(true)]), World(105, [])]);
        Seek(1.1);
        Check(Items(Model(), "ArdbertSequences").Length == 2 && dangers() == 8 && previews().Length >= 8,
            "Ardbert actual DLL two rotating sequences four risky previews each");
        foreach (var action in new ushort[] { 21149, 21140, 21141, 21127, 21126, 21145, 21144, 21143,
            21130, 21136, 21147, 21137, 21563, 21151, 21153, 21157, 21155 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Ardbert declared action takeover " + action);
        Seek(2.1);
        Check((int)Read(Model(), "ArdbertRotationCasts")! == 1, "Ardbert recorded packet rotation advances first sequence");
        Seek(13.1);
        Check((int)Read(Model(), "ArdbertOddsCasts")! == 1 && (int)Read(Model(), "ArdbertOddsMaxCasts")! == 1,
            "Ardbert Finish then Effect retains hidden odds");
        Seek(15.1);
        Check((int)Read(Model(), "ArdbertOddsMaxCasts")! == 2, "Ardbert unrelated Finish promotes hidden odds");
        Seek(20.1);
        var lines = Items(Model(), "ArdbertExaflares");
        Check(lines.Length == 2 && (int)Read(lines[0], "Left")! == 7 && (int)Read(lines[1], "Left")! == 8,
            "Ardbert overlapping exaflares advance only first original line");
        Seek(100.1);
        Check(Items(Model(), "ArdbertExaflares").Length == 2 && dangers() > 0, "Ardbert no TTL or guessed progression");
        Seek(102.1);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0, "Ardbert source trivial phase completes");
        Seek(1.1);
        Check((int)Read(Model(), "ArdbertRotationCasts")! == 0 && dangers() == 8, "Ardbert reverse Seek restores event history");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "Ardbert replay execution is gated");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers() == 0 && previews().Length == 0 && Read(snapshot, "ArenaBoundary") == null, "Ardbert owner releases outputs");
        Console.WriteLine("PASS native Ardbert actual DLL fifteen components");
    }
}
