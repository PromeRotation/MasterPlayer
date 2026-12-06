using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMerchantObjects(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        foreach (var puppet in new[] { true, false })
        {
            var id = puppet ? "masterplayer.merchant.stonepuppet" : "masterplayer.merchant.yawningmaw";
            var oid = puppet ? 0x4ABCu : 0x4AB2u;
            var center = puppet ? new Vector3(150.655f, 0, -635.8f) : new Vector3(299.77f, 0, 681.98f);
            var rock = puppet ? new Vector3(129, 0, -638) : new Vector3(295, 0, 692);
            object Boss(bool combat = false, bool dead = false)
                => Actor(1, oid, center, combat: combat, dead: dead, subKind: 5, isEnemy: true,
                    objectIndex: 2, targetId: 100);
            object Helper(bool casting = false)
            {
                var spell = casting ? JsonSerializer.SerializeToNode(Cast(45719, 4, center, .4f, 100, 2)) : null;
                if (spell != null) { spell["IsSpell"] = true; spell["TotalTime"] = 4; }
                return Actor(20, 0x233C, center, cast: spell, subKind: 5, isEnemy: false, objectIndex: 4);
            }
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(1315, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
            string Map(double at, byte index) => JsonSerializer.Serialize(new
            {
                t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
                data = new { Position = (int)index, Param1 = 1, Param2 = 2, Timestamp = Start.AddSeconds(at) },
            });
            string Icon(double at) => JsonSerializer.Serialize(new
            {
                t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
                data = new { SourceId = 100UL, TargetId = 101UL, MarkerId = 315u, Timestamp = Start.AddSeconds(at) },
            });
            string Effect(double at) => JsonSerializer.Serialize(new
            {
                t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = 45721u, MainTargetId = 0UL,
                    GlobalSequence = 1u, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
            });
            object Script() => ReadQuestReplay(manager.Running[id], "Script")!;
            bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id) && (string)manager.ErrorMessage == "",
                    $"MerchantObjects actual routing {id}/{at}: {manager.ErrorMessage}");
            }
            load(id, [Header(1315),
                World(0, [Boss(), Helper(), Actor(30, 0x4ACD, rock, subKind: 5, isEnemy: false),
                    Actor(40, 0x7777, center, subKind: 5, isEnemy: true, objectIndex: 6),
                    Actor(100, 0, center + Vector3.UnitX * 10, targetId: 1),
                    Actor(101, 0, center + Vector3.UnitX * 12)], true),
                World(1, [Boss(true)]),
                puppet ? Icon(2) : World(2, [Helper(true)]),
                World(3, [Helper()]), Effect(4), Map(5, (byte)(puppet ? 0x26 : 0x36)),
                Map(6, 0x29), World(7, [Boss(dead: true)]), World(9, [])]);
            Check((bool)manager.IsScriptEnabled(id), "MerchantObjects actual entry defaults enabled");
            Seek(.1);
            Check(Has("bozja/merchant/primary") && !Has("bozja/merchant/objects/rock"), "MerchantObjects before pull component isolation");
            Seek(1.2);
            Check(Has("bozja/merchant/objects/rock") && (ulong)ReadQuestReplay(Script(), "PlannedTargetId")! == 0
                && (ulong)ReadQuestReplay(Script(), "PlannedClearTargetId")! == 1,
                "MerchantObjects source invincible priority clears real target without hard attack restrictions");
            Seek(2.2);
            var action = (ushort)(puppet ? 45721 : 45719);
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = action }),
                "MerchantObjects consumed action takeover");
            Check(!(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
                "MerchantObjects unconsumed action retains generic recognition");
            if (puppet)
                Check(Has("objects/bait/") && Has("objects/safe/"), "MerchantObjects callback actor safe circles and distinct target background");
            else
                Check(dangers() == 1 && Has("objects/safe/"), "MerchantObjects Inhale pauses navigation while keeping safe display");
            Seek(4.2);
            if (puppet) Check(!Has("objects/bait/") && !Has("objects/safe/"), "MerchantObjects native Effect clears target and FIFO");
            Seek(5.2);
            Check(!Has("objects/rock/") && !Has("objects/safe/"), "MerchantObjects Map removes cached rock despite live world actor");
            Check((ulong)ReadQuestReplay(Script(), "PlannedTargetId")! == (puppet ? 0UL : 1UL),
                "MerchantObjects puppet charge independent of rocks, maw releases when empty");
            Seek(6.2);
            Check((ulong)ReadQuestReplay(Script(), "PlannedTargetId")! == 1
                && (ulong)ReadQuestReplay(Script(), "PlannedClearTargetId")! == 0, "MerchantObjects charge releases exact selection intent");
            Seek(7.2);
            Check(dangers() == 0 && previews().Length == 0, "MerchantObjects death clears outputs");
            Seek(2.2);
            Check(Has("objects/rock/"), "MerchantObjects reverse Seek rebuilds list");
            stop();
            object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null, "MerchantObjects owner releases boundary");
        }
        Console.WriteLine("PASS native MerchantObjects actual DLL both entries takeover cached Map list bait source priority Inhale display reverse Seek owner");
    }
}
