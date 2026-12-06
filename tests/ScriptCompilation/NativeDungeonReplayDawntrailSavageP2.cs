using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunM05SDancingGreen(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.dancingsavage";
        var center = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool dead = false)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1257, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL }, new { Slot = 3, EntityId = 103UL }],
                sourcePlayerId: 100);
        string Effect(double at, ulong caster, uint action, ulong target = 100, ulong[]? targets = null) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = caster,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = target,
                GlobalSequence = (uint)Math.Max(1, Math.Round(at * 100)),
                Targets = targets ?? (ulong[])[100UL],
                Timestamp = Start.AddSeconds(at),
            },
        });
        string Icon(double at, ulong target, uint icon) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "TargetIcon",
            type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = target, TargetId = target, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/dtsav/", StringComparison.Ordinal) && !pid.Contains("bozja/dtsav/primary", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal) && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/movement/", StringComparison.Ordinal) && !pid.Contains("/obj/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        object? Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary");
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"M05SDancingGreen actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M05SDancingGreen default enabled before load");
        load(id,
        [
            Header(1257),
            World(0, [Npc(1, 0x47B9u), Npc(201, 0x233Cu),
                Actor(100, 0, center + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, center + new Vector3(6f, 0f, 0f), classJob: 19),
                Actor(102, 0, center + new Vector3(0f, 0f, 6f), classJob: 24),
                Actor(103, 0, center + new Vector3(-6f, 0f, 0f), classJob: 30)], true),
            World(1.0, [Npc(1, 0x47B9u, combat: true)]),
            Icon(2.0, 100, 471u),
            Effect(8.0, 201, 42786u, 100, [100]),
            World(9.0, [Npc(1, 0x47B9u, action: 42880u, at: 9.0, total: 4f, combat: true)]),
            World(13.0, [Npc(1, 0x47B9u, combat: true)]),
            World(15.0, [Npc(1, 0x47B9u, action: 42792u, at: 15.0, total: 5f, rot: MathF.PI / 2f, combat: true)]),
            World(22.0, [Npc(1, 0x47B9u, dead: true, combat: true)]),
            World(24.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M05SDancingGreen pre-pull isolation");
        Seek(17.0);
        Check(Boundary() != null && Aoes() == 2 && dangers() > 0,
            $"M05SDancingGreen TwoThreeFourSnapTwistDropTheNeedle publishes boundary and 2 AOE dangers (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 42792 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "M05SDancingGreen suppresses SnapTwist cast while unrelated visual stays generic");
        Seek(16.0);
        Check(dangers() > 0 && Aoes() == 2, "M05SDancingGreen reverse Seek restores active SnapTwist danger");
        Seek(22.5);
        Check(Aoes() == 0 && dangers() == 0, "M05SDancingGreen cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M05SDancingGreen stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M05SDancingGreen actual DLL entry boundary TwoThreeFourSnapTwist dodge suppression reverse Seek death cleanup");
    }

    private static void RunM07SBruteAbombinator(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.raid.brutesavage";
        var firstCenter = new Vector3(100f, 0f, 100f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool dead = false)
        {
            var p = pos ?? firstCenter;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1261, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Effect(double at, ulong caster, uint action, ulong target = 100, ulong[]? targets = null) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = caster,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = target,
                GlobalSequence = (uint)Math.Max(1, Math.Round(at * 100)),
                Targets = targets ?? (ulong[])[100UL],
                Timestamp = Start.AddSeconds(at),
            },
        });
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Aoes() => previews().Count(p =>
        {
            var pid = (string)ReadQuestReplay(p, "Id")!;
            return pid.Contains("bozja/dtsav/", StringComparison.Ordinal) && !pid.Contains("bozja/dtsav/primary", StringComparison.Ordinal)
                && !pid.Contains("/fg/", StringComparison.Ordinal) && !pid.Contains("/line/", StringComparison.Ordinal)
                && !pid.Contains("/movement/", StringComparison.Ordinal) && !pid.Contains("/obj/", StringComparison.Ordinal)
                && !pid.Contains("/priority/", StringComparison.Ordinal);
        });
        object? Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary");
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"M07SBruteAbombinator actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "M07SBruteAbombinator default enabled before load");
        load(id,
        [
            Header(1261),
            World(0, [Npc(1, 0x4783u), Npc(201, 0x233Cu),
                Actor(100, 0, firstCenter + new Vector3(0f, 0f, -6f), classJob: 21),
                Actor(101, 0, firstCenter + new Vector3(6f, 0f, 0f), classJob: 19)], true),
            World(1.0, [Npc(1, 0x4783u, action: 42331u, at: 1.0, total: 5f, combat: true)]),
            World(6.0, [Npc(1, 0x4783u, combat: true)]),
            Effect(6.5, 1, 42332u, 100, [100]),
            Effect(7.0, 1, 42332u, 100, [100]),
            Effect(7.5, 1, 42332u, 100, [100]),
            Effect(8.0, 1, 42332u, 100, [100]),
            Effect(8.5, 1, 42332u, 100, [100]),
            Effect(9.0, 1, 42332u, 100, [100]),
            World(10.0, [Npc(1, 0x4783u, action: 42333u, at: 10.0, total: 2f, combat: true)]),
            World(12.0, [Npc(1, 0x4783u, combat: true)]),
            World(13.0, [Npc(1, 0x4783u, action: 42335u, at: 13.0, total: 3f, combat: true),
                Npc(201, 0x233Cu, action: 42337u, at: 13.0, total: 4f)]),
            World(18.0, [Npc(1, 0x4783u, dead: true, combat: true), Npc(201, 0x233Cu)]),
            World(20.0, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/dtsav/primary"), "M07SBruteAbombinator pre-pull isolation");
        Seek(14.5);
        Check(Boundary() != null && Aoes() > 0 && dangers() > 0,
            $"M07SBruteAbombinator BrutalSwing publishes boundary and AOE danger (aoes={Aoes()}, dangers={dangers()})");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 42337 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 6499 }),
            "M07SBruteAbombinator suppresses BrutalSwing cast while unrelated visual stays generic");
        Seek(13.5);
        Check(dangers() > 0 && Aoes() > 0, "M07SBruteAbombinator reverse Seek restores active BrutalSwing danger");
        Seek(18.5);
        Check(Aoes() == 0 && dangers() == 0, "M07SBruteAbombinator cleanup on boss death");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "M07SBruteAbombinator stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native M07SBruteAbombinator actual DLL entry boundary BrutalSwing dodge suppression reverse Seek death cleanup");
    }
}
