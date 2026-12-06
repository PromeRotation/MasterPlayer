using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunQuestZenos(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        var assembly = runtimeObject.GetType().Assembly;
        var definition = assembly.GetType("MasterPlayer.Mechanics.Bozja.QuestZenosCatalog", true)!
            .GetField("Definition", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        const string ID = "masterplayer.quest.zenosp2";
        var center = (Vector3)Read(definition, "Center")!;
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Npc(uint action = 0, double at = 1, Vector3? position = null)
        {
            JsonNode? cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, position ?? center, .47f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5f; }
            return Actor(20, 0x233C, position ?? center, cast: cast, rotation: 0, subKind: 5);
        }
        object[] Initial() => [Actor(1, 0x268C, center, combat: true, subKind: 5),
            Actor(100, 0, center + Vector3.UnitX * 10, subKind: 4), Npc(),
            Actor(30, 0x2760, center, subKind: 5), Actor(31, 0x275F, center, subKind: 5),
            Actor(32, 0x2692, center, subKind: 5)];
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(830, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = 1, ActionId = action, MainTargetId = 0UL, TargetIndex = 0 },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                $"Zenos P2 actual DLL routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(ID), "Zenos P2 default enabled native entry");
        var rules = Items(definition, "Rules").Where(r => Read(r, "Kind")!.ToString() == "Aoe").ToArray();
        var records = new List<string> { Header(830), World(0, Initial(), true) };
        for (var i = 0; i < rules.Length; ++i)
        {
            var at = 1 + i * 2;
            records.Add(World(at, [Npc(((uint[])Read(rules[i], "Actions")!)[0], at)]));
            records.Add(World(at + 1, [Npc()]));
        }
        records.Add(World(30, []));
        load(ID, records);
        for (var i = 0; i < rules.Length; ++i)
        {
            Seek(1.1 + i * 2);
            Check(dangers() == 1 && previews().Any(p => ((string)Read(p, "Id")!).Contains("/aoe/")),
                "Zenos P2 production ordinary geometry " + Read(rules[i], "Component"));
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                { SourceId = 20, ActionId = (ushort)((uint[])Read(rules[i], "Actions")!)[0], CastTime = 5 }),
                "Zenos P2 native action takeover");
            Check(previews().Count(p => ((string)Read(p, "Id")!).Contains("/control/enemy/")) == 4,
                "Zenos P2 production three Adds and original primary display");
            Seek(2.1 + i * 2);
            Check(dangers() == 0, "Zenos P2 ordinary Finish releases navigation");
        }
        stop();
        load(ID, [Header(830), World(0, Initial(), true),
            World(1, [Npc(14815)]), World(2, [Npc()]),
            World(3, [Npc(position: center)]), Effect(3.01, 14815),
            World(4, [Npc(position: center + Vector3.UnitZ * 5)]), Effect(4.01, 14816),
            World(5, [Npc(position: center + Vector3.UnitZ * 10)]), Effect(5.01, 14816),
            World(6, [Npc(position: center + Vector3.UnitZ * 15)]), Effect(6.01, 14816),
            World(7, [Npc(14812, 7)]), World(8, [Npc()]),
            World(9, [Actor(40, 0x2694, center + Vector3.UnitX * 3, subKind: 5)]),
            World(10, [Actor(40, 0x2694, center + Vector3.UnitX * 3, subKind: 5, dead: true)]),
            World(30, [])]);
        Seek(2.1);
        Check(Items(Model(), "Exaflares").Length == 1 && dangers() == 2,
            "Zenos P2 exaflare imminent and future persist after Finish");
        Seek(6.1);
        Check(Items(Model(), "Exaflares").Length == 0 && dangers() == 0,
            "Zenos P2 fourth Effect removes line");
        Seek(7.1);
        Check(dangers() == 1, "Zenos P2 Swell overridden center shelter reaches planner");
        Seek(8.1);
        Check(dangers() == 0, "Zenos P2 Swell Finish clears shelter");
        Seek(9.1);
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers() == 4 && Items(snapshot, "HardObstacles").Length == 1
            && previews().Any(p => ((string)Read(p, "Id")!).Contains("/aoe/")),
            "Zenos P2 moving voidzone four clocks obstacle and visible capsule");
        Seek(10.1);
        Check(dangers() == 0 && Items((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "HardObstacles").Length == 0,
            "Zenos P2 dead voidzone removes planner inputs");
        Seek(2.1);
        Check(Items(Model(), "Exaflares").Length == 1, "Zenos P2 backward Seek reconstructs original line");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "Zenos P2 replay sends no PR controls");
        stop();
        Check(dangers() == 0 && previews().Length == 0, "Zenos P2 owner releases all output");
        Console.WriteLine("PASS native Quest Zenos P2 actual DLL fourteen components");
    }
}
