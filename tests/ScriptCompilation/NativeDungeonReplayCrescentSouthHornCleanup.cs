using System.Collections;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunCE115CursedConcern(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.ce.ce115cursedconcern";
        var center = new Vector3(72f, 0f, -545f);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = false, Vector3? point = null,
            float rot = 0f, float total = 5f, bool targetable = true, object[]? tethers = null, uint stackedStatus = 0, ushort param = 0)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, rot, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, rotation: rot, combat: combat, targetable: targetable,
                cast: cast, subKind: 5, isEnemy: true, tethers: tethers, stackedStatus: stackedStatus, statusParam: param);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1252, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        bool HasPreview(string key) => previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains(key));
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"CE115 routing at {at}: {manager.ErrorMessage}");
        }
        int Goals() => ((IEnumerable)ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "GoalAreas")!).Cast<object>().Count();

        Check((bool)manager.IsScriptEnabled(id), "CE115 host script default enabled");
        load(id,
        [
            Header(1252),
            World(0,
            [
                Npc(1, 0x46E7, combat: true),
                Npc(201, 0x46E9, point: center + new Vector3(-12, 0, 0), targetable: false),
                Npc(202, 0x46E8, point: center + new Vector3(12, 0, 0), targetable: false),
                Npc(203, 0x46EA, point: center + new Vector3(0, 0, 12), targetable: false),
                Npc(302, 0x1EBD3F, point: center + new Vector3(4, 0, -4), targetable: true),
                Actor(100, 0, center + new Vector3(0, 0, 5)),
            ], true),
            World(1,
            [
                Npc(1, 0x46E7, action: 41515, at: 1, combat: true, total: 20f),
                Actor(100, 0, center + new Vector3(0, 0, 5), tethers: [new { Id = 329u, TargetId = 201UL }], stackedStatus: 4344u),
            ]),
            World(2, [Npc(1, 0x46E7, combat: true), Actor(100, 0, center + new Vector3(0, 0, 5), tethers: [], stackedStatus: 4376u, statusParam: 0x2A)]),
            World(3, [Npc(1, 0x46E7, combat: false), Actor(100, 0, center + new Vector3(0, 0, 5))]),
        ]);

        Seek(0);
        Seek(1);
        Check(HasPreview("bozja/crescent/coin/") && Goals() > 0 && HasPreview("BuyersRemorseForcedMarch/movement"),
            "CE115 replay emits coin object preview, goal zone, and ForcedMarch movement preview.");
        Seek(2);
        Check(!HasPreview("bozja/crescent/coin/") && Goals() == 0, "CE115 replay clears coin goal once Transporting >= required.");
        stop();
        Check(dangers() == 0 && Goals() == 0 && previews().Length == 0
            && ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
            "CE115 stop releases all SafeZone and preview output.");
    }

    private static void RunFTB0SanguineRecluse(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.forked.blood.sanguinerecluse";
        var p1 = new Vector3(10, 0, 10);
        var p2 = new Vector3(25, 0, 18);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = true, Vector3? point = null, float total = 5f)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? p1, 0.8f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? p1, combat: combat, cast: cast, subKind: 5, isEnemy: true);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(1252, at, actors, full, party: [new { Slot = 0, EntityId = 100UL }], sourcePlayerId: 100);
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"FTB0SanguineRecluse routing at {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "FTB0SanguineRecluse host script default enabled");
        load(id,
        [
            Header(1252),
            World(0, [Npc(1, 0x482E), Actor(100, 0, p1, classJob: 24)], true),
            World(1, [Npc(1, 0x482E, action: 43264, at: 1, point: p1, total: 5f), Actor(100, 0, p2, classJob: 24, stackedStatus: 3364u)]),
            World(2, [Npc(1, 0x482E, combat: false), Actor(100, 0, p2, classJob: 24)]),
        ]);

        Seek(1);
        dynamic boundary = ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary")!;
        Check(boundary != null && (Vector3)boundary.Position == p2 with { Y = 0 } && Math.Abs((float)boundary.Radius - 30f) < 0.01f,
            "FTB0SanguineRecluse boundary follows player center with R30.");
        object script = ReadQuestReplay(manager.Running[id], "Script")!;
        string hintText = (string)ReadQuestReplay(script, "MechanicHintsText")!;
        Check(hintText.Contains("Cleanse yourself! (Doom)."), $"FTB0SanguineRecluse emits hint-only Doom text; got {hintText}");
        Seek(2);
        Check(dangers() == 0, "FTB0SanguineRecluse !InCombat resets active dangers.");
        stop();
        Check(dangers() == 0 && previews().Length == 0
            && ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
            "FTB0SanguineRecluse stop releases all output.");
    }

    private static void RunFatalAllure(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.fate.fatalallure";
        var center = new Vector3(120, 0, -240);
        object Npc(ulong actor, uint oid, uint action = 0, double at = 0, bool combat = true, Vector3? point = null, float total = 5f)
        {
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, point ?? center, 0.4f, 100, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, point ?? center, combat: combat, cast: cast, subKind: 5, isEnemy: true, objectIndex: (ushort)(actor == 30 ? 2 : 0));
        }
        string World(double at, IEnumerable<object> actors, bool full = false) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "WorldFrame",
            data = new
            {
                Full = full,
                Territory = 1252,
                LocalPlayerId = 100,
                SourcePlayerId = 100,
                AllowedFateId = 1971,
                ActiveFate = new { Id = 1971, Center = Pose(center), Radius = 40 },
                Actors = actors.ToArray(),
                Party = new[] { new { Slot = 0, EntityId = 100UL } },
            },
        });
        string Effect(double at, uint action, uint seq, params ulong[] rawFirstSlot) => JsonSerializer.Serialize(new
        {
            t = at,
            kind = "ActionEffect",
            type = "MasterPlayer.Scripting.NativeActionEffectEvent",
            data = new
            {
                SourceId = 1UL,
                ActionType = 1,
                ActionId = action,
                GlobalSequence = seq,
                TargetIndex = 0,
                MainTargetId = 100UL,
                Targets = new[] { 100UL },
                RawEffects = new[] { rawFirstSlot.Length == 8 ? rawFirstSlot : new ulong[8] },
            },
        });
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"FatalAllure routing at {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "FatalAllure host script default enabled");
        var rawSeduced = 14UL | (991UL << 48);
        load(id,
        [
            Header(1252),
            World(0, [Npc(1, 0x47DF), Npc(30, 0x47E0, point: center + new Vector3(3, 0, 0)), Actor(100, 0, center + new Vector3(5, 0, 0))], true),
            World(1, [Npc(1, 0x47DF, action: 43048, at: 1, total: 5f)]),
            World(6.2, [Npc(1, 0x47DF)]),
            Effect(6.25, 43048u, 101u, rawSeduced, 0, 0, 0, 0, 0, 0, 0),
            Effect(6.4, 43049u, 102u),
            World(6.5, [Npc(1, 0x47DF), new { Id = 100UL, Oid = 0u, Kind = 1, Position = Pose(center + new Vector3(5, 0, 0)), Hp = 1000, MaxHp = 1000, Targetable = true, Statuses = new[] { new { Id = 991u, Param = (ushort)0x19, SourceId = 1UL, ExpiresAt = Start.AddSeconds(12) } }, Tethers = Array.Empty<object>() }]),
        ]);

        Seek(6.45);
        Check(previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("crescent/aoe/")),
            "FatalAllure retains DarkMistVoidFireIII while Seduced pending status exists.");
        Seek(6.55);
        Check(!previews().Any(p => ((string)ReadQuestReplay(p, "Id")!).Contains("crescent/aoe/")),
            "FatalAllure clears DarkMistVoidFireIII once Seduced confirms.");
        stop();
        Check(dangers() == 0 && previews().Length == 0
            && ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary") == null,
            "FatalAllure stop releases all output.");
    }
}
