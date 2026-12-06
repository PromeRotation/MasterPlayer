using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunAllianceNoxReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        RunAllianceStandardReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, nox: true);
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        object? Read(object obj, string key)
        {
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                if (type.GetProperty(key, flags) is { } p) return p.GetValue(obj);
                if (type.GetField(key, flags) is { } f) return f.GetValue(obj);
            }
            throw new MissingMemberException(obj.GetType().Name, key);
        }
        object[] Items(object obj, string key) => ((IEnumerable)Read(obj, key)!).Cast<object>().ToArray();
        var definitions = ((IEnumerable)assembly.GetType("MasterPlayer.Mechanics.Bozja.AllianceNoxCatalog", true)!
            .GetField("Definitions", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Cast<object>().ToArray();
        foreach (var definition in definitions)
        {
            var scathach = (string)Read(definition, "Key")! == "A34Scathach";
            var slug = scathach ? "scathach" : "diaboloshollow";
            var id = "masterplayer.alliance." + slug;
            var name = (string)Read(definition, "Name")!;
            var center = (Vector3)Read(definition, "Center")!;
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var rule = Items(definition, "Rules").Single(r => (string)Read(r, "Component")! == "Nox");
            var actions = (uint[])Read(rule, "Actions")!;
            var interval = scathach ? 1.6d : (double)1.6f;
            object Script() => Read(manager.Running[id], "Script")!;
            object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
            object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            object[] Aoes() => previews().Where(p => !((string)Read(p, "Id")!).EndsWith("bozja/arena", StringComparison.Ordinal)
                && !((string)Read(p, "Id")!).Contains("/nox/interesting/")).ToArray();
            object[] Markers() => previews().Where(p => ((string)Read(p, "Id")!).Contains("/nox/interesting/")).ToArray();
            object[] Lines()
            {
                var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
                var registry = Read(plugin, "AoeVisibility")!;
                return ((IEnumerable)registry.GetType().GetMethod("GetLines")!.Invoke(registry, null)!).Cast<object>().ToArray();
            }
            object Boss(bool combat = true) => Actor(1, oid, center, combat: combat, subKind: 5);
            object Player(ulong actor = 100, Vector3? point = null, bool dead = false)
                => Actor(actor, 0, point ?? center + Vector3.UnitX * (actor == 100 ? 10 : -10), subKind: 4, dead: dead);
            object Npc(uint action = 0, double at = 1, float total = 5)
            {
                var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, center, target: 100, startedAt: at))!;
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
                return Actor(20, 0x19A, center, subKind: 5, cast: cast);
            }
            string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
                => Frame(627, at, actors, full, removed, party:
                    [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }, new { Slot = 7, EntityId = 107UL }],
                    sourcePlayerId: 100);
            string Icon(double at, ulong actor = 100, ulong target = 100) => JsonSerializer.Serialize(new
            {
                t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
                data = new { SourceId = actor, TargetId = target, MarkerId = 197, Timestamp = Start.AddSeconds(at) },
            });
            string Effect(double at, uint? action = null, ulong source = 20, ulong target = 0, Vector3? point = null)
                => JsonSerializer.Serialize(new
                {
                    t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                    data = new { SourceId = source, MainTargetId = target, ActionId = action ?? actions[1], ActionType = 1,
                        TargetPosition = Pose(point ?? center), Timestamp = Start.AddSeconds(at), GlobalSequence = (uint)(at * 100) },
                });
            string Director(double at, uint command) => JsonSerializer.Serialize(new
            {
                t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
                data = new { Command = command, Timestamp = Start.AddSeconds(at) },
            });
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    "Nox actual replay " + controller.StatusMessage + "/" + manager.ErrorMessage);
            }
            void Release()
            {
                var hints = Read(Script(), "Hints")!;
                Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                    && !(bool)Read(hints, "holdActions")! && (ulong)Read(Script(), "PlannedTargetId")! == 0,
                    "Nox replay never executes facing target or ACR hold");
                stop();
                Check(dangers() == 0 && previews().Length == 0 && Lines().Length == 0
                    && Items(Snapshot(), "GoalAreas").Length == 0 && Read(Snapshot(), "ArenaBoundary") == null,
                    "Nox every owner output released");
            }
            void Navigation(bool own)
            {
                var chaser = Items(Model(), "ArtChasers").Single();
                var predicted = (Vector3)chaser.GetType().GetMethod("Predicted", flags)!.Invoke(chaser, null)!;
                var origin = predicted - (own ? Vector3.UnitZ * 10 : Vector3.Zero);
                var radius = own ? 15.5f : 11f;
                dynamic geometry = Read(Items(Snapshot(), "DangerAreas").Single(), "Geometry")!;
                for (var x = center.X - 25; x < center.X + 25; x += 2.371f)
                    for (var z = center.Z - 25; z < center.Z + 25; z += 2.713f)
                        Check((bool)geometry.Contains(new Vector3(x, 0, z), 0f)
                            == ((x - origin.X) * (x - origin.X) + (z - origin.Z) * (z - origin.Z) <= radius * radius),
                            "Nox actual own15.5 back10 versus other11 exact geometry");
            }
            void Solver()
            {
                const string ns = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
                var snapshot = Snapshot();
                dynamic solver = Activator.CreateInstance(assembly.GetType(ns + "SafeZoneSolver")!)!;
                dynamic player = Activator.CreateInstance(assembly.GetType(ns + "PlayerState")!,
                    [center, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
                dynamic capability = Activator.CreateInstance(assembly.GetType(ns + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
                dynamic options = Activator.CreateInstance(assembly.GetType(ns + "SolveOptions")!)!;
                dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
                Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "Nox actual solver escapes chase");
                dynamic boundary = Read(snapshot, "ArenaBoundary")!;
                foreach (var point in (IEnumerable)result.ExecutablePath)
                    Check((bool)boundary.Contains((Vector3)Read(point, "Position")!, 0f), "Nox route stays in source arena");
            }
            load(id, [Header(627), World(0, [Boss(false), Player(), Player(101), Npc(actions[0], at: 0)], true),
                Icon(.1), World(1, [Boss()]), World(2, [])]);
            Seek(1.1);
            Check(Items(Model(), "ArtChasers").Length == 0 && Aoes().Length == 0 && Lines().Length == 0,
                "Nox cold cast never fabricates missing historical Icon");
            Release();
            Console.WriteLine($"PASS native Nox actual {slug} cold Icon and cast no historical recovery");

            load(id, [Header(627), World(0, [Boss(), Player(), Player(101), Player(107), Npc()], true),
                Icon(.5, target: 107), Icon(.6, target: 107), World(1, [Npc(actions[0], total: .01f)]),
                World(2, [Npc()]), Effect(3, action: actions[0], target: 20, point: center + Vector3.UnitZ * 25),
                Effect(4, target: 9999, point: center + Vector3.UnitZ * 13),
                Effect(5), Effect(6), Effect(7), World(8, [])]);
            Seek(1.01);
            var chaser = Items(Model(), "ArtChasers").Single();
            Check((DateTime)Read(chaser, "Activation")! == Start.AddSeconds(1).AddSeconds(.01f + .3f)
                && (ulong)Read(Model(), "ArtChaseTargetsMask")! == 1UL << 7
                && Items(Model(), "ArtChaseTargets").Length == 1 && Lines().Length == 1
                && (float)Read(Read(Aoes().Single(), "Geometry")!, "Radius")! == 10,
                "Nox actual duplicate original Targets target mask raw clock and radius10 foreground");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)actions[0] }),
                "Nox native source owns first cast generic suppression");
            Navigation(true); Solver();
            Seek(2.1); Check(Items(Model(), "ArtChasers").Length == 1 && Lines().Length == 1, "Nox Finish preserves chasing line");
            Seek(3.1);
            chaser = Items(Model(), "ArtChasers").Single();
            Check((DateTime)Read(chaser, "Activation")! == Start.AddSeconds(3).AddSeconds(interval)
                && (float)Read(chaser, "MoveDistance")! == 5.5f && (int)Read(chaser, "Remaining")! == 4,
                "Nox actual first Effect exact double or promoted float interval");
            Seek(4.1);
            Check((Vector3)Read(Items(Model(), "ArtChasers").Single(), "Previous")! == center + Vector3.UnitZ * 13,
                "Nox actual missing MainTarget takes packet TargetPosition");
            Seek(7.1);
            Check(Items(Model(), "ArtChasers").Length == 0 && Items(Model(), "ArtChaseTargets").Length == 0
                && (int)Read(Model(), "ArtChaseCount")! == 0 && Aoes().Length == 0 && Lines().Length == 0 && dangers() == 0,
                "Nox fifth actual Effect resets Targets and count, releases outputs");
            Seek(1.01); Check(Items(Model(), "ArtChasers").Length == 1, "Nox reverse Seek reconstructs original list");
            manager.SetMechanismEnabled(id, name, false); Seek(1.02);
            Check(Aoes().Length == 0 && Lines().Length == 0 && dangers() == 0, "Nox mechanism switch releases every output");
            manager.SetMechanismEnabled(id, name, true); Seek(1.01);
            Check(Aoes().Length == 1 && Lines().Length == 1, "Nox reverse Seek restores after mechanism switch");
            Release();
            Console.WriteLine($"PASS native Nox actual {slug} duplicate targets mask raw clock own navigation solver five Effects interval reverse Seek");

            load(id, [Header(627), World(0, [Boss(), Player(), Player(101), Npc()], true), Icon(.5, 101, 100),
                World(1, [Npc(actions[0])]), World(2, [Npc()], removed: [101]),
                World(2.1, [Player(101, center + Vector3.UnitZ * 25)]),
                Effect(3, source: 1, target: 101), World(4, []), Director(5, 0x40000005), World(5.1, []),
                Director(6, 0x40000011), World(6.1, []), World(7, [], removed: [1]), World(8, [Boss()]), World(9, [])]);
            Seek(1.1); Navigation(false);
            Check(Markers().Length == 1 && (float)Read(Read(Markers().Single(), "Geometry")!, "Radius")! == .5f
                && (Vector4?)Read(Markers().Single(), "Color") == new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1),
                "Nox other Interesting priority uses filtered MP point display adaptation");
            Seek(2.2);
            Check((bool)Read(Read(Items(Model(), "ArtChasers").Single(), "Target")!, "Destroyed")!
                && (Vector3)Read(Lines().Single(), "End")! == center - Vector3.UnitX * 10,
                "Nox original destroyed Actor line never follows same ID replacement");
            Seek(3.1);
            Check(Items(Model(), "ArtChasers").Length == 0 && (int)Read(Model(), "ArtChaseCount")! == 1
                && Lines().Length == 0 && Aoes().Length == 0, "Nox Effect advances old generation before Update removes");
            Seek(5.2);
            Check(!(bool)Read(Model(), "Active")! && (int)Read(Model(), "ArtChaseCount")! == 0
                && (ulong)Read(Model(), "ArtChaseTargetsMask")! == 0, "Nox Director clears auxiliary history");
            Seek(6.2); Check(!(bool)Read(Model(), "Active")!, "Nox unlock preserves retired primary");
            Seek(8.1); Check((bool)Read(Model(), "Active")! && Items(Model(), "ArtChasers").Length == 0,
                "Nox fresh Load does not recover old Icon");
            Release();
            Console.WriteLine($"PASS native Nox actual {slug} other navigation original target generation cross source Effect Director fresh Load");

            if (!scathach)
            {
                var first = center + Vector3.UnitZ * 10;
                var second = center - Vector3.UnitZ * 10;
                object Tower(ulong actor, uint action, Vector3 point, double at = 1)
                    => Actor(actor, 0x19A, point, subKind: 5,
                        cast: action == 0 ? null : Cast(action, 10, point, target: 100, startedAt: at));
                var particle = Items(definition, "Rules").Where(r => Read(r, "Kind")!.ToString() == "Tower").ToArray();
                var a = ((uint[])Read(particle[0], "Actions")!)[0];
                var b = ((uint[])Read(particle[1], "Actions")!)[0];
                load(id, [Header(627), World(0, [Boss(), Player(), Player(101), Tower(20, 0, first), Tower(21, 0, second)], true),
                    World(1, [Tower(21, b, second)]), World(2, [Tower(20, a, first, 2)]),
                    World(3, [Player(point: first)]), World(4, [Player(101, first)]),
                    World(5, [Player(101, first, dead: true)]), World(6, [Tower(20, 0, first)]),
                    World(7, [Tower(21, 0, second)]), World(8, [])]);
                object[] TowerViews() => previews().Where(p => ((string)Read(p, "Id")!).Contains("bozja/tower/")).ToArray();
                void CheckTowerViews(Vector3[] backgrounds, Vector3[] outlines, bool[] safeColors)
                {
                    var views = TowerViews();
                    var expected = backgrounds.Concat(outlines).ToArray();
                    Check(views.Length == expected.Length, $"Nox actual independent towers no duplicate cross-rule rendering actual={views.Length} expected={expected.Length}");
                    for (var i = 0; i < expected.Length; ++i)
                    {
                        var geometry = Read(views[i], "Geometry")!;
                        Check((Vector3)Read(geometry, "Position")! == expected[i]
                            && (float)Read(geometry, "Radius")! == 5, "Nox actual tower source order radius position");
                    }
                    foreach (var (view, safeColor) in views.Skip(backgrounds.Length).Zip(safeColors))
                    {
                        Check((bool)Read(view, "Safe")! == safeColor && (float?)Read(view, "StrokeThickness") == 2,
                            "Nox actual tower outline source color thickness");
                    }
                }
                Seek(2.1); CheckTowerViews([], [first, second], [true, true]);
                Check(dangers() == 2 && Items(Snapshot(), "GoalAreas").Length == 0, "Nox both empty towers preserve independent forbidden complements");
                Seek(3.1); CheckTowerViews([], [first, second], [true, true]);
                Seek(4.1); CheckTowerViews([], [first, second], [false, true]);
                Check(((string?)Read(Script(), "MechanicHintsText"))?.Contains("Too many soakers") == true,
                    "Nox actual dynamic two alive tower occupants oversoak");
                Seek(5.1); CheckTowerViews([], [first, second], [true, true]);
                Check(!(((string?)Read(Script(), "MechanicHintsText"))?.Contains("Too many soakers") ?? false),
                    "Nox actual death updates tower count without cached open-world actors");
                Seek(6.1); CheckTowerViews([], [second], [true]);
                Seek(7.1); Check(TowerViews().Length == 0 && dangers() == 0, "Nox two watched ordinary Finishes consume their own component");
                Release();
                Console.WriteLine("PASS native Nox actual hollow two tower components reverse insertion dynamic alive count source color thickness Finish");

                load(id, [Header(627), World(0, [Boss(), Player(point: center - Vector3.UnitZ * 10), Player(101), Npc()], true),
                    World(1, [Npc(7200)]), World(2, [Actor(21, 0x19A, center, subKind: 5, cast: Cast(7197, 10, center, target: 101, startedAt: 2))]),
                    World(3, [Npc()]), World(4, [], removed: [21]), World(5, [])]);
                Seek(1.1);
                Check(Items(Model(), "Eyes").Length == 1 && Aoes().Length == 2,
                    "Nox actual one gaze gets one eye and one arc");
                Seek(2.1);
                Check(Items(Model(), "Eyes").Length == 2 && Aoes().Length == 5,
                    "Nox actual two independent eyes arcs plus one stack without duplicate rendering");
                Check(Markers().Length == 1, "Nox HollowNight original stack target has Interesting marker without chase");
                Seek(3.1);
                Check(Items(Model(), "Eyes").Length == 1 && Aoes().Length == 3,
                    "Nox first gaze Finish leaves other gaze and same-action stack");
                Seek(4.1); Check(Items(Model(), "Eyes").Length == 0 && Aoes().Length == 0,
                    "Nox second source disappears finishes remaining components");
                Release();
                Console.WriteLine("PASS native Nox actual hollow independent gaze eye arc same-action stack source Finish");

                load(id, [Header(627), World(0, [Boss(), Player(point: center - Vector3.UnitZ * 10), Player(101), Npc()], true),
                    Icon(.5, 101, 101), World(1, [Npc(7200),
                        Actor(21, 0x19A, center, subKind: 5, cast: Cast(7208, 10, center, target: 101, startedAt: 1)),
                        Actor(22, 0x19A, center, subKind: 5, cast: Cast(actions[0], 10, center, target: 101, startedAt: 1)),
                        Actor(23, 0x19A, center, subKind: 5, cast: Cast(7197, 10, center, target: 101, startedAt: 1))]),
                    World(2, [])]);
                Seek(1.1);
                var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
                var registry = Read(plugin, "AoeVisibility")!;
                var mixed = ((IEnumerable)registry.GetType().GetMethod("GetDrawingItems")!
                    .Invoke(registry, [runtime.CurrentTime])!).Cast<object>().Select(p => (string)Read(p, "Id")!).ToArray();
                int Index(string fragment) => Array.FindIndex(mixed, p => p.Contains(fragment));
                var stacks = Items(Model(), "Casts").Where(c => Read(Read(c, "Rule")!, "Kind")!.ToString() == "Stack").ToArray();
                var eyes = Items(Model(), "Eyes");
                var markerIndex = Index("/nox/interesting/1");
                var nightmareIndex = Index("/eye/" + Read(eyes[0], "Generation"));
                var blindsideIndex = Index("/stack/" + Read(stacks[0], "Generation"));
                var chaseIndex = Index("/art/chase/");
                var nightIndex = Index("/stack/" + Read(stacks[1], "Generation"));
                var nightGazeIndex = Index("/eye/" + Read(eyes[1], "Generation"));
                Check(Markers().Length == 1 && markerIndex >= 0 && markerIndex < nightmareIndex
                    && nightmareIndex < blindsideIndex && blindsideIndex < chaseIndex
                    && chaseIndex < nightIndex && nightIndex < nightGazeIndex,
                    "Nox mixed radar/world draw stream preserves Party then gaze stack chase stack gaze component order");
                Check(Index("/eye/" + Read(eyes[0], "Generation") + "/arc/") < blindsideIndex
                    && mixed.Where(p => p.Contains("/art/chase/")).Count() == 1,
                    "Nox gaze arc participates in same mixed stream before later components");
                registry.GetType().GetMethod("AddPreview")!.Invoke(registry, ["nox-legacy/shape",
                    Read(Markers().Single(), "Geometry"), false, 0f, "nox-legacy", "legacy",
                    false, 1f, false, null, null]);
                registry.GetType().GetMethod("AddLine")!.Invoke(registry,
                    ["nox-legacy/line", center, center + Vector3.UnitX, false, "nox-legacy", "legacy"]);
                registry.GetType().GetMethod("SetPreviewOrder")!.Invoke(registry,
                    ["nox-legacy/", new[] { "nox-legacy/line", "nox-legacy/shape" }, false]);
                var withLegacy = ((IEnumerable)registry.GetType().GetMethod("GetDrawingItems")!
                    .Invoke(registry, [runtime.CurrentTime])!).Cast<object>().Select(p => (string)Read(p, "Id")!).ToArray();
                Check(withLegacy.Where(p => p.StartsWith("nox-legacy/")).SequenceEqual(["nox-legacy/shape", "nox-legacy/line"])
                    && withLegacy.Where(p => !p.StartsWith("nox-legacy/")).SequenceEqual(mixed),
                    "Nox mixed order preserves unrelated legacy shapes-before-lines and owner stream");
                registry.GetType().GetMethod("RemovePreviews")!.Invoke(registry, ["nox-legacy/"]);
                Release();
                Console.WriteLine("PASS native Nox actual mixed foreground original stack priority shared radar world shape line order");
            }
        }
        const string scathachId = "masterplayer.alliance.scathach";
        const string hollowId = "masterplayer.alliance.diaboloshollow";
        var scathachCenter = (Vector3)Read(definitions[0], "Center")!;
        var hollowCenter = (Vector3)Read(definitions[1], "Center")!;
        object[] bothParty = [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }];
        manager.SetScriptEnabled(hollowId, true);
        string BothIcon() => JsonSerializer.Serialize(new
        {
            t = .5, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = 101UL, TargetId = 101UL, MarkerId = 197, Timestamp = Start.AddSeconds(.5) },
        });
        load(scathachId, [Header(627), Frame(627, 0, [
            Actor(1, 0x194F, scathachCenter, combat: true, subKind: 5),
            Actor(2, 0x1908, hollowCenter, combat: true, subKind: 5),
            Actor(100, 0, (scathachCenter + hollowCenter) / 2, subKind: 4),
            Actor(101, 0, (scathachCenter + hollowCenter) / 2 + Vector3.UnitZ * 2, subKind: 4),
            Actor(20, 0x19A, scathachCenter, subKind: 5), Actor(21, 0x19A, hollowCenter, subKind: 5)],
            full: true, party: bothParty),
            BothIcon(), Frame(627, 1, [
                Actor(20, 0x19A, scathachCenter, subKind: 5, cast: Cast(7458, 5, scathachCenter, target: 101, startedAt: 1)),
                Actor(21, 0x19A, hollowCenter, subKind: 5, cast: Cast(7196, 5, hollowCenter, target: 101, startedAt: 1))], party: bothParty),
            Frame(627, 2, [], party: bothParty)]);
        controller.Seek(1.1);
        Check(dangers() == 2 && manager.Running.ContainsKey(scathachId) && manager.Running.ContainsKey(hollowId),
            $"Nox same territory both owners hold independent chasing outputs dangers={dangers()} running={manager.Running.Count}");
        manager.SetScriptEnabled(scathachId, false); controller.Seek(1.2);
        Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).Contains(scathachId)),
            "Nox first owner release preserves hollow previews and navigation");
        manager.SetScriptEnabled(scathachId, true); controller.Seek(1.1);
        Check(dangers() == 2, "Nox reverse Seek reconstructs both owners");
        manager.SetScriptEnabled(hollowId, false); controller.Seek(1.2);
        Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).Contains(hollowId)),
            "Nox hollow release preserves scathach previews and navigation");
        stop(); manager.SetScriptEnabled(hollowId, true);
        Check(dangers() == 0 && previews().Length == 0, "Nox both owner teardown releases outputs");
        Console.WriteLine("PASS native Nox actual same territory dual active chasing owners bidirectional release reverse Seek");
    }
}
