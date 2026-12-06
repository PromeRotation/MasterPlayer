using System.Collections;
using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunAd01Pari(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.ad01-pari";
        var center = new Vector3(-760, 0, -805);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100, object[]? tethers = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, tethers: tethers, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1316, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Ad01Pari actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Ad01Pari default enabled before load");
        load(id,
        [
            Header(1316),
            World(0, [Npc(1, 0x4A6D), Npc(20, 0x233C), Npc(30, 0x4A75, point: center + new Vector3(8, 0, 8)),
                Npc(31, 0x4A75, point: center + new Vector3(-8, 0, -8)),
                Actor(100, 0, center + Vector3.UnitX * 10), Actor(101, 0, center - Vector3.UnitX * 10)], true),
            World(1, [Npc(1, 0x4A6D, combat: true)]),
            World(2, [Npc(1, 0x4A6D, 45516, 2, combat: true), Npc(20, 0x233C, 45499, 2, point: center, total: 5f)]),
            World(3, [Npc(1, 0x4A6D, 45427, 3, combat: true), Npc(30, 0x4A75, point: center + new Vector3(8, 0, 8), tethers: [new { Id = 355u, TargetId = 31UL }])]),
            World(3.5, [Npc(30, 0x4A75, point: center + new Vector3(8, 0, 8))]),
            World(6, [Npc(1, 0x4A6D, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/ad01/enemy"), "Ad01Pari pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/aoe/") && dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 45499 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "Ad01Pari consumed BurningGleam suppressed while unconsumed stays generic");
        Seek(3.7);
        Check(Has("bozja/aoe/") && dangers() >= 1, "Ad01Pari FireFlight untether cone published");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Ad01Pari death releases outputs");
        Seek(3.7);
        Check(Has("bozja/aoe/") && dangers() >= 1, "Ad01Pari reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ad01Pari stop cleans owner");
        Console.WriteLine("PASS production Ad01Pari");
    }

    private static void RunAd01Darya(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.ad01-darya";
        var center = new Vector3(375, 0, 530);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1316, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Vfx(double at, uint vfx) => JsonSerializer.Serialize(new
        {
            t = at, kind = "TargetVfx", type = "PromeRotation.LogSystem.LogSystemTargetVfxEvent",
            data = new { SourceId = 1UL, VfxId = vfx, TargetId = 0UL, Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Ad01Darya actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Ad01Darya default enabled before load");
        load(id,
        [
            Header(1316),
            World(0, [Npc(1, 0x4A94), Npc(20, 0x233C), Npc(30, 0x4A95, point: center + new Vector3(8, 0, 0)),
                Actor(100, 0, center + Vector3.UnitX * 10), Actor(101, 0, center - Vector3.UnitX * 10)], true),
            World(1, [Npc(1, 0x4A94, combat: true)]),
            World(2, [Npc(1, 0x4A94, 45773, 2, combat: true, total: 8.5f), Npc(20, 0x233C, 45827, 2, point: center, total: 5f)]),
            Vfx(3, 2741),
            World(4, [Npc(1, 0x4A94, combat: true), Npc(20, 0x233C, 45820, 4, point: center - Vector3.UnitZ * 10, total: 6f)]),
            World(6, [Npc(1, 0x4A94, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/ad01/enemy"), "Ad01Darya pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/aoe/") && dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 45827 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "Ad01Darya consumed SurgingCurrent suppressed while unconsumed stays generic");
        Seek(3.2);
        Check(Has("bozja/aoe/") && dangers() >= 2, "Ad01Darya EchoedSerenade TargetVfx2741 published");
        Seek(4.2);
        Check(Has("bozja/ad01darya/TidalWave/"), "Ad01Darya TidalWave movement preview published");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0, "Ad01Darya death releases outputs");
        Seek(3.2);
        Check(Has("bozja/aoe/") && dangers() >= 2, "Ad01Darya reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "Ad01Darya stop cleans owner");
        Console.WriteLine("PASS production Ad01Darya");
    }

    private static void RunAd01Sword(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.variant.ad01-sword";
        var center = new Vector3(170, 0, -815);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100, object[]? tethers = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, tethers: tethers, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1316, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string EAnim(double at, ulong source, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "EObjAnimation", type = "PromeRotation.LogSystem.LogSystemEObjAnimationEvent",
            data = new { SourceId = source, Param1 = (ushort)(state >> 16), Param2 = (ushort)state, Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        int Goals() => ((IEnumerable)runtime.Manager.BuildSnapshot(runtime.CurrentTime).GoalAreas).Cast<object>().Count();
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Ad01Sword actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Ad01Sword default enabled before load");
        load(id,
        [
            Header(1316),
            World(0, [Npc(1, 0x4B17), Npc(20, 0x233C), Npc(30, 0x1EBF72),
                Npc(32, 0x4B19, point: center + new Vector3(0, 0, 20), rot: -0.003f * (MathF.PI / 180f)),
                Npc(33, 0x4B1E, point: center + new Vector3(0, 0, 5)),
                Actor(100, 0, center + Vector3.UnitX * 10), Actor(101, 0, center - Vector3.UnitX * 10)], true),
            World(1, [Npc(1, 0x4B17, combat: true)]),
            World(2, [Npc(20, 0x233C, 46655, 2, point: center, total: 4f)]),
            EAnim(3, 30, 0x00010002u),
            World(4, [Actor(100, 0, center + Vector3.UnitX * 10, stackedStatus: 4777, statusExpiresAt: Start.AddSeconds(30)),
                Npc(32, 0x4B19, point: center + new Vector3(0, 0, 20), rot: -0.003f * (MathF.PI / 180f), tethers: [new { Id = 371u, TargetId = 33UL }]),
                Npc(33, 0x4B1E, point: center + new Vector3(0, 0, 5), tethers: [new { Id = 371u, TargetId = 100UL }])]),
            World(6, [Npc(1, 0x4B17, dead: true, combat: true)]),
            World(7, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/ad01/enemy"), "Ad01Sword pre-pull isolation");
        Seek(2.2);
        Check(Has("bozja/aoe/") && dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 46655 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 20, ActionId = 6499 }),
            "Ad01Sword consumed LashOfLight suppressed while unconsumed stays generic");
        Seek(3.2);
        Check(dangers() >= 4, "Ad01Sword SteelsbreathReleaseArena 4 edge rects published");
        Seek(4.2);
        Check(Goals() == 1 && Has("bozja/ad01sword/UnyieldingWill/"), "Ad01Sword UnyieldingWill goal and bait published");
        Seek(6.2);
        Check(previews().Length == 0 && dangers() == 0 && Goals() == 0, "Ad01Sword death releases outputs");
        Seek(4.2);
        Check(Goals() == 1 && dangers() >= 4, "Ad01Sword reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0 && Goals() == 0, "Ad01Sword stop cleans owner");
        Console.WriteLine("PASS production Ad01Sword");
    }
}
