using System.Collections;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDirectionCombos(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var center = new Vector3(100, 10, 100);
        string id = "";
        uint fate = 0;
        uint oid = 0;
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[id], "Script")!;
        object Model() => Read(Script(), "encounter")!;
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object Npc(ulong source = 20, uint action = 0, double at = 0, uint dataId = 0, bool dead = false)
        {
            JsonNode? cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 3, center, .4f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 3f; }
            if (dataId == 0) dataId = source == 1 ? oid : 0x233C;
            return Actor(source, dataId, center, cast: cast, combat: source == 1, subKind: 5, dead: dead);
        }
        object[] Initial(params object[] helpers) => [Npc(1), Actor(100, 0, center + Vector3.UnitX * 8), .. helpers];
        string World(double at, IEnumerable<object> actors, bool full = false)
            => JsonSerializer.Serialize(new { t = at, kind = "WorldFrame", data = new {
                Full = full, Territory = 1346, LocalPlayerId = 100, SourcePlayerId = 100, AllowedFateId = fate,
                ActiveFate = new { Id = fate, Center = Pose(center), Radius = 40 },
                Actors = actors.ToArray(), Party = new[] { new { Slot = 0, EntityId = 100UL } } } });
        string Effect(double at, uint action, uint sequence = 0, ulong source = 20) => JsonSerializer.Serialize(new {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionType = 1, ActionId = action, GlobalSequence = sequence,
                TargetIndex = 0, MainTargetId = 0UL } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                $"DirectionCombos {id} routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        object[] Shown() => previews().Where(p => ((string)Read(p, "Id")!).Contains("crescent/aoe/")).ToArray();
        int Count(string component) => Items(Model(), "Casts").Count(c =>
            (string)Read(Read(c, "Rule")!, "Component")! == component);
        void Suppression(params uint[] actions)
        {
            foreach (var action in actions)
                Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                    id + " native action takeover " + action);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
                id + " replay prevents PR requests");
            stop();
            Check(dangers() == 0 && Items(Snapshot(), "GoalAreas").Length == 0 && previews().Length == 0
                && Read(Snapshot(), "ArenaBoundary") == null, id + " owner releases all outputs");
        }

        id = "masterplayer.fate.regnantchimera"; fate = 2076; oid = 0x4C7D;
        Check((bool)manager.IsScriptEnabled(id), "Chimera entry default discovered");
        foreach (var start in new uint[] { 48629,48631,50111,50112 })
        {
            var follow = start switch { 48629 => 48630u, 48631 => 48632u, 50111 => 50116u, _ => 50115u };
            var component = start switch { 48629 => "DragonsBreathSequence", 48631 => "IceBreathSequence", _ => "Duobreath" };
            load(id, [Header(1346), World(0, Initial(Npc(action:start)), true),
                World(1, [Npc()]), Effect(2, start, 88), Effect(2.1, follow, 88), Effect(2.2, follow),
                World(20, [])]);
            Seek(.1);
            Check(Shown().Length == 2 && dangers() == 1 && Count(component) == (start < 50000 ? 3 : 2),
                "Chimera cold prediction displays two plans one and retains hidden step " + start);
            Suppression(48629,48630,49747,48631,48632,49748,50111,50112,50115,50116,48635,50114,48633,48634,48636);
            Seek(1.1); Check(Count(component) == (start < 50000 ? 3 : 2), "Chimera Finish retains sequence");
            Seek(2.15); Check(Count(component) == (start < 50000 ? 2 : 1), "Chimera sequence duplicate across actions ignored");
            Seek(2.25); Check(Count(component) == (start < 50000 ? 1 : 0), "Chimera zero consumes exact followup");
            Seek(19.9); Check(dangers() == 0 && Shown().Length == 0, "Chimera expiration prunes all");
            Seek(.1); Check(Count(component) == (start < 50000 ? 3 : 2), "Chimera Seek reconstructs predictions");
            Release();
        }
        foreach (var start in new uint[] { 48629,48631,50111,50112 })
        {
            load(id, [Header(1346), World(0, Initial(Npc(action:start,dead:true)), true), World(5,[])]);
            Seek(.1);
            Check(Shown().Length == 0 && dangers() == 0 && Items(Model(), "Casts").Length == 0,
                "Chimera cold dead helper restores death after cast " + start);
            Release();
        }
        load(id, [Header(1346), World(0, Initial(Npc(action:48633), Npc(30,dataId:0x4C80)), true),
            World(1,[Npc()]), World(2,[Npc(30,dataId:0x4C80,dead:true)]), World(5,[]), World(6,[]), World(10,[])]);
        Seek(.1); Check(Shown().Length == 2 && dangers() == 2, "Chimera Ram and ice orb navigation");
        Seek(1.1); Check(Shown().Length == 2, "Chimera Ram retained after Finish");
        Seek(2.1); Check(Shown().Length == 1, "Chimera dead orb removed without waiting cast");
        Seek(5.5); Check(Shown().Length == 1, "Chimera Ram retained during2.25 hold");
        Seek(6.1); Check(Shown().Length == 0 && dangers() == 0, "Chimera hold expires by Update");
        Release();

        id = "masterplayer.fate.machetaur"; fate = 2074; oid = 0x4C26;
        Check((bool)manager.IsScriptEnabled(id), "Machetaur entry default discovered");
        var telegraphs = Enumerable.Range(20,9).Select(i=>Npc((ulong)i,47601)).ToArray();
        load(id,[Header(1346),World(0,[Npc(1,47600),Actor(100,0,center+Vector3.UnitX*8),..telegraphs],true),
            Effect(1,47604,31),Effect(1.1,47605,31),Effect(1.2,47602),
            World(2,[Npc(1),..Enumerable.Range(20,9).Select(i=>Npc((ulong)i))]),
            World(30,[]), World(31,[Npc(action:47608,at:31),Npc(21,47607,31)]),
            Effect(32,47609,55),Effect(32.1,47607,55),World(40,[])]);
        Seek(.1); Check(Count("OctupleSwipe")==8 && Shown().Length==2 && dangers()==1,"Octuple eight cap two displayed one risky");
        Suppression(47600,47601,47604,47605,47602,48374,47607,47608,47609,48373,47611);
        Seek(1.15); Check(Count("OctupleSwipe")==7,"Octuple cross action duplicate ignored");
        Seek(1.25); Check(Count("OctupleSwipe")==6,"Octuple zero consumes FIFO");
        Seek(2.1); Check(Count("OctupleSwipe")==6,"Octuple all watched Finish retains predictions");
        Seek(29.9); Check(Count("OctupleSwipe")==0 && dangers()==0,"Octuple expiration all stages");
        Seek(31.1); Check(Count("FocusedTremorCircle")==2 && Shown().Length==2 && dangers()==1,
            "Tremor sorted independent stage display");
        Seek(32.15); Check(Count("FocusedTremorCircle")==0 && Shown().Length==0,"Tremor Effect sequence deliberately not deduplicated");
        Seek(.1); Check(Count("OctupleSwipe")==8,"Octuple reverse Seek restores hidden queue");
        Release();
        Console.WriteLine("PASS native Crescent DirectionCombos actual DLL twelve components");
    }
}
