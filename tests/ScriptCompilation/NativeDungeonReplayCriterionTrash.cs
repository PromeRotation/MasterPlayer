using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunCriterionTrashReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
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
        var catalog = assembly.GetType("MasterPlayer.Mechanics.Bozja.CriterionTrashCatalog", true)!;
        var definitions = ((IEnumerable)catalog.GetField("Definitions", flags)!.GetValue(null)!).Cast<object>().ToArray();
        foreach (var definition in definitions)
        {
            var key = (string)Read(definition, "Key")!;
            var id = "masterplayer.criterion." + key.ToLowerInvariant();
            var territory = (uint)Read(definition, "Territory")!;
            var center = (Vector3)Read(definition, "Center")!;
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var pack = (uint[])catalog.GetMethod("Trash", flags)!.Invoke(null, [key])!;
            var rules = ((IEnumerable)Read(definition, "Rules")!).Cast<object>().ToArray();
            var aoeRule = rules.First(r => Read(r, "Kind")!.ToString() == "Aoe");
            var action = ((uint[])Read(aoeRule, "Actions")!).Single();
            object Script() => Read(manager.Running[id], "Script")!;
            object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            object Model() => ((IEnumerable)Read(Read(Script(), "region")!, "Encounters")!).Cast<object>().Single();
            object[] Aoes() => previews().Where(p => ((string)Read(p, "Id")!).Contains("/aoe/")).ToArray();
            object Npc(uint aid = 0, double at = .1, ulong target = 100)
            {
                var cast = aid == 0 ? null : JsonSerializer.SerializeToNode(Cast(aid, 5, center, .47f, target, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
                return Actor(20, 0x233C, center + Vector3.UnitX * 3, cast: cast, subKind: 5, targetId: 101);
            }
            IEnumerable<object> Initial(bool combat)
            {
                yield return Actor(1, oid, center, subKind: 5);
                foreach (var packOid in pack.Where(o => o != oid))
                    yield return Actor(200 + packOid, packOid, center, combat: combat, subKind: 5);
                yield return Npc();
                yield return Actor(100, 0, center + Vector3.UnitX * 8, subKind: 4);
                yield return Actor(101, 0, center + Vector3.UnitX * 10, subKind: 4);
            }
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(territory, at, actors, full,
                    party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
            string Effect(double at, uint aid) => JsonSerializer.Serialize(new
            {
                t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new { SourceId = 1UL, ActionType = (byte)1, ActionId = aid, GlobalSequence = 77u, Targets = Array.Empty<ulong>() },
            });
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    $"Criterion {key} replay routing {controller.StatusMessage}/{manager.ErrorMessage}");
            }
            Check((bool)manager.IsScriptEnabled(id), "Criterion entry enabled by native catalog");
            var records = new List<string>
            {
                Header(territory), World(0, Initial(true), true), World(.1, [Npc(action)]),
                World(1, [Npc()]), World(20, []),
            };
            load(id, records);
            Seek(.2);
            Check((bool)Read(Model(), "Active")! && Aoes().Length == 1 && dangers() == 1
                && Read(Snapshot(), "ArenaBoundary") != null, "Criterion native ordinary display navigation and arena");
            var start = new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action, CastTime = 5 };
            Check((bool)manager.IsGenericDodgeSuppressed(start), "Criterion entry claims matching native action");
            var enemies = previews().Where(p => ((string)Read(p, "Id")!).Contains("/criterion/enemy/")).ToArray();
            Check(enemies.Length == pack.Length, "Criterion exact pack enemy display");
            Seek(1.1);
            Check(dangers() == 0 && Aoes().Length == 0, "Criterion ordinary Finish removes outputs");
            stop();

            foreach (var rule in rules.Where(r => Read(r, "Kind")!.ToString() is "CastHint" or "Tankbuster"))
            {
                var aid = ((uint[])Read(rule, "Actions")!).Single();
                load(id, [Header(territory), World(0, Initial(true), true), World(.1, [Npc(aid, target: 20)]), World(1, [Npc()]), World(20, [])]);
                Seek(.2);
                var damage = ((IEnumerable)Read(Script(), "PredictedDamage")!).Cast<object>().ToArray();
                Check(dangers() == 0 && damage.Length == (Read(rule, "Kind")!.ToString() == "CastHint" ? 0 : 1),
                    "Criterion CastHint stays diagnostic-only and Huton retains SingleTargetCast prediction");
                Check(((string?)Read(Script(), "MechanicHintsText"))?.Contains((string?)Read(rule, "Hint") ?? "Tankbuster") == true,
                    "Criterion source cast hint reaches production UI");
                stop();
            }
            if (key.EndsWith("Trash2") && key.StartsWith("C020"))
            {
                load(id, [Header(territory), World(0, Initial(true), true), World(.1, [Npc(34397)]),
                    World(.2, [Npc()]), Effect(.3, 34417), Effect(.4, 34399), World(20, [])]);
                Seek(.25);
                Check(Aoes().Length == 2 && dangers() == 2, "Criterion both blade cuts survive visual Finish");
                Seek(.35);
                Check(Aoes().Length == 1 && dangers() == 1, "Criterion cross-caster effect consumes first blade");
                Seek(.45);
                Check(Aoes().Length == 0 && dangers() == 0, "Criterion duplicate sequence consumes next blade");
                Seek(.25);
                Check(Aoes().Length == 2, "Criterion blade reverse Seek reconstructs queue");
                stop();
            }
            load(id, [Header(territory), World(0, Initial(false), true), World(20, [])]);
            Seek(.1);
            Check(!(bool)Read(Model(), "Active")!, "Criterion loaded pack remains inactive before pull");
            Check(previews().Count(p => ((string)Read(p, "Id")!).Contains("/criterion/enemy/")) == pack.Length
                && previews().Any(p => ((string)Read(p, "Id")!).EndsWith("/arena"))
                && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null,
                "Criterion pre-pull arena and pack display without navigation");
            stop();
            Check(previews().Length == 0 && dangers() == 0, "Criterion owner cleanup");
            Console.WriteLine($"PASS native Criterion trash {key}: entry discovery, action takeover, pack display, navigation, hints and replay isolation");
        }
    }
}
