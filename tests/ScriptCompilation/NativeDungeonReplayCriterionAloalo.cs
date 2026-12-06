using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunCriterionAloaloReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers, bool islekeeper)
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
        var catalog = runtimeObject.GetType().Assembly.GetType("MasterPlayer.Mechanics.Bozja.CriterionAloaloCatalog", true)!;
        var definitions = ((IEnumerable)catalog.GetField("Definitions", flags)!.GetValue(null)!).Cast<object>().ToArray();
        foreach (var definition in definitions)
        {
            var key = (string)Read(definition, "Key")!;
            if (key.EndsWith("Islekeeper") != islekeeper) continue;
            var id = "masterplayer.criterion." + key.ToLowerInvariant();
            var territory = (uint)Read(definition, "Territory")!;
            var center = (Vector3)Read(definition, "Center")!;
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var rules = ((IEnumerable)Read(definition, "Rules")!).Cast<object>().ToArray();
            var firstRule = ((uint[])Read(rules[0], "Actions")!).Single();
            var secondRule = ((uint[])Read(rules[1], "Actions")!).Single();
            var isle = key.EndsWith("Islekeeper");
            var first = territory == 1180 ? 35794u : 35916u;
            if (isle) first = territory == 1180 ? 35897u : 35918u;
            object Script() => Read(manager.Running[id], "Script")!;
            object Model() => ((IEnumerable)Read(Read(Script(), "region")!, "Encounters")!).Cast<object>().Single();
            object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            int Goals() => ((IEnumerable)Read(Snapshot(), "GoalAreas")!).Cast<object>().Count();
            object? Timeline() => Script().GetType().GetMethod("GetTimeline")!.Invoke(Script(), null);
            uint? State() => (uint?)Read(Read(Model(), "CriterionAloaloTimeline")!, "StateId");
            object Primary(uint action = 0, double at = .1, uint hp = 1000)
            {
                JsonNode? cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, center, .47f, 100, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
                var actor = JsonSerializer.SerializeToNode(Actor(1, oid, center, cast: cast, combat: true, subKind: 5, targetId: 100))!;
                actor["Hp"] = hp;
                return actor;
            }
            IEnumerable<object> Initial(bool combat)
            {
                yield return Actor(1, oid, center, combat: combat, subKind: 5);
                for (var i = 0; i < 4; ++i)
                    yield return Actor((ulong)(100 + i), 0, center + Vector3.UnitX * i, subKind: 4);
            }
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(territory, at, actors, full, party: Enumerable.Range(0, 4)
                    .Select(i => new { Slot = i, EntityId = (ulong)(100 + i) }).ToArray(), sourcePlayerId: 100);
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    $"Criterion Aloalo {key} routing {controller.StatusMessage}/{manager.ErrorMessage}");
            }
            var records = new List<string>
            {
                Header(territory), World(0, Initial(true), true), World(.1, [Primary(first)]),
                World(.2, [Primary()]), World(5.2, []), World(6, [Primary(firstRule, 6)]), World(7, [Primary()]),
                World(8, [Primary(secondRule, 8)]), World(9, [Primary()]), World(20, []),
            };
            Check((bool)manager.IsScriptEnabled(id), "Criterion Aloalo native entry default enabled");
            load(id, records);
            Seek(.3);
            Check(State() == (isle ? 0x10000u : 1u) && Timeline() != null
                && dangers() == 0 && Goals() == 0
                && !((IEnumerable)Read(Script(), "PredictedDamage")!).Cast<object>().Any(),
                "Criterion raw timeline raidwide remains diagnostic and interrupt floor is respected");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                { SourceId = 1, ActionId = (ushort)first, CastTime = 5 }), "Criterion timeline action takeover");
            Seek(6.2);
            var marker = isle ? "/stack/" : "/spread/";
            Check(State() == 0x10001 && previews().Any(p => ((string)Read(p, "Id")!).Contains(marker))
                && dangers() + Goals() > 0 && Read(Snapshot(), "ArenaBoundary") != null,
                $"Criterion {key} active target component: state={State():X} dangers={dangers()} goals={Goals()} "
                + $"boundary={Read(Snapshot(), "ArenaBoundary") != null} previews="
                + string.Join(";", previews().Select(p => (string)Read(p, "Id")!)));
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                { SourceId = 1, ActionId = (ushort)firstRule, CastTime = 5 }), "Criterion native target action takeover");
            Seek(7.2);
            Check(!previews().Any(p => ((string)Read(p, "Id")!).Contains(marker)) && dangers() == 0 && Goals() == 0,
                "Criterion component exit removes current target outputs");
            Seek(8.2);
            Check(State() == 0x20001 && previews().Any(p => ((string)Read(p, "Id")!).Contains("/aoe/"))
                && dangers() == 1, "Criterion second source AOE reaches production");
            Seek(9.2);
            Check(dangers() == 0 && !previews().Any(p => ((string)Read(p, "Id")!).Contains("/aoe/")),
                "Criterion AOE exit removes outputs");
            Seek(6.2);
            Check(State() == 0x10001 && previews().Any(p => ((string)Read(p, "Id")!).Contains(marker)),
                "Criterion reverse Seek reconstructs component activation");
            stop();
            load(id, [Header(territory), World(0, Initial(true), true), World(.1, [Primary(first)]),
                World(.2, [Primary()]), World(5.2, []), World(6, [Primary(firstRule, 6)]), World(6.5, [Primary(firstRule, 6, 0)]), World(20, [])]);
            Seek(6.6);
            Check(!(bool)Read(Model(), "Active")! && Read(Model(), "CriterionAloaloTimeline") == null
                && dangers() == 0 && Goals() == 0 && Timeline() == null, "Criterion primary HP0 releases live component and timeline");
            stop();
            load(id, [Header(territory), World(0, Initial(false), true), World(20, [])]);
            Seek(.1);
            Check(!(bool)Read(Model(), "Active")! && dangers() == 0 && Goals() == 0
                && previews().Any(p => ((string)Read(p, "Id")!).Contains("/criterion/enemy/"))
                && previews().Any(p => ((string)Read(p, "Id")!).EndsWith("/arena")),
                "Criterion Aloalo loaded primary and arena draw before pull without navigation");
            stop();
            Console.WriteLine($"PASS native Criterion Aloalo {key}: actual state gating, timeline, target geometry, HP0, takeover, pre-pull display and Seek isolation");
        }
    }

    private static void RunCriterionAloaloWood(object manager, object runtime, object controller,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunCriterionAloaloReplay(manager, runtime, controller, load, stop, previews, dangers, false);

    private static void RunCriterionAloaloIsle(object manager, object runtime, object controller,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => RunCriterionAloaloReplay(manager, runtime, controller, load, stop, previews, dangers, true);
}
