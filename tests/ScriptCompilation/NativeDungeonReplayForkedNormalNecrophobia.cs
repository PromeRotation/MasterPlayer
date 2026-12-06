using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunForkedNormalNecrophobia(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.crescent.ftmn3necrophobia";
        var center = new Vector3(100, 0, 800);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object Model()
        {
            var script = Read(manager.Running[id], "Script")!;
            return ((IEnumerable)Read(Read(script, "region")!, "Encounters")!).Cast<object>()
                .Single(e => (bool)Read(e, "IsForkedNormalNecrophobia")!);
        }
        object Primary(bool combat = false, bool targetable = false, bool dead = false)
            => Actor(1, 0x4BE5, center, combat: combat, targetable: targetable, dead: dead, subKind: 5, isEnemy: true);
        object Helper(uint action = 0, double at = 0)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5,
                center + Vector3.UnitZ * 30, .7f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(20, 0x233C, center + Vector3.UnitX * 6, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1346, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, uint action, uint sequence) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = sequence, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        bool HasPreview(string suffix) => previews().Any(p => ((string)Read(p, "Id")!).EndsWith(suffix));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"ForkedNormalNecrophobia routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(id), "ForkedNormalNecrophobia default discovery");
        load(id, [Header(1346), World(0, [Primary(), Helper(), Actor(100, 0, center)], true),
            World(1, [Primary(true, true), Helper(47477, 1)]),
            Effect(6.1, 47477, 1), World(6.2, [Helper()]),
            Effect(8.2, 47478, 2), World(11.6, []), World(12, [Primary(dead: true)]), World(14, [])]);
        Seek(.1);
        Check(!(bool)Read(Model(), "Active")! && HasPreview("bozja/forkednormal/enemy")
            && !HasPreview("bozja/forkednormal/fence") && dangers() == 0,
            $"ForkedNormalNecrophobia primary displayed before Pull without active boundary: active={Read(Model(), "Active")}, dangers={dangers()}, previews={string.Join(",", previews().Select(p => Read(p, "Id")))}");
        Seek(1.2);
        Check((bool)Read(Model(), "Active")! && HasPreview("bozja/forkednormal/fence")
            && dangers() == 1, "ForkedNormalNecrophobia five treads have central-only navigation and outline-only fence");
        foreach (var action in new uint[] { 47455, 47465, 47468, 47456, 47466, 47469, 47458, 47471, 47475, 47473, 47477, 47478 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                "ForkedNormalNecrophobia consumed action takeover " + action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 47476 }),
            "ForkedNormalNecrophobia visual not taken over");
        Seek(6.3);
        Check(dangers() == 2, $"ForkedNormalNecrophobia effect promotes pair and Finish preserves previews: dangers={dangers()}, previews={string.Join(",", previews().Select(p => Read(p, "Id")))}");
        Seek(8.3);
        Check(dangers() == 2, "ForkedNormalNecrophobia final pair promoted");
        Seek(11.7);
        Check(dangers() == 0 && HasPreview("bozja/forkednormal/fence"),
            $"ForkedNormalNecrophobia TTL clears treads while fence stays display-only: now={Read(Model(), "Now")}, dangers={dangers()}, queue={string.Join(",", ((IEnumerable)Read(Model(), "forkedNormalTreads")!).Cast<object>().Select(a => Read(a, "Activation")))}");
        Seek(12.2);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0 && previews().Length == 0,
            "ForkedNormalNecrophobia primary completion clears outputs");
        Seek(1.2);
        Check((bool)Read(Model(), "Active")! && dangers() == 1, "ForkedNormalNecrophobia reverse Seek restores");
        var hints = Read(Read(manager.Running[id], "Script")!, "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "ForkedNormalNecrophobia replay execution gate");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers() == 0 && previews().Length == 0 && Read(snapshot, "ArenaBoundary") == null,
            "ForkedNormalNecrophobia owner release");
        Console.WriteLine("PASS native ForkedNormalNecrophobia actual DLL entry twelve actions ordered treads and outline boundary");
    }
}
