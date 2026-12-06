using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMerchantSword(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.merchant.sword";
        var center = new Vector3(170, 0, -815);
        object Primary(bool combat = false, bool dead = false)
            => Actor(1, 0x4B12, center, combat: combat, dead: dead, subKind: 5, isEnemy: true);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233C, center, cast: action == 0 ? null : Cast(action, 5, center, .4f, 100, at), subKind: 5, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1315, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, uint action, ulong source) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = source, ActionType = (byte)1, ActionId = action, MainTargetId = 0UL,
                GlobalSequence = 1u, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        load(id, [Header(1315), World(0, [Primary(), Helper(), Actor(100, 0, center + Vector3.UnitX * 10)], true),
            World(1, [Primary(true)]), World(2, [Helper(46625, 2)]), Effect(3, 46625, 20),
            Effect(4, 46628, 20), World(5, [Helper(46644, 5)]), World(6, [Helper()]),
            World(7, [Helper(46614, 7)]), World(8, [Primary(dead: true)]), World(10, [])]);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "MerchantSword actual routed replay " + at);
        }
        Check((bool)manager.IsScriptEnabled(id), "MerchantSword default enabled actual entry");
        Seek(.1);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).EndsWith("bozja/merchant/primary")), "MerchantSword before pull primary preview");
        Seek(2.2);
        Check(dangers() == 1, "MerchantSword confluence first cohort");
        foreach (var action in new uint[] { 46614,47571,46619,46620,46622,46625,46626,46627,46628,46623,46624,47994,
            46630,46631,46632,46638,46644,46635,46636,46643,46645,46633,46639,46640,46641,46615 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                "MerchantSword consumed action takeover " + action);
        Seek(3.2);
        Check(dangers() == 1, "MerchantSword effect promotes second cohort");
        Seek(4.2);
        Check(dangers() == 0, "MerchantSword effects clear cohort");
        Seek(5.2);
        Check(dangers() >= 3 && previews().Length >= 2, "MerchantSword actual magnet floor and complement geometry");
        Seek(6.2);
        Check(dangers() == 0, "MerchantSword watched Finish clears magnet floor");
        Seek(8.2);
        Check(dangers() == 0 && previews().Length == 0, "MerchantSword death clears owner outputs");
        Seek(2.2);
        Check(dangers() == 1, "MerchantSword reverse Seek reconstructs queue");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null, "MerchantSword owner releases boundary");
        Console.WriteLine("PASS native MerchantSword actual DLL default entry actions FIFO floor complement Finish death reverse Seek owner");
    }
}
