using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunArkAngels(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.ark-angels";
        var center = new Vector3(865, 0, -820);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100, object[]? tethers = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true, tethers: tethers);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1248, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Map(double at, byte index, uint state) => JsonSerializer.Serialize(new
        {
            t = at, kind = "MapEffect", type = "PromeRotation.LogSystem.LogSystemMapEffectEvent",
            data = new { Position = index, Param1 = (ushort)state, Param2 = (ushort)(state >> 16), Timestamp = Start.AddSeconds(at) },
        });
        string Tether(double at, ulong source, uint tid, ulong target) => JsonSerializer.Serialize(new
        {
            t = at, kind = "Tether", type = "PromeRotation.LogSystem.LogSystemTetherEvent",
            data = new { SourceId = source, TargetId = target, TetherId = tid, Timestamp = Start.AddSeconds(at) },
        });
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"ArkAngels actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "ArkAngels default enabled before load");
        load(id,
        [
            Header(1248),
            World(0, [Npc(1, 0x4685), Npc(21, 0x4681, point: center + new Vector3(4, 0, 0)), Npc(26, 0x4687, point: center + new Vector3(12, 0, 0)),
                Actor(100, 0, new(865, 0, -815)), Actor(101, 0, new(860, 0, -820))], true),
            World(1, [Npc(1, 0x4685, combat: true)]),
            World(2, [Npc(1, 0x4685, 41078, 2, combat: true, point: center, total: 5f)]),
            Map(3, 0x00, 0x00020001u),
            World(4, [Npc(26, 0x4687, point: center + new Vector3(12, 0, 0), tethers: [new { Id = 293u, TargetId = 100UL }])]),
            Tether(4.05, 26, 293u, 100),
            World(5, [Npc(1, 0x4685, 41069, 5, combat: true, point: center, total: 5f)]),
            World(7, [Npc(1, 0x4685, dead: true, combat: true), Npc(21, 0x4681, point: center + new Vector3(4, 0, 0), dead: true),
                Npc(26, 0x4687, point: center + new Vector3(12, 0, 0), dead: true)]),
            World(8, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/ark/enemy/"), "ArkAngels pre-pull isolation");
        Seek(2.2);
        Check(dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 41078 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "ArkAngels consumed ArenaChange suppressed while unconsumed stays generic");
        Seek(3.2);
        Check(!(bool)Boundary().Contains(new Vector3(895, 0, -820), 0f)
            && (bool)Boundary().Contains(center, 0f),
            "ArkAngels DefaultArena 25f shrink bounds");
        Seek(4.2);
        Check(Has("bozja/ark/utsu/") && dangers() >= 1, "ArkAngels Utsusemi kite zone published");
        Seek(5.2);
        Check(Has("bozja/ark/movement/") && dangers() >= 1, "ArkAngels SpiralFinish knockback published");
        Seek(7.2);
        Check(previews().Length == 0 && dangers() == 0, "ArkAngels death releases outputs");
        Seek(5.2);
        Check(Has("bozja/ark/movement/") && !(bool)Boundary().Contains(new Vector3(895, 0, -820), 0f),
            "ArkAngels reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "ArkAngels stop cleans owner");
        Console.WriteLine("PASS production ArkAngels");
    }

    private static void RunShadowLord(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.alliance.shadow-lord";
        var center = new Vector3(150, 0, 800);
        var kbPos = new Vector3(166.251f, 0f, 800f);
        var kbRot = -45f * (MathF.PI / 180f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, bool dead = false,
            Vector3? point = null, float rot = 0f, float total = 5, ulong target = 100, object[]? tethers = null)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, dead: dead, cast: cast, subKind: 5, isEnemy: true, tethers: tethers);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1248, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        int Aoes() => previews().Count(p => ((string)ReadQuestReplay(p, "Id")!).Contains("bozja/aoe/"));
        bool Has(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"ShadowLord actual routing {at}: {manager.ErrorMessage}");
        }
        dynamic Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;

        Check((bool)manager.IsScriptEnabled(id), "ShadowLord default enabled before load");
        load(id,
        [
            Header(1248),
            World(0, [Npc(1, 0x4657), Npc(21, 0x233C), Npc(22, 0x4659, point: kbPos, rot: kbRot),
                Actor(100, 0, new(150, 0, 805)), Actor(101, 0, new(145, 0, 800))], true),
            World(1, [Npc(1, 0x4657, combat: true)]),
            World(2, [Npc(1, 0x4657, 40778, 2, combat: true, point: center, total: 5f)]),
            World(3, [Npc(1, 0x4657, combat: true), Npc(21, 0x233C, 40792, 3, combat: true, point: new(135, 0, 800), total: 8f)]),
            World(5, [Npc(22, 0x4659, 41532, 5, combat: true, point: kbPos, rot: kbRot, total: 5f)]),
            World(7, [Npc(1, 0x4657, dead: true, combat: true)]),
            World(8, []),
        ]);

        Seek(.1);
        Check(Aoes() == 0 && dangers() == 0 && Has("bozja/shadowlord/enemy"), "ShadowLord pre-pull isolation");
        Seek(2.2);
        Check(dangers() >= 1
            && (bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 40778 })
            && !(bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 6499 }),
            "ShadowLord consumed CthonicFury suppressed while unconsumed stays generic");
        Seek(3.2);
        Check(!(bool)Boundary().Contains(new Vector3(135, 0, 785), 0f)
            && (bool)Boundary().Contains(kbPos, 0f)
            && Has("bozja/shadowlord/tower/") && dangers() >= 1,
            "ShadowLord ComplexBounds cut corners and DamningStrikes tower published");
        Seek(5.2);
        Check(Has("bozja/shadowlord/movement/") && dangers() >= 1, "ShadowLord DarkNebula knockback published");
        Seek(7.2);
        Check(previews().Length == 0 && dangers() == 0, "ShadowLord death releases outputs");
        Seek(5.2);
        Check(Has("bozja/shadowlord/movement/") && !(bool)Boundary().Contains(new Vector3(135, 0, 785), 0f),
            "ShadowLord reverse seek reconstructs");
        stop();
        Check(previews().Length == 0 && dangers() == 0, "ShadowLord stop cleans owner");
        Console.WriteLine("PASS production ShadowLord");
    }
}
