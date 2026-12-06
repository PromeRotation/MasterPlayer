using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunAegisReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        const string id = "masterplayer.alliance.aegisunit";
        const string mechanism = "813P：装备据点防卫装置";
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var definition = assembly.GetType("MasterPlayer.Mechanics.Bozja.AegisCatalog")!
            .GetField("Definition", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        object? Read(object obj, string key)
        {
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                if (type.GetProperty(key, flags) is { } p) return p.GetValue(obj);
                if (type.GetField(key, flags) is { } f) return f.GetValue(obj);
            }
            throw new MissingMemberException(obj.GetType().Name, key);
        }
        object[] Items(object obj, string key) => ((IEnumerable)Read(obj, key)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[id], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object[] Aoes() => previews().Where(p => !((string)Read(p, "Id")!).EndsWith("bozja/arena")
            && !((string)Read(p, "Id")!).Contains("/aegis/")).ToArray();
        object[] Markers(string kind) => previews().Where(p => ((string)Read(p, "Id")!).Contains("/aegis/" + kind + "/")).ToArray();
        var center = (Vector3)Read(definition, "Center")!;
        var playerPoint = center + Vector3.UnitX * 15;
        // Source WPos.Quantized, applied independently to the recorded caster.
        const float GRID = 2000f / 65535f;
        float Quantized(float value) => ((int)MathF.Round(value * (1f / GRID)) - .5f) * GRID;
        var lockPoint = new Vector3(Quantized(playerPoint.X), 0, Quantized(playerPoint.Z));
        object Boss(bool combat = true) => Actor(1, 0x2EA2, center, subKind: 5, combat: combat);
        object Player(ulong actor = 100, Vector3? position = null, bool dead = false)
            => Actor(actor, 0, position ?? playerPoint + Vector3.UnitZ * (actor == 100 ? 0 : 10), subKind: 4, dead: dead);
        object Npc(uint action = 0, double at = 1, float total = 5.2f, ulong actor = 20, Vector3? point = null)
            => Actor(actor, 0x233C, point ?? playerPoint, subKind: 5,
                cast: action == 0 ? null : Cast(action, total, point ?? playerPoint, .47f, 100, at));
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(917, at, actors, full, removed,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Icon(double at, uint icon, ulong actor = 100, ulong target = 101) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = actor, TargetId = target, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at, uint action, ulong target = 0) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, MainTargetId = target, ActionId = action, ActionType = 1,
                TargetPosition = Pose(center + Vector3.UnitX * 30), Timestamp = Start.AddSeconds(at), GlobalSequence = (uint)(at * 100) },
        });
        string Director(double at, uint command) => JsonSerializer.Serialize(new
        {
            t = at, kind = "DirectorUpdate", type = "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            data = new { Command = command, Timestamp = Start.AddSeconds(at) },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                "Aegis actual replay routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Aegis replay never executes facing target ACR");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0, "Aegis owner releases outputs");
        }
        void Solver(Vector3 start, bool requireSafeEnd = false)
        {
            const string ns = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
            var snapshot = Snapshot();
            dynamic solver = Activator.CreateInstance(assembly.GetType(ns + "SafeZoneSolver")!)!;
            dynamic player = Activator.CreateInstance(assembly.GetType(ns + "PlayerState")!,
                [start, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
            dynamic capability = Activator.CreateInstance(assembly.GetType(ns + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
            dynamic options = Activator.CreateInstance(assembly.GetType(ns + "SolveOptions")!)!;
            ((object)options).GetType().GetProperty("ArenaSafetyMargin")!.SetValue(options, 0f);
            dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
            Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "Aegis actual solver safe route");
            var last = start;
            dynamic boundary = Read(snapshot, "ArenaBoundary")!;
            foreach (var point in (IEnumerable)result.ExecutablePath)
            {
                var next = (Vector3)Read(point, "Position")!;
                for (var i = 0; i <= 20; ++i)
                    Check((bool)boundary.Contains(Vector3.Lerp(last, next, i / 20f), 0f), "Aegis actual solver segments avoid central hole");
                last = next;
            }
            if (requireSafeEnd)
                foreach (var area in Items(snapshot, "DangerAreas"))
                {
                    dynamic geometry = Read(area, "Geometry")!;
                    Check(!(bool)geometry.Contains(last, 0f), "Aegis actual solver finishes in exactly one candidate circle");
                }
        }

        foreach (var (action, count) in new[] { (20633u, 0), (20620u, 1), (20631u, 0), (21427u, 1) })
        {
            load(id, [Header(917), World(0, [Boss(false), Player(), Player(101), Npc(action, at: 0)], true),
                World(1, [Boss()]), World(2, []), World(7, [Npc()]), World(8, [])]);
            Seek(.3);
            Check(Aoes().Length == 0 && Markers("enemy").Length == 1 && dangers() == 0, "Aegis precombat only arena and enemy");
            Seek(2.1);
            Check(Aoes().Length == count && dangers() == count, "Aegis actual cold standard component " + action);
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)action }),
                "Aegis NPC-only exact native suppression");
            if (action == 20631) Check(((string?)Read(Script(), "MechanicHintsText"))?.Contains("Enrage!") == true,
                "Aegis actual timed enrage hint without damage prediction");
            if (action == 20620) Solver(playerPoint);
            Seek(7.1); Check(Aoes().Length == 0 && dangers() == 0, "Aegis actual standard ordinary Finish");
            Release();
            Console.WriteLine("PASS native Aegis actual standard cold raw clock watched Finish suppression " + action);
        }

        load(id, [Header(917), World(0, [Boss(), Player(), Player(101), Npc()], true),
            World(1, [Npc(20595), Npc(20603, actor: 21), Npc(20608, actor: 22)]),
            World(2, [Npc(), Npc(actor: 21), Npc(actor: 22)]), Effect(3, 20597), Effect(4, 20606),
            Effect(5, 20596), Effect(6, 20609), World(7, [])]);
        Seek(1.1); Check(Aoes().Length == 15 && dangers() == 15, "Aegis three independent five-cone queues");
        var cannonState = Read(Model(), "AegisCannons")!;
        var first = Items(cannonState, "Beam")[0];
        Check((DateTime)Read(first, "Activation")! == Start.AddSeconds(1).AddSeconds((5.2f + .3f) + .3d),
            "Aegis actual one AddSeconds preserves extra-delay tick");
        Seek(3.1); Check(Aoes().Length == 15 && dangers() == 15, "Aegis ordinary Finish and unrelated Effect preserve all cones");
        Seek(4.1); Check(Aoes().Length == 10 && dangers() == 10, "Aegis Collider real Effect clears own queue");
        Seek(6.1); Check(Aoes().Length == 0 && dangers() == 0, "Aegis remaining real Effects clear own queues");
        Seek(1.1); Check(Aoes().Length == 15, "Aegis inverse Seek reconstructs queues");
        manager.SetMechanismEnabled(id, mechanism, false); Seek(1.2);
        Check(previews().Length == 0 && dangers() == 0, "Aegis mechanism switch releases outputs");
        manager.SetMechanismEnabled(id, mechanism, true); Seek(1.1);
        Check(Aoes().Length == 15, "Aegis mechanism enabled inverse Seek rebuild");
        Release();
        Console.WriteLine("PASS native Aegis actual independent queues exact tick real Effect no Finish inverse Seek switch");

        load(id, [Header(917), World(0, [Boss(), Player(), Player(101), Npc()], true),
            Icon(.5, 23), Icon(.6, 23, 101), Effect(1, 20625), Effect(2, 20626),
            World(3, [Npc(point: playerPoint + Vector3.UnitZ * 10)]), Effect(4, 20625),
            .. Enumerable.Range(0, 19).Select(i => Effect(5 + i, 20626)), World(25, [])]);
        Seek(.8); Check(Aoes().Length == 2 && Markers("priority").Length == 1, "Aegis actual two Surface icon spreads and Danger marker");
        Seek(1.1);
        Check(Aoes().Length == 1 && Markers("priority").Length == 0
            && (Vector3)Read(Read(Aoes()[0], "Geometry")!, "Position")! == lockPoint,
            "Aegis Lock uses source caster position and clears all spreads ignoring Effect target position");
        Seek(22.1); Check(Aoes().Length == 2, "Aegis current two locks survive nineteen total hits");
        Seek(23.1); Check(Aoes().Length == 0 && dangers() == 0, "Aegis twentieth total hit clears both current locks");
        Release();
        Console.WriteLine("PASS native Aegis actual Surface icons Lock caster position independent dynamic twenty hit equality");

        load(id, [Header(917), World(0, [Boss(), Player(), Player(101), Npc()], true),
            Icon(.5, 62), World(1, []),
            Effect(2, 20627, 999), Icon(2.5, 198, 101, 101), World(2.6, []), Effect(3, 20624, 100), World(4, [])]);
        Seek(1.1);
        Check(Aoes().Length == 1 && Items(Snapshot(), "GoalAreas").Length == 0 && dangers() > 0,
            "Aegis stack exact complement navigation");
        Check(((string?)Read(Script(), "MechanicHintsText"))?.Contains("Stack!") == true
            && Items(Script(), "PredictedDamage").Length == 0, "Aegis stack no invented Shared prediction");
        Solver(playerPoint);
        Seek(2.1); Check(Aoes().Length == 0, "Aegis wrong MainTarget stack fallback clears own marker");
        Seek(2.7); Check(Aoes().Length == 1 && Items(Script(), "PredictedDamage").Length == 1,
            "Aegis independent bait Tankbuster diagnostic");
        Seek(3.1); Check(Aoes().Length == 0 && dangers() == 0, "Aegis bait watched Effect FIFO clears");
        Release();
        Console.WriteLine("PASS native Aegis actual stack complement solver bait diagnostics independent Effect fallback");

        load(id, [Header(917), World(0, [Boss(), Player(), Player(101, playerPoint),
                Player(102, playerPoint + Vector3.UnitZ * 3), Npc()], true),
            Icon(.5, 62, 101), Icon(.6, 62, 102), World(4, []), World(6, [])]);
        Seek(4.1);
        Check(dangers() == 1 && Items(Snapshot(), "GoalAreas").Length == 0,
            "Aegis multiple candidate stacks retain one exact forbidden complement");
        Solver(playerPoint, requireSafeEnd: true);
        Release();
        Console.WriteLine("PASS native Aegis actual multiple stack overlap danger exactly-one complement solver");

        load(id, [Header(917), World(0, [Boss(), Player(), Player(101), Npc(20595, at: 0)], true),
            Director(1, 0x40000005), World(1.1, []), Director(2, 0x40000011), World(2.1, []),
            World(3, [], removed: [1]), World(4, [Boss()]), World(5, [])]);
        Seek(.3); Check(Aoes().Length == 5, "Aegis cold current cast recovers cannon only");
        Seek(1.2); Check(Aoes().Length == 0 && dangers() == 0, "Aegis Director retires phase");
        Seek(2.2); Check(!(bool)Read(Model(), "Active")!, "Aegis unlock does not revive retired Primary");
        Seek(4.1); Check((bool)Read(Model(), "Active")! && Aoes().Length == 5, "Aegis new primary Load clears old queues cold restores current cast");
        Release();
        Console.WriteLine("PASS native Aegis actual Director retired unlock fresh Load cold state owner replay isolation");

        load(id, [Header(917), World(0, [Boss(), Player(), Player(101), Npc(),
                Actor(70, 0x2ECB, playerPoint + Vector3.UnitX, subKind: 5, objectIndex: 4, isEnemy: true),
                Actor(71, 0x233C, playerPoint, subKind: 5, objectIndex: 6, isEnemy: true)], true),
            Icon(.5, 23, 101), World(1, [Npc(20620)]), World(2, [])]);
        Seek(1.1);
        Check((ulong)Read(Script(), "PlannedTargetId")! == 70 && (ulong)Read(Read(Script(), "Hints")!, "target")! == 0,
            "Aegis actual FlightUnit priority plans add while replay target execution stays disabled");
        var marker = Markers("priority").Single();
        Check((Vector4?)Read(marker, "Color") == new Vector4(1, 1, 0, 1)
            && (float)Read(Read(marker, "Geometry")!, "Radius")! == .5f,
            "Aegis source Danger adapted yellow point shared by radar and world preview");
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var registry = Read(plugin, "AoeVisibility")!;
        var circle = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.CircleTemplate")!, [2f])!;
        var binding = Activator.CreateInstance(assembly.GetType("MasterPlayer.Spatial.SafeZone.StaticTransform")!, [playerPoint, 0f])!;
        var handle = ((object)runtime.Registry).GetType().GetMethod("AddPersistentDanger")!
            .Invoke((object)runtime.Registry, [circle, binding])!;
        registry.GetType().GetMethod("AddPreview")!.Invoke(registry, ["aegis-other/shape",
            Read(marker, "Geometry"), false, 0f, "aegis-other", "other", false, 1f, false, null, null]);
        manager.SetScriptEnabled(id, false);
        Check(dangers() == 1 && previews().Length == 1 && (string)Read(previews().Single(), "Id")! == "aegis-other/shape",
            "Aegis teardown preserves unrelated owner navigation and preview");
        registry.GetType().GetMethod("RemovePreviews")!.Invoke(registry, ["aegis-other/"]);
        ((object)runtime.Registry).GetType().GetMethod("Remove")!.Invoke((object)runtime.Registry, [handle]);
        Check(dangers() == 0 && previews().Length == 0, "Aegis other owner removes own outputs");
        stop(); manager.SetScriptEnabled(id, true);
        Console.WriteLine("PASS native Aegis actual FlightUnit target plan yellow priority preview independent owner teardown");
    }
}
