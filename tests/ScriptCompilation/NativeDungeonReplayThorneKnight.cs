using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunThorneKnight(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.variant.v15thorneknight";
        var center = new Vector3(289, 0, -230);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single(e => (bool)Read(e, "IsThorneKnight")!);
        object Enemy(ulong id, uint oid, uint action = 0, double at = 0, bool dead = false)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, center, .47f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(id, oid, center, combat: id == 1, dead: dead, cast: cast, subKind: 5,
                objectIndex: (ushort)(id * 2), isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1069, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = action, MainTargetId = 100UL,
                GlobalSequence = 0U, RotationInt = (ushort)40000, Targets = new[] { 100UL }, Timestamp = Start.AddSeconds(at) },
        });
        string Map(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = 0, Param1 = 1, Param2 = 2 },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"ThorneKnight routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(ID), "ThorneKnight discovered and default enabled");
        load(ID, [Header(1069), World(0, [Enemy(1, 0x3917), Enemy(20, 0x3949), Actor(100, 0, center)], true),
            Map(.2), Effect(.3, 28966), Effect(.4, 28966), Effect(.5, 28966),
            World(1, [Enemy(20, 0x3949, 28906, 1)]), World(2, [Enemy(20, 0x3949)]),
            Effect(3, 28919), Effect(3.1, 28919), Effect(3.2, 28919), Effect(3.3, 28906),
            Effect(4, 28920), Effect(4.1, 28920), Effect(4.2, 28920),
            World(5, [Enemy(1, 0x3917, dead: true)]), World(7, [])]);
        Seek(.6);
        Check(dangers() == 6 && previews().Length >= 6, "ThorneKnight map and effect produce six actual DLL rectangles");
        foreach (var action in new ushort[] { 28966, 28919, 28920, 28906, 28921, 28928, 28923, 28925, 28922, 28929, 28908, 28907 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "ThorneKnight consumed action takeover " + action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 28926 }),
            "ThorneKnight fake AOE does not claim takeover");
        Seek(2.1);
        Check(Items(Script(), "PredictedDamage").Length == 1, "ThorneKnight delayable tankbuster survives Finish in actual DLL");
        Seek(3.4);
        Check(dangers() == 3 && Items(Script(), "PredictedDamage").Length == 0
            && (int)Read(Model(), "ThorneSpringCasts")! == 3, "ThorneKnight cannon removes puppet batch and effect consumes tankbuster");
        Seek(4.3);
        Check(dangers() == 0 && (int)Read(Model(), "ThorneSpringCasts")! == 0, "ThorneKnight shared count clears artillery at six");
        Seek(.6);
        Check(dangers() == 6, "ThorneKnight reverse Seek restores mixed queue");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "ThorneKnight replay execution gate");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers() == 0 && previews().Length == 0 && Read(snapshot, "ArenaBoundary") == null,
            "ThorneKnight owner releases queue and rotated arena");
        Console.WriteLine("PASS native ThorneKnight actual DLL map effect shared counter and delayable target");
    }
}
