using System.Numerics;
using System.Text.Json;
using PromeRotation.LogSystem;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunFtb4Magitaur(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.forked.blood.magitaur";
        var center = new Vector3(700f, 0f, -673f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool targetable = true,
            uint stackedStatus = 0, bool dead = false, Vector3? castPos = null)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, castPos ?? p, rot, target, at));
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
        object? Boundary() => ReadQuestReplay((object)runtime.Manager.BuildSnapshot(runtime.CurrentTime), "ArenaBoundary");
        void Seek(double at)
        {
            controller.Seek(at);
            Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                && (string)manager.ErrorMessage == "", $"Ftb4Magitaur actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Ftb4Magitaur default enabled before load");
        var frames = new List<string>
        {
            Header(1252),
            World(0, [Npc(1, 0x46E3u, center),
                Npc(201, 0x46E4u, new(685f, 0f, -688f)),
                Npc(300, 0x46E6u, new(700f, 0f, -650f)),
                Actor(100, 0, new(700f, 0f, -663f), classJob: 21),
                Actor(101, 0, new(685f, 0f, -673f), classJob: 24)], true),
            World(1, [Npc(1, 0x46E3u, combat: true),
                Npc(201, 0x46E4u, new(685f, 0f, -688f), action: 39911, at: 1, total: 5f)]),
            World(6.1, [Npc(1, 0x46E3u, combat: true),
                Npc(201, 0x46E4u, new(685f, 0f, -688f))]),
            World(7.0, [Npc(1, 0x46E3u, action: 41537, at: 7.0, total: 5f, combat: true),
                Npc(201, 0x46E4u, new(685f, 0f, -688f))]),
        };
        frames.Add(World(12.0, [Npc(1, 0x46E3u, combat: true),
            Npc(201, 0x46E4u, new(685f, 0f, -688f))]));
        for (var w = 0; w < 3; ++w)
        {
            var wt = 12.1 + w * 3.5;
            for (var k = 0; k < 6; ++k)
                frames.Add(Effect(wt + k * 0.05, 201, 41540, 100));
        }
        frames.Add(World(21.5, [Npc(1, 0x46E3u, combat: true),
            Npc(300, 0x46E6u, new(674f, 0f, -688f))]));
        frames.Add(World(22.0, [Npc(1, 0x46E3u, combat: true),
            Npc(300, 0x46E6u, new(674f, 0f, -688f), action: 41569, at: 22.0, total: 5f, rot: 0f, castPos: center)]));
        frames.Add(Effect(27.0, 300, 41569));
        frames.Add(World(28.0, []));

        load(id, frames);
        Seek(2.0);
        Check(Boundary() != null, "Ftb4Magitaur active Clipper ArenaBoundary");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 1, ActionId = 41572 }),
            "Ftb4Magitaur suppresses generic dodge for UnsealedAura");
        Seek(8.0);
        Check(dangers() > 0, "Ftb4Magitaur Unseal baited tankbuster dangers active");
        Seek(23.0);
        Check(dangers() > 0, "Ftb4Magitaur AssassinsDagger danger active");
        Seek(8.0);
        Check(dangers() > 0, "Ftb4Magitaur reverse Seek restores Unseal danger");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "Ftb4Magitaur stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native Ftb4Magitaur actual DLL entry boundary Unseal AssassinsDagger generic dodge suppression reverse Seek");
    }

    private static void RunBa4ProtoOzma(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic runtime = runtimeObject;
        dynamic controller = controllerObject;
        const string id = "masterplayer.foray.baldesion.protoozma";
        var center = new Vector3(-17.043f, 0f, 34.834f);

        object Npc(ulong actor, uint oid, Vector3? pos = null, uint action = 0, double at = 0,
            float rot = 0f, float total = 5f, ulong target = 100, bool combat = false, bool targetable = true,
            uint stackedStatus = 0, bool dead = false, Vector3? castPos = null)
        {
            var p = pos ?? center;
            var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, total, castPos ?? p, rot, target, at));
            if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = total; }
            return Actor(actor, oid, p, rotation: rot, combat: combat, targetable: targetable,
                cast: cast, dead: dead, subKind: 5, isEnemy: true, stackedStatus: stackedStatus);
        }
        string World(double at, IEnumerable<object> actors, bool full = false)
            => Frame(827, at, actors, full,
                party:
                [
                    new { Slot = 0, EntityId = 100UL },
                    new { Slot = 1, EntityId = 101UL },
                    new { Slot = 2, EntityId = 102UL },
                ],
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
                && (string)manager.ErrorMessage == "", $"Ba4ProtoOzma actual routing {at}: {manager.ErrorMessage}");
        }

        Check((bool)manager.IsScriptEnabled(id), "Ba4ProtoOzma default enabled before load");
        var frames = new List<string>
        {
            Header(827),
            World(0, [Npc(1, 0x25E8u, center),
                Npc(201, 0x2629u, new(-17.043f, 0f, 52f)),
                Npc(203, 0x25EBu, new(-15f, 0f, 50f)),
                Npc(204, 0x1EA1A1u, new(-17.043f, 0f, 52f)),
                Actor(100, 0, new(-17.043f, 0f, 52f), classJob: 21),
                Actor(101, 0, new(-36f, 0f, 18f), classJob: 24),
                Actor(102, 0, new(4f, 0f, 18f), classJob: 31)], true),
            World(1, [Npc(1, 0x25E8u, center, combat: true)]),
            Effect(1.5, 1, 14258),
            World(2.0, [Npc(1, 0x25E8u, center, combat: true)]),
            Effect(5.0, 1, 14239),
            World(5.5, [Npc(1, 0x25E8u, center, combat: true),
                Npc(204, 0x1EA1A1u, new(-17.043f, 0f, 52f))]),
            Effect(7.0, 1, 14237),
            World(12.0, [Npc(1, 0x25E8u, center, combat: true),
                Npc(203, 0x25EBu, new(-15f, 0f, 50f), action: 14256, at: 12.0, total: 4f),
                Actor(100, 0, new(-17.043f, 0f, 52f), classJob: 21, targetId: 1,
                    stackedStatus: 1072, statusExpiresAt: Start.AddSeconds(15.0))]),
            World(16.0, []),
        };

        load(id, frames);
        Seek(2.0);
        Check(Boundary() != null && dangers() > 0, "Ba4ProtoOzma Clipper ArenaBoundary & TransitionAttacks Star danger active");
        Check((bool)manager.IsGenericDodgeSuppressed(new LogSystemCastStartEvent { SourceId = 203, ActionId = 14256 }),
            "Ba4ProtoOzma suppresses generic dodge for MeteorImpact");
        Seek(13.0);
        Check(dangers() > 0, "Ba4ProtoOzma MeteorImpact danger active");
        var hints = Hints();
        Check(hints.Contains("Stop everything!"), $"Ba4ProtoOzma AccelerationBomb Stop everything hint; got: {hints}");
        Seek(2.0);
        Check(dangers() > 0, "Ba4ProtoOzma reverse Seek restores TransitionAttacks danger");
        stop();
        Check(Boundary() == null && dangers() == 0 && previews().Length == 0,
            "Ba4ProtoOzma stop releases boundary, dangers, and previews");
        Console.WriteLine("PASS native Ba4ProtoOzma actual DLL entry boundary TransitionAttacks MeteorImpact AccelerationBomb hint generic dodge suppression reverse Seek");
    }
}
