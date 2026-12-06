using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    // Shared by this batch and the preceding Dawntrail batch. Reflection is
    // only the smoke runner's boundary to the stream-loaded production DLL.
    private static object? ReadQuestReplay(object obj, string key)
    {
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        for (var type = obj.GetType(); type != null; type = type.BaseType)
        {
            if (type.GetProperty(key, FLAGS) is { } property) return property.GetValue(obj);
            if (type.GetField(key, FLAGS) is { } field) return field.GetValue(obj);
        }
        throw new MissingMemberException(obj.GetType().Name, key);
    }

    private static void QuestControlBatchReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers, bool roleDefense)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        if (roleDefense)
        {
            const string NS = "MasterPlayer.Mechanics.Bozja.";
            var sector = Activator.CreateInstance(assembly.GetType("MasterPlayer.Mechanics.PilgrimsTraverse.PtDonutSectorTemplate")!,
                [4.86f, 20f, 2f * (20f * (MathF.PI / 180f))])!;
            var zone = Activator.CreateInstance(assembly.GetType(NS + "BozjaZone")!,
                ["tangent", "Fractures", default(DateTime), sector, Vector3.Zero, 0f, null, 6f, false, false, null, false, null, 1])!;
            var shelter = Activator.CreateInstance(assembly.GetType(NS + "RoleDefenseShelterTemplate")!, [zone, Vector3.Zero, 30f, null])!;
            var geometry = Activator.CreateInstance(assembly.GetType(NS + "RoleDefenseShelterGeometry")!, [shelter, Vector3.Zero])!;
            var start = new Vector3(.06813831627368927f, 0, 5.363297462463379f);
            var end = new Vector3(.9670135378837585f, 0, 5.3183159828186035f);
            var tangent = new Vector3(.26788970828056335f, 0, 5.353301525115967f);
            bool Contains(Vector3 point) => (bool)geometry.GetType().GetMethod("Contains")!.Invoke(geometry, [point, .5f])!;
            Check(!Contains(start) && !Contains(end) && !Contains((start + end) * .5f) && Contains(tangent)
                && (bool)geometry.GetType().GetMethod("IntersectsSegment")!.Invoke(geometry, [start, end, .5f])!,
                "Role defense actual DLL finite float tangent between safe endpoints and midpoint");
            Console.WriteLine("PASS native Role defense actual DLL float tangent regression");
        }
        object? Read(object obj, string key) => ReadQuestReplay(obj, key);
        object[] Items(object obj, string key) => ((IEnumerable)Read(obj, key)!).Cast<object>().ToArray();
        object[] Lines()
        {
            var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
            var registry = Read(plugin, "AoeVisibility")!;
            return ((IEnumerable)registry.GetType().GetMethod("GetLines")!.Invoke(registry, null)!).Cast<object>().ToArray();
        }
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        var definitions = ((IEnumerable)assembly.GetType("MasterPlayer.Mechanics.Bozja." + (roleDefense ? "RoleDefenseCatalog" : "QuestControlCatalog"), true)!
            .GetField("Definitions", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Cast<object>().ToArray();
        var failures = new List<Exception>();
        foreach (var definition in definitions)
        {
            var key = (string)Read(definition, "Key")!;
            var id = "masterplayer.quest." + key.ToLowerInvariant();
            var territory = (uint)Read(definition, "Territory")!;
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var center = (Vector3)Read(definition, "Center")!;
            var rules = Items(definition, "Rules");
            var phase2 = key == "TerminusVanquisher";
            object Script() => Read(manager.Running[id], "Script")!;
            object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
            object Player(ulong actor = 100, Vector3? point = null)
                => Actor(actor, 0, point ?? center + Vector3.UnitX * (actor == 100 ? 8 : 10),
                    combat: roleDefense, subKind: 4, hitboxRadius: .5f);
            object Npc(ulong actor = 20, uint action = 0, double at = 0, uint? dataId = null,
                bool dead = false, ulong target = 101, Vector3? point = null, object[]? tethers = null)
            {
                var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, point ?? center, .47f, target, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5f; }
                return Actor(actor, dataId ?? (actor == 1 ? oid : actor == 2 ? 0x35EFu : 0x233Cu),
                    point ?? center, cast: cast, combat: actor == 1, subKind: 5, dead: dead, isEnemy: true,
                    objectIndex: (ushort)(actor * 2), hitboxRadius: .5f, targetId: target, tethers: tethers);
            }
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(territory, at, actors, full,
                    party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
            string Event(double at, string kind, object data) => JsonSerializer.Serialize(new
            {
                t = at, kind, type = kind == "ActionEffect" ? "MasterPlayer.Scripting.NativeActionEffectEvent"
                    : "PromeRotation.LogSystem.LogSystem" + kind + "Event", data,
            });
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    $"Quest control {key} routing {controller.StatusMessage}/{manager.ErrorMessage}");
            }
            void Release()
            {
                var hints = Read(Script(), "Hints")!;
                Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                    && !(bool)Read(hints, "holdActions")!, key + " replay prevents PR execution");
                stop();
                Check(Read(Snapshot(), "ArenaBoundary") == null && Items(Snapshot(), "HardObstacles").Length == 0,
                    key + " owner releases boundary and geometry");
            }
            Vector3 SolveInto(Vector3 start, Vector3 destination, float radius)
            {
                var snapshot = Snapshot();
                const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
                dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
                dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                    [start, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
                dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
                dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
                Check((float)Read(options, "HardSafetyMargin")! == .5f, key + " default solver margin");
                object result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
                var target = (Vector3?)Read(result, "TargetPosition");
                Check((bool)Read(result, "IsSuccess")! && !(bool)Read(result, "IsLeastDangerFallback")!
                    && target.HasValue && Vector3.Distance(target.Value, destination) <= radius,
                    $"Quest control {key} real solver exact shelter: {Read(result, "Status")}/{target}");
                return target!.Value;
            }
            try
            {
                var initial = new List<object> { Npc(1), Npc(), Player(), Player(101) };
                if (phase2) initial.Add(Npc(2));
                // One event stream per module covers every ordinary rule/action
                // in both phases. Custom overrides use source differential tests
                // and the integration stream below.
                var cases = rules.Where(r => Read(r, "Kind")!.ToString() is "Aoe" or "Stack" or "Spread" or "Raidwide" or "Tower" or "AllianceKnockback"
                    || roleDefense && Read(r, "Kind")!.ToString() is "DelayedTankbuster" or "Interrupt")
                    .SelectMany(r => ((uint[])Read(r, "Actions")!).Select(a => (Rule: r, Action: a))).ToArray();
                var records = new List<string> { Header(territory), World(0, initial, true) };
                var transition = false;
                for (var i = 0; i < cases.Length; ++i)
                {
                    var at = i + .1;
                    if (phase2 && !transition && Array.IndexOf(rules, cases[i].Rule) >= 3)
                    {
                        records.Add(World(at - .05, [Npc(1, dead: true)]));
                        transition = true;
                    }
                    records.Add(World(at, [Npc(action: cases[i].Action, at: at)]));
                    records.Add(World(at + .3, [Npc()]));
                }
                records.Add(World(cases.Length + 1, []));
                load(id, records);
                foreach (var (item, i) in cases.Select((item, i) => (item, i)))
                {
                    Seek(i + .2);
                    var component = (string)Read(item.Rule, "Component")!;
                    var kind = Read(item.Rule, "Kind")!.ToString()!;
                    Check(kind == "DelayedTankbuster" ? Items(Model(), "DelayedHits").Length == 1
                        : Items(Model(), "Casts").Count(c => ReferenceEquals(Read(c, "Rule"), item.Rule)) == 1,
                        $"Quest control {key}/{component}/{item.Action} actual DLL component instance");
                    Check(Read(Snapshot(), "ArenaBoundary") != null, "Quest control exact source arena registered");
                    if (phase2)
                        Check((int)Read(Model(), "ControlPhase")! == (Array.IndexOf(rules, item.Rule) < 3 ? 0 : 1),
                            "Quest control Terminus actual phase component ownership");
                    if (kind is "Aoe" or "Stack" or "Spread")
                        Check(previews().Any(p => ((string)Read(p, "Id")!).Contains("/aoe/")
                            || ((string)Read(p, "Id")!).Contains("/stack/") || ((string)Read(p, "Id")!).Contains("/spread/")),
                            $"Quest control {key}/{component} actual preview");
                    if (kind == "Raidwide")
                        Check(Items(Script(), "PredictedDamage").Length > 0, $"Quest control {key}/{component} dynamic damage published");
                    if (kind is "Stack" or "Spread")
                    {
                        var markers = previews().Where(p => ((string)Read(p, "Id")!).Contains("/control/priority/")).ToArray();
                        var color = kind == "Spread" ? new Vector4(1, 0, 0, 1) : new Vector4(192f / 255, 192f / 255, 192f / 255, 1);
                        Check(markers.Length == 1 && (Vector4?)Read(markers[0], "Color") == color,
                            $"Quest control {key}/{component} current target priority display adapter");
                    }
                    if (kind == "Tower")
                    {
                        Check(dangers() > 0 && Items(Snapshot(), "GoalAreas").Length == 0, "Quest control tower forbidden complement");
                        SolveInto(center + Vector3.UnitX * 8, center, 5);
                    }
                }
                Release();

                if (roleDefense)
                {
                    string Effect(double at, uint action, ulong source = 20) => Event(at, "ActionEffect", new
                    {
                        SourceId = source, ActionType = 1, ActionId = action, MainTargetId = 101UL,
                        Targets = new[] { 101UL }, GlobalSequence = action,
                    });
                    if (oid is 0x4481 or 0x44A1)
                    {
                        load(id, [Header(territory), World(0, initial, true),
                            World(.1, [Npc(action: 39047, at: .1)]), World(.2, [Npc()]),
                            Effect(.3, 39049), World(.4, [Npc(30, dataId: 0x447D, point: center + Vector3.UnitZ * 4)]),
                            Effect(.5, 38329, 30), Effect(.6, 39050),
                            World(.7, [Npc(action: 39052, at: .7),
                                Npc(30, dataId: 0x447D, point: center + Vector3.UnitZ * 4, tethers: [new { Id = 84u, TargetId = 101UL }])]),
                            World(.8, [Npc()]), World(.9, [Npc(30, dataId: 0x447D)]), World(1, [])]);
                        Seek(.25);
                        Check((DateTime)Read(Model(), "ControlRaidwide")! != default, "Dreams actual visual Finish retains delay");
                        Seek(.35);
                        Check((DateTime)Read(Model(), "ControlRaidwide")! == default, "Dreams real Effect clears delay");
                        Seek(.55);
                        Check(Read(Model(), "ControlShield") != null && dangers() > 0,
                            $"Dreams actual safe cone preview and complement navigation: shield={Read(Model(), "ControlShield") != null}, danger={dangers()}");
                        SolveInto(center + Vector3.UnitX * 10, center + Vector3.UnitZ * 4, 8);
                        Seek(.65);
                        Check(Read(Model(), "ControlShield") == null, "Dreams real Cradle Effect clears shelter");
                        Seek(.85);
                        Check(Items(Model(), "DefenseTethers").Length == 1
                            && Items(Snapshot(), "GoalAreas").Length > 0
                            && Lines().Any(p => ((string)Read(p, "Id")!).Contains("/defense/tether/")),
                            "Dreams actual InterceptTether foreground and existing Goal corridor adapter");
                        var intercept = SolveInto(center + Vector3.UnitX * 8, center + Vector3.UnitZ * 1.7f, 2);
                        Check(MathF.Abs(intercept.X - center.X) <= .5f && intercept.Z >= center.Z
                            && intercept.Z <= center.Z + 3.4f, "Dreams real default solver enters the one-yard intercept corridor");
                        Seek(.95);
                        Check(Items(Model(), "DefenseTethers").Length == 0 && Items(Snapshot(), "GoalAreas").Length == 0,
                            "Dreams actual untether clears only intercept output");
                        Seek(.55);
                        Check(Read(Model(), "ControlShield") != null, "Dreams reverse Seek reconstructs real shield Effect");
                        Release();
                    }
                    else
                    {
                        load(id, [Header(territory), World(0, initial, true),
                            World(.1, [Actor(30, 0x43E1, center, stackedStatus: 4036, hitboxRadius: 2, subKind: 5, isEnemy: true)]),
                            World(.2, [Actor(30, 0x43E1, center, hitboxRadius: 2, subKind: 5, isEnemy: true)]),
                            World(.3, [Npc(31, dataId: 0x43C8, point: center + Vector3.UnitX * 6)]),
                            World(.4, [Npc(31, dataId: 0x43C8, dead: true)]),
                            World(.5, [Npc(action: 38622, at: .5)]), World(.6, [Npc()]),
                            Effect(.7, 38624), World(.8, [])]);
                        Seek(.15);
                        Check(Items(Model(), "DefenseFractures").Length == 1 && dangers() > 0
                            && Lines().Any(p => ((string)Read(p, "Id")!).Contains("/defense/parry/")),
                            $"Mightiest actual status and parry arcs/complement: fractures={Items(Model(), "DefenseFractures").Length}, danger={dangers()}, previews={string.Join(",", previews().Select(p => Read(p, "Id")))}");
                        Seek(.25);
                        Check(Items(Model(), "DefenseFractures").Length == 0, "Mightiest physical status Lose removes fracture");
                        Seek(.35);
                        Check(Items(Snapshot(), "HardObstacles").Length == 1 && dangers() >= 4,
                            "Mightiest actual missile obstacle and four prediction windows");
                        Seek(.45);
                        Check(Items(Snapshot(), "HardObstacles").Length == 0, "Mightiest dead missile removes obstacle");
                        Seek(.65);
                        Check(Items(Model(), "SeekerBaits").Length == 1, "Mightiest Homing real Finish retains bait");
                        Seek(.75);
                        Check(Items(Model(), "SeekerBaits").Length == 0, "Mightiest Homing real Effect clears bait");
                        Release();
                    }
                }
                if (oid == 0x41FE)
                {
                    object EffectData(uint action, ulong target = 100) => new
                    {
                        SourceId = 20UL, ActionType = 1, ActionId = action, MainTargetId = target,
                        Targets = new[] { target }, GlobalSequence = action,
                        TargetPosition = new { X = center.X, Y = 0f, Z = center.Z },
                    };
                    load(id, [Header(territory), World(0, initial, true),
                        World(.1, [Npc(action: 37081, at: .1)]), World(.2, [Npc()]),
                        Event(.3, "ActionEffect", EffectData(37082)),
                        World(.4, [Npc(action: 37051, at: .4)]), World(.5, [Npc()]),
                        Event(.6, "ActionEffect", EffectData(37052)),
                        Event(.7, "ActionEffect", EffectData(37054, 101)),
                        Event(.8, "ActionEffect", EffectData(37088)),
                        World(.9, [Npc(action: 37059, at: .9), Npc(30, dataId: 0x4200, tethers: [new { Id = 57u, TargetId = 100UL }])]),
                        World(1, [])]);
                    Seek(.25);
                    Check((DateTime)Read(Model(), "ControlRaidwide")! != default, "Quest control Hunter delayed damage survives Finish");
                    Seek(.35);
                    Check((DateTime)Read(Model(), "ControlRaidwide")! == default, "Quest control Hunter real Effect clears delayed damage");
                    Seek(.55);
                    Check(Items(Read(Model(), "HunterBolt")!, "Aoes").Length == 1 && dangers() > 0, "Quest control Hunter raw-location Bolt retained after Finish");
                    Seek(.65);
                    Check(Items(Read(Model(), "HunterBolt")!, "Aoes").Length == 0, "Quest control Hunter TargetPosition Effect consumes Bolt");
                    Seek(.75);
                    Check(Items(Model(), "SeekerLines").Length == 1 && previews().Length > 0, "Quest control Hunter real marker Effect installs line");
                    var lineMarker = previews().Single(p => ((string)Read(p, "Id")!).Contains("/control/priority/1"));
                    Check((Vector4?)Read(lineMarker, "Color") == new Vector4(192f / 255, 192f / 255, 192f / 255, 1),
                        "Quest control Hunter line target source Interesting display");
                    var ordered = previews().Select(p => (string)Read(p, "Id")!).ToArray();
                    var backgroundIndex = Array.FindIndex(ordered, p => p.Contains("/stack/") && p.EndsWith("/background"));
                    var priorityIndex = Array.FindIndex(ordered, p => p.Contains("/control/priority/1"));
                    Check(backgroundIndex >= 0 && priorityIndex > backgroundIndex,
                        "Quest control priority players follow line stack background");
                    Seek(.85);
                    Check(Items(Model(), "SeekerLines").Length == 0, "Quest control Hunter real resolve Effect consumes line");
                    Seek(.95);
                    Check(Items(Model(), "SteelBaits").Length == 1 && dangers() > 0, "Quest control Hunter Dzo tether current native output");
                    ordered = previews().Select(p => (string)Read(p, "Id")!).ToArray();
                    priorityIndex = Array.FindIndex(ordered, p => p.Contains("/control/priority/1"));
                    var foregroundIndex = Array.FindIndex(ordered, p => p.Contains("/steel/") && p.EndsWith("/outline"));
                    Check(priorityIndex >= 0 && foregroundIndex > priorityIndex,
                        "Quest control priority players precede charge foreground");
                    Release();
                }
                if (oid == 0x3D76)
                {
                    load(id, [Header(territory), World(0, initial, true),
                        World(.1, [Npc(action: 31808, at: .1)]), World(.2, [Npc()]), World(1, [])]);
                    Seek(.15);
                    Check((int)Read(Read(Model(), "ControlSpindle")!, "Count")! == 1 && dangers() > 0,
                        "Quest control Andromalius actual Spindle input/navigation");
                    Seek(.25);
                    Check((int)Read(Read(Model(), "ControlSpindle")!, "Count")! == 0, "Quest control Andromalius ordinary Finish consumes Spindle");
                    Release();
                }
                if (oid == 0x39B7)
                {
                    load(id, [Header(territory), World(0, initial, true),
                        World(.1, [Npc(action: 30026, at: .1)]), World(.2, [Npc()]),
                        Event(.3, "MapEffect", new { Position = (ushort)1, Param1 = (ushort)1, Param2 = (ushort)2 }),
                        World(1, [])]);
                    Seek(.25);
                    Check(Read(Model(), "ControlArenaWarning") != null && (DateTime)Read(Model(), "ControlRaidwide")! != default,
                        "Quest control Scarmiglione independent warning and delayed raidwide");
                    Seek(.35);
                    Check(Read(Model(), "ControlArenaWarning") == null && (float)Read(Model(), "SampleRadius")! == 18,
                        "Quest control Scarmiglione real MapEffect exact shrunk arena");
                    Release();
                }
                if (oid is 0x3D76 or 0x39B7)
                {
                    var shieldOid = oid == 0x3D76 ? 0x1EB87Au : 0x1EB762u;
                    var custom = new List<string>
                    {
                        Header(territory), World(0, initial, true),
                        World(.1, [Npc(30, dataId: shieldOid)]),
                        World(.2, []),
                    };
                    if (oid == 0x3D76)
                    {
                        custom.Add(Event(.3, "ActionEffect", new { SourceId = 20UL, ActionType = 1, ActionId = 31823u,
                            MainTargetId = 100UL, Targets = new[] { 100UL }, GlobalSequence = 1u, Timestamp = Start.AddSeconds(.3) }));
                        custom.Add(World(.4, [Npc(action: 31823, at: .4)]));
                        custom.Add(World(.5, [Npc()]));
                    }
                    else
                        custom.Add(Event(.3, "EObjSetState", new { SourceId = 30UL, State = (ushort)4, Timestamp = Start.AddSeconds(.3) }));
                    custom.Add(World(1, []));
                    load(id, custom); Seek(.2);
                    Check(Read(Model(), "ControlShield") != null && dangers() > 0,
                        $"Quest control {key} native Created shield exact navigation");
                    SolveInto(center + Vector3.UnitX * 8, center, 5);
                    Seek(.35);
                    Check((Read(Model(), "ControlShield") == null) == (oid == 0x39B7), "Quest control shield event consumption remains independent");
                    if (oid == 0x3D76) { Seek(.6); Check(Read(Model(), "ControlShield") == null, "Quest control ordinary Finish clears shield"); }
                    Seek(.2);
                    Check(Read(Model(), "ControlShield") != null, "Quest control reverse Seek rebuilds shield");
                    Release();
                }
                Console.WriteLine($"PASS native {(roleDefense ? "Role defense" : "Quest control")} batch {key}: {cases.Length} ordinary action instances; custom events, previews, navigation and replay owner isolation");
            }
            catch (Exception ex)
            {
                failures.Add(new InvalidOperationException("Quest control batch " + key, ex));
                stop();
            }
        }
        if (failures.Count != 0) throw new AggregateException(failures);
    }

    private static void RunRoleDefenseBatchReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => QuestControlBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, true);

    private static void RunQuestControlBatchReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => QuestControlBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false);
}
