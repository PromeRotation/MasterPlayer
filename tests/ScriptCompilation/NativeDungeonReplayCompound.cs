using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunCompoundReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.compound2p";
        const string NAME = "融合的人偶群";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = plugin.GetType().GetProperty("AoeVisibility", FLAGS)!.GetValue(plugin)!;
        var center = new Vector3(200, 0, -700);
        var point = center + Vector3.UnitX * 20;
        object? Read(object obj, string name)
        {
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                if (type.GetProperty(name, FLAGS) is { } property) return property.GetValue(obj);
                if (type.GetField(name, FLAGS) is { } field) return field.GetValue(obj);
            }
            throw new MissingMemberException(obj.GetType().Name, name);
        }
        object[] Items(object obj, string name) => ((IEnumerable)Read(obj, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Transfers() => Read(Model(), "CompoundTransfers")!;
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        string PreviewId(object obj) => (string)Read(obj, "Id")!;
        object[] Aoes() => previews().Where(p => !PreviewId(p).EndsWith("bozja/arena")
            && !PreviewId(p).Contains("/compound/")).ToArray();
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        object[] Markers(string kind) => (kind == "knockback" ? Lines() : previews()).Where(p => PreviewId(p).Contains("/compound/" + kind)).ToArray();
        object Boss(bool combat = true, bool dead = false) => Actor(1, 0x2EC4, center, subKind: 5, combat: combat, dead: dead);
        object P2(bool targetable = true, bool dead = false, ulong id = 30)
            => Actor(id, 0x2EC6, center, subKind: 5, targetable: targetable, dead: dead);
        object Player(ulong id = 100, Vector3? position = null, bool dead = false)
            => Actor(id, 0, position ?? point + Vector3.UnitZ * (id == 100 ? 0 : 10), subKind: 4, dead: dead);
        object Helper(ulong id = 20, uint action = 0, double at = 1, Vector3? location = null, ulong target = 100)
            => Actor(id, 0x233C, location ?? point, subKind: 5,
                cast: action == 0 ? null : Cast(action, 5.2f, location ?? point, .47f, target, at));
        object Tower(ulong id = 40, Vector3? position = null) => Actor(id, 0x1EB06D, position ?? point, subKind: 5);
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(917, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Event(double at, string kind, string type, object data) => JsonSerializer.Serialize(new { t = at, kind, type, data });
        string Icon(double at, uint icon, ulong actor = 100, ulong target = 101) => Event(at, "TargetIcon",
            "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            new { SourceId = actor, TargetId = target, MarkerId = icon, Timestamp = Start.AddSeconds(at) });
        string Tether(double at, uint tether = 116, ulong actor = 31, ulong target = 32) => Event(at, "Tether",
            "PromeRotation.LogSystem.LogSystemTetherEvent",
            new { SourceId = actor, TargetId = target, TetherId = tether, Timestamp = Start.AddSeconds(at) });
        string Effect(double at, uint action, ulong actor = 20) => Event(at, "ActionEffect",
            "MasterPlayer.Scripting.NativeActionEffectEvent",
            new { SourceId = actor, ActionId = action, ActionType = 1, MainTargetId = 999UL, Timestamp = Start.AddSeconds(at), GlobalSequence = (uint)(at * 1000) });
        string Director(double at, uint command = 0x40000005) => Event(at, "DirectorUpdate", "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            new { Command = command, Timestamp = Start.AddSeconds(at) });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Compound actual replay routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Compound replay facing target ACR never executed");
            stop();
            Check(previews().Length == 0 && Lines().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0, "Compound owner releases every output");
        }
        void Solve(Vector3 start)
        {
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            var snapshot = Snapshot();
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [start, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("ArenaSafetyMargin")!.SetValue(options, 0f);
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "Compound real solver obtains safe route");
            var end = start;
            foreach (var step in (IEnumerable)result.ExecutablePath)
                end = (Vector3)Read(step, "Position")!;
            Check((bool)((dynamic)Read(snapshot, "ArenaBoundary")!).Contains(end, 0f), "Compound solver endpoint inside arena");
            foreach (var area in Items(snapshot, "DangerAreas"))
                Check(!(bool)((dynamic)Read(area, "Geometry")!).Contains(end, 0f), "Compound solver endpoint clear of published danger");
        }

        foreach (var (action, phaseOne) in new[] { (20920u, false), (20915u, false), (20916u, false), (20919u, false),
            (20918u, false), (20914u, false), (20912u, true), (21535u, true), (21536u, true), (21537u, true),
            (20906u, true), (20911u, true), (20910u, true), (20909u, true) })
        {
            load(ID, [Header(917), World(0, [Boss(false), Player(), Player(101), Helper(action: action, at: 0),
                    .. phaseOne ? new[] { P2() } : []], true),
                World(1, [Boss()]), World(2, []), World(7, [Helper()]), World(8, [])]);
            Seek(.3); Check(Aoes().Length == 0 && Markers("enemy").Length == 1, "Compound precombat primary arena only");
            Seek(2.1);
            Check((int)Read(Model(), "AlliancePhase")! == (phaseOne ? 1 : 0), "Compound actual correct phase");
            Check(Aoes().Length == (action is 20920 or 20912 ? 0 : 1), "Compound actual cold standard output " + action);
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)action }),
                "Compound NPC-only generic suppression");
            if (action is 20918 or 20910)
                Check(Read(Script(), "PredictedDamageText") == null, "Compound cast spread source predicts no damage");
            Seek(7.1); Check(Aoes().Length == 0 && dangers() == 0, "Compound actual watched Finish clears");
            Release();
            Console.WriteLine("PASS native Compound actual standard cold raw watched Finish suppression " + action);
        }

        var edge = center + Vector3.UnitX * 27;
        load(ID, [Header(917), World(0, [Boss(), Player(position: edge), Player(101), Helper(), P2(false)], true),
            World(1, []), Effect(2, 21461), World(3, [P2()]), World(4, []), World(5, [Boss(dead: true)]),
            World(6, [], removed: [1]), World(7, [P2(dead: true)]), World(8, [])]);
        Seek(1.1);
        Check(Markers("knockback").Length == 1 && dangers() == 1
            && Read(Items(Snapshot(), "DangerAreas").Single(), "Geometry")!.GetType().Name == "CompoundKnockbackGeometry",
            $"Compound actual phase knockback line and exact constraint: lines={Markers("knockback").Length} dangers={dangers()} shapes={string.Join(",", Items(Snapshot(), "DangerAreas").Select(a => Read(a, "Geometry")!.GetType().Name))}");
        Solve(edge);
        Seek(2.1); Check(Markers("knockback").Length == 0 && dangers() == 0, "Compound phase real Effect removes");
        Seek(4.1); Check((int)Read(Model(), "AlliancePhase")! == 1 && Markers("enemy").Length == 1, "Compound late cached P2 transition enemy switch");
        Seek(6.1); Check((bool)Read(Model(), "Active")!, "Compound primary destroyed P2 alive remains active");
        Seek(7.1); Check(!(bool)Read(Model(), "Active")! && previews().Length == 0, "Compound both phases exact completion");
        Release();
        Console.WriteLine("PASS native Compound actual phase radial solver exact constraint late cache and completion");

        var sourcePoint = center - Vector3.UnitX * 20;
        load(ID, [Header(917), World(0, [Boss(), Player(position: center), Player(101), Helper(), P2(),
                Helper(31, location: sourcePoint), Helper(32, location: point)], true), World(.1, []),
            World(1, [Helper(action: 20888, location: point)]), Tether(1.1), World(1.2, []),
            World(2, [Helper()]), World(3, [Helper(action: 20901, at: 3, location: point)]),
            World(4, [Helper()]), World(5, [Helper(action: 21531, at: 5)]), World(6, [Helper()]), World(7, [])]);
        Seek(1.3); Check(Aoes().Length == 1 && Items(Transfers(), "Blades").Length == 1, "Compound actual blade transfer moves from tether snapshot");
        Seek(2.1); Check(Aoes().Length == 0, "Compound blade watched Finish clears visible queue");
        Seek(3.1); Check(Aoes().Length == 1 && (int)Read(Transfers(), "MovedLasers")! == 1, "Compound independent R011 tether survived blade consumption");
        Seek(4.1); Check(Aoes().Length == 1, "Compound R011 visual Finish retains output");
        Seek(6.1); Check(Aoes().Length == 0, "Compound R011 helper real Finish clears");
        Seek(1.3); Check(Aoes().Length == 1, "Compound inverse Seek reconstructs transfer");
        Release();
        Console.WriteLine("PASS native Compound actual independent transfer queues hidden promotion Finish and inverse Seek");

        load(ID, [Header(917), World(0, [Boss(), Player(position: center), Player(101), Helper(), P2(),
                Helper(31, location: sourcePoint), Helper(32, location: point)], true), World(.1, []),
            World(1, [Tower()]), Tether(1.1), World(1.2, []), Effect(3, 20903), World(4, [])]);
        Seek(1.3);
        var tower = Aoes().Single();
        Check((Vector3)Read(Read(tower, "Geometry")!, "Position")! == sourcePoint && (bool)Read(tower, "OutlineOnly")!,
            "Compound tower display uses moved position and safe outline");
        Check(dangers() == 1 && (float?)Read(tower, "StrokeThickness") == 2, "Compound tower exact complement and width2");
        var styleMethod = tower.GetType().GetMethod("Style", FLAGS)!;
        var style = styleMethod.Invoke(tower, [Activator.CreateInstance(styleMethod.GetParameters()[0].ParameterType)])!;
        Check((float)Read(style, "StrokeThickness")! == 2 && (Vector4?)Read(style, "FillColor") == Vector4.Zero,
            "Compound common radar/world tower style uses width2 and no fill");
        var danger = Read(Items(Snapshot(), "DangerAreas").Single(), "Geometry")!;
        Check(!(bool)((dynamic)danger).Contains(point, 0f) && (bool)((dynamic)danger).Contains(sourcePoint, 0f),
            "Compound source cached AI center differs from moved display");
        Solve(center);
        Seek(3.1); Check(Aoes().Length == 0 && dangers() == 0, "Compound actual tower Effect clears");
        Release();
        Console.WriteLine("PASS native Compound actual tower moved display cached AI center real solver and Effect");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper(), P2()], true), World(.1, []),
            World(1, [Helper(action: 20891)]), Effect(2, 20891), Effect(3, 20892), Effect(4, 20893), World(5, [])]);
        Seek(1.1); Check(Markers("knockback").Length == 3 && Aoes().Length == 1, "Compound triple sequential KB and stack outline");
        Seek(2.1); Check(Markers("knockback").Length == 2, "Compound first Effect leaves two KB");
        Seek(3.1); Check(Markers("knockback").Length == 1, "Compound second Effect leaves last12");
        Seek(4.1); Check(Markers("knockback").Length == 0 && Aoes().Length == 0 && dangers() == 0, "Compound third Effect removes stack and KB");
        Release();
        Console.WriteLine("PASS native Compound actual ThreePartsDisdain stack and three Effect sequential knockbacks");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper(), P2()], true), World(.1, []),
            Icon(1, 79, 101, 100), Icon(1.1, 80), Icon(1.2, 81), Icon(1.3, 82, 101, 999),
            Effect(2, 20896), Effect(3, 20895), World(4, [Player(101, dead: true)]), World(5, [])]);
        Seek(1.4);
        Check(Aoes().Length == 4 && Markers("priority").Length == 1 && Read(Script(), "PredictedDamageText") != null,
            "Compound two icon families actual display priorities and tankbuster diagnostics");
        Check((Vector4?)Read(Markers("priority").Single(), "Color") == new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1),
            "Compound exact MP Interesting point color");
        Seek(2.1); Check(Aoes().Length == 3, "Compound rect FIFO independent of circle");
        Seek(3.1); Check(Aoes().Length == 2, "Compound circle FIFO independent of rect");
        Seek(4.1); Check(Aoes().Length == 1 && Markers("priority").Length == 0, "Compound dead original icon target cleanup");
        manager.SetMechanismEnabled(ID, NAME, false); Seek(4.2);
        Check(previews().Length == 0 && dangers() == 0, "Compound mechanism switch clears every output");
        manager.SetMechanismEnabled(ID, NAME, true); Seek(1.4);
        Check(Aoes().Length == 4, "Compound mechanism switch and Seek restore reconstructed outputs");
        Release();
        Console.WriteLine("PASS native Compound actual four Icons ignore targetID independent FIFO Dead priority switch");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper(), P2()], true), World(.1, []),
            Icon(1, 79), Director(2), Director(2.5, 0x40000011), World(3, []), World(4, [], removed: [1]),
            World(5, [Boss()]), World(6, []), Icon(7, 80), World(8, [])]);
        Seek(1.1); Check(Aoes().Length == 1, "Compound live icon before Director");
        Seek(3.1); Check(Aoes().Length == 0 && dangers() == 0, "Compound Director retires primary model outputs");
        Seek(6.1); Check((bool)Read(Model(), "Active")! && (int)Read(Model(), "AlliancePhase")! == 1
            && Aoes().Length == 0, "Compound fresh Load active P1 does not recover old Icon");
        Seek(7.1); Check(Aoes().Length == 1, "Compound fresh Load accepts new Icon");
        Release();
        Console.WriteLine("PASS native Compound actual Director fresh Load cold history replay execution isolation");

        load(ID, [Header(917), World(0, [Boss(), Player(), Player(101), Helper(), P2()], true), World(.1, []),
            Icon(1, 79), World(2, [])]);
        Seek(1.1);
        var circle = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.CircleTemplate")!, [2f])!;
        var binding = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.StaticTransform")!, [point, 0f])!;
        var handle = ((object)runtime.Registry).GetType().GetMethod("AddPersistentDanger")!.Invoke((object)runtime.Registry, [circle, binding])!;
        visibility.GetType().GetMethod("AddPreview")!.Invoke(visibility,
            ["compound-other/shape", Read(Aoes().Single(), "Geometry"), false, 0f, "compound-other", "other", false, 1f, false, null, null]);
        manager.SetScriptEnabled(ID, false);
        Check(dangers() == 1 && previews().Length == 1 && PreviewId(previews().Single()) == "compound-other/shape"
            && Lines().Length == 0, "Compound teardown preserves unrelated owner navigation and preview");
        visibility.GetType().GetMethod("RemovePreviews")!.Invoke(visibility, ["compound-other/"]);
        ((object)runtime.Registry).GetType().GetMethod("Remove")!.Invoke((object)runtime.Registry, [handle]);
        Check(dangers() == 0 && previews().Length == 0, "Compound unrelated owner independently releases outputs");
        stop();
        Console.WriteLine("PASS native Compound actual independent owner disable teardown");
    }
}
