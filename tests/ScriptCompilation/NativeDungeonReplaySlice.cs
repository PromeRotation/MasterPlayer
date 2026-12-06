using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunSlice(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.goldsaucer.sliceisright";
        var center = new Vector3(70.5f, 0, -36);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single(e => (bool)Read(e, "IsSlice")!);
        object Helper(ulong id, uint oid)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, oid, center, subKind: 0,
                rotation: .61f, objectIndex: (ushort)(id * 2)))!;
            node["Kind"] = 7;
            return node;
        }
        object Primary() => Actor(1, 0x25AB, center, combat: false, subKind: 5, isEnemy: true);
        object Dog(uint action = 0, double at = 0)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5,
                center + Vector3.UnitZ * 8, .7f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(20, 0x25AC, center, cast: cast, subKind: 5, isEnemy: true);
        }
        object Player(bool outside = false) => Actor(100, 0, center + (outside ? Vector3.UnitX * 16 : Vector3.Zero));
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(144, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Animation(double at, ulong source) => JsonSerializer.Serialize(new
        {
            t = at, kind = "EObjAnimation", type = "PromeRotation.LogSystem.LogSystemEObjAnimationEvent",
            data = new { SourceId = source, Param1 = (ushort)1, Param2 = (ushort)2 },
        });
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = 0U, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Slice routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(ID), "Slice default enabled discovery");
        load(ID, [Header(144), World(0, [Primary(), Dog(), Helper(30, 0x1EAE9A), Player(true)], true),
            World(1, [Player()]), Animation(1.2, 30),
            World(2, [Helper(31, 0x1EAE9B)]), Animation(2.2, 31),
            World(3, [Dog(18335, 3)]), Effect(3.5, 18327), Effect(3.6, 18333),
            World(4, [Dog()]), World(5, [Player(true)]), World(6, [Player()]), World(8, [])]);
        Seek(.1);
        Check(!(bool)Read(Model(), "Active")! && dangers() == 0, "Slice loaded outside with no active output");
        Seek(1.3);
        Check((bool)Read(Model(), "Active")! && dangers() == 3 && previews().Length >= 3,
            "Slice arena entry replays EventObj Created and animation double rectangle");
        foreach (var action in new ushort[] { 18327, 18333, 18334, 18335, 18336 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Slice consumed action takeover " + action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 18337 }),
            "Slice inactive BadCup enum has no takeover");
        Seek(3.2);
        Check(dangers() == 6 && Items(Model(), "Casts").Length == 6, "Slice EventObj and charge actual production outputs");
        Seek(4.2);
        Check(dangers() == 3, "Slice position shape first match and grouped Finish independent consumption");
        Seek(5.2);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0 && previews().Length == 0,
            "Slice leaving arena retires instance and clears outputs");
        Seek(6.2);
        Check(!(bool)Read(Model(), "Active")! && dangers() == 0, "Slice same primary reentry stays retired");
        Seek(1.3);
        Check(dangers() == 3, "Slice reverse Seek reconstructs lifecycle and queues");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "Slice replay execution gate");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers() == 0 && previews().Length == 0 && Read(snapshot, "ArenaBoundary") == null,
            "Slice owner releases precise arena and all shapes");
        Console.WriteLine("PASS native Slice actual DLL arena lifecycle EventObj bamboo and charge");
    }
}
