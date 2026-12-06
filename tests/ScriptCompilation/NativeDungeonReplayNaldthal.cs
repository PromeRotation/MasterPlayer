using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunNaldthalReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.naldthal";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = plugin.GetType().GetProperty("AoeVisibility", FLAGS)!.GetValue(plugin)!;
        var center = new Vector3(750, 0, -750);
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
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        object? Timeline() => Script().GetType().GetMethod("GetTimeline")!.Invoke(Script(), null);
        object Npc(ulong id = 1, uint action = 0, double at = 0, Vector3? point = null,
            bool combat = true, bool dead = false, ulong target = 100, uint? oid = null,
            bool tether = false, bool targetable = true)
        {
            var position = point ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, position, .731f, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(id, oid ?? (id == 1 ? 0x3903u : 0x233Cu), position, cast: cast,
                subKind: 5, combat: combat, isEnemy: true, dead: dead, targetable: targetable, rotation: .731f,
                objectIndex: id == 1 ? (ushort)2 : id == 70 ? (ushort)4 : (ushort)6,
                tethers: tether ? [new { Id = 12u, TargetId = 1UL }] : []);
        }
        object Player(ulong id = 100, Vector3? point = null, bool immune = false, uint job = 24,
            bool dead = false, ushort? weight = null)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, point ?? center, subKind: 4, classJob: job, dead: dead))!;
            var statuses = new JsonArray();
            if (immune) statuses.Add(JsonSerializer.SerializeToNode(new
                { Id = 1209u, Param = 0, SourceId = id, ExpiresAt = Start.AddSeconds(100), SlotIndex = 59 }));
            if (weight.HasValue) statuses.Add(JsonSerializer.SerializeToNode(new
                { Id = 3558u, Param = weight.Value, SourceId = id, ExpiresAt = Start.AddSeconds(100), SlotIndex = 58 }));
            node["Statuses"] = statuses;
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false, int members = 2)
            => Frame(1054, at, actors, full, party: members == 2
                ? [new { Slot = 0, EntityId = 100UL }, new { Slot = 23, EntityId = 101UL }]
                : Enumerable.Range(0, members).Select(i => new { Slot = i, EntityId = 100UL + (ulong)i }).ToArray());
        string Effect(double at, uint action, ulong target = 0, ulong source = 20) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionId = action, ActionType = 1, MainTargetId = target,
                GlobalSequence = (uint)(at * 1000), Targets = new[] { 100UL }, Timestamp = Start.AddSeconds(at) },
        });
        string Icon(double at, ulong source, ulong target) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = source, TargetId = target, MarkerId = 340u, Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Naldthal routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Naldthal MP replay suppresses execution requests");
            stop();
            Check(previews().Length == 0 && Lines().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Read(model, "NaldthalTimeline") == null && Items(model, "Casts").Length == 0
                && Items(Read(model, "NaldthalCones")!, "Baits").Length == 0
                && Items(Read(model, "NaldthalOrder")!, "Mechanics").Length == 0
                && Items(Read(model, "NaldthalScales")!, "Weights").Length == 0,
                "Naldthal owner releases arena all component queues timeline and execution");
        }
        Vector3 Solve(Vector3 from, Func<Vector3, bool> safe, string label)
        {
            var snapshot = Snapshot();
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [from, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("GridResolution")!.SetValue(options, .25f);
            Check((float)Read((object)options, "HardSafetyMargin")! == .5f, "Naldthal default solver margin retained");
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            var target = (Vector3?)result.TargetPosition;
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")! && target.HasValue
                && safe(target.Value), "Naldthal real solver " + label + " " + result.Status + "/" + target);
            return target!.Value;
        }
        Check((bool)assembly.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog", true)!
            .GetMethod("Owns", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [1054u, 0x3903u])!,
            "Naldthal ownership exact primary OID");
        foreach (var action in new uint[] { 29368, 29370, 28944, 28970, 29607, 29609, 29606, 29608 })
        {
            load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101)], true),
                World(1, [Npc(20, action, 1)]), World(20, []), World(21, [Npc(20)]), World(22, [])]);
            Seek(1.1);
            var expected = action is 29606 or 29608 ? 0 : 1;
            Check(Match("/aoe/").Length == expected && dangers() == expected,
                "Naldthal real/fake standard and Heat " + action);
            Seek(20); Check(Match("/aoe/").Length == expected, "Naldthal no timeout deletion " + action);
            Seek(21.1); Check(Match("/aoe/").Length == 0, "Naldthal ordinary Finish " + action);
            Release();
            Console.WriteLine("PASS native Naldthal actual standard Heat raw clock no timeout ordinary Finish " + action);
        }
        load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101, center + Vector3.UnitX * 7)], true),
            World(1, [Npc(20, 29610, 1)]), Icon(1.1, 101, 100),
            World(2, [Player(101, center + Vector3.UnitX * 9, dead: true)]),
            World(3, [Npc(21, 29639, 3, center + Vector3.UnitX * 5)]),
            World(4, [Npc(21)]), World(5, [])]);
        Seek(1.2);
        var pit = Match("/bait/DeepestPit/").Single();
        Check((float)Read(Read(pit, "Geometry")!, "Radius")! == 6
            && Match("/priority/23").Length == 1 && Match("/priority/0").Length == 0,
            "Naldthal Pit Icon uses event Actor ignores TargetID");
        Seek(2.1);
        pit = Match("/bait/DeepestPit/").Single();
        Check((Vector3)Read(Read(pit, "Geometry")!, "Position")! == center + Vector3.UnitX * 9
            && Match("/priority/23").Length == 0, "Naldthal dead Pit target original reference circle retained");
        Seek(3.1); Check(Match("/aoe/").Length == 1, "Naldthal Pit helper AOE background");
        Seek(4.1); Check(Match("/bait/DeepestPit/").Length == 0 && Match("/aoe/").Length == 0, "Naldthal last Pit Finish clears targets");
        Release();
        Console.WriteLine("PASS native Naldthal actual Pit event Actor original dead target foreground and helper Finish");

        load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101, center + Vector3.UnitZ * 10)], true),
            World(1, [Npc(20)]), Effect(1.1, 29645, 101), Effect(2, 28960), World(3, [])]);
        Seek(1.2); Check(Match("/bait/HeavensTrialCone/").Length == 1 && dangers() == 1
            && Match("/priority/23").Length == 1, "Naldthal Trial cone true main target");
        Seek(2.1); Check(Match("/bait/HeavensTrialCone/").Length == 0, "Naldthal Trial true damage consumes all baits");
        Release();
        Console.WriteLine("PASS native Naldthal actual Trial cone main target and true Effect lifecycle");

        foreach (var tank in new[] { false, true })
        {
            load(ID, [Header(1054), World(0, [Npc(), Player(job: tank ? 19u : 24u), Player(101, job: 19)], true),
                World(1, [Npc(20, 28955, 1, target: 101)]), Effect(2, 28955),
                World(3, [Npc(20)]), World(4, [])]);
            Seek(1.1);
            Check(Match("/bait/GoldenTenet/").Length == 1 && dangers() == 1
                && Items(Script(), "PredictedDamage").Any(d => (ulong)Read(d, "Mask")! == ((1UL << 23) | (tank ? 1UL : 0UL))),
                "Naldthal Golden tank/non-tank publication and damage mask tank=" + tank
                    + " previews=" + Match("/bait/GoldenTenet/").Length + " dangers=" + dangers()
                    + " masks=" + string.Join(",", Items(Script(), "PredictedDamage").Select(d => Read(d, "Mask"))));
            Check(((string)Read(Match("/bait/GoldenTenet/").Single(), "Id")!).EndsWith("/outline") == tank,
                "Naldthal Golden tank outline versus filled background");
            Seek(2.1); Check(Match("/bait/GoldenTenet/").Length == 1, "Naldthal Golden Effect retains original bait");
            Seek(3.1); Check(Match("/bait/GoldenTenet/").Length == 0, "Naldthal Golden ordinary Finish");
            Release();
        }
        Console.WriteLine("PASS native Naldthal actual Golden role background foreground masks and Finish");

        load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101, center + Vector3.UnitX * 10)], true),
            World(1, [Npc(20, 28957, 1, target: 101)]), World(2, [Npc(20)]), World(3, [])]);
        Seek(1.1);
        var stygian = Items(Script(), "PredictedDamage").Single();
        Check((ulong)Read(stygian, "Mask")! == 1UL << 23 && (string)Read(stygian, "Type")! == "Tankbuster",
            "Naldthal Stygian physical Party23 Tankbuster mask");
        Release();
        Console.WriteLine("PASS native Naldthal actual Stygian Party23 independent damage diagnostic");

        var stackPlayers = Enumerable.Range(0, 9).Select(i => Player(100UL + (ulong)i)).ToArray();
        load(ID, [Header(1054), World(0, new object[] { Npc() }.Concat(stackPlayers), true, 9),
            World(1, [Npc(20, 28959, 1, target: 101), Npc(21, 28973, 1, target: 101)], members: 9),
            World(2, [Npc(20)], members: 9), World(3, [Npc(21)], members: 9), World(4, [], members: 9)]);
        Seek(1.1);
        Check(Items(Model(), "Casts").Length == 2 && Items(Script(), "PredictedDamage").Length == 0,
            "Naldthal independent Trial8 and Magmatic24 stacks no invented damage");
        var stackColors = previews().Where(p => ((string)Read(p, "Id")!).Contains("/stack/"))
            .Select(p => Read(p, "Color")).ToArray();
        Check(stackColors.Length == 2, "Naldthal both finite stack foreground outlines published");
        Seek(2.1); Check(Items(Model(), "Casts").Length == 1
            && (string)Read(Read(Items(Model(), "Casts").Single(), "Rule")!, "Component")! == "MagmaticSpell",
            "Naldthal Trial Finish cannot consume independent Magmatic stack");
        Seek(3.1); Check(Items(Model(), "Casts").Length == 0, "Naldthal Magmatic independent Finish");
        Release();
        Console.WriteLine("PASS native Naldthal actual finite stacks independent ordinary Finish no damage");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            World(1, [Npc(20, 29634, 1)]), Effect(2, 29634),
            World(3, [Npc(20)]), World(4, [])]);
        Seek(1.1);
        Check(Items(Read(Model(), "NaldthalExaflares")!, "Lines").Length == 2 && Match("/aoe/").Length == 10,
            "Naldthal Exaflare true first Start creates two raw queues with coincident first circles");
        Seek(2.1); Check((int)Read(Read(Model(), "NaldthalExaflares")!, "NumCasts")! == 1
            && Items(Read(Model(), "NaldthalExaflares")!, "Diagnostics").Length == 0,
            "Naldthal true first Effect advances both original queues");
        Release();
        Console.WriteLine("PASS native Naldthal actual Exaflare first action two raw queues and real Effect");

        foreach (var zero in new[] { false, true })
        {
            var viewer = center + Vector3.UnitX * 8 + Vector3.UnitZ * 8;
            load(ID, [Header(1054), World(0, [Npc(), Player(point: viewer),
                Player(101, zero ? center : center + Vector3.UnitZ * 15)], true),
                World(1, [Npc(20, 29611, 1)]), Effect(1.1, 29612, 101), Effect(3, 29613), World(4, [])]);
            Seek(1.2);
            Check(Match("/bait/FarFlungFire/").Length == (zero ? 0 : 1) && dangers() == 1
                && (ulong)Read(Read(Model(), "NaldthalFire")!, "TargetId")! == 101,
                "Naldthal FarFlung uses MainTargetID over Targets[0]");
            if (!zero)
                Solve(viewer, p => Math.Abs(p.X - center.X) <= 3 && p.Z >= center.Z && p.Z <= center.Z + 40, "inside charge");
            else
            {
                var template = Items(Snapshot(), "DangerAreas").Single();
                dynamic geometry = Read(template, "Geometry")!;
                Check((bool)geometry.Contains(center, 0f) && (bool)geometry.Contains(center + Vector3.UnitX * 20, 0f)
                    && Items(Script(), "PredictedDamage").Any(d => (ulong)Read(d, "Mask")! == ((1UL << 23) | 1UL)),
                    "Naldthal zero direction raw predicate and damage retained without invented filled polygon");
            }
            Seek(3.1); Check(Match("/bait/FarFlungFire/").Length == 0 && dangers() == 0, "Naldthal damage Effect consumes charge");
            Seek(1.2); Check(Match("/bait/FarFlungFire/").Length == (zero ? 0 : 1)
                && dangers() == 1, "Naldthal inverse Seek rebuilds main target and raw zero predicate");
            Release();
        }
        Console.WriteLine("PASS native Naldthal actual FarFlung main target zero axis exact complement default solver reverse Seek");

        foreach (var immune in new[] { false, true })
        {
            var origin = center + Vector3.UnitX * 10;
            load(ID, [Header(1054), World(0, [Npc(), Player(immune: immune)], true),
                World(1, [Npc(20, 28945, 1)]),
                World(1.1, [Npc(70, 29744, 1.1, origin, oid: 0x38A0, tether: true)]),
                World(3, [Npc(70, point: origin, oid: 0x38A0)]), World(4, [])]);
            Seek(1.2);
            Check(Items(Read(Model(), "NaldthalOrder")!, "Mechanics").Length == 1
                && dangers() == (immune ? 0 : 1)
                && Lines().Length == (immune ? 0 : 1),
                "Naldthal Flux hot Tether before cast physical59 immunity and planning");
            if (!immune)
            {
                Solve(center, p => Vector3.Distance(p, origin) < 5, "inside Flux R5 shelter");
                var ordered = ((IEnumerable)visibility.GetType().GetMethod("GetDrawingItems")!
                    .Invoke(visibility, [(object)runtime.CurrentTime])!).Cast<object>().Select(p => (string)Read(p, "Id")!).ToArray();
                Check(Array.FindIndex(ordered, s => s.Contains("/knockback/")) < Array.FindIndex(ordered, s => s.Contains("/enemy/1")),
                    "Naldthal mixed foreground line precedes primary enemy marker");
            }
            Seek(3.1); Check(dangers() == 0 && Lines().Length == 0,
                "Naldthal true helper ordinary Finish consumes Flux");
            Release();
        }
        Console.WriteLine("PASS native Naldthal actual Flux Tether helper Finish physical59 immunity default solver mixed foreground");

        load(ID, [Header(1054), World(0, [Npc(), Player(weight: 0x1BB, point: center - Vector3.UnitX * 5),
            Player(101, center + Vector3.UnitX * 5), Npc(70, oid: 0x38A1)], true),
            World(1, [Npc(20, 29576, 1)]), Effect(3, 29576), World(4, [])]);
        Seek(1.1);
        Check(Match("/aoe/").Length == 1 && dangers() == 1 && Match("/enemy/70").Length == 1,
            "Naldthal Scales safe display separate navigation and SoulVessel enemy marker");
        Check((ulong)Read(Script(), "PlannedTargetId")! == 70,
            "Naldthal SoulVessel priority zero reaches public target plan without promoting passive primary");
        Solve(center - Vector3.UnitX * 5, p => p.X > center.X + 1, "Scales shifted safe half");
        Seek(3.1); Check(Match("/aoe/").Length == 0 && dangers() == 0, "Naldthal Balance Effect clears weight history");
        Release();
        Console.WriteLine("PASS native Naldthal actual Scales real status58 safe display shifted solver and SoulVessel enemy");

        load(ID, [Header(1054), World(0, [Npc(combat: false), Player()], true),
            World(1, [Npc(action: 28904, at: 1)]), World(2, [Npc()]),
            World(3, [Npc(dead: true)]), World(4, [])]);
        Seek(.1); Check(Timeline() == null, "Naldthal pre-pull public timeline absent");
        Seek(1.1); Check(Timeline() != null && Items(Timeline()!, "Entries").Length > 10,
            "Naldthal full public timeline exposed");
        Seek(2.1); Check((uint)Read(Items(Timeline()!, "Entries")[0], "StateId")! == 0x10000,
            "Naldthal public timeline exact first Finish transition");
        Seek(3.1); Check(Timeline() == null && dangers() == 0, "Naldthal death clears timeline");
        Release();
        Console.WriteLine("PASS native Naldthal actual public timeline pull Finish death and owner release");
        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.Naldthal", true)!;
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
        actors.SetValue(Decode(Npc()), 0); actors.SetValue(playerActor, 1); actors.SetValue(Decode(Npc(20, 29368)), 2);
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
                    _ => throw new InvalidOperationException("Unexpected Naldthal render host " + name),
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
        var first = Instance("naldthal-owner-a/");
        var second = Instance("naldthal-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => now));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 2 && Match("/aoe/").Length == 2 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Naldthal independent owner planning during ARR null ReplayWorld");
            first.Clear(); Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("naldthal-owner-a/")),
                "Naldthal first clear preserves second owner");
            first = Instance("naldthal-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("naldthal-owner-b/")),
                "Naldthal reverse clear preserves first owner");
            replay = false; first.Render();
            Check((bool)Read(runtime.Setting, "RuntimeMovementRequested")!, "Naldthal live owner requests handoff");
            replay = true; first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Naldthal live to ARR withdraws execution while retaining planning");
        }
        finally
        {
            first.Clear(); second.Clear();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed); clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0 && Read(Snapshot(), "ArenaBoundary") == null, "Naldthal both owners released");
        Console.WriteLine("PASS native Naldthal actual dual owners both clear orders live to ARR execution isolation");
    }
}
