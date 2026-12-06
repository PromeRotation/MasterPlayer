using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunXunReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.alliance.xunzimengzi";
        const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var assembly = runtimeObject.GetType().Assembly;
        var center = new Vector3(800, 0, 800);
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
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        string PreviewId(object obj) => (string)Read(obj, "Id")!;
        object[] Aoes() => previews().Where(p => !PreviewId(p).EndsWith("bozja/arena") && !PreviewId(p).Contains("/xun/enemy/")).ToArray();
        object[] Enemies() => previews().Where(p => PreviewId(p).Contains("/xun/enemy/")).ToArray();
        object Boss(bool combat = true, bool dead = false, ulong id = 1, bool targetable = true, Vector3? point = null)
            => Actor(id, id == 1 ? 0x3195u : 0x3196u, point ?? center, subKind: 5, combat: combat, dead: dead, targetable: targetable);
        object Player(ulong id = 100) => Actor(id, 0, center, subKind: 4);
        object Helper(uint action = 0, double at = 0, ulong id = 20, bool tracking = false, Vector3? point = null)
            => Actor(id, 0x233C, point ?? center, rotation: .47f, subKind: 5,
                cast: action == 0 ? null : Cast(action, 5, point ?? center, .47f, 100, at),
                stackedStatus: tracking ? 2056u : 0, statusExpiresAt: Start.AddSeconds(100));
        object Energy() => Actor(50, 0x3197, center, rotation: .7f, subKind: 5);
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(966, at, actors, full, removed, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }]);
        string Event(double at, string kind, string type, object data) => JsonSerializer.Serialize(new { t = at, kind, type, data });
        string Effect(double at, uint action, ulong source = 20, byte actionType = 1) => Event(at, "ActionEffect", "MasterPlayer.Scripting.NativeActionEffectEvent",
            new { SourceId = source, ActionId = action, ActionType = actionType, Timestamp = Start.AddSeconds(at), GlobalSequence = (uint)(at * 1000) });
        string Timeline(double at, ushort timeline) => Event(at, "PlayActionTimeline", "PromeRotation.LogSystem.LogSystemPlayActionTimelineEvent",
            new { SourceId = 50UL, TimelineId = timeline, Timestamp = Start.AddSeconds(at) });
        string Director(double at, uint command) => Event(at, "DirectorUpdate", "PromeRotation.LogSystem.LogSystemDirectorUpdateEvent",
            new { Command = command, Timestamp = Start.AddSeconds(at) });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                "Xun actual replay routing " + controller.StatusMessage + "/" + manager.ErrorMessage);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0
                && !(bool)Read(hints, "holdActions")!, "Xun replay facing target ACR never executes");
            stop();
            Check(previews().Length == 0 && dangers() == 0 && Read(Snapshot(), "ArenaBoundary") == null
                && Items(Snapshot(), "GoalAreas").Length == 0, "Xun owner releases all outputs");
        }
        foreach (var action in new uint[] { 23554, 23557, 24696, 24697, 23558 })
        {
            load(ID, [Header(966), World(0, [Boss(false), Boss(false, id: 2), Player(), Player(101), Helper(action)], true),
                World(1, [Boss()]), World(2, []), World(7, [Helper()]), World(8, [])]);
            Seek(.2);
            Check(Aoes().Length == 0 && Enemies().Length == 2, "Xun precombat original dual bosses");
            Seek(2.1);
            Check(Aoes().Length == (action == 23558 ? 0 : 1), "Xun cold standard " + action);
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action })
                && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 100, ActionId = (ushort)action }),
                "Xun source matched NPC suppression");
            if (action == 23558) Check(Read(Script(), "PredictedDamageText") != null, "Xun raidwide diagnostic");
            Seek(7.1); Check(Aoes().Length == 0 && dangers() == 0, "Xun ordinary watched Finish");
            Release();
            Console.WriteLine("PASS native Xun actual standard cold raw clock watched Finish suppression " + action);
        }
        load(ID, [Header(966), World(0, [Boss(), Boss(id: 2), Player(), Helper(tracking: true)], true),
            World(5.6, []), World(5.61, []), World(6, [Helper(tracking: true, point: center + Vector3.UnitX * 3)]),
            Effect(6.1, 23561, 100), Effect(6.2, 23561, 1, 2), Effect(6.3, 23561, 1), World(7, [])]);
        Seek(.2);
        Check(Aoes().Length == 1 && dangers() == 0 && Items(Model(), "XunLasers").Length == 1, "Xun cold laser visible before risky");
        Seek(5.6); Check(dangers() == 0, "Xun exact shared clock minus one boundary");
        Seek(5.61); Check(dangers() == 1, "Xun risk strictly after threshold");
        manager.SetMechanismEnabled(ID, "荀子", false); Seek(5.62);
        Check(previews().Length == 0 && dangers() == 0, "Xun mechanism disable releases outputs");
        manager.SetMechanismEnabled(ID, "荀子", true); Seek(5.61);
        Check(Aoes().Length == 1 && dangers() == 1, "Xun mechanism reenable restores retained original");
        const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
        var snapshot = Snapshot();
        dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
        dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
            [center + Vector3.UnitZ * 10, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
        dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
        dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
        dynamic result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
        Check((bool)result.IsSuccess && !(bool)Read((object)result, "IsLeastDangerFallback")!, "Xun real solver routes inside clipped arena");
        var end = center + Vector3.UnitZ * 10;
        foreach (var step in (IEnumerable)result.ExecutablePath) end = (Vector3)Read(step, "Position")!;
        Check((bool)((dynamic)Read(snapshot, "ArenaBoundary")!).Contains(end, 0f)
            && Items(snapshot, "DangerAreas").All(a => !(bool)((dynamic)Read(a, "Geometry")!).Contains(end, 0f)),
            "Xun real solver endpoint safe and inside exported polygon");
        Seek(6.25); Check(Aoes().Length == 1 && dangers() == 1, "Xun Player and nonSpell effects ignored");
        Seek(6.35); Check(Aoes().Length == 0 && dangers() == 0, "Xun unrelated valid NPC effect clears lasers");
        Seek(.2); Check(Aoes().Length == 1 && dangers() == 0, "Xun inverse Seek restores pre-risk laser");
        Release();
        Console.WriteLine("PASS native Xun actual laser shared strict clock exact registry solver effect filtering inverse Seek");

        load(ID, [Header(966), World(0, [Boss(), Player(), Helper(), Energy()], true),
            Timeline(1, 0x11D2), Timeline(1.1, 0x11D2), Timeline(2, 0x11E7), World(3, [], removed: [50]),
            World(4, [Energy()]), Effect(5, 23560, 50), Timeline(6, 0x11D2), Effect(7, 23560, 50), World(8, [])]);
        Seek(.2); Check(Aoes().Length == 0, "Xun no invented cold Timeline");
        Seek(1.2); Check(Aoes().Length == 2 && dangers() > 0, "Xun duplicate Timeline two union clocks");
        Seek(2.1); Check(Aoes().Length == 1, "Xun Timeline stop first original");
        Seek(5.1); Check(Aoes().Length == 1 && (bool)Read(Items(Model(), "HeavyEnergy")[0], "Destroyed")!,
            "Xun replacement same ID cannot consume old original");
        Seek(6.1); Check(Aoes().Length == 2, "Xun new generation separate Timeline");
        Seek(7.1); Check(Aoes().Length == 1, "Xun Effect consumes current reference only");
        Release();
        load(ID, [Header(966), World(0, [Boss(), Player(), Helper(tracking: true), Energy()], true),
            Timeline(1, 0x11D2), Effect(2, 23560, 50), Timeline(3, 0x11D2), Effect(4, 23561), World(5, [])]);
        Seek(1.1);
        Check(Aoes().Length == 2 && Aoes().Select(PreviewId).Distinct().Count() == 2,
            "Xun simultaneous Energy Laser negative generations retain independent previews");
        Seek(2.1);
        Check(Aoes().Length == 1 && PreviewId(Aoes().Single()).Contains("/HighPoweredLaser/"), "Xun Energy consume preserves laser preview");
        Seek(3.1); Check(Aoes().Length == 2, "Xun next Energy does not overwrite laser");
        Seek(4.1);
        Check(Aoes().Length == 1 && PreviewId(Aoes().Single()).Contains("/Energy/"), "Xun laser consume preserves Energy preview");
        Release();
        Console.WriteLine("PASS native Xun actual Energy Timeline duplicates Destroy original generation isolation");

        load(ID, [Header(966), World(0, [Boss(), Boss(id: 2), Player(), Helper(tracking: true), Energy()], true),
            Timeline(1, 0x11D2), Director(2, 0x40000005), Director(2.5, 0x40000011), World(3, []),
            World(4, [], removed: [1]), World(5, [Boss()]), World(6, [])]);
        Seek(1.2); Check(Aoes().Length == 2, "Xun lifecycle fixture live aoe=" + Aoes().Length
            + " lasers=" + Items(Model(), "XunLasers").Length + " energy=" + Items(Model(), "HeavyEnergy").Length
            + " active=" + Read(Model(), "Active") + " time=" + Read(Model(), "Now"));
        Check(Aoes().Select(PreviewId).Distinct().Count() == 2, "Xun Energy and Laser independent preview keys");
        Seek(3.1); Check(Aoes().Length == 0 && dangers() == 0 && Items(Model(), "XunLasers").Length == 0
            && Read(Model(), "XunMengZi") == null && Read(Model(), "xunMengCandidates") == null
            && (DateTime)Read(Model(), "XunLaserActivation")! == default, "Xun Director unload clears references clocks no retired resurrection");
        Seek(5.1); Check(Aoes().Length == 1 && Items(Model(), "HeavyEnergy").Length == 0, "Xun fresh Load current status only");
        Release();
        Console.WriteLine("PASS native Xun actual Director retired primary fresh Load status recovery no Energy history");

        load(ID, [Header(966), World(0, [Boss(false), Boss(false, id: 2, point: center + Vector3.UnitX * 40), Player(), Helper()], true),
            World(1, [Boss()]), World(2, [Boss(dead: true)]), World(3, [Boss(id: 3)], removed: [2]), World(4, [])]);
        Seek(.2); Check(Enemies().Length == 2, "Xun original dual enemy precombat");
        var positions = Enemies().Select(p => (Vector3)Read(Read(p, "Geometry")!, "Position")!).ToArray();
        Check(positions[0] == center && positions[1].X == 824.5f && positions[1].Z == center.Z
            && Enemies().All(p => (float)Read(Read(p, "Geometry")!, "Radius")! == .5f),
            "Xun shared radar world enemy markers order radius and real polygon clamp");
        Seek(2.1); Check((bool)Read(Model(), "Active")! && Enemies().Length == 1, "Xun dead primary live cached Meng");
        Seek(3.1); Check(!(bool)Read(Model(), "Active")! && (bool)Read(Model(), "Completed")! && Enemies().Length == 0,
            "Xun destroyed cached Meng completes despite new live replacement");
        Release();
        Console.WriteLine("PASS native Xun actual original dual Boss completion cache display order");
    }
}
