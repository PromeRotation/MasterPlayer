using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunEnenra(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.variant.v25enenra";
        var center = new Vector3(900, 0, -900);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single(e => (bool)Read(e, "IsEnenra")!);
        object[] Lines()
        {
            var plugin = runtimeObject.GetType().Assembly.GetType("MasterPlayer.MasterPlayerPlugin")!
                .GetProperty("Instance")!.GetValue(null)!;
            var registry = Read(plugin, "AoeVisibility")!;
            return ((IEnumerable)registry.GetType().GetMethod("GetLines")!.Invoke(registry, null)!).Cast<object>().ToArray();
        }
        object Enemy(ulong id, uint oid, uint action = 0, double at = 0, bool dead = false)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, center, .47f, 101, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(id, oid, center, combat: id == 1, dead: dead, cast: cast, subKind: 5,
                objectIndex: (ushort)(id * 2), isEnemy: true);
        }
        object Player(ulong id, bool tether = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, center + Vector3.UnitX * 10))!;
            node["HitboxRadius"] = .5f;
            node["Tethers"] = JsonSerializer.SerializeToNode(tether ? new[] { new { Id = (ushort)17, TargetId = 1UL } } : []);
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1137, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 63, EntityId = 101UL }], sourcePlayerId: 100);
        string Animation(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "EObjAnimation", type = "PromeRotation.LogSystem.LogSystemEObjAnimationEvent",
            data = new { SourceId = 30UL, Param1 = (ushort)1, Param2 = (ushort)2 },
        });
        string Map(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = 40, Param1 = 1, Param2 = 2 },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID)
                && (string)manager.ErrorMessage == "", $"Enenra routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        int Enemies() => previews().Count(p => ((string)Read(p, "Id")!).Contains("/enenra/enemy/"));
        Check((bool)manager.IsScriptEnabled(ID), "Enenra discovered and default enabled");
        load(ID, [Header(1137), World(0, [Enemy(1, 0x3EAD), Enemy(2, 0x3EAE), Enemy(20, 0x233C), Enemy(21, 0x233C),
                Enemy(22, 0x233C), Enemy(23, 0x233C), Actor(30, 0x1EB88F, center, rotation: .7f), Player(100), Player(101)], true),
            Animation(.2),
            World(1, [Enemy(20, 0x233C, 32850, 1), Enemy(21, 0x233C, 32848, 1), Enemy(22, 0x233C, 32854, 1),
                Enemy(23, 0x233C, 32840, 1), Player(101, true)]),
            World(2, [Enemy(20, 0x233C), Enemy(21, 0x233C), Enemy(22, 0x233C), Enemy(23, 0x233C), Player(101)]),
            World(3, [Enemy(23, 0x233C, 32834, 3)]), Map(3.2),
            World(4, [Enemy(23, 0x233C), Enemy(20, 0x233C, 32856, 4)]),
            World(5, [Enemy(20, 0x233C)]), World(6, [Enemy(1, 0x3EAD, dead: true)]), World(8, [])]);
        Seek(1.1);
        Check(Enemies() == 2 && Items(Model(), "EnenraSequences").Length == 1, "Enenra actual DLL primary clone and concentric sequence");
        Check(previews().Any(p => ((string)Read(p, "Id")!).Contains("/enenra/priority/63"))
            && Lines().Any(p => ((string)Read(p, "Id")!).Contains("/enenra/tether/")), "Enenra actual tether and Interesting high-slot target");
        var priority = previews().Single(p => ((string)Read(p, "Id")!).Contains("/enenra/priority/63"));
        var tetherLine = Lines().Single(p => ((string)Read(p, "Id")!).Contains("/enenra/tether/"));
        Check((int)Read(priority, "Order")! < (int)Read(tetherLine, "Order")!,
            "Enenra party priority marker is submitted before component tether foreground");
        Check(Items(Script(), "PredictedDamage").Length == 2
            && Items(Script(), "PredictedDamage").All(d => (ulong)Read(d, "Mask")! == 1UL << 63
                && (string)Read(d, "Type")! == "Tankbuster"), "Enenra both high-slot Tankbuster diagnostic types");
        foreach (var action in new ushort[] { 32840, 32841, 32842, 32843, 32850, 32851, 32834, 32856, 32848, 32854, 32855 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Enenra consumed action takeover " + action);
        Seek(2.1);
        Check(Items(Model(), "SeekerBaits").Length == 0 && Items(Script(), "PredictedDamage").Length == 0,
            "Enenra actual snapshot untether and Snuff Finish");
        Seek(3.3);
        Check((float)Read(Model(), "SampleRadius")! == 20 && dangers() >= 2, "Enenra map contracts arena and keeps independent active outputs");
        Seek(5.1);
        Check(!Items(Model(), "Casts").Any(c => (string)Read(Read(c, "Rule")!, "Component")! == "IntoTheFire"),
            "Enenra Finish consumes animation FIFO");
        Seek(6.1);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0 && Enemies() == 0, "Enenra primary completion clears clone display and navigation");
        Seek(1.1);
        Check(Items(Model(), "SeekerBaits").Length == 1 && (float)Read(Model(), "SampleRadius")! == 20.5f,
            "Enenra reverse Seek restores tether and initial arena");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "Enenra replay execution gate");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers() == 0 && previews().Length == 0 && Read(snapshot, "ArenaBoundary") == null, "Enenra owner releases all outputs");
        Console.WriteLine("PASS native Enenra actual DLL animation concentric tether knockback and contraction");
    }
}
