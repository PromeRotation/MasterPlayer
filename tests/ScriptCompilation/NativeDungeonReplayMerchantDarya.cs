using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMerchantDarya(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.merchant.darya";
        var center = new Vector3(375, 0, 530);
        object Primary(bool combat = false, bool dead = false)
            => Actor(1, 0x4A8F, center, combat: combat, dead: dead, subKind: 5, isEnemy: true);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233C, center, cast: action == 0 ? null : Cast(action, 5, center, .4f, 100, at), subKind: 5, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1315, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Vfx(double at, uint vfx) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetVfx", type = "PromeRotation.LogSystem.LogSystemTargetVfxEvent",
            data = new { SourceId = 1UL, VfxId = vfx, Timestamp = Start.AddSeconds(at) },
        });
        var initial = new object[] { Primary(), Helper(), Actor(100, 0, center + Vector3.UnitX * 10),
            Actor(30, 0x4A90, center + Vector3.UnitX * 8, subKind: 5, isEnemy: true),
            Actor(31, 0x4A90, center - Vector3.UnitX * 8, subKind: 5, isEnemy: true),
            Actor(32, 0x4A91, center + Vector3.UnitZ * 8, subKind: 5, isEnemy: true) };
        load(id, [Header(1315), World(0, initial, true), World(1, [Primary(true)]), World(2, [Helper(45772, 2)]),
            Vfx(3, 2741), Vfx(4, 2742), World(5, [Helper(45774, 5)]), World(6, [Helper()]),
            World(7, [Helper(45775, 7)]), World(8, [Helper()]), World(9, [Primary(dead: true)]), World(11, [])]);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "MerchantDarya actual routed replay " + at);
        }
        Check((bool)manager.IsScriptEnabled(id), "MerchantDarya default enabled actual entry");
        Seek(.1);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).EndsWith("bozja/merchant/primary")),
            "MerchantDarya before pull primary preview");
        Seek(3.2);
        Check(dangers() == 2, "MerchantDarya TargetVfx2741 creates actual first cohort");
        foreach (var action in new uint[] { 45803,45772,45773,45774,45775,47052,45777,45779,45800,45787,
            45794,45795,45797,45798,45789,45790,45802,45786,45784 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                "MerchantDarya consumed action takeover " + action);
        Seek(4.2);
        Check(dangers() == 2, "MerchantDarya second VFX cohort remains hidden");
        Seek(6.2);
        Check(dangers() == 1, "MerchantDarya Watersong Finish consumes one first cohort actor");
        Seek(8.2);
        Check(dangers() == 1, "MerchantDarya FIFO promotes second class cohort");
        Seek(9.2);
        Check(dangers() == 0 && previews().Length == 0, "MerchantDarya death clears outputs");
        Seek(3.2);
        Check(dangers() == 2, "MerchantDarya reverse Seek reconstructs VFX state");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null, "MerchantDarya owner releases boundary");
        load(id, [Header(1315), World(0, [Primary(true), Helper(), Actor(100, 0, center + Vector3.UnitX * 10)], true),
            World(1, [Helper(45786, 1)]), World(2, [Helper()]), World(4, [])]);
        Seek(1.2);
        Check(dangers() == 1, "MerchantDarya actual fixed direction boolean danger geometry");
        Seek(2.2);
        Check(dangers() == 0, "MerchantDarya actual wave Finish releases navigation");
        stop();
        Console.WriteLine("PASS native MerchantDarya actual DLL entry 19 actions two VFX classes hidden promotion wave geometry Finish death reverse Seek owner");
    }
}
