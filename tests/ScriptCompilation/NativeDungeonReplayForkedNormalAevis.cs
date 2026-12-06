using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunForkedNormalAevis(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.crescent.ftmn1twoheadedaevis";
        var center = new Vector3(-900, 0, 700);
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        object Script() => Read(manager.Running[id], "Script")!;
        object Model() => ((IEnumerable)Read(Read(Script(), "region")!, "Encounters")!).Cast<object>()
            .Single(e => (bool)Read(e, "IsForkedNormalAevis")!);
        object Primary(bool dead = false) => Actor(1, 0x4C11, center, targetable: false, dead: dead, subKind: 5, isEnemy: true);
        object Head(bool combat = false) => Actor(2, 0x4C12, center, combat: combat, targetable: combat, subKind: 5, isEnemy: true);
        object Caster(ulong actor, uint action = 0)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, 5, center, .7f, 100, 1));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = 5; }
            return Actor(actor, 0x233C, center, cast: cast, subKind: 5, isEnemy: true);
        }
        object Player(bool statuses)
        {
            var player = JsonSerializer.SerializeToNode(Actor(100, 0, center + Vector3.UnitX * 10))!;
            if (statuses)
                player["Statuses"] = JsonSerializer.SerializeToNode(new[]
                {
                    new { Id = 1209u, SlotIndex = 1, ExpiresAt = Start.AddSeconds(20) },
                    new { Id = 5403u, SlotIndex = 59, ExpiresAt = Start.AddSeconds(10) },
                });
            return player;
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1346, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool HasPreview(string suffix) => previews().Any(p => ((string)Read(p, "Id")!).EndsWith(suffix));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"ForkedNormalAevis routing {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(id), "ForkedNormalAevis default discovery");
        load(id, [Header(1346), World(0, [Primary(), Head(), Actor(3, 0x4C13, center, targetable: false, dead: true),
                Caster(20), Caster(21), Actor(30, 0x4C16, center + Vector3.UnitX * 6), Player(false)], true),
            World(.5, [Head(true)]),
            World(1, [Caster(20, 50697), Caster(21, 48243), Player(true)]),
            World(2, [Caster(20), Caster(21)]), World(9.5, []), World(10.5, [Player(false)]), World(11.2, []),
            World(12, [Primary(dead: true)]), World(14, [])]);
        Seek(.1);
        Check(!(bool)Read(Model(), "Active")! && previews().Count(p => ((string)Read(p, "Id")!).Contains("/aevis/head/")) == 2,
            "ForkedNormalAevis only heads displayed before Pull including dead untargetable head");
        Seek(1.2);
        Check((bool)Read(Model(), "Active")! && dangers() == 3 && HasPreview("bozja/forkednormal/aevis/storm-safe"),
            $"ForkedNormalAevis head Pull validated orb curse navigation with storm immune: dangers={dangers()}");
        Check(HasPreview("TimedCurseKnockback/movement/0/landing")
            && !HasPreview("StormsBreathKnockback/movement/0/landing"),
            "ForkedNormalAevis curse override ignores immunity while storm respects it");
        foreach (var action in new uint[] { 47617,50697,50698,50658,47706,47707,49720,50703,50704,50705,47660,47735,48243 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                "ForkedNormalAevis consumed action takeover " + action);
        Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 47616 }),
            "ForkedNormalAevis visual not claimed as second knockback");
        Seek(2.2);
        Check(dangers() == 2 && !HasPreview("bozja/forkednormal/aevis/storm-safe"),
            "ForkedNormalAevis Finish clears storm but preserves future orb and curse");
        Seek(9.6);
        Check(dangers() == 1, "ForkedNormalAevis orb strict expiry leaves only personal curse");
        Seek(11.3);
        Check(dangers() == 0, "ForkedNormalAevis personal curse StatusLose clears output");
        Seek(12.2);
        Check((bool)Read(Model(), "Completed")! && dangers() == 0 && previews().Length == 0,
            "ForkedNormalAevis primary completion clears even with surviving combat head");
        Seek(1.2);
        Check(dangers() == 3, "ForkedNormalAevis reverse Seek restores orbs statuses and immunity distinction");
        var hints = Read(Script(), "Hints")!;
        Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
            "ForkedNormalAevis replay execution gate");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(dangers() == 0 && previews().Length == 0 && Read(snapshot, "ArenaBoundary") == null,
            "ForkedNormalAevis owner release");
        Console.WriteLine("PASS native ForkedNormalAevis actual DLL thirteen actions head Pull orb snapshot and distinct immunity contracts");
    }
}
