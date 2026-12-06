using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunAlZahbi(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.alzahbi";
        var center = new Vector3(721, 0, 720);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Enemy(ulong id, uint oid, Vector3 point, bool combat = false, bool dead = false,
            bool targetable = true, uint action = 0, double at = 1, float actorRotation = 0)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, point, 1.23f, action == 50090 ? 101UL : 100UL, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(id, oid, point, combat: combat, dead: dead, targetable: targetable,
                cast: cast, rotation: actorRotation, subKind: 5, objectIndex: (ushort)(id * 2), isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(1368, at, actors, full, removed: removed,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 63, EntityId = 101UL }], sourcePlayerId: 100);
        string Effect(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = 50097U, MainTargetId = 100UL,
                GlobalSequence = (uint)(at * 100), Targets = new[] { 100UL }, Timestamp = Start.AddSeconds(at) },
        });
        int Markers() => previews().Count(p => ((string)Read(p, "Id")!).Contains("/alzahbi/enemy/"));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"AlZahbi routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(ID), "AlZahbi discovered and default enabled");
        load(ID, [Header(1368), World(0, [Enemy(1, 0x4DA6, center), Enemy(30, 0x4DA4, center + Vector3.UnitX * 5),
                Enemy(40, 0x7777, center + Vector3.UnitX * 9), Actor(100, 0, center + Vector3.UnitX * 10),
                Actor(101, 0, center + Vector3.UnitZ * 10)], true),
            World(1, [Enemy(1, 0x4DA6, center, true, targetable: false),
                Enemy(20, 0x233C, center, action: 50096), Enemy(21, 0x233C, center, action: 50092),
                Enemy(22, 0x233C, center, action: 50090)]),
            World(2, [Enemy(20, 0x233C, center), Enemy(21, 0x233C, center), Enemy(22, 0x233C, center)]), Effect(2),
            World(3, [Enemy(20, 0x233C, center + Vector3.UnitZ * 8)]), Effect(3),
            World(4, [Enemy(1, 0x4DA6, center, true, true)]),
            World(5, [Enemy(30, 0x4DA4, center + Vector3.UnitX * 5, dead: true)]), World(7, [])]);
        Seek(.1);
        Check(Markers() == 2 && dangers() == 0, "AlZahbi pre-pull module enemy pass");
        Seek(1.1);
        Check((bool)Read(Model(), "Active")! && Markers() == 2 && Items(Model(), "AlZahbiExaflares").Length == 1,
            "AlZahbi untargetable primary pulls and visible add is drawn twice");
        Check((ulong)Read(Script(), "PlannedTargetId")! == 40, "AlZahbi all-target zero priority includes nearest unlisted enemy");
        Check(previews().Count(p => ((string)Read(p, "Id")!).Contains("/alzahbi/priority/63")) == 1,
            "AlZahbi PinningShot target retains source Interesting player marker");
        var damage = Items(Script(), "PredictedDamage");
        Check(damage.Length == 2 && damage.All(d => (string)Read(d, "Type")! == "Raidwide")
            && damage.Any(d => (ulong)Read(d, "Mask")! == (1UL | 1UL << 63))
            && damage.Any(d => (ulong)Read(d, "Mask")! == (1UL << 63)),
            "AlZahbi PinningShot Raidwide type and separate explicit high-slot raidwide diagnostics");
        foreach (var action in new ushort[] { 50085, 50086, 50481, 50482, 50659, 50094, 50091, 50090,
            50092, 50096, 50097, 50098, 50099, 50103, 50100, 50101, 50102 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "AlZahbi consumed action takeover " + action);
        Seek(3.1);
        Check((int)Read(Items(Model(), "AlZahbiExaflares").Single(), "Left")! == 0,
            "AlZahbi exhausted line retains source zero-left state");
        Seek(4.1);
        Check((bool)Read(Model(), "Active")! && Markers() == 2, "AlZahbi primary death preserves remaining enemy phase");
        Seek(5.1);
        Check((bool)Read(Model(), "Completed")! && Markers() == 0 && dangers() == 0,
            "AlZahbi all listed enemies dead ends despite unlisted enemy surviving");
        Seek(1.1);
        Check((int)Read(Items(Model(), "AlZahbiExaflares").Single(), "Left")! == 2, "AlZahbi reverse Seek restores original line");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "AlZahbi replay execution gate");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(previews().Length == 0 && dangers() == 0 && Read(snapshot, "ArenaBoundary") == null,
            "AlZahbi owner releases outputs");
        Console.WriteLine("PASS native AlZahbi actual DLL sixteen source components");
    }
}
