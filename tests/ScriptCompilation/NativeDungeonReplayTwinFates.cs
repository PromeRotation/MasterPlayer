using System.Collections;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunTwinFates(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var center = new Vector3(161, 10, 676);
        string id = "";
        uint fate = 0;
        uint oid = 0;
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[id], "Script")!;
        object Model() => Read(Script(), "encounter")!;
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        object Npc(ulong source = 20, uint action = 0, double at = 0, Vector3? position = null)
        {
            JsonNode? cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 3,
                position ?? center, .4f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 3f; }
            return Actor(source, source == 1 ? oid : 0x233C, position ?? center, cast: cast,
                combat: source == 1, subKind: 5);
        }
        object[] Initial(params object[] helpers) => [Npc(1), Actor(100, 0, center + Vector3.UnitX * 8), .. helpers];
        string World(double at, IEnumerable<object> actors, bool full = false)
            => JsonSerializer.Serialize(new { t = at, kind = "WorldFrame", data = new {
                Full = full, Territory = 1252, LocalPlayerId = 100, SourcePlayerId = 100, AllowedFateId = fate,
                ActiveFate = new { Id = fate, Center = Pose(center), Radius = 40 },
                Actors = actors.ToArray(), Party = new[] { new { Slot = 0, EntityId = 100UL } } } });
        string Effect(double at, uint action) => JsonSerializer.Serialize(new {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = 1, ActionId = action, TargetIndex = 0, MainTargetId = 0UL } });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                $"TwinFates {id} routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        object[] Shown() => previews().Where(p => ((string)Read(p, "Id")!).Contains("crescent/aoe/")).ToArray();
        int Eyes() => previews().Count(p => ((string)Read(p, "Id")!).Contains("crescent/eye/"));
        int Goals() => Items(Snapshot(), "GoalAreas").Length;
        void Suppression(params uint[] actions)
        {
            foreach (var action in actions)
                Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                    id + " native action takeover " + action);
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
                id + " replay blocks PR requests");
            stop();
            Check(dangers() == 0 && Goals() == 0 && previews().Length == 0
                && Read(Snapshot(), "ArenaBoundary") == null, id + " owner releases outputs");
        }

        id = "masterplayer.fate.goldenguardian"; fate = 1963; oid = 0x471A;
        Check((bool)manager.IsScriptEnabled(id), "Guardian default entry discovered");
        var cones = Enumerable.Range(20, 6).Select(i => Npc((ulong)i, 41803)).ToArray();
        load(id, [Header(1252), World(0, Initial(cones), true), World(1, cones.Select((_, i) => Npc((ulong)(20 + i)))),
            World(5, [])]);
        Seek(.1);
        Check(Items(Model(), "Casts").Length == 6 && Shown().Length == 4 && dangers() == 4
            && Shown().Count(p => (Vector4?)Read(p, "Color") == new Vector4(1, 1, 0, 1)) == 2,
            "Guardian six casts four shown two danger");
        Suppression(41803, 41809, 41790, 41805, 41792, 41793, 41794, 41795, 41800, 41798, 41797, 41801);
        Seek(1.1); Check(dangers() == 0 && Shown().Length == 0, "Guardian real Finish");
        Release();
        load(id, [Header(1252), World(0, Initial(Npc(action: 41794), Npc(21, 41792, position: center - Vector3.UnitX * 3)), true),
            World(4, [Npc()]), World(5, [Npc(21)]), World(6, [Npc(action: 41800, at: 6)]),
            World(7, [Npc()]), World(8, [Npc(action: 41798, at: 8)]),
            World(9, [Npc()]), World(10, [Npc(action: 41797, at: 10)]),
            World(11, [Npc()]), World(12, [Npc(action: 41801, at: 12)]), World(13, [Npc()]), World(20, [])]);
        Seek(3.1);
        Check(Eyes() == 1 && previews().Any(p => ((string)Read(p, "Id")!).Contains("crescent/gaze/inverted-view"))
            && Read(Script(), "PlannedFacing") != null && dangers() == 0, "Guardian inverse FIFO eye and planned facing");
        Seek(4.1); Check(Eyes() == 1 && !previews().Any(p => ((string)Read(p, "Id")!).Contains("inverted-view")),
            "Guardian Finish promotes ordinary eye");
        Seek(5.1); Check(Eyes() == 0, "Guardian second eye Finish clears");
        Seek(6.1); Check(Shown().Length == 1 && dangers() == 1, "Guardian InOut initial donut");
        Seek(7.1); Check(Shown().Length == 1 && dangers() == 1, "Guardian InOut second circle after Finish");
        Seek(9.1); Check(Shown().Length == 0 && dangers() == 0, "Guardian InOut matched second Finish");
        Seek(11.1); Check(Shown().Length == 1 && dangers() == 1, "Guardian OutIn second donut");
        Seek(13.1); Check(Shown().Length == 0 && dangers() == 0, "Guardian OutIn matched second Finish");
        Seek(3.1); Check(Eyes() == 1 && Items(Model(), "Casts").Length == 2, "Guardian reverse Seek restores FIFO");
        Release();

        id = "masterplayer.fate.roughwaters"; fate = 1962; oid = 0x4718;
        Check((bool)manager.IsScriptEnabled(id), "RoughWaters default entry discovered");
        load(id, [Header(1252), World(0, Initial(Npc(action: 41779)), true),
            World(1, [Npc(), Npc(1, position: center + Vector3.UnitZ * 4)]),
            World(20, []), Effect(21, 41782), Effect(22, 41780),
            World(23, [Npc(action: 41771, at: 23)]), World(24, [Npc()]), World(40, [])]);
        Seek(.1);
        Check(Shown().Length == 2 && dangers() == 1 && Goals() == 1, "Tentacle two displays one danger and separate goal");
        Suppression(41779,41781,41780,41782,41777,41775,41774,41778,41784,41786,41771,41772);
        var goal0 = Read(Items(Snapshot(), "GoalAreas").Single(), "Geometry")!;
        var oldPosition = (Vector3)Read(goal0, "Position")!;
        Seek(1.1);
        var goal1 = Read(Items(Snapshot(), "GoalAreas").Single(), "Geometry")!;
        Check((Vector3)Read(goal1, "Position")! == oldPosition + Vector3.UnitZ * 4
            && Shown().Length == 2, "Tentacle goal follows primary and Finish retains queue");
        Seek(20.1); Check(Shown().Length == 2 && Goals() == 1, "Tentacle no timeout");
        Seek(21.1); Check(Shown().Length == 1 && dangers() == 1 && Goals() == 0, "Tentacle Effect promotes second and drops exact2 goal");
        Seek(22.1); Check(Shown().Length == 0 && dangers() == 0, "Tentacle second Effect clears");
        Seek(23.1); Check(Shown().Length == 3 && dangers() == 1 && Goals() == 0
            && Items(Model(), "Casts").Length == 9, "Tideline nine stages three shown one risky");
        Seek(24.1); Check(Shown().Length == 4 && dangers() == 2
            && Items(Model(), "Casts").Length == 8, "Tideline watched Finish one FIFO and four shown");
        Seek(23.1); Check(Items(Model(), "Casts").Length == 9, "Tideline reverse Seek");
        Release();
        Console.WriteLine("PASS native Crescent TwinFates actual DLL thirteen components");
    }
}
