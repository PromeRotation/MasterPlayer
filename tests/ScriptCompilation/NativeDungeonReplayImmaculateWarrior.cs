using System.Collections;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunImmaculateWarrior(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.quest.immaculatewarrior";
        var center = new Vector3(-247, 0, 688.5f);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        var plugin = runtimeObject.GetType().Assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = Read(plugin, "AoeVisibility")!;
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        object Npc(uint action = 0, double at = 0)
        {
            JsonNode? cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5,
                center + Vector3.UnitZ * 3, .47f, 101, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5f; }
            return Actor(20, 0x233C, center, cast: cast, subKind: 5);
        }
        object Boss(bool dead = false) => Actor(1, 0x29E1, center, combat: true, dead: dead, subKind: 5);
        object Andreia(bool dead = false) => Actor(2, 0x29E0, center + Vector3.UnitZ * 2, dead: dead, subKind: 5);
        object Fire(ulong id) => Actor(id, 0x29E5, center + Vector3.UnitX * 12, subKind: 5);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(871, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Icon(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = 100UL, TargetId = 101UL, MarkerId = 23U },
        });
        string Effect(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = 1, ActionId = 17188U, MainTargetId = 101UL, TargetIndex = 0 },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                $"ImmaculateWarrior actual DLL routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
                "ImmaculateWarrior replay prohibits PR execution");
            stop();
            object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            Check(dangers() == 0 && previews().Length == 0 && Lines().Length == 0 && Read(snapshot, "ArenaBoundary") == null,
                "ImmaculateWarrior owner releases display navigation and arena");
        }
        object[] Initial() => [Boss(), Andreia(), Npc(), Actor(100, 0, center + Vector3.UnitX * 8),
            Actor(101, 0, center + Vector3.UnitX * 12)];
        Check((bool)manager.IsScriptEnabled(ID), "ImmaculateWarrior native entry discovered enabled");
        var records = new List<string> { Header(871), World(0, Initial(), true) };
        var actions = new uint[] { 17088, 17207, 17323, 17335, 17230, 17095, 17082, 17211, 17189 };
        for (var i = 0; i < actions.Length; ++i)
        {
            records.Add(World(1 + 2 * i, [Npc(actions[i], 1 + 2 * i)]));
            records.Add(World(2 + 2 * i, [Npc()]));
        }
        records.Add(World(30, []));
        load(ID, records);
        for (var i = 0; i < actions.Length; ++i)
        {
            Seek(1.1 + 2 * i);
            var output = actions[i] == 17189
                ? Items(Model(), "Casts").Any(c => Read(Read(c, "Rule")!, "Kind")!.ToString() == "Stack")
                    && previews().Any(p => ((string)Read(p, "Id")!).Contains("/stack/"))
                : dangers() > 0;
            Check((bool)Read(Model(), "Active")! && output && previews().Length > 0,
                "ImmaculateWarrior ordinary output " + actions[i]);
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)actions[i] }),
                "ImmaculateWarrior takeover " + actions[i]);
            Seek(2.1 + 2 * i);
            Check(dangers() == 0, "ImmaculateWarrior ordinary Finish releases output");
        }
        Release();
        load(ID, [Header(871), World(0, Initial(), true), Icon(1), Effect(2), World(3, [Fire(30)]),
            World(4, [Fire(31)]), World(5, [Fire(32)]), World(6, [Boss(true)]), World(7, [Andreia(true)]), World(20, [])]);
        Seek(1.1);
        Check(Items(Model(), "Casts").Count(c => (string)Read(Read(c, "Rule")!, "Component")! == "SanctifiedFireII") == 1
            && dangers() == 1, "ImmaculateWarrior icon reaches original target and bait navigation");
        Check(previews().Any(p => ((string)Read(p, "Id")!).Contains("/control/priority/1")
            && (Vector4?)Read(p, "Color") == new Vector4(192f / 255, 192f / 255, 192f / 255, 1)),
            "ImmaculateWarrior interesting bait target publishes exact priority marker");
        Seek(2.1);
        Check(dangers() == 2, "ImmaculateWarrior frozen event fire prediction coexists with bait");
        Seek(3.1);
        Check((int)Read(Read(Model(), "ImmaculateFire")!, "EventCount")! == 0 && dangers() == 2,
            "ImmaculateWarrior real ground consumes event without dropping bait");
        Seek(5.1);
        Check(Items(Model(), "Casts").All(c => (string)Read(Read(c, "Rule")!, "Component")! != "SanctifiedFireII")
            && dangers() == 3, "ImmaculateWarrior third Created resets bait preserves three grounds");
        Seek(6.1);
        Check((bool)Read(Model(), "Active")!, "ImmaculateWarrior Primary death preserves Andreia phase");
        Seek(7.1);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0, "ImmaculateWarrior Andreia death ends phase");
        Seek(2.1);
        Check((bool)Read(Model(), "Active")! && dangers() == 2, "ImmaculateWarrior reverse Seek reconstructs independent caches");
        Release();
        load(ID, [Header(871), World(0, Initial(), true), World(1, [Npc(17087, 1)]), World(2, [Npc()]), World(5, [])]);
        Seek(1.1);
        Check(dangers() == 0 && Lines().Any(p => ((string)Read(p, "Id")!).Contains("/alliance/knockback/")),
            "ImmaculateWarrior knockback is display and hints only");
        Release();
        Console.WriteLine("PASS native ImmaculateWarrior actual DLL twelve components");
    }
}
