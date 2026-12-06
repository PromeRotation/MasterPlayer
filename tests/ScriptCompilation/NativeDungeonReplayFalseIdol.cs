using System.Collections;
using System.Linq.Expressions;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunFalseIdolReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.falseidol";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var center = new Vector3(-700, 0, -700);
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
        string? Text() => (string?)Read(Script(), "MechanicHintsText");
        Check((bool)assembly.GetType("MasterPlayer.Mechanics.Bozja.BozjaCatalog", true)!
            .GetMethod("Owns", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [966u, 0x318Du])!,
            "FalseIdol native ownership covers the original module Primary OID through both phases");
        object Npc(ulong id, uint oid, uint action = 0, double at = 0, Vector3? position = null,
            bool combat = true, bool dead = false, byte animation = 0, bool hp0 = false)
        {
            var point = position ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, point, .47f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            var node = JsonSerializer.SerializeToNode(Actor(id, oid, point, subKind: 5, combat: combat, dead: dead, cast: cast, isEnemy: true))!;
            node["AnimationState1"] = animation;
            if (hp0) node["Hp"] = 0;
            return node;
        }
        object Player(Vector3? point = null, DateTime? immune = null, ulong id = 100)
        {
            var node = JsonSerializer.SerializeToNode(Actor(id, 0, point ?? center + Vector3.UnitX * 10, subKind: 4))!;
            node["Rotation"] = MathF.PI / 2;
            if (immune != null) node["Statuses"] = JsonSerializer.SerializeToNode(new[]
                { new { Id = 1209u, Param = 0, SourceId = id, ExpiresAt = immune.Value, SlotIndex = 59 } });
            return node;
        }
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(966, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Event(double at, string kind, string type, object data) => JsonSerializer.Serialize(new { t = at, kind, type, data });
        string Anim(double at, ulong id, ushort first, ushort second) => Event(at, "EObjAnimation",
            "PromeRotation.LogSystem.LogSystemEObjAnimationEvent", new { SourceId = id, Param1 = first, Param2 = second, Timestamp = Start.AddSeconds(at) });
        string Map(double at, byte index, uint state) => Event(at, "MapEffect",
            "PromeRotation.LogSystem.LogSystemMapEffectEvent", new { Position = (uint)index, Param1 = (ushort)state,
                Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) });
        string Timeline(double at, ushort id) => Event(at, "PlayActionTimeline",
            "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent", new { SourceId = 50UL, TimelineId = id, Timestamp = Start.AddSeconds(at) });
        string Effect(double at, uint action, ulong source = 20, Vector3? point = null) => Event(at, "ActionEffect",
            "MasterPlayer.Scripting.NativeActionEffectEvent", new { SourceId = source, ActionId = action, ActionType = 1,
                GlobalSequence = (uint)(at * 100), TargetPosition = new { X = (point ?? center).X, Y = (point ?? center).Y,
                    Z = (point ?? center).Z }, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "FalseIdol real routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var model = Model();
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "FalseIdol replay executable requests remain gated");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(model, "HeavyEnergy").Length == 0 && Items(Read(model, "FalseLighter")!, "BaitCasters").Length == 0
                && Items(Read(model, "FalseShockwave")!, "Casts").Length == 0
                && ((IDictionary)Read(Read(model, "falseMotion")!, "previous")!).Count == 0,
                "FalseIdol owner releases geometry original lists and motion references");
        }
        List<string> PhaseTwo() => [Header(966), World(0, [Npc(1, 0x318D), Npc(2, 0x3190), Player(), Player(id: 101)], true),
            World(1, [Npc(1, 0x318D, dead: true)])];
        void Solver()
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
            dynamic geometry = Read(Items(snapshot, "DangerAreas").Single(), "Geometry")!;
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!,
                $"FalseIdol real solver reaches projected knockback safe region: status={result.Status}, fallback={Read((object)result, "IsLeastDangerFallback")}, target={result.TargetPosition}");
            var destination = (Vector3?)result.TargetPosition;
            dynamic boundary = Read(snapshot, "ArenaBoundary")!;
            Check(destination.HasValue && (bool)boundary.Contains(destination.Value, 0f)
                && !(bool)geometry.Contains(destination.Value, .5f),
                "FalseIdol real solver destination satisfies the exact projected constraint with default danger margin");
        }

        foreach (var (component, action, phaseTwo, preview) in new[] {
            ("MadeMagic1", 23510u, false, true), ("MadeMagic2", 23511u, false, true),
            ("ScreamingScoreP1", 23517u, false, false), ("ScreamingScoreP2", 23541u, false, false),
            ("Eminence", 24021u, false, false), ("ScatteredMagic", 23519u, false, true),
            ("DarkerNote", 23516u, false, true), ("HeavyArms1", 23535u, true, true), ("HeavyArms2", 23533u, true, true) })
        {
            var lines = phaseTwo ? PhaseTwo() : new List<string> { Header(966), World(0, [Npc(1, 0x318D), Player(), Player(id: 101)], true) };
            lines.Add(World(2, [Npc(20, 0x233C, action, 2)])); lines.Add(World(20, []));
            lines.Add(World(21, [Npc(20, 0x233C)])); lines.Add(World(22, []));
            load(ID, lines); Seek(2.1);
            Check(Items(Model(), "Casts").Length == 1 && (Aoes().Length + Match("/virtue/wind/").Length > 0) == preview,
                "FalseIdol actual standard cast output " + component + " casts=" + Items(Model(), "Casts").Length
                    + " previews=" + string.Join("/", previews().Select(p => Read(p, "Id"))));
            Seek(20.1); Check(Items(Model(), "Casts").Length == 1, "FalseIdol no invented timeout " + component);
            Seek(21.1); Check(Items(Model(), "Casts").Length == 0, "FalseIdol actual ordinary Finish " + component);
            Release(); Console.WriteLine("PASS native FalseIdol actual standard " + component + " cast clocks late Finish and replay gate");
        }

        load(ID, [Header(966), World(0, [Npc(1, 0x318D, combat: false), Npc(2, 0x3190), Player(), Player(id: 101)], true),
            World(1, [Npc(1, 0x318D), Npc(20, 0x233C, 23517, 1), Npc(21, 0x233C, 23516, 1)]),
            World(2, [Npc(1, 0x318D, hp0: true)]), World(3, [Npc(2, 0x3190, hp0: true)]),
            World(4, [], removed: [2]), World(5, [])]);
        Seek(.2); Check(Match("/falseidol/enemy/").Length == 1, "FalseIdol precombat only original primary before UpdateModule cache");
        Seek(1.1); var kept = Items(Model(), "Casts");
        Check(Match("/falseidol/enemy/").Length == 2, "FalseIdol first active caches and draws second original after primary");
        controller.Play(); controller.Update(1f); controller.Pause();
        Check((int)Read(Model(), "AlliancePhase")! == 1 && Items(Model(), "Casts").Length == 2
            && kept.All(c => Items(Model(), "Casts").Any(a => ReferenceEquals(a, c))), "FalseIdol KeepOnPhaseChange retains original two lists");
        Seek(3.1); Check((bool)Read(Model(), "Active")!, "FalseIdol P2 does not complete at HP0");
        Seek(4.1); Check(!(bool)Read(Model(), "Active")! && previews().Length == 0, "FalseIdol original P2 Destroy completes and withdraws output");
        Seek(1.1); Check((int)Read(Model(), "AlliancePhase")! == 0, "FalseIdol reverse Seek reconstructs phases");
        Release(); Console.WriteLine("PASS native FalseIdol actual two phases Keep original casts exact completion enemy order and reverse Seek");

        load(ID, [Header(966), World(0, [Npc(1, 0x318D), Player(), Player(id: 101)], true),
            World(1, [Npc(1, 0x318D, dead: true), Npc(2, 0x3190)]), World(2, [])]);
        Seek(1.1); Check(!(bool)Read(Model(), "Active")!, "FalseIdol late P2 cache completes same frame");
        Release(); Console.WriteLine("PASS native FalseIdol actual null P2 cache completes before late actor discovery");

        load(ID, [Header(966), World(0, [Npc(1, 0x318D), Player(), Player(id: 101), Npc(30, 0x318E),
            Npc(31, 0x1EB169)], true), Anim(1, 31, 1, 2), World(2, [Npc(30, 0x318E, animation: 1)]),
            World(3, []), Effect(3.5, 23513, point: center), Effect(4, 23513, 30, center), Effect(5, 23509, 31), World(6, [])]);
        Seek(1.1); Check(Match("/falseidol/lighter/").Length == 9 && Aoes().Length == 1,
            "FalseIdol actual bait outlines duplicate center plus interference");
        Seek(3.1); Check(Match("/falseidol/lighter/").Length == 0 && Items(Read(Model(), "FalseLighter")!, "Lines").Length == 2
            && Aoes().Length > 1, "FalseIdol real Model callback and stable pose publish exaflare");
        var old = Items(Read(Model(), "FalseLighter")!, "Lines").Select(l => (int)Read(l, "Left")!).Sum();
        Seek(3.6); Check(Items(Read(Model(), "FalseLighter")!, "Lines").Select(l => (int)Read(l, "Left")!).Sum() == old,
            "FalseIdol missing effect source cannot consume a line");
        Seek(4.1); Check(Items(Read(Model(), "FalseLighter")!, "Lines").Select(l => (int)Read(l, "Left")!).Sum() == old - 1,
            "FalseIdol actual effect target consumes first line");
        Seek(5.1); Check(Items(Read(Model(), "FalseInterference")!, "Aoes").Length == 0, "FalseIdol actual interference FIFO effect");
        Release(); Console.WriteLine("PASS native FalseIdol actual hot Model full pose LighterNote outlines cached exaflare and real Effect target");

        var arena = PhaseTwo();
        arena.Add(World(2, [Npc(31, 0x1EB16C), Npc(32, 0x1EB16D)]));
        arena.Add(Anim(3, 31, 4, 8)); arena.Add(Map(4, 8, 0x00200010));
        arena.Add(Map(5, 1, 0x02000100)); arena.Add(Map(6, 1, 0x00800001));
        arena.Add(Map(7, 1, 0x20001000)); arena.Add(Map(8, 1, 0x08000001));
        arena.Add(World(9, [Npc(20, 0x233C, 23538, 9)])); arena.Add(World(10, [Npc(20, 0x233C)]));
        arena.Add(World(11, [Npc(20, 0x233C, 23538, 11)])); arena.Add(World(12, [Npc(20, 0x233C)]));
        arena.Add(World(13, [Npc(20, 0x233C, 23539, 13)])); arena.Add(World(14, [Npc(20, 0x233C)]));
        arena.Add(World(15, [Npc(20, 0x233C, 23540, 15)])); arena.Add(World(16, [Npc(20, 0x233C)]));
        arena.Add(World(17, []));
        load(ID, arena); Seek(3.1);
        Check(Items(Read(Model(), "FalseUneven")!, "Aoes").Length == 1 && Aoes().Length == 1,
            "FalseIdol actual Uneven hot promotion and Towerfall hidden");
        Seek(4.1); Check(Items(Read(Model(), "FalseCrash")!, "Aoes").Length == 1, "FalseIdol actual Crash Map");
        Seek(5.1); dynamic hole = Read(Snapshot(), "ArenaBoundary")!;
        Check(!(bool)hole.Contains(center, 0f), "FalseIdol actual center hole boundary");
        Seek(7.1); Check((Vector3)Read(Model(), "Center")! != center, "FalseIdol RedGirls map sets automatic center");
        Seek(8.1); Check((Vector3)Read(Model(), "Center")! == center, "FalseIdol reset map restores center");
        Seek(12.1); Check((int)Read(Read(Model(), "FalseTowerfall")!, "Knockbacks")! == 2
            && Aoes().Length == 3, "FalseIdol Towerfall appears only after exactly two ordinary Finish events");
        Seek(14.1); Check((bool)Read(Items(Read(Model(), "FalseTowerfall")!, "Aoes")[0], "Risky")!,
            "FalseIdol visual ordinary Finish promotes hidden queue");
        Seek(16.1); Check(Items(Read(Model(), "FalseTowerfall")!, "Aoes").Length == 0, "FalseIdol Towerfall actual Finish clears queue");
        Release(); Console.WriteLine("PASS native FalseIdol actual dynamic holes center maps Crash Uneven and ordinary Towerfall Finish semantics");

        var gaze = PhaseTwo();
        gaze.Add(World(2, [Npc(31, 0x1EB16A), Npc(32, 0x1EB16B)]));
        gaze.Add(Anim(3, 31, 1, 2)); gaze.Add(Anim(4, 32, 1, 2)); gaze.Add(World(5, []));
        gaze.Add(Effect(6, 23532, 31)); gaze.Add(Effect(7, 23531, 32)); gaze.Add(World(8, []));
        load(ID, gaze); Seek(5.1);
        Check(Match("/falseidol/pupil/").Length == 1 && Match("/falseidol/eye/").Length == 1
            && Items(Read(Model(), "FalseDistortion")!, "Eyes").Length == 2, "FalseIdol only first eye rendered from two-entry FIFO");
        Seek(6.1); Check(Match("/falseidol/pupil/").Length == 1 && Text()?.Contains("Face the eye!") == true,
            "FalseIdol inverse eye promoted by cross color actual effect");
        Seek(7.1); Check(Match("/falseidol/pupil/").Length == 0, "FalseIdol actual gaze effect empties FIFO");
        Release(); Console.WriteLine("PASS native FalseIdol actual first eye ninety degree arc inverted hint FIFO and replay facing gate");

        var energy = PhaseTwo(); energy.Add(World(2, [Npc(50, 0x3192)])); energy.Add(Timeline(3, 0x11D2));
        energy.Add(Timeline(4, 0x11D2)); energy.Add(Timeline(5, 0x11E7)); energy.Add(Effect(6, 23528, 50)); energy.Add(World(7, []));
        load(ID, energy); Seek(4.1);
        var energyAreas = (IDictionary)Read(Script(), "areas")!;
        Check(Items(Model(), "HeavyEnergy").Length == 2 && Aoes().Length == 2 && dangers() == 3
            && energyAreas.Count == 2
            && Items(energyAreas["heavy/energy/future"]!, "Item2").Length == 1
            && Items(energyAreas["heavy/energy/imminent"]!, "Item2").Length == 2,
            "FalseIdol two Energy previews and two logical zones convert to one future region and two immediate circles");
        Seek(5.1); Check(Items(Model(), "HeavyEnergy").Length == 1, "FalseIdol stop timeline removes first original");
        Seek(6.1); Check(Items(Model(), "HeavyEnergy").Length == 0 && dangers() == 0, "FalseIdol actual Energy effect removes first original");
        Release(); Console.WriteLine("PASS native FalseIdol actual Energy timeline duplicate original capsules future and imminent union effect");

        var kb = PhaseTwo(); kb.Add(World(2, [Npc(20, 0x233C, 23538, 2, center + new Vector3(-15, 0, -15)),
            Player(center - Vector3.UnitX * 10)])); kb.Add(World(3, []));
        kb.Add(World(4, [Player(center - Vector3.UnitX * 10, Start.AddSeconds(20))]));
        kb.Add(World(5, [Player(center - Vector3.UnitX * 10)])); kb.Add(World(6, [Npc(20, 0x233C)])); kb.Add(World(7, []));
        load(ID, kb); Seek(2.1);
        Check(dangers() == 1 && Items(Read(Model(), "FalseShockwave")!, "Casts").Length == 1,
            "FalseIdol actual exact projected zone published");
        Solver(); Seek(4.1); Check(dangers() == 0, "FalseIdol actual slot59 immunity suppresses navigation and arrows");
        Seek(5.1); Check(dangers() == 1, "FalseIdol actual Lose restores projection");
        Seek(6.1); Check(dangers() == 0, "FalseIdol ordinary Finish clears projection");
        Release(); Console.WriteLine("PASS native FalseIdol actual Shockwave exact projection real solver status59 immunity and ordinary Finish");

        var scriptType = assembly.GetType("MasterPlayer.Scripts.Alliance.FalseIdol", true)!;
        var actorType = assembly.GetType("MasterPlayer.Replay.ReplayActorState", true)!;
        var partyType = assembly.GetType("MasterPlayer.Replay.ReplayPartyMember", true)!;
        var hostType = assembly.GetType("MasterPlayer.Scripting.IScriptHostContext", true)!;
        var baseType = scriptType.BaseType!;
        var scriptBase = baseType.BaseType!;
        var now = Start.AddSeconds(8.5);
        var replay = true;
        var requests = 0;
        var clears = 0;
        var actions = 0;
        var controlType = assembly.GetType("MasterPlayer.MechanicHost.MechanicFacingControl", true)!;
        var updateType = controlType.GetNestedType("UpdateRequest", BindingFlags.NonPublic)!;
        var parameters = updateType.GetMethod("Invoke")!.GetParameters().Select(p => Expression.Parameter(p.ParameterType, p.Name)).ToArray();
        var update = Expression.Lambda(updateType, Expression.Invoke(Expression.Constant((Action)(() => ++requests))), parameters).Compile();
        var controls = new List<IDisposable>();
        object Create(string name, params object?[] args) => Activator.CreateInstance(
            assembly.GetType("MasterPlayer.Scripting." + name, true)!, FLAGS, null, args, null)!;
        object Decode(object value) => JsonSerializer.Deserialize(JsonSerializer.Serialize(value), actorType,
            new JsonSerializerOptions { IncludeFields = true })!;
        var playerActor = Decode(Player());
        var actorArray = Array.CreateInstance(actorType, 5);
        actorArray.SetValue(Decode(Npc(1, 0x318D)), 0); actorArray.SetValue(Decode(Npc(2, 0x3190)), 1);
        actorArray.SetValue(playerActor, 2); actorArray.SetValue(Decode(Npc(31, 0x1EB16A)), 3);
        actorArray.SetValue(Decode(Npc(20, 0x233C, 23533, 1)), 4);
        var partyArray = Array.CreateInstance(partyType, 1);
        partyArray.SetValue(Activator.CreateInstance(partyType, [0, "", 100UL]), 0);
        (object Script, Action Render, Action Clear) Instance(string prefix)
        {
            var script = Activator.CreateInstance(scriptType)!;
            var safe = Create("ScriptSafeZoneApi", prefix, prefix);
            var draw = Create("ScriptDrawApi", prefix, safe);
            var control = (IDisposable)Activator.CreateInstance(controlType, FLAGS, null, [update, (Action<string>)(_ => ++clears)], null)!;
            controls.Add(control);
            var hints = Create("ScriptHintsApi", (Func<bool>)(() => replay), null, control,
                (Action<bool, ulong[]>)((_, _) => ++actions));
            var host = typeof(CatalogServiceProxy).GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)!
                .MakeGenericMethod(hostType).Invoke(null, [(Func<string, object?[], object?>)((name, _) => name switch
                {
                    "get_CurrentPlayer" => playerActor, "get_CurrentPlayerId" => 100UL, "get_CurrentTime" => now,
                    "get_ReplayWorld" => null, "get_IsReplay" => replay, "get_SafeZone" => safe, "get_Draw" => draw,
                    "get_Hints" => hints, "IsMechanismEnabled" => true,
                    _ => throw new InvalidOperationException("Unexpected FalseIdol render host " + name),
                })])!;
            scriptBase.GetProperty("Host")!.SetValue(script, host);
            var modelRegion = Read(script, "region")!;
            var sync = modelRegion.GetType().GetMethod("Synchronize", FLAGS)!;
            actorArray.SetValue(Decode(Npc(1, 0x318D)), 0);
            sync.Invoke(modelRegion, [actorArray, partyArray, 100UL, Start, true, null, null, (ushort)779]);
            actorArray.SetValue(Decode(Npc(1, 0x318D, dead: true)), 0);
            sync.Invoke(modelRegion, [actorArray, partyArray, 100UL, Start.AddSeconds(1), true, null, null, (ushort)779]);
            modelRegion.GetType().GetMethod("EAnim", FLAGS)!.Invoke(modelRegion, [31UL, 0x00010002u]);
            modelRegion.GetType().GetMethod("Update", FLAGS)!.Invoke(modelRegion, [now, false]);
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
        var firstOwner = Instance("falseidol-owner-a/");
        var secondOwner = Instance("falseidol-owner-b/");
        try
        {
            clock.SetValue(runtimeObject, (Func<DateTime>)(() => now));
            smart.SetValue(settings, true); allowed.SetValue(runtime.Setting, true);
            firstOwner.Render(); secondOwner.Render();
            Check(dangers() == 2 && Read(firstOwner.Script, "PlannedFacing") != null && requests == 0,
                "FalseIdol two actual facades publish independent geometry and planned gaze in replay");
            firstOwner.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("falseidol-owner-a/")),
                "FalseIdol first owner cleanup preserves second");
            firstOwner = Instance("falseidol-owner-a/"); firstOwner.Render(); secondOwner.Clear();
            Check(dangers() == 1 && previews().All(p => !((string)Read(p, "Id")!).StartsWith("falseidol-owner-b/")),
                "FalseIdol reverse owner cleanup preserves first");
            Console.WriteLine("PASS native FalseIdol actual two script owners independent facade geometry drawing and original reference cleanup");
            replay = false; firstOwner.Render();
            Check(requests > 0 && (bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "FalseIdol live Render publishes facing and movement owner");
            var before = requests;
            replay = true; firstOwner.Render();
            Check(requests == before && clears > 0 && actions == 0 && dangers() == 1
                && Read(firstOwner.Script, "PlannedFacing") != null && !(bool)Read(runtime.Setting, "RuntimeMovementRequested")!,
                "FalseIdol ARR null ReplayWorld preserves gaze planning and withdraws execution");
            Console.WriteLine("PASS native FalseIdol actual live to ARR null ReplayWorld keeps geometry gaze planning releases PR and movement requests");
        }
        finally
        {
            firstOwner.Clear(); secondOwner.Clear();
            foreach (var control in controls) control.Dispose();
            smart.SetValue(settings, oldSmart); allowed.SetValue(runtime.Setting, oldAllowed);
            clock.SetValue(runtimeObject, oldClock);
        }
        Check(dangers() == 0 && previews().Length == 0, "FalseIdol both facade owners fully released");
    }
}
