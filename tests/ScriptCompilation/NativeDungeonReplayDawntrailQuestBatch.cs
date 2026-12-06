using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDawntrailQuestBatchReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => DawntrailQuestBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false);

    // Explicit strict reproduction stays failing until the solver contract is resolved.
    // The pending module is disabled by default and cannot retire its bridge.
    private static void RunDawntrailQuestOrbBlockedReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => DawntrailQuestBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, true);

    private static void DawntrailQuestBatchReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers, bool strictOrb)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        object? Read(object obj, string key) => ReadQuestReplay(obj, key);
        object[] Items(object obj, string key) => ((IEnumerable)Read(obj, key)!).Cast<object>().ToArray();
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        var definitions = ((IEnumerable)assembly.GetType("MasterPlayer.Mechanics.Bozja.DawntrailQuestCatalog", true)!
            .GetField("Definitions", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Cast<object>().ToArray();
        var failures = new List<Exception>();
        foreach (var definition in definitions)
        {
            var key = (string)Read(definition, "Key")!;
            if (strictOrb && key != "Tturuhhetso") continue;
            var id = "masterplayer.quest." + key.ToLowerInvariant();
            var territory = (uint)Read(definition, "Territory")!;
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var center = (Vector3)Read(definition, "Center")!;
            var rules = Items(definition, "Rules");
            object Script() => Read(manager.Running[id], "Script")!;
            object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
            object[] Match(string fragment) => previews().Where(p => ((string)Read(p, "Id")!).Contains(fragment)).ToArray();
            object[] Aoes() => previews().Where(p => new[] { "/aoe/", "/spread/", "/stack/" }
                .Any(fragment => ((string)Read(p, "Id")!).Contains(fragment))).ToArray();
            object Player(ulong actor = 100, Vector3? point = null)
                => Actor(actor, 0, point ?? center + Vector3.UnitX * (actor == 100 ? 8 : 10), subKind: 4, hitboxRadius: .5f);
            object Npc(ulong actor = 20, uint action = 0, double at = 0, Vector3? point = null,
                uint? dataId = null, ulong target = 100, float rotation = 0, bool combat = true,
                object[]? tethers = null, bool dead = false, float total = 5)
            {
                var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rotation, target, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
                return Actor(actor, dataId ?? (actor == 1 ? oid : 0x233Cu), point ?? center,
                    cast: cast, combat: actor == 1 && combat, subKind: 5, rotation: rotation, tethers: tethers,
                    dead: dead, isEnemy: true, objectIndex: (ushort)(actor * 2));
            }
            string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
                => Frame(territory, at, actors, full, removed,
                    party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
            string Effect(double at, uint action, ulong target = 100) => JsonSerializer.Serialize(new
            {
                t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new { SourceId = 20UL, ActionId = action, ActionType = 1, MainTargetId = target,
                    GlobalSequence = (uint)(at * 1000), Targets = new[] { target }, Timestamp = Start.AddSeconds(at) },
            });
            string Icon(double at, ulong target) => JsonSerializer.Serialize(new
            {
                t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
                data = new { SourceId = target, TargetId = target, MarkerId = 140u, Timestamp = Start.AddSeconds(at) },
            });
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    $"DT batch {key} routing {controller.StatusMessage}/{manager.ErrorMessage}");
            }
            void Release()
            {
                var hints = Read(Script(), "Hints")!;
                Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                    && !(bool)Read(hints, "holdActions")!, key + " replay prevents PR execution");
                stop();
                Check(Read(Snapshot(), "ArenaBoundary") == null && Items(Snapshot(), "HardObstacles").Length == 0,
                    key + " stop releases boundary and obstacles");
            }
            object Solve(Vector3 start)
            {
                var snapshot = Snapshot();
                const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
                dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
                dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                    [start, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
                dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
                dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
                ((object)options).GetType().GetProperty("GridResolution")!.SetValue(options, .25f);
                Check((float)Read(options, "HardSafetyMargin")! == .5f, key + " default solver margin retained");
                return solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            }
            void SolvesWithin(Vector3 start, Func<Vector3, bool> predicate, string label)
            {
                var result = Solve(start);
                var target = (Vector3?)Read(result, "TargetPosition");
                Check((bool)Read(result, "IsSuccess")! && !(bool)Read(result, "IsLeastDangerFallback")!
                    && target.HasValue && predicate(target.Value), $"{key} real solver {label}: {Read(result, "Status")}/{target}");
            }
            try
            {
                // One recorded stream per module covers every ordinary action instance.
                // Base shape/target contracts are shared with the source differential suite.
                var ordinary = rules.Where(r => Read(r, "Kind")!.ToString() is "Aoe" or "Spread" or "Stack" or "Raidwide" or "Tankbuster")
                    .Where(r => (string)Read(r, "Component")! is not ("LayOfTheSun" or "Firestorm")).ToArray();
                var cases = ordinary.SelectMany(r => ((uint[])Read(r, "Actions")!).Select(a => (Rule: r, Action: a))).ToArray();
                var records = new List<string> { Header(territory), World(0, [Npc(1), Npc(), Player(), Player(101)], true) };
                for (var i = 0; i < cases.Length; ++i)
                {
                    var at = i * 1d + .1;
                    records.Add(World(at, [Npc(action: cases[i].Action, at: at, target: 101)]));
                    records.Add(Effect(at + .1, cases[i].Action, 101));
                    records.Add(World(at + .2, [Npc()]));
                }
                records.Add(World(cases.Length + 1, []));
                load(id, records);
                for (var i = 0; i < cases.Length; ++i)
                {
                    var (rule, action) = cases[i];
                    var kind = Read(rule, "Kind")!.ToString()!;
                    var component = (string)Read(rule, "Component")!;
                    Seek(i + .21);
                    var casts = Items(Model(), "Casts").Where(c => ReferenceEquals(Read(c, "Rule"), rule)).ToArray();
                    Check(casts.Length == 1 && Read(Snapshot(), "ArenaBoundary") != null,
                        $"DT batch {key}/{component}/{action} actual component state and boundary");
                    if (kind is "Aoe" or "Spread" or "Stack")
                        Check(Aoes().Length == 1 && (dangers() + Items(Snapshot(), "GoalAreas").Length) > 0,
                            $"DT batch {key}/{component}/{action} actual geometry/navigation");
                    if (kind is "Raidwide" or "Tankbuster")
                        Check(Items(Script(), "PredictedDamage").Length == 1,
                            $"DT batch {key}/{component}/{action} actual raw-clock damage");
                    Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                        $"DT batch {key}/{component}/{action} exact production suppression");
                    Seek(i + .31);
                    Check(Aoes().Length == 0 && dangers() == 0 && Items(Snapshot(), "GoalAreas").Length == 0
                        && Items(Script(), "PredictedDamage").Length == 0, $"DT batch {key}/{component}/{action} ordinary Finish");
                    Console.WriteLine($"PASS native DT quest batch {key} standard {component}/{action}");
                }
                Release();

                if (key == "TheFeatOfBrotherhood")
                {
                    var timeline = JsonSerializer.Serialize(new { t = .1, kind = "PlayActionTimeline",
                        type = "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
                        data = new { SourceId = 20UL, TimelineId = (ushort)0x1E46, Timestamp = Start.AddSeconds(.1) } });
                    var stream = new List<string> { Header(territory), World(0, [Npc(1), Npc(), Player(), Player(101)], true), timeline,
                        World(.2, [Npc(action: 37183, at: .2)]), World(.3, [Npc(21, 37310, .3)]),
                        Effect(.4, 37206), World(.5, [Npc(), Npc(21)]),
                        World(.6, [Npc(action: 37218, at: .6, point: center + new Vector3(7, 0, 9))]),
                        World(.7, [Npc()]), Effect(.8, 39302),
                        World(.9, [Npc(action: 37176, at: .9)]), World(1, [Npc()]),
                        World(1.1, [Npc(action: 37207, at: 1.1, target: 101)]), World(1.2, [Npc()]) };
                    for (var i = 0; i < 9; ++i) stream.Add(Effect(1.3 + .01 * i, i % 2 == 0 ? 40073u : 37215u));
                    stream.Add(World(1.5, [Npc(action: 37195, at: 1.5)]));
                    stream.Add(World(1.6, [Npc()]));
                    stream.Add(World(2, []));
                    load(id, stream); Seek(.41);
                    Check(Items(Read(Model(), "BrotherhoodStar")!, "Aoes").Length == 1
                        && Items(Read(Model(), "BrotherhoodHeat")!, "Aoes").Length == 1 && Aoes().Length == 4,
                        "Brotherhood Timeline Dual and Sublime independent production queues");
                    Seek(.71); Check(Items(Read(Model(), "BrotherhoodTrail")!, "Aoes").Length == 0, "Brotherhood Noble ordinary Finish");
                    Seek(1.01); Check(Aoes().Length == 0, "Brotherhood cross-source cleanup independent effects/Finish");
                    Seek(1.21); Check(Aoes().Length == 1, "Brotherhood Lay ignores ordinary Finish");
                    Seek(1.39); Check(Aoes().Length == 0 && (int)Read(Model(), "BrotherhoodLayCasts")! == 0, "Brotherhood ninth mixed Effect");
                    Seek(1.51);
                    Check(Aoes().Length == 1 && Items(Snapshot(), "GoalAreas").Length == 1
                        && Items(Script(), "PredictedDamage").Length == 1
                        && ((string?)Read(Script(), "MechanicHintsText"))?.Contains("Raidwides x7") == true,
                        "Brotherhood Heart safe-color risky rectangle plus independent Raidwides");
                    SolvesWithin(center - Vector3.UnitZ * 8, p => p.Z >= center.Z && p.Z <= center.Z + 20
                        && MathF.Abs(p.X - center.X) <= 20, "Heart line-stack goal adaptation");
                    Seek(1.61); Check(Aoes().Length == 0, "Brotherhood Heart ordinary Finish");
                    Release();
                }
                else if (key == "Gwyddrud")
                {
                    load(id, [Header(territory), World(0, [Npc(1), Npc(), Player(), Player(101)], true),
                        World(.1, [Npc(action: 38220, at: .1)]), World(.2, [Npc(21, 38220, .2, rotation: MathF.PI)]),
                        World(.3, [Npc(), Npc(21)]), Effect(.4, 38221), Effect(.5, 38221),
                        World(.6, [Npc(action: 38230, at: .6)]),
                        World(.7, [Npc(21, 38231, .7, center + Vector3.UnitX * 18)]),
                        World(.8, [Npc(), Npc(21)]), World(1, [])]);
                    Seek(.31); Check(Aoes().Length == 2 && dangers() == 1,
                        $"Gwyddrud Voltage ordinary Finish retains two previews but only risky head navigation: views={Aoes().Length} dangers={dangers()}");
                    Seek(.41); Check(Aoes().Length == 1, "Gwyddrud Voltage Effect FIFO");
                    Seek(.51); Check(Aoes().Length == 0, "Gwyddrud Voltage drained");
                    Seek(.71); Check(dangers() == 2, "Gwyddrud circle and independent knockback forbidden cone");
                    SolvesWithin(center + Vector3.UnitX * 8, p => Vector3.Distance(p, center + Vector3.UnitX * 18) > 6,
                        "RoaringBolt raw circle and KB cone");
                    Seek(.81); Check(dangers() == 0, "Gwyddrud actual Finish releases KB and circle");
                    Release();
                }
                else if (key == "VengeanceOfTheViper")
                {
                    load(id, [Header(territory), World(0, [Npc(1), Npc(), Player(), Player(101)], true),
                        World(.1, [Npc(action: 38794, at: .1)]), World(.2, [Npc(21, 38795, .2), Npc(22, 38725, .2)]),
                        World(.3, [Npc(), Npc(21)]), World(.4, [Npc(action: 38720, at: .4)]), World(.5, [Npc()]),
                        World(.6, [Npc(21, 38719, .6)]), World(.7, [Npc(21)]),
                        World(.8, [Npc(action: 38728, at: .8)]), World(.9, [Npc()]), Effect(1, 38729),
                        Effect(1.1, 38726), Effect(1.2, 38726), Effect(1.3, 38726), Effect(1.4, 38726),
                        Effect(1.5, 38726), World(2, [Npc(22)]), World(3, [])]);
                    Seek(.21); Check(Aoes().Length == 4 && dangers() == 6,
                        $"Viper two concentric previews plus two crosses/two rectangles each: views={Aoes().Length} dangers={dangers()}");
                    var pulse = Items(Read(Model(), "ViperPulse")!, "Aoes");
                    Check(pulse.Length == 2 && !(bool)Read(pulse[0], "Danger")! && (bool)Read(pulse[1], "Danger")!,
                        "Viper rotating future first with danger current last");
                    Seek(.71); Check(Items(Read(Model(), "ViperCycle")!, "Aoes").Length == 0
                        && Items(Read(Model(), "ViperStorm")!, "Aoes").Length == 0, "Viper independent stage finishes");
                    Seek(.91); Check(Items(Read(Model(), "ViperSwoop")!, "Aoes").Length == 1, "Viper Swoop ordinary Finish preserves");
                    Seek(1.01); Check(Items(Read(Model(), "ViperSwoop")!, "Aoes").Length == 0, "Viper Swoop watched Effect");
                    Seek(2.01); Check(Aoes().Length == 0 && dangers() == 0, "Viper rotation all five effects without invented timeout");
                    Release();
                }
                else
                {
                    var wuk = center + Vector3.UnitZ * 10;
                    load(id, [Header(territory), World(0, [Npc(1), Npc(), Player(), Player(101),
                        Npc(31, dataId: 0x4630, point: center + Vector3.UnitX * 10),
                        Npc(32, dataId: 0x4631, point: wuk)], true),
                        World(.1, [Npc(30, dataId: 0x4639, point: center + Vector3.UnitX * 3)]),
                        World(.2, [Npc(action: 40572, at: .2, target: 101)]), World(.3, [Npc()]),
                        World(.4, [Npc(action: 40571, at: .4, target: 101)]), World(.5, [Npc()]),
                        World(.6, [Npc(action: 40580, at: .6)]), World(.7, [Npc()]),
                        Icon(.8, 100), Icon(.81, 101), Effect(.9, 40574, 101), Effect(1, 40574),
                        World(1.1, []), World(2, [])]);
                    Seek(.21); Check(Aoes().Length >= 1 && Items(Model(), "SeekerLines").Length == 1, "Ttur actual Flame Created and line stack");
                    Seek(.31); Check(Items(Model(), "SeekerLines").Length == 0, "Ttur line stack Finish");
                    Seek(.41); Check(Match("/dt/tb/").Length == 2 && Items(Snapshot(), "GoalAreas").Length == 1
                        && dangers() >= 2, "Ttur TB foreground background Koana cone Wuk goal plus existing flame");
                    Seek(.51); Check(Match("/dt/tb/").Length == 0, "Ttur TB ordinary Finish");
                    Seek(.71); Check(Aoes().Length == 0, "Ttur Flame FIFO ordinary Finish");
                    Seek(.82); Check(Items(Model(), "Casts").Count(c => (string)Read(Read(c, "Rule")!, "Component")! == "TriceraSnare") == 2,
                        "Ttur real Icon routing creates two target spreads");
                    Seek(.91); Check(Items(Model(), "Casts").Count(c => (string)Read(Read(c, "Rule")!, "Component")! == "TriceraSnare") == 1,
                        "Ttur Effect consumes only matching spread");
                    Seek(1.01); Check(Aoes().Length == 0, "Ttur final icon Effect clears");
                    Release();

                    load(id, [Header(territory), World(0, [Npc(1), Player(), Player(101)], true),
                        World(.1, Enumerable.Range(0, 10).Select(i => Npc((ulong)(40 + i), 40576, .1,
                            point: center + Vector3.UnitX * (i * .1f), total: i == 9 ? 6.5f : 5))),
                        World(.2, [Npc(40)]), World(1, [])]);
                    Seek(.11); Check(Aoes().Length == 9 && dangers() == 9, "Ttur Firestorm actual ten-caster strict time prefix");
                    Seek(.21); Check(Aoes().Length == 8 && dangers() == 8, "Ttur Firestorm grouped Finish retains hidden late caster");
                    Release();

                    if (!strictOrb)
                    {
                        Console.WriteLine("BLOCKED native DT quest batch Tturuhhetso Orb: strict solver reproduction retained; module pending/default disabled/bridge retained");
                        continue;
                    }
                    var orb = center + Vector3.UnitZ * 6;
                    load(id, [Header(territory), World(0, [Npc(1), Player(), Player(101)], true),
                        World(.1, [Npc(33, dataId: 0x463A, point: orb,
                            tethers: [new { Id = 1u, TargetId = 100UL }])]), World(1, [])]);
                    Seek(.11);
                    Check(Match("/dt/orb/").Length == 1 && dangers() == 1
                        && ((string?)Read(Script(), "MechanicHintsText"))?.Contains("建议疾跑") == true,
                        "Ttur Orb source outline forbidden complement and Sprint intent");
                    var area = Items(Snapshot(), "DangerAreas").Single();
                    var geometry = Read(area, "Geometry")!;
                    Check(!(bool)((dynamic)geometry).Contains(orb + Vector3.UnitZ * .5f, 0f)
                        && (bool)((dynamic)geometry).Contains(center, 0f), "Ttur exact orb one-square safe hole");
                    var result = Solve(center);
                    Console.WriteLine($"INFO DT quest batch Orb solver status={Read(result, "Status")} target={Read(result, "TargetPosition")} default-margin=.5");
                    var target = (Vector3?)Read(result, "TargetPosition");
                    Check((bool)Read(result, "IsSuccess")! && !(bool)Read(result, "IsLeastDangerFallback")!
                        && target.HasValue && !(bool)((dynamic)geometry).Contains(target.Value, 0f),
                        $"Ttur real solver must collect orb with source MaxValue window and default margin: {Read(result, "Status")}/{target}");
                    Release();
                }
                Console.WriteLine("PASS native DT quest batch " + key + " custom production outputs solver and replay isolation");
            }
            catch (Exception error)
            {
                failures.Add(new InvalidOperationException("DT quest batch " + key, error));
                Console.WriteLine("FAIL native DT quest batch " + key + ": " + error.Message);
                stop();
            }
        }
        if (failures.Count != 0) throw new AggregateException(failures);
    }
}
