using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunRhalgrDestroyerBridgeRetained(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        var assembly = runtimeObject.GetType().Assembly;
        var candidate = assembly.GetType("MasterPlayer.Scripts.Alliance.RhalgrDestroyer", true)!;
        Check(candidate.GetConstructor(Type.EmptyTypes) == null
            && !candidate.GetCustomAttributes(false).Any(a => a.GetType().Name == "MechanicScriptAttribute"),
            "Pending Rhalgr candidate must remain undiscovered.");
        Check(!(bool)assembly.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog", true)!
            .GetMethod("Owns", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [1054u, 0x38D6u])!,
            "Pending Rhalgr must retain the BMR consumer.");
        dynamic manager = managerObject;
        Check(!(bool)manager.IsScriptEnabled("masterplayer.alliance.rhalgrdestroyer"),
            "Pending Rhalgr candidate must not be enabled by default.");
        Console.WriteLine("PASS pending RhalgrDestroyer retains bridge without discovered or default native entry");
    }

    private static void RunRhalgrDestroyerReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.rhalgrdestroyer";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = plugin.GetType().GetProperty("AoeVisibility", FLAGS)!.GetValue(plugin)!;
        var center = new Vector3(-22.249f, 0, 270.83002f);
        Check((bool)assembly.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog", true)!
            .GetMethod("Owns", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [1054u, 0x38D6u])!,
            "RhalgrDestroyer actual ownership at source primary OID");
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
        object[] Match(string key) => previews().Where(p => ((string)Read(p, "Id")!).Contains(key)).ToArray();
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!
            .Invoke(visibility, null)!).Cast<object>()
            .Where(p => ((string)Read(p, "Id")!).Contains("/destroyer/knockback")).ToArray();
        object Npc(ulong id = 1, uint action = 0, double at = 0, Vector3? point = null,
            bool combat = true, bool dead = false, ulong target = 100, uint? oid = null)
        {
            var position = point ?? center;
            var location = position;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, location, .731f, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return JsonSerializer.SerializeToNode(Actor(id, oid ?? (id == 1 ? 0x38D6u : 0x233Cu),
                position, cast: cast, subKind: 5, combat: combat, isEnemy: true, dead: dead))!;
        }
        object Player(ulong id = 100, Vector3? point = null, bool immune = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, point ?? center, subKind: 4))!;
            if (immune) node["Statuses"] = JsonSerializer.SerializeToNode(new[]
                { new { Id = 1209u, Param = 0, SourceId = id, ExpiresAt = Start.AddSeconds(100), SlotIndex = 59 } });
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(1054, at, actors, full, removed,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 23, EntityId = 101UL }]);
        string Effect(double at, uint action, Vector3 point, ulong source = 20) => JsonSerializer.Serialize(new {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionId = action, ActionType = 1, GlobalSequence = (uint)(at * 1000),
                TargetPosition = new { point.X, point.Y, point.Z }, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "RhalgrDestroyer real routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "RhalgrDestroyer replay no execution requests");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Read(model, "DestroyerTimeline") == null && Items(model, "Casts").Length == 0
                && Items(Read(model, "DestroyerShards")!, "Aoes").Length == 0
                && Items(Read(model, "DestroyerShock")!, "Entries").Length == 0,
                "RhalgrDestroyer owner releases boundary queues component state and execution");
        }
        foreach (var action in new uint[] { 28847, 28848, 28854, 29460, 28857, 28859, 28858 })
        {
            load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101)], true),
                World(1, [Npc(20, action, 1, center + Vector3.UnitX * 4)]),
                World(20, []), World(21, [Npc(20)]), World(22, [])]);
            Seek(1.1);
            Check(Match("/aoe/").Length + Match("/spread/").Length == 1 && dangers() == 1,
                "Rhalgr actual geometry and one solver area " + action + " previews=" + previews().Length + " dangers=" + dangers());
            Seek(20);
            Check(Match("/aoe/").Length + Match("/spread/").Length == 1, "Rhalgr no invented timeout " + action);
            Seek(21.1);
            Check(Match("/aoe/").Length + Match("/spread/").Length == 0, "Rhalgr ordinary watched Finish " + action);
            Release();
            Console.WriteLine("PASS native RhalgrDestroyer actual ordinary geometry raw clock Finish owner " + action);
        }
        load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101, center + Vector3.UnitZ * 10)], true),
            World(1, [Npc(20, 28852, 1, target: 101)]), Effect(2, 28852, center),
            World(3, [Npc(20)]), World(4, [])]);
        Seek(1.1);
        var marker = Match("/destroyer/priority/23").Single();
        var damage = Items(Script(), "PredictedDamage").Single();
        Check((Vector4?)Read(marker, "Color") == new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1)
            && (float)Read(Read(marker, "Geometry")!, "Radius")! == .5f
            && (ulong)Read(damage, "Mask")! == 1UL << 23 && (string)Read(damage, "Type")! == "Tankbuster",
            "Rhalgr Party23 native bait target damage and marker");
        Seek(2.1); Check(Match("/destroyer/priority/23").Length == 1, "Rhalgr bait actual Effect does not consume");
        Seek(3.1); Check(Match("/destroyer/priority/23").Length == 0, "Rhalgr bait ordinary Finish consumes");
        Release();
        Console.WriteLine("PASS native RhalgrDestroyer actual Bolt Party23 tankbuster original bait priority and Finish");

        load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101, center + Vector3.UnitZ * 5)], true),
            World(1, [Npc(20, 28852, 1, target: 101), Npc(21, 28858, 1, target: 101)]),
            World(1.5, []), World(2, []), World(3, [])]);
        Seek(1.1);
        foreach (var component in new[] { "DestructiveBolt", "LightningStorm" })
        {
            var model = Model();
            model.GetType().GetMethod("ResetDestroyer", FLAGS)!.Invoke(model, [component]);
            Seek(component == "DestructiveBolt" ? 1.6 : 2.1);
            var priority = Match("/destroyer/priority/23");
            Check(priority.Length == 1 && (Vector4?)Read(priority[0], "Color") == new Vector4(1, 0, 0, 1),
                "Rhalgr actual highest player priority survives both component orders");
        }
        Release();
        Console.WriteLine("PASS native RhalgrDestroyer actual one red highest priority marker across both Reset orders");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            World(1, [Npc(20, 28847, 1)]), World(2, [Npc(21, 28848, 2, center + Vector3.UnitX * 10)]),
            World(3, [Npc(20)]), World(4, [])]);
        Seek(2.1); Check(Match("/aoe/").Length == 1, "Rhalgr Hand Start replaces single list");
        Seek(3.1); Check(Match("/aoe/").Length == 0 && (int)Read(Read(Model(), "DestroyerHand")!, "NumCasts")! == 1,
            "Rhalgr older source Finish clears newer source warning");
        Release();
        Console.WriteLine("PASS native RhalgrDestroyer actual Hand last Start older caster Finish shared queue");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            World(1, [Npc(20, 29147, 1)]), World(2, [Npc(21, 29152, 2)]),
            Effect(3, 29149, center), World(4, [])]);
        Seek(2.1); Check(Match("/aoe/").Length == 18 && dangers() == 18, "Rhalgr E W fixed ordered shard snapshots");
        Seek(3.1); Check(Match("/aoe/").Length == 18 && (int)Read(Read(Model(), "DestroyerShards")!, "NumCasts")! == 1,
            "Rhalgr unlocated real Effect increments without fake removal");
        Seek(1.1); Check(Match("/aoe/").Length == 9, "Rhalgr reverse Seek rebuilds first shard batch only");
        Release();
        Console.WriteLine("PASS native RhalgrDestroyer actual Shards ordered east west append actual Effect and reverse Seek");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            World(1, [Npc(70, point: center + new Vector3(0, 12, 0), oid: 0x38D9)]),
            World(2, [Npc(70, 28851, 2, center + Vector3.UnitZ * 9, oid: 0x38D9)]),
            Effect(3, 28851, center, 70), World(4, [], removed: [70]),
            World(5, [Npc(71, point: center, oid: 0x38D9)]), World(6, [], removed: [71]), World(7, [])]);
        Seek(1.1); Check(Match("/aoe/").Length == 1, "Rhalgr Created publishes without a cast");
        var original = Read(Match("/aoe/").Single(), "Geometry")!;
        Seek(2.1);
        Check((Vector3)Read(Read(Match("/aoe/").Single(), "Geometry")!, "Position")!
            == (Vector3)Read(original, "Position")!, "Rhalgr Created warning locks position");
        Seek(3.1); Check(Match("/aoe/").Length == 1, "Rhalgr Shock actual Effect only counts");
        Seek(4.1); Check(Match("/aoe/").Length == 0 && (int)Read(Read(Model(), "DestroyerShock")!, "NumCasts")! == 0,
            "Rhalgr cast Destroy routes Finish then resets count");
        Seek(6.1); Check(Match("/aoe/").Length == 1, "Rhalgr no-cast Destroy preserves warning");
        Release();
        Console.WriteLine("PASS native RhalgrDestroyer actual Shock Created locked snapshot Effect count physical Destroy sequence");

        var beaconSolverFailures = new List<string>();
        foreach (var immune in new[] { false, true })
        {
            var origin = new Vector3(-1, 0, 268.5f);
            load(ID, [Header(1054), World(0, [Npc(), Player(immune: immune)], true),
                World(1, [Npc(20, 28856, 1, origin)]), World(2, [Npc(20)]),
                World(3, [Npc(70, point: new(2, 0, 280), oid: 0x38D9, dead: true)]),
                World(4, [], removed: [70]), World(5, [])]);
            Seek(1.1);
            Check(dangers() == 1 && Lines().Length == 1,
                $"Rhalgr exact complement and safe wall line even with status59: dangers={dangers()} lines={Lines().Length}");
            var snapshot = Snapshot();
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [center, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("GridResolution")!.SetValue(options, .25f);
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            var target = (Vector3?)result.TargetPosition;
            var nav = Items(Snapshot(), "DangerAreas").Single();
            var entersChannel = (bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")! && target.HasValue
                && !(bool)Read(nav, "Geometry")!.GetType().GetMethod("Contains")!.Invoke(Read(nav, "Geometry"), [target.Value, 0f])!;
            if (!entersChannel)
            {
                beaconSolverFailures.Add($"immune={immune}: {result.Status}/{target}");
                // Diagnose the existing solver contract; these experiments never
                // replace the required default-margin result below.
                foreach (var margin in new[] { .25f, 0f })
                {
                    ((object)options).GetType().GetProperty("HardSafetyMargin")!.SetValue(options, margin);
                    ((object)options).GetType().GetProperty("ArenaSafetyMargin")!.SetValue(options, .5f);
                    dynamic diagnostic = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
                    Console.WriteLine($"DIAGNOSTIC Rhalgr Beacon margin={margin} resolution=.25 immune={immune} status={diagnostic.Status} target={diagnostic.TargetPosition}");
                }
            }
            Seek(2.1); Check(dangers() == 1 && Lines().Length == 1,
                "Rhalgr KB persists after ordinary Finish");
            Seek(3.1); Check(dangers() == 2, "Rhalgr dead orb current channel plus Created shock");
            Seek(4.1); Check(dangers() == 2, "Rhalgr orb Destroy restores two channels and retains no-cast Shock");
            Release();
        }
        Console.WriteLine("PASS native RhalgrDestroyer actual permanent Beacon output physical59 ignored immunity and lazy orb");

        load(ID, [Header(1054), World(0, [Npc(combat: false), Player()], true),
            World(1, [Npc(action: 28837, at: 1)]), World(2, [Npc()]), World(3, [Npc(dead: true)]), World(4, [])]);
        object? Timeline() => Script().GetType().GetMethod("GetTimeline")!.Invoke(Script(), null);
        Seek(.1); Check(Timeline() == null, "Rhalgr pre-pull public timeline absent");
        Seek(1.1); Check((uint)Read(Items(Timeline()!, "Entries")[0], "StateId")! == 1,
            "Rhalgr public timeline exposes real first cast end");
        Seek(2.1); Check((uint)Read(Items(Timeline()!, "Entries")[0], "StateId")! == 0x10000,
            "Rhalgr public timeline moves after primary Finish");
        Seek(3.1); Check(Timeline() == null && dangers() == 0 && Match("/aoe/").Length == 0, "Rhalgr death withdraws all outputs");
        Release();
        Console.WriteLine("PASS native RhalgrDestroyer actual public timeline cold pull primary Finish and death");
        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.RhalgrDestroyer", true)!;
        var actorType = assembly.GetType("MasterPlayer.Replay.ReplayActorState", true)!;
        var partyType = assembly.GetType("MasterPlayer.Replay.ReplayPartyMember", true)!;
        var hostType = assembly.GetType("MasterPlayer.Scripting.IScriptHostContext", true)!;
        var baseType = scriptType.BaseType!;
        var now = Start.AddSeconds(1);
        var replay = true;
        object Create(string name, params object?[] args) => Activator.CreateInstance(
            assembly.GetType("MasterPlayer.Scripting." + name, true)!, FLAGS, null, args, null)!;
        object Decode(object value) => JsonSerializer.Deserialize(JsonSerializer.Serialize(value), actorType,
            new JsonSerializerOptions { IncludeFields = true })!;
        var playerActor = Decode(Player());
        var actors = Array.CreateInstance(actorType, 3);
        actors.SetValue(Decode(Npc()), 0); actors.SetValue(playerActor, 1); actors.SetValue(Decode(Npc(20, 28854)), 2);
        var party = Array.CreateInstance(partyType, 1);
        party.SetValue(Activator.CreateInstance(partyType, [0, "", 100UL]), 0);
        (Action Render, Action Clear) Instance(string prefix)
        {
            var script = Activator.CreateInstance(scriptType)!;
            var safeZone = Create("ScriptSafeZoneApi", prefix, prefix);
            var draw = Create("ScriptDrawApi", prefix, safeZone);
            var hints = Create("ScriptHintsApi", (Func<bool>)(() => replay), null, null, null);
            var host = typeof(CatalogServiceProxy).GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)!
                .MakeGenericMethod(hostType).Invoke(null, [(Func<string, object?[], object?>)((name, _) => name switch
                {
                    "get_CurrentPlayer" => playerActor, "get_CurrentPlayerId" => 100UL, "get_CurrentTime" => now,
                    "get_ReplayWorld" => null, "get_IsReplay" => replay, "get_SafeZone" => safeZone, "get_Draw" => draw,
                    "get_Hints" => hints, "IsMechanismEnabled" => true,
                    _ => throw new InvalidOperationException("Unexpected RhalgrDestroyer render host " + name),
                })])!;
            baseType.BaseType!.GetProperty("Host")!.SetValue(script, host);
            var region = Read(script, "region")!;
            region.GetType().GetMethod("Synchronize", FLAGS)!.Invoke(region, [actors, party, 100UL, Start, true, null, null, (ushort)866]);
            region.GetType().GetMethod("Update", FLAGS)!.Invoke(region, [now, false]);
            return (() => baseType.GetMethod("Render", FLAGS)!.Invoke(script, null),
                () => baseType.GetMethod("Clear", FLAGS)!.Invoke(script, null));
        }
        var settings = assembly.GetType("MasterPlayer.Settings.MasterPlayerSettings", true)!.GetProperty("Instance")!.GetValue(null)!;
        var smart = settings.GetType().GetField("EnableSmartMovement")!;
        var oldSmart = smart.GetValue(settings);
        var allowed = ((object)runtime.Setting).GetType().GetProperty("MovementAllowed", FLAGS)!;
        var oldAllowed = allowed.GetValue(runtime.Setting);
        var clock = runtimeObject.GetType().GetProperty("ReplayClock", FLAGS)!;
        var oldClock = clock.GetValue(runtimeObject);
        var first = Instance("destroyer-owner-a/");
        var second = Instance("destroyer-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => now));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 2 && Match("/aoe/").Length == 2 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "RhalgrDestroyer independent owner planning during ARR null ReplayWorld");
            first.Clear(); Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("destroyer-owner-a/")),
                "RhalgrDestroyer first clear preserves second owner");
            first = Instance("destroyer-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("destroyer-owner-b/")),
                "RhalgrDestroyer reverse clear preserves first owner");
            replay = false; first.Render();
            Check((bool)Read(runtime.Setting, "RuntimeMovementRequested")!, "RhalgrDestroyer live owner requests handoff");
            replay = true; first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "RhalgrDestroyer live to ARR withdraws execution while retaining planning");
        }
        finally
        {
            first.Clear(); second.Clear();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed); clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0 && Read(Snapshot(), "ArenaBoundary") == null, "RhalgrDestroyer both owners released");
        Console.WriteLine("PASS native RhalgrDestroyer actual dual owners both clear orders live to ARR execution isolation");
        Check(beaconSolverFailures.Count == 0,
            "Rhalgr actual solver enters exact narrow safe channel with default safety margins: " + string.Join("; ", beaconSolverFailures));
    }
}
