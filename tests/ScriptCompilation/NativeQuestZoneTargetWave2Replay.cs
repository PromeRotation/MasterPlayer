using System.Collections;
using System.Linq.Expressions;
using System.Numerics;
using System.Reflection;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunQuestZoneTargetWave2(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        var assembly = managerObject.GetType().Assembly;
        var settings = assembly.GetType("MasterPlayer.Settings.MasterPlayerSettings")!.GetProperty("Instance")!.GetValue(null)!;
        var movement = settings.GetType().GetField("EnableSmartMovement")!;
        var previous = movement.GetValue(settings);
        var hostType = assembly.GetType("MasterPlayer.MechanicHost.MechanicHostController")!;
        var bridge = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(hostType);

        object Script()
        {
            var running = ((IEnumerable)manager.Running.Values).Cast<object>().Single();
            return running.GetType().GetProperty("Script")!.GetValue(running)!;
        }

        ulong Planned() => (ulong)Script().GetType().GetProperty("PlannedTargetId")!.GetValue(Script())!;

        void Update() => managerObject.GetType().GetMethod("UpdateReplayScripts", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(managerObject, [.1f]);

        void VerifyReplayIsolation()
        {
            Check(!(bool)hostType.GetMethod("IsReplaySuppressed", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(bridge, null)!,
                "A target-only Wave 2 quest script suppressed unrelated territory mechanics.");
            var script = Script();
            var hints = script.GetType().GetProperty("Hints", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!.GetValue(script)!;
            var facing = hints.GetType().GetField("_facing", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(hints)!;
            Check(!(bool)facing.GetType().GetField("_hasRequest", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(facing)!,
                "Wave 2 quest replay published a live PR request with movement enabled.");
        }

        object Enemy(ulong id, uint oid, bool dead = false, bool targetable = true, bool hostile = true, ushort index = 2,
            uint hp = 1000, bool aggro = false, bool combat = false, ulong target = 0, bool invincible = false) => new
            {
                Id = id,
                Oid = oid,
                Kind = 2,
                SubKind = 5,
                ObjectIndex = index,
                Targetable = targetable,
                Hostile = !hostile,
                IsEnemy = hostile,
                Dead = dead,
                Hp = dead ? 0 : hp,
                MaxHp = 1000,
                AggroPlayer = aggro,
                InCombat = combat,
                TargetId = target,
                Position = Pose(Vector3.UnitX * (float)id),
                Statuses = invincible ? new[] { new { Id = 671u, ExpiresAt = Start.AddSeconds(30) } } : Array.Empty<object>(),
            };

        var allExpectedEntries = new (ushort Territory, string Id)[]
        {
            (287, "masterplayer.quest.pincer-maneuver"),
            (228, "masterplayer.quest.violators-will-be-shot"),
            (237, "masterplayer.quest.a-dangerous-proposition"),
            (257, "masterplayer.quest.the-rematch"),
            (329, "masterplayer.quest.the-beast-within"),
            (266, "masterplayer.quest.the-threat-of-superiority"),
            (301, "masterplayer.quest.in-the-eyes-of-gods-and-men"),
            (270, "masterplayer.quest.underneath-the-sultantree"),
            (473, "masterplayer.quest.fortune-favors-the-bole"),
            (502, "masterplayer.quest.i-could-have-tranced-all-night"),
            (862, "masterplayer.quest.when-it-rains"),
            (659, "masterplayer.quest.in-crimson-it-began"),
        };

        var scripts = ((IEnumerable)manager.Scripts).Cast<dynamic>().ToArray();
        foreach (var (territory, id) in allExpectedEntries)
        {
            var descriptor = scripts.Single(d => (string)d.Metadata.Id == id);
            var territories = (uint[])descriptor.Metadata.Territorys;
            Check(territories.SequenceEqual([territory]),
                $"Wave 2 quest {id} territory metadata mismatch: [{string.Join(",", territories)}] != [{territory}].");
            Check((bool)descriptor.Metadata.DefaultEnabled,
                $"Wave 2 quest {id} must be DefaultEnabled = true.");
        }

        try
        {
            movement.SetValue(settings, true);

            // 1. Five full-override PrioritizeAll / zero-fallback zones.
            foreach (var (territory, id) in new (ushort, string)[]
            {
                (287, "masterplayer.quest.pincer-maneuver"),
                (237, "masterplayer.quest.a-dangerous-proposition"),
                (266, "masterplayer.quest.the-threat-of-superiority"),
                (862, "masterplayer.quest.when-it-rains"),
                (659, "masterplayer.quest.in-crimson-it-began"),
            })
            {
                load(id,
                [
                    Header(territory),
                    Frame(territory, 0, [Actor(100, 0, default), Enemy(1, 0x999), Enemy(2, 0xABC)], full: true),
                    Frame(territory, 1, [Enemy(1, 0x999, hp: 1)]),
                    Frame(territory, 2, [Enemy(2, 0xABC, hp: 1)]),
                    Frame(territory, 3, [Enemy(1, 0x999, index: 3)]),
                    Frame(territory, 4, [Enemy(1, 0x999, index: 198)]),
                    Frame(territory, 5, []),
                ]);
                controller.Seek(.5);
                Check(Planned() == 1, $"Wave 2 quest {territory} PrioritizeAll did not promote passive target.");
                VerifyReplayIsolation();
                controller.Seek(1.5);
                Check(Planned() == 2, $"Wave 2 quest {territory} did not protect Pointless and fall back.");
                controller.Seek(2.5);
                Check(Planned() == 0, $"Wave 2 quest {territory} retained only Pointless targets.");
                controller.Seek(3.5);
                Check(Planned() == 0, $"Wave 2 quest {territory} admitted illegal actor slot.");
                controller.Seek(4.5);
                Check(Planned() == 1, $"Wave 2 quest {territory} did not recover at final legal slot 198.");
                manager.SetMechanismEnabled(id, "优先目标", false);
                Update();
                Check(Planned() == 0, $"Wave 2 quest {territory} disable retained target.");
                manager.SetMechanismEnabled(id, "优先目标", true);
                Update();
                Check(Planned() == 1, $"Wave 2 quest {territory} re-enable failed to recover.");
                controller.Seek(.5);
                Check(Planned() == 1 && dangers() == 0 && previews().Length == 0, $"Wave 2 quest {territory} reverse Seek or geometry failed.");
                var script = Script();
                stop();
                Check((ulong)script.GetType().GetProperty("PlannedTargetId")!.GetValue(script)! == 0, $"Wave 2 quest {territory} stop retained target.");
                Console.WriteLine($"PASS production quest wave2 {territory} ({id}): PrioritizeAll passive targets, Pointless, legal slots, settings, reverse Seek and cleanup");
            }

            // 2. Full-override multi-tier: ICouldHaveTrancedAllNight (502) and InTheEyesOfGodsAndMen (301).
            load("masterplayer.quest.i-could-have-tranced-all-night",
            [
                Header(502),
                Frame(502, 0, [Actor(100, 0, default), Enemy(1, 0x1321), Enemy(2, 0x999)], full: true),
                Frame(502, 1, [Enemy(2, 0x999, hp: 1)]),
                Frame(502, 2, [Enemy(1, 0x1321, index: 3)]),
                Frame(502, 3, [Enemy(2, 0x999, index: 198)]),
                Frame(502, 4, []),
            ]);
            controller.Seek(.5);
            Check(Planned() == 2, "Wave 2 quest 502 did not prioritize other enemies over 0x1321.");
            VerifyReplayIsolation();
            controller.Seek(1.5);
            Check(Planned() == 1, "Wave 2 quest 502 did not fall back to priority-zero 0x1321.");
            controller.Seek(2.5);
            Check(Planned() == 0, "Wave 2 quest 502 admitted illegal slot.");
            controller.Seek(3.5);
            Check(Planned() == 2, "Wave 2 quest 502 did not recover at slot 198.");
            manager.SetMechanismEnabled("masterplayer.quest.i-could-have-tranced-all-night", "优先目标", false);
            Update();
            Check(Planned() == 0, "Wave 2 quest 502 disable retained target.");
            manager.SetMechanismEnabled("masterplayer.quest.i-could-have-tranced-all-night", "优先目标", true);
            Update();
            Check(Planned() == 2, "Wave 2 quest 502 re-enable failed.");
            controller.Seek(.5);
            Check(Planned() == 2 && dangers() == 0 && previews().Length == 0, "Wave 2 quest 502 reverse Seek failed.");
            var tranceScript = Script();
            stop();
            Check((ulong)tranceScript.GetType().GetProperty("PlannedTargetId")!.GetValue(tranceScript)! == 0, "Wave 2 quest 502 stop retained target.");
            Console.WriteLine("PASS production quest wave2 502 (ICouldHaveTrancedAllNight): full override, zero fallback, settings, reverse Seek and cleanup");

            load("masterplayer.quest.in-the-eyes-of-gods-and-men",
            [
                Header(301),
                Frame(301, 0, [Actor(100, 0, default), Enemy(1, 0x6C9, aggro: true), Enemy(2, 0x6C4), Enemy(3, 0x999)], full: true),
                Frame(301, 1, [Enemy(2, 0x6C4, dead: true)]),
                Frame(301, 2, [Enemy(3, 0x999, hp: 1)]),
                Frame(301, 3, [Enemy(2, 0x6C4, index: 198)]),
                Frame(301, 4, []),
            ]);
            controller.Seek(.5);
            Check(Planned() == 2, "Wave 2 quest 301 did not prioritize 0x6C4.");
            VerifyReplayIsolation();
            controller.Seek(1.5);
            Check(Planned() == 3, "Wave 2 quest 301 did not fall back to priority-zero passive enemy.");
            controller.Seek(2.5);
            Check(Planned() == 0, "Wave 2 quest 301 selected explicitly pointless 0x6C9.");
            controller.Seek(3.5);
            Check(Planned() == 2, "Wave 2 quest 301 did not recover 0x6C4 at slot 198.");
            manager.SetMechanismEnabled("masterplayer.quest.in-the-eyes-of-gods-and-men", "优先目标", false);
            Update();
            Check(Planned() == 0, "Wave 2 quest 301 disable retained target.");
            manager.SetMechanismEnabled("masterplayer.quest.in-the-eyes-of-gods-and-men", "优先目标", true);
            Update();
            Check(Planned() == 2, "Wave 2 quest 301 re-enable failed.");
            controller.Seek(.5);
            Check(Planned() == 2 && dangers() == 0 && previews().Length == 0, "Wave 2 quest 301 reverse Seek failed.");
            var eyesScript = Script();
            stop();
            Check((ulong)eyesScript.GetType().GetProperty("PlannedTargetId")!.GetValue(eyesScript)! == 0, "Wave 2 quest 301 stop retained target.");
            Console.WriteLine("PASS production quest wave2 301 (InTheEyesOfGodsAndMen): 0x6C4>other>0x6C9(-1), settings, reverse Seek and cleanup");

            // 3. Partial-override positive OID zones: ViolatorsWillBeShot (228) and UnderneathTheSultantree (270).
            load("masterplayer.quest.violators-will-be-shot",
            [
                Header(228),
                Frame(228, 0, [Actor(100, 0, default), Enemy(1, 0x999), Enemy(2, 0x5AB)], full: true),
                Frame(228, 1, [Enemy(2, 0x5AB, hp: 1), Enemy(1, 0x999, aggro: true)]),
                Frame(228, 2, [Enemy(1, 0x999)]),
                Frame(228, 3, [Enemy(1, 0x999, aggro: true, invincible: true)]),
                Frame(228, 4, [Enemy(2, 0x5AB, invincible: true)]),
                Frame(228, 5, []),
            ]);
            foreach (var (time, expected) in new (double, ulong)[] { (.5, 2), (1.5, 1), (2.5, 0), (3.5, 0), (4.5, 2), (.5, 2) })
            {
                controller.Seek(time);
                Check(Planned() == expected, $"Wave 2 quest 228 selection mismatch at {time}: {Planned()} != {expected}.");
            }
            VerifyReplayIsolation();
            manager.SetMechanismEnabled("masterplayer.quest.violators-will-be-shot", "优先目标", false);
            Update();
            Check(Planned() == 0, "Wave 2 quest 228 disable retained target.");
            manager.SetMechanismEnabled("masterplayer.quest.violators-will-be-shot", "优先目标", true);
            Update();
            Check(Planned() == 2 && dangers() == 0 && previews().Length == 0, "Wave 2 quest 228 re-enable or geometry failed.");
            var violatorsScript = Script();
            stop();
            Check((ulong)violatorsScript.GetType().GetProperty("PlannedTargetId")!.GetValue(violatorsScript)! == 0, "Wave 2 quest 228 stop retained target.");
            Console.WriteLine("PASS production quest wave2 228 (ViolatorsWillBeShot): partial 0x5AB=1, passive/invincible fallback, reverse Seek and cleanup");

            load("masterplayer.quest.underneath-the-sultantree",
            [
                Header(270),
                Frame(270, 0, [Actor(100, 0, default), Enemy(1, 0x999, aggro: true), Enemy(2, 0x3A5), Enemy(3, 0x375)], full: true),
                Frame(270, 1, [Enemy(3, 0x375, hp: 1)]),
                Frame(270, 2, [Enemy(2, 0x3A5, hp: 1)]),
                Frame(270, 3, [Enemy(1, 0x999)]),
                Frame(270, 4, [Enemy(3, 0x375)]),
                Frame(270, 5, []),
            ]);
            foreach (var (time, expected) in new (double, ulong)[] { (.5, 3), (1.5, 2), (2.5, 1), (3.5, 0), (4.5, 3), (.5, 3) })
            {
                controller.Seek(time);
                Check(Planned() == expected, $"Wave 2 quest 270 selection mismatch at {time}: {Planned()} != {expected}.");
            }
            VerifyReplayIsolation();
            manager.SetMechanismEnabled("masterplayer.quest.underneath-the-sultantree", "优先目标", false);
            Update();
            Check(Planned() == 0, "Wave 2 quest 270 disable retained target.");
            manager.SetMechanismEnabled("masterplayer.quest.underneath-the-sultantree", "优先目标", true);
            Update();
            Check(Planned() == 3 && dangers() == 0 && previews().Length == 0, "Wave 2 quest 270 re-enable or geometry failed.");
            var sultanScript = Script();
            stop();
            Check((ulong)sultanScript.GetType().GetProperty("PlannedTargetId")!.GetValue(sultanScript)! == 0, "Wave 2 quest 270 stop retained target.");
            Console.WriteLine("PASS production quest wave2 270 (UnderneathTheSultantree): 0x375(2)>0x3A5(1)>aggro(0), passive exclusion, reverse Seek and cleanup");

            // 4. Partial-override negative / forbidden OID zones: TheRematch (257) and TheBeastWithin (329).
            foreach (var (territory, id, excludedOid) in new (ushort, string, uint)[]
            {
                (257, "masterplayer.quest.the-rematch", 0x52C),
                (329, "masterplayer.quest.the-beast-within", 0x5F3),
            })
            {
                load(id,
                [
                    Header(territory),
                    Frame(territory, 0, [Actor(100, 0, default), Enemy(1, excludedOid, aggro: true, combat: true), Enemy(2, 0x999, aggro: true)], full: true),
                    Frame(territory, 1, [Enemy(2, 0x999)]),
                    Frame(territory, 2, [Enemy(1, excludedOid, aggro: true, combat: true)]),
                    Frame(territory, 3, [Enemy(2, 0x999, aggro: true)]),
                    Frame(territory, 4, []),
                ]);
                foreach (var (time, expected) in new (double, ulong)[] { (.5, 2), (1.5, 0), (2.5, 0), (3.5, 2), (.5, 2) })
                {
                    controller.Seek(time);
                    Check(Planned() == expected, $"Wave 2 quest {territory} exclusion mismatch at {time}: {Planned()} != {expected}.");
                }
                VerifyReplayIsolation();
                manager.SetMechanismEnabled(id, "优先目标", false);
                Update();
                Check(Planned() == 0, $"Wave 2 quest {territory} disable retained target.");
                manager.SetMechanismEnabled(id, "优先目标", true);
                Update();
                Check(Planned() == 2 && dangers() == 0 && previews().Length == 0, $"Wave 2 quest {territory} re-enable or geometry failed.");
                var script = Script();
                stop();
                Check((ulong)script.GetType().GetProperty("PlannedTargetId")!.GetValue(script)! == 0, $"Wave 2 quest {territory} stop retained target.");
                Console.WriteLine($"PASS production quest wave2 {territory} ({id}): excluded OID 0x{excludedOid:X}, aggro fallback, passive exclusion, reverse Seek and cleanup");
            }

            // 5. Partial-override combat-gated zone: FortuneFavorsTheBole (473).
            load("masterplayer.quest.fortune-favors-the-bole",
            [
                Header(473),
                Frame(473, 0, [Actor(100, 0, default), Enemy(1, 0x10D0), Enemy(2, 0x999)], full: true),
                Frame(473, 1, [Enemy(2, 0x999, aggro: true)]),
                Frame(473, 2, [Enemy(1, 0x10D0, combat: true), Enemy(2, 0x999, combat: true, target: 999)]),
                Frame(473, 3, [Enemy(1, 0x10D0, combat: true, hp: 1)]),
                Frame(473, 4, [Enemy(1, 0x10D0, combat: true, invincible: true), Enemy(2, 0x999, aggro: true, invincible: true)]),
                Frame(473, 5, []),
            ]);
            foreach (var (time, expected) in new (double, ulong)[] { (.5, 0), (1.5, 2), (2.5, 1), (3.5, 2), (4.5, 1), (.5, 0) })
            {
                controller.Seek(time);
                Check(Planned() == expected, $"Wave 2 quest 473 selection mismatch at {time}: {Planned()} != {expected}.");
            }
            VerifyReplayIsolation();
            controller.Seek(2.5);
            manager.SetMechanismEnabled("masterplayer.quest.fortune-favors-the-bole", "优先目标", false);
            Update();
            Check(Planned() == 0, "Wave 2 quest 473 disable retained target.");
            manager.SetMechanismEnabled("masterplayer.quest.fortune-favors-the-bole", "优先目标", true);
            Update();
            Check(Planned() == 1 && dangers() == 0 && previews().Length == 0, "Wave 2 quest 473 re-enable or geometry failed.");
            var fortuneScript = Script();
            stop();
            Check((ulong)fortuneScript.GetType().GetProperty("PlannedTargetId")!.GetValue(fortuneScript)! == 0, "Wave 2 quest 473 stop retained target.");
            Console.WriteLine("PASS production quest wave2 473 (FortuneFavorsTheBole): InCombat gating, 0x10D0=1>other=0, Pointless, reverse Seek and cleanup");

            // 6. Live capture & Hints publication path checks.
            RunQuestZoneWave2Live(assembly, "TheBeastWithin", 0x5F3u, 0x999u, partial: true, expectClear: true);
            RunQuestZoneWave2Live(assembly, "InTheEyesOfGodsAndMen", 0x6C9u, 0x6C4u, partial: false, expectClear: true);
            RunQuestZoneWave2Live(assembly, "FortuneFavorsTheBole", 0x999u, 0x10D0u, partial: true, expectClear: false, inCombat: true);
        }
        finally
        {
            movement.SetValue(settings, previous);
        }
    }

    private static void RunQuestZoneWave2Live(Assembly assembly, string scriptName, uint firstOid, uint preferredOid,
        bool partial, bool expectClear, bool inCombat = false)
    {
        const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
        var actorType = assembly.GetType("MasterPlayer.Replay.ReplayActorState")!;
        var script = Activator.CreateInstance(assembly.GetType("MasterPlayer.Scripts.Quests." + scriptName)!)!;
        var scriptType = script.GetType().BaseType!;
        var baseType = scriptType.BaseType!;

        object Actor(ulong id, uint oid, bool combat)
        {
            var actor = Activator.CreateInstance(actorType)!;
            foreach (var (name, value) in new (string, object)[]
            {
                ("Id", id), ("Oid", oid), ("Kind", (byte)2), ("Hp", 100u),
                ("IsEnemy", true), ("ObjectIndex", (ushort)2), ("Targetable", true), ("TargetId", 1ul),
                ("AggroPlayer", true), ("InCombat", combat), ("Level", (byte)50),
            })
            {
                actorType.GetProperty(name)!.SetValue(actor, value);
            }

            return actor;
        }

        var player = Actor(100, 0, false);
        var first = Actor(1, firstOid, inCombat);
        var preferred = Actor(2, preferredOid, inCombat);
        var actors = Array.CreateInstance(actorType, 2);
        actors.SetValue(first, 0);
        actors.SetValue(preferred, 1);
        var scans = 0;
        var capture = typeof(NativeDungeonReplayRegression).GetMethod(nameof(CreateQuestLiveCapture), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(actorType).Invoke(null, [(Func<Array>)(() => actors), (Action)(() => ++scans)])!;
        scriptType.GetProperty("CaptureLiveActors", PRIVATE)!.SetValue(script, capture);

        if (partial)
        {
            var partyProperty = scriptType.GetProperty("CaptureLiveParty", PRIVATE)!;
            var emptyParty = Array.CreateInstance(assembly.GetType("MasterPlayer.Replay.ReplayPartyMember")!, 0);
            partyProperty.SetValue(script, Expression.Lambda(partyProperty.PropertyType, Expression.Constant(emptyParty)).Compile());
            scriptType.GetProperty("CaptureLiveAllowedFate", PRIVATE)!.SetValue(script, (Func<byte?, uint>)(_ => 0u));
        }

        var controlType = assembly.GetType("MasterPlayer.MechanicHost.MechanicFacingControl")!;
        var updateType = controlType.GetNestedType("UpdateRequest", BindingFlags.NonPublic)!;
        ulong published = 0;
        ulong cleared = 0;
        var parameters = updateType.GetMethod("Invoke")!.GetParameters().Select(p => Expression.Parameter(p.ParameterType, p.Name)).ToArray();
        Action<ulong, ulong, ulong[], bool, bool, bool> record = (target, clear, forbidden, hold, block, cancel) =>
        {
            published = target;
            cleared = clear;
            Check(forbidden.Length == 0 && !hold && !block && !cancel,
                $"Wave 2 live quest {scriptName} unexpectedly expanded into action prohibitions.");
        };
        var update = Expression.Lambda(updateType, Expression.Invoke(Expression.Constant(record),
            parameters[1], parameters[2], parameters[3], parameters[5], parameters[6], parameters[7]), parameters).Compile();
        using var control = (IDisposable)Activator.CreateInstance(controlType, PRIVATE, null,
            [update, (Action<string>)(_ => { published = 0; cleared = 0; })], null)!;
        var hintsType = assembly.GetType("MasterPlayer.Scripting.ScriptHintsApi")!;
        var hints = Activator.CreateInstance(hintsType, PRIVATE, null,
            [(Func<bool>)(() => false), null, control, (Action<bool, ulong[]>)((_, _) => { })], null)!;
        var now = Start;
        var hostType = assembly.GetType("MasterPlayer.Scripting.IScriptHostContext")!;
        var host = typeof(CatalogServiceProxy).GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(hostType).Invoke(null, [(Func<string, object?[], object?>)((name, _) => name switch
            {
                "get_CurrentPlayer" => player,
                "get_CurrentPlayerId" => 100ul,
                "get_CurrentTime" => now,
                "get_ReplayWorld" => null,
                "get_IsReplay" => false,
                "get_Hints" => hints,
                "IsMechanismEnabled" => true,
                _ => throw new InvalidOperationException("Unexpected live quest host access: " + name),
            })])!;
        baseType.GetProperty("Host")!.SetValue(script, host);

        try
        {
            baseType.GetMethod("StartInternal", PRIVATE)!.Invoke(script, null);
            Check((ulong)scriptType.GetProperty("PlannedTargetId")!.GetValue(script)! == 2 && published == 2 && scans == 1,
                $"Wave 2 live quest {scriptName} failed to publish preferred target.");
            Check(cleared == (expectClear ? 1ul : 0ul),
                $"Wave 2 live quest {scriptName} explicit clearTarget mismatch: {cleared}.");

            var effectType = assembly.GetType("MasterPlayer.Replay.ReplayIncomingEffect")!;
            var incoming = Activator.CreateInstance(effectType, [0, 1u, (byte)0, false, false])!;
            effectType.GetProperty("HpDelta")!.SetValue(incoming, -99);
            var effects = Array.CreateInstance(effectType, 1);
            effects.SetValue(incoming, 0);
            actorType.GetProperty("IncomingEffects")!.SetValue(preferred, effects);
            now = now.AddMilliseconds(16);
            baseType.GetMethod("UpdateInternal", PRIVATE)!.Invoke(script, [.016f]);
            var replacement = expectClear ? 0ul : 1ul;
            Check((ulong)scriptType.GetProperty("PlannedTargetId")!.GetValue(script)! == replacement && published == replacement,
                $"Wave 2 live quest {scriptName} failed 16ms incoming lethal fallback.");
        }
        finally
        {
            baseType.GetMethod("StopInternal", PRIVATE)!.Invoke(script, null);
            hintsType.GetMethod("Cleanup", PRIVATE)!.Invoke(hints, null);
        }

        Check(published == 0 && cleared == 0, $"Wave 2 live quest {scriptName} stop retained PR target request.");
        Console.WriteLine($"PASS production quest wave2 live path {scriptName}: target publication, clearTarget, 16ms lethal fallback and owner cleanup");
    }
}
