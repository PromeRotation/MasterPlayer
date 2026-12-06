using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunFtb1DemonTablet(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.forked.blood.demontablet";
        var center = new Vector3(700f, 0f, 379f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool targetable = true,
            uint stackedStatus = 0, bool dead = false)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, targetable: targetable,
                cast: cast, dead: dead, subKind: 5, isEnemy: true, stackedStatus: stackedStatus);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1252, at, actors, full,
                party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }],
                sourcePlayerId: 100);
        string Effect(double at, ulong src, uint action, ulong mainTarget = 100, ulong[]? targets = null) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = src,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = mainTarget,
                GlobalSequence = (uint)(at * 100),
                Targets = targets ?? (ulong[])[100UL],
                Timestamp = Start.AddSeconds(at),
            },
        });
        string Hints() => (string?)ReadQuestReplay(ReadQuestReplay(manager.Running[id], "Script")!, "MechanicHintsText") ?? "";
        object? Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary");
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Ftb1DemonTablet actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Ftb1DemonTablet default enabled before load");
        var frames = new List<string>
        {
            Header(1252),
            World(0, [Npc(1, 0x470Au, center), Npc(201, 0x233Cu, new(700f, 0f, 360f)),
                Npc(202, 0x233Cu, new(700f, 0f, 398f)), Npc(203, 0x233Cu, center),
                Actor(100, 0, center, classJob: 21), Actor(101, 0, center + new Vector3(2, 0, 2), classJob: 19)], true),
            World(1, [Npc(1, 0x470Au, action: 41734, at: 1, total: 5f, combat: true)]),
            Effect(6, 1, 41903),
            World(6, [Npc(1, 0x470Au, combat: true),
                Npc(201, 0x233Cu, center, action: 41717, at: 6.5, rot: MathF.PI, total: 10.5f),
                Npc(202, 0x233Cu, center, action: 43794, at: 6.5, rot: 0f, total: 10.5f),
                Actor(100, 0, new(700f, 0f, 390f), classJob: 21)]),
            Effect(17, 201, 41717),
            Effect(17, 202, 43794),
            World(17, [Npc(1, 0x470Au, combat: true),
                Npc(201, 0x233Cu, center, action: 41717, at: 17.5, total: 10.5f),
                Npc(202, 0x233Cu, center)]),
            Effect(28, 201, 41717),
            World(28, [Npc(1, 0x470Au, combat: true), Npc(201, 0x233Cu, center, action: 41736, at: 28.5, total: 8.5f, target: 101)]),
            Effect(37, 201, 41736, 101, [101]),
            World(37, [Npc(1, 0x470Au, combat: true),
                Npc(201, 0x233Cu, new(692f, 0f, 360f), action: 41720, at: 37.5, total: 15f),
                Npc(202, 0x233Cu, new(708f, 0f, 398f), action: 41720, at: 37.5, total: 15f),
                Npc(203, 0x233Cu, center, action: 41812, at: 38.0, total: 10.5f)]),
            Effect(48.5, 203, 41812),
            Effect(52.5, 201, 41720),
            Effect(52.5, 202, 41720),
            World(53, [Npc(1, 0x470Au, action: 41729, at: 53, total: 8f, combat: true),
                Npc(201, 0x233Cu, center, action: 41731, at: 53.5, total: 8.8f),
                Npc(202, 0x233Cu, new(708f, 0f, 398f)), Npc(203, 0x233Cu, center)]),
            Effect(62.3, 201, 41731),
            Effect(62.3, 1, 41729),
            World(63, [Npc(1, 0x470Au, action: 41730, at: 63, total: 8f, combat: true),
                Npc(201, 0x233Cu, center), Npc(210, 0x233Cu, center, action: 41731, at: 63.2, total: 8.8f),
                Npc(211, 0x233Cu, center, action: 41731, at: 63.2, total: 8.8f),
                Npc(212, 0x233Cu, center, action: 41731, at: 63.2, total: 8.8f)]),
            Effect(72, 210, 41731),
            Effect(72, 211, 41731),
            Effect(72, 212, 41731),
            Effect(72, 1, 41730),
            World(72.5, [Npc(1, 0x470Au, combat: true), Npc(201, 0x233Cu, center)]),
        };
        for (var i = 0; i < 5; ++i) frames.Add(Effect(75 + i, 201, 41726));
        frames.Add(World(81, [Npc(1, 0x470Au, combat: true), Npc(201, 0x233Cu, center, action: 41812, at: 82, total: 10.5f),
            Npc(202, 0x233Cu, center, action: 41703, at: 82, total: 13f, target: 100),
            Npc(250, 0x1EBD76u, new(705f, 0f, 360f)),
            Actor(100, 0, center, classJob: 21, stackedStatus: 4354u)]));
        frames.Add(Effect(92.5, 201, 41812));
        frames.Add(World(93, [Npc(1, 0x470Au, combat: true),
            Npc(201, 0x233Cu, new(705f, 0f, 360f), action: 41702, at: 93, total: 10.5f),
            Npc(202, 0x233Cu, center, action: 41703, at: 82, total: 13f, target: 100),
            Actor(100, 0, center, classJob: 21)]));
        frames.Add(World(95, [Npc(1, 0x470Au, combat: true),
            Npc(201, 0x233Cu, new(705f, 0f, 360f), action: 41702, at: 93, total: 10.5f),
            Npc(202, 0x233Cu, center)]));
        frames.Add(Effect(95, 202, 41703, 100));
        for (var s = 0; s < 3; ++s)
        {
            var ts = 95.2 + s * 0.6;
            frames.Add(World(ts, [Npc(1, 0x470Au, combat: true),
                Npc(201, 0x233Cu, new(705f, 0f, 360f), action: 41702, at: 93, total: 10.5f),
                Npc(202, 0x233Cu, center, action: 41704, at: ts, total: 0.4f, target: 101)]));
            frames.Add(World(ts + 0.4, [Npc(1, 0x470Au, combat: true),
                Npc(201, 0x233Cu, new(705f, 0f, 360f), action: 41702, at: 93, total: 10.5f),
                Npc(202, 0x233Cu, center)]));
            frames.Add(Effect(ts + 0.4, 202, 41704, 101, [101]));
        }
        frames.Add(World(103.5, [Npc(1, 0x470Au, combat: true), Npc(201, 0x233Cu, center), Npc(202, 0x233Cu, center)]));
        frames.Add(Effect(103.5, 201, 41702));
        for (var r = 0; r < 4; ++r) frames.Add(Effect(104.0 + r * 0.3, 201, 41731));
        for (var l = 0; l < 5; ++l) frames.Add(Effect(107 + l * 0.2, 201, 41726));
        frames.Add(World(109, [Npc(1, 0x470Au, action: 41741, at: 109, total: 1.0f, combat: true)]));
        frames.Add(Effect(110.0, 1, 41741));
        frames.Add(World(110.2, [Npc(1, 0x470Au, combat: true),
            Npc(260, 0x470Cu, new(695f, 0f, 365f), combat: true, stackedStatus: 4355u)]));
        frames.Add(World(112, []));

        load(id, frames);
        Seek(6.6);
        Check(Boundary() != null && dangers() > 0, "Ftb1DemonTablet active boundary & Landing/Ray danger");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 201, ActionId = 41717 }),
            "Ftb1DemonTablet suppresses generic dodge for RayOfIgnorance");
        Seek(110.5);
        var h1 = Hints();
        Check(h1.Contains("Dispel") && h1.Contains("可驱散目标：") && h1.Contains("（仅诊断）"),
            $"Ftb1DemonTablet DarkDefenses hint-only dispel diagnostic; got: {h1}");
        Seek(6.6);
        Check(dangers() > 0, "Ftb1DemonTablet reverse Seek restores active danger");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "Ftb1DemonTablet stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native Ftb1DemonTablet actual DLL entry boundary Ray/Landing DarkDefenses hint-only dispel diagnostic reverse Seek");
    }

    private static void RunFtb2DeadStars(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.forked.blood.deadstars";
        var center = new Vector3(-800f, 0f, 360f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, bool combat = false, bool dead = false)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, cast: cast, dead: dead, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1252, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        object? Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary");
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Ftb2DeadStars actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Ftb2DeadStars default enabled before load");
        load(id,
        [
            Header(1252),
            World(0, [Npc(1, 0x4786u), Npc(2, 0x4788u, new(-790f, 0f, 360f)), Npc(3, 0x4787u, new(-810f, 0f, 360f)),
                Npc(300, 0x1EBDACu, center), Actor(100, 0, center, classJob: 21)], true),
            World(1, [Npc(1, 0x4786u, new(-800f, 0f, 345f), action: 42490, at: 1, total: 6f, combat: true),
                Npc(2, 0x4788u, new(-790f, 0f, 370f), action: 42492, at: 1, total: 6f, combat: true),
                Npc(3, 0x4787u, new(-810f, 0f, 355f), action: 42491, at: 1, total: 6f, combat: true),
                Actor(100, 0, center, tethers: [new { Id = 249u, TargetId = 2UL }], classJob: 21)]),
            World(8.0, [Actor(100, 0, center)], true),
            World(8.2, [Actor(100, 0, center)]),
            World(8.4, [Actor(100, 0, center)]),
        ]);
        Seek(1.5);
        Check(Boundary() != null && dangers() > 0, "Ftb2DeadStars DecisiveBattle active boundary & safe zone nav");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 42490 }),
            "Ftb2DeadStars suppresses generic dodge");
        Seek(8.5);
        Check(dangers() == 0 && previews().Length == 0, "Ftb2DeadStars death releases dangers & previews");
        Seek(1.5);
        Check(dangers() > 0, "Ftb2DeadStars reverse Seek restores active dangers");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "Ftb2DeadStars stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native Ftb2DeadStars actual DLL entry boundary DecisiveBattle tether takeover cleanup");
    }

    private static void RunFtb3MarbleDragon(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.forked.blood.marbledragon";
        var center = new Vector3(-337f, 0f, 157f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool targetable = true,
            uint stackedStatus = 0)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, targetable: targetable,
                cast: cast, subKind: 5, isEnemy: true, stackedStatus: stackedStatus);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1252, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        string Effect(double at, ulong src, uint action, ulong mainTarget = 100) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = src,
                ActionType = (byte)1,
                ActionId = action,
                MainTargetId = mainTarget,
                GlobalSequence = (uint)(at * 100),
                Targets = (ulong[])[mainTarget],
                Timestamp = Start.AddSeconds(at),
            },
        });
        string Hints() => (string?)ReadQuestReplay(ReadQuestReplay(manager.Running[id], "Script")!, "MechanicHintsText") ?? "";
        object? Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary");
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Ftb3MarbleDragon actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Ftb3MarbleDragon default enabled before load");
        var frames = new List<string>
        {
            Header(1252),
            World(0, [Npc(1, 0x3974u), Npc(201, 0x233Cu, center), Npc(202, 0x233Cu, center),
                Actor(100, 0, center, classJob: 21)], true),
            World(1, [Npc(1, 0x3974u, action: 30705, at: 1, total: 5f, combat: true)]),
            Effect(7.9, 201, 40652),
            World(8, [Npc(1, 0x3974u, combat: true), Npc(300, 0x1EBD51u, center),
                Actor(100, 0, new(-337f, 0f, 170f), classJob: 21)]),
            World(9, [Npc(1, 0x3974u, action: 30657, at: 9, total: 4f, combat: true),
                Npc(201, 0x233Cu, center, action: 30694, at: 9.2, rot: 0f, total: 4.8f),
                Npc(202, 0x233Cu, center, action: 30693, at: 9.2, rot: MathF.PI, total: 4.8f)]),
            Effect(14, 201, 30694),
            Effect(14, 202, 30693),
            Effect(14, 1, 30657),
            World(14.0, [Npc(1, 0x3974u, combat: true), Npc(201, 0x233Cu, center), Npc(202, 0x233Cu, center)]),
            Effect(19, 201, 30615),
            World(20, [Npc(1, 0x3974u, combat: true),
                Npc(401, 0x3976u, new(-325f, 0f, 157f)),
                Npc(402, 0x1EBD53u, new(-321f, 0f, 141f)),
                Npc(201, 0x233Cu, new(-319f, 0f, 161f), action: 30180, at: 20, total: 7f),
                Npc(202, 0x233Cu, new(-319f, 0f, 141f), action: 30180, at: 20, total: 7f)]),
            Effect(27.0, 201, 30180),
            Effect(27.0, 202, 30180),
            World(27.0, [Npc(1, 0x3974u, combat: true), Npc(201, 0x233Cu, center), Npc(202, 0x233Cu, center)]),
            World(27.1, [Npc(1, 0x3974u, combat: true),
                Npc(401, 0x3976u, new(-325f, 0f, 156f), rot: 0f),
                Npc(201, 0x233Cu, center, action: 30694, at: 27.1, rot: 0f, total: 4.8f),
                Npc(202, 0x233Cu, center, action: 30693, at: 27.1, rot: MathF.PI, total: 4.8f)]),
            Effect(31.9, 201, 30694),
            Effect(31.9, 202, 30693),
            World(31.9, [Npc(1, 0x3974u, combat: true), Npc(201, 0x233Cu, center), Npc(202, 0x233Cu, center)]),
        };
        for (var i = 0; i < 8; ++i)
        {
            frames.Add(World(32.0 + i * 0.1, [Npc(1, 0x3974u, combat: true), Npc(201, 0x233Cu, new(-353f, 0f, 173f), action: 30210, at: 32.0 + i * 0.1, total: 0.05f)]));
            frames.Add(World(32.05 + i * 0.1, [Npc(1, 0x3974u, combat: true), Npc(201, 0x233Cu, new(-353f, 0f, 173f))]));
        }
        frames.Add(World(33, [Npc(1, 0x3974u, action: 30704, at: 33, total: 0.5f, target: 100, combat: true)]));
        frames.Add(Effect(33.5, 1, 30704, 100));
        frames.Add(Effect(34, 201, 30615));
        frames.Add(World(34.5, [Npc(1, 0x3974u, combat: true), Npc(401, 0x3976u, new(-325f, 0f, 155f))]));
        frames.Add(World(35, [Npc(1, 0x3974u, combat: true),
            Npc(201, 0x233Cu, center, action: 30694, at: 35, rot: 0f, total: 0.4f),
            Npc(202, 0x233Cu, center, action: 30693, at: 35, rot: MathF.PI, total: 0.4f)]));
        frames.Add(Effect(35.4, 201, 30694));
        frames.Add(Effect(35.4, 202, 30693));
        frames.Add(World(35.4, [Npc(1, 0x3974u, combat: true), Npc(201, 0x233Cu, center), Npc(202, 0x233Cu, center)]));
        for (var i = 0; i < 7; ++i)
        {
            frames.Add(World(35.6 + i * 0.1, [Npc(1, 0x3974u, combat: true), Npc(201, 0x233Cu, new(-353f, 0f, 173f), action: 30210, at: 35.6 + i * 0.1, total: 0.05f)]));
            frames.Add(World(35.65 + i * 0.1, [Npc(1, 0x3974u, combat: true), Npc(201, 0x233Cu, new(-353f, 0f, 173f))]));
        }
        frames.Add(World(36.5, [Npc(1, 0x3974u, action: 30704, at: 36.5, total: 0.5f, target: 100, combat: true)]));
        frames.Add(Effect(37, 1, 30704, 100));
        frames.Add(World(37.5, [Npc(1, 0x3974u, combat: true), Npc(410, 0x398Au, new(-330f, 0f, 157f), combat: true, stackedStatus: 2198u)]));
        frames.Add(World(39, []));

        load(id, frames);
        Seek(1.2);
        Check(Boundary() != null && dangers() > 0, "Ftb3MarbleDragon ArenaChange active boundary & donut danger");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 30705 }),
            "Ftb3MarbleDragon suppresses generic dodge");
        Seek(27.5);
        Check(dangers() > 0, "Ftb3MarbleDragon FrigidTwister + DraconiformMotion + ImitationBlizzard active");
        Seek(37.8);
        var h3 = Hints();
        Check(h3.Contains("Dispel") && h3.Contains("可驱散目标：") && h3.Contains("（仅诊断）"),
            $"Ftb3MarbleDragon VulnerabilityDown hint-only dispel diagnostic; got: {h3}");
        Seek(1.2);
        Check(dangers() > 0, "Ftb3MarbleDragon reverse Seek rebuilds ArenaChange");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "Ftb3MarbleDragon stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native Ftb3MarbleDragon actual DLL entry boundary ArenaChange Blizzard VulnerabilityDown hint-only dispel reverse Seek");
    }
}
