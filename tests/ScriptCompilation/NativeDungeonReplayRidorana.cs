using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunRidoranaReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        RunAllianceStandardReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, ridorana: true);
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
        object Model(string id) => Items(Read(Read(manager.Running[id], "Script")!, "region")!, "Encounters").Single();
        object[] Aoes() => previews().Where(p => !((string)Read(p, "Id")!).EndsWith("bozja/arena")
            && !((string)Read(p, "Id")!).Contains("/ridorana/")).ToArray();
        object[] Markers(string kind) => previews().Where(p => ((string)Read(p, "Id")!).Contains("/ridorana/" + kind + "/")).ToArray();
        object Registry()
        {
            var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
            return Read(plugin, "AoeVisibility")!;
        }
        string[] DrawIds() => ((IEnumerable)Registry().GetType().GetMethod("GetDrawingItems")!
            .Invoke(Registry(), [runtime.CurrentTime])!).Cast<object>().Select(p => (string)Read(p, "Id")!).ToArray();
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(776, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Director(double at, uint command) => JsonSerializer.Serialize(new
        {
            t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Timestamp = Start.AddSeconds(at) },
        });
        object Player(ulong id, Vector3 position) => Actor(id, 0, position, subKind: 4);
        void Seek(string id, double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "Ridorana actual replay routing");
        }
        void Release()
        {
            stop();
            Check(previews().Length == 0 && dangers() == 0, "Ridorana releases all owner outputs");
        }
        const string belias = "masterplayer.alliance.belias";
        var center = new Vector3(-200, 0, -541);
        object Boss(ulong id = 1, uint oid = 0x22A4, Vector3? point = null)
            => Actor(id, oid, point ?? center, combat: true, subKind: 5);
        object Caster(int i, float total, uint? action = null)
            => Actor((ulong)(30 + i), 0x18D6, center + Vector3.UnitX * i, subKind: 5,
                cast: Cast(action ?? (i % 2 == 0 ? 11487u : 11488u), total, center + Vector3.UnitX * i,
                    .47f, startedAt: 1));
        var totals = new[] { 5f, 6f, 4f, 5.5f, 9f, 4f, 8f, 6f, 4f, 4f };
        var events = new List<string> { Header(776), World(0, [Boss(), Player(100, center), Player(101, center + Vector3.UnitX * 10)], true) };
        for (var i = 0; i < totals.Length; ++i) events.Add(World(1 + i * .1, [Caster(i, totals[i])]));
        events.Add(World(3, [Actor(31, 0x18D6, center, subKind: 5)]));
        events.Add(World(4, []));
        load(belias, events);
        Seek(belias, 1.75);
        Check(Aoes().Length == 1 && dangers() == 1 && Items(Model(belias), "Casts").Length == 8,
            "Belias eight unsorted casters strict prefix hides later early item");
        Seek(belias, 1.85);
        Check(Aoes().Length == 3 && dangers() == 3 && Items(Model(belias), "Casts").Length == 9,
            "Belias ninth caster sorts and promotes first exact group");
        Seek(belias, 1.95);
        Check(Aoes().Length == 4 && dangers() == 4 && Items(Model(belias), "Casts").Length == 10,
            "Belias tenth caster repeats unstable source sort");
        Seek(belias, 3.1);
        Check(Aoes().Length == 4 && Items(Model(belias), "Casts").Length == 9, "Belias hidden ordinary Finish consumes only caster");
        Seek(belias, 1.75); Check(Aoes().Length == 1, "Belias reverse Seek restores prethreshold hidden prefix");
        Release();
        Console.WriteLine("PASS native Ridorana actual Belias strict prefix equality nine ten sort hidden ordinary Finish inverse Seek");

        load(belias, [Header(776), World(0, [Boss(), Player(100, center),
            Actor(80, 0x22A5, center + Vector3.UnitX * 10, subKind: 5), Caster(0, 20), Caster(1, 20)], true),
            World(1, []), Director(2, 0x40000005), World(2.1, []),
            Director(3, 0x40000011), World(3.1, []), World(4, [], removed: [1, 80]),
            World(5, [Boss(), Actor(81, 0x22A5, center - Vector3.UnitX * 10, subKind: 5)]), World(6, [])]);
        Seek(belias, 1.1);
        Check(Aoes().Length == 2 && Markers("enemy").Length == 2, "Belias cold current two casts and cached Gigas shown");
        Seek(belias, 2.2);
        Check(!(bool)Read(Model(belias), "Active")! && previews().Length == 0 && dangers() == 0,
            "Belias Director retires primary and clears hidden queue output");
        Seek(belias, 3.2); Check(!(bool)Read(Model(belias), "Active")!, "Belias unlock cannot revive retired primary");
        Seek(belias, 5.1);
        Check((bool)Read(Model(belias), "Active")! && Aoes().Length == 2
            && Markers("enemy").Length == 2 && Markers("enemy").Any(p =>
                (Vector3)Read(Read(p, "Geometry")!, "Position")! == center - Vector3.UnitX * 10),
            "Belias new primary cold recovers only current casts and new enemy list without old Gigas");
        Release();
        Console.WriteLine("PASS native Ridorana actual Belias cold current grouped casts Director retired unlock fresh Load enemy cache reset");

        load(belias, [Header(776), World(0, [
            Actor(1, 0x22A4, center, subKind: 5), Player(100, center),
            Actor(70, 0x22A5, center + Vector3.UnitX * 10, subKind: 5),
            Actor(71, 0x22A5, center - Vector3.UnitX * 10, subKind: 5)], true),
            World(1, [], removed: [70]), World(1.1, [Actor(72, 0x22A5, center + Vector3.UnitZ * 10, subKind: 5)]),
            World(2, [Boss()]), World(3, [])]);
        Seek(belias, .3);
        Check(!(bool)Read(Model(belias), "Active")! && Markers("enemy").Length == 3 && dangers() == 0,
            "Belias loaded precombat enemy override displays without navigation");
        Seek(belias, 1.2);
        Check(Markers("enemy").Select(p => (Vector3)Read(Read(p, "Geometry")!, "Position")!)
            .SequenceEqual([center, center - Vector3.UnitX * 10, center + Vector3.UnitZ * 10]),
            "Belias precombat cached OID list removes original then appends new actor despite dictionary slot reuse");
        Seek(belias, 2.1);
        Check((bool)Read(Model(belias), "Active")! && Markers("enemy").Select(p =>
            (Vector3)Read(Read(p, "Geometry")!, "Position")!).SequenceEqual(
                [center, center - Vector3.UnitX * 10, center + Vector3.UnitZ * 10]),
            "Belias activation preserves precombat original enemy list order");
        Release();
        Console.WriteLine("PASS native Ridorana actual precombat selected loaded enemies no navigation lazy list destroy append activation order");

        const string yiazmat = "masterplayer.alliance.yiazmat";
        center = new(800, 0, -400);
        load(yiazmat, [Header(776), World(0, [Boss(oid: 0x2253), Player(100, center), Player(101, center + Vector3.UnitX * 40),
            Actor(50, 0x2255, center + Vector3.UnitZ * 40, subKind: 5),
            Actor(51, 0x2257, center - Vector3.UnitX * 40, subKind: 5),
            Actor(52, 0x2254, center - Vector3.UnitZ * 40, subKind: 5)], true),
            World(1, [Actor(20, 0x18D6, center, subKind: 5,
                cast: Cast(11598, 10, center, target: 101, startedAt: 1))]),
            World(2, [Actor(52, 0x2254, center, subKind: 5, dead: true)]),
            World(3, [], removed: [101]), World(3.1, [Player(101, center)]),
            World(4, [Actor(20, 0x18D6, center, subKind: 5)]), World(5, [])]);
        Seek(yiazmat, 1.1);
        var enemies = Markers("enemy");
        Check(enemies.Length == 4 && enemies.Select(p => (Vector3)Read(Read(p, "Geometry")!, "Position")!)
            .SequenceEqual([center, center - Vector3.UnitZ * 30, center - Vector3.UnitX * 30, center + Vector3.UnitZ * 30]),
            "Yiazmat enemy source groups Primary Heart Archaeodemon Wind order with clamp");
        Check(enemies.All(p => (Vector4?)Read(p, "Color") == new Vector4(1, 0, 0, 1)), "Yiazmat enemy default red adaptation");
        var priority = Markers("priority").Single();
        Check((Vector4?)Read(priority, "Color") == new Vector4(1, 1, 0, 1)
            && (float)Read(Read(priority, "Geometry")!, "Radius")! == .5f, "Yiazmat original spread priority default yellow point adaptation");
        var mixed = DrawIds();
        Check(Array.FindIndex(mixed, p => p.Contains("/ridorana/priority/")) < Array.FindIndex(mixed, p => p.Contains("/spread/"))
            && Array.FindIndex(mixed, p => p.Contains("/spread/")) < Array.FindIndex(mixed, p => p.Contains("/ridorana/enemy/")),
            "Yiazmat Party priority before component foreground before enemies");
        Seek(yiazmat, 2.1); Check(Markers("enemy").Length == 3, "Yiazmat dead enemy hidden");
        Seek(yiazmat, 3.2); Check(Markers("priority").Length == 0, "Yiazmat same ID replacement does not inherit spread priority");
        Seek(yiazmat, 4.1); Check(Aoes().Length == 0 && dangers() == 0, "Yiazmat watched Finish clears original spread");
        Release();
        Console.WriteLine("PASS native Ridorana actual Yiazmat original spread priority colors grouped enemies wall clamp foreground death generation Finish");

        const string famfrit = "masterplayer.alliance.famfrit";
        var famfritCenter = new Vector3(-200, 0, 66.5f);
        var beliasCenter = new Vector3(-200, 0, -541);
        manager.SetScriptEnabled(belias, true);
        load(famfrit, [Header(776), World(0, [Boss(oid: 0x225A, point: famfritCenter),
            Boss(2, 0x22A4, beliasCenter), Player(100, (famfritCenter + beliasCenter) / 2),
            Actor(20, 0x18D6, famfritCenter, subKind: 5, cast: Cast(11347, 5, famfritCenter, startedAt: 0)),
            Actor(21, 0x18D6, beliasCenter, subKind: 5, cast: Cast(11485, 5, beliasCenter, startedAt: 0))], true),
            World(1, [])]);
        Seek(famfrit, .3);
        Check(dangers() == 2 && manager.Running.ContainsKey(belias), "Ridorana same territory independent native owners");
        manager.SetScriptEnabled(famfrit, false);
        Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).Contains(famfrit)),
            "Ridorana Famfrit teardown preserves Belias");
        manager.SetScriptEnabled(famfrit, true); Seek(famfrit, .3);
        manager.SetScriptEnabled(belias, false);
        Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).Contains(belias)),
            "Ridorana Belias teardown preserves Famfrit");
        Release(); manager.SetScriptEnabled(belias, true);
        Console.WriteLine("PASS native Ridorana actual same territory dual owner bidirectional release reverse Seek");
    }
}
