using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunForkedNormalSword(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.crescent.ftmn2sworddancer";
        var center = new Vector3(600, 0, 704);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object Script() => Read(manager.Running[id], "Script")!;
        object Model() => ((IEnumerable)Read(Read(Script(), "region")!, "Encounters")!).Cast<object>()
            .Single(e => (bool)Read(e, "IsForkedNormalSword")!);
        object? Spell(uint action, double at)
        {
            if (action == 0) return null;
            var cast = JsonSerializer.SerializeToNode(Cast(action, 5, center, .7f, 100, at))!;
            cast["IsSpell"] = true;
            cast["TotalTime"] = 5;
            return cast;
        }
        object Primary(uint action = 0, double at = 0, bool dead = false)
            => Actor(1, 0x4D76, center, combat: action != 0, cast: Spell(action, at),
                dead: dead, subKind: 5, isEnemy: true);
        object Helper(ulong actor, uint action = 0, double at = 0)
            => Actor(actor, 0x233C, center + Vector3.UnitZ * 10, cast: Spell(action, at),
                subKind: 5, isEnemy: true);
        object Marker(ulong actor, uint? animation = null)
            => Actor(actor, 0x1EC033, center + Vector3.UnitX * ((int)actor - 40) * 4,
                rotation: .3f * ((int)actor - 39), eventAnimation: animation);
        object Player() => Actor(100, 0, center + Vector3.UnitX * 10, stackedStatus: 1209);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1346, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, uint action, uint sequence, Vector3 position)
            => JsonSerializer.Serialize(new
            {
                t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new { SourceId = 1UL, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                    GlobalSequence = sequence, TargetPosition = Pose(position), Targets = Array.Empty<ulong>(),
                    Timestamp = Start.AddSeconds(at) },
            });
        bool HasPreview(string suffix) => previews().Any(p => ((string)Read(p, "Id")!).EndsWith(suffix));
        object[] Lines()
        {
            var plugin = Script().GetType().Assembly.GetType("MasterPlayer.MasterPlayerPlugin")!
                .GetProperty("Instance")!.GetValue(null)!;
            var visibility = Read(plugin, "AoeVisibility")!;
            return ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        }
        bool HasLine(string suffix) => Lines().Any(p => ((string)Read(p, "Id")!).EndsWith(suffix));
        int Count(string field) => ((IEnumerable)Read(Read(Model(), "forkedSwordDance")!, field)!).Cast<object>().Count();
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "",
                $"ForkedNormalSword routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(id), "ForkedNormalSword default discovery");
        load(id, [Header(1346), World(0, [Primary(), Helper(20), Helper(21), Helper(22),
                Actor(30, 0x4D79, center + Vector3.UnitX * 12, modelState: 7, subKind: 5, isEnemy: true),
                Actor(31, 0x4D79, center - Vector3.UnitX * 12, modelState: 5, subKind: 5, isEnemy: true),
                Marker(40), Marker(41), Marker(42), Marker(43), Player()], true),
            World(.2, [Helper(20, 49586, .2)]), World(.5, [Helper(20)]),
            World(1, [Primary(49617, 1)]), World(2, [Primary()]),
            World(3, [Primary(49617, 3)]),
            World(4, [Helper(21, 49609, 4)]),
            World(4.1, [Marker(40, 0x10002)]), World(4.2, [Marker(41, 0x10002)]),
            World(4.3, [Marker(42, 0x10002)]), World(4.4, [Marker(43, 0x10002)]),
            World(5, [Helper(21, 49614, 5)]), World(5.5, [Helper(21)]),
            Effect(6, 49596, 1, center + Vector3.UnitZ * 15),
            Effect(6.1, 49597, 2, center - Vector3.UnitZ * 15),
            Effect(6.11, 49597, 3, center - Vector3.UnitX * 15),
            Effect(6.12, 49597, 4, center + Vector3.UnitX * 15),
            World(6.2, [Helper(22, 49599, 6.2)]), World(7, [Helper(22)]),
            World(10, [Primary(dead: true)]), World(12, [])]);
        Seek(.1);
        Check(!(bool)Read(Model(), "Active")! && dangers() == 0 && HasPreview("bozja/forkedsword/primary"),
            "ForkedNormalSword Primary displayed before Pull without guessing unobserved cycle cast");
        Check(previews().Count(p => ((string)Read(p, "Id")!).Contains("/forkedsword/primary")) == 1,
            "ForkedNormalSword only Primary drawn from enemy query pool");
        Seek(.3);
        Check(!(bool)Read(Model(), "Active")! && dangers() == 0
            && ((IEnumerable)Read(Read(Model(), "forkedCycloswords")!, "Displayed")!).Cast<object>().Count() == 2
            && previews().Count(p => ((string)Read(p, "Id")!).Contains("bozja/aoe/")) == 2,
            "ForkedNormalSword construction snapshots display before Pull while host navigation waits for active module");
        Seek(1.2);
        Check((bool)Read(Model(), "forkedSwordOrdinary")!, "ForkedNormalSword CastEnd entry activates ordinary components");
        foreach (var action in new uint[] { 49586,49589,49590,49592,49593,50525,50526,49617,49585,
            49609,49614,49595,49599,49596,49597,49616,49563,49565,49566,49568,49569,49571,49572,49574 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                { SourceId = 20, ActionId = (ushort)action }), "ForkedNormalSword consumed action takeover " + action);
        Seek(2.2);
        Check(!(bool)Read(Model(), "forkedSwordOrdinary")! && dangers() == 2,
            "ForkedNormalSword phase transition retains both construction previews");
        Seek(4.6);
        Check(Count("Displayed") == 3 && Count("Navigation") == 3 && dangers() == 5,
            $"ForkedNormalSword four EAnim markers publish three slashes with all navigation: {dangers()}");
        Seek(5.6);
        Check(Count("Displayed") == 3 && Count("Navigation") == 3
            && !(bool)Read(Read(Model(), "forkedSwordDance")!, "FirstActive")!,
            "ForkedNormalSword Finish promotes hidden fourth slash");
        Seek(6.4);
        Check(HasPreview("bozja/forkedsword/guide")
            && HasPreview("bozja/forkedsword/movement/0/landing")
            && HasLine("bozja/forkedsword/movement/0"),
            $"ForkedNormalSword Effect TargetPosition guide and raw movement remain displayed under immunity: dangers={dangers()}, guide={Read(Model(), "ForkedSwordGuide")}, order={((IEnumerable)Read(Read(Model(), "forkedSwordspear")!, "order")!).Cast<object>().Count()}, casters={((IEnumerable)Read(Read(Model(), "forkedSwordspear")!, "Casters")!).Cast<object>().Count()}, previews={string.Join(",", previews().Select(p => Read(p, "Id")))}");
        Check(dangers() == 6, "ForkedNormalSword immunity does not remove independent circle-exterior navigation");
        var line = Lines().Single(p => ((string)Read(p, "Id")!).EndsWith("bozja/forkedsword/movement/0"));
        Check(MathF.Abs(Vector3.Distance((Vector3)Read(line, "Start")!, (Vector3)Read(line, "End")!) - 24) < .0001f,
            "ForkedNormalSword displayed raw line remains twenty-four yalms across arena wall");
        Seek(7.2);
        Check(!HasLine("bozja/forkedsword/movement/0") && HasPreview("bozja/forkedsword/guide"),
            "ForkedNormalSword Finish removes movement but preserves next guide");
        Seek(10.2);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0 && previews().Length == 0,
            "ForkedNormalSword primary death clears outputs");
        Seek(4.6);
        Check(Count("Displayed") == 3 && dangers() == 5, "ForkedNormalSword reverse Seek reconstructs marker order");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "ForkedNormalSword replay execution gate");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers() == 0 && previews().Length == 0 && Read(snapshot, "ArenaBoundary") == null,
            "ForkedNormalSword owner release");
        Console.WriteLine("PASS native ForkedNormalSword actual DLL entry construction phase EAnim FIFO and Effect guide drawing navigation");
    }
}
