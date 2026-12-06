using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunThunderGodReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.thundergod";
        const string AGRIAS = "masterplayer.alliance.agrias";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var center = new Vector3(-600, 0, -600);
        var platform = center + Vector3.UnitX * 25;
        object? Read(object obj, string name)
        {
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                if (type.GetProperty(name, FLAGS) is { } p) return p.GetValue(obj);
                if (type.GetField(name, FLAGS) is { } f) return f.GetValue(obj);
            }
            throw new MissingMemberException(obj.GetType().Name, name);
        }
        object[] Items(object obj, string name) => ((IEnumerable)Read(obj, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        string Key(object p) => (string)Read(p, "Id")!;
        object[] Aoes() => previews().Where(p => Key(p).StartsWith("MasterPlayer_Script_masterplayeralliancethundergod_")
            && !Key(p).EndsWith("bozja/arena") && !Key(p).Contains("/thundergod/enemy/")).ToArray();
        object[] Enemies() => previews().Where(p => Key(p).Contains("/thundergod/enemy/")).ToArray();
        object Boss(bool combat = true, bool hp0 = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(1, 0x25D7, center, subKind: 5, combat: combat))!;
            if (hp0) node["Hp"] = 0;
            return node;
        }
        object Player() => Actor(100, 0, platform, subKind: 4);
        object Helper(uint action = 0, double at = 0, ulong id = 20, Vector3? point = null)
            => Actor(id, 0x233C, point ?? platform, subKind: 5, rotation: 1.7f,
                cast: action == 0 ? null : Cast(action, 5, point ?? platform, 1.7f, 100, at));
        object Knight(ulong id, bool dead = false, bool targetable = true, Vector3? point = null)
            => Actor(id, 0x25D8, point ?? platform, subKind: 5, dead: dead, targetable: targetable);
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(826, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }]);
        string Director(double at, uint command) => JsonSerializer.Serialize(new { t = at, kind = "DirectorUpdate",
            type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent", data = new { Command = command, Timestamp = Start.AddSeconds(at) } });
        string Effect(double at) => JsonSerializer.Serialize(new { t = at, kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionId = 14182u, ActionType = (byte)1, Timestamp = Start.AddSeconds(at), GlobalSequence = (uint)(at * 1000) } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "ThunderGod real routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "ThunderGod replay facing target ACR never executes");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0 && Items(Snapshot(), "HardObstacles").Length == 0,
                "ThunderGod all owner outputs released");
        }
        void Boundary()
        {
            dynamic arena = Read(Snapshot(), "ArenaBoundary")!;
            Check(!(bool)arena.Contains(center, 0f) && (bool)arena.Contains(platform, 0f),
                "ThunderGod actual central hole and east platform");
            Check(Items((object)arena, "FillPolygons").Length == 196
                && ((IEnumerable)((object)arena).GetType().GetMethod("GetContours")!.Invoke((object)arena, [64])!).Cast<object>().Count() == 2,
                "ThunderGod actual original two contours 196 triangles");
            var world = assembly.GetType("MasterPlayer.Radar.HostDrawingGeometry")!.GetMethod("Convert")!.Invoke(null, [(object)arena])!;
            Check(Items(world, "FillPolygons").Length == 196, "ThunderGod world adapter retains central hole triangles");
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
            ((object)options).GetType().GetProperty("GridResolution")!.SetValue(options, .25f);
            ((object)options).GetType().GetProperty("ArenaSafetyMargin")!.SetValue(options, 0f);
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "ThunderGod real solver safe route");
            dynamic arena = Read(snapshot, "ArenaBoundary")!;
            var end = origin;
            foreach (var step in (IEnumerable)result.ExecutablePath)
            {
                var next = (Vector3)Read(step, "Position")!;
                var delta = next - end;
                var length = delta.Length();
                Check((bool)arena.Contains(next, 0f), "ThunderGod solver vertices inside original arena");
                if (length > 0)
                    Check((float)((object)arena).GetType().GetMethod("Raycast", FLAGS)!.Invoke((object)arena, [end, delta / length])! >= length,
                        "ThunderGod solver segment never crosses central hole");
                end = next;
            }
            Check(Items(snapshot, "DangerAreas").All(a => !(bool)((dynamic)Read(a, "Geometry")!).Contains(end, 0f)),
                "ThunderGod solver endpoint outside current stage");
        }
        load(ID, [Header(826), World(0, [Boss(false), Player(), Helper(14182)], true), World(1, [Boss()]),
            Effect(2), World(20, []), World(21, [Helper()]), World(22, [Helper(14183, 22)]),
            World(23, []), World(24, [Helper()]), World(25, [])]);
        Seek(.2); Check(Aoes().Length == 0 && Enemies().Length == 1 && Read(Snapshot(), "ArenaBoundary") == null,
            "ThunderGod precombat drawing without navigation");
        Seek(1.1); Boundary();
        Check(Aoes().Length == 1 && dangers() == 1 && (int)Read(Model(), "NumEarthCasts")! == 0
            && Items(Script(), "PredictedDamage").Length == 0,
            $"ThunderGod cold first stage one circle no damage prediction aoes={Aoes().Length} dangers={dangers()} count={Read(Model(), "NumEarthCasts")} damage={Items(Script(), "PredictedDamage").Length} keys={string.Join(",", previews().Select(Key))}");
        foreach (var action in new ushort[] { 14182, 14183 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = action }),
                "ThunderGod matched Spell NPC suppression");
        Solver(platform);
        Seek(20.1); Check(Aoes().Length == 1 && (int)Read(Model(), "NumEarthCasts")! == 0, "ThunderGod real Effect TTL do not advance");
        Seek(21.1);
        var published = Items(Model(), "earthPublished").Single();
        Check(Aoes().Length == 1 && Read(published, "Shape")!.GetType().Name == "DonutTemplate"
            && (DateTime)Read(published, "Activation")! == Start.AddSeconds(23)
            && (float)Read(published, "Rotation")! == 0 && (int)Read(Model(), "NumEarthCasts")! == 1,
            "ThunderGod first ordinary Finish actual frame clock plus2 default rotation");
        Solver(platform);
        Seek(23.1); Check(Aoes().Length == 1, "ThunderGod second Start does not append");
        Seek(24.1); Check(Aoes().Length == 0 && dangers() == 0 && (int)Read(Model(), "NumEarthCasts")! == 2, "ThunderGod second Finish consumes stage1");
        Seek(1.1); Check(Aoes().Length == 1 && Read(Items(Model(), "earthPublished").Single(), "Shape")!.GetType().Name == "CircleTemplate",
            "ThunderGod inverse Seek restores first stage");
        manager.SetMechanismEnabled(ID, "雷神西德", false); Seek(1.2);
        Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null, "ThunderGod mechanism switch releases output");
        manager.SetMechanismEnabled(ID, "雷神西德", true); Seek(1.1); Check(Aoes().Length == 1, "ThunderGod reenable reconstructs");
        Release();
        Console.WriteLine("PASS native ThunderGod actual cold two stages raw Finish clock no Effect TTL real hole solver switch owner inverse Seek");

        load(ID, [Header(826), World(0, [Boss(), Player(), Helper(14182), Helper(14182, id: 21)], true),
            World(1, [Helper(14183, 1, 30)]), World(2, [Helper(id: 30)]), World(3, [Helper()]),
            World(4, [Helper(id: 21)]), World(5, [Helper(14183, 5, 31)]), World(6, [Helper(id: 31)]),
            World(7, [Helper(14183, 7, 32)]), World(8, [Helper(id: 32)]), World(9, [])]);
        Seek(.2); Check(Aoes().Length == 2, "ThunderGod duplicate same origin retained");
        Seek(2.1); Check(Aoes().Length == 2 && (int)Read(Model(), "NumEarthCasts")! == 1, "ThunderGod unmatched stage increments without consumption");
        Seek(3.1); Check(Items(Model(), "earthPublished").Select(a => Read(a, "Shape")!.GetType().Name)
            .SequenceEqual(new[] { "DonutTemplate", "CircleTemplate" }), "ThunderGod mixed stages publish original list order");
        Seek(4.1); Check(Aoes().Length == 2 && Items(Model(), "earthPublished").All(a => Read(a, "Shape")!.GetType().Name == "DonutTemplate"),
            "ThunderGod remaining duplicate advances");
        Seek(6.1); Check(Aoes().Length == 1, "ThunderGod unrelated caster Finish consumes first matching stage");
        Seek(8.1); Check(Aoes().Length == 0 && (int)Read(Model(), "NumEarthCasts")! == 5, "ThunderGod second unrelated caster consumes remaining");
        Release();
        Console.WriteLine("PASS native ThunderGod actual duplicate FIFO mixed publication unmatched counter cross caster ordinary Finish");

        load(ID, [Header(826), World(0, [Boss(false), Player(), Helper(14183)], true),
            World(1, [Boss()]), World(2, [Helper()]), World(3, [Helper(14182, 3)]), World(4, [])]);
        Seek(1.1); Check(Aoes().Length == 0 && dangers() == 0, "ThunderGod cold later stage no invented circle");
        Seek(2.1); Check((int)Read(Model(), "NumEarthCasts")! == 0, "ThunderGod empty second Finish no count");
        Seek(3.1); Check(Aoes().Length == 1 && dangers() == 1, "ThunderGod actual hot first stage starts after cold gap");
        Release();
        Console.WriteLine("PASS native ThunderGod actual cold second stage empty Finish no invented history hot first recovery");

        load(ID, [Header(826), World(0, [Boss(false), Player()], true), World(1, [Knight(50, point: center), Knight(51)]),
            World(2, [], removed: [50]), World(3, [Knight(52)]), World(4, [Knight(51, dead: true), Knight(52, targetable: false)]),
            World(5, [Knight(51), Knight(52)]), World(6, [])]);
        Seek(.2); Check(Enemies().Length == 1, "ThunderGod first empty lazy Knight query");
        Seek(1.1);
        Check(Enemies().Select(Key).Select(k => k[(k.LastIndexOf('/') + 1)..]).SequenceEqual(new[] { "1", "50", "51" }),
            "ThunderGod Primary then Created Knight ordering");
        var arenaGeometry = Read(Model(), "Arena")!;
        Check((Vector3)Read(Read(Enemies()[1], "Geometry")!, "Position")!
            == (Vector3)arenaGeometry.GetType().GetMethod("MarkerPoint", FLAGS)!.Invoke(arenaGeometry, [center])!
            && Enemies().All(p => (Vector4?)Read(p, "Color") == new Vector4(1, 0, 0, 1)
                && (float)Read(Read(p, "Geometry")!, "Radius")! == .5f), "ThunderGod exact central hole clamp shared radar world red R.5 adaptation");
        Seek(3.1); Check(Enemies().Select(Key).Select(k => k[(k.LastIndexOf('/') + 1)..]).SequenceEqual(new[] { "1", "51", "52" }),
            "ThunderGod Destroy remove then Created append preserves list order");
        Seek(4.1); Check(Enemies().Length == 1, "ThunderGod Dead untargetable drawing filters retain originals");
        Seek(5.1); Check(Enemies().Length == 3, "ThunderGod revive restores original Knight order");
        Release();
        Console.WriteLine("PASS native ThunderGod actual precombat lazy Knight empty query Created Destroy order exact hole clamp red markers");

        load(ID, [Header(826), World(0, [Boss(), Player(), Helper(14182), Knight(50)], true),
            Director(1, 0x40000005), Director(1.5, 0x40000011), World(2, []), World(3, [], removed: [1]),
            World(4, [Boss()]), World(5, [Boss(hp0: true)]), World(6, [])]);
        Seek(.2); Check(Aoes().Length == 1 && Enemies().Length == 2, "ThunderGod lifecycle live");
        Seek(2.1); Check(Aoes().Length == 0 && !(bool)Read(Model(), "Active")! && Items(Model(), "ridoranaEnemies").Length == 0
            && Items(Model(), "earthSequences").Length == 0 && Items(Model(), "earthPublished").Length == 0,
            "ThunderGod Director clears sequences lazy refs no retired resurrection");
        Seek(4.1); Check(Aoes().Length == 1 && Enemies().Length == 2, "ThunderGod fresh Load recovers current first stage and Knights");
        Seek(5.1); Check(Aoes().Length == 0 && Enemies().Length == 0 && (bool)Read(Model(), "Completed")!
            && Items(Model(), "ridoranaEnemies").Length == 0 && Items(Model(), "earthSequences").Length == 0
            && Items(Model(), "earthPublished").Length == 0, "ThunderGod HP0 Dead=false completes clears private list");
        Release();
        Console.WriteLine("PASS native ThunderGod actual Director fresh Load current first stage HP0 completion releases lazy refs");

        manager.SetScriptEnabled(AGRIAS, true);
        load(ID, [Header(826), World(0, [Boss(), Player(), Helper(14182),
            Actor(2, 0x261F, platform, subKind: 5, combat: true),
            Actor(30, 0x233C, platform, subKind: 5, cast: Cast(14419, 5, platform, startedAt: 0))], true), World(1, [])]);
        Seek(.2); Check(dangers() == 2 && manager.Running.ContainsKey(AGRIAS), "ThunderGod Agrias independent owners same territory");
        manager.SetScriptEnabled(ID, false); controller.Seek(.3); Check(dangers() == 1, "ThunderGod stop preserves Agrias output");
        manager.SetScriptEnabled(ID, true); Seek(.2); Check(dangers() == 2, "ThunderGod inverse Seek restores both owners");
        manager.SetScriptEnabled(AGRIAS, false); Seek(.3); Check(dangers() == 1, "Agrias stop preserves ThunderGod output");
        Release(); manager.SetScriptEnabled(AGRIAS, true);
        Console.WriteLine("PASS native ThunderGod actual independent same territory owners bidirectional release inverse Seek");
    }
}
