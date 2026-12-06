using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunZeless(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.v14zelessgah";
        var center = new Vector3(289, 0, -105);
        object Boss(bool combat = false, bool dead = false)
            => Actor(1, 0x39A9, center, combat: combat, dead: dead, subKind: 5, isEnemy: true, objectIndex: 2);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233C, center, cast: action == 0 ? null : Cast(action, 5, center, .4f, 100, at),
                subKind: 5, isEnemy: true, objectIndex: 4);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1069, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, uint action, ulong source = 20)
            => JsonSerializer.Serialize(new
            {
                t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new { SourceId = source, ActionId = action, MainTargetId = 100UL, TargetPosition = Pose(center),
                    ActionType = 1, Timestamp = Start.AddSeconds(at), Targets = Array.Empty<object>() },
            });
        string Map(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = 0x14, Param1 = 4, Param2 = 8 },
        });
        string Animation(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "EObjAnimation", type = "PromeRotation.LogSystem.LogSystemEObjAnimationEvent",
            data = new { SourceId = 40UL, Param1 = 0x100, Param2 = 0x200 },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "Zeless actual replay route " + at);
        }
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object[] Geometries() => ((System.Collections.IEnumerable)ReadQuestReplay(Snapshot(), "DangerAreas")!)
            .Cast<object>().Select(a => ReadQuestReplay(a, "Geometry")!).ToArray();
        bool Circle(float radius) => Geometries().Any(g => g.GetType().Name == "CircleGeometry" && (float)((dynamic)g).Radius == radius);
        Check((bool)manager.IsScriptEnabled(id), "Zeless default entry enabled");
        load(id, [Header(1069), World(0, [Boss(), Helper(), Actor(100, 0, center + Vector3.UnitX * 10)], true),
            World(1, [Boss(true)]), World(2, [Actor(30, 0x39B1, center)]),
            World(3, [Actor(40, 0x1EB761, center, rotation: MathF.PI / 2)]),
            World(4, [Actor(50, 0x39AF, center - Vector3.UnitX * 5)]), Animation(5),
            World(6, [Actor(31, 0x39AD, center, stackedStatus: 2397, statusParam: 0x1CA),
                Actor(32, 0x39AB, center, stackedStatus: 2397, statusParam: 0x1CB),
                Actor(100, 0, center + Vector3.UnitX * 10, stackedStatus: 160, statusExpiresAt: Start.AddSeconds(100))]),
            World(7, [Helper(29870, 7)]), Map(8), World(8.4, [Actor(100, 0, center + Vector3.UnitX * 10)]),
            World(9, [Helper(29868, 9)]), World(10, [Helper()]), Effect(11, 29868),
            Effect(12, 29864), World(13, [Helper(29866, 13)]), World(14, [Helper()]),
            World(15, [Boss(dead: true)]), World(18, [])]);
        Seek(.1);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/zeless/primary")), "Zeless pre-pull primary drawing");
        Seek(1.2);
        foreach (var action in new ushort[] { 29839, 29851, 29853, 29856, 29858, 29859, 29861, 29863, 29864, 29866, 29868, 29870 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "Zeless actual twelve consumed action takeover " + action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 29841 }),
            "Zeless unconsumed visual not taken over");
        Seek(3.2);
        dynamic font = Geometries().Single(g => g.GetType().Name == "RayRectangleGeometry");
        Check((float)font.Width == 10 && (float)font.Length == 100
            && (bool)font.Contains(center - Vector3.UnitZ * 40, 0f), "Zeless teleported font reaches actual host");
        Seek(5.2);
        Check(Geometries().Count(g => g.GetType().Name == "CircleGeometry" && (float)((dynamic)g).Radius == 12) == 2,
            "Zeless portal fallback and EAnim create two real fireball AOEs");
        Seek(6.2);
        Check(Circle(23) && Circle(8) && !Geometries().Any(g => g.GetType().Name == "CompoundKnockbackGeometry"),
            "Zeless actual immunity preserves source Pull while shielding Gale");
        Seek(7.2);
        Check(Geometries().Any(g => g.GetType().Name == "PolygonRegionGeometry"), "Zeless arena change warning reaches host");
        Seek(8.2);
        dynamic arena = ReadQuestReplay(Snapshot(), "ArenaBoundary")!;
        Check((bool)arena.Contains(center + Vector3.UnitX * 14.9f, 0f)
            && !(bool)arena.Contains(center + Vector3.UnitX * 15.1f, 0f)
            && (bool)arena.Contains(center + Vector3.UnitZ * 19.9f, 0f)
            && !(bool)arena.Contains(center + Vector3.UnitZ * 20.1f, 0f), "Zeless actual rectangular arena shrinks");
        var insideMarker = previews().Single(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/zeless/knockback/")
            && ((string)ReadQuestReplay(p, "Id")!).EndsWith("/actor"));
        Check(!(bool)ReadQuestReplay(insideMarker, "OutlineOnly")!, "Zeless unsafe Pull destination inside arena retains filled projected marker");
        Seek(8.6);
        var outsideMarker = previews().Single(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/zeless/knockback/")
            && ((string)ReadQuestReplay(p, "Id")!).EndsWith("/actor") && (bool)ReadQuestReplay(p, "OutlineOnly")!);
        dynamic markerShape = ReadQuestReplay(outsideMarker, "Geometry")!;
        var points = ((System.Collections.IEnumerable)markerShape.GetContours(64)).Cast<object>()
            .SelectMany(c => ((System.Collections.IEnumerable)c).Cast<Vector3>()).ToArray();
        Check(MathF.Abs(points.Average(p => p.X) - (center.X + 15)) < .001f,
            "Zeless actual projected marker clips to rectangular X15 wall");
        Seek(10.2);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/zeless/") && ((string)ReadQuestReplay(p, "Id")!).EndsWith("/outline")),
            "Zeless dynamic bait outline survives CastFinish");
        Seek(11.2);
        Check(!previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("/zeless/") && ((string)ReadQuestReplay(p, "Id")!).EndsWith("/outline")),
            "Zeless true native Effect releases bait outline");
        Seek(12.2); Check(!Circle(23) && Circle(8), "Zeless native Pull Effect clears only pull and retains delayed AOE");
        Seek(14.2); Check(!Circle(8), "Zeless Well AOE Finish clears delayed circle");
        Seek(15.2); Check(dangers() == 0 && previews().Length == 0, "Zeless death releases outputs");
        Seek(6.2); Check(Circle(23) && Circle(8), "Zeless reverse Seek rebuilds independent status clocks");
        stop();
        Check(ReadQuestReplay(Snapshot(), "ArenaBoundary") == null, "Zeless owner releases boundary");
        Console.WriteLine("PASS native Zeless actual DLL default entry twelve actions portals animation status immunity bait native effects arena death reverse Seek owner");
    }
}
