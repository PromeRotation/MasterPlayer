using System.Numerics;
using System.Reflection;
using BossMod;
using BossMod.Components;
using MasterPlayer.MechanicHost;
using MasterPlayer.MechanicRuntime;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.Fates;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;

internal static class CrescentFateFatalAllureRegression
{
    private static readonly DateTime START = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);
    private static Lumina.GameData? oracleData;

    internal static void Run(Action<string, Action> run)
    {
        run("Crescent FATE FatalAllure DarkMistVoidFireIII PendingStatuses AOEs and TargetPriority", FatalAllureParity);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void FatalAllureParity()
    {
        if (!MechanicRuntimeEnvironment.IsInitialized)
        {
            var sqpack = Environment.GetEnvironmentVariable("FFXIV_SQPACK");
            Check(Directory.Exists(sqpack), "FatalAllure oracle needs FFXIV_SQPACK.");
            oracleData = new(sqpack!, new Lumina.LuminaOptions { DefaultExcelLanguage = Lumina.Data.Language.ChineseSimplified });
            MechanicRuntimeEnvironment.Initialize(oracleData,
                ScriptServiceProxy.Create<Dalamud.Plugin.Services.IPluginLog>((_, _) => null));
        }

        using var session = new MechanicSession("crescent-fatal-allure-feed");
        var feed = new MechanicWorldFeed(session);
        var definition = CrescentFateCatalog.Definitions.Single(d => d.Name == "FatalAllure");
        var model = new CrescentFateEncounter(definition);
        var now = START;
        var fateCenter = new Vector3(120, 0, -240);
        var fate = new ReplayActiveFate(definition.FateId, fateCenter, 40);
        ReplayActorState[] actors =
        [
            new() { Id = 1, Oid = definition.PrimaryOid, Kind = 2, SubKind = 5, Hp = 100, MaxHp = 100,
                Position = fateCenter, Targetable = true, InCombat = true, Hostile = true, IsEnemy = true, ObjectIndex = 0, FateId = definition.FateId },
            new() { Id = 100, Kind = 1, Hp = 100, MaxHp = 100, Position = fateCenter + new Vector3(5, 0, 0) },
            new() { Id = 20, Oid = 0x483D, Kind = 2, SubKind = 5, Hp = 100, MaxHp = 100, Position = fateCenter + new Vector3(-8, 0, -2) },
            new() { Id = 30, Oid = 0x47E0, Kind = 2, SubKind = 5, Hp = 100, MaxHp = 100, Position = fateCenter + new Vector3(4, 0, 4), Targetable = true, InCombat = true, Hostile = true, IsEnemy = true, ObjectIndex = 2, FateId = definition.FateId },
        ];
        var converter = typeof(ReplayFeedAdapter).GetMethod("ConvertActor", BindingFlags.Static | BindingFlags.NonPublic)!;
        var bossType = typeof(BossModule).Assembly.GetType("BossMod.Dawntrail.Foray.FATE.FatalAllure.FatalAllure")!;
        BossModule? source = null;

        void Frame(bool compare = true, params MechanicFeedEvent[] events)
        {
            session.BeginFrame(now);
            feed.ApplyFrame(new(1252, 1018, 100, 1, [new(0, 100, 100, "")], [],
                actors.Select((a, idx) =>
                {
                    var snapshot = (MechanicActorSnapshot)converter.Invoke(null, [a, idx, now])!;
                    return snapshot with
                    {
                        Cast = snapshot.Cast == null ? null : snapshot.Cast with
                        {
                            IsSpell = a.Cast?.IsSpell != false,
                        },
                        Statuses = snapshot.Statuses.Select((s, sIdx) =>
                            s with { Slot = a.Statuses[sIdx].SlotIndex ?? sIdx }).ToArray(),
                    };
                }).ToArray()));
            foreach (var ev in events) feed.Enqueue(ev);
            feed.Flush();
            if (source == null)
            {
                source = (BossModule)Activator.CreateInstance(bossType, session.World, session.World.Actors.Find(1)!)!;
                var activate = typeof(BossModule).GetMethod("ActivateComponent")!;
                foreach (var compName in new[] { "Mini", "ArmOfPurgatory", "VoidFireIII", "DarkMistVoidFireIII" })
                    activate.MakeGenericMethod(bossType.Assembly.GetType(bossType.Namespace + "." + compName)!).Invoke(source, null);
            }
            session.Update();
            foreach (var comp in source.Components) comp.Update();
            model.Synchronize(actors, fate, 100, now);
            if (!compare) return;

            Check(model.Active, "FatalAllure active parity.");
            var srcPlayer = session.World.Party[0]!;
            var srcAoes = source.Components.OfType<GenericAOEs>().SelectMany(c => c.ActiveAOEs(0, srcPlayer).ToArray()).ToArray();
            var natAoes = model.VisibleAoes();
            Check(srcAoes.Length == natAoes.Length,
                $"FatalAllure AOE count mismatch: source={srcAoes.Length} native={natAoes.Length}");
            for (var i = 0; i < srcAoes.Length; ++i)
            {
                Check(srcAoes[i].Origin.ToVec3() == natAoes[i].Origin && srcAoes[i].Activation == natAoes[i].Activation,
                    $"FatalAllure AOE[{i}] origin/activation parity.");
                for (var x = fateCenter.X - 35; x <= fateCenter.X + 35; x += 4.3f)
                    for (var z = fateCenter.Z - 35; z <= fateCenter.Z + 35; z += 4.3f)
                        Check(srcAoes[i].Check(new(x, z)) == DungeonSourceGeometry.Contains(natAoes[i].Shape!, natAoes[i].Origin, natAoes[i].Rotation, new(x, 0, z)),
                            $"FatalAllure AOE[{i}] geometry at {x:R},{z:R}.");
            }
        }

        void Set(ulong id, Func<ReplayActorState, ReplayActorState> fn)
        {
            var idx = Array.FindIndex(actors, a => a.Id == id);
            actors[idx] = fn(actors[idx]);
        }

        void CastSpell(ulong casterId, uint action, double totalSeconds = 4)
        {
            Set(casterId, a => a with
            {
                Cast = new(action, 100, a.Position, 0.5f, now, now.AddSeconds(totalSeconds + 0.3), false, false) { TotalTime = (float)totalSeconds, IsSpell = true },
            });
            Frame();
        }

        void EndCast(ulong casterId)
        {
            Set(casterId, a => a with { Cast = null });
            Frame();
        }

        Frame(false);
        Frame();

        // 1. Standard casts: Mini, ArmOfPurgatory, VoidFireIII
        CastSpell(1, 43046u, 4); EndCast(1);
        CastSpell(20, 43269u, 8); EndCast(20);
        CastSpell(1, 43049u, 4); EndCast(1);

        // 2. DarkMist (43048) -> cast finish retains R25 DarkMistVoidFireIII -> VoidFireIII Effect + Pending Seduced holds R25 -> Status gain clears Pending + R25
        CastSpell(1, 43048u, 5);
        now = now.AddSeconds(5.1);
        EndCast(1);
        Check(model.Casts.Count(c => c.Rule.Component == "DarkMistVoidFireIII") == 1,
            "DarkMist cast finish retains DarkMistVoidFireIII.");

        var rawSeduced = 14UL | (991UL << 48);
        var evtDarkMist = new MechanicEventActionEffect(1, 1, 43048u, 100, 101, actors[0].Position, 0, 0, 0,
            [new(100UL, [rawSeduced, 0, 0, 0, 0, 0, 0, 0])]);
        model.Effect(1, 43048u, 101, [100UL], [[rawSeduced, 0, 0, 0, 0, 0, 0, 0]]);
        Frame(true, evtDarkMist);

        now = now.AddSeconds(0.4);
        var evtVoidFire = new MechanicEventActionEffect(1, 1, 43049u, 100, 102, actors[0].Position, 0, 0, 0,
            [new(100UL, new ulong[8])]);
        model.Effect(1, 43049u, 102, [100UL], [new ulong[8]]);
        Frame(true, evtVoidFire);
        Check(model.Casts.Count(c => c.Rule.Component == "DarkMistVoidFireIII") == 1 && model.HasFatalAllurePendingSeduced(100UL),
            "DarkMistVoidFireIII stays active while PendingStatuses retains Seduced.");

        now = now.AddSeconds(0.5);
        Set(100, a => a with { Statuses = [new(991, 0x19, 1, now.AddSeconds(6)) { SlotIndex = 0 }] });
        Frame();
        Check(!model.HasFatalAllurePendingSeduced(100UL)
            && model.Casts.All(c => c.Rule.Component != "DarkMistVoidFireIII"),
            "DarkMistVoidFireIII clears once Seduced status confirms and clears PendingStatuses.");

        // 3. TargetPriority parity
        var icOther = new ReplayActorState { Id = 41, Oid = 0x9999, Kind = 2, SubKind = 5, InCombat = true, Targetable = true, Hp = 100 };
        var oocOther = new ReplayActorState { Id = 42, Oid = 0x9999, Kind = 2, SubKind = 5, InCombat = false, Targetable = true, Hp = 100 };
        Check(model.TargetPriority(actors[3]) == 2 && model.TargetPriority(actors[0]) == 1
            && model.TargetPriority(icOther) == 0 && model.TargetPriority(oocOther) == -3,
            "FatalAllure TargetPriority matches upstream (0x47E0=2, 0x47DF=1, InCombat=0, OOC=-3).");
        var selected = QuestTargetPriority.Select(1252, actors, 1, actors[1].Position, new HashSet<ulong> { 100UL }, definition.FateId, model.TargetPriority);
        Check(selected == 30UL, $"FatalAllure selects VodorigaServant (30) over Boss (1), got {selected}.");
    }
}
