using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunDuel1Gabriel(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.bozja.south";
        var center = new Vector3(631f, 0f, 687f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(920, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string IconEvent(double at, ulong source, uint icon, ulong target = 100) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "TargetIcon",
            type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = source, TargetId = target, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        string NativeEffect(double at, ulong source, uint action, uint seq, Vector3 point, ulong target = 100) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = source,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = target,
                TargetPosition = Pose(point),
                GlobalSequence = seq,
                Targets = Array.Empty<ulong>(),
                Timestamp = Start.AddSeconds(at),
            },
        });
        var plugin = manager.GetType().Assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var vis = plugin.GetType().GetProperty("AoeVisibility", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(plugin)!;
        bool HasLine(string key) => ((IEnumerable)vis.GetType().GetMethod("GetLines")!.Invoke(vis, null)!).Cast<object>()
            .Any(l => ((string)ReadQuestReplay(l, "Id")!).Contains(key));
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        int Obstacles() => ((IEnumerable)runtime.Manager.BuildSnapshot(runtime.CurrentTime).HardObstacles).Cast<object>().Count();
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((IEnumerable)manager.Running.Values).Cast<object>().Single().GetType().GetProperty("Script")!
            .GetValue(((IEnumerable)manager.Running.Values).Cast<object>().Single())!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Duel1Gabriel actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Duel1Gabriel BozjaSouth script default enabled");
        var missilePos = center + new Vector3(-4f, 0f, -4f);
        var cannonPos = center + new Vector3(4f, 0f, 4f);
        var records = new List<string>
        {
            Header(920),
            World(0, [Npc(1, 0x2DB7), Npc(30, 0x2DB8, point: missilePos), Actor(100, 0, center + new Vector3(0f, 0f, 6f))], true),
            World(1, [Npc(1, 0x2DB7, combat: true), Npc(30, 0x2DB8, point: missilePos)]),
            World(2, [Npc(1, 0x2DB7, 20108, 2, combat: true, point: center, total: 2f)]),
            CastEvent(2, 1, 20108, 2, center),
            World(4.0, [Npc(1, 0x2DB7, combat: true)]),
            IconEvent(4.1, 100, 197, 100),
            World(4.12, [Npc(1, 0x2DB7, combat: true)]),
            World(4.2, [Npc(1, 0x2DB7, 20109, 4.2, combat: true, point: cannonPos, total: 3f)]),
            CastEvent(4.2, 1, 20109, 3, cannonPos),
            NativeEffect(4.45, 1, 20109, 1, cannonPos),
            World(4.5, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(4.55, 1, 20109, 2, cannonPos),
            World(4.6, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(4.65, 1, 20109, 3, cannonPos),
            World(4.7, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(4.75, 1, 20109, 4, cannonPos),
            World(4.8, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(4.85, 1, 20109, 5, cannonPos),
            World(4.9, [Npc(1, 0x2DB7, combat: true)]),
            World(5.0, [Npc(1, 0x2DB7, combat: true), Actor(100, 0, center + new Vector3(0f, 0f, 6f), stackedStatus: 1269u, statusExpiresAt: Start.AddSeconds(7.0))]),
            World(5.5, [Npc(1, 0x2DB7, combat: true), Actor(100, 0, center + new Vector3(0f, 0f, 6f))]),
            NativeEffect(5.7, 1, 20115, 6, center),
            World(5.8, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(6.1, 1, 20111, 7, center),
            World(6.2, [Npc(1, 0x2DB7, combat: true)]),
            World(6.5, [Npc(1, 0x2DB7, 20108, 6.5, combat: true, point: center, total: 1f)]),
            CastEvent(6.5, 1, 20108, 1, center),
            World(7.6, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(7.65, 1, 20109, 8, cannonPos),
            World(7.7, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(7.75, 1, 20109, 9, cannonPos),
            World(7.8, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(7.85, 1, 20109, 10, cannonPos),
            World(7.9, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(7.95, 1, 20109, 11, cannonPos),
            World(8.0, [Npc(1, 0x2DB7, combat: true)]),
            NativeEffect(8.05, 1, 20109, 12, cannonPos),
            World(8.1, [Npc(1, 0x2DB7, combat: true)]),
            World(8.5, [Npc(1, 0x2DB7, 20113, 8.5, combat: true, point: center, total: 1f)]),
            CastEvent(8.5, 1, 20113, 1, center),
            World(9.6, [Npc(1, 0x2DB7, combat: true)]),
            World(10.0, [Npc(1, 0x2DB7, 20111, 10.0, combat: true, point: center, total: 5f),
                Npc(31, 0x233C, 21480, 10.0, combat: true, point: center + new Vector3(6f, 0f, 0f), total: 6f),
                Actor(100, 0, center + new Vector3(0f, 0f, 6f), stackedStatus: 1708u, statusExpiresAt: Start.AddSeconds(30.0))]),
            CastEvent(10.0, 1, 20111, 5, center),
            CastEvent(10.0, 31, 21480, 6, center + new Vector3(6f, 0f, 0f)),
            World(12.0, [Npc(1, 0x2DB7, dead: true, combat: true)]),
            World(13.0, []),
        };
        load(id, records);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Obstacles() == 0 && Has("bozja/duel/enemy"), "Duel1Gabriel pre-pull isolation");
        Seek(1.2);
        Check((bool)Boundary().Contains(center, 0f) && !(bool)Boundary().Contains(center + new Vector3(17f, 0f, 0f), 0f),
            "Duel1Gabriel R15 circle arena");
        var tl = TimelineObj();
        Check(Obstacles() == 1 && dangers() >= 1 && tl != null && Equals(ReadQuestReplay(tl, "PhaseName"), "Boss death")
            && ((ICollection)ReadQuestReplay(tl, "Entries")!).Count > 0,
            "Duel1Gabriel active timeline & MagitekMissile obstacle");
        Seek(2.2);
        Seek(4.05);
        Seek(4.15);
        Seek(4.3);
        Check(HasLine("bozja/duel/MagitekCannonChase/chase/") && Aoes() >= 3 && dangers() >= 3
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 20109 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "Duel1Gabriel MagitekCannonChase preview & selective generic dodge suppression");
        Seek(4.52);
        Seek(4.62);
        Seek(4.72);
        Seek(4.82);
        Seek(4.92);
        Seek(5.2);
        Check(((string?)ReadQuestReplay(ScriptObj(), "MechanicHintsText"))?.Contains("Pyretic") == true,
            "Duel1Gabriel DynamicSensoryJammer Pyretic hint");
        Seek(5.55);
        Seek(5.85);
        Seek(6.25);
        Seek(6.6);
        Seek(7.62);
        Seek(7.72);
        Seek(7.82);
        Seek(7.92);
        Seek(8.02);
        Seek(8.12);
        Seek(8.6);
        Seek(9.65);
        Seek(10.2);
        Check(Has("bozja/eye/") && Has("bozja/duel/EnhancedMobility/movement/") && Has("bozja/tower/"),
            "Duel1Gabriel Scanner 2x Weakpoint Eye, EnhancedMobility movement & Burst tower");
        Seek(12.2);
        Check(previews().Length == 0 && dangers() == 0 && Obstacles() == 0, "Duel1Gabriel death releases outputs");
        Seek(10.2);
        Check(Has("bozja/eye/") && Has("bozja/tower/"), "Duel1Gabriel reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0 && Obstacles() == 0, "Duel1Gabriel stop cleans owner");
        Console.WriteLine("PASS production Duel1Gabriel");
    }

    private static void RunDuel4Dabog(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.zadnor";
        var center = new Vector3(250f, 0f, 710f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(975, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string NativeEffect(double at, ulong source, uint action, uint seq, Vector3 point, ulong target = 100) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = source,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = target,
                TargetPosition = Pose(point),
                GlobalSequence = seq,
                Targets = Array.Empty<ulong>(),
                Timestamp = Start.AddSeconds(at),
            },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((IEnumerable)manager.Running.Values).Cast<object>().Single().GetType().GetProperty("Script")!
            .GetValue(((IEnumerable)manager.Running.Values).Cast<object>().Single())!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Duel4Dabog actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Duel4Dabog Zadnor script default enabled");
        var towerPos = center + new Vector3(6f, 0f, 0f);
        load(id,
        [
            Header(975),
            World(0, [Npc(1, 0x3261), Npc(20, 0x233C, point: towerPos), Npc(21, 0x233C, point: center),
                Actor(100, 0, center + new Vector3(4f, 0f, 0f))], true),
            World(1, [Npc(1, 0x3261, combat: true)]),
            World(2, [Npc(1, 0x3261, 24267, 2, combat: true, point: center, total: 3f)]),
            CastEvent(2, 1, 24267, 3, center),
            World(5.1, [Npc(1, 0x3261, combat: true)]),
            World(5.5, [Npc(1, 0x3261, 24257, 5.5, combat: true, point: center, total: 2f)]),
            CastEvent(5.5, 1, 24257, 2, center),
            World(7.6, [Npc(1, 0x3261, combat: true)]),
            World(8.0, [Npc(1, 0x3261, 24251, 8.0, combat: true, point: center, total: 4f),
                Npc(20, 0x233C, 24258, 8.0, combat: true, point: towerPos, total: 2f)]),
            CastEvent(8.0, 1, 24251, 4, center),
            CastEvent(8.0, 20, 24258, 2, towerPos),
            NativeEffect(9.9, 20, 24258, 1, towerPos),
            World(10.0, [Npc(1, 0x3261, 24251, 8.0, combat: true, point: center, total: 4f),
                Npc(20, 0x233C, combat: true, point: towerPos)]),
            World(10.2, [Npc(1, 0x3261, 24251, 8.0, combat: true, point: center, total: 4f),
                Npc(21, 0x233C, 24253, 10.2, combat: true, point: center, total: 3f)]),
            CastEvent(10.2, 21, 24253, 3, center),
            World(13.0, [Npc(1, 0x3261, dead: true, combat: true)]),
            World(14.0, []),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/duel/enemy"), "Duel4Dabog pre-pull isolation");
        Seek(1.2);
        Check((bool)Boundary().Contains(center, 0f) && !(bool)Boundary().Contains(center + new Vector3(21f, 0f, 0f), 0f),
            "Duel4Dabog R20 circle arena");
        Seek(2.2);
        var tl = TimelineObj();
        Check(Aoes() >= 1 && dangers() >= 1 && tl != null && Equals(ReadQuestReplay(tl, "PhaseName"), "Boss death")
            && ((ICollection)ReadQuestReplay(tl, "Entries")!).Count > 0
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 24267 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "Duel4Dabog LeftArmSlash AOE & timeline active");
        Seek(5.2);
        Seek(5.7);
        Seek(7.7);
        Seek(8.2);
        Check(Has("bozja/duel/RightArmCometShort/tower/") && Has("bozja/duel/RightArmCometShort/movement/"),
            "Duel4Dabog RightArmCometShort tower outline & KB line");
        Seek(10.05);
        Seek(10.3);
        Check(Has("bozja/duel/LeftArmMetalCutterKnockbackShort/movement/") && Aoes() >= 1 && dangers() >= 1,
            "Duel4Dabog LeftArmMetalCutterAOE & LeftArmMetalCutterKnockbackShort");
        Seek(13.2);
        Check(previews().Length == 0 && dangers() == 0, "Duel4Dabog death releases outputs");
        Seek(10.3);
        Check(Has("bozja/duel/LeftArmMetalCutterKnockbackShort/movement/") && Aoes() >= 1,
            "Duel4Dabog reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Duel4Dabog stop cleans owner");
        Console.WriteLine("PASS production Duel4Dabog");
    }

    private static void RunDuel5Menenius(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.zadnor";
        var center = new Vector3(-810f, 0f, 520f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(975, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string NativeEffect(double at, ulong source, uint action, uint seq, Vector3 point, ulong target = 100) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = source,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = target,
                TargetPosition = Pose(point),
                GlobalSequence = seq,
                Targets = Array.Empty<ulong>(),
                Timestamp = Start.AddSeconds(at),
            },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        object ScriptObj() => ((IEnumerable)manager.Running.Values).Cast<object>().Single().GetType().GetProperty("Script")!
            .GetValue(((IEnumerable)manager.Running.Values).Cast<object>().Single())!;
        object? TimelineObj() => ScriptObj().GetType().GetMethod("GetTimeline")!.Invoke(ScriptObj(), null);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Duel5Menenius actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Duel5Menenius Zadnor script default enabled");
        var smallStart = new Vector3(-794f, 0f, 520f);
        var largeStart = new Vector3(-810f, 0f, 536f);
        load(id,
        [
            Header(975),
            World(0, [Npc(1, 0x31C4), Npc(20, 0x233C, point: center + new Vector3(-5f, 0f, -5f)),
                Npc(21, 0x233C, point: center + new Vector3(6f, 0f, 6f)),
                Npc(32, 0x233C, point: smallStart, rot: MathF.PI * 0.5f),
                Npc(33, 0x233C, point: largeStart, rot: 0f),
                Actor(100, 0, center + new Vector3(0f, 0f, 12f))], true),
            World(1, [Npc(1, 0x31C4, combat: true)]),
            NativeEffect(1.5, 20, 23888, 1, center + new Vector3(-5f, 0f, -5f)),
            NativeEffect(1.6, 21, 23889, 2, center + new Vector3(6f, 0f, 6f)),
            World(2, [Npc(1, 0x31C4, combat: true),
                Npc(32, 0x233C, 23877, 2, combat: true, point: smallStart, rot: MathF.PI * 0.5f, total: 5f),
                Npc(33, 0x233C, 23876, 2, combat: true, point: largeStart, rot: 0f, total: 5f)]),
            CastEvent(2, 32, 23877, 5, smallStart, MathF.PI * 0.5f),
            CastEvent(2, 33, 23876, 5, largeStart, 0f),
            World(3, [Npc(1, 0x31C4, 23883, 3, combat: true, point: center, total: 1f),
                Actor(100, 0, center + new Vector3(0f, 0f, 12f), stackedStatus: 1293u, statusExpiresAt: Start.AddSeconds(4.8))]),
            World(4.1, [Npc(1, 0x31C4, 23885, 4.1, combat: true, point: center, total: 4f)]),
            World(6.0, [Npc(1, 0x31C4, dead: true, combat: true)]),
            World(7.0, []),
        ]);

        Seek(0.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/duel/enemy"), "Duel5Menenius pre-pull isolation");
        Seek(1.2);
        var tl = TimelineObj();
        Check((bool)Boundary().Contains(center + new Vector3(19f, 0f, 19f), 0f)
            && !(bool)Boundary().Contains(center + new Vector3(21f, 0f, 0f), 0f)
            && tl != null && Equals(ReadQuestReplay(tl, "PhaseName"), "Boss death")
            && ((ICollection)ReadQuestReplay(tl, "Entries")!).Count > 0,
            "Duel5Menenius 40x40 square arena & timeline active");
        Seek(2.2);
        Check(Has("bozja/duel/BlueHiddenMines/tower/") && Aoes() >= 11 && dangers() >= 11
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 32, ActionId = 23877 })
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 33, ActionId = 23876 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "Duel5Menenius BlueHiddenMines, RedHiddenMines Trap & Small/Large GigaTempest");
        var trapColor = new Vector4(128f / 255f, 0f, 0f, 128f / 255f);
        Check(previews().Any(p => Equals(ReadQuestReplay(p, "Color"), trapColor)),
            "Duel5Menenius RedHiddenMines TrapColor");
        Seek(3.2);
        Seek(4.2);
        Check(Has("bozja/duel/MagitekImpetus/movement/") && Has("bozja/duel/GunberdShot/movement/")
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 23885 }),
            "Duel5Menenius MagitekImpetus & GunberdShot movements");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Duel5Menenius death releases outputs");
        Seek(4.2);
        Check(Has("bozja/duel/MagitekImpetus/movement/") && Has("bozja/duel/GunberdShot/movement/"),
            "Duel5Menenius reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Duel5Menenius stop cleans owner");
        Console.WriteLine("PASS production Duel5Menenius");
    }
}
