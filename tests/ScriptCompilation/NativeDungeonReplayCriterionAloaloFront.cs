using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunCriterionAloaloFront(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        object? Read(object obj, string key)
        {
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                if (type.GetProperty(key, flags) is { } p) return p.GetValue(obj);
                if (type.GetField(key, flags) is { } f) return f.GetValue(obj);
            }
            throw new MissingMemberException(obj.GetType().Name, key);
        }
        var catalog = runtimeObject.GetType().Assembly.GetType("MasterPlayer.Mechanics.Bozja.CriterionAloaloFrontCatalog", true)!;
        foreach (var definition in ((IEnumerable)catalog.GetField("Definitions", flags)!.GetValue(null)!).Cast<object>())
        {
            var key = (string)Read(definition, "Key")!;
            var id = "masterplayer.criterion." + key.ToLowerInvariant();
            var territory = (uint)Read(definition, "Territory")!;
            var center = (Vector3)Read(definition, "Center")!;
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var ray = key.EndsWith("Ray");
            var kiwakin = key.EndsWith("Kiwakin");
            var action = ray ? (territory == 1180 ? 35915u : 35773u) : 35769u;
            object Model() => ((IEnumerable)Read(Read(Read(manager.Running[id], "Script")!, "region")!, "Encounters")!).Cast<object>().Single();
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(territory, at, actors, full, party: Enumerable.Range(0, 4)
                    .Select(i => new { Slot = i, EntityId = (ulong)(100 + i) }).ToArray(), sourcePlayerId: 100);
            object Npc(ulong actorId, uint dataId, uint castAction = 0, double at = 1, uint hp = 1000)
            {
                JsonNode? cast = castAction == 0 ? null : JsonSerializer.SerializeToNode(Cast(castAction, 5, center, .47f, 100, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
                var actor = JsonSerializer.SerializeToNode(Actor(actorId, dataId, center, cast: cast, combat: true, subKind: 5))!;
                actor["Hp"] = hp;
                return actor;
            }
            IEnumerable<object> Initial()
            {
                yield return Npc(1, oid);
                yield return Npc(20, 0x233C);
                yield return Npc(30, 0x40CE);
                for (var i = 0; i < 4; ++i)
                    yield return Actor((ulong)(100 + i), 0, center + Vector3.UnitX * i, subKind: 4);
            }
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    $"Criterion front {key} routing {controller.StatusMessage}/{manager.ErrorMessage}");
            }
            int Twisters() => previews().Count(p => ((string)Read(p, "Id")!).Contains("/criterion/twister/"));
            int Aoes() => previews().Count(p => ((string)Read(p, "Id")!).Contains("/aoe/"));
            load(id, [Header(territory), World(0, Initial(), true), World(1, [Npc(20, 0x233C, action)]),
                World(2, [Npc(20, 0x233C)]), World(3, [Npc(20, 0x233C, ray ? action : 35787u, 3)]),
                World(4, [Npc(20, 0x233C)]), World(5, [Npc(1, oid, hp: 0)]), World(20, [])]);
            Seek(.1);
            Check((bool)manager.IsScriptEnabled(id) && Twisters() == 1 && dangers() == 0,
                "Criterion front entry enabled; Twister background only");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                { SourceId = 20, ActionId = (ushort)action, CastTime = 5 })
                && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                { SourceId = 30, ActionId = 35776, CastTime = 5 }), "Criterion front exact action takeover");
            Seek(1.2);
            Check(Aoes() == 1 && dangers() == 1 && Twisters() == 1, "Criterion front real DLL head-only AOE and navigation");
            Seek(2.2);
            Check(Aoes() == (ray ? 0 : 1) && dangers() == (ray ? 0 : 1),
                "Criterion front Finish removes standard AOE or promotes hidden Bubble tail");
            Seek(4.2);
            Check(Aoes() == 0 && dangers() == 0, "Criterion front Crab Finish consumes hidden tail");
            Seek(1.2);
            Check(Aoes() == 1 && dangers() == 1, "Criterion front reverse Seek rebuilds queue");
            Seek(5.2);
            Check(!(bool)Read(Model(), "Active")! && dangers() == 0 && Twisters() == 0,
                "Criterion front HP0 releases phase outputs");
            stop();
            Check(!previews().Any() && dangers() == 0, "Criterion front owner cleanup");
            if (kiwakin)
            {
                var lead = territory == 1180 ? 35783u : 35950u;
                load(id, [Header(territory), World(0, Initial(), true), World(1, [Npc(1, oid, lead)]),
                    World(1.1, [Npc(1, oid)]), World(2.201, []), World(4.302, []), World(6.403, []), World(20, [])]);
                Seek(1.15);
                Check((int)Read(Model(), "CriterionLeadCount")! == 0
                    && Read(Model(), "CriterionAloaloTimeline") != null && dangers() == 0,
                    "Criterion LeadHook actual timeline starts counter without predicted danger");
                Seek(6.5);
                Check((uint)Read(Read(Model(), "CriterionAloaloTimeline")!, "StateId")! == 0x10000u,
                    "Criterion LeadHook overdue conditions advance without fabricated effects");
                stop();
            }
            Console.WriteLine($"PASS native Criterion Aloalo front {key}: entry, takeover, background Twister, head-only queue, navigation, HP0, owner and Seek");
        }
    }
}
