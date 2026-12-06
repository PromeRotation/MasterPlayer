using System.Collections;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunBrainDrain(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        const string ID = "masterplayer.fate.braindrain";
        var center = new Vector3(100, 10, 100);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Read(Script(), "encounter")!;
        object Npc(ulong source = 20, uint action = 0, double at = 1)
        {
            JsonNode? cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 3, center, .4f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 3f; }
            return Actor(source, 0x233C, center, cast: cast, subKind: 5);
        }
        object[] Initial(object? helper = null) => [
            Actor(1, 0x4737, center, combat: true, subKind: 5), Actor(100, 0, center + Vector3.UnitX * 8),
            helper ?? Npc()];
        string World(double at, IEnumerable<object> actors, bool full = false)
            => JsonSerializer.Serialize(new { t = at, kind = "WorldFrame", data = new {
                Full = full, Territory = 1252, LocalPlayerId = 100, SourcePlayerId = 100, AllowedFateId = 1967,
                ActiveFate = new { Id = 1967, Center = Pose(center), Radius = 40 },
                Actors = actors.ToArray(), Party = new[] { new { Slot = 0, EntityId = 100UL } } } });
        string Effect(double at, uint action) => JsonSerializer.Serialize(new {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = 1, ActionId = action, TargetIndex = 0, MainTargetId = 0UL } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                $"BrainDrain routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        object[] Shown() => previews().Where(p => ((string)Read(p, "Id")!).Contains("crescent/aoe/")).ToArray();
        Check((bool)manager.IsScriptEnabled(ID), "BrainDrain default native entry enabled");
        var scales = Enumerable.Range(20, 8).Select(i => Npc((ulong)i, i % 2 == 0 ? 42000u : 42001u, 0)).ToArray();
        load(ID, [Header(1252), World(0, [.. Initial(scales[0]), .. scales.Skip(1)], true),
            World(1, scales.Select((_, i) => Npc((ulong)(20 + i)))), World(30, [])]);
        Seek(.1);
        Check(Items(Model(), "Casts").Length == 8 && Shown().Length == 6 && dangers() == 6,
            "BrainDrain six displayed and planned scales retain two hidden casters");
        Check(Shown().Count(p => (Vector4?)Read(p, "Color") == new Vector4(1, 1, 0, 1)) == 2,
            "BrainDrain only first two displayed scales use danger color");
        foreach (var action in new uint[] { 42000, 42001, 42018, 42004, 42003, 42007, 42012, 42009, 42011, 42013, 42014 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                "BrainDrain native action takeover " + action);
        Seek(1.1); Check(dangers() == 0, "BrainDrain grouped Finish releases hidden and visible casters");
        stop();
        load(ID, [Header(1252), World(0, Initial(Npc(action: 42012, at: 0)), true),
            World(1, [Npc()]), World(20, []), Effect(21, 42014), Effect(22, 42011), Effect(23, 42013),
            World(24, [Npc(action: 42018, at: 24)]), World(25, [Npc()]),
            World(26, [Npc(action: 42007, at: 26)]), World(27, [Npc()]),
            World(28, [Npc(action: 42003, at: 28)]), World(29, [Npc()]), World(40, [])]);
        Seek(20.1);
        Check(Items(Model(), "Casts").Length == 3 && Shown().Length == 2 && dangers() == 1,
            "BrainDrain cold FIFO survives Finish and elapsed time");
        Seek(21.1);
        Check(Items(Model(), "Casts").Length == 2 && Shown().Length == 2 && dangers() == 1,
            "BrainDrain first Effect promotes original second stage");
        Seek(22.1);
        Check(Items(Model(), "Casts").Length == 1 && Shown().Length == 1 && dangers() == 1,
            "BrainDrain final full rectangle becomes risky");
        Seek(23.1); Check(dangers() == 0 && Shown().Length == 0, "BrainDrain third Effect clears FIFO");
        Seek(24.1); Check(dangers() == 1 && Shown().Length == 1, "BrainDrain AeroII ordinary output");
        Seek(26.1); Check(Items(Script(), "PredictedDamage").Length == 1 && dangers() == 0, "BrainDrain raidwide diagnostic only");
        Seek(28.1); Check(dangers() == 0 && previews().Any(p => ((string)Read(p, "Id")!).Contains("crescent/eye/")),
            "BrainDrain source gaze display without area danger");
        Seek(20.1); Check(Items(Model(), "Casts").Length == 3, "BrainDrain reverse Seek reconstructs FIFO");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "BrainDrain replay prevents PR requests");
        stop();
        Console.WriteLine("PASS native Crescent BrainDrain actual DLL six components");
    }
}
