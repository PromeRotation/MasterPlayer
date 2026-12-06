using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunForkedMagicExtreme(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        var definitions = new[]
        {
            (ID: "masterplayer.crescent.ftme2sworddancer", Oid: 0x4D7Eu, Center: new Vector3(600,0,704),
                Actions: new uint[] { 49585,49616,49622,48848 }, Ignored: 49687u),
            (ID: "masterplayer.crescent.ftme3necrophobia", Oid: 0x4BE7u, Center: new Vector3(100,0,789),
                Actions: new uint[] { 47500,47502,47490,47491,47492,47521,47522,47493 }, Ignored: 47514u),
            (ID: "masterplayer.crescent.ftme4index", Oid: 0x4B67u, Center: new Vector3(0,0,-628),
                Actions: new uint[] { 48384,48386,48389,48391,48413,48414 }, Ignored: 48406u),
        };
        foreach (var (id, oid, center, actions, ignored) in definitions)
        {
            object Script() => Read(manager.Running[id], "Script")!;
            object Model() => Items(Read(Script(), "region")!, "Encounters")
                .Single(e => (bool)Read(e, "IsForkedMagicExtreme")!);
            object Primary(bool combat = false, bool targetable = false, bool dead = false)
                => Actor(1, oid, center, combat: combat, targetable: targetable, dead: dead, subKind: 5, isEnemy: true);
            object Caster(uint action = 0, double at = 0)
            {
                var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5,
                    center + Vector3.UnitZ * 4, .7f, 100, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
                return Actor(20, 0x233C, center, cast: cast, subKind: 5, isEnemy: true);
            }
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(1346, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
            string Timeline(double at) => JsonSerializer.Serialize(new
            {
                t = at, kind = "PlayActionTimeline", type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
                data = new { SourceId = 30UL, TimelineId = (ushort)9710, Timestamp = Start.AddSeconds(at) },
            });
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                    && (string)manager.ErrorMessage == "", $"ForkedMagicExtreme {id} routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
            }
            Check((bool)manager.IsScriptEnabled(id), "ForkedMagicExtreme default enabled discovery " + id);
            load(id, [Header(1346), World(0, [Primary(), Caster(), Actor(30,0x4D7F,center,modelState:0),
                    Actor(100,0,center)], true),
                World(1, [Primary(true,true), Caster(actions[0],1)]), Timeline(1.2),
                World(2, [Caster()]), World(3, [Caster(actions[^1],3)]),
                World(5, [Primary(dead:true)]), World(7, [])]);
            Seek(.1);
            Check(!(bool)Read(Model(), "Active")! && previews().Any(p => (string)Read(p,"Id")! == "bozja/forkedmagic/enemy"
                    || ((string)Read(p,"Id")!).EndsWith("bozja/forkedmagic/enemy")),
                "ForkedMagicExtreme untargetable noncombat primary still displayed " + id);
            Seek(1.3);
            Check((bool)Read(Model(), "Active")! && dangers() == (oid == 0x4BE7 ? 3 : oid == 0x4D7E ? 2 : 1),
                "ForkedMagicExtreme source Risky output count " + id);
            foreach (var action in actions)
                Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                    "ForkedMagicExtreme consumed action takeover " + action);
            Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)ignored }),
                "ForkedMagicExtreme inactive enum action not taken over " + ignored);
            Seek(2.2);
            Check(dangers() == (oid == 0x4D7E ? 1 : 0), "ForkedMagicExtreme custom lifetime after cast Finish " + id);
            Seek(3.2);
            Check(dangers() == (oid == 0x4D7E ? 2 : 1), "ForkedMagicExtreme final action map " + id);
            Seek(5.2);
            Check((bool)Read(Model(), "Completed")! && dangers() == 0 && previews().Length == 0,
                "ForkedMagicExtreme trivial completion clears state " + id);
            Seek(1.3);
            Check((bool)Read(Model(), "Active")!, "ForkedMagicExtreme reverse Seek restores " + id);
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
                "ForkedMagicExtreme replay execution gate " + id);
            stop();
            object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            Check(dangers() == 0 && previews().Length == 0 && Read(snapshot, "ArenaBoundary") == null,
                "ForkedMagicExtreme owner release " + id);
        }
        Console.WriteLine("PASS native ForkedMagicExtreme actual DLL three entries eighteen actions sword timeline and treads");
    }
}
