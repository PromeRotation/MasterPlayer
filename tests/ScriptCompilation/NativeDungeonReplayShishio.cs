using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunShishio(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.v24shishio";
        var center = new Vector3(-40, 0, -300);
        object Boss(bool combat = false, bool dead = false)
            => Actor(1, 0x3F40, center, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233C, center, cast: action == 0 ? null : Cast(action, 5, center, 0, 100, at),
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
            data = new { SourceId = 100UL, TargetId = 100UL, MarkerId = 471u },
        });
        load(id, [Header(1137), World(0, [Boss(), Helper(),
                Actor(100, 0, center + Vector3.UnitX * 10, stackedStatus: 567, statusExpiresAt: Start.AddSeconds(10)),
                Actor(30, 0x3F47, center + Vector3.UnitZ * 8, subKind: 5, isEnemy: true, objectIndex: 6),
                Actor(31, 0x3F41, center + Vector3.UnitZ * 4, subKind: 5, isEnemy: true, objectIndex: 8)], true),
            World(1, [Boss(true)]), Map(2, 0x64, 0x20001), Map(3, 0x65, 0x20001),
            World(4, [Helper(33772, 4)]), World(10, [Helper(34604, 10)]),
            World(16, [Helper(33757, 16)]), World(22, [Helper()]), Icon(23),
            World(30, [Boss(dead: true)]), World(32, [])]);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "Shishio actual routed replay " + at);
        }
        Check((bool)manager.IsScriptEnabled(id), "Shishio default entry enabled");
        Seek(.1);
        Check(previews().Length != 0 && dangers() == 0, "Shishio before pull boss drawing and ghost AI inactive");
        Seek(2.2);
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary")!.GetType().Name == "AllianceArenaGeometry",
            "Shishio exact clipped circle boundary reaches host");
        foreach (var action in new uint[] {33751,33780,33774,33775,33772,33776,33777,34604,33778,
            33773,33771,33762,34809,34811,33766,33767,33781,33757,34725,34732,33782,
            33763,33764,33765,34726,33758,33759,33760,33754})
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                "Shishio actual consumed action takeover " + action);
        Seek(4.2);
        var script = ReadQuestReplay(manager.Running[id], "Script")!;
        Check(dangers() > 0 && ((string?)ReadQuestReplay(script, "MechanicHintsText"))?.Contains("疾跑意图（仅诊断）") == true,
            $"Shishio inverted quicksand and diagnostic Sprint intent: dangers={dangers()}, hints={ReadQuestReplay(script, "MechanicHintsText")}");
        var hidden = previews().Length;
        Seek(10.2);
        Check(previews().Length > hidden && dangers() >= 4, "Shishio Reisho background and future capsules publish after start");
        Seek(22.2);
        Check(dangers() >= 5, "Shishio Rokujo cloud snapshot remains after finish");
        Seek(23.2);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/seeker/bait/")),
            "Shishio actual icon rectangle preview");
        Seek(30.2);
        Check(dangers() == 0 && previews().Length == 0, "Shishio phase completion releases outputs");
        Seek(4.2);
        Check(dangers() > 0, "Shishio reverse Seek restores quicksand state");
        stop();
        snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null, "Shishio stop releases boundary");
        Console.WriteLine("PASS native Shishio actual DLL default entry 29 actions clipped arena quicksand ghost clouds icon diagnostic Sprint reverse Seek owner");
    }
}
