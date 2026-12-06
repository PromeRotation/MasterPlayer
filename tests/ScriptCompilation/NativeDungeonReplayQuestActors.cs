using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunQuestActors(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        var assembly = runtimeObject.GetType().Assembly;
        var definitions = ((IEnumerable)assembly.GetType("MasterPlayer.Mechanics.Bozja.QuestActorCatalog", true)!
            .GetField("Definitions", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Cast<object>();
        foreach (var definition in definitions)
        {
            var key = (string)Read(definition, "Key")!;
            var id = "masterplayer.quest." + key.ToLowerInvariant();
            var territory = (uint)Read(definition, "Territory")!;
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var center = (Vector3)Read(definition, "Center")!;
            object Script() => Read(manager.Running[id], "Script")!;
            object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
            object Npc(uint action = 0, double at = 1)
            {
                JsonNode? cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, center + Vector3.UnitZ * 10, .47f, 101, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5f; }
                return Actor(20, 0x233C, center, cast: cast, subKind: 5);
            }
            object Boss() => Actor(1, oid, center, combat: true, subKind: 5);
            object Player() => Actor(100, 0, center + Vector3.UnitX * 8, subKind: 4);
            object Shield() => Actor(30, 0x1EA9C7, center + Vector3.UnitZ * 3, subKind: 5);
            string World(double at, IEnumerable<object> actors, bool full = false)
                    => Frame(territory, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
            string Event(double at, string kind, object data) => JsonSerializer.Serialize(new
            {
                t = at, kind, type = kind == "ActionEffect" ? "MasterPlayer.Scripting.NativeActionEffectEvent"
                    : "PromeRotation.LogSystem.LogSystem" + kind + "Event", data,
            });
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    $"{key} actual DLL routing and territory entry at {at}: {controller.RouterErrorCount}/{controller.StatusMessage}/{manager.ErrorMessage}");
            }
            bool Preview(string suffix) => previews().Any(p => ((string)Read(p, "Id")!).Contains(suffix));
            Check((bool)manager.IsScriptEnabled(id), key + " native entry enabled by default");
            var records = new List<string> { Header(territory), World(0, [Boss(), Player(),
                Actor(101, 0, center + Vector3.UnitX * 10, subKind: 4), Npc(), Shield()], true) };
            var rules = Items(definition, "Rules").Where(r => Read(r, "Kind")!.ToString() is "Aoe" or "Spread" or "Charge").ToArray();
            for (var i = 0; i < rules.Length; ++i)
            {
                var at = 1 + i * 2;
                records.Add(World(at, [Npc(((uint[])Read(rules[i], "Actions")!)[0], at)]));
                records.Add(World(at + 1, [Npc()]));
            }
            records.Add(World(30, []));
            load(id, records);
            for (var i = 0; i < rules.Length; ++i)
            {
                Seek(1.1 + i * 2);
                Check(dangers() > 0 && (Preview("/aoe/") || Preview("/spread/")),
                    key + "/" + Read(rules[i], "Component") + " actual DLL ordinary geometry display and planner input");
                Check((bool)Read(Model(), "Active")!, key + " native state owns active phase");
                Seek(2.1 + i * 2);
                Check(dangers() == 0, key + " ordinary Finish releases geometry");
            }
            stop();
            if (key == "Soroban")
            {
                load(id, [Header(territory), World(0, [Boss(), Player(), Npc(), Shield()], true),
                    Event(.5, "EObjSetState", new { SourceId = 30UL, State = (ushort)2 }),
                    Event(.6, "Tether", new { SourceId = 20UL, TargetId = 100UL, TetherId = 3U }),
                    World(1, [Npc(11706)]),
                    Event(2, "ActionEffect", new { SourceId = 20UL, ActionType = 1, ActionId = 11513U, MainTargetId = 0UL, TargetIndex = 0 }),
                    World(3, [Npc()]), World(30, [])]);
                Seek(.7);
                Check(Read(Model(), "SorobanShield") != null && Read(Model(), "SorobanTataru") != null,
                    "Soroban typed EState and tether reach production caches");
                Check(Preview("/soroban/shield") && Preview("/soroban/tataru"),
                    "Soroban safe fill and dangerous outline reach display");
                var shieldPreview = previews().Single(p => ((string)Read(p, "Id")!).Contains("/soroban/shield"));
                var tataruPreview = previews().Single(p => ((string)Read(p, "Id")!).Contains("/soroban/tataru"));
                Check((bool)Read(shieldPreview, "Safe")! && !(bool)Read(shieldPreview, "OutlineOnly")!
                    && !(bool)Read(tataruPreview, "Safe")! && (bool)Read(tataruPreview, "OutlineOnly")!,
                    "Soroban exact safe fill and dangerous outline styles");
                object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
                Check(Items(snapshot, "GoalAreas").Length == 0 && dangers() == 2,
                    "Soroban source inverted shield circle and Tataru are two independent forbidden zones");
                Seek(1.1);
                Check(Read(Model(), "SorobanTataru") == null && Read(Model(), "SorobanShield") != null,
                    "Soroban Start consumes last original ball independently of shield");
                Seek(2.1);
                Check(Read(Model(), "SorobanShield") == null && !Preview("/soroban/shield"),
                    "Soroban GreatFlood Effect releases shield display");
                Seek(.7);
                Check(Read(Model(), "SorobanTataru") != null && Read(Model(), "SorobanShield") != null,
                    "Soroban backward Seek reconstructs original event caches");
                var hints = Read(Script(), "Hints")!;
                Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
                    "Soroban replay prevents PR requests");
                stop();
            }
            Check(dangers() == 0 && previews().Length == 0, key + " owner stop releases output");
            Console.WriteLine("PASS native Quest actor cache actual DLL " + key);
        }
    }
}
