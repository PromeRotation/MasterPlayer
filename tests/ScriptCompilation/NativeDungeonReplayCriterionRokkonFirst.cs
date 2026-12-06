using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunCriterionRokkonFirst(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        object? Read(object obj, string key) => ReadQuestReplay(obj, key);
        var assembly = runtimeObject.GetType().Assembly;
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = Read(plugin, "AoeVisibility")!;
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>()
            .Where(l => ((string)Read(l, "Id")!).Contains("/alliance/knockback/")).ToArray();
        var definitions = ((IEnumerable)assembly.GetType("MasterPlayer.Mechanics.Bozja.CriterionRokkonFirstCatalog", true)!
            .GetField("Definitions", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Cast<object>();
        foreach (var definition in definitions)
        {
            var key = (string)Read(definition, "Key")!;
            var id = "masterplayer.criterion." + key.ToLowerInvariant();
            var territory = (uint)Read(definition, "Territory")!;
            var center = (Vector3)Read(definition, "Center")!;
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var offset = territory == 1156 ? 18u : 0u;
            var pack = (uint[])assembly.GetType("MasterPlayer.Mechanics.Bozja.CriterionRokkonFirstCatalog")!
                .GetMethod("Trash", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [territory == 1156])!;
            object Script() => Read(manager.Running[id], "Script")!;
            object Model() => ((IEnumerable)Read(Read(Script(), "region")!, "Encounters")!).Cast<object>().Single();
            object Npc(uint action = 0, double at = 1)
            {
                JsonNode? cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, center, .47f, 100, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
                return Actor(20, 0x233C, center + Vector3.UnitX * 3, cast: cast, subKind: 5);
            }
            IEnumerable<object> Initial(bool combat)
            {
                yield return Actor(1, oid, center, subKind: 5);
                foreach (var packOid in pack.Where(o => o != oid))
                    yield return Actor(200 + packOid, packOid, center, combat: combat, subKind: 5);
                yield return Npc();
                for (var i = 0; i < 4; ++i)
                    yield return Actor((ulong)(100 + i), 0, center + Vector3.UnitX * (10 + i), subKind: 4);
            }
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(territory, at, actors, full, party: Enumerable.Range(0, 4)
                    .Select(i => new { Slot = i, EntityId = (ulong)(100 + i) }).ToArray(), sourcePlayerId: 100);
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    $"Rokkon {key} actual DLL replay routing");
            }
            Check((bool)manager.IsScriptEnabled(id), "Rokkon entry enabled by native catalog");
            load(id, [Header(territory), World(0, Initial(true), true),
                World(1, [Npc(34395 + offset)]), World(2, [Npc()]),
                World(3, [Npc(34387 + offset, 3)]), World(4, [Npc()]),
                World(5, [Npc(34393 + offset, 5)]),
                World(6, [Actor(100, 0, center + Vector3.UnitX * 10, subKind: 4, stackedStatus: 160)]),
                World(7, [Actor(100, 0, center + Vector3.UnitX * 10, subKind: 4)]),
                World(8, [Npc()]), World(20, [])]);
            Seek(1.2);
            Check((bool)Read(Model(), "Active")! && (int)Read(Model(), "CriterionRokkonPhase")! == 1
                && dangers() == 1 && previews().Any(p => ((string)Read(p, "Id")!).Contains("/aoe/")),
                "Rokkon ordinary source geometry reaches production display and navigation");
            Check(previews().Count(p => ((string)Read(p, "Id")!).Contains("/criterion/enemy/")) == pack.Length,
                "Rokkon exact five-class pack enemy display");
            foreach (var action in new uint[] { 34395, 34387, 34393 })
                Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                { SourceId = 20, ActionId = (ushort)(action + offset), CastTime = 5 }), "Rokkon native action takeover");
            Seek(2.2); Check(dangers() == 0, "Rokkon AOE Finish removes navigation");
            Seek(3.2);
            Check(((IEnumerable)Read(Model(), "Rushes")!).Cast<object>().Count() == 1
                && ((IEnumerable)Read(Script(), "PredictedDamage")!).Cast<object>().Count() == 1,
                "Rokkon charge is native bait and preserves target damage prediction");
            Seek(4.2); Check(!((IEnumerable)Read(Model(), "Rushes")!).Cast<object>().Any(), "Rokkon charge Finish");
            Seek(5.2); Check(Lines().Length == 1 && dangers() == 0, "Rokkon Crosswind only draws displacement");
            Seek(6.2); Check(Lines().Length == 0 && dangers() == 0, "Rokkon immunity hides projection");
            Seek(7.2); Check(Lines().Length == 1 && dangers() == 0, "Rokkon immunity loss restores projection");
            Seek(8.2); Check(Lines().Length == 0 && dangers() == 0, "Rokkon Crosswind Finish");
            Seek(5.2); Check(Lines().Length == 1, "Rokkon reverse Seek reconstructs original cast");
            stop();
            load(id, [Header(territory), World(0, Initial(false), true), World(20, [])]);
            Seek(.1);
            Check(!(bool)Read(Model(), "Active")! && dangers() == 0
                && previews().Count(p => ((string)Read(p, "Id")!).Contains("/criterion/enemy/")) == pack.Length,
                "Rokkon cold pack draws before pull without navigation");
            stop();
            Check(!previews().Any() && Lines().Length == 0, "Rokkon owner cleanup");
            Console.WriteLine($"PASS native Criterion Rokkon first {key}: entry, pack, AOE, charge, display-only Crosswind, immunity, Finish and Seek");
        }
    }
}
