using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunAzeymaReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.azeyma";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var center = new Vector3(-750, 0, -750);
        Check((bool)assembly.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog", true)!
            .GetMethod("Owns", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [1054u, 0x38D1u])!,
            "Azeyma actual ownership at source primary OID");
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
        object Npc(ulong id = 1, uint action = 0, double at = 0, Vector3? point = null,
            bool combat = true, bool dead = false, ulong target = 100, uint? oid = null)
        {
            var position = point ?? center;
            var location = action == 29374 ? position + Vector3.UnitZ * 20 : position;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, location, .731f, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return JsonSerializer.SerializeToNode(Actor(id, oid ?? (id == 1 ? 0x38D1u : 0x233Cu),
                position, cast: cast, subKind: 5, combat: combat, isEnemy: true, dead: dead))!;
        }
        object Player(ulong id = 100, Vector3? point = null, bool immune = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, point ?? center, subKind: 4))!;
            if (immune) node["Statuses"] = JsonSerializer.SerializeToNode(new[]
                { new { Id = 1209u, Param = 0, SourceId = id, ExpiresAt = Start.AddSeconds(100), SlotIndex = 59 } });
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1054, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 23, EntityId = 101UL }]);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new { t = at, kind = "MapEffect",
            type = "PromeRotation.LogSystem.LogSystemMapEffectEvent", data = new { Position = (uint)index,
                Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) } });
        string Effect(double at, uint action, Vector3 point, ulong source = 20) => JsonSerializer.Serialize(new {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionId = action, ActionType = 1, GlobalSequence = (uint)(at * 1000),
                TargetPosition = new { point.X, point.Y, point.Z }, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Azeyma real routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Azeyma replay no execution requests");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Read(model, "AzeymaTimeline") == null && Items(model, "Casts").Length == 0
                && Items(Read(model, "AzeymaFlair")!, "Sunstorms").Length == 0
                && Items(Read(model, "AzeymaFlourish")!, "Aoes").Length == 0,
                "Azeyma owner releases boundary queues component state and execution");
        }
        foreach (var action in new uint[] { 28802, 28803, 29374, 28828, 29166, 28823, 28825 })
        {
            load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101)], true),
                World(1, [Npc(20, action, 1, center + Vector3.UnitX * 4)]),
                World(20, []), World(21, [Npc(20)]), World(22, [])]);
            Seek(1.1);
            Check(Match("/aoe/").Length == 1 && dangers() == (action == 29166 ? 2 : 1),
                "Azeyma standard preview and solver area " + action + " previews=" + Match("/aoe/").Length + " dangers=" + dangers());
            Seek(20);
            Check(Match("/aoe/").Length == 1, "Azeyma no timeout deletion " + action);
            Seek(21.1);
            // SolarFans Finish begins the independent R25 Flourish warning.
            Check(Match("/aoe/").Length == (action == 29374 ? 1 : 0), "Azeyma exact ordinary Finish " + action);
            Release();
            Console.WriteLine("PASS native Azeyma actual ordinary geometry raw clock Finish owner " + action);
        }
        load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101, center + Vector3.UnitX * 10)], true),
            World(1, [Npc(20, 28831, 1, target: 101)]), Effect(2, 28831, center),
            World(3, [Npc(20)]), World(4, [])]);
        Seek(1.1);
        var marker = Match("/azeyma/interesting/23").Single();
        var damage = Items(Script(), "PredictedDamage").Single();
        Check((Vector4?)Read(marker, "Color") == new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1)
            && (float)Read(Read(marker, "Geometry")!, "Radius")! == .5f
            && (ulong)Read(damage, "Mask")! == 1UL << 23 && (string)Read(damage, "Type")! == "Tankbuster",
            "Azeyma real Party23 Warmth original target mask and priority style");
        Seek(2.1); Check(Match("/azeyma/interesting/23").Length == 1, "Azeyma Warmth Effect retains bait");
        Seek(3.1); Check(Match("/azeyma/interesting/23").Length == 0, "Azeyma Warmth Finish clears marker");
        Release();
        Console.WriteLine("PASS native Azeyma actual Warmth Party23 marker tankbuster damage and Finish");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            World(1, [Npc(70, point: center + Vector3.UnitX * 3, oid: 0x38D4)]),
            Effect(2, 29461, center + Vector3.UnitX, 1),
            World(3, [Npc(70, point: center + Vector3.UnitX * 21, oid: 0x38D4)]),
            Effect(3.1, 28804, center, 70), World(4, [])]);
        Seek(1.1); Check(Match("/aoe/").Length == 1 && dangers() == 1, "Azeyma Created SolarFlair direct native publication");
        Seek(2.1);
        var storms = Items(Read(Model(), "AzeymaFlair")!, "Sunstorms");
        Check(storms.Length == 1 && (Vector3)storms[0] == center + Vector3.UnitX * 21, "Azeyma TargetPosition routes true teleport");
        Seek(3.2); Check(Match("/aoe/").Length == 0 && dangers() == 0, "Azeyma actual Flair consumes current caster position");
        Seek(1.1); Check(Match("/aoe/").Length == 1, "Azeyma reverse Seek restores original Created snapshot");
        Release();
        Console.WriteLine("PASS native Azeyma actual Created teleport TargetPosition Flair Effect reverse Seek owner");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            World(1, [Npc(20, 28814, 1)]), Effect(2, 28819, center), Effect(3, 28817, center), World(4, [])]);
        Seek(1.1); Check(Match("/aoe/").Length == 4 && dangers() == 4
            && Items(Read(Model(), "AzeymaRhythm")!, "Aoes").Length == 10, "Azeyma ten queued four visible all risky");
        Seek(2.1); Check(Items(Read(Model(), "AzeymaRhythm")!, "Aoes").Length == 9, "Azeyma one true Flight pops first only");
        Seek(3.1); Check(Match("/aoe/").Length == 0, "Azeyma Finish Effect clears rhythm queue");
        Release();
        Console.WriteLine("PASS native Azeyma actual ten Rhythm queue sticky colour prefix and true Effects");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            Map(1, 0x1B, 0x00020001), World(2, [Npc(20, 28810, 2)]),
            World(3, [Npc(21, 28810, 3)]), Map(4, 0x1B, 0x00080004), World(5, [])]);
        Seek(1.1); Check(Match("/aoe/").Length == 4, "Azeyma initial four Map arms");
        Seek(2.1); Check(Match("/aoe/").Length == 5, "Azeyma first diagonal keeps warning arms");
        Seek(3.1); Check(Match("/aoe/").Length == 2, "Azeyma exactly six threshold removes original four");
        Seek(4.1); Check(Match("/aoe/").Length == 0, "Azeyma Map removes diagonals");
        Release();
        Console.WriteLine("PASS native Azeyma actual Dancing Map append exact six and current source pose");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            Map(1, 0x1C, 0x00020001), Map(2, 0x1C, 0x00200010),
            Map(3, 0x1C, 0x00080004), World(4, [])]);
        Seek(1.1); Check(Match("/aoe/").Length == 1 && dangers() == 1, "Azeyma cutout warning raw polygon published");
        Seek(2.1); Check(Match("/aoe/").Length == 0 && (float)Read(Model(), "SampleRadius")! < 12, "Azeyma triangle center and boundary switch");
        Seek(3.1); Check((float)Read(Model(), "SampleRadius")! == 29.5f, "Azeyma original resolved arena restored");
        Release();
        Console.WriteLine("PASS native Azeyma actual resolved arena normal triangle cutout Map and cleanup");

        foreach (var immune in new[] { false, true })
        {
            load(ID, [Header(1054), World(0, [Npc(), Player(immune: immune)], true),
                World(1, [Npc(20, 28827, 1, new(-777, 0, -750))]), World(7, [Npc(20)]), World(8, [])]);
            Seek(1.1); Check(dangers() == (immune ? 0 : 1), "Azeyma physical59 immunity gates custom AI only");
            if (!immune)
            {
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
                Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")! && target.HasValue
                    && Math.Abs(target.Value.X + 750) < 2 && Math.Abs(target.Value.Z + 744.5f) < 2,
                    "Azeyma actual solver enters small Wildfire safe rectangle " + result.Status + "/" + target);
            }
            Seek(7.1); Check(dangers() == 0, "Azeyma Wildfire ordinary Finish withdraws custom AI");
            Release();
        }
        Console.WriteLine("PASS native Azeyma actual Wildfire exact complement real solver physical59 immunity and Finish");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            World(1, [Npc(20, 29374, 1), Npc(21, 29374, 1, center + Vector3.UnitX * 5)]),
            Effect(1.5, 29374, center), World(2, [Npc(20)]), World(3, [Npc(21)]),
            World(4, [Npc(20, 28820, 4)]), World(5, [Npc(20)]), World(6, [])]);
        Seek(1.6); Check(Items(Read(Model(), "AzeymaFlourish")!, "Aoes").Length == 0
            && Match("/aoe/").Length == 2, "Azeyma Effect29374 cannot substitute ordinary Finish");
        Seek(2.1); Check(Items(Read(Model(), "AzeymaFlourish")!, "Aoes").Length == 1
            && Match("/aoe/").Length == 2, "Azeyma first Finish keeps other charge plus independent Flourish circle");
        Seek(3.1); Check(Items(Read(Model(), "AzeymaFlourish")!, "Aoes").Length == 2
            && Match("/aoe/").Length == 2, "Azeyma second Finish appends second circle");
        Seek(5.1); Check(Match("/aoe/").Length == 0, "Azeyma real Flourish Finish clears circles");
        Release();
        Console.WriteLine("PASS native Azeyma actual two sources same AID charge and delayed Flourish independent Finish");

        load(ID, [Header(1054), World(0, [Npc(combat: false), Player()], true),
            World(1, [Npc(action: 28832, at: 1)]), World(2, [Npc()]),
            World(3, [Npc(dead: true)]), World(4, [])]);
        object? Timeline() => Script().GetType().GetMethod("GetTimeline")!.Invoke(Script(), null);
        Seek(.1); Check(Timeline() == null, "Azeyma pre-pull public timeline absent");
        Seek(1.1); Check((uint)Read(Items(Timeline()!, "Entries")[0], "StateId")! == 1,
            "Azeyma public timeline exposes real first cast end state");
        Seek(2.1); Check((uint)Read(Items(Timeline()!, "Entries")[0], "StateId")! == 0x10000,
            "Azeyma public timeline advances after primary Finish");
        Seek(3.1); Check(Timeline() == null && dangers() == 0 && Match("/aoe/").Length == 0,
            "Azeyma death withdraws public timeline");
        Release();
        Console.WriteLine("PASS native Azeyma actual public timeline cold pull transition and death");

        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.Azeyma", true)!;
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
        actors.SetValue(Decode(Npc()), 0); actors.SetValue(playerActor, 1); actors.SetValue(Decode(Npc(20, 28802)), 2);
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
                    _ => throw new InvalidOperationException("Unexpected Azeyma render host " + name),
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
        var first = Instance("azeyma-owner-a/");
        var second = Instance("azeyma-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => now));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 2 && Match("/aoe/").Length == 2 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Azeyma independent owner planning during ARR null ReplayWorld");
            first.Clear(); Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("azeyma-owner-a/")),
                "Azeyma first clear preserves second owner");
            first = Instance("azeyma-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("azeyma-owner-b/")),
                "Azeyma reverse clear preserves first owner");
            replay = false; first.Render();
            Check((bool)Read(runtime.Setting, "RuntimeMovementRequested")!, "Azeyma live owner requests handoff");
            replay = true; first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Azeyma live to ARR withdraws execution while retaining planning");
        }
        finally
        {
            first.Clear(); second.Clear();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed); clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0 && Read(Snapshot(), "ArenaBoundary") == null, "Azeyma both owners released");
        Console.WriteLine("PASS native Azeyma actual dual owners both clear orders live to ARR execution isolation");
    }
}
