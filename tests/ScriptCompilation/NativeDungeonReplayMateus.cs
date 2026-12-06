using System.Collections;
using System.Linq.Expressions;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMateusReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        RunAllianceStandardReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, mateus: true);
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        const string ID = "masterplayer.alliance.mateus";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var center = new Vector3(-320, 0, 240);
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
        object[] Match(string key) => previews().Where(p => Key(p).Contains(key)).ToArray();
        object[] Spiral() => previews().Where(p => Key(p).Contains("bozja/aoe/")).ToArray();
        object[] TowerItems() => Items(Read(Model(), "MateusTowerState")!, "Items");
        string? Text() => (string?)Read(Script(), "MechanicHintsText");
        object Boss(bool combat = true, ulong target = 0, object? cast = null, bool hp0 = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(1, 0x1F9B, center, combat: combat, subKind: 5, targetId: target, cast: cast, isEnemy: true))!;
            if (hp0) node["Hp"] = 0;
            return node;
        }
        object Player(ulong id = 100, Vector3? point = null, ushort? breathless = null, bool firstLow = false, bool dead = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, point ?? center + Vector3.UnitX * (id == 100 ? 10 : 15),
                subKind: 4, dead: dead))!;
            if (breathless != null)
            {
                var statuses = new JsonArray();
                if (firstLow) statuses.Add(JsonSerializer.SerializeToNode(new { Id = 1429u, Param = 4, SlotIndex = 0, ExpiresAt = Start.AddSeconds(-1) }));
                statuses.Add(JsonSerializer.SerializeToNode(new { Id = 1429u, Param = breathless.Value, SlotIndex = 59, ExpiresAt = Start.AddSeconds(-1) }));
                node["Statuses"] = statuses;
            }
            return node;
        }
        object Npc(ulong id, uint oid, Vector3? point = null, uint action = 0, ulong target = 100,
            bool dead = false, bool targetable = true, ulong? tether = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, point ?? center, .47f, target, 1));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            var node = JsonSerializer.SerializeToNode(Actor(id, oid, point ?? center, subKind: 5, targetId: target,
                cast: cast, dead: dead, targetable: targetable, isEnemy: true))!;
            if (tether != null) node["Tethers"] = JsonSerializer.SerializeToNode(new[] { new { Id = 8u, TargetId = tether.Value } });
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(734, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL },
                new { Slot = 1, EntityId = 101UL }, new { Slot = 2, EntityId = 102UL }]);
        string Animation(double at, ulong id, ushort p1, ushort p2) => JsonSerializer.Serialize(new
        {
            t = at, kind = "EObjAnimation", type = "PromeRotation.LogSystem.LogSystemEObjAnimationEvent",
            data = new { SourceId = id, Param1 = p1, Param2 = p2, Timestamp = Start.AddSeconds(at) },
        });
        string Director(double at, uint command) => JsonSerializer.Serialize(new { t = at, kind = "DirectorUpdate",
            type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent", data = new { Command = command, Timestamp = Start.AddSeconds(at) } });
        string NativeEffect(double at, ulong source, uint action, uint sequence) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionId = action, ActionType = 1, GlobalSequence = sequence, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Mateus real routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Update() => Script().GetType().BaseType!.GetMethod("OnUpdate", FLAGS)!.Invoke(Script(), [.01f]);
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Mateus replay has no executable host facing target action requests");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0 && TowerItemsFrom(model).Length == 0
                && Items(Read(model, "MateusKite")!, "Baits").Length == 0 && ((IDictionary)Read(model, "mateusEnemies")!).Count == 0,
                "Mateus owner geometry hints and original references released");
        }
        object[] TowerItemsFrom(object model) => Items(Read(model, "MateusTowerState")!, "Items");
        void Solver()
        {
            var snapshot = Snapshot();
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [center + Vector3.UnitX * 10, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("GridResolution")!.SetValue(options, .25f);
            ((object)options).GetType().GetProperty("ArenaSafetyMargin")!.SetValue(options, 0f);
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "Mateus actual solver reaches mixed tower safe hole");
        }

        load(ID, [Header(734), World(0, [Boss(false), Player(), Player(101)], true),
            World(1, [Npc(30, 0x1FA0, center + new Vector3(40, 0, -40)), Npc(31, 0x1F9C, center + Vector3.UnitZ * 40),
                Npc(32, 0x2062, center - Vector3.UnitX * 40), Npc(33, 0x1F9D)]), World(2, [], removed: [31]), World(3, [])]);
        Seek(.2); Check(Match("/mateus/enemy/").Length == 1, "Mateus precombat Primary and empty lazy groups");
        Seek(1.1);
        Check(Match("/mateus/enemy/").Select(p => (Vector3)Read(Read(p, "Geometry")!, "Position")!)
            .SequenceEqual(new[] { center, center + Vector3.UnitZ * 29.5f, center - Vector3.UnitX * 29.5f,
                center + new Vector3(29.5f, 0, -29.5f) }), "Mateus source draw group order square clamp excludes Totema");
        Seek(2.1); Check(Match("/mateus/enemy/").Length == 3, "Mateus destroy removes original draw enemy");
        Seek(.2); Check(Match("/mateus/enemy/").Length == 1, "Mateus inverse Seek resets lazy draw groups");
        Release();
        Console.WriteLine("PASS native Mateus actual precombat lazy enemy groups exact source order clamp Destroy reverse Seek");

        load(ID, [Header(734), World(0, [Boss(), Player(), Player(101), Npc(31, 0x1F9E, center - Vector3.UnitX * 4),
            Npc(32, 0x1EA1A1, center + Vector3.UnitX * 4)], true), Animation(1, 32, 4, 8),
            World(2, []), World(3, [Player(point: center + Vector3.UnitX * 5.5f), Player(101, center + Vector3.UnitX * 4),
                Player(102, center + Vector3.UnitX * 4)]), World(4, [Player(102, center + Vector3.UnitX * 4, dead: true)]),
            NativeEffect(5, 31, 10046, 1), World(6, [])]);
        Seek(2.1);
        Check(TowerItems().Length == 2 && TowerItems().Select(t => (float)Read(t, "Radius")!).SequenceEqual(new[] { 1f, 2f }),
            "Mateus actual mixed list holds distinct source radii");
        var complement = Items(Snapshot(), "DangerAreas").Single(a => Read(Read(a, "Geometry")!, "Kind")!.ToString() == "WorldPolygon");
        dynamic geometry = Read(complement, "Geometry")!;
        Check(!(bool)geometry.Contains(center + Vector3.UnitX * 5.5f, 0f)
            && (bool)geometry.Contains(center + Vector3.UnitX * 6.5f, 0f), "Mateus actual r2 safe region survives first r1 radius");
        Check(Items(Script(), "PredictedDamage").Length == 1 && (ulong)Read(Items(Script(), "PredictedDamage")[0], "Mask")! == 0,
            "Mateus actual empty joint damage mask retained");
        Solver();
        Seek(3.1); Check(Text()?.Contains("Soak the tower!") == true && Match("/mateus/tower/").Length == 2,
            "Mateus actual inside correct r2 gets non-risky soak and source tower outlines");
        Seek(4.1); Check(Text()?.Contains("Too few soakers") == true, "Mateus actual current death updates tower count");
        Seek(5.1); Check(TowerItems().Length == 1 && (float)Read(TowerItems()[0], "Radius")! == 2,
            "Mateus actual DreadTide removes first matching position across mixed list");
        Release();
        Console.WriteLine("PASS native Mateus actual mixed towers joint clock mask dynamic count outlines and real solver safe holes");

        var spiralEvents = new List<string> { Header(734), World(0, [Boss(), Player(), Player(101), Npc(31, 0x1F9E)], true) };
        for (uint i = 0; i < 227; ++i) spiralEvents.Add(NativeEffect(1 + i * .01, 1, 9780, i + 1));
        spiralEvents.Add(World(4, [])); spiralEvents.Add(NativeEffect(5, 1, 9780, 228)); spiralEvents.Add(World(6, []));
        load(ID, spiralEvents);
        Seek(.2); Check(Spiral().Length == 20 && Spiral().Count(p => (Vector4?)Read(p, "Color") == new Vector4(1, 0, 0, 1)) == 1,
            "Mateus actual spiral first twenty and red queried front");
        Seek(4.1); Check(Spiral().Length == 1 && Read(Spiral()[0], "Color") == null,
            "Mateus actual spiral final item is never promoted red");
        Seek(5.1); Check(Spiral().Length == 0 && Items(Read(Model(), "MateusSpiral")!, "Aoes").Length == 0,
            "Mateus actual exact 228 Effects reset queue and counter");
        Seek(.2); Check(Spiral().Length == 20, "Mateus actual reverse Seek rebuilds full spiral");
        Release();
        Console.WriteLine("PASS native Mateus actual spiral all 228 Effects first twenty last unpromoted exact reset reverse Seek");

        load(ID, [Header(734), World(0, [Boss(), Player(breathless: 5), Player(101), Npc(31, 0x1FA3, center + Vector3.UnitX * 2)], true),
            World(1, [Player(breathless: 9)]), World(2, [Player(breathless: 9, firstLow: true)]),
            World(3, [Player(point: center + Vector3.UnitX * 2, breathless: 11)]), World(4, [])]);
        Seek(.2); Check(previews().Count(p => (bool)Read(p, "Safe")! && !(bool)Read(p, "OutlineOnly")!) == 1
            && Text()?.Contains("Sprint") == true && Text()!.Contains("Stand in an air bubble!"), "Mateus actual safe Froth slot59 and Sprint diagnostic intent");
        Seek(2.1); Check(Text()?.Contains("Sprint") != true && dangers() == 0, "Mateus actual first low physical status wins over slot59");
        Seek(3.1); Check(Text()?.Contains("Stand in an air bubble!") == true && Text()!.Contains("Sprint"),
            "Mateus actual already inside retains source hint with extra above ten");
        Release();
        Console.WriteLine("PASS native Mateus actual Froth safe display physical slots dynamic deadline unconditional hint Sprint intent replay gate");

        load(ID, [Header(734), World(0, [Boss(), Player(), Player(101), Npc(31, 0x1FA3, center + Vector3.UnitZ * 4)], true),
            World(1, [Npc(20, 0x1FA2, action: 9792)]), World(2, [Player(point: center + Vector3.UnitX * 15)]),
            World(3, [Npc(20, 0x1FA2)]), World(4, [])]);
        Seek(1.1); Check(Match("/rush/").Length == 1 && Match("/mateus/snowpierce/froth/").Length == 1
            && Text()?.Contains("Bait away, avoid intersecting bubble hitboxes!") == true && Items(Script(), "PredictedDamage").Length == 1,
            "Mateus actual Snowpierce own rect bubble hitbox and target hint");
        var foreground = previews().Select(Key).Where(k => k.Contains("/rush/") || k.Contains("/mateus/snowpierce/froth/")).ToArray();
        Check(foreground.Length == 2 && foreground[0].Contains("/rush/") && foreground[1].Contains("/mateus/snowpierce/froth/"),
            "Mateus source base Snowpierce outline precedes Froth hitbox foreground");
        var before = (float)Read(Read(Match("/rush/").Single(), "Geometry")!, "Length")!;
        Seek(2.1); Check((float)Read(Read(Match("/rush/").Single(), "Geometry")!, "Length")! > before,
            "Mateus actual Snowpierce Update changes length from original target");
        Seek(3.1); Check(Match("/rush/").Length == 0 && Match("/mateus/snowpierce/froth/").Length == 0,
            "Mateus actual Snowpierce ordinary Finish clears own rect and bubble outlines");
        Release();
        Console.WriteLine("PASS native Mateus actual Snowpierce target rect length bubble outlines hints predictions ordinary Finish");

        load(ID, [Header(734), World(0, [Boss(), Player(), Player(101), Npc(31, 0x1FA6, tether: 100, targetable: false)], true),
            World(1, [Npc(31, 0x1FA6, tether: 100, dead: true, targetable: false)]),
            World(2, [Npc(31, 0x1FA6, tether: 100, targetable: false)]), World(3, [], removed: [31]), World(4, [])]);
        Seek(.2); Check(Match("/mateus/sphere/source").Length == 1 && dangers() == 1 && Text()?.Contains("Kite the add!") == true
            && Items(Script(), "PredictedDamage").Length == 0, "Mateus actual Sphere force highlights untargetable source only target avoid no prediction");
        Seek(1.1); Check(Match("/mateus/sphere/source").Length == 0 && dangers() == 0 && Text()?.Contains("Kite the add!") == true,
            "Mateus actual dead Sphere retains raw Kite hint");
        Seek(2.1); Check(Match("/mateus/sphere/source").Length == 1 && dangers() == 1, "Mateus Sphere revive original reference resumes");
        Seek(3.1); Check(Text()?.Contains("Kite the add!") != true && dangers() == 0, "Mateus actual Destroy unbinds Sphere original");
        Release();
        Console.WriteLine("PASS native Mateus actual Sphere cold tether untargetable source death revive Destroy raw hint and replay isolation");

        load(ID, [Header(734), World(0, [Boss(target: 101), Player(), Player(101), Npc(31, 0x1FA5, target: 100), Npc(32, 0x1F9D)], true),
            World(1, [Boss(target: 101, cast: Cast(999, 5, center, startedAt: 1))]),
            World(2, [Boss(target: 101)]), World(3, [], removed: [32]), World(4, [Npc(33, 0x1F9D)]), World(5, [])]);
        Seek(.2); Check(Match("/mateus/cleave/").Length == 2, "Mateus independent FinRays FlashFreeze foreground");
        Seek(1.1); Check(Match("/mateus/cleave/").Length == 1, "Mateus any boss cast hides FlashFreeze only");
        Seek(2.1); Check(Match("/mateus/cleave/").Length == 2, "Mateus raw cast removal resumes FlashFreeze");
        Seek(3.1); Check(Match("/mateus/cleave/").Length == 1, "Mateus last Totema Destroy event disables FlashFreeze");
        Seek(4.1); Check(Match("/mateus/cleave/").Length == 2, "Mateus Totema Created restores FlashFreeze");
        Release();
        Console.WriteLine("PASS native Mateus actual separate continuous cleaves raw cast suppression Totema toggle and target navigation");

        load(ID, [Header(734), World(0, [Boss(), Player(), Player(101), Npc(31, 0x1F9E)], true),
            Director(1, 0x40000005), Director(1.5, 0x40000011), World(2, []), World(3, [], removed: [1, 31]),
            World(4, [Boss(), Npc(32, 0x1F9E), Npc(20, 0x1FA2, action: 9792)]), World(5, [Boss(hp0: true)]), World(6, [])]);
        Seek(.2); Check(Spiral().Length == 20, "Mateus initial populated model");
        Seek(2.1); Check(previews().Length == 0 && TowerItems().Length == 0, "Mateus Director retired phase releases views");
        Seek(4.1); Check(Spiral().Length == 20, "Mateus fresh Load replays only current Created");
        Seek(5.1); Update(); Check(previews().Length == 0 && TowerItems().Length == 0
            && ((IDictionary)Read(Model(), "mateusEnemies")!).Count == 0
            && Items(Model(), "Rushes").Length == 0, "Mateus HP0 next frame fully releases references including unfinished Rush");
        Release();
        Console.WriteLine("PASS native Mateus actual Director retired fresh Load HP0 next frame reference and owner cleanup");

        // Exercise two actual production script instances with separate facades.
        // T734 currently has no second native encounter to pair through the catalog.
        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.Mateus", true)!;
        var actorType = assembly.GetType("MasterPlayer.Replay.ReplayActorState", true)!;
        var partyType = assembly.GetType("MasterPlayer.Replay.ReplayPartyMember", true)!;
        var hostType = assembly.GetType("MasterPlayer.Scripting.IScriptHostContext", true)!;
        var baseType = scriptType.BaseType!;
        var scriptBase = baseType.BaseType!;
        var now = Start.AddSeconds(1.1);
        var replay = true;
        var requests = 0;
        var clears = 0;
        var nativeActions = 0;
        var controlType = assembly.GetType("MasterPlayer.MechanicHost.MechanicFacingControl", true)!;
        var updateType = controlType.GetNestedType("UpdateRequest", BindingFlags.NonPublic)!;
        var parameters = updateType.GetMethod("Invoke")!.GetParameters().Select(p => Expression.Parameter(p.ParameterType, p.Name)).ToArray();
        var update = Expression.Lambda(updateType, Expression.Invoke(Expression.Constant((Action)(() => ++requests))), parameters).Compile();
        var controls = new List<IDisposable>();
        object Create(string name, params object?[] args) => Activator.CreateInstance(
            assembly.GetType("MasterPlayer.Scripting." + name, true)!, FLAGS, null, args, null)!;
        var optionsJson = new JsonSerializerOptions { IncludeFields = true };
        object Decode(object value)
        {
            var actor = JsonSerializer.Deserialize(JsonSerializer.Serialize(value), actorType, optionsJson)!;
            // Legal potential targets are actual enemy battle-character slots.
            if ((uint)Read(actor, "Oid")! != 0) actorType.GetProperty("ObjectIndex")!.SetValue(actor, (ushort)2);
            return actor;
        }
        var player = Decode(Player(breathless: 5));
        var actors = Array.CreateInstance(actorType, 4);
        actors.SetValue(Decode(Boss()), 0); actors.SetValue(player, 1);
        actors.SetValue(Decode(Npc(20, 0x233C, action: 9785)), 2);
        actors.SetValue(Decode(Npc(31, 0x1FA3, center + Vector3.UnitZ * 4)), 3);
        var party = Array.CreateInstance(partyType, 1);
        party.SetValue(Activator.CreateInstance(partyType, [0, "", 100UL]), 0);
        (object Script, Action Render, Action Clear) Instance(string prefix)
        {
            var script = Activator.CreateInstance(scriptType)!;
            var safe = Create("ScriptSafeZoneApi", prefix, prefix);
            var draw = Create("ScriptDrawApi", prefix, safe);
            var control = (IDisposable)Activator.CreateInstance(controlType, FLAGS, null,
                [update, (Action<string>)(_ => ++clears)], null)!;
            controls.Add(control);
            var hints = Create("ScriptHintsApi", (Func<bool>)(() => replay), null, control,
                (Action<bool, ulong[]>)((_, _) => ++nativeActions));
            var host = typeof(CatalogServiceProxy).GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)!
                .MakeGenericMethod(hostType).Invoke(null, [(Func<string, object?[], object?>)((name, _) => name switch
                {
                    "get_CurrentPlayer" => player, "get_CurrentPlayerId" => 100UL,
                    "get_CurrentTime" => now, "get_ReplayWorld" => null, "get_IsReplay" => replay,
                    "get_SafeZone" => safe, "get_Draw" => draw, "get_Hints" => hints, "IsMechanismEnabled" => true,
                    _ => throw new InvalidOperationException("Unexpected Mateus render host: " + name),
                })])!;
            scriptBase.GetProperty("Host")!.SetValue(script, host);
            var region = Read(script, "region")!;
            region.GetType().GetMethod("Synchronize", FLAGS)!.Invoke(region, [actors, party, 100UL, now, true, null, null, (ushort)281]);
            return (script, () => baseType.GetMethod("Render", FLAGS)!.Invoke(script, null),
                () => baseType.GetMethod("Clear", FLAGS)!.Invoke(script, null));
        }
        var settings = assembly.GetType("MasterPlayer.Settings.MasterPlayerSettings", true)!.GetProperty("Instance")!.GetValue(null)!;
        var smart = settings.GetType().GetField("EnableSmartMovement")!;
        var oldSmart = smart.GetValue(settings);
        var movementAllowed = ((object)runtime.Setting).GetType().GetProperty("MovementAllowed", FLAGS)!;
        var oldAllowed = movementAllowed.GetValue(runtime.Setting);
        var clock = runtimeObject.GetType().GetProperty("ReplayClock", FLAGS)!;
        var oldClock = clock.GetValue(runtimeObject);
        var first = Instance("mateus-owner-a/");
        var second = Instance("mateus-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => now));
            smart.SetValue(settings, true); movementAllowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 4 && previews().Any(p => Key(p).StartsWith("mateus-owner-a/"))
                && previews().Any(p => Key(p).StartsWith("mateus-owner-b/")), "Mateus actual independent instances publish both owners");
            first.Clear();
            Check(dangers() == 2 && previews().All(p => !Key(p).StartsWith("mateus-owner-a/"))
                && previews().Any(p => Key(p).StartsWith("mateus-owner-b/")), "Mateus first owner cleanup preserves second");
            // Recreate the retired model; no references or state are reused.
            first = Instance("mateus-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 2 && previews().All(p => !Key(p).StartsWith("mateus-owner-b/")),
                "Mateus reverse owner cleanup preserves first");
            Console.WriteLine("PASS native Mateus actual two script instances independent facade owners bidirectional geometry and drawing cleanup");
            replay = false; first.Render();
            Check(requests > 0 && (ulong)Read(first.Script, "PlannedTargetId")! != 0
                && (bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                $"Mateus live render publishes actual target and movement owner: requests={requests} target={Read(first.Script, "PlannedTargetId")} move={Read(runtime.Setting, "RuntimeMovementRequested")}");
            var beforeArr = requests;
            replay = true; first.Render();
            Check(requests == beforeArr && clears > 0 && nativeActions == 0 && dangers() == 2
                && (ulong)Read(first.Script, "PlannedTargetId")! != 0
                && ((string?)Read(first.Script, "MechanicHintsText"))?.Contains("Sprint") == true
                && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Mateus ARR host ReplayWorld null retains planning and Sprint intent while withdrawing execution");
            Console.WriteLine("PASS native Mateus actual live to ARR render boundary null ReplayWorld retains geometry target and Sprint intent clears PR and movement requests");
        }
        finally
        {
            first.Clear(); second.Clear();
            foreach (var control in controls) control.Dispose();
            smart.SetValue(settings, oldSmart); movementAllowed.SetValue(runtime.Setting, oldAllowed);
            clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0, "Mateus independent render owners completely released");
    }
}
