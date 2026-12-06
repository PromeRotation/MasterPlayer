using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunLakshmiExtreme(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.trial.lakshmiextreme";
        object Npc(ulong actor, uint oid, Vector3 position, uint action = 0, double at = 0,
            bool combat = false, bool dead = false)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, position, .4f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(actor, oid, position, cast: cast, combat: combat, dead: dead, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(720, at, actors, full, party: [new { Slot = 0, EntityId = 100UL },
                new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        int Enemies() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/lakshmiextreme/enemy/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        string Hints() => (string?)ReadQuestReplay(ReadQuestReplay(manager.Running[id], "Script")!, "MechanicHintsText") ?? "";
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"LakshmiExtreme actual routing {at}: {manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(id), "LakshmiExtreme default enabled before load");
        load(id, [Header(720),
            World(0, [Npc(1, 0x1C8E, Vector3.Zero), Npc(30, 0x1C90, new(3, 0, 0)), Npc(31, 0x1C90, new(-3, 0, 0)),
                Npc(20, 0x18D6, Vector3.Zero), Actor(100, 0, new(0, 0, 10)), Actor(101, 0, new(0, 0, -10))], true),
            World(.5, [Npc(31, 0x1C90, new(-21, 0, 0))]),
            World(1, [Npc(1, 0x1C8E, Vector3.Zero, combat: true)]),
            World(2, [Npc(30, 0x1C90, new(3, 0, 0), 9613, 2)]),
            World(3, [Npc(20, 0x18D6, Vector3.Zero, 8540, 3)]),
            World(4, [Npc(1, 0x1C8E, Vector3.Zero, 8521, 4, combat: true)]),
            World(5, [Npc(30, 0x1C90, new(3, 0, 0))]),
            World(6, [Npc(20, 0x18D6, Vector3.Zero)]),
            World(7, [Npc(1, 0x1C8E, Vector3.Zero, combat: true)]),
            World(8, [Npc(1, 0x1C8E, Vector3.Zero, dead: true)]), World(10, [])]);
        Seek(.1);
        Check(Enemies() == 3 && Aoes() == 0 && dangers() == 0, "LakshmiExtreme pre pull enemy list and no active mechanics");
        Check(previews().Where(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/lakshmiextreme/enemy/"))
            .All(p => ReadQuestReplay(p, "Color") is Vector4 color && color == new Vector4(1, 0, 0, 1)),
            "LakshmiExtreme source Enemy color explicitly red");
        Seek(.7);
        Check(Enemies() == 2, "LakshmiExtreme source omits outside extra enemy");
        Seek(2.2);
        Check(Aoes() == 1 && dangers() == 1 && Has("bozja/eye/"), "LakshmiExtreme same cast drives independent circle and gaze");
        Seek(4.2);
        Check(Hints().Contains("Raidwide") && dangers() > 1, "LakshmiExtreme strict eight stack and raidwide");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 30, ActionId = 9613 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 8519 }),
            "LakshmiExtreme only source actual four components takeover");
        Seek(5.2);
        Check(Aoes() == 0 && !Has("bozja/eye/"), "LakshmiExtreme Finish clears both independent consumers");
        Seek(7.2);
        Check(dangers() == 0 && !Hints().Contains("Raidwide"), "LakshmiExtreme stack and raidwide Finish clear");
        Seek(8.2);
        Check(previews().Length == 0 && dangers() == 0, "LakshmiExtreme death releases outputs");
        Seek(2.2);
        Check(Aoes() == 1 && Has("bozja/eye/"), "LakshmiExtreme reverse Seek rebuilds gaze and AOE");
        stop();
        Check(ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
            "LakshmiExtreme owner releases boundary");
        Console.WriteLine("PASS native LakshmiExtreme actual DLL entry source WIP four components gaze circle strict stack raidwide enemies death reverse Seek owner");
    }
}
