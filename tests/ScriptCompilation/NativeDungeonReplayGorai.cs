using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunGorai(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.v23gorai";
        var center = new Vector3(741, 0, -190);
        object Primary(bool combat = false, bool dead = false)
            => Actor(1, 0x3F5C, center, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233C, center, cast: action == 0 ? null : Cast(action, 5, center, .4f, 100, at),
                subKind: 5, isEnemy: true, objectIndex: 4);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1137, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16) },
        });
        string Icon(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = 100UL, TargetId = 100UL, MarkerId = 344u },
        });
        load(id, [Header(1137), World(0, [Primary(), Helper(), Actor(100, 0, center + Vector3.UnitX * 10),
                Actor(30, 0x3F5D, center + Vector3.UnitX * 3, subKind: 5, isEnemy: true, objectIndex: 6)], true),
            World(1, [Primary(true)]), Map(2, 0x3D, 0x200010), Map(3, 0x1F, 0x20001),
            World(4, [Helper(34043, 4)]), Icon(5), World(6, [Helper()]), World(9, [Primary(dead: true)]), World(11, [])]);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "Gorai actual routed replay " + at);
        }
        Check((bool)manager.IsScriptEnabled(id), "Gorai default entry enabled");
        Seek(.1);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/gorai/enemy/")),
            "Gorai before pull boss and baboon preview");
        Seek(2.2);
        var script = ReadQuestReplay(manager.Running[id], "Script")!;
        Check((ulong)ReadQuestReplay(script, "PlannedTargetId")! == 30, "Gorai actual white baboon target plan");
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary")!.GetType().Name == "AllianceArenaGeometry",
            "Gorai custom octagon boundary reaches host");
        foreach (var action in new uint[] {34048,34030,34039,34036,34037,34042,34043,34044,34041,34045,
            34023,34024,34026,34027,34028,34021,34008,34009,34010,34011,34013,34014,34047,34018,34049})
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                "Gorai actual consumed action takeover " + action);
        Seek(3.2);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/gorai/tower/")),
            "Gorai actual tower outline");
        Seek(4.2);
        Check(dangers() >= 2, "Gorai one cross and tower navigation");
        Seek(5.2);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/virtue/wind/")),
            "Gorai actual icon circle preview");
        Seek(9.2);
        Check(dangers() == 0 && previews().Length == 0, "Gorai phase completion releases outputs");
        Seek(4.2);
        Check(dangers() >= 2, "Gorai reverse Seek restores custom state");
        stop();
        snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null, "Gorai stop releases boundary");
        Console.WriteLine("PASS native Gorai actual DLL default entry 25 actions octagons towers rotation icon priority reverse Seek owner");
    }
}
