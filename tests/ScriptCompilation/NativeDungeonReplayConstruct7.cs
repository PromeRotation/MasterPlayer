using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunConstruct7Replay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        // Its eight standard rules run once through RunRidoranaReplay.
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.construct7";
        const string OTHER = "masterplayer.alliance.yiazmat";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var center = new Vector3(800, 0, -141);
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
        object[] Enemies() => previews().Where(p => Key(p).Contains("/ridorana/enemy/")).ToArray();
        object[] Priorities() => previews().Where(p => Key(p).Contains("/ridorana/priority/")).ToArray();
        object[] Aoes() => previews().Where(p => !Key(p).Contains("/ridorana/") && !Key(p).EndsWith("bozja/arena")).ToArray();
        object Boss(bool combat = true, bool hp0 = false, Vector3? point = null)
        {
            var node = JsonSerializer.SerializeToNode(Actor(1, 0x225D, point ?? center, subKind: 5, combat: combat))!;
            if (hp0) node["Hp"] = 0;
            return node;
        }
        object Player(ulong id = 100, bool dead = false, Vector3? point = null)
            => Actor(id, 0, point ?? center + Vector3.UnitX * (id == 100 ? 10 : 12), subKind: 4, dead: dead);
        object Npc(ulong id = 20, uint action = 0, ulong target = 101, float total = 5, Vector3? point = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, .47f, target, 1));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(id, 0x18D6, center, subKind: 5, cast: cast);
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(776, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Director(double at, uint command) => JsonSerializer.Serialize(new { t = at, kind = "DirectorUpdate",
            type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent", data = new { Command = command, Timestamp = Start.AddSeconds(at) } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Construct7 real routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Update() => Script().GetType().BaseType!.GetMethod("OnUpdate", FLAGS)!.Invoke(Script(), [.01f]);
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Construct7 replay never executes host controls");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0 && ((IDictionary)Read(model, "ridoranaEnemies")!).Count == 0,
                "Construct7 owner outputs and original enemy groups released");
        }

        load(ID, [Header(776), World(0, [Boss(false), Player(), Player(101)], true),
            World(1, [Actor(30, 0x2260, center + new Vector3(40, 0, -40), subKind: 5),
                Actor(31, 0x22A2, center - Vector3.UnitX * 40, subKind: 5),
                Actor(32, 0x22A3, center + Vector3.UnitZ * 40, subKind: 5),
                Actor(33, 0x22A3, center + Vector3.UnitX * 40, subKind: 5)]),
            World(2, [Actor(32, 0x22A3, center, subKind: 5, dead: true)]),
            World(3, [], removed: [33]), World(4, [Actor(33, 0x22A3, center + Vector3.UnitX * 40, subKind: 5)]),
            World(5, [Boss()]), World(6, [])]);
        Seek(.2); Check(Enemies().Length == 1, "Construct7 precombat lazy empty group query Primary only");
        Seek(1.1);
        Check(Enemies().Select(p => (Vector3)Read(Read(p, "Geometry")!, "Position")!)
            .SequenceEqual(new[] { center, center + Vector3.UnitZ * 30, center + Vector3.UnitX * 30,
                center - Vector3.UnitX * 30, center + new Vector3(30, 0, -30) }), "Construct7 exact Primary 711 712 713 source group and Created order");
        Check(Enemies().All(p => (Vector4?)Read(p, "Color") == new Vector4(1, 0, 0, 1)
            && (float)Read(Read(p, "Geometry")!, "Radius")! == .5f), "Construct7 enemy display adaptation exact red R.5 and square clamp");
        Seek(2.1); Check(Enemies().Length == 4, "Construct7 Dead hides original");
        Seek(4.1); Check(Enemies().Length == 4, "Construct7 Destroy removes original new Created appends");
        Seek(.2); Check(Enemies().Length == 1, "Construct7 inverse Seek rebuilds empty cached groups");
        Release();
        Console.WriteLine("PASS native Construct7 actual precombat lazy empty groups exact Primary 711 712 713 order square clamp Dead Destroy rebuild Seek");

        load(ID, [Header(776), World(0, [Boss(), Player(), Player(101)], true),
            World(1, [Npc(action: 11354, target: 100), Npc(21, 11377, total: 7)]),
            World(2, []), World(3, [Npc()]), World(4, []), World(5, [Npc(21)]), World(6, [])]);
        Seek(2.1); Check(Items(Script(), "PredictedDamage").Length == 2
            && Items(Script(), "PredictedDamage").Select(d => (ulong)Read(d, "Mask")!).SequenceEqual(new ulong[] { 1, 2 }),
            "Construct7 independent Destroy original caster ordered masks");
        Seek(3.1); Check(Items(Script(), "PredictedDamage").Length == 1
            && (ulong)Read(Items(Script(), "PredictedDamage")[0], "Mask")! == 2, "Construct7 first Destroy Finish preserves second rule");
        Seek(5.1); Check(Items(Script(), "PredictedDamage").Length == 0, "Construct7 second Destroy actual Finish");
        Release();
        Console.WriteLine("PASS native Construct7 actual two Destroy ordinary Finish ordered independent original caster predictions");

        load(ID, [Header(776), World(0, [Boss(), Player(), Player(101)], true),
            World(1, [Npc(action: 11359), Npc(21, 11497), Npc(22, 11356), Npc(23, 11357)]),
            EffectEvent(2, 20, 11360, 1), EffectEvent(3, 21, 11498, 2), World(4, []),
            World(5, [Npc()]), World(6, [Npc(21)]), World(1000, []), World(1001, [])]);
        Seek(4.1); Check(Aoes().Length == 4 && dangers() == 5 && Items(Model(), "Casts").Length == 4,
            "Construct7 distinct Dispose1/3 and Compress lists cross solver two rectangles no Effect consumption");
        Seek(5.1); Check(Aoes().Length == 3 && dangers() == 4, "Construct7 Dispose1 watched Finish only");
        Seek(6.1); Check(Aoes().Length == 2 && dangers() == 3, "Construct7 Dispose3 watched Finish only");
        Seek(1000); Check(Aoes().Length == 2 && dangers() == 3, "Construct7 no timeout dequeue");
        Seek(4.1); Check(Aoes().Length == 4, "Construct7 inverse Seek restores independent locks");
        Release();
        Console.WriteLine("PASS native Construct7 actual independent Dispose Compress locked shapes literal dimensions Effects ordinary Finish no TTL reverse Seek");

        load(ID, [Header(776), World(0, [Boss(), Player(), Player(101)], true),
            World(1, [Npc(action: 11365), Npc(21, 11365)]), World(2, [Player(101, true)]), World(3, [Player(101)]),
            World(4, [], removed: [101]), World(5, [Player(101)]), World(6, [Npc()]), World(7, [Npc(21)]), World(8, [])]);
        Seek(1.1);
        Check(Aoes().Length == 2 && Priorities().Length == 1 && Items(Script(), "PredictedDamage").Length == 0
            && (Vector4?)Read(Priorities()[0], "Color") == new Vector4(1, 0, 0, 1), "Construct7 duplicate Spread original red Danger no prediction");
        Seek(2.1); Check(Aoes().Length == 0 && Priorities().Length == 0 && Items(Model(), "Casts").Length == 2, "Construct7 Dead hides retained duplicates");
        Seek(3.1); Check(Aoes().Length == 2 && Priorities().Length == 1, "Construct7 revive restores original");
        Seek(5.1); Check(Priorities().Length == 0, "Construct7 replacement cannot inherit old target");
        Seek(6.1); Check(Items(Model(), "Casts").Length == 1, "Construct7 first ordinary TargetID Finish consumes one duplicate");
        Seek(7.1); Check(Items(Model(), "Casts").Length == 0, "Construct7 remaining duplicate Finish");
        Release();
        Console.WriteLine("PASS native Construct7 actual Accelerate original duplicate red Danger death revive replacement TargetID Finish no prediction");

        load(ID, [Header(776), World(0, [Boss(), Player(), Player(101), Actor(30, 0x22A3, center, subKind: 5), Npc(action: 11362)], true),
            Director(1, 0x40000005), Director(1.5, 0x40000011), World(2, []), World(3, [], removed: [1, 30]),
            World(4, [Boss(), Actor(31, 0x22A2, center, subKind: 5)]), World(5, [Boss(hp0: true)]), World(6, [])]);
        Seek(.2); Check(Enemies().Length == 2 && Aoes().Length == 1, "Construct7 lifecycle active populated groups");
        var original = Model();
        Seek(2.1); Check(((IDictionary)Read(original, "ridoranaEnemies")!).Count == 0
            && !(bool)Read(Model(), "Active")! && previews().Length == 0, "Construct7 Director fully releases original groups no retired resurrection");
        Seek(4.1); Check(Enemies().Length == 2 && Aoes().Length == 1, "Construct7 fresh Load recovers current cast and new group");
        Seek(5.1); Update();
        Check(((IDictionary)Read(Model(), "ridoranaEnemies")!).Count == 0 && previews().Length == 0 && (bool)Read(Model(), "Completed")!,
            "Construct7 HP0 clears groups permanently across next frame");
        Release();
        Console.WriteLine("PASS native Construct7 actual Director retired fresh Load cold current cast HP0 next frame original enemy reference release");

        load(ID, [Header(776), World(0, [Boss(false), Player(), Player(101),
            Actor(30, 0x22A3, center, subKind: 5)], true),
            World(1, [Player(point: center + Vector3.UnitX * 600)]), World(1.5, []),
            World(2, [Player()]), World(3, [])]);
        Seek(.2); Check(Enemies().Length == 2, "Construct7 precombat populated group before distance unload");
        Seek(1.6); Update();
        Check(Read(Model(), "Primary") == null && ((IDictionary)Read(Model(), "ridoranaEnemies")!).Count == 0
            && previews().Length == 0, "Construct7 precombat distance unload and following frame release original groups");
        Seek(2.1); Check(Enemies().Length == 2 && !(bool)Read(Model(), "Active")!,
            "Construct7 return fresh module drawing cold groups before combat");
        Release();
        Console.WriteLine("PASS native Construct7 actual precombat distance unload next frame original reference release return fresh Load");

        manager.SetScriptEnabled(OTHER, true);
        var otherCenter = new Vector3(800, 0, -400);
        load(ID, [Header(776), World(0, [Boss(), Player(point: (center + otherCenter) / 2), Player(101),
            Actor(2, 0x2253, otherCenter, subKind: 5, combat: true), Npc(action: 11362),
            Actor(30, 0x18D6, otherCenter, subKind: 5, cast: Cast(11324, 5, otherCenter, startedAt: 0))], true), World(1, [])]);
        Seek(.2); Check(dangers() == 2 && manager.Running.ContainsKey(OTHER), "Construct7 Yiazmat independent owners within source load distance");
        manager.SetScriptEnabled(ID, false); controller.Seek(.3); Check(dangers() == 1, "Construct7 teardown preserves Yiazmat");
        manager.SetScriptEnabled(ID, true); Seek(.2); Check(dangers() == 2, "Construct7 reverse Seek restores both owners");
        manager.SetScriptEnabled(OTHER, false); Seek(.3); Check(dangers() == 1, "Yiazmat teardown preserves Construct7");
        Release(); manager.SetScriptEnabled(OTHER, true);
        Console.WriteLine("PASS native Construct7 actual Yiazmat same territory two owners bidirectional teardown reverse Seek replay isolation");
    }
}
