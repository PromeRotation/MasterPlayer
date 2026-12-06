using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunGeryon(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.v11geryon";
        object Boss(bool combat = false, bool dead = false, Vector3 position = default)
            => Actor(1, 0x398B, position, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233C, default, cast: action == 0 ? null : Cast(action, 5, default, .4f, 100, at),
                subKind: 5, isEnemy: true, objectIndex: 4);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1069, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16) },
        });
        object Keg(ulong actor, bool blue, Vector3 p)
            => Actor(actor, blue ? 0x39C9u : 0x398Cu, p, subKind: 5, isEnemy: true, objectIndex: (ushort)(actor + 10));
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionId = action, ActionType = 1,
                Timestamp = Start.AddSeconds(at), Targets = Array.Empty<object>() },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "Geryon actual routed replay " + at);
        }
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check((bool)manager.IsScriptEnabled(id), "Geryon default entry enabled");
        load(id, [Header(1069), World(0, [Boss(), Helper(), Actor(100, 0, new(0, 0, 5)),
                Actor(40, 0x1EB7F0, new(12, 0, 12), eventState: 7),
                Actor(41, 0x1EB7F0, new(-12, 0, 12), eventState: 7),
                Actor(42, 0x1EB7F0, new(12, 0, -12), eventState: 7),
                Actor(43, 0x1EB7F0, new(-12, 0, -12), eventState: 7)], true),
            World(1, [Boss(true)]), Map(2, 9, 0x200010),
            World(3, [Keg(30, true, new(0, 0, 5)), Keg(31, true, new(0, 0, -5)),
                Keg(32, false, new(5, 0, 15)), Keg(33, false, new(5, 0, -15))]),
            World(4, [Helper(29898, 4)]), Effect(4.5, 29898), World(5, [Helper()]),
            World(5.5, [Helper(29902, 5.5)]),
            Map(6, 10, 0x20001), Map(7, 5, 0x20001), Map(7.1, 6, 0x20001),
            Map(7.2, 7, 0x20001), Map(7.3, 8, 0x20001),
            World(8, [Helper(29911, 8)]), World(10, [Boss(dead: true)]), World(12, [])]);
        Seek(.1);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/geryon/primary"))
            && dangers() == 0, "Geryon pre-pull drawing");
        Seek(3.2);
        foreach (var action in new ushort[] { 29896, 29897, 29898, 29899, 29900, 29901, 29902, 29903, 29904,
            29905, 29906, 29908, 29909, 29910, 29911, 29912, 29913, 29914 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Geryon 18 actual consumed action takeover " + action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 29895 }),
            "Geryon unconsumed action not taken over");
        var projections = ((System.Collections.IEnumerable)ReadQuestReplay(Snapshot(), "DangerAreas")!).Cast<object>()
            .Select(a => ReadQuestReplay(a, "Geometry")!).Where(g => g.GetType().Name == "GeryonKnockbackGeometry").ToArray();
        Check(projections.Length == 1 && dangers() >= 5, "Geryon Intake complement reaches actual host");
        dynamic intake = projections[0];
        Check((bool)intake.Contains(new Vector3(19, 0, 19), 0f), "Geryon mostly forbidden complement retained");
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/geryon/knockback/")), "Geryon Intake movement preview");
        Seek(4.2);
        Check(dangers() >= 7, "Geryon rotation future and imminent publication");
        Seek(4.7);
        var rotationRectangles = ((System.Collections.IEnumerable)ReadQuestReplay(Snapshot(), "DangerAreas")!).Cast<object>()
            .Select(a => ReadQuestReplay(a, "Geometry")!).Where(g => g.GetType().Name == "RectangleGeometry")
            .Where(g => (float)((dynamic)g).Width == 10 && (float)((dynamic)g).Length == 144).ToArray();
        Check(rotationRectangles.Any(g => MathF.Abs((float)((dynamic)g).Rotation - (.4f - 45 * (MathF.PI / 180))) < .0001f)
            && !rotationRectangles.Any(g => MathF.Abs((float)((dynamic)g).Rotation - .4f) < .0001f),
            "Geryon native Effect advances first rotating sequence and cached forecasts");
        Seek(5.7);
        Check(((System.Collections.IEnumerable)ReadQuestReplay(Snapshot(), "DangerAreas")!).Cast<object>()
            .Count(a => ReadQuestReplay(a, "Geometry")!.GetType().Name == "GeryonKnockbackGeometry") == 2,
            "Geryon Shockwave snapshot geometry reaches host alongside Intake");
        Seek(8.2);
        Check(dangers() >= 16, "Geryon boulder sewage and Runoff outputs");
        Seek(10.2);
        Check(dangers() == 0 && previews().Length == 0, "Geryon death releases outputs");
        Seek(3.2);
        Check(dangers() >= 5, "Geryon reverse Seek rebuild");
        stop();
        Check(ReadQuestReplay(Snapshot(), "ArenaBoundary") == null, "Geryon owner releases boundary");

        var center = new Vector3(183, 0, 177);
        load(id, [Header(1069), World(0, [Boss(position: center), Helper(), Actor(100, 0, center)], true),
            World(1, [Boss(true, position: center)]), Map(2, 5, 0x800040), Map(2.1, 7, 0x800040),
            Map(3, 5, 0x8000400), Map(4, 6, 0x80004), World(5, [Boss(dead: true, position: center)]), World(7, [])]);
        Seek(3.2);
        dynamic boundary = ReadQuestReplay(Snapshot(), "ArenaBoundary")!;
        Check(!(bool)boundary.Contains(center - Vector3.UnitX * 15, 0f)
            && (bool)boundary.Contains(center + Vector3.UnitX * 15, 0f), "Geryon hole polygon actual host");
        Seek(4.2);
        boundary = ReadQuestReplay(Snapshot(), "ArenaBoundary")!;
        Check((bool)boundary.Contains(center - Vector3.UnitX * 19, 0f), "Geryon Map restores third square");
        stop();
        Console.WriteLine("PASS native Geryon actual DLL default entry 18 actions Intake rotation boulders sewage Runoff holes death reverse Seek owner");
    }
}
