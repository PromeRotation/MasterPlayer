using System.Collections;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMagitekVanguard(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string ID = "masterplayer.quest.magitekvanguard";
        var center = new Vector3(-463.465f, 0, -206.01999f);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object[] Items(object value, string name) => ((IEnumerable)Read(value, name)!).Cast<object>().ToArray();
        object Script() => Read(manager.Running[ID], "Script")!;
        object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
        var plugin = runtimeObject.GetType().Assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = Read(plugin, "AoeVisibility")!;
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        object? Spell(uint action, double at)
        {
            if (action == 0) return null;
            var cast = JsonSerializer.SerializeToNode(Cast(action, action == 9169 ? 60 : 5,
                center + Vector3.UnitZ * 3, .47f, 100, at))!;
            cast["IsSpell"] = true;
            cast["TotalTime"] = action == 9169 ? 60 : 5;
            return cast;
        }
        object Boss(uint hp = 1000, uint action = 0, double at = 0)
        {
            var node = JsonSerializer.SerializeToNode(Actor(1, 0x1A52, center, combat: true,
                cast: Spell(action, at), subKind: 5))!;
            node["Hp"] = hp;
            return node;
        }
        object Npc(uint action = 0, double at = 0, bool tethered = false, Vector3? point = null)
            => Actor(20, 0x233C, point ?? center - Vector3.UnitX * 10, cast: Spell(action, at), subKind: 5,
                tethers: tethered ? [new { Id = 54U, TargetId = 100UL }] : []);
        string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
            => Frame(670, at, actors, full, removed: removed,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
        string Tether(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "Tether", type = "PromeRotation.LogSystem.LogSystemTetherEvent",
            data = new { SourceId = 20UL, TargetId = 100UL, TetherId = 54U },
        });
        string Effect(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = 1, ActionId = 8122U, MainTargetId = 100UL, TargetIndex = 0 },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(ID) && (string)manager.ErrorMessage == "",
                $"MagitekVanguard DLL routing at {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        void Release()
        {
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
                "MagitekVanguard replay prohibits PR execution");
            stop();
            object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            Check(dangers() == 0 && previews().Length == 0 && Lines().Length == 0
                && Read(snapshot, "ArenaBoundary") == null, "MagitekVanguard owner releases geometry lines and arena");
        }
        Check((bool)manager.IsScriptEnabled(ID), "MagitekVanguard discovered and enabled by default");
        var actions = new uint[] { 8117, 8495, 8492, 8121, 8493 };
        var records = new List<string> { Header(670), World(0, [Boss(), Npc(), Actor(100, 0, center), Actor(101, 0, center + Vector3.UnitZ * 5)], true) };
        for (var i = 0; i < actions.Length; ++i)
        {
            records.Add(World(1 + i * 2, [Npc(actions[i], 1 + i * 2)]));
            records.Add(World(2 + i * 2, [Npc()]));
        }
        records.AddRange([
            World(12, [Boss(749), Npc(tethered: true)]), Tether(13),
            World(14, [Npc(tethered: true, point: center - Vector3.UnitX * 4)]),
            Effect(15), World(16, [], removed: [20]),
            World(17, [Boss(399)]), World(18, [Boss(399, 9169, 18)]),
            World(19, [Boss(399)]), World(20, [Boss(0)]), World(30, []),
        ]);
        load(ID, records);
        for (var i = 0; i < actions.Length; ++i)
        {
            Seek(1.1 + i * 2);
            Check(dangers() == 1 && previews().Length > 0 && (bool)manager.IsGenericDodgeSuppressed(
                new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)actions[i] }), "MagitekVanguard five ordinary takeovers " + actions[i]);
            Seek(2.1 + i * 2);
            Check(dangers() == 0, "MagitekVanguard ordinary Finish releases");
        }
        Seek(12.1);
        Check(Items(Model(), "VanguardMines").Length == 1 && dangers() == 1,
            "MagitekVanguard HP entry activates turret and cold current tether");
        Seek(14.1);
        Check(Items(Model(), "VanguardMines").Length == 2 && dangers() == 2
            && Lines().Count(l => ((string)Read(l, "Id")!).Contains("/vanguard/mine/line")) == 1,
            "MagitekVanguard duplicate mine predictions and first matching foreground line");
        Seek(15.1);
        Check(Items(Model(), "VanguardMines").Length == 1 && dangers() == 1, "MagitekVanguard Effect removes first original only");
        Seek(16.1);
        Check(Items(Model(), "VanguardMines").Length == 0 && dangers() == 0 && Lines().Length == 0,
            "MagitekVanguard source Destroy removes first remaining mine");
        Seek(18.1);
        Check((int)Read(Model(), "VanguardSelfDetonates")! == 1
            && (uint?)Read(Read(Model(), "VanguardTimeline")!, "StateId") == 12U,
            "MagitekVanguard Start counter reaches terminal state");
        Seek(19.1);
        Check((bool)Read(Model(), "Active")! && (uint?)Read(Read(Model(), "VanguardTimeline")!, "StateId") == 12U,
            "MagitekVanguard Finish preserves terminal source state");
        Seek(20.1);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0, "MagitekVanguard HP0 ends source DeathPhase");
        Seek(14.1);
        Check(Items(Model(), "VanguardMines").Length == 2 && dangers() == 2, "MagitekVanguard inverse Seek restores HP activation and duplicate histories");
        Release();
        Console.WriteLine("PASS native MagitekVanguard actual DLL seven component timeline");
    }
}
