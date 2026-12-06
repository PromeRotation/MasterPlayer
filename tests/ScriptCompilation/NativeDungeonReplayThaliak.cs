using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunThaliakReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.thaliak";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = plugin.GetType().GetProperty("AoeVisibility", FLAGS)!.GetValue(plugin)!;
        var center = new Vector3(-945, 0, 945);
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
            return Actor(id, oid ?? (id == 1 ? 0x404Cu : 0x233Cu), point ?? center, combat: id == 1 && combat,
                cast: cast, subKind: 5, isEnemy: true, targetable: targetable, dead: dead,
                objectIndex: id == 1 ? (ushort)2 : (ushort)(id * 2));
        }
        object Player(ulong id, bool immune = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, center + (id == 100 ? Vector3.UnitZ : Vector3.UnitX) * 10, subKind: 4))!;
            if (immune) node["Statuses"] = new JsonArray(JsonSerializer.SerializeToNode(new
                { Id = 1209u, Param = 0, SourceId = id, ExpiresAt = Start.AddSeconds(100), SlotIndex = 59 }));
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1178, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 23, EntityId = 101UL }]);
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
                "Thaliak actual routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Thaliak MP replay prevents execution");
            stop();
            Check(previews().Length == 0 && Lines().Length == 0 && dangers() == 0 && Read(model, "ThaliakTimeline") == null
                && Items(model, "ActiveRules").Length == 0 && Read((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
                "Thaliak stop releases dynamic components and boundary owner");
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
            Check((float)Read(options, "HardSafetyMargin")! == .5f, "Thaliak solver retains default safety margin");
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            var point = (Vector3?)result.TargetPosition;
            Check((bool)result.IsSuccess && !(bool)Read(result, "IsLeastDangerFallback")!
                && point.HasValue && safe(point.Value), "Thaliak real solver " + label + ": " + result.Status + "/" + point);
        }

        string IconRecord(double at, uint icon, ulong target = 101) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = 100UL, TargetId = target, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        var records = new List<string> { Header(1178),
            World(0, [Npc(1), Npc(20), Player(100), Player(101)], true) };
        var checks = new List<(double At, string Label, Action Verify)>();
        double time = 0;
        double Next() => time += .1;
        void CastNpc(ulong id, uint action = 0, ulong target = 100, Vector3? point = null)
        {
            var at = Next();
            records.Add(World(at, [Npc(id, action, at, target: target, point: point)]));
        }
        void Boss(uint action) => CastNpc(1, action);
        void Effect(uint action) { var at = Next(); records.Add(EffectRecord(at, action)); }
        void Map(byte index, uint state) { var at = Next(); records.Add(MapRecord(at, index, state)); }
        void Icon(uint icon, ulong target = 101) { var at = Next(); records.Add(IconRecord(at, icon, target)); }
        void Checkpoint(string label, Action verify) => checks.Add((time + .01, label, verify));
        void Counter()
        {
            Boss(35025); Boss(0);
            Checkpoint("Katarraktes no invented damage", () => Check(Items(Script(), "PredictedDamage").Length == 0,
                "Thaliak source CastCounter remains a counter"));
            Effect(35034);
        }
        void Knockback(bool crash)
        {
            Boss(crash ? 35013u : 35012u); Boss(0);
            Checkpoint("Rheognosis foreground no added AI " + crash, () => Check(Lines().Length == 1
                && dangers() == 0, "Thaliak source GenericKnockback is display and hint only"));
            records.Add(World(Next(), [Player(100, true)]));
            Checkpoint("Rheognosis physical slot59 immunity " + crash, () => Check(Lines().Length == 0 && dangers() == 0,
                "Thaliak real status slot59 suppresses display movement"));
            records.Add(World(Next(), [Player(100)]));
            Checkpoint("Rheognosis hot status Lose restores display " + crash, () => Check(Lines().Length == 1,
                "Thaliak immunity Lose preserves locked original knockback"));
            if (crash) Map(0, 0x01000001);
            CastNpc(20, 35015); Effect(35015);
            Checkpoint("Knockback Effect cannot consume ordinary Finish", () => Check(Components().Contains("RheognosisKnockback"),
                "Thaliak ordinary Finish owns knockback retirement"));
            CastNpc(20);
            if (!crash) return;
            Checkpoint("Crash five predicted rectangles exact source color", () =>
            {
                Check(Aoes().Length == 5 && dangers() == 5
                    && Aoes().All(p => Read(p, "Color") == null), "Thaliak exaflares future first non-danger color");
            });
            for (var i = 0; i < 5; ++i)
            {
                CastNpc(20, point: center + new Vector3(-24 + i * 10, 0, 12));
                Effect(35016);
            }
        }
        void StackOrSpread(bool spread)
        {
            Boss(spread ? 35028u : 35032u);
            CastNpc(20, spread ? 35029u : 35033u, 101);
            Boss(0);
            Checkpoint(spread ? "Hydroptosis high slot danger" : "Thlipsis high slot Interesting", () =>
            {
                var goals = Items((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "GoalAreas").Length;
                Check(Match("/thaliak/priority/23").Length == 1 && dangers() == (spread ? 1 : 0) && goals == (spread ? 0 : 1),
                    $"Thaliak stack/spread real navigation and priority spread={spread} markers={Match("/thaliak/priority/23").Length} danger={dangers()} state={State():X} components={string.Join(",", Components())} casts={Items(Model(), "Casts").Length}");
                var color = (Vector4?)Read(Match("/thaliak/priority/23").Single(), "Color");
                Check(color == (spread ? new Vector4(1, 0, 0, 1) : new Vector4(192 / 255f, 192 / 255f, 192 / 255f, 1)),
                    "Thaliak priority exact display color");
                if (!spread) Solve(p => Vector3.Distance(p, center + Vector3.UnitX * 10) <= 6, "join unbounded stack goal");
            });
            Effect(spread ? 35029u : 35033u);
            Checkpoint("Stack Spread Effect keeps raw target " + spread, () => Check(Components().Contains(spread ? "Hydroptosis" : "Thlipsis"),
                "Thaliak no premature Effect exit"));
            CastNpc(20);
        }
        void Bank(uint action)
        {
            Boss(action);
            Checkpoint("Bank standard half arena solver " + action, () =>
            {
                Check(Aoes().Length == 1 && dangers() == 1, "Thaliak live Bank cone");
                Solve(p => p.Z < center.Z, "leave bank cone");
            });
            Boss(0);
        }
        void Rhyton(bool own = false)
        {
            Boss(35030); Icon(471, own ? 100UL : 101UL); Boss(0);
            Checkpoint("Rhyton original default Raidwide prediction own=" + own, () =>
            {
                Check(Match("/seeker/bait/").Length == 1 && Match("/thaliak/priority/23").Length == (own ? 0 : 1)
                    && Read(Items(Script(), "PredictedDamage").Single(), "Type")?.ToString() == "Raidwide",
                    "Thaliak source BaitAwayIcon damage and foreground target");
                if (own) Check((bool)Read(Match("/seeker/bait/").Single(), "OutlineOnly")!
                    && (float?)Read(Match("/seeker/bait/").Single(), "StrokeThickness") == 1,
                    "Thaliak own Rhyton exact outline thickness one");
            });
            Effect(35031);
        }
        void Triangles(bool second, bool final = false)
        {
            Boss(35017); Map(4, 0x00200010);
            Checkpoint("Border exact transition warning", () => Check(Aoes().Length == 1 && dangers() > 0,
                "Thaliak square minus triangle warning"));
            Boss(0); Map(4, 0x00020001); Map(5, 0x00020001);
            Checkpoint("Tetraktys three raw triangles real solver " + second, () =>
            {
                Check(Aoes().Length == 3 && dangers() == 3 && Read(Model(), "Arena")!.GetType().Name == "AllianceArenaGeometry",
                    "Thaliak confirmed source triangle arena and three predictions");
                Solve(p => Aoes().All(a => !(bool)Read(a, "Geometry")!.GetType().GetMethod("Contains")!.Invoke(
                    Read(a, "Geometry"), [p, 0f])!), "leave source SDTri triangles");
            });
            for (var i = 0; i < 3; ++i) Effect(35018);
            foreach (var index in new byte[] { 6, 7 })
            {
                Map(index, 0x00020001); for (var i = 0; i < 3; ++i) Effect(35018);
            }
            foreach (var index in new byte[] { 0xE, 0xF }) { Map(index, 0x00020001); Effect(35019); }
            if (second) Boss(35020);
            Map(0x10, 0x00020001); Effect(35019);
            if (!second) Boss(35020);
            Boss(0); Map(0x12, 0x00020001);
            Checkpoint("Kosmos tutorial rest ordered shape batches " + second, () => Check(Aoes().Length == (second ? 6 : 4),
                "Thaliak persistent Counter chooses correct exact combo"));
            Boss(35020); Effect(35022); if (second) Effect(35022); Boss(0);
            Map(0x12, 0x00020001); Effect(35022); Effect(35022);
            Map(4, 0x00080004);
            Checkpoint("Triangle restore retains cross-round Counter " + second, () => Check(
                Components().SequenceEqual(second && !final ? new[] { "TetraktuosKosmosCounter", "Rhyton" } : new[] { "TetraktuosKosmosCounter" })
                && Read(Model(), "Arena")!.GetType().Name == "RectangleGeometry", "Thaliak normal restore and Counter lifetime"));
        }
        void Glyph(bool bank)
        {
            Boss(35023); Boss(0); Map(0x17, 0x00020001);
            if (bank) Boss(35884);
            Icon(487, 100);
            Checkpoint("Hieroglyphika fourteen cells rotated north bank=" + bank, () =>
            {
                Check(Aoes().Length == (bank ? 15 : 14), "Thaliak glyph and independent live Bank");
                var cells = Items(Read(Model(), "ThaliakGlyphs")!, "Aoes");
                Check(cells.Length == 14 && (float)Read(cells[0], "Rotation")! == -.003f * (MathF.PI / 180f),
                    "Thaliak cardinal angle exact -0.003 degrees");
                Solve(p => Math.Abs(p.X - center.X + 6) <= 6 && Math.Abs(p.Z - center.Z - 18) <= 6
                    || Math.Abs(p.X - center.X - 18) <= 6 && Math.Abs(p.Z - center.Z + 18) <= 6,
                    "reach one of two actual rotated glyph safe cells");
            });
            records.Add(World(Next(), [Actor(100, 0, center + Vector3.UnitZ * 10, stackedStatus: 2518,
                statusExpiresAt: Start.AddSeconds(time + 100), subKind: 4)]));
            Effect(35024);
            records.Add(World(Next(), [Player(100)]));
            if (bank) Boss(0);
        }

        Counter(); Knockback(false); StackOrSpread(false); Bank(35026); Bank(35027); StackOrSpread(true); Rhyton();
        Triangles(false); Knockback(true); Glyph(false); Glyph(true); Triangles(true); Rhyton(true); Knockback(true);
        StackOrSpread(false); Glyph(true); StackOrSpread(true); Counter(); Triangles(true, true);
        Checkpoint("full normal nineteen groups permanent source tail", () => Check(State() == 0xFF0000
            && Components().SequenceEqual(new[] { "TetraktuosKosmosCounter" })
            && Items(Read(Model(), "ThaliakTimeline")!, "Diagnostics").Length == 0,
            "Thaliak complete normal event chain no timeout fallback"));
        records.Add(World(Next(), []));
        load(ID, records);
        foreach (var check in checks)
        {
            Seek(check.At); check.Verify(); Console.WriteLine("PASS native Thaliak actual " + check.Label);
        }
        var triangleAt = checks.First(c => c.Label.StartsWith("Tetraktys three")).At;
        Seek(triangleAt);
        Check(Aoes().Length == 3 && dangers() == 3, "Thaliak inverse Seek rebuilds triangle map windows");
        Release();
        Console.WriteLine("PASS native Thaliak actual inverse Seek and MP execution isolation");
        load(ID, [Header(1178), World(0, [Npc(1, combat: false), Player(100)], true), World(1, [])]);
        Seek(.1);
        Check(Match("/thaliak/enemy/1").Length == 1 && dangers() == 0 && Read(Model(), "ThaliakTimeline") == null,
            "Thaliak pre-pull primary drawing");
        Release();
        Console.WriteLine("PASS native Thaliak actual pre-pull primary display without timeline");

        string Director(double at, uint command) => JsonSerializer.Serialize(new
        {
            t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Timestamp = Start.AddSeconds(at) },
        });
        var resetRecords = records.Where(r => JsonNode.Parse(r)?["t"]?.GetValue<double>() is not { } at || at < triangleAt).ToList();
        resetRecords.AddRange([Director(triangleAt + 1, 0x40000005), World(triangleAt + 1.1, []),
            Director(triangleAt + 2, 0x40000011), World(triangleAt + 2.1, []),
            Frame(1178, triangleAt + 3, [], removed: [1]), World(triangleAt + 4, [Npc(1)]), World(triangleAt + 5, [])]);
        load(ID, resetRecords); Seek(triangleAt);
        var retired = Read(Model(), "Primary")!;
        Seek(triangleAt + 1.2);
        Check(Read(Model(), "ThaliakTimeline") == null && Read(Model(), "Primary") == null
            && previews().Length == 0 && dangers() == 0, "Thaliak wipe releases all dynamic outputs");
        Seek(triangleAt + 2.2);
        Check(Read(Model(), "Primary") == null && previews().Length == 0, "Thaliak reset cannot reload retired Actor");
        Seek(triangleAt + 4.2);
        Check(!ReferenceEquals(retired, Read(Model(), "Primary")) && State() == 0 && Components().Length == 0,
            "Thaliak fresh generation starts with no historical map or components");
        Release();
        Console.WriteLine("PASS native Thaliak actual Director retirement and fresh Actor cold history");
        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.Thaliak", true)!;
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
                    _ => throw new InvalidOperationException("Unexpected Thaliak owner host " + name),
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
                    [actors, party, 100UL, ownerNow, true, null, null, (ushort)962]);
            }
            void Hit(uint action)
            {
                region.GetType().GetMethod("Effect", FLAGS)!.Invoke(region, [20UL, action, 100UL, null, 0u, null, 0, null]);
                region.GetType().GetMethod("Update", FLAGS)!.Invoke(region, [ownerNow, false]);
            }
            Tick(0); Tick(.1, 35025); Tick(.2); Hit(35034);
            Tick(.3, 35012); Tick(.4); Tick(.5, helper: 35015); Tick(.6);
            Tick(.7, 35032); Tick(.8, 35032, 35033); Tick(.9); Tick(1, 35026);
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
        var first = Instance("thaliak-owner-a/");
        var second = Instance("thaliak-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => ownerNow));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 2 && Aoes().Length == 2 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Thaliak independent ARR owners retain geometry without execution");
            first.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("thaliak-owner-a/")),
                "Thaliak first release preserves second owner");
            first = Instance("thaliak-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("thaliak-owner-b/")),
                "Thaliak reverse release preserves first owner");
            replay = false; first.Render();
            Check((bool)Read(runtime.Setting, "RuntimeMovementRequested")!, "Thaliak live owner hands off movement request");
            replay = true; first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Thaliak live to ARR revokes execution and retains planning");
            smart.SetValue(settings, false); first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Thaliak master movement switch retains planning and releases execution");
        }
        finally
        {
            first.Clear(); second.Clear();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed); clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0
            && Read((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
            "Thaliak final owner releases shared registry boundary");
        Console.WriteLine("PASS native Thaliak actual dual owners both release orders live ARR and movement switch isolation");
    }
}
