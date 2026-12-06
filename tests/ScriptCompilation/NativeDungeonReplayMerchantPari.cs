using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMerchantPari(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.merchant.pari";
        var center = new Vector3(-760, 0, -805);
        object Primary(bool combat = false, bool dead = false)
            => Actor(1, 0x4A68, center, combat: combat, dead: dead, subKind: 5, isEnemy: true);
        object Helper(uint action = 0, double at = 0)
            => Actor(20, 0x233C, center, cast: action == 0 ? null : Cast(action, 5, center, 0, 100, at),
                subKind: 5, isEnemy: true);
        object Carpet(bool tethered)
            => Actor(30, 0x4A75, center, tethers: tethered ? [new { Id = 355u, TargetId = 31UL }] : Array.Empty<object>(),
                subKind: 5, isEnemy: true);
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1315, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Icon(double at, uint icon) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetIcon", type = "PromeRotation.LogSystem.LogSystemTargetIconEvent",
            data = new { SourceId = 20UL, TargetId = 20UL, MarkerId = icon, Timestamp = Start.AddSeconds(at) },
        });
        string Effect(double at) => JsonSerializer.Serialize(new
        {
            t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = 45455u, MainTargetId = 0UL,
                GlobalSequence = 1u, Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
        });
        var lines = new[]
        {
            Header(1315),
            World(0, [Primary(), Helper(), Carpet(false), Actor(31, 0x4A75, center + Vector3.UnitZ * 10, subKind: 5, isEnemy: true),
                Actor(100, 0, center + Vector3.UnitX * 10)], true),
            World(1, [Primary(true)]),
            World(2, [Carpet(true)]),
            World(3, [Carpet(false)]),
            Icon(4, 624),
            Effect(5),
            World(6, [Helper(45446, 6)]),
            World(7, [Helper()]),
            World(8, [Primary(dead: true)]),
            World(10, []),
        };
        Check((bool)manager.IsScriptEnabled(id), "MerchantPari actual default entry discovered");
        load(id, lines);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", "MerchantPari actual routed replay " + at);
        }
        Seek(.1);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).EndsWith("bozja/merchant/primary")),
            "MerchantPari constructor preview");
        Seek(3.2);
        Check(dangers() == 1, "MerchantPari actual Untether registers locked carpet");
        foreach (var action in new uint[] { 45515,45424,45446,45919,45460,45918,45459,45455,45456,45457,45458,
            45498,46809,45513,45514,45510,45512,46755,45509,45502,45504,45506,45547,45480,45486,45489 })
            Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = (ushort)action }),
                "MerchantPari consumed action takeover " + action);
        Seek(4.2);
        Check(dangers() == 3, "MerchantPari Icon cone plus independent center donut");
        Seek(5.2);
        Check(dangers() == 1, "MerchantPari Effect only wheel consumes");
        Seek(7.2);
        Check(dangers() == 0, "MerchantPari SunCirclet Finish clears carpet");
        Seek(8.2);
        Check(dangers() == 0 && previews().Length == 0, "MerchantPari death clears outputs");
        Seek(4.2);
        Check(dangers() == 3, "MerchantPari reverse Seek rebuilds both event channels");
        stop();
        object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        Check(ReadQuestReplay(snapshot, "ArenaBoundary") == null, "MerchantPari owner releases boundary");
        Console.WriteLine("PASS native MerchantPari actual DLL entry 26 actions Untether Icon Effect Finish death reverse Seek owner");
    }
}
