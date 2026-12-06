using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunInfernalShadow(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.quest.infernalshadow";
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, float total = 5,
            bool combat = false, bool targetable = true, Vector3? point = null, int? hp = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? Vector3.Zero, .4f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            var result = JsonSerializer.SerializeToNode(Actor(actor, oid, Vector3.Zero,
                combat: combat, cast: cast, targetable: targetable, subKind: 5));
            if (hp != null) result!["Hp"] = hp.Value;
            return result!;
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1166, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, uint action) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = (uint)at, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        string Hints() => (string?)ReadQuestReplay(ReadQuestReplay(manager.Running[id], "Script")!, "MechanicHintsText") ?? "";
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"InfernalShadow actual routing {at}: {manager.ErrorMessage}");
        }
        Check((bool)manager.IsScriptEnabled(id), "InfernalShadow default enabled before explicit load");
        load(id, [Header(1166),
            World(0, [Npc(1, 0x3FE4), Npc(20, 0x233C), Npc(21, 0x233C), Npc(22, 0x233C),
                Npc(23, 0x233C), Npc(24, 0x233C), Npc(25, 0x233C), Npc(26, 0x233C),
                Npc(30, 0x3FE5), Npc(31, 0x404F), Npc(32, 0x1EB947, targetable: false),
                Actor(100, 0, new(10, 0, 0))], true),
            World(.5, [Actor(31, 0x404F, new(21, 0, 0), subKind: 5)]),
            World(1, [Npc(1, 0x3FE4, combat: true), Npc(31, 0x404F)]),
            World(2, [Npc(20, 0x233C, 36247, 2)]),
            World(3, [Npc(21, 0x233C, 35084, 3), Npc(22, 0x233C, 35086, 3, 9)]),
            World(4, [Npc(23, 0x233C, 35060, 4, point: new(10, 0, 0)), Npc(24, 0x233C, 35060, 4, point: new(-10, 0, 0))]),
            World(5, [Npc(25, 0x233C, 36257, 5), Npc(26, 0x233C, 36260, 5, 6.1f)]),
            World(6, [Npc(1, 0x3FE4, 35080, 6, combat: true)]),
            World(7, [Npc(20, 0x233C)]), World(8, [Npc(22, 0x233C)]),
            World(9, [Npc(23, 0x233C)]), World(10, [Npc(25, 0x233C)]),
            World(11, [Npc(1, 0x3FE4, combat: true)]), Effect(12, 35082),
            World(13, [Npc(1, 0x3FE4, 35064, 13, combat: true)]),
            World(14, [Npc(32, 0x1EB947)]), World(15, [Npc(32, 0x1EB947, targetable: false)]),
            World(16, [Npc(1, 0x3FE4, 35046, 16, combat: true)]),
            World(17, [Npc(1, 0x3FE4, combat: true)]),
            World(18, [Npc(1, 0x3FE4, 35046, 18, combat: true)]),
            World(19, [Npc(20, 0x233C, 36130, 19)]), World(20, [Npc(20, 0x233C)]),
            World(21, [Npc(1, 0x3FE4, hp: 1)]), World(23, [])]);
        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0, "InfernalShadow pull isolation");
        Check(previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/infernal/enemy/")) == 3,
            "InfernalShadow loaded module draws primary Clive sword before pull");
        Seek(.7);
        Check(previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/infernal/enemy/")) == 2,
            "InfernalShadow outside sword omitted instead of clamped to arena");
        Seek(2.2);
        Check(Aoes() == 1 && dangers() == 1, "InfernalShadow initial concentric circle");
        Check(previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/infernal/enemy/")) == 3,
            "InfernalShadow primary Clive sword markers");
        Seek(5.2);
        Check(Aoes() == 6 && dangers() == 5, "InfernalShadow hidden cleave all charges and Eruption Risky groups");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 36247 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 35903 }),
            "InfernalShadow real consumed actions and unconsumed combo preserved");
        Seek(7.2);
        Check(Aoes() == 6, "InfernalShadow Finish advances concentric rather than removes it");
        Seek(10.2);
        Check(Aoes() == 4 && Hints().Contains("Raidwide"), "InfernalShadow cross caster FIFO and delayed raidwide");
        Seek(12.2);
        Check(!Hints().Contains("Raidwide"), "InfernalShadow raidwide actual Effect clears");
        Seek(13.2);
        Check(Hints().Contains("Prepare to defend Clive!"), "InfernalShadow defend prompt");
        Seek(14.2);
        Check(Has("bozja/infernal/clive/qte") && Hints().Contains("solve a QTE!"), "InfernalShadow interact prompt and safe outline");
        var foreground = previews();
        Check(Array.FindIndex(foreground, p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/infernal/clive/qte"))
            < Array.FindIndex(foreground, p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/infernal/enemy/")),
            "InfernalShadow component outline precedes enemy foreground");
        Seek(15.2);
        Check(!Has("bozja/infernal/clive/qte") && !Hints().Contains("Prepare to defend"), "InfernalShadow targetability Update clears casting");
        Seek(18.2);
        Check(Hints().Contains("Prepare to solve a QTE!"), "InfernalShadow second shroud hint");
        Seek(20.2);
        Check(!Hints().Contains("Prepare to solve a QTE!"), "InfernalShadow howl Finish clears QTE hint");
        Seek(21.2);
        Check(previews().Length == 0 && dangers() == 0, "InfernalShadow HP one completes and releases output");
        Seek(5.2);
        Check(Aoes() == 6 && dangers() == 5, "InfernalShadow reverse Seek rebuilds original queues");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null && dangers() == 0, "InfernalShadow owner releases arena and dangers");
        Console.WriteLine("PASS native InfernalShadow actual DLL entry ring FIFO Eruption Risky delay enemy markers QTE hints Hp1 reverse Seek owner");
    }
}
