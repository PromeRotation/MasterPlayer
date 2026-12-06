using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunAgriasReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        RunAllianceStandardReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, agrias: true);
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.agrias";
        const string MUSTADIO = "masterplayer.alliance.mustadio";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var center = new Vector3(600, 0, -54);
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
        object[] Aoes() => previews().Where(p => !Key(p).EndsWith("bozja/arena") && !Key(p).Contains("/agrias/")).ToArray();
        object[] Enemies() => previews().Where(p => Key(p).EndsWith("/agrias/enemy")).ToArray();
        object[] Priorities() => previews().Where(p => Key(p).Contains("/agrias/priority/")).ToArray();
        object Boss(bool combat = true, Vector3? point = null)
            => Actor(1, 0x261F, point ?? center, subKind: 5, combat: combat);
        object Player(ulong id = 100, bool dead = false)
            => Actor(id, 0, center + Vector3.UnitX * (id == 100 ? 10 : 12), subKind: 4, dead: dead);
        object Npc(ulong id = 20, uint action = 0, ulong target = 101)
            => Actor(id, 0x233C, center, subKind: 5, cast: action == 0 ? null : Cast(action, 5, center, target: target, startedAt: 0));
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(826, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Director(double at, uint command) => JsonSerializer.Serialize(new { t = at, kind = "DirectorUpdate",
            type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent", data = new { Command = command, Timestamp = Start.AddSeconds(at) } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Agrias real routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null,
                "Agrias all owner outputs released");
        }
        var outside = center + new Vector3(29.137f, 0, 31.193f);
        load(ID, [Header(826), World(0, [Boss(false, outside), Player(), Player(101), Actor(2, 0x2620, center, subKind: 5)], true),
            World(1, [Boss()]), World(2, [Npc(action: 14437), Npc(21, 14437), Player(101)]),
            World(3, [Player(101, true)]), World(4, [Player(101)]), World(5, [Npc()]), World(6, [Npc(21)]), World(7, [])]);
        Seek(.2);
        var offset = outside - center;
        var expected = center + offset * 30 * (1f / MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z));
        Check(Enemies().Length == 1 && (Vector3)Read(Read(Enemies()[0], "Geometry")!, "Position")! == expected
            && (Vector4?)Read(Enemies()[0], "Color") == new Vector4(1, 0, 0, 1), "Agrias exact nonaxial circle clamp only Primary no knight marker");
        Seek(2.1);
        Check(Aoes().Length == 2 && Priorities().Length == 1 && Items(Script(), "PredictedDamage").Length == 0
            && (Vector4?)Read(Priorities()[0], "Color") == new Vector4(1, 0, 0, 1),
            $"Agrias duplicate Spread Danger red point without prediction aoes={Aoes().Length} priority={Priorities().Length} damage={Items(Script(), "PredictedDamage").Length}");
        Seek(3.1); Check(Aoes().Length == 0 && Priorities().Length == 0 && Items(Model(), "Casts").Length == 2, "Agrias death hides retains both originals");
        Seek(4.1); Check(Aoes().Length == 2 && Priorities().Length == 1, "Agrias revive restores old target");
        Seek(5.1); Check(Aoes().Length == 1, "Agrias Finish consumes first target only");
        Seek(6.1); Check(Aoes().Length == 0 && Priorities().Length == 0, "Agrias second Finish consumes remaining target");
        Seek(2.1); Check(Aoes().Length == 2, "Agrias inverse Seek reconstructs duplicates");
        Release();
        Console.WriteLine("PASS native Agrias actual Primary only exact clamp duplicate Spread original Danger death revive Finish Seek");

        var hp0 = JsonSerializer.SerializeToNode(Boss())!; hp0["Hp"] = 0;
        load(ID, [Header(826), World(0, [Boss(), Player(), Npc(action: 14419)], true), Director(1, 0x40000005),
            Director(1.5, 0x40000011), World(2, []), World(3, [], removed: [1]), World(4, [Boss()]), World(5, [hp0]), World(6, [])]);
        Seek(.2); Check(Aoes().Length == 1, "Agrias lifecycle live");
        Seek(2.1); Check(Aoes().Length == 0 && !(bool)Read(Model(), "Active")!, "Agrias Director unload no retired resurrection");
        Seek(4.1); Check(Aoes().Length == 1, "Agrias fresh Load cold current helper");
        Seek(5.1); Check(Aoes().Length == 0 && Enemies().Length == 0 && (bool)Read(Model(), "Completed")!, "Agrias HP0 Dead=false completes");
        Release();
        Console.WriteLine("PASS native Agrias actual Director fresh Load current cast HP0 completion");

        manager.SetScriptEnabled(MUSTADIO, true);
        var mustadioCenter = new Vector3(600, 0, 290);
        load(ID, [Header(826), World(0, [Boss(), Player(), Npc(action: 14419),
            Actor(3, 0x25B7, mustadioCenter, subKind: 5, combat: true),
            Actor(30, 0x233C, mustadioCenter, subKind: 5, cast: Cast(14145, 5, mustadioCenter, startedAt: 0))], true), World(1, [])]);
        Seek(.2); Check(dangers() == 2 && manager.Running.ContainsKey(MUSTADIO), "Agrias Mustadio distinct owners same territory");
        manager.SetScriptEnabled(ID, false); controller.Seek(.3); Check(dangers() == 1, "Agrias stop preserves Mustadio owner");
        manager.SetScriptEnabled(ID, true); Seek(.2); Check(dangers() == 2, "Agrias reverse Seek restores owners");
        manager.SetScriptEnabled(MUSTADIO, false); Seek(.3); Check(dangers() == 1, "Mustadio stop preserves Agrias owner");
        Release(); manager.SetScriptEnabled(MUSTADIO, true);
        Console.WriteLine("PASS native Agrias actual same territory two owners independent bidirectional release reverse Seek");
    }
}
