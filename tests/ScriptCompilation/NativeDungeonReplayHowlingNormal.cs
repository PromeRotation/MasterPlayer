using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunHowlingNormal(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.howlingnormal";
        var center = new Vector3(100, 0, 100);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false, Vector3? point = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, point ?? center, .4f, 101, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(actor, oid, center, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1262, at, actors, full, party: [new { Slot = 0, EntityId = 100UL },
                new { Slot = 1, EntityId = 101UL }, new { Slot = 2, EntityId = 102UL }], sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = state & 0xFFFF, Param2 = state >> 16, Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong actor) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = 102UL, MarkerId = 316, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = 42211u, MainTargetId = 0UL,
                GlobalSequence = (uint)at, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"HowlingNormal actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        var lines = new List<string>
        {
            Header(1262),
            World(0, new object[] { Npc(1, 0x4722), Npc(20, 0x233C), Npc(21, 0x233C),
                Actor(100, 0, center, classJob: 19), Actor(101, 0, center + Vector3.UnitZ * 4, classJob: 21),
                Actor(102, 0, center + Vector3.UnitX * 8, classJob: 24) }
                .Concat(Enumerable.Range(0, 6).Select(i => Npc((ulong)(30 + i), 0x233C))), true),
            World(1, [Npc(1, 0x4722, combat: true)]),
            Map(2, 0, 0x200010), Map(3, 0, 0x20001),
            Map(4, 8, 0x20001), Map(5, 11, 0x20001), Map(6, 14, 0x20001),
            Map(7, 8, 0x200004),
            World(8, [Npc(20, 0x233C, 43383, 8, point: new(110, 0, 100))]),
            World(9, Enumerable.Range(0, 6).Select(i => Npc((ulong)(30 + i), 0x233C, 43317, 9))),
            World(10, Enumerable.Range(0, 6).Select(i => Npc((ulong)(30 + i), 0x233C))),
            World(11, [Npc(21, 0x233C, 43315, 11)]), World(12, [Npc(21, 0x233C)]),
            World(13, [Npc(21, 0x233C, 43386, 13)]), World(14, [Npc(21, 0x233C)]),
            Icon(15, 100), Icon(15.1, 101),
            World(16, [Npc(1, 0x4722, 41869, 16, true)]),
            World(17, [Actor(101, 0, center + Vector3.UnitX * 5, classJob: 21)]),
            Effect(18), Effect(19), Effect(20), Effect(21), Effect(22),
            World(23, [Npc(1, 0x4722, dead: true)]), World(25, []),
        };
        Check((bool)manager.IsScriptEnabled(id), "HowlingNormal default enabled before load");
        load(id, lines);
        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/howling/enemy"), "HowlingNormal pre pull primary only");
        Seek(2.2);
        Check(Aoes() == 1 && dangers() == 1, "HowlingNormal map warning donut");
        Seek(3.2);
        Check(Aoes() == 0 && !(bool)Boundary().Contains(new Vector3(114, 0, 100), 0f), "HowlingNormal exact polygon shrinks to twelve");
        Seek(6.2);
        Check(!(bool)Boundary().Contains(new Vector3(100, 0, 89), 0f), "HowlingNormal third pillar publishes hole to solver");
        Seek(7.2);
        Check((bool)Boundary().Contains(new Vector3(100, 0, 89), 0f), "HowlingNormal pillar restore clears holes");
        Seek(9.2);
        Check(Aoes() == 10 && dangers() == 10, "HowlingNormal locked cone six circles and only first three falls");
        Seek(10.2);
        Check(Aoes() == 4, "HowlingNormal pillar cast Finish keeps delayed falls");
        Seek(14.2);
        Check(Aoes() == 3, "HowlingNormal helper Finish promotes FIFO while cone Finish clears prediction");
        Seek(16.2);
        Check(Has("bozja/howling/tank/area") && Has("bozja/howling/tank/target"), "HowlingNormal rectangular shared tank foreground");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 43383 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 43373 }),
            "HowlingNormal consumed teleport predicts cone while unrelated visual stays generic");
        var before = dangers();
        Seek(22.2);
        Check(dangers() < before, "HowlingNormal fifth action effect clears icon stack navigation");
        Seek(23.2);
        Check(previews().Length == 0 && dangers() == 0, "HowlingNormal death releases outputs");
        Seek(9.2);
        Check(Aoes() == 10 && dangers() == 10, "HowlingNormal reverse Seek reconstructs arena and queues");
        stop();
        Check(ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null, "HowlingNormal owner releases arena");
        Console.WriteLine("PASS native HowlingNormal actual DLL entry map holes cone Towerfall FIFO icon fifth shared tank death reverse Seek owner");
    }
}
