using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunNophicaReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.nophica";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = plugin.GetType().GetProperty("AoeVisibility", FLAGS)!.GetValue(plugin)!;
        var center = new Vector3(0, 0, -238);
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
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        uint State() => (uint)Read(Items(Script().GetType().GetMethod("GetTimeline")!.Invoke(Script(), null)!, "Entries")[0], "StateId")!;
        string[] Components() => Items(Model(), "ActiveRules").Select(r => (string)Read(r, "Component")!).ToArray();
        object Npc(ulong id, uint action = 0, double at = 0, bool targetable = true, bool dead = false, uint? oid = null,
            ulong target = 100, bool combat = true, Vector3? point = null, float total = 5)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, 0, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(id, oid ?? (id == 1 ? 0x3D81u : 0x233Cu), point ?? center, combat: id == 1 && combat,
                cast: cast, subKind: 5, isEnemy: true, targetable: targetable, dead: dead,
                objectIndex: id == 1 ? (ushort)2 : (ushort)(id * 2));
        }
        object Player(ulong id, bool immune = false, double expiration = 8, Vector3? point = null)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, point ?? center + (id == 100 ? Vector3.UnitZ : Vector3.UnitX) * 10, subKind: 4))!;
            if (immune) node["Statuses"] = new JsonArray(JsonSerializer.SerializeToNode(new
                { Id = 3540u, Param = 0, SourceId = id, ExpiresAt = Start.AddSeconds(expiration), SlotIndex = 59 }));
            return node;
        }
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
                "Nophica actual routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Nophica MP replay prevents execution");
            stop();
            Check(previews().Length == 0 && Lines().Length == 0 && dangers() == 0 && Read(model, "NophicaTimeline") == null
                && Items(model, "ActiveRules").Length == 0 && Read((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
                "Nophica stop releases dynamic components and boundary owner");
        }
        void Solve(Func<Vector3, bool> safe, string label, Vector3? start = null)
        {
            object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [start ?? center + Vector3.UnitZ * 10, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("GridResolution")!.SetValue(options, .25f);
            Check((float)Read(options, "HardSafetyMargin")! == .5f, "Nophica solver retains default safety margin");
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            var point = (Vector3?)result.TargetPosition;
            Check((bool)result.IsSuccess && !(bool)Read(result, "IsLeastDangerFallback")!
                && point.HasValue && safe(point.Value), "Nophica real solver " + label + ": " + result.Status + "/" + point);
        }

        var records = new List<string> { Header(1118),
            World(0, [Npc(1), Npc(20), Npc(21), Player(100), Player(101)], true) };
        var checks = new List<(double At, string Label, Action Verify)>();
        double time = 0;
        double Next() => time += .1;
        void CastNpc(ulong id, uint action = 0, ulong target = 100, Vector3? point = null)
        {
            var at = Next();
            records.Add(World(at, [Npc(id, action, at, target: target, point: point)]));
        }
        void Boss(uint action, ulong target = 100) => CastNpc(1, action, target);
        void Effect(uint action) { var at = Next(); records.Add(EffectRecord(at, action)); }
        void Map(uint state) { var at = Next(); records.Add(MapRecord(at, 0x39, state)); }
        void Checkpoint(string label, Action verify) => checks.Add((time + .01, label, verify));
        void Abundance() { Boss(31780); Boss(0); }
        void Giving(bool circle, bool floral = false)
        {
            if (floral) records.Add(World(Next(), [Player(100, true, time + 4)]));
            Boss(circle ? 32794u : 32792u);
            CastNpc(20, circle ? 31760u : 31759u);
            Checkpoint($"Giving {(circle ? "circle" : "donut")} floral={floral}", () =>
            {
                Check(Aoes().Length >= 1 && dangers() >= 1, "Nophica actual in/out geometry published");
                Solve(p => circle ? Vector3.Distance(p, center) > 12 : Vector3.Distance(p, center) < 12, "in/out",
                    center + Vector3.UnitZ * (circle ? 10 : 20));
                if (floral) Check(Lines().Length == 1
                    && Items(Model(), "ActiveRules").Any(r => (string)Read(r, "Component")! == "FloralHaze"),
                    "Nophica real physical slot59 cold status projects one line without facing request");
            });
            Boss(0); Effect(circle ? 31760u : 31759u); CastNpc(20);
            if (floral) records.Add(World(Next(), [Player(100)]));
        }
        void Harvest() { Boss(31773); Boss(0); }
        void Plenty(bool floral)
        {
            Boss(31752); Boss(0);
            Map(0x02000200);
            Checkpoint("Arena warning raw donut", () => Check(Aoes().Length == 1 && dangers() == 1,
                "Nophica warning is navigation and display"));
            Map(0x00400004);
            Checkpoint("Arena restore preserves warning", () => Check(Aoes().Length == 1,
                "Nophica restore cannot clear existing warning"));
            Map(0x00020001);
            Checkpoint("Arena shrink clears warning", () => Check(Aoes().Length == 0 && dangers() == 0
                && (float)Read(Model(), "SampleRadius")! == 28, "Nophica current arena radius 28"));
            if (floral) { Boss(32235); Boss(0); }
            Giving(false); Giving(true, floral); Harvest(); Map(0x00080004);
        }
        void Gale()
        {
            Boss(31755); CastNpc(20, 31758); Boss(0);
            Checkpoint("ReapersGale actual rectangle", () => Check(Aoes().Length == 1 && dangers() == 1,
                "Nophica ReapersGale remains until ordinary Finish"));
            Effect(31758); CastNpc(20);
        }
        void Breath(int count)
        {
            Boss(31775); Boss(0);
            records.Add(World(Next(), [
                Npc(300, oid: 0x1EB845, point: center + Vector3.UnitX * 15),
                Npc(301, oid: 0x1EB846, point: center - Vector3.UnitX * 15)]));
            for (var i = 0; i < count; ++i)
                records.Add(World(Next(), [Npc((ulong)(310 + i), oid: (uint)(i % 2 == 0 ? 0x1EB843 : 0x1EB844))]));
            Checkpoint("Matrons first only " + count, () =>
            {
                Check(Aoes().Length == 1 && dangers() == 1 && Items(Script(), "PredictedDamage").Length == 0,
                    "Nophica source Matrons is donut queue without invented tower damage");
                Solve(p => Vector3.Distance(p, center + Vector3.UnitX * 15) < 8, "Matrons safe inner circle");
            });
            for (var i = 0; i < count; ++i) Effect(i % 2 == 0 ? 31777u : 31776u);
            for (var i = 0; i < count; ++i)
                records.Add(Frame(1118, Next(), [], removed: [(ulong)(310 + i)]));
            Checkpoint("Matrons window retired " + count, () => Check(!Components().Contains("MatronsBreath")
                && Aoes().Length == 0, "Nophica Effect threshold retires new component"));
        }
        double combinationAt = 0;
        void Combination()
        {
            Boss(31752); Boss(0); Boss(32235); Boss(0); Boss(31769); Boss(0);
            CastNpc(21, 31772);
            Boss(31756); CastNpc(20, 31758); Boss(0);
            Checkpoint("Landwaker Gale simultaneous actual consumers", () => Check(Aoes().Length == 2 && dangers() == 2,
                "Nophica simultaneous circles and rectangles retain separate lists"));
            Effect(31758); Boss(32792); CastNpc(20);
            CastNpc(20, 31759);
            records.Add(World(Next(), [Player(100, true, time + 4)]));
            Checkpoint("Floral hot status and Giving overlap", () => Check(Lines().Length == 1
                && Match("/march/0/actor").Length == 1
                && !(bool)Read(Match("/march/0/actor").Single(), "OutlineOnly")!
                && Components().Contains("FloralHaze") && dangers() == 1, "Nophica projected direction marker and line beside independent actual danger"));
            records.Add(World(Next(), [Player(100, true, time + 4, center + Vector3.UnitX * 25)]));
            Checkpoint("Floral outside projected direction at current boundary", () =>
            {
                var marker = Match("/march/0/actor").Single();
                var geometry = Read(marker, "Geometry")!;
                Check((bool)Read(marker, "OutlineOnly")!
                    && Vector3.Distance((Vector3)Read(geometry, "Position")!, center + Vector3.UnitX * 34) < .0001f
                    && Items(geometry, "WorldPoints").Length == 3 && dangers() == 1,
                    "Nophica outside projected triangle at ray boundary, independent from navigation");
            });
            records.Add(World(Next(), [Player(100, true, time + 4)]));
            Boss(0); Effect(31759); CastNpc(20);
            Boss(31761); CastNpc(20, 31764, point: center + Vector3.UnitX * 3); Boss(0);
            combinationAt = time + .01;
            Checkpoint("Sowing future first imminent last raw clocks", () =>
            {
                Check(Aoes().Length == 2 && dangers() == 2 && Lines().Length == 1,
                    "Nophica source Sowing publishes two actual circles");
                var model = Read(Model(), "NophicaSowing")!;
                var line = Items(model, "Lines").Single();
                Check((int)Read(line, "Left")! == 10
                    && (Vector3)Read(line, "Advance")! == Vector3.UnitZ * 5, "Nophica Sowing locked Actor direction");
            });
            Effect(31764);
            Checkpoint("Sowing Effect never consumes", () => Check((int)Read(Read(Model(), "NophicaSowing")!, "NumCasts")! == 0,
                "Nophica source ordinary Finish only"));
            CastNpc(20);
            Giving(true);
            Harvest(); records.Add(World(Next(), [Player(100)])); CastNpc(21);
            Checkpoint("Combination retires Floral and Sowing", () => Check(Components().SequenceEqual(new[] { "ArenaBounds" })
                && Lines().Length == 0 && dangers() == 0, "Nophica Harvest releases both retained components"));
        }
        Abundance(); Plenty(false); Gale(); Plenty(true); Breath(3); Abundance(); Combination(); Breath(6);
        Boss(31766, target: 101);
        Checkpoint("Furrow unbounded stack real solver and priority", () =>
        {
            Check(Match("/nophica/priority/23").Length == 1 && dangers() == 0
                && Items((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "GoalAreas").Length == 1,
                "Nophica source unbounded stack MP Goal adaptation");
            Solve(p => Vector3.Distance(p, center + Vector3.UnitX * 10) <= 6, "join Furrow");
        });
        Boss(0);
        Boss(31778); CastNpc(20, 31779, 101);
        Checkpoint("HeavensEarth CircleBait Raidwide tag", () =>
        {
            Check(Match("/nophica/priority/23").Length == 1 && dangers() == 1
                && (string)Read(Items(Script(), "PredictedDamage").Single(), "Type")! == "Raidwide",
                "Nophica source radius overload preserves raw damage tag and target priority");
        });
        Effect(31779);
        Checkpoint("HeavensEarth Effect keeps bait", () => Check(Items(Model(), "Casts").Any(c =>
            (string)Read(Read(c, "Rule")!, "Component")! == "HeavensEarth"), "Nophica ordinary Finish owns removal"));
        CastNpc(21, 31779);
        Checkpoint("HeavensEarth own outline width one", () =>
        {
            var baits = Match("/virtue/wind/");
            var own = baits.Where(p => (bool)Read(p, "OutlineOnly")!).ToArray();
            Check(baits.Length == 2 && own.Length == 1 && (float?)Read(own[0], "StrokeThickness") == 1,
                "Nophica own bait source foreground width one alongside other target background");
        });
        CastNpc(21);
        Boss(0); CastNpc(20); Abundance(); Abundance(); Combination();
        Checkpoint("Complete source normal chain no overdue", () => Check(State() == 0xFF0000
            && Items(Read(Model(), "NophicaTimeline")!, "Diagnostics").Length == 0,
            "Nophica actual DLL reaches TODO tail without timeout"));
        load(ID, records);
        foreach (var checkpoint in checks)
        {
            Seek(checkpoint.At); checkpoint.Verify();
            Console.WriteLine("PASS native Nophica actual " + checkpoint.Label);
        }
        Seek(.01); Seek(combinationAt);
        Check(Aoes().Length == 2 && dangers() == 2, "Nophica backward Seek rebuilds events without stale outputs");
        Release();
        Console.WriteLine("PASS native Nophica actual inverse Seek and owner release");
        load(ID, [Header(1118), World(0, [Npc(1, combat: false), Npc(20), Player(100), Player(101)], true)]);
        Seek(.01);
        Check(Match("/nophica/primary").Length == 1 && Components().Length == 0 && dangers() == 0,
            "Nophica pre-pull primary drawing without active historical components");
        Release();
        Console.WriteLine("PASS native Nophica actual pre-pull display");
        string Director(double at, uint command) => JsonSerializer.Serialize(new
        {
            t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Timestamp = Start.AddSeconds(at) },
        });
        var resetRecords = records.Where(r => JsonNode.Parse(r)?["t"]?.GetValue<double>() is not { } at || at < combinationAt).ToList();
        resetRecords.AddRange([Director(combinationAt + 1, 0x40000005), World(combinationAt + 1.1, []),
            Director(combinationAt + 2, 0x40000011), World(combinationAt + 2.1, []),
            Frame(1118, combinationAt + 3, [], removed: [1]), World(combinationAt + 4, [Npc(1)]), World(combinationAt + 5, [])]);
        load(ID, resetRecords); Seek(combinationAt);
        var retired = Read(Model(), "Primary")!;
        Seek(combinationAt + 1.2);
        Check(Read(Model(), "NophicaTimeline") == null && Read(Model(), "Primary") == null
            && previews().Length == 0 && dangers() == 0 && Lines().Length == 0, "Nophica wipe releases all outputs");
        Seek(combinationAt + 2.2);
        Check(Read(Model(), "Primary") == null && previews().Length == 0, "Nophica reset cannot reload retired Actor");
        Seek(combinationAt + 4.2);
        Check(!ReferenceEquals(retired, Read(Model(), "Primary")) && State() == 0
            && Components().SequenceEqual(new[] { "ArenaBounds" }), "Nophica fresh generation no historical map/status recovery");
        Release();
        Console.WriteLine("PASS native Nophica actual Director retirement and fresh Actor");

        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.Nophica", true)!;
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
                    _ => throw new InvalidOperationException("Unexpected Nophica owner host " + name),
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
            Tick(0); Tick(.1, 31780); Tick(.2);
            Tick(.3, 31752); Tick(.4); Tick(.5, 32792); Tick(.6, 32792, 31759);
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
        var first = Instance("nophica-owner-a/");
        var second = Instance("nophica-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => ownerNow));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 2 && Aoes().Length == 2 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Nophica independent ARR owners retain geometry without execution");
            first.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("nophica-owner-a/")),
                "Nophica first release preserves second owner");
            first = Instance("nophica-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("nophica-owner-b/")),
                "Nophica reverse release preserves first owner");
            replay = false; first.Render();
            Check((bool)Read(runtime.Setting, "RuntimeMovementRequested")!, "Nophica live owner hands off movement request");
            replay = true; first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Nophica live to ARR revokes execution and retains planning");
            smart.SetValue(settings, false); first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Nophica master movement switch retains planning and releases execution");
        }
        finally
        {
            first.Clear(); second.Clear();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed); clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0
            && Read((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
            "Nophica final owner releases shared registry boundary");
        Console.WriteLine("PASS native Nophica actual dual owners both release orders live ARR and movement switch isolation");
    }
}
