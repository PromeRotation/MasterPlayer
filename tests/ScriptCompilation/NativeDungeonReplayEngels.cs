using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunEngelsReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        RunAllianceStandardReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, engels: true);
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        const string id = "masterplayer.alliance.engels";
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var center = new Vector3(900, 0, 670);
        var transition = new Vector3(900, 0, 697);
        var second = new Vector3(900, 0, 785);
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
        object Script() => Read(manager.Running[id], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object Registry()
        {
            var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
            return Read(plugin, "AoeVisibility")!;
        }
        object[] Lines() => ((IEnumerable)Registry().GetType().GetMethod("GetLines")!.Invoke(Registry(), null)!).Cast<object>().ToArray();
        object[] Views() => previews().Where(p => !((string)Read(p, "Id")!).EndsWith("bozja/arena")
            && !((string)Read(p, "Id")!).Contains("/engels/priority/")).ToArray();
        object[] Markers() => previews().Where(p => ((string)Read(p, "Id")!).Contains("/engels/priority/")).ToArray();
        object Boss(bool combat = true) => Actor(1, 0x2557, center, subKind: 5, combat: combat);
        object Player(ulong actor = 100, Vector3? position = null, bool dead = false)
            => Actor(actor, 0, position ?? center + Vector3.UnitX * (actor == 100 ? 10 : -10), subKind: 4, dead: dead);
        object Npc(uint action = 0, double at = 1, float total = 5)
            => Actor(20, 0x19A, center, subKind: 5,
                cast: action == 0 ? null : Cast(action, total, center, target: 100, startedAt: at));
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(882, at, actors, full, removed,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Map(double at, byte index = 0x0B, uint state = 0x20001) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong actor = 100, ulong target = 101) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = target, MarkerId = 197, Timestamp = Start.AddSeconds(at) },
        });
        string Director(double at, uint command) => JsonSerializer.Serialize(new
        {
            t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action = 18231, ulong target = 0, Vector3? point = null) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, MainTargetId = target, ActionId = action, ActionType = 1,
                TargetPosition = Pose(point ?? center), Timestamp = Start.AddSeconds(at), GlobalSequence = (uint)(at * 100) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                "Engels actual replay routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Engels replay never executes facing target ACR");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Lines().Length == 0
                && Read(Snapshot(), "ArenaBoundary") == null && Items(Snapshot(), "GoalAreas").Length == 0,
                "Engels owner releases all outputs");
        }
        void Solver(Vector3 start)
        {
            const string ns = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            var snapshot = Snapshot();
            dynamic solver = Activator.CreateInstance(assembly.GetType(ns + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(ns + "PlayerState")!,
                [start, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(ns + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(ns + "SolveOptions")!)!;
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!,
                "Engels actual solver enters transition square");
            var path = ((IEnumerable)result.ExecutablePath).Cast<object>().ToArray();
            Check(path.Length > 0, "Engels actual transition route exists");
            var end = (Vector3)Read(path[^1], "Position")!;
            Check(MathF.Abs(end.X - transition.X) < 5 && MathF.Abs(end.Z - transition.Z) < 5,
                "Engels actual solver endpoint in safe square");
            dynamic boundary = Read(snapshot, "ArenaBoundary")!;
            foreach (var point in path)
                Check((bool)boundary.Contains((Vector3)Read(point, "Position")!, 0f), "Engels route remains in source square");
            dynamic map = assembly.GetType(ns + "RasterizedMap")!.GetMethod("Build")!
                .Invoke(null, [snapshot, start, (object)options, runtime.CurrentTime, 6f])!;
            int Cell(Vector3 point)
            {
                dynamic cell = map.WorldToCell(point);
                return (int)cell.Item2 * (int)map.Columns + (int)cell.Item1;
            }
            bool Traverse(Vector3 from, Vector3 to) => (bool)((object)map).GetType().GetMethod("CanTraverse", flags)!
                .Invoke((object)map, [Cell(from), Cell(to)])!;
            Check(Items(snapshot, "DangerAreas").Length == 1 && Items((object)map, "_exitOnlyAreas").Length == 2,
                "Engels single persistent complement produces one core mask and one initial escape footprint");
            Check(Traverse(new(894, 0, 670), new(896, 0, 670)),
                "Engels complement permits crossing left former split seam");
            Check(Traverse(new(906, 0, 670), new(904, 0, 670)),
                "Engels complement permits crossing right former split seam");
            Check(!Traverse(transition, new(900, 0, 680)),
                "Engels complement prevents reentry after safe exit");
        }
        load(id, [Header(882), World(0, [Boss(), Player(), Player(101), Npc()], true),
            World(1, [Npc(18245)]), World(2, [Npc()]), Map(3, state: 0x10001),
            Map(4), World(5, [Npc(18245, at: 5)]), Map(6), World(7, [])]);
        Seek(1.1);
        Check(Views().Length == 1 && (bool)Read(Views()[0], "Safe")! && dangers() == 1
            && Items(Snapshot(), "GoalAreas").Length == 0, "Engels safe square display independent from single exact persistent complement");
        var view = Read(Views()[0], "Geometry")!;
        Check((Vector3)Read(view, "Position")! == transition && (float)Read(view, "Width")! == 10
            && (float)Read(view, "Length")! == 10, "Engels actual fixed square dimensions");
        var visible = ((IEnumerable)Model().GetType().GetMethod("Visible", flags)!.Invoke(Model(), [null])!).Cast<object>().Single();
        Check((DateTime)Read(Read(visible, "Cast")!, "Activation")! == default, "Engels actual raw default clock preserved");
        foreach (var start in new[] { center, center - Vector3.UnitX * 20, center + Vector3.UnitX * 20 }) Solver(start);
        Seek(3.1); Check(Views().Length == 1 && dangers() == 1, "Engels Finish and unrelated Map retain transition");
        Seek(4.1); Check(Views().Length == 0 && dangers() == 0 && (Vector3)Read(Model(), "Center")! == second,
            "Engels exact Map moves center clears safe display and dangerous complement");
        Seek(5.1); Check(Views().Length == 1 && (Vector3)Read(Read(Views()[0], "Geometry")!, "Position")! == transition,
            "Engels later Start after Map still uses fixed old spot");
        Seek(6.1); Check(Views().Length == 0 && dangers() == 0, "Engels repeated correct Map clears");
        Seek(1.1); Check(dangers() == 1 && (Vector3)Read(Model(), "Center")! == center, "Engels reverse Seek restores original arena");
        manager.SetMechanismEnabled(id, "昂格士", false); Seek(1.2);
        Check(previews().Length == 0 && dangers() == 0, "Engels mechanism off releases transition");
        manager.SetMechanismEnabled(id, "昂格士", true); Seek(1.1);
        Check(dangers() == 1, "Engels mechanism reverse Seek restores transition");
        Release();
        Console.WriteLine("PASS native Engels actual default-clock transition exact complement solver Map-only repeat fixed spot switch reverse Seek owner");

        load(id, [Header(882), World(0, [Boss(false), Player(), Player(101), Npc(18230, at: 0)], true),
            Icon(.1), World(1, [Boss()]), World(2, [])]);
        Seek(1.1);
        Check(Items(Model(), "ArtChasers").Length == 0 && Views().Length == 1 && dangers() == 1,
            "Engels cold ordinary circle survives absent Icon history");
        Release();
        Console.WriteLine("PASS native Engels actual cold no historical Icon independent ordinary first circle");

        load(id, [Header(882), World(0, [Boss(), Player(), Player(101), Npc()], true),
            Icon(.5), World(1, [Npc(18230, total: .01f)]), World(2, [Npc()]),
            Effect(3, 18230), Effect(4), Effect(5), Effect(6), World(7, [])]);
        Seek(1.01);
        Check(Views().Length == 2 && dangers() == 2 && Lines().Length == 1
            && (int)Read(Items(Model(), "ArtChasers").Single(), "Remaining")! == 4
            && (ulong)Read(Model(), "ArtChaseTargetsMask")! == 2, "Engels actual two independent R6 displays chase mask four remaining");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 18230 }),
            "Engels exact native NPC suppression");
        Seek(2.1);
        Check(Views().Length == 1 && dangers() == 1 && Lines().Length == 1, "Engels watched Finish consumes only ordinary circle");
        var zone = Items(Snapshot(), "DangerAreas").Single();
        var geometry = Read(zone, "Geometry")!;
        var predicted = (Vector3)Items(Model(), "ArtChasers").Single().GetType().GetMethod("Predicted", flags)!
            .Invoke(Items(Model(), "ArtChasers").Single(), null)!;
        Check((float)Read(geometry, "Radius")! == 11.5f && (Vector3)Read(geometry, "Position")! == predicted - Vector3.UnitZ * 6,
            "Engels actual own chase forbidden radius11.5 back6");
        Seek(3.1);
        var chaser = Items(Model(), "ArtChasers").Single();
        Check((int)Read(chaser, "Remaining")! == 3 && (DateTime)Read(chaser, "Activation")! == Start.AddSeconds(4),
            "Engels first Effect exact interval1d part of four total");
        Seek(6.1);
        Check(Views().Length == 0 && dangers() == 0 && Lines().Length == 0 && Items(Model(), "ArtChaseTargets").Length == 0,
            "Engels fourth actual Effect clears chase");
        Seek(2.1); Check(Lines().Length == 1, "Engels four-hit chase reconstructed on reverse Seek");
        Release();
        Console.WriteLine("PASS native Engels actual four Effects first simple Finish distinct R6 raw clock own11.5 back6 mask reverse Seek");

        load(id, [Header(882), World(0, [Boss(), Player(), Player(101, center + Vector3.UnitX * 50), Npc()], true),
            Icon(.5, 101, 101), World(1, [Npc(18230)]),
            World(2, [Actor(21, 0x19A, center, subKind: 5, cast: Cast(18260, 10, center, target: 101, startedAt: 2))]),
            World(3, [Player(101, dead: true)]), Effect(4), World(5, [])]);
        Seek(1.1);
        Check(Markers().Length == 1 && (Vector4?)Read(Markers()[0], "Color") == new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1)
            && (Vector3)Read(Read(Markers()[0], "Geometry")!, "Position")! == center + Vector3.UnitX * 30,
            "Engels original Interesting marker clamps to square wall");
        Seek(2.1);
        Check(Markers().Length == 1 && (Vector4?)Read(Markers()[0], "Color") == new Vector4(1, 0, 0, 1),
            "Engels spread Danger wins over original chase Interesting without duplicate marker");
        Seek(3.1); Check(Markers().Length == 0 && Items(Model(), "ArtChasers").Length == 1,
            "Engels initial dead target retained before first hit but marker hidden");
        Seek(4.1); Check(Items(Model(), "ArtChasers").Length == 0,
            "Engels after first hit dead target removed by four-cast threshold");
        Release();
        Console.WriteLine("PASS native Engels actual priority square clamp red spread overrides grey chase dead first-hit Update replay isolation");

        load(id, [Header(882), World(0, [Boss(), Player(), Player(101), Npc()], true),
            Icon(.5), World(1, [Npc(18230)]), Map(2), World(3, [Npc(18245, at: 3)]),
            Director(4, 0x40000005), World(4.1, []), Director(5, 0x40000011),
            World(5.1, []), World(6, [], removed: [1]), World(7, [Boss()]), World(8, [])]);
        Seek(3.1);
        Check((Vector3)Read(Model(), "Center")! == second && Items(Model(), "ArtChasers").Length == 1
            && Views().Any(p => (bool)Read(p, "Safe")!), "Engels prewipe has changed arena transition and chase history");
        Seek(4.2);
        Check(!(bool)Read(Model(), "Active")! && (int)Read(Model(), "ArtChaseCount")! == 0
            && Items(Model(), "ArtChasers").Length == 0 && Items(Model(), "Casts").Length == 0
            && (ulong)Read(Model(), "ArtChaseTargetsMask")! == 0 && previews().Length == 0 && dangers() == 0,
            "Engels Director clears transition raw history chase masks lines and outputs");
        Seek(5.2); Check(!(bool)Read(Model(), "Active")!, "Engels unlock preserves retired primary");
        Seek(7.1);
        Check((bool)Read(Model(), "Active")! && (Vector3)Read(Model(), "Center")! == center
            && Items(Model(), "ArtChasers").Length == 0 && Items(Model(), "Casts").Length == 1,
            "Engels fresh primary resets center no Icon history and bootstraps only current transition cast");
        Release();
        Console.WriteLine("PASS native Engels actual Director retires primary clears changed arena history unlock and fresh Load cold cast");

        load(id, [Header(882), World(0, [Boss(), Player(), Player(101), Npc()], true),
            World(1, [Npc(18245)]), World(2, [])]);
        Seek(1.1);
        var registry = Registry();
        var circle = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.CircleTemplate")!, [2f])!;
        var binding = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.StaticTransform")!, [center, 0f])!;
        var handle = ((object)runtime.Registry).GetType().GetMethod("AddPersistentDanger")!
            .Invoke((object)runtime.Registry, [circle, binding])!;
        registry.GetType().GetMethod("AddPreview")!.Invoke(registry, ["engels-other/shape",
            Read(Views().Single(), "Geometry"), false, 0f, "engels-other", "other", false, 1f, false, null, null]);
        registry.GetType().GetMethod("AddLine")!.Invoke(registry,
            ["engels-other/line", center, center + Vector3.UnitX, false, "engels-other", "other"]);
        manager.SetScriptEnabled(id, false);
        Check(dangers() == 1 && previews().Length == 1 && Lines().Length == 1
            && (string)Read(previews().Single(), "Id")! == "engels-other/shape"
            && (string)Read(Lines().Single(), "Id")! == "engels-other/line",
            "Engels owner teardown preserves unrelated persistent navigation shape and line");
        registry.GetType().GetMethod("RemovePreviews")!.Invoke(registry, ["engels-other/"]);
        ((object)runtime.Registry).GetType().GetMethod("Remove")!.Invoke((object)runtime.Registry, [handle]);
        Check(dangers() == 0 && previews().Length == 0 && Lines().Length == 0,
            "Engels unrelated owner releases its own independent outputs");
        stop(); manager.SetScriptEnabled(id, true);
        Console.WriteLine("PASS native Engels actual independent owner persistent navigation preview line survive native teardown");
    }
}
