using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunHaloneReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.halone";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var center = new Vector3(-700, 0, 600);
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
        object[] Match(string key) => previews().Where(p => ((string)Read(p, "Id")!).Contains(key)).ToArray();
        object[] Aoes() => Match("/aoe/");
        uint State() => (uint)Read(Items(Script().GetType().GetMethod("GetTimeline")!.Invoke(Script(), null)!, "Entries")[0], "StateId")!;
        string[] Components() => Items(Model(), "ActiveRules").Select(r => (string)Read(r, "Component")!).ToArray();
        object Npc(ulong id, uint action = 0, double at = 0, bool targetable = true, bool dead = false, uint? oid = null,
            ulong target = 100, bool combat = true, Vector3? point = null, float total = 5)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, 0, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(id, oid ?? (id == 1 ? 0x3DADu : 0x233Cu), point ?? center, combat: id == 1 && combat,
                cast: cast, subKind: 5, isEnemy: true, targetable: targetable, dead: dead,
                objectIndex: id == 1 ? (ushort)2 : (ushort)(id * 2));
        }
        object Player(ulong id) => Actor(id, 0, center + (id == 100 ? Vector3.UnitZ : Vector3.UnitX) * 10, subKind: 4);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1118, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 23, EntityId = 101UL }]);
        string EffectRecord(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionId = action, ActionType = 1, MainTargetId = 100UL,
                GlobalSequence = (uint)(at * 1000), Targets = new[] { 101UL }, Timestamp = Start.AddSeconds(at) },
        });
        string MapRecord(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = (uint)index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Halone actual routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Halone MP replay prevents execution");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(model, "HaloneTimeline") == null
                && Items(model, "ActiveRules").Length == 0 && Read((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
                "Halone stop releases dynamic components and boundary owner");
        }
        void Solve(Func<Vector3, bool> safe, string label)
        {
            object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [center + Vector3.UnitZ * 10, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("GridResolution")!.SetValue(options, .25f);
            Check((float)Read(options, "HardSafetyMargin")! == .5f, "Halone solver retains default safety margin");
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            var point = (Vector3?)result.TargetPosition;
            Check((bool)result.IsSuccess && !(bool)Read(result, "IsLeastDangerFallback")!
                && point.HasValue && safe(point.Value), "Halone real solver " + label + ": " + result.Status + "/" + point);
        }

        // Concrete events are independent of both production timeline steps and
        // reflection activation. Every component enters through its real chain.
        var records = new List<string> { Header(1118), World(0, [Npc(1), Npc(20), Npc(21), Npc(22), Npc(23), Player(100), Player(101)], true) };
        var checks = new List<(double At, string Label, Action Verify)>();
        double time = 0;
        double Next() => time += .1;
        void CastNpc(ulong id, uint action = 0, ulong target = 100, Vector3? point = null, float total = 5)
        {
            var at = Next(); records.Add(World(at, [Npc(id, action, at, target: target, point: point, total: total)]));
        }
        void Boss(uint action) => CastNpc(1, action);
        void Effect(uint action) { var at = Next(); records.Add(EffectRecord(at, action)); }
        void Map(byte index, uint state) { var at = Next(); records.Add(MapRecord(at, index, state)); }
        void Checkpoint(string label, Action verify) => checks.Add((time + .01, label, verify));
        void Rain()
        {
            Boss(32121); Boss(0);
            Checkpoint("Rain counter no invented damage", () => Check(Items(Script(), "PredictedDamage").Length == 0, "Halone counters remain diagnostics"));
            Effect(32122); Effect(32123); Effect(32123);
        }
        void ThrustHits()
        {
            Effect(32087); for (var i = 0; i < 4; ++i) Effect(32088);
        }
        void Tet(bool thrust)
        {
            Boss(thrust ? 32089u : 32069u);
            CastNpc(20, 32070); CastNpc(21, 32071); CastNpc(22, 32072); CastNpc(23, 32073);
            Checkpoint("Tetrapagos hidden fourth and first danger", () =>
            {
                Check(Aoes().Length == 3 && dangers() == 3, "Halone visible three raw AOEs");
                Check((Vector4?)Read(Aoes()[0], "Color") == new Vector4(1, 0, 0, 1),
                    "Halone first prediction danger colour");
            });
            Boss(0);
            if (thrust) CastNpc(21, 32087); // stays live until cold activation
            for (var i = 0; i < 4; ++i) { CastNpc(20, 32078); CastNpc(20); }
            if (thrust)
            {
                Checkpoint("Tet thrust cold NPC cast persistent half", () => Check(Components().Contains("ThousandfoldThrust")
                    && Aoes().Length == 1 && dangers() == 1, "Halone cold helper copied once after fourth Finish"));
                ThrustHits(); CastNpc(21);
            }
            CastNpc(21); CastNpc(22); CastNpc(23);
        }
        void Doom()
        {
            Boss(32941);
            CastNpc(20, 32945, point: center + Vector3.UnitX * 18, total: 9);
            CastNpc(21, 32943, point: center, total: 3);
            CastNpc(22, 32944, point: center - Vector3.UnitX * 18, total: 6);
            Checkpoint("Doom tower union first raw clock outline and solver", () =>
            {
                Check(Match("/tower/").Length == 3 && dangers() == 1, "Halone tower drawing and exact dangerous complement");
                Check(Match("/tower/").All(p => (float?)Read(p, "StrokeThickness") == 2), "Halone tower outlines preserve width two");
                var towers = Items(Model(), "Towers");
                Check(Items(Script(), "PredictedDamage").Single() is { } damage
                    && (DateTime)Read(damage, "Activation")! == (DateTime)Read(towers[0], "Activation")!, "Halone all tower damage first clock");
                Solve(p => new[] { center, center + Vector3.UnitX * 18, center - Vector3.UnitX * 18 }
                    .Any(c => Vector3.Distance(p, c) < 6), "join an actual tower");
            });
            Boss(0); CastNpc(20); CastNpc(21); CastNpc(22);
        }
        void Spears()
        {
            Boss(32119); CastNpc(20, 32120, 101);
            Checkpoint("Spears target high slot original priority and default damage type", () =>
            {
                Check(Match("/halone/priority/23").Length == 1 && Match("/virtue/wind/").Length == 1
                    && Read(Items(Script(), "PredictedDamage").Single(), "Type")?.ToString() == "Raidwide",
                    "Halone BaitAwayCast retains source default damage type");
            });
            Boss(0); CastNpc(20); Effect(32120);
        }
        void Thrust()
        {
            Boss(32082); CastNpc(20, 32087); Boss(0);
            Checkpoint("Thrust real safe half solver", () => { Check(Aoes().Length == 1 && dangers() == 1, "Halone actual Thrust");
                Solve(p => p.Z < center.Z, "leave dangerous half"); });
            CastNpc(20);
            Checkpoint("Thrust ordinary Finish never clears locked half", () => Check(Aoes().Length == 1, "Halone persistent Thrust prediction"));
            ThrustHits();
        }
        void Lochos(bool thrust)
        {
            Boss(32090); Map(0x08, 0x00200010); Map(0x09, 0x00200010); Boss(0);
            if (thrust) { Boss(32082); CastNpc(20, 32087); Boss(0); Effect(32087); }
            Checkpoint("Lochos map safe quarter" + (thrust ? " combo" : ""), () => Check(Aoes().Length == (thrust ? 3 : 2),
                "Halone independent ordered spear rows"));
            if (thrust)
            {
                CastNpc(21, 32102, 101);
                for (var i = 0; i < 5; ++i) Effect(32088);
                Checkpoint("Lochos ninth hit owns combined retirement", () => Check(Components().Contains("ThousandfoldThrust")
                    && Components().Contains("Lochos2"), "Halone no autonomous fifth Thrust clear"));
            }
            for (var i = 0; i < 9; ++i) Effect(32091);
            if (thrust) { CastNpc(20); CastNpc(21); }
        }
        void Will()
        {
            Boss(32093); Boss(0); CastNpc(20, 32094); Boss(32099);
            CastNpc(21, 32100); CastNpc(20);
            Checkpoint("Will first Finish cold Wrath helper", () => Check(Aoes().Length == 2
                && Components().Contains("WrathOfHalone"), "Halone ring update and delayed cold proximity activation"));
            for (uint action = 32095; action <= 32097; ++action) { CastNpc(20, action); CastNpc(20); }
            Boss(0); CastNpc(21); Effect(32100);
            CastNpc(20, 32098); CastNpc(20);
        }
        void Chalaza()
        {
            Boss(32101); Boss(0); CastNpc(20, 32102, 101); CastNpc(21, 32103);
            Boss(32069);
            Checkpoint("Chalaza stack spread and slot priority ordered foreground", () =>
            {
                Check(Components().Contains("IceDart") && Components().Contains("IceRondel")
                    && Match("/halone/priority/23").Length == 1 && dangers() > 0, "Halone combined live Stack Spread output");
            });
            CastNpc(22, 32070); CastNpc(23, 32071);
            CastNpc(20); CastNpc(21); Boss(0);
            for (var i = 0; i < 4; ++i) { CastNpc(20, 32078); CastNpc(20); }
            CastNpc(22); CastNpc(23);
        }
        Rain(); Tet(false); Tet(false); Doom(); Spears(); Thrust(); Thrust(); Lochos(false); Will();
        var phaseAt = Next(); records.Add(World(phaseAt, [Npc(1, targetable: false)]));
        Checkpoint("P1 disappearance enters P2 without completion", () => Check((bool)Read(Model(), "Active")!
            && !(bool)Read(Model(), "Completed")! && (int)Read(Model(), "HalonePhase")! == 1, "Halone keeps real adds phase"));
        var smallAt = Next(); records.Add(World(smallAt, [Npc(71, oid: 0x3DAE)]));
        Map(7, 0x00100008);
        Checkpoint("Octagon fixed warning shape navigation and adds foreground", () => Check(Aoes().Length == 1 && dangers() == 1
            && Match("/halone/enemy/71").Length == 1, "Halone real map warning and active add"));
        Map(7, 0x00020001);
        var largeAt = Next(); records.Add(World(largeAt, [Npc(72, oid: 0x3DAF)]));
        CastNpc(20, 32102, 101); CastNpc(21, 32105);
        records.Add(World(Next(), [Actor(101, 0, center, subKind: 4)]));
        Checkpoint("Niphas and both adds source foreground order", () =>
        {
            var ids = previews().Select(p => (string)Read(p, "Id")!).ToArray();
            var smallIndex = Array.FindIndex(ids, p => p.Contains("/halone/enemy/71"));
            var largeIndex = Array.FindIndex(ids, p => p.Contains("/halone/enemy/72"));
            var playerIndex = Array.FindIndex(ids, p => p.Contains("/halone/priority/23"));
            Check(Aoes().Length == 1 && dangers() >= 1 && playerIndex >= 0 && playerIndex < smallIndex && smallIndex < largeIndex,
                "Halone adds foreground follows component activation order");
            Check((ulong)Read(Script(), "PlannedTargetId")! is 71 or 72, "Halone actual T1118 selector consumes active add priority");
        });
        Map(6, 0x00200004); CastNpc(20); CastNpc(21);
        var deadAt = Next(); records.Add(World(deadAt, [Npc(71, oid: 0x3DAE, dead: true), Npc(72, oid: 0x3DAF, dead: true)]));
        Checkpoint("Adds exit restores source default circle", () => Check(Read(Model(), "Arena")!.GetType().Name == "CircleGeometry"
            && Components().SequenceEqual(new[] { "IceDart", "FurysAegis" }), "Halone explicit restore after Octagon retirement"));
        foreach (uint action in new uint[] { 32111, 32112, 32113, 32114, 32115, 32116, 32117 }) Effect(action);
        var returnAt = Next(); records.Add(World(returnAt, [Npc(1)]));
        Lochos(true); Will(); Tet(true); Doom(); Rain(); Chalaza(); Spears(); Lochos(true); Will(); Rain();
        Checkpoint("full normal two phase timeline permanent tail", () => Check(State() == 0x01FF0000 && Components().Length == 0
            && Items(Read(Model(), "HaloneTimeline")!, "Diagnostics").Length == 0, "Halone all seventeen components normal chain no overdue"));
        records.Add(World(Next(), []));
        load(ID, records);
        foreach (var check in checks)
        {
            Seek(check.At); check.Verify();
            Console.WriteLine("PASS native Halone actual " + check.Label);
        }
        Seek(checks.First(c => c.Label.StartsWith("Thrust real")).At);
        Check(Aoes().Length == 1, "Halone reverse Seek reconstructs original component windows");
        Release();
        Console.WriteLine("PASS native Halone actual inverse Seek owner release and MP execution isolation");
        load(ID, [Header(1118), World(0, [Npc(1, combat: false), Player(100)], true), World(1, [])]);
        Seek(.1);
        Check(Match("/halone/enemy/1").Length == 1 && dangers() == 0 && Read(Model(), "HaloneTimeline") == null,
            "Halone pre-pull primary drawing");
        Release();
        Console.WriteLine("PASS native Halone actual pre-pull primary display without timeline");

        var thrustAt = checks.First(c => c.Label.StartsWith("Thrust real")).At;
        string Director(double at, uint command) => JsonSerializer.Serialize(new
        {
            t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Timestamp = Start.AddSeconds(at) },
        });
        var resetRecords = records.Where(r => JsonNode.Parse(r)?["t"]?.GetValue<double>() is not { } at || at < thrustAt).ToList();
        resetRecords.AddRange([Director(thrustAt + 1, 0x40000005), World(thrustAt + 1.1, []),
            Director(thrustAt + 2, 0x40000011), World(thrustAt + 2.1, []),
            Frame(1118, thrustAt + 3, [], removed: [1]), World(thrustAt + 4, [Npc(1)]), World(thrustAt + 5, [])]);
        load(ID, resetRecords); Seek(thrustAt);
        var retired = Read(Model(), "Primary")!;
        Check(dangers() == 1, "Halone Director fixture begins with real locked Thrust");
        Seek(thrustAt + 1.2);
        Check(Read(Model(), "HaloneTimeline") == null && Read(Model(), "Primary") == null
            && previews().Length == 0 && dangers() == 0, "Halone wipe releases all dynamic outputs");
        Seek(thrustAt + 2.2);
        Check(Read(Model(), "Primary") == null && previews().Length == 0, "Halone reset cannot reload retired original Actor");
        Seek(thrustAt + 4.2);
        Check(!ReferenceEquals(retired, Read(Model(), "Primary")) && State() == 0 && Components().Length == 0,
            "Halone fresh Actor generation starts phase one without old casts");
        Release();
        Console.WriteLine("PASS native Halone actual Director retirement repeated frames and fresh generation");

        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.Halone", true)!;
        var actorType = assembly.GetType("MasterPlayer.Replay.ReplayActorState", true)!;
        var partyType = assembly.GetType("MasterPlayer.Replay.ReplayPartyMember", true)!;
        var hostType = assembly.GetType("MasterPlayer.Scripting.IScriptHostContext", true)!;
        var baseType = scriptType.BaseType!;
        var ownerNow = Start;
        var replay = true;
        object Create(string name, params object?[] args) => Activator.CreateInstance(
            assembly.GetType("MasterPlayer.Scripting." + name, true)!, FLAGS, null, args, null)!;
        object Decode(object value) => JsonSerializer.Deserialize(JsonSerializer.Serialize(value), actorType,
            new JsonSerializerOptions { IncludeFields = true })!;
        var playerActor = Decode(Player(100));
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
                    "get_CurrentPlayer" => playerActor, "get_CurrentPlayerId" => 100UL, "get_CurrentTime" => ownerNow,
                    "get_ReplayWorld" => null, "get_IsReplay" => replay, "get_SafeZone" => safeZone, "get_Draw" => draw,
                    "get_Hints" => hints, "IsMechanismEnabled" => true,
                    _ => throw new InvalidOperationException("Unexpected Halone owner host " + name),
                })])!;
            baseType.BaseType!.GetProperty("Host")!.SetValue(script, host);
            var region = Read(script, "region")!;
            var actors = Array.CreateInstance(actorType, 3);
            actors.SetValue(playerActor, 1);
            void Tick(double at, uint boss = 0, uint helper = 0)
            {
                ownerNow = Start.AddSeconds(at);
                actors.SetValue(Decode(Npc(1, boss, at)), 0);
                actors.SetValue(Decode(Npc(20, helper, at)), 2);
                region.GetType().GetMethod("Synchronize", FLAGS)!.Invoke(region,
                    [actors, party, 100UL, ownerNow, true, null, null, (ushort)911]);
            }
            void Hit(uint action)
            {
                region.GetType().GetMethod("Effect", FLAGS)!.Invoke(region, [20UL, action, 100UL, null, 0u, null, 0, null]);
                region.GetType().GetMethod("Update", FLAGS)!.Invoke(region, [ownerNow, false]);
            }
            Tick(0); Tick(.1, 32121); Tick(.2); Hit(32122); Hit(32123); Hit(32123);
            Tick(.3, 32069); Tick(.4, 32069, 32070);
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
        var first = Instance("halone-owner-a/");
        var second = Instance("halone-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => ownerNow));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 2 && Aoes().Length == 2 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Halone independent ARR owners retain geometry without execution");
            first.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("halone-owner-a/")),
                "Halone first release preserves second owner");
            first = Instance("halone-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("halone-owner-b/")),
                "Halone reverse release preserves first owner");
            replay = false; first.Render();
            Check((bool)Read(runtime.Setting, "RuntimeMovementRequested")!, "Halone live owner hands off movement request");
            replay = true; first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Halone live to ARR revokes execution and retains planning");
            smart.SetValue(settings, false); first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Halone master movement switch retains planning and releases execution");
        }
        finally
        {
            first.Clear(); second.Clear();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed); clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0
            && Read((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
            "Halone final owner releases shared registry boundary");
        Console.WriteLine("PASS native Halone actual dual owners both release orders live ARR and movement switch isolation");
    }
}
