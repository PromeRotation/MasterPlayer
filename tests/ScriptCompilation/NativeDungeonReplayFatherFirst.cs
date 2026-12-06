using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunFatherFirstReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.quest.afatherfirst";
        const uint TERRITORY = 1210;
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = plugin.GetType().GetProperty("AoeVisibility", FLAGS)!.GetValue(plugin)!;
        var center = new Vector3(0, 0, 49);
        object? Read(object obj, string name)
        {
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                if (type.GetProperty(name, FLAGS) is { } property) return property.GetValue(obj);
                if (type.GetField(name, FLAGS) is { } field) return field.GetValue(obj);
            }
            throw new MissingMemberException(obj.GetType().Name, name);
        }
        object[] Items(object obj, string name) => ((IEnumerable)Read(obj, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object[] Match(string key) => previews().Where(p => ((string)Read(p, "Id")!).Contains(key)).ToArray();
        object[] Aoes() => Match("/aoe/");
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object Npc(ulong id, uint action = 0, double at = 0, bool combat = true, uint? oid = null,
            Vector3? point = null, bool dead = false, bool targetable = true, int state = 0, float total = 5)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, 0, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            var node = JsonSerializer.SerializeToNode(Actor(id, oid ?? (id == 1 ? 0x4176u : 0x233Cu),
                point ?? center, combat: id == 1 && combat, cast: cast, subKind: 5,
                isEnemy: true, dead: dead, targetable: targetable, objectIndex: (ushort)(id * 2)))!;
            node["EventState"] = state;
            return node;
        }
        object Player(Vector3? point = null, float rotation = 0, bool immune = false)
        {
            var node = JsonSerializer.SerializeToNode(Actor(100, 0, point ?? center, subKind: 4))!;
            node["Rotation"] = rotation; node["HitboxRadius"] = .5f;
            if (immune) node["Statuses"] = new JsonArray(JsonSerializer.SerializeToNode(new
                { Id = 160u, Param = 0, SourceId = 100UL, ExpiresAt = Start.AddSeconds(100), SlotIndex = 59 }));
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(TERRITORY, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }]);
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionId = action, ActionType = 1, MainTargetId = 100UL,
                GlobalSequence = (uint)(at * 1000), Targets = new[] { 100UL }, Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Father actual routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Father MP replay prevents execution");
            stop();
            Check(previews().Length == 0 && Lines().Length == 0 && dangers() == 0
                && Items(Read(model, "FatherDual")!, "Aoes").Length == 0
                && Items(Read(model, "FatherSun")!, "Aoes").Length == 0
                && Read(Snapshot(), "ArenaBoundary") == null, "Father stop releases model references and owner outputs");
        }
        void Solve(Func<Vector3, bool> safe, Vector3 start, string label)
        {
            var snapshot = Snapshot();
            const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                [start, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("GridResolution")!.SetValue(options, .25f);
            Check((float)Read(options, "HardSafetyMargin")! == .5f, "Father actual solver retains default margin");
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            var point = (Vector3?)result.TargetPosition;
            Check((bool)result.IsSuccess && !(bool)Read(result, "IsLeastDangerFallback")!
                && point.HasValue && safe(point.Value), "Father real solver " + label + ": " + result.Status + "/" + point);
        }
        foreach (var (name, action, isAoe) in new[]
        {
            ("FancyBladework", 36413u, false), ("BattleBreaker", 36414u, false),
            ("GloryBlaze", 36417u, true), ("CoiledStrike", 36407u, true),
            ("MorningStars1", 39135u, true), ("MorningStars2", 38819u, true),
        })
        {
            load(ID, [Header(TERRITORY), World(0, [Npc(1), Npc(20), Player()], true),
                World(.1, [Npc(20, action, .1)]), Effect(.2, action), World(.3, [Npc(20)])]);
            Seek(.21);
            Check(Aoes().Length == (isAoe ? 1 : 0) && dangers() == (isAoe ? 1 : 0),
                "Father standard actual geometry and Effect cannot finish " + name);
            if (!isAoe) Check(Items(Script(), "PredictedDamage").Length == 1
                && ((string?)Read(Script(), "MechanicHintsText"))?.Contains("Raidwide") == true,
                "Father actual Raidwide global hint and damage");
            Seek(.31);
            Check(Aoes().Length == 0 && dangers() == 0 && Items(Script(), "PredictedDamage").Length == 0,
                "Father standard ordinary Finish consumes " + name);
            Release();
            Console.WriteLine("PASS native Father actual standard " + name);
        }

        var records = new List<string> { Header(TERRITORY), World(0, [Npc(1), Npc(20), Npc(21), Player()], true),
            World(.1, [Npc(20, 36390, .1, total: 9)]),
            World(.2, [Npc(21, 35421, .2, total: 2)]), World(.3, [Npc(20)]), World(.4, [Npc(21)]) };
        records.Add(World(.5, Enumerable.Range(0, 12).Select(i => Npc((ulong)(300 + i),
            i % 2 == 0 ? 36409u : 36410u, .5, point: center + Vector3.UnitX * (i + .137f)))));
        records.Add(Effect(.6, 36412));
        records.Add(World(.7, [Npc(400, oid: 0x1E8D9B, point: center + Vector3.UnitZ * 19),
            Npc(401, oid: 0x1E8D9B, state: 7, point: center - Vector3.UnitX * 5)]));
        records.Add(World(.8, [Npc(20, 36397, .8), Player(rotation: .37f)]));
        records.Add(World(.9, [Player(center + Vector3.UnitX * 10, 1.7f)]));
        records.Add(World(1, [Player(immune: true)]));
        records.Add(World(1.1, [Player()]));
        records.Add(Effect(1.2, 36398));
        records.Add(World(1.3, [Npc(20)]));
        records.Add(Effect(1.4, 36397));
        records.Add(Frame(TERRITORY, 1.5, [], removed: [400]));
        records.Add(World(1.6, [Npc(400, oid: 0x1E8D9B, point: center - Vector3.UnitZ * 6),
            Npc(401, oid: 0x1E8D9B, dead: true, targetable: false)]));
        load(ID, records);
        Seek(.11);
        Check(Aoes().Length == 1 && dangers() == 2,
            $"Father first cross queried before later cone arrives: aoes={Aoes().Length} dangers={dangers()} dual={Items(Read(Model(), "FatherDual")!, "Aoes").Length} all={string.Join(',', previews().Select(p => Read(p, "Id")))}");
        Seek(.21);
        var dual = Items(Read(Model(), "FatherDual")!, "Aoes");
        Check(Aoes().Length == 2 && dangers() == 3 && (bool)Read(dual[0], "Risky")! && (bool)Read(dual[1], "Risky")!,
            $"Father queried cross risk remains sticky after second-cone sort: aoes={Aoes().Length} dangers={dangers()} risk={string.Join(',', dual.Select(a => Read(a, "Risky")))}");
        Seek(.31); Check(Aoes().Length == 1 && dangers() == 2, "Father cross caster Finish removes head; cross uses two rectangle solver handles");
        Seek(.51);
        Check(Aoes().Length == 12 && dangers() == 12 && Aoes().Count(p => Read(p, "Color") is Vector4 c && c == new Vector4(1, 0, 0, 1)) == 9,
            "Father twelve BurningSun circles retain order first nine danger");
        Seek(.61); Check(Aoes().Length == 11 && dangers() == 11, "Father BurningSun effect FIFO");
        Seek(.81);
        Check(Lines().Length == 1 && Match("/father/brawl/actor").Length == 1
            && Items(Snapshot(), "HardObstacles").Length == 1 && dangers() == 11,
            "Father Fire obstacle distinct from damage zones and Brawl only display");
        var firstMarker = (Vector3)Read(Read(Match("/father/brawl/actor").Single(), "Geometry")!, "Position")!;
        Seek(.91);
        Check(Lines().Length == 1 && firstMarker != (Vector3)Read(Read(Match("/father/brawl/actor").Single(), "Geometry")!, "Position")!,
            "Father dynamic current actor facing and position");
        Seek(1.01); Check(Lines().Length == 0 && Match("/father/brawl/actor").Length == 0,
            "Father real slot59 knockback immunity");
        Seek(1.21); Check(Lines().Length == 1, "Father unrelated36398 Effect preserves Brawl");
        Seek(1.31); Check(Lines().Length == 1, "Father ordinary Finish preserves Brawl");
        Seek(1.41); Check(Lines().Length == 0, "Father watched36397 Effect clears Brawl");
        Seek(1.61); Check(Items(Snapshot(), "HardObstacles").Length == 2,
            "Father live Fire old generation removed dead untargetable retained and EventState updated");
        Seek(.01); Seek(.81); Check(Lines().Length == 1 && Aoes().Length == 12, "Father inverse Seek rebuilds custom queues");
        Release();
        Console.WriteLine("PASS native Father actual custom queues Fire Brawl cold slots inverse Seek");

        foreach (var action in new[] { 38817u, 36420u })
        {
            var towerPoint = center + Vector3.UnitX * 8;
            load(ID, [Header(TERRITORY), World(0, [Npc(1), Npc(20), Player()], true),
                World(.1, [Npc(20, action, .1, point: towerPoint)]), Effect(.2, action), World(.3, [Npc(20)])]);
            Seek(.21);
            var tower = Match("/tower/").Single();
            Check((bool)Read(tower, "OutlineOnly")! && (float?)Read(tower, "StrokeThickness") == 2
                && dangers() == 1 && Items(Snapshot(), "GoalAreas").Length == 0
                && Items(Script(), "PredictedDamage").Length == 1, "Father actual independent empty tower complement and damage " + action);
            Solve(p => Vector3.Distance(p, towerPoint) <= 3, center, "join tower " + action);
            Seek(.31); Check(Match("/tower/").Length == 0 && dangers() == 0, "Father tower watched ordinary Finish");
            Release(); Console.WriteLine("PASS native Father actual tower solver " + action);
        }
        load(ID, [Header(TERRITORY), World(0, [Npc(1, combat: false), Player()], true)]);
        Seek(.01);
        Check(Match("/father/primary").Length == 1 && !(bool)Read(Model(), "Active")! && dangers() == 0,
            "Father pre-pull primary without active components");
        Release(); Console.WriteLine("PASS native Father actual pre-pull primary");

        load(ID, [Header(TERRITORY), World(0, [Npc(1, combat: false), Npc(20, 36407), Npc(21, 35421),
            Npc(400, oid: 0x1E8D9B), Player()], true), World(.2, [Npc(1)])]);
        Seek(.21);
        Check(Items(Read(Model(), "FatherDual")!, "Aoes").Length == 1 && Aoes().Length == 3
            && Items(Snapshot(), "HardObstacles").Length == 1, "Father cold activation replays current casts and lazy Fire");
        Release(); Console.WriteLine("PASS native Father actual cold activation");

        string Director(double at, uint command) => JsonSerializer.Serialize(new
        {
            t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Timestamp = Start.AddSeconds(at) },
        });
        load(ID, [Header(TERRITORY), World(0, [Npc(1), Npc(20), Player()], true),
            World(.1, [Npc(20, 35421, .1)]), Director(.2, 0x40000005), World(.3, []),
            Director(.4, 0x40000011), World(.5, []), Frame(TERRITORY, .6, [], removed: [1]),
            World(.7, [Npc(1)]), World(.8, [])]);
        Seek(.11); var retired = Read(Model(), "Primary")!;
        Seek(.31);
        Check(Read(Model(), "Primary") == null && Items(Read(Model(), "FatherDual")!, "Aoes").Length == 0
            && previews().Length == 0 && dangers() == 0 && Lines().Length == 0, "Father wipe releases all mechanism state");
        Seek(.51); Check(Read(Model(), "Primary") == null, "Father reset cannot reload retired Actor");
        Seek(.81); Check(Read(Model(), "Primary") != null && !ReferenceEquals(retired, Read(Model(), "Primary"))
            && Items(Read(Model(), "FatherDual")!, "Aoes").Length == 1,
            "Father fresh primary recovers only currently casting helper");
        Release(); Console.WriteLine("PASS native Father actual Director retirement and fresh Actor");

        var scriptType = assembly.GetType("MasterPlayer.Scripts.Quests.AFatherFirst", true)!;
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
        var playerActor = Decode(Player());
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
                    _ => throw new InvalidOperationException("Unexpected Father owner host " + name),
                })])!;
            baseType.BaseType!.GetProperty("Host")!.SetValue(script, host);
            var region = Read(script, "region")!;
            var actors = Array.CreateInstance(actorType, 3);
            actors.SetValue(Decode(Npc(1)), 0); actors.SetValue(playerActor, 1);
            actors.SetValue(Decode(Npc(20, 36407)), 2);
            region.GetType().GetMethod("Synchronize", FLAGS)!.Invoke(region,
                [actors, party, 100UL, ownerNow, true, null, null, (ushort)828]);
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
        var first = Instance("father-owner-a/");
        var second = Instance("father-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => ownerNow));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            first.Render(); second.Render();
            Check(dangers() == 2 && Aoes().Length == 2 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Father independent ARR owners retain planning without execution");
            first.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("father-owner-a/")),
                "Father release preserves second owner");
            first = Instance("father-owner-a/"); first.Render(); second.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("father-owner-b/")),
                "Father reverse release preserves first owner");
            replay = false; first.Render();
            Check((bool)Read(runtime.Setting, "RuntimeMovementRequested")!, "Father live owner requests movement");
            replay = true; first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Father live to ARR revokes execution and retains planning");
            smart.SetValue(settings, false); first.Render();
            Check(dangers() == 1 && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "Father master movement switch revokes execution and retains planning");
        }
        finally
        {
            first.Clear(); second.Clear();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed); clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0 && Read(Snapshot(), "ArenaBoundary") == null,
            "Father final owner releases shared registry boundary");
        Console.WriteLine("PASS native Father actual dual owners both release orders live ARR and movement switch");
    }
}
