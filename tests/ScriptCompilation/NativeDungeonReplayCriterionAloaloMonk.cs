using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunCriterionAloaloMonk(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        object? Read(object obj, string key) => ReadQuestReplay(obj, key);
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = Read(plugin, "AoeVisibility")!;
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>()
            .Where(l => ((string)Read(l, "Id")!).Contains("/displacement/Hydroshot/movement/")).ToArray();
        var definitions = ((IEnumerable)assembly.GetType("MasterPlayer.Mechanics.Bozja.CriterionAloaloMonkCatalog", true)!
            .GetField("Definitions", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Cast<object>();
        foreach (var definition in definitions)
        {
            var key = (string)Read(definition, "Key")!;
            var id = "masterplayer.criterion." + key.ToLowerInvariant();
            var territory = (uint)Read(definition, "Territory")!;
            var center = (Vector3)Read(definition, "Center")!;
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var action = territory == 1180 ? 35793u : 35941u;
            object Script() => Read(manager.Running[id], "Script")!;
            object Model() => ((IEnumerable)Read(Read(Script(), "region")!, "Encounters")!).Cast<object>().Single();
            object Npc(uint castAction = 0, double at = 1, ulong target = 100, uint hp = 1000)
            {
                JsonNode? cast = castAction == 0 ? null : JsonSerializer.SerializeToNode(Cast(castAction, 5, center, .47f, target, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
                var actor = JsonSerializer.SerializeToNode(Actor(1, oid, center, cast: cast, combat: true, subKind: 5))!;
                actor["Hp"] = hp;
                return actor;
            }
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(territory, at, actors, full, party: Enumerable.Range(0, 4)
                    .Select(i => new { Slot = i, EntityId = (ulong)(100 + i) }).ToArray(), sourcePlayerId: 100);
            var initial = new List<object> { Npc(), Actor(30, 0x40CE, center, subKind: 5) };
            initial.AddRange(Enumerable.Range(0, 4).Select(i =>
                Actor((ulong)(100 + i), 0, center + Vector3.UnitX * (15 + i), subKind: 4)));
            load(id, [Header(territory), World(0, initial, true), World(1, [Npc(action)]),
                World(1.5, [Actor(100, 0, center + Vector3.UnitX * 15, subKind: 4, stackedStatus: 160)]),
                World(1.7, [Actor(100, 0, center + Vector3.UnitX * 15, subKind: 4)]),
                World(2, [Npc(action, 2, 101)]), World(3, [Npc()]),
                World(4, [Npc(action, 4)]), World(5, [Npc(hp: 0)]), World(20, [])]);
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    $"Criterion Monk {key} replay routing");
            }
            Seek(1.2);
            Check((bool)manager.IsScriptEnabled(id) && Lines().Length == 1 && dangers() == 0
                && !((IEnumerable)Read(Script(), "PredictedDamage")!).Cast<object>().Any(),
                "Criterion Monk actual DLL draws targeted knockback without navigation or predicted damage");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                { SourceId = 1, ActionId = (ushort)action, CastTime = 5 }), "Criterion Monk Hydroshot takeover");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                { SourceId = 1, ActionId = (ushort)(territory == 1180 ? 35919 : 35771), CastTime = 5 }),
                "Criterion Monk timeline-only CrossAttack takeover");
            Seek(1.6); Check(Lines().Length == 0 && dangers() == 0, "Criterion Monk actual immunity hides projection");
            Seek(1.8); Check(Lines().Length == 1 && dangers() == 0, "Criterion Monk immunity loss restores projection");
            Seek(2.2); Check(Lines().Length == 0 && dangers() == 0, "Criterion Monk target change removes personal projection");
            Seek(3.2); Check(Lines().Length == 0, "Criterion Monk Finish clears original caster");
            Seek(4.2); Check(Lines().Length == 1, "Criterion Monk next cast reacquires source");
            Seek(1.2); Check(Lines().Length == 1, "Criterion Monk reverse Seek rebuilds personal projection");
            Seek(5.2); Check(!(bool)Read(Model(), "Active")! && Lines().Length == 0 && dangers() == 0,
                "Criterion Monk primary HP0 clears outputs");
            stop();
            Check(Lines().Length == 0 && !previews().Any(), "Criterion Monk owner cleanup");
            Console.WriteLine($"PASS native Criterion Aloalo Monk {key}: actual entry, takeover, target projection, no navigation, Finish, HP0 and Seek");
        }
    }
}
