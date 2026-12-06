using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunUltimaAllianceReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        RunAllianceStandardReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, ultima: true);
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        const string P1 = "masterplayer.alliance.ultimap1";
        const string P2 = "masterplayer.alliance.ultimap2";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var center = new Vector3(600, 0, -600);
        var selected = P1;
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
        object Script() => Read(manager.Running[selected], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        string Key(object p) => (string)Read(p, "Id")!;
        object[] Aoes() => previews().Where(p => !Key(p).Contains("/ultima/") && !Key(p).EndsWith("bozja/arena")).ToArray();
        object[] Enemies() => previews().Where(p => Key(p).EndsWith("/ultima/enemy")).ToArray();
        object[] Priorities() => previews().Where(p => Key(p).Contains("/ultima/priority/")).ToArray();
        string? Text() => (string?)Read(Script(), "MechanicHintsText");
        DateTime[] Bombs() => (DateTime[])Read(Model(), "OzmaBomb")!;
        object Boss(bool combat = true, bool hp0 = false, ulong id = 1, uint? oid = null, Vector3? point = null)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, oid ?? (selected == P1 ? 0x2604u : 0x25A9u),
                point ?? center, subKind: 5, combat: combat))!;
            if (hp0) node["Hp"] = 0;
            return node;
        }
        object Player(ulong id = 100, bool bomb = false, bool dead = false, ulong target = 0, double expiry = 100, Vector3? point = null)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, point ?? center + Vector3.UnitX * (id == 100 ? 10 : 12),
                subKind: 4, dead: dead, targetId: target))!;
            if (bomb) node["Statuses"] = JsonSerializer.SerializeToNode(new[] {
                new { Id = 1072u, SourceId = 1UL, ExpiresAt = Start.AddSeconds(expiry), SlotIndex = 59 } });
            return node;
        }
        object Npc(ulong id = 20, uint action = 0, float total = 5, ulong target = 101, Vector3? point = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, .47f, target, 1));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(id, 0x233C, center, subKind: 5, cast: cast);
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(826, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Director(double at, uint command) => JsonSerializer.Serialize(new { t = at, kind = "DirectorUpdate",
            type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent", data = new { Command = command, Timestamp = Start.AddSeconds(at) } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(selected) && (string)manager.ErrorMessage == "",
                "Ultima real routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Render() => Script().GetType().BaseType!.GetMethod("Render", FLAGS)!.Invoke(Script(), null);
        void Update() => Script().GetType().BaseType!.GetMethod("OnUpdate", FLAGS)!.Invoke(Script(), [.01f]);
        var jsonOptions = (JsonSerializerOptions)assembly.GetType("MasterPlayer.Replay.ReplayJson")!
            .GetField("Options", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        void Apply(double at, IEnumerable<object> actors, bool update = true)
        {
            var world = Read(Script(), "ReplayWorld")!;
            var json = JsonNode.Parse(World(at, actors))!["data"]!.ToJsonString();
            world.GetType().GetMethod("Apply", FLAGS)!.Invoke(world,
                [JsonSerializer.Deserialize(json, assembly.GetType("MasterPlayer.Replay.ReplayWorldFrame")!, jsonOptions)!]);
            world.GetType().GetProperty("CurrentTime")!.SetValue(world, Start.AddSeconds(at));
            if (update) Update();
        }
        void RoutedEffect(double at)
        {
            var node = JsonNode.Parse(EffectEvent(at, 1, 999, 91))!["data"]!;
            var effect = JsonSerializer.Deserialize<LogSystemActionEffectEvent>(node.ToJsonString(), jsonOptions)!;
            var router = Items(controllerObject, "_routers").Single(t => (string)Read(t, "Item1")! == selected);
            var target = Read(router, "Item2")!;
            target.GetType().GetMethod("Raise")!.Invoke(target, [effect]);
            Check((int)controller.RouterErrorCount == 0, "Ultima real effect router callback");
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Ultima replay diagnostics never execute host controls");
            var model = Model();
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0 && ((IDictionary)Read(model, "ozmaPrevious")!).Count == 0,
                "Ultima all owner outputs and original sampled actors released");
        }

        var totals = new[] { 5f, 6f, 4f, 5.5f, 9f, 4f, 8f, 6f, 4f, 4f };
        object TimeNpc(int i) => Npc((ulong)(30 + i), i % 2 == 0 ? 14544u : 14545u, totals[i], point: center + Vector3.UnitX * i);
        load(P1, [Header(826), World(0, [Boss(), Player(), Player(101)], true),
            World(1, Enumerable.Range(0, 3).Select(TimeNpc)), World(2, Enumerable.Range(3, 7).Select(TimeNpc)),
            EffectEvent(3, 30, 14544, 1), World(4, [Npc(31)]), World(1000, []), World(1001, [])]);
        Seek(1.1);
        Check(Aoes().Length == 1 && dangers() == 1 && Items(Model(), "Casts").Length == 3,
            "Ultima TimeEruption unsorted prefix strict equality hides later earlier caster");
        Seek(2.1);
        Check(Aoes().Length == 4 && dangers() == 4 && Items(Model(), "Casts").Length == 10,
            "Ultima TimeEruption expected9 threshold sort first group only");
        Seek(3.1); Check(Items(Model(), "Casts").Length == 10, "Ultima actual Effect does not consume timewindow");
        Seek(4.1); Check(Items(Model(), "Casts").Length == 9, "Ultima hidden caster ordinary Finish consumes its identity");
        Seek(1000); Check(Aoes().Length == 4 && Items(Model(), "Casts").Length == 9, "Ultima no TTL deletion");
        Seek(1.1); Check(Aoes().Length == 1, "Ultima reverse Seek restores unsorted list");
        Release();
        Console.WriteLine("PASS native Ultima actual TimeEruption strict prefix hidden first group threshold sort Effect Finish no TTL reverse Seek");

        foreach (var id in new[] { P1, P2 })
        {
            selected = id;
            var outside = center + new Vector3(34, 0, -32);
            load(id, [Header(826), World(0, [Boss(false, point: outside), Player(), Player(101), Npc(action: 14491)], true),
                World(1, [Boss()]), World(2, [Player(101, dead: true)]), World(3, [Player(101)]),
                World(4, [], removed: [101]), World(5, [Player(101)]), World(6, [Npc()]), World(7, [])]);
            Seek(.2);
            Check(Enemies().Length == 1 && Priorities().Length == 0
                && (Vector3)Read(Read(Enemies()[0], "Geometry")!, "Position")! == center + new Vector3(30, 0, -30),
                "Ultima precombat Primary only source square clamp");
            Seek(1.1);
            Check(Aoes().Length == 1 && Priorities().Length == 1 && Items(Script(), "PredictedDamage").Length == 0
                && (Vector4?)Read(Priorities()[0], "Color") == new Vector4(1, 0, 0, 1), "Ultima spread original red Danger no prediction");
            Seek(2.1); Check(Priorities().Length == 0 && Aoes().Length == 0 && Items(Model(), "Casts").Length == 1,
                "Ultima death hides stored spread");
            Seek(3.1); Check(Priorities().Length == 1 && Aoes().Length == 1, "Ultima revive restores original target");
            Seek(5.1); Check(Priorities().Length == 0, "Ultima same ID new Actor does not inherit original priority");
            Seek(6.1); Check(Aoes().Length == 0 && Priorities().Length == 0, "Ultima normal Finish consumes original targetID");
            Release();
            Console.WriteLine($"PASS native Ultima actual {id} precombat square Primary original Spread death revive replacement Finish");
        }

        selected = P2;
        load(P2, [Header(826), World(0, [Boss(false), Player(bomb: true), Player(101)], true),
            World(1, [Boss()]), World(2, []), World(3, [Player(bomb: true, dead: true)]), World(4, []), World(5, [Player()]), World(6, [])]);
        Seek(2.1);
        Check(Bombs()[0] == Start.AddSeconds(100) && Text()?.Contains("Stop everything!") == true && Text()?.Contains("Pyretic") == true,
            "Ultima actual cold physical slot59 and prepared diagnostic");
        Apply(3, [Player(bomb: true, dead: true)]);
        Check(Bombs()[0] == default && Text()?.Contains("Stop everything!") != true && Text()?.Contains("Pyretic") == true,
            "Ultima AI sees mode before first dead query clears and second public query");
        Apply(4.1, []); Check(Text()?.Contains("Pyretic") != true, "Ultima next AI publication clears old mode");
        Seek(2.1); Seek(5.1); Check(Bombs()[0] == default, "Ultima real Lose");
        Release();
        Console.WriteLine("PASS native Ultima actual Cataclysm cold slot59 AI before death two hints queries real Lose reverse Seek");

        var settings = assembly.GetType("MasterPlayer.Settings.MasterPlayerSettings")!.GetProperty("Instance")!.GetValue(null)!;
        var radar = settings.GetType().GetField("EnableRadar")!;
        var overlay = settings.GetType().GetField("EnableRadarOverlay")!;
        var savedRadar = radar.GetValue(settings); var savedOverlay = overlay.GetValue(settings);
        try
        {
            load(P2, [Header(826), World(0, [Boss(), Player(bomb: true), Player(101)], true), World(1, []), World(10, [])]);
            Seek(.3);
            radar.SetValue(settings, false); overlay.SetValue(settings, false);
            Apply(1.1, [Player(bomb: true, dead: true)]);
            Check(Bombs()[0] != default && Text()?.Contains("Stop everything!") != true, "Ultima both sleeping views do not consume death");
            overlay.SetValue(settings, true); Render();
            Check(Bombs()[0] != default, "Ultima ordinary event redraw cannot preempt Framework AI");
            Update();
            Check(Bombs()[0] == default && Text()?.Contains("Stop everything!") != true && Text()?.Contains("Pyretic") == true,
                "Ultima overlay-only Framework keeps source two-query order");
            Update(); Check(Text()?.Contains("Pyretic") != true, "Ultima subsequent frame normal mode");
            Seek(.3);
            Apply(1.1, [Player(bomb: true, dead: true)], update: false);
            RoutedEffect(1.1);
            Check(Bombs()[0] != default && !(bool)Read(Read(((IDictionary)Read(Model(), "Actors")!)[100UL]!, "Actor")!, "Dead")!,
                "Ultima real routed Effect Scan(false) leaves changed death snapshot pending");
            Update();
            Check(Bombs()[0] == default && Text()?.Contains("Stop everything!") != true && Text()?.Contains("Pyretic") == true,
                "Ultima next Framework installs pending death then captures AI before clear");
            Release();
        }
        finally { radar.SetValue(settings, savedRadar); overlay.SetValue(settings, savedOverlay); }
        Console.WriteLine("PASS native Ultima actual Cataclysm sleeping views event redraw overlay Framework diagnostics consumption order");

        load(P2, [Header(826), World(0, [Boss(), Player(bomb: true), Player(101)], true), World(1, []), World(10, [])]);
        Seek(0); Update();
        Check(Bombs()[0] == Start.AddSeconds(100), $"Ultima exact integer-clock initial activation actual={Bombs()[0]:O}");
        Apply(1, [Player(bomb: true, expiry: 101)]);
        Check(Bombs()[0] == Start.AddSeconds(100), $"Ultima <=1d snapshot refresh does not publish Gain actual={Bombs()[0]:O}");
        Apply(2, [Player(bomb: true, expiry: 102.00001)]);
        var normalizedExpiry = Start.AddSeconds(2).AddSeconds((float)(Start.AddSeconds(102.00001) - Start.AddSeconds(2)).TotalSeconds);
        Check(Bombs()[0] == normalizedExpiry, "Ultima >1d snapshot publishes Gain at exact float normalized clock");
        Apply(3, [Player(bomb: true, expiry: 2000)]);
        Check(Text()?.Contains("Stop everything!") != true && Text()?.Contains("Pyretic") == true,
            "Ultima far Activation outside text window still diagnostic");
        Apply(4, [Player(bomb: true, dead: true, expiry: 2000)]);
        Check(Bombs()[0] == default && Text()?.Contains("Stop everything!") != true && Text()?.Contains("Pyretic") == true,
            "Ultima dead slot clears even outside 1000s text window");
        Apply(5, [Player()]);
        Apply(6, [Player(bomb: true, expiry: 2000)]);
        Apply(2001, [Player(bomb: true, expiry: 2000)]);
        Check(Bombs()[0] != default && Text()?.Contains("Stop everything!") == true, "Ultima natural expiry without Lose retained");
        Release();
        Console.WriteLine("PASS native Ultima actual Cataclysm physical expiry <=1 delta >1 Gain 1000s window no timeout");

        load(P2, [Header(826), World(0, [Boss(), Player(bomb: true), Player(101), Npc(action: 14504)], true),
            Director(1, 0x40000005), Director(1.5, 0x40000011), World(2, []), World(3, [], removed: [1]),
            World(4, [Boss()]), World(5, [Boss(hp0: true)]), World(6, [])]);
        Seek(.2); Check(Bombs()[0] != default && Aoes().Length == 1, "Ultima lifecycle active");
        var retired = Model();
        Seek(2.1); Check(Bombs().All(t => t == default) && ((IDictionary)Read(retired, "ozmaPrevious")!).Count == 0
            && !(bool)Read(Model(), "Active")! && Aoes().Length == 0, "Ultima Director clears sampled original actors without resurrection");
        Seek(4.1); Check(Bombs()[0] != default && Aoes().Length == 1, "Ultima fresh Load replays current status and cast");
        Seek(5.1); Check(Bombs().All(t => t == default) && ((IDictionary)Read(Model(), "ozmaPrevious")!).Count == 0
            && (bool)Read(Model(), "Completed")! && previews().Length == 0, "Ultima HP0 retirement releases private states");
        Update();
        Check(((IDictionary)Read(Model(), "ozmaPrevious")!).Count == 0, "Ultima retired next frame does not resample original actors");
        Release();
        Console.WriteLine("PASS native Ultima actual Director fresh Load cold status HP0 completion original Actor release");

        manager.SetScriptEnabled(P1, true);
        load(P2, [Header(826), World(0, [Boss(), Boss(id: 2, oid: 0x2604), Player(), Player(101), Npc(action: 14490)], true), World(1, [])]);
        Seek(.2); Check(dangers() == 2 && manager.Running.ContainsKey(P1), "Ultima phases independent owners consume same AID");
        manager.SetScriptEnabled(P2, false); controller.Seek(.3); Check(dangers() == 1, "Ultima P2 stop keeps P1 owner");
        manager.SetScriptEnabled(P2, true); Seek(.2); Check(dangers() == 2, "Ultima reverse Seek restores both owners");
        manager.SetScriptEnabled(P1, false); Seek(.3); Check(dangers() == 1, "Ultima P1 stop keeps P2 owner");
        Release(); manager.SetScriptEnabled(P1, true);
        Console.WriteLine("PASS native Ultima actual two phase owners shared AID independent bidirectional stop reverse Seek");
    }
}
