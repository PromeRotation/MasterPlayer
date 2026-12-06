using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMenphinaReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.menphina";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var center = new Vector3(800, 0, 750);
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
            ulong target = 100, bool combat = true)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, center, 0, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(id, oid ?? (id == 1 ? 0x3D70u : 0x233Cu), center, combat: id == 1 && combat,
                cast: cast, subKind: 5, isEnemy: true, targetable: targetable, dead: dead,
                objectIndex: id == 1 ? (ushort)2 : id == 70 ? (ushort)4 : (ushort)6);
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
        string IconRecord(double at, ulong actor) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = actor == 100 ? 101UL : 100UL, MarkerId = 412u, Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Menphina actual routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Menphina MP replay prevents actual execution");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(model, "MenphinaTimeline") == null
                && Items(model, "ActiveRules").Length == 0 && Items(model, "SeekerBaits").Length == 0,
                "Menphina stop releases all native component owners");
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
            Check((float)Read((object)options, "HardSafetyMargin")! == .5f, "Menphina real solver keeps default safety margin");
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            var point = (Vector3?)result.TargetPosition;
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!
                && point.HasValue && safe(point.Value), "Menphina real solver " + label + ": " + result.Status + "/" + point);
        }

        // Independent concrete event chain: no reflection-created components
        // and no production timeline data are used to create this recording.
        var records = new List<string> { Header(1118), World(0, [Npc(1), Npc(20), Npc(21), Npc(22), Player(100), Player(101)], true) };
        var checks = new List<(double At, string Label, Action Verify)>();
        double time = 0;
        double Next() => time += .1;
        void CastNpc(ulong id, uint action = 0, ulong target = 100)
        {
            var at = Next(); records.Add(World(at, [Npc(id, action, at, target: target)]));
        }
        void Boss(uint action) => CastNpc(1, action);
        void Effect(uint action) { var at = Next(); records.Add(EffectRecord(at, action)); }
        void Icon(ulong actor) { var at = Next(); records.Add(IconRecord(at, actor)); }
        void Checkpoint(string label, Action verify) => checks.Add((time + .01, label, verify));
        void Blue(bool mounted)
        {
            Boss(mounted ? 31739u : 31738u); Boss(0);
            Checkpoint("CastCounter has no damage prediction", () => Check(Items(Script(), "PredictedDamage").Length == 0, "Menphina no raidwide invented by counter"));
            Effect(31740);
        }
        void Frost(uint visual, uint cleave = 31693, bool second = false)
        {
            Boss(visual); CastNpc(20, cleave);
            if (second) CastNpc(21, 31713);
            var expected = second ? 2 : 1;
            Checkpoint("Frost append active raw cones " + visual, () =>
            {
                Check(Aoes().Length == expected && dangers() == expected, "Menphina raw Frost published through both drawing and navigation");
                if (!second) Solve(p => p.Z < center.Z, "outside half-arena");
            });
            Boss(0); CastNpc(20);
            Checkpoint("Frost first ordinary Finish clears all " + visual, () => Check(Aoes().Length == 0 && dangers() == 0, "Menphina shared Finish clears all cleaves"));
            if (second) CastNpc(21);
        }
        void Kiss(bool mounted)
        {
            Icon(100); Icon(101); Boss(mounted ? 31736u : 31735u);
            Checkpoint("Lunar original Icon actor default clock outline and priority", () =>
            {
                Check(Items(Model(), "SeekerBaits").Select(b => (ulong)Read(Read(Read(b, "Target")!, "Actor")!, "Id")!)
                    .SequenceEqual(new ulong[] { 100, 101 }), "Menphina Icon actor ignores targetID");
                var outline = Match("/outline").Single();
                Check((float?)Read(outline, "StrokeThickness") == 1
                    && Match("/menphina/priority/23").Length == 1 && Items(Script(), "PredictedDamage").Length == 0,
                    "Menphina own outline one pixel source thickness and exact priority");
                Check(Items(Model(), "SeekerBaits").All(b => (DateTime)Read(b, "Activation")! == default), "Menphina Lunar raw default activation");
            });
            Boss(0); Effect(31737);
            Checkpoint("Lunar one real Effect clears all", () => Check(Items(Model(), "SeekerBaits").Length == 0
                && Match("/seeker/bait/").Length == 0, "Menphina no per-target partial clear"));
        }
        void LightOne(bool mounted)
        {
            Boss(mounted ? 31682u : 31672u); Boss(0);
            Boss(mounted ? 31685u : 31675u); Boss(0);
            CastNpc(20, 31676);
            Checkpoint("FirstBlush delayed activation cold helper line", () => Check(Aoes().Length == 1 && dangers() == 1, "Menphina actual FirstBlush"));
            if (mounted) { Boss(31714); Boss(0); Boss(31716); CastNpc(21, 31713); }
            CastNpc(20); Effect(31676);
            if (mounted) { Boss(0); CastNpc(21); }
        }
        void LightFour(bool mounted, bool frost)
        {
            Boss(mounted ? 31683u : 31673u); Boss(0);
            Boss(mounted ? 31685u : 31675u); Boss(0);
            CastNpc(20, 31677);
            Checkpoint("LoversBridgeShort independent radius19", () => Check(Aoes().Length == 1, "Menphina actual short moons"));
            if (mounted && frost) { Boss(31695); CastNpc(22, 31697); }
            CastNpc(20); Effect(31677);
            CastNpc(21, 31678);
            if (!mounted) { Boss(31691); CastNpc(22, 31693); }
            Checkpoint("LoversBridgeLong window and combo", () => Check(Aoes().Length >= 1, "Menphina actual long moons"));
            if (mounted && frost) { Boss(0); CastNpc(22); CastNpc(21); Effect(31678); }
            else
            {
                CastNpc(21); Effect(31678);
                if (!mounted) { Boss(0); CastNpc(22); }
            }
        }
        void Mirror(bool mounted)
        {
            Boss(mounted ? 31402u : 31733u); CastNpc(22, 31734); Boss(0);
            Boss(mounted ? 31707u : 31688u);
            if (mounted) { CastNpc(20, 31709); CastNpc(21, 31711); }
            else CastNpc(20, 31690);
            Checkpoint("SilverMirror survives following visual cast", () => Check(Components().Contains("SilverMirror") && Aoes().Length >= 2,
                "Menphina Mirror delayed deactivation"));
            Boss(0);
            Checkpoint("SilverMirror exits on following CastEnd", () => Check(!Components().Contains("SilverMirror"), "Menphina exact Mirror exit"));
            CastNpc(22);
            if (mounted) { CastNpc(20); CastNpc(21); }
            else
            {
                Effect(31690); Effect(31690); Effect(31690); CastNpc(20);
                Boss(31686); CastNpc(20, 31687);
                Checkpoint("WinterHalo donut navigation and real solver", () =>
                {
                    Check(Aoes().Length == 1 && dangers() == 1, "Menphina actual WinterHalo");
                    Solve(p => Vector3.Distance(p, center) < 10, "inside donut hole");
                });
                Boss(0); CastNpc(20);
            }
        }
        void Beam()
        {
            Boss(31731); Boss(0); CastNpc(20, 31732, 101); Boss(31703); CastNpc(21, 31713);
            Checkpoint("KeenMoonbeam original target high Party23", () => Check(Match("/menphina/priority/23").Length == 1
                && dangers() >= 1, "Menphina actual spread priority and danger"));
            CastNpc(20); Boss(0); CastNpc(21);
        }
        void Rays()
        {
            Boss(33017); CastNpc(20, 33018, 101);
            Checkpoint("MoonsetRays inside only Boss CastEnd window", () => Check(Components().Contains("MoonsetRays")
                && Match("/menphina/priority/23").Length == 1, "Menphina actual stack active window"));
            Boss(0);
            Checkpoint("MoonsetRays removed before helper ordinary Finish", () => Check(!Components().Contains("MoonsetRays")
                && Match("/menphina/priority/23").Length == 0 && dangers() == 0, "Menphina source stack retirement"));
            CastNpc(20);
        }
        Blue(false); LightOne(false); Frost(31691); Kiss(false); Mirror(false); LightFour(false, true);
        Boss(31420);
        var addsAt = Next(); records.Add(World(addsAt, [Npc(1, targetable: false)]));
        var pillarsAt = Next(); records.Add(World(pillarsAt, [Npc(70, oid: 0x3E79)]));
        CastNpc(20, 32870); CastNpc(21, 31732, 101);
        Checkpoint("Pillar Adds zero priority enemy and AncientBlizzard spread", () =>
        {
            Check(Match("/menphina/enemy/70").Length == 1 && Match("/menphina/enemy/1").Length == 0
                && (ulong)Read(Script(), "PlannedTargetId")! == 70 && Aoes().Length == 1, "Menphina actual Adds selected and drawn");
            var ordered = previews().Select(p => (string)Read(p, "Id")!).ToArray();
            Check(Array.FindIndex(ordered, id => id.Contains("/menphina/enemy/70"))
                < Array.FindIndex(ordered, id => id.Contains("/spread/")),
                "Menphina Pillar foreground precedes StackSpread foreground in component activation order");
        });
        CastNpc(20); CastNpc(21);
        var deadAt = Next(); records.Add(World(deadAt, [Npc(70, oid: 0x3E79, dead: true)]));
        Effect(32868);
        var returnAt = Next(); records.Add(World(returnAt, [Npc(1)]));
        Frost(31703, 31709, true);
        Boss(31714); Boss(0); Frost(31716, 31722, true);
        Blue(true); Beam();
        Boss(31726); Boss(0); CastNpc(20, 31727);
        Checkpoint("CrateringChill source radius20 proximity", () => Check(Aoes().Length == 1 && (float)Read(Read(Aoes().Single(), "Geometry")!, "Radius")! == 20, "Menphina no fabricated range60"));
        Boss(31725); Boss(0); CastNpc(20); Effect(31727);
        Boss(31715); Boss(0); Boss(31720); CastNpc(20, 31713); CastNpc(21, 31724); Boss(0); CastNpc(21); CastNpc(20);
        Rays(); LightFour(true, false); Mirror(true); LightOne(true); Rays(); Kiss(true);
        LightFour(true, true); Blue(true); Kiss(true); Beam();
        Checkpoint("complete normal timeline reaches permanent TODO tail", () => Check(State() == 0xFF0000
            && Components().Length == 0 && Items(Read(Model(), "MenphinaTimeline")!, "Diagnostics").Length == 0,
            "Menphina complete event chain without overdue or synthetic tail"));
        var finalAt = Next(); records.Add(World(finalAt, []));
        load(ID, records);
        foreach (var check in checks)
        {
            Seek(check.At);
            check.Verify();
            Console.WriteLine("PASS native Menphina actual " + check.Label);
        }
        Seek(checks.First(c => c.Label.StartsWith("Frost append")).At);
        Check(Aoes().Length == 1, "Menphina reverse seek rebuilds component windows");
        Release();
        Console.WriteLine("PASS native Menphina actual reverse Seek owner release and MP replay execution isolation");

        load(ID, [Header(1118), World(0, [Npc(1, combat: false), Player(100)], true), World(1, [])]);
        Seek(.1);
        Check(Match("/menphina/enemy/1").Length == 1 && dangers() == 0
            && Read(Model(), "MenphinaTimeline") == null, "Menphina pre-pull primary drawing without combat navigation");
        Release();
        Console.WriteLine("PASS native Menphina actual pre-pull loaded primary display");

        var frostAt = checks.First(c => c.Label.StartsWith("Frost append")).At;
        string Director(double at, uint command) => JsonSerializer.Serialize(new
        {
            t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Timestamp = Start.AddSeconds(at) },
        });
        var resetRecords = records.Where(r => JsonNode.Parse(r)?["t"]?.GetValue<double>() is not { } at || at < frostAt).ToList();
        resetRecords.AddRange([Director(frostAt + 1, 0x40000005), World(frostAt + 1.1, []),
            Director(frostAt + 2, 0x40000011), World(frostAt + 2.1, []),
            Frame(1118, frostAt + 3, [], removed: [1]), World(frostAt + 4, [Npc(1)]), World(frostAt + 5, [])]);
        load(ID, resetRecords);
        Seek(frostAt);
        var oldModel = Model();
        var retiredPrimary = Read(oldModel, "Primary")!;
        Check(dangers() == 1, "Menphina reset fixture begins with active Frost");
        Seek(frostAt + 1.2);
        Check(Read(Model(), "MenphinaTimeline") == null && Read(Model(), "Primary") == null
            && previews().Length == 0 && dangers() == 0, "Menphina wipe clears every dynamic component output");
        Seek(frostAt + 2.2);
        Check(Read(Model(), "Primary") == null && previews().Length == 0,
            "Menphina retired same Actor stays retired across reset and subsequent frames");
        Seek(frostAt + 4.2);
        Check(!ReferenceEquals(retiredPrimary, Read(Model(), "Primary")) && Components().Length == 0
            && State() == 0 && dangers() == 0, "Menphina new Actor generation starts fresh timeline without old history");
        Release();
        Console.WriteLine("PASS native Menphina actual Director retirement continuous frames and fresh generation");

        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.Menphina", true)!;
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
                    _ => throw new InvalidOperationException("Unexpected Menphina owner host " + name),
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
            Tick(0); Tick(.1, 31738); Tick(.2); Hit(31740);
            Tick(.3, 31672); Tick(.4); Tick(.5, 31675); Tick(.6);
            Tick(.7, helper: 31676); Tick(.8); Hit(31676);
            Tick(.9, 31691); Tick(1, 31691, 31693);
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
        var first = Instance("menphina-owner-a/");
        var second = Instance("menphina-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => ownerNow));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 2 && Aoes().Length == 2 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Menphina two independent ARR owners retain planning without execution");
            first.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("menphina-owner-a/")),
                "Menphina first owner release preserves second");
            first = Instance("menphina-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("menphina-owner-b/")),
                "Menphina reverse release preserves first");
            replay = false; first.Render();
            Check((bool)Read(runtime.Setting, "RuntimeMovementRequested")!, "Menphina live owner requests movement planning handoff");
            replay = true; first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Menphina live to ARR revokes execution while preserving geometry");
        }
        finally
        {
            first.Clear(); second.Clear();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed); clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0
            && Read((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
            "Menphina final owner releases boundary and previews");
        Console.WriteLine("PASS native Menphina actual dual owners both release orders and live to ARR execution isolation");
    }
}
