using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMustadioReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.mustadio";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var center = new Vector3(600, 0, 290);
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
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        string PreviewId(object p) => (string)Read(p, "Id")!;
        object[] Aoes() => previews().Where(p => !PreviewId(p).EndsWith("bozja/arena") && !PreviewId(p).Contains("/mustadio/")).ToArray();
        object[] Priorities() => previews().Where(p => PreviewId(p).Contains("/mustadio/priority/")).ToArray();
        object Boss(bool combat = true, bool dead = false, bool hp0 = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(1, 0x25B7, center, subKind: 5, combat: combat, dead: dead))!;
            if (hp0) node["Hp"] = 0;
            return node;
        }
        object Player(ulong id = 100, bool dead = false, Vector3? point = null)
            => Actor(id, 0, point ?? center + Vector3.UnitX * (id == 100 ? 12 : 16), subKind: 4, dead: dead);
        object Helper(uint action = 0, double at = 0, ulong id = 20, ulong target = 100, Vector3? point = null)
            => Actor(id, 0x233C, point ?? center, subKind: 5, rotation: .47f,
                cast: action == 0 ? null : Cast(action, 5, center, .47f, target, at));
        object Voidzone(byte state = 0)
        {
            var node = JsonSerializer.SerializeToNode(Actor(50, 0x1EAA60, center + new Vector3(.137f, 0, .193f),
                rotation: 1.37f, dead: true, targetable: false, eventState: state))!;
            node["Kind"] = 7; node["SubKind"] = 0;
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(826, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Director(double at, uint command) => JsonSerializer.Serialize(new { t = at, kind = "DirectorUpdate",
            type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent", data = new { Command = command, Timestamp = Start.AddSeconds(at) } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Mustadio real routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Mustadio replay facing target ACR never executes");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0 && Items(Snapshot(), "HardObstacles").Length == 0,
                "Mustadio owner releases all outputs");
        }
        void Solver(Vector3 origin)
        {
            var snapshot = Snapshot();
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [origin, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "Mustadio real solver safe route");
            var end = origin;
            foreach (var step in (IEnumerable)result.ExecutablePath) end = (Vector3)Read(step, "Position")!;
            Check((bool)((dynamic)Read(snapshot, "ArenaBoundary")!).Contains(end, 0f)
                && Items(snapshot, "DangerAreas").All(a => !(bool)((dynamic)Read(a, "Geometry")!).Contains(end, 0f))
                && Items(snapshot, "HardObstacles").All(a => !(bool)((dynamic)Read(a, "Geometry")!).Contains(end, 0f)),
                "Mustadio real solver endpoint inside rotated square and outside danger obstacle");
        }
        foreach (var action in new uint[] { 14139, 14137, 14143, 14142, 14145, 14144, 14147 })
        {
            var shape = action is 14143 or 14142 or 14145 or 14144 or 14147;
            load(ID, [Header(826), World(0, [Boss(false), Player(), Player(101), Helper(action, target: 101)], true),
                World(1, [Boss()]), World(2, []), World(7, [Helper()]),
                World(8, [Helper(action, 8, target: 101)]), World(9, []), World(10, [Helper()]), World(11, [])]);
            Seek(.2);
            Check(Aoes().Length == 0 && previews().Length == 2
                && previews().Count(p => PreviewId(p).EndsWith("bozja/mustadio/enemy")) == 1
                && previews().Count(p => PreviewId(p).EndsWith("bozja/arena")) == 1 && Read(Snapshot(), "ArenaBoundary") == null,
                "Mustadio precombat arena and enemy display without navigation");
            Seek(2.1);
            Check(Aoes().Length == (shape ? 1 : 0) && Read(Snapshot(), "ArenaBoundary") != null, "Mustadio cold current cast shape family");
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)action }),
                "Mustadio matched NPC suppression");
            Check(Items(Script(), "PredictedDamage").Length == (action is 14139 or 14137 ? 1 : 0), "Mustadio diagnostic only source raidwide tankbuster");
            if (action == 14147)
                Check(Priorities().Length == 1 && (Vector4?)Read(Priorities()[0], "Color") == new Vector4(1, 0, 0, 1)
                    && (float)Read(Read(Priorities()[0], "Geometry")!, "Radius")! == .5f, "Mustadio Danger red R.5 point shared radar world adaptation");
            if (shape) Solver(center + Vector3.UnitX * 12);
            manager.SetMechanismEnabled(ID, "机工士姆斯塔迪奥", false); Seek(2.2);
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null, "Mustadio switch releases outputs");
            manager.SetMechanismEnabled(ID, "机工士姆斯塔迪奥", true); Seek(2.1);
            Seek(7.1); Check(Aoes().Length == 0 && dangers() == 0 && Priorities().Length == 0, "Mustadio ordinary watched Finish");
            Seek(9.1); Check(Aoes().Length == (shape ? 1 : 0), "Mustadio hot fresh cast");
            Seek(10.1); Check(Aoes().Length == 0 && dangers() == 0, "Mustadio hot Finish");
            Seek(2.1); Check(Aoes().Length == (shape ? 1 : 0), "Mustadio inverse Seek reconstructs source state");
            Release();
            Console.WriteLine("PASS native Mustadio actual cold hot standard Finish suppression solver switch owner Seek " + action);
        }
        load(ID, [Header(826), World(0, [Boss(), Player(), Voidzone()], true),
            World(1, [Voidzone(7)]), World(2, [Voidzone(8)]), World(3, [], removed: [50]), World(4, [])]);
        Seek(.2);
        Check(Aoes().Length == 1 && dangers() == 0 && Items(Snapshot(), "HardObstacles").Length == 1
            && (Vector3)Read(Read(Aoes()[0], "Geometry")!, "Position")! == center + new Vector3(.137f, 0, .193f),
            "Mustadio raw Dead untargetable EventObj LegShot visual obstacle");
        Solver(center + Vector3.UnitX * 12);
        Seek(1.1); Check(Aoes().Length == 0 && Items(Snapshot(), "HardObstacles").Length == 0, "Mustadio EventState7 filters");
        Seek(2.1); Check(Aoes().Length == 1 && Items(Snapshot(), "HardObstacles").Length == 1, "Mustadio EventState8 reappears");
        Seek(3.1); Check(Aoes().Length == 0 && Items(Snapshot(), "HardObstacles").Length == 0, "Mustadio Destroy removes original");
        Seek(.2); Check(Aoes().Length == 1, "Mustadio voidzone inverse Seek");
        Release();
        Console.WriteLine("PASS native Mustadio actual raw EventObj LegShot obstacle solver EventState Destroy inverse Seek");

        load(ID, [Header(826), World(0, [Boss(), Player(), Player(101), Helper(14147, target: 101), Helper(14147, id: 21, target: 101)], true),
            World(1, [Player(101, dead: true)]), World(2, [Player(101)]), World(3, [Helper()]), World(4, [Helper(id: 21)]), World(5, [])]);
        Seek(.2); Check(Aoes().Length == 2 && Priorities().Length == 1, "Mustadio duplicate original target two circles one priority");
        Seek(1.1); Check(Aoes().Length == 0 && Priorities().Length == 0 && Items(Model(), "Casts").Length == 2, "Mustadio death hides no raw consumption");
        Seek(2.1); Check(Aoes().Length == 2 && Priorities().Length == 1, "Mustadio revive restores original");
        Seek(3.1); Check(Aoes().Length == 1 && Priorities().Length == 1, "Mustadio first Finish preserves duplicate");
        Seek(4.1); Check(Aoes().Length == 0 && Priorities().Length == 0, "Mustadio next Finish consumes remaining");
        Release();
        Console.WriteLine("PASS native Mustadio actual duplicate Spread dead revive first target Finish priority");

        load(ID, [Header(826), World(0, [Boss(), Player(), Voidzone()], true), Director(1, 0x40000005),
            Director(1.5, 0x40000011), World(2, []), World(3, [], removed: [1]), World(4, [Boss()]),
            World(5, [Boss(hp0: true)]), World(6, [])]);
        Seek(.2); Check(Aoes().Length == 1, "Mustadio lifecycle starts");
        Seek(2.1); Check(Aoes().Length == 0 && !(bool)Read(Model(), "Active")! && Read(Model(), "lightFire") == null,
            "Mustadio Director unload clears lazy reference, no retired resurrection");
        Seek(4.1); Check(Aoes().Length == 1 && (bool)Read(Model(), "Active")!, "Mustadio fresh Primary current EventObj rebuilt");
        Seek(5.1); Check(Aoes().Length == 0 && (bool)Read(Model(), "Completed")! && Read(Model(), "lightFire") == null,
            "Mustadio default HP0 completes and releases lazy reference");
        Release();
        Console.WriteLine("PASS native Mustadio actual Director fresh Load HP0 completion private lazy release");
    }
}
