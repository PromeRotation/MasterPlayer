using System.Collections;
using System.Linq.Expressions;
using System.Numerics;
using System.Reflection;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunQuestZoneWave3(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        dynamic manager = managerObject;
        dynamic controller = controllerObject;
        var assembly = managerObject.GetType().Assembly;
        var hostType = assembly.GetType("MasterPlayer.MechanicHost.MechanicHostController")!;
        var bridge = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(hostType);

        object FindRunningScript(string id)
        {
            var running = (object)manager.Running[id];
            return running.GetType().GetProperty("Script")!.GetValue(running)!;
        }

        void VerifyReplayIsolation(string context)
        {
            Check(!(bool)hostType.GetMethod("IsReplaySuppressed", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(bridge, null)!,
                $"{context} unexpectedly suppressed unrelated territory mechanics.");
            foreach (var entry in (IEnumerable)manager.Running.Values)
            {
                var script = entry.GetType().GetProperty("Script")!.GetValue(entry)!;
                var hints = script.GetType().GetProperty("Hints", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!.GetValue(script)!;
                var facing = hints.GetType().GetField("_facing", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(hints)!;
                Check(!(bool)facing.GetType().GetField("_hasRequest", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(facing)!,
                    $"{context} published a live PR request during replay.");
            }
        }

        // 1. ASpectacleForTheAges (T533): status 350 priority before Aldynn + Tizona priority during Aldynn
        var center = new Vector3(-35.75f, 0f, -205.5f);
        load("masterplayer.quest.a-spectacle-for-the-ages",
        [
            Header(533),
            Frame(533, 0,
            [
                Actor(100, 0, center, combat: true),
                Actor(2, 0x1550, center + new Vector3(4f, 0f, 0f), combat: true, targetId: 100, objectIndex: 2, isEnemy: true),
                Actor(3, 0x1551, center + new Vector3(12f, 0f, 0f), stackedStatus: 350u, statusParam: 0, objectIndex: 4, isEnemy: true),
            ], full: true, party: [new { Slot = 0, EntityId = 100UL }]),
            Frame(533, 1,
            [
                Actor(1, 0x154E, center, combat: true, targetId: 100, objectIndex: 6, isEnemy: true),
                Actor(5, 0x1552, center + new Vector3(18f, 0f, 0f), objectIndex: 8, isEnemy: true),
            ]),
        ]);
        controller.Seek(0.2);
        var spectacleScript = FindRunningScript("masterplayer.quest.a-spectacle-for-the-ages")!;
        var encounterProp = spectacleScript.GetType().BaseType!.GetField("_encounter", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var encounter0 = encounterProp.GetValue(spectacleScript)!;
        var prio0 = (ulong)encounter0.GetType().GetMethod("PriorityTarget")!.Invoke(encounter0, [0UL, center])!;
        Check(prio0 == 3, $"T533 pre-Aldynn expected target 3 (status 350), got {prio0}.");
        VerifyReplayIsolation("ASpectacleForTheAges pre-Aldynn");

        controller.Seek(1.2);
        spectacleScript = FindRunningScript("masterplayer.quest.a-spectacle-for-the-ages");
        var encounter1 = encounterProp.GetValue(spectacleScript)!;
        var prio1 = (ulong)encounter1.GetType().GetMethod("PriorityTarget")!.Invoke(encounter1, [0UL, center])!;
        Check(prio1 == 5, $"T533 Aldynn active expected Tizona 5, got {prio1}.");
        stop();
        Console.WriteLine("PASS production quest wave3 ASpectacleForTheAges: status 350 pre-boss priority, Tizona boss priority and replay isolation");

        // 2. RiseOfTheMachinists (T489): latch first Tedal (0x1158), priority 5 for enemies targeting Tedal, reverse Seek resets latch
        load("masterplayer.quest.rise-of-the-machinists",
        [
            Header(489),
            Frame(489, 0,
            [
                Actor(100, 0, Vector3.Zero),
                Actor(1, 0x1159, new(2f, 0f, 0f), combat: true, targetId: 100, objectIndex: 2, isEnemy: true),
                Actor(2, 0x115A, new(10f, 0f, 0f), targetId: 10, objectIndex: 4, isEnemy: true),
            ], full: true, party: [new { Slot = 0, EntityId = 100UL }]),
            Frame(489, 1,
            [
                Actor(10, 0x1158, new(0f, 0f, 5f), subKind: 5, isEnemy: false),
            ]),
            Frame(489, 2,
            [
                Actor(11, 0x1158, new(0f, 0f, 6f), subKind: 5, isEnemy: false),
                Actor(3, 0x115B, new(1f, 0f, 0f), targetId: 11, objectIndex: 6, isEnemy: true),
            ]),
        ]);
        controller.Seek(0.2);
        var machinistScript = FindRunningScript("masterplayer.quest.rise-of-the-machinists")!;
        var plannedProp = machinistScript.GetType().GetProperty("PlannedTargetId")!;
        Check((ulong)plannedProp.GetValue(machinistScript)! == 1, "T489 pre-Tedal should fall back to combat target 1.");
        VerifyReplayIsolation("RiseOfTheMachinists pre-Tedal");

        controller.Seek(1.2);
        machinistScript = FindRunningScript("masterplayer.quest.rise-of-the-machinists");
        Check((ulong)plannedProp.GetValue(machinistScript)! == 2, "T489 with Tedal 10 should prioritize Tedal attacker 2.");

        controller.Seek(2.2);
        machinistScript = FindRunningScript("masterplayer.quest.rise-of-the-machinists");
        Check((ulong)plannedProp.GetValue(machinistScript)! == 2, "T489 must keep latched Tedal 10 even after Tedal 11 spawns.");

        controller.Seek(0.2);
        machinistScript = FindRunningScript("masterplayer.quest.rise-of-the-machinists");
        Check((ulong)plannedProp.GetValue(machinistScript)! == 1, "T489 reverse Seek must reset Tedal latch.");
        stop();
        Console.WriteLine("PASS production quest wave3 RiseOfTheMachinists: Tedal latch, priority 5, reverse Seek reset and replay isolation");

        // 3. AnUnforeseenBargainZone (T1120): coexists with Furcas/Andromalius, draws eye preview, hint and facing within 0.75s
        load("masterplayer.quest.an-unforeseen-bargain-zone",
        [
            Header(1120),
            Frame(1120, 0,
            [
                Actor(100, 0, Vector3.Zero, rotation: 0f),
                Actor(2, 0x3D70, new(0f, 0f, 10f), combat: true, objectIndex: 2, isEnemy: true, cast: Cast(33042u, 6.0, new(0f, 0f, 10f), startedAt: 0.0)),
            ], full: true, party: [new { Slot = 0, EntityId = 100UL }]),
            Frame(1120, 5.7,
            [
                Actor(2, 0x3D70, new(0f, 0f, 10f), combat: true, objectIndex: 2, isEnemy: true, cast: Cast(33042u, 6.0, new(0f, 0f, 10f), startedAt: 0.0)),
            ]),
            Frame(1120, 6.5,
            [
                Actor(2, 0x3D70, new(0f, 0f, 10f), combat: true, objectIndex: 2, isEnemy: true),
            ]),
        ]);
        controller.Seek(0.2);
        var bargainScript = FindRunningScript("masterplayer.quest.an-unforeseen-bargain-zone")!;
        var facingProp = bargainScript.GetType().GetProperty("PlannedFacing")!;
        var hintProp = bargainScript.GetType().GetProperty("MechanicHintsText")!;
        Check(previews().Length == 1, $"T1120 expected 1 eye preview, got {previews().Length}.");
        Check((string?)hintProp.GetValue(bargainScript) == "Turn away from gaze!", "T1120 missing gaze warning hint when looking at caster.");
        Check((float?)facingProp.GetValue(bargainScript) == null, "T1120 should not force facing before 0.75s window.");
        VerifyReplayIsolation("AnUnforeseenBargainZone early cast");

        controller.Seek(5.8);
        bargainScript = FindRunningScript("masterplayer.quest.an-unforeseen-bargain-zone");
        var plannedFacing = (float?)facingProp.GetValue(bargainScript);
        Check(plannedFacing is { } f && MathF.Abs(MathF.Atan2(MathF.Sin(f), MathF.Cos(f))) > 45f * (MathF.PI / 180f),
            $"T1120 facing within 0.75s invalid: {plannedFacing}.");

        controller.Seek(6.6);
        bargainScript = FindRunningScript("masterplayer.quest.an-unforeseen-bargain-zone");
        Check(previews().Length == 0 && (float?)facingProp.GetValue(bargainScript) == null && (string?)hintProp.GetValue(bargainScript) == null,
            "T1120 gaze preview/facing/hint leaked after cast finished.");
        stop();
        Console.WriteLine("PASS production quest wave3 AnUnforeseenBargainZone: T1120 coexistence, eye preview, warning hint, 0.75s facing and cleanup");
    }
}
