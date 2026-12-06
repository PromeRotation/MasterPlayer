using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunByregotReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.byregot";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = plugin.GetType().GetProperty("AoeVisibility", FLAGS)!.GetValue(plugin)!;
        var center = new Vector3(0, 0, 700);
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
        object[] Aoes() => Match("/aoe/");
        Check((bool)assembly.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog", true)!
            .GetMethod("Owns", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [1054u, 0x390Bu])!,
            "Byregot actual ownership at source primary OID");
        object Npc(ulong id = 1, uint action = 0, double at = 0, Vector3? point = null,
            bool combat = true, bool glow = false, bool dead = false, ulong target = 100)
        {
            var position = point ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, position, 0, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            var node = JsonSerializer.SerializeToNode(Actor(id, id == 1 ? 0x390Bu : 0x390Cu,
                position, cast: cast, subKind: 5, combat: combat, isEnemy: true, dead: dead))!;
            if (glow) node["Statuses"] = JsonSerializer.SerializeToNode(new[]
                { new { Id = 2056u, Param = 0, SourceId = id, ExpiresAt = Start.AddSeconds(100), SlotIndex = 59 } });
            return node;
        }
        object Player(ulong id = 100, Vector3? point = null, bool immune = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, point ?? center - Vector3.UnitX * 10, subKind: 4))!;
            if (immune) node["Statuses"] = JsonSerializer.SerializeToNode(new[]
                { new { Id = 1209u, Param = 0, SourceId = id, ExpiresAt = Start.AddSeconds(100), SlotIndex = 59 } });
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(1054, at, actors, full, removed,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 23, EntityId = 101UL }]);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new { t = at, kind = "MapEffect",
            type = "PromeRotation.LogSystem.LogSystemMapEffectEvent", data = new { Position = (uint)index,
                Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) } });
        string Effect(double at, uint action, Vector3 point, ulong source = 20) => JsonSerializer.Serialize(new {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionId = action, ActionType = 1, GlobalSequence = (uint)(at * 100),
                TargetPosition = new { point.X, point.Y, point.Z }, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Byregot actual replay routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Byregot replay has no executable requests");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Items(Snapshot(), "GoalAreas").Length == 0
                && Read(Snapshot(), "ArenaBoundary") == null && Read(model, "ByregotTimeline") == null
                && Read(model, "ByregotCells") == null && Read(model, "ByregotSpire") == null
                && Items(Read(model, "ByregotReproduce")!, "Lines").Length == 0 && Items(model, "DahuBaits").Length == 0,
                "Byregot owner releases timeline component instances queues and public geometry");
        }
        void SolveGoal(Vector3 goal)
        {
            var snapshot = Snapshot();
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [center - Vector3.UnitX * 10, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("GridResolution")!.SetValue(options, .25f);
            ((object)options).GetType().GetProperty("ArenaSafetyMargin")!.SetValue(options, 0f);
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            var target = (Vector3?)result.TargetPosition;
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!
                && target.HasValue && Math.Abs(target.Value.X - goal.X) <= 5 && Math.Abs(target.Value.Z - goal.Z) <= 5,
                $"Byregot real solver reaches Spire weighted goal: status={result.Status}, target={target}, goal={goal}");
        }

        foreach (var (component, action, extra) in new[] {
            ("ByregotStrikeJump", 29274u, false), ("ByregotStrikeJump", 29031u, false),
            ("DestroySideTiles", 29044u, false), ("HammersLevinforge", 29042u, false),
            ("ByregotWard", 29045u, true) })
        {
            load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101)], true),
                World(1, [Npc(20, action, 1)]), World(20, []), World(21, [Npc(20)]), World(22, [])]);
            Seek(1.1);
            Check((extra ? Items(Model(), "DahuBaits") : Items(Model(), "Casts")).Length == 1
                && (extra ? Match("/dahu/bait/") : Aoes()).Length == 1 && dangers() == 1,
                "Byregot actual standard publication " + component);
            Seek(20);
            Check((extra ? Match("/dahu/bait/") : Aoes()).Length == 1, "Byregot ordinary cast never expires on prediction clock");
            Seek(21.1);
            Check((extra ? Match("/dahu/bait/") : Aoes()).Length == 0, "Byregot ordinary watched Finish removes cast");
            Release();
            Console.WriteLine("PASS native Byregot actual standard locked cast clock Finish and cleanup " + action);
        }

        load(ID, [Header(1054), World(0, [Npc(), Player(), Player(101, center + Vector3.UnitX * 10)], true),
            World(1, [Npc(20, 29045, 1, target: 101)]), Effect(2, 29045, center),
            World(3, [Npc(20)]), World(4, [])]);
        Seek(1.1);
        var marker = Match("/byregot/interesting/23").Single();
        var damage = Items(Script(), "PredictedDamage").Single();
        Check((Vector4?)Read(marker, "Color") == new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1)
            && (float)Read(Read(marker, "Geometry")!, "Radius")! == .5f
            && (Vector3)Read(Read(marker, "Geometry")!, "Position")! == center + Vector3.UnitX * 10
            && (ulong)Read(damage, "Mask")! == 1UL << 23 && (string)Read(damage, "Type")! == "Raidwide",
            "Byregot actual Party23 Ward marker exact style and source Raidwide target mask");
        Seek(2.1);
        Check(Items(Model(), "DahuBaits").Length == 1 && Match("/byregot/interesting/23").Length == 1,
            "Byregot Ward Effect counts without consuming ordinary bait");
        Seek(3.1);
        Check(Items(Model(), "DahuBaits").Length == 0 && Match("/byregot/interesting/23").Length == 0,
            "Byregot watched Finish withdraws marker with original bait");
        Release();
        Console.WriteLine("PASS native Byregot actual Ward Party23 marker damage mask Effect and ordinary Finish");

        load(ID, [Header(1054), World(0, [Npc(action: 29274), Npc(20, 29037), Player()], true),
            Effect(1, 29037, center), World(1.1, []), World(8, [])]);
        Seek(.1);
        Check(Aoes().Length == 6 && Aoes().Select(a => Read(a, "Id")).Distinct().Count() == 6 && dangers() == 6,
            "Byregot cold Jump plus Reproduce publish six distinct previews and all source risky zones");
        Seek(1.1);
        // Source AOEInstance packs each predicted point to the 16-bit world grid.
        const float GRID = 2000f / 65535f;
        float Packed(float value) => ((int)MathF.Round(value * (1f / GRID)) - .5f) * GRID;
        var expectedPositions = new[] { center, new Vector3(Packed(-17), 0, Packed(700)),
            new(Packed(-25.5f), 0, Packed(700)), new(Packed(-34), 0, Packed(700)),
            new(Packed(-42.5f), 0, Packed(700)), new(Packed(-8.5f), 0, Packed(700)) };
        Check(Items(Read(Model(), "ByregotReproduce")!, "Lines").Length == 1 && Aoes().Length == 6
            && Aoes().Select(a => (Vector3)Read(Read(a, "Geometry")!, "Position")!).SequenceEqual(expectedPositions),
            "Byregot actual Reproduce Effect retains remaining line and ordinary Jump: lines="
                + Items(Read(Model(), "ByregotReproduce")!, "Lines").Length + ", positions="
                + string.Join(";", Aoes().Select(a => Read(Read(a, "Geometry")!, "Position"))));
        Seek(.1);
        Check(Aoes().Length == 6 && Items(Read(Model(), "ByregotReproduce")!, "Lines").Length == 1,
            "Byregot inverse Seek reconstructs original cold queues");
        Release();
        Console.WriteLine("PASS native Byregot actual shared exaflare cold concurrent unique IDs Effect and inverse Seek");

        load(ID, [Header(1054), World(0, [Npc(), Player()], true),
            World(1, [Npc(action: 29046, at: 1)]), Map(2, 0, 0x00020001),
            Map(3, 0x4F, 0x00080004), World(4, [])]);
        Seek(1.1);
        Check(Aoes().Length == 1 && dangers() == 1
            && (DateTime)Read(Items(Read(Model(), "ByregotArena")!, "Aoes").Single(), "Activation")!
                == Start.AddSeconds(1).AddSeconds(5f + .3f).AddSeconds(.9d),
            "Byregot warning uses raw remaining cast plus .9d");
        Seek(2.1);
        Check(Aoes().Length == 0 && (float)Read(Read(Model(), "ByregotArena")!, "Radius")! == 24,
            "Byregot actual Map shrinks arena and clears warning");
        Seek(3.1);
        Check(Aoes().Length == 1 && (Vector3)Read(Model(), "Center")! == center
            && (DateTime)Read(Items(Read(Model(), "ByregotArena")!, "Aoes").Single(), "Activation")! == Start.AddSeconds(13.6d),
            "Byregot 4F restores center and 10.6d warning");
        Release();
        Console.WriteLine("PASS native Byregot actual arena Map warning raw clock and restored center");

        foreach (var immune in new[] { false, true })
        {
            load(ID, [Header(1054), World(0, [Npc(glow: true), Player(immune: immune)], true),
                World(1, [Npc(20, 29029, 1)]), World(7, [Npc(20)]),
                Effect(8, 29032, center), World(9, [])]);
            Seek(1.1);
            Check(Aoes().Length == 4 && dangers() == (immune ? 4 : 5),
                "Byregot Glow slot59 creates four cones and immunity gates only knockback projection");
            Seek(7.1);
            Check(Aoes().Length == 4 && dangers() == 4, "Byregot cones survive ordinary knockback Finish");
            Seek(8.1);
            Check(Aoes().Length == 0 && dangers() == 0, "Byregot real cone Effect clears independent list");
            Release();
        }
        Console.WriteLine("PASS native Byregot actual Primary Glow physical59 immunity independent cone lifecycle");

        var spire = new List<string> { Header(1054), World(0, [Npc(), Player()], true) };
        for (byte i = 7; i < 12; ++i) spire.Add(Map(i / 10d, i, 0x00020001));
        spire.Add(World(2, [Npc(20, 29040, 2, new(-20, 0, 675))]));
        spire.Add(World(2.2, [Npc(21, 29029, 2.2, center - Vector3.UnitX), Player(point: center)]));
        spire.Add(Map(3, 0x1A, 0xDEADBEEF)); spire.Add(World(4, []));
        load(ID, spire); Seek(2.1);
        var safe = Match("/byregot/spire/safe").Single();
        var spot = (Vector3)Read(Read(Model(), "ByregotSpire")!, "Safespot")!;
        var goalArea = Items(Snapshot(), "GoalAreas").Single();
        Check((bool)Read(safe, "Safe")! && (bool)Read(safe, "OutlineOnly")!
            && (float?)Read(safe, "StrokeThickness") == 2 && (Vector4?)Read(safe, "Color") == new Vector4(0, 1, 0, 1)
            && (int)Read(Items(goalArea, "GoalWindows").Single(), "Priority")! == 10,
            "Byregot actual Spire weighted goal and green outline style");
        SolveGoal(spot);
        Seek(2.3);
        var drawingItems = ((IEnumerable)visibility.GetType().GetMethod("GetDrawingItems")!
            .Invoke(visibility, [(DateTime)runtime.CurrentTime])!).Cast<object>()
            .Select(item => (string)Read(item, "Id")!).ToArray();
        var kbOrder = Array.FindIndex(drawingItems, key => key.Contains("/alliance/knockback/"));
        var safeOrder = Array.FindIndex(drawingItems, key => key.Contains("/byregot/spire/safe"));
        Check(kbOrder >= 0 && safeOrder > kbOrder, "Byregot shared radar/world sink preserves KB line before Spire foreground");
        Seek(3.1);
        Check(Items(Snapshot(), "GoalAreas").Length == 0 && Match("/byregot/spire/safe").Length == 0
            && (float)Read(Read(Model(), "ByregotArena")!, "Radius")! == 25,
            "Byregot row application changes real boundary and every Map clears Spire goal");
        Release();
        Console.WriteLine("PASS native Byregot actual cells dynamic boundary Spire priority10 real solver and foreground style");

        load(ID, [Header(1054), World(0, [Npc(combat: false), Npc(20, 29042), Player()], true),
            World(1, [Npc()]), World(2, [Npc(dead: true)]), World(3, [])]);
        Seek(.1);
        Check(Aoes().Length == 0 && Read(Model(), "ByregotTimeline") == null, "Byregot pre-pull no active components");
        Seek(1.1);
        Check(Aoes().Length == 1 && Read(Model(), "ByregotTimeline") != null, "Byregot cold pull backfills current NPC spell");
        Seek(2.1);
        Check(Aoes().Length == 0 && Read(Model(), "ByregotTimeline") == null && Items(Model(), "DahuBaits").Length == 0,
            "Byregot boss death stops timeline and all component instances");
        Release();
        Console.WriteLine("PASS native Byregot actual cold pull lifecycle and boss death");

        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.Byregot", true)!;
        var actorType = assembly.GetType("MasterPlayer.Replay.ReplayActorState", true)!;
        var partyType = assembly.GetType("MasterPlayer.Replay.ReplayPartyMember", true)!;
        var hostType = assembly.GetType("MasterPlayer.Scripting.IScriptHostContext", true)!;
        var baseType = scriptType.BaseType!;
        var scriptBase = baseType.BaseType!;
        var now = Start.AddSeconds(1);
        var replay = true;
        object Create(string name, params object?[] args) => Activator.CreateInstance(
            assembly.GetType("MasterPlayer.Scripting." + name, true)!, FLAGS, null, args, null)!;
        object Decode(object value) => JsonSerializer.Deserialize(JsonSerializer.Serialize(value), actorType,
            new JsonSerializerOptions { IncludeFields = true })!;
        var playerActor = Decode(Player());
        var actors = Array.CreateInstance(actorType, 3);
        actors.SetValue(Decode(Npc()), 0); actors.SetValue(playerActor, 1); actors.SetValue(Decode(Npc(20, 29037)), 2);
        var party = Array.CreateInstance(partyType, 1);
        party.SetValue(Activator.CreateInstance(partyType, [0, "", 100UL]), 0);
        (object Script, Action Render, Action Clear) Instance(string prefix)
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
                    _ => throw new InvalidOperationException("Unexpected Byregot render host " + name),
                })])!;
            scriptBase.GetProperty("Host")!.SetValue(script, host);
            var region = Read(script, "region")!;
            region.GetType().GetMethod("Synchronize", FLAGS)!.Invoke(region, [actors, party, 100UL, Start, true, null, null, (ushort)866]);
            region.GetType().GetMethod("Update", FLAGS)!.Invoke(region, [now, false]);
            return (script, () => baseType.GetMethod("Render", FLAGS)!.Invoke(script, null),
                () => baseType.GetMethod("Clear", FLAGS)!.Invoke(script, null));
        }
        var settings = assembly.GetType("MasterPlayer.Settings.MasterPlayerSettings", true)!.GetProperty("Instance")!.GetValue(null)!;
        var smart = settings.GetType().GetField("EnableSmartMovement")!;
        var oldSmart = smart.GetValue(settings);
        var allowed = ((object)runtime.Setting).GetType().GetProperty("MovementAllowed", FLAGS)!;
        var oldAllowed = allowed.GetValue(runtime.Setting);
        var clock = runtimeObject.GetType().GetProperty("ReplayClock", FLAGS)!;
        var oldClock = clock.GetValue(runtimeObject);
        var first = Instance("byregot-owner-a/");
        var second = Instance("byregot-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => now));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 10 && Aoes().Length == 10 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Byregot two facade owners publish independently during ARR null ReplayWorld");
            first.Clear();
            Check(dangers() == 5 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("byregot-owner-a/")),
                "Byregot first clear preserves second owner");
            first = Instance("byregot-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 5 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("byregot-owner-b/")),
                "Byregot reverse clear preserves first owner");
            replay = false; first.Render();
            Check((bool)Read(runtime.Setting, "RuntimeMovementRequested")!, "Byregot live owner requests planning handoff");
            replay = true; first.Render();
            Check(dangers() == 5 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Byregot live to ARR withdraws execution while preserving planning");
        }
        finally
        {
            first.Clear(); second.Clear();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed); clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0 && Read(Snapshot(), "ArenaBoundary") == null,
            "Byregot both facade owners released");
        Console.WriteLine("PASS native Byregot actual two owners both clear orders and live to ARR execution gate");
    }
}
