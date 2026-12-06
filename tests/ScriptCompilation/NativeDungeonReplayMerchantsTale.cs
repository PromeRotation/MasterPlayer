using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunMerchantsTale(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        object? Read(object value, string name) => ReadQuestReplay(value, name);
        var cases = new[]
        {
            (Id: "masterplayer.merchant.genie", Oid: 0x4867u, Center: new Vector3(-750, 0, -415),
                Actions: new uint[] { 43353,43354,43345,43349,47042,43346,44261,44265,45586,44254,44255,43343,43344,44771,44821,44344,44252 }),
            (Id: "masterplayer.merchant.rukhkh", Oid: 0x4AD5u, Center: new Vector3(-635, 0, -415),
                Actions: new uint[] { 45748,45752,46836,45749,45750,45959,45755,45761,46957,46958,47234,45762,45764,45763,45758,45759 }),
            (Id: "masterplayer.merchant.dandan", Oid: 0x4ACFu, Center: new Vector3(805, 0, 670),
                Actions: new uint[] { 45615,45589,45600,45602,47398,45610,45605,48044,48045,48046,48047,45616,45607,45608 }),
        };
        foreach (var item in cases)
        {
            var center = item.Center;
            object Script() => Read(manager.Running[item.Id], "Script")!;
            object Model() => ((IEnumerable)Read(Read(Script(), "region")!, "Encounters")!).Cast<object>()
                .Single(e => (uint)Read(Read(e, "Definition")!, "PrimaryOid")! == item.Oid);
            object? Spell(uint action, double at)
            {
                if (action == 0) return null;
                var cast = JsonSerializer.SerializeToNode(Cast(action, 5, center, .7f, 100, at))!;
                cast["IsSpell"] = true;
                cast["TotalTime"] = 5;
                return cast;
            }
            object Primary(bool combat = false, bool dead = false)
                => Actor(1, item.Oid, center, combat: combat, dead: dead, subKind: 5, isEnemy: true);
            object Helper(uint action = 0, double at = 0)
                => Actor(20, 0x233C, center, cast: Spell(action, at), subKind: 5, isEnemy: true);
            string World(double at, IEnumerable<object> actors, bool full = false)
                => Frame(1315, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
            string Event(double at, string kind, object data)
                => JsonSerializer.Serialize(new { t = at, kind, type = "PromeRotation.LogSystem.LogSystem" + kind + "Event", data });
            string Effect(double at, uint action, ulong target) => JsonSerializer.Serialize(new
            {
                t = at, kind = "ActionEffect", type = "MasterPlayer.Scripting.NativeActionEffectEvent",
                data = new { SourceId = 20UL, ActionType = (byte)1, ActionId = action, MainTargetId = target,
                    GlobalSequence = (uint)(at * 100), Targets = Array.Empty<ulong>(), Timestamp = Start.AddSeconds(at) },
            });
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(item.Id)
                    && (string)manager.ErrorMessage == "", $"MerchantsTale routing {item.Id} {at}: {controller.StatusMessage}/{manager.ErrorMessage}");
            }
            var actors = new List<object> { Primary(), Helper(), Actor(100, 0, center + Vector3.UnitX * 10) };
            if (item.Oid == 0x4867)
            {
                actors.Add(Actor(30, 0x4869, center + Vector3.UnitZ * 10, subKind: 5, isEnemy: true));
                actors.Add(Actor(31, 0x486A, center - Vector3.UnitZ * 5, subKind: 5, isEnemy: true));
                actors.Add(Actor(32, 0x1EBF6C, center));
            }
            else if (item.Oid == 0x4AD5)
            {
                actors.Add(Actor(30, 0x4AD6, center, subKind: 5, isEnemy: true));
                actors.Add(Actor(31, 0x4AD9, center, subKind: 5, isEnemy: true));
                actors.Add(Actor(32, 0x4ADA, center + Vector3.UnitX * 5, subKind: 5, isEnemy: true));
            }
            else
            {
                actors.Add(Actor(30, 0x4B96, center, subKind: 5, isEnemy: true));
                actors.Add(Actor(31, 0x4AD1, center, renderFlags: 0, rotation: .4f, subKind: 5, isEnemy: true));
            }
            var lines = new List<string> { Header(1315), World(0, actors, true), World(1, [Primary(true)]) };
            if (item.Oid == 0x4867)
            {
                lines.Add(World(1.1, [Actor(32, 0x1EBF6C, center, eventAnimation: 0x10002)]));
                lines.Add(World(1.2, [Actor(31, 0x486A, center - Vector3.UnitZ * 5,
                    tethers: [new { Id = 86u, TargetId = 1UL }], subKind: 5, isEnemy: true)]));
                lines.Add(World(2, [Actor(30, 0x4869, center + Vector3.UnitZ * 10, cast: Spell(47042, 2),
                    subKind: 5, isEnemy: true)]));
                lines.Add(World(3, [Actor(30, 0x4869, center, subKind: 5, isEnemy: true)]));
                lines.Add(World(4, [Actor(100, 0, center, stackedStatus: 2056)]));
                lines.Add(World(5, [Actor(100, 0, center)]));
            }
            else if (item.Oid == 0x4AD5)
            {
                lines.Add(Event(2, "PlayActionTimeline", new { SourceId = 30UL, TimelineId = (ushort)0x11D1, Timestamp = Start.AddSeconds(2) }));
                lines.Add(Event(2.1, "PlayActionTimeline", new { SourceId = 31UL, TimelineId = (ushort)0x1E46, Timestamp = Start.AddSeconds(2.1) }));
                lines.Add(Effect(2.2, 45959, 30));
                lines.Add(World(3, [Helper(47234, 3)]));
                lines.Add(World(4, [Helper(45749, 4)]));
                lines.Add(World(5, [Helper()]));
            }
            else
            {
                lines.Add(World(2, [Helper(45589, 2)]));
                lines.Add(Event(2.1, "TargetIcon", new { SourceId = 20UL, TargetId = 20UL, MarkerId = 599u, Timestamp = Start.AddSeconds(2.1) }));
                lines.Add(World(3, [Helper()]));
                lines.Add(Effect(4, 45600, 0));
                lines.Add(Effect(5, 45600, 0));
            }
            lines.Add(World(8, [Primary(dead: true)]));
            lines.Add(World(10, []));
            Check((bool)manager.IsScriptEnabled(item.Id), "MerchantsTale default entry discovery " + item.Id);
            load(item.Id, lines);
            Seek(.1);
            Check(previews().Any(p => ((string)Read(p, "Id")!).EndsWith("bozja/merchant/primary")),
                "MerchantsTale before Pull Primary drawing " + item.Id);
            Seek(3.2);
            Check((Vector3)Read(Model(), "Center")! == center, "MerchantsTale actual entry constructor arena " + item.Id);
            foreach (var action in item.Actions)
                Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent
                    { SourceId = 20, ActionId = (ushort)action }), "MerchantsTale consumed action takeover " + action);
            var expected = item.Oid switch { 0x4867 => 2, 0x4AD5 => 3, _ => 7 };
            Check(dangers() == expected, $"MerchantsTale native channels {item.Id}: dangers={dangers()} expected={expected}");
            Seek(5.2);
            var expectedAfter = item.Oid switch { 0x4867 => 0, 0x4AD5 => 2, _ => 5 };
            Check(dangers() == expectedAfter, $"MerchantsTale source event clear contracts {item.Id}: {dangers()} expected={expectedAfter}");
            Seek(8.2);
            Check(dangers() == 0 && previews().Length == 0, "MerchantsTale completion clears all outputs " + item.Id);
            Seek(3.2);
            Check(dangers() == expected, "MerchantsTale reverse Seek reconstructs new channels " + item.Id);
            var hints = Read(Script(), "Hints")!;
            Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")! && (ulong)Read(hints, "target")! == 0,
                "MerchantsTale replay execution gate " + item.Id);
            stop();
            object snapshot = runtime.Manager.BuildSnapshot(runtime.CurrentTime);
            Check(Read(snapshot, "ArenaBoundary") == null, "MerchantsTale owner boundary release " + item.Id);
        }
        Console.WriteLine("PASS native MerchantsTale actual DLL three entries 47 actions constructor arenas Voyage Timeline grow seeds bubbles Icon Effect and Seek");
    }
}
