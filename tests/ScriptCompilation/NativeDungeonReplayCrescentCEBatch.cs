using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static partial class NativeDungeonReplayRegression
{
    private static void RunCrescentCEBatchReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false);
    }

    private static void RunCrescentDisplacementReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, true);
    }

    private static void RunCrescentAlgolReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, true, "CE205GluttonousCursefiend");

    private static void RunCrescentHydraReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false, "CE208AwakenedHydra");

    private static void RunCrescentMageReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false, "CE210AcceptNoImitators");

    private static void RunCrescentMouthsReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false, "CE215ManyMouthsToFeed");

    private static void RunCrescentHairReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false, "CE211DoubledTrouble");

    private static void RunCrescentCursedReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false, "CE212CursedResurgence");

    private static void RunCrescentWebReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false, "CE213WebOfTerror");

    private static void RunCrescentFoliosReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
    {
        RecorderSystemLogRegression.Run(runtimeObject.GetType().Assembly,
            ECommons.DalamudServices.Svc.PluginInterface.ConfigDirectory.FullName);
        CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false, "CE214ForbiddenFolios");
    }

    private static void RunCrescentAppallingReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false, "CE203AppallingBehavior");

    private static void RunCrescentTinyReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers)
        => CrescentCEBatchReplay(managerObject, runtimeObject, controllerObject, load, stop, previews, dangers, false, "CE202TinyTerror");

    private static void CrescentCEBatchReplay(object managerObject, object runtimeObject, object controllerObject,
        Action<string, IEnumerable<string>> load, Action stop, Func<object[]> previews, Func<int> dangers, bool displacementOnly, string? onlyKey = null)
    {
        dynamic manager = managerObject; dynamic runtime = runtimeObject; dynamic controller = controllerObject;
        var assembly = runtimeObject.GetType().Assembly;
        object? Read(object obj, string key) => ReadQuestReplay(obj, key);
        object[] Items(object obj, string key) => ((IEnumerable)Read(obj, key)!).Cast<object>().ToArray();
        var plugin = assembly.GetType("MasterPlayer.MasterPlayerPlugin")!.GetProperty("Instance")!.GetValue(null)!;
        var visibility = Read(plugin, "AoeVisibility")!;
        object[] Lines() => ((IEnumerable)visibility.GetType().GetMethod("GetLines")!.Invoke(visibility, null)!).Cast<object>().ToArray();
        object Snapshot() => runtime.Manager.BuildSnapshot(runtime.CurrentTime);
        var definitions = ((IEnumerable)assembly.GetType("MasterPlayer.Mechanics.Bozja.CrescentCECatalog", true)!
            .GetField("Definitions", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!).Cast<object>().ToArray();
        var failures = new List<Exception>();
        foreach (var definition in definitions)
        {
            var key = (string)Read(definition, "Key")!;
            if (displacementOnly && key is not ("CE205GluttonousCursefiend" or "CE206RebelliousFamiliar" or "CE207IslandKidnapper")) continue;
            if (onlyKey != null && key != onlyKey) continue;
            var territory = (uint)Read(definition, "Territory")!;
            var id = "masterplayer.ce." + key.ToLowerInvariant();
            var oid = (uint)Read(definition, "PrimaryOid")!;
            var center = (Vector3)Read(definition, "Center")!;
            var rules = Items(definition, "Rules");
            object Script() => Read(manager.Running[id], "Script")!;
            object Model() => Items(Read(Script(), "region")!, "Encounters").Single();
            object[] Match(string fragment) => previews().Where(p => ((string)Read(p, "Id")!).Contains(fragment)).ToArray();
            object Player(ulong actor = 100, Vector3? point = null)
                => Actor(actor, 0, point ?? center + Vector3.UnitX * (actor == 100 ? 8 : 10), subKind: 4);
            object Npc(ulong actor = 20, uint action = 0, double at = 0, uint? dataId = null,
                Vector3? point = null, bool dead = false, bool combat = true, float rotation = .47f,
                uint status = 0, ushort param = 0, float duration = 7, Vector3? castPoint = null, object[]? tethers = null)
            {
                var cast = action == 0 ? null : JsonSerializer.SerializeToNode(Cast(action, duration, castPoint ?? point ?? center, rotation, 101, at));
                if (cast != null) { cast["IsSpell"] = true; cast["TotalTime"] = duration; }
                return Actor(actor, dataId ?? (actor == 1 ? oid : 0x233Cu), point ?? center,
                    cast: cast, combat: combat && actor == 1, subKind: 5, dead: dead, rotation: rotation,
                    isEnemy: true, objectIndex: (ushort)(actor * 2), targetId: 100,
                    stackedStatus: status, statusParam: param, tethers: tethers);
            }
            string World(double at, IEnumerable<object> actors, bool full = false, ulong[]? removed = null)
                => Frame(territory, at, actors, full, removed,
                    party: [new { Slot = 0, EntityId = 100UL }, new { Slot = 1, EntityId = 101UL }], sourcePlayerId: 100);
            string Event(double at, string kind, object data) => JsonSerializer.Serialize(new
            {
                t = at, kind, type = kind == "ActionEffect" ? "MasterPlayer.Scripting.NativeActionEffectEvent"
                    : "PromeRotation.LogSystem.LogSystem" + kind + "Event", data,
            });
            string Effect(double at, uint action, ulong source = 20, ulong target = 101, Vector3? position = null, ushort? rotation = null) => Event(at, "ActionEffect", new
            {
                SourceId = source, ActionType = (byte)1, ActionId = action, MainTargetId = target,
                TargetPosition = position is { } p ? new { p.X, p.Y, p.Z } : null,
                GlobalSequence = (uint)(at * 1000), RotationInt = rotation, Targets = new[] { target }, Timestamp = Start.AddSeconds(at),
            });
            void Seek(double at)
            {
                controller.Seek(at);
                Check((int)controller.RouterErrorCount == 0 && manager.Running.ContainsKey(id)
                    && (string)manager.ErrorMessage == "", $"Crescent CE {key} routing {controller.StatusMessage}/{manager.ErrorMessage}");
            }
            void ApplyFrame(double at, IEnumerable<object> actors)
            {
                var world = Read(Script(), "ReplayWorld")!;
                var data = JsonNode.Parse(World(at, actors))!["data"]!.ToJsonString();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                world.GetType().GetMethod("Apply", flags)!.Invoke(world,
                    [JsonSerializer.Deserialize(data, assembly.GetType("MasterPlayer.Replay.ReplayWorldFrame")!,
                        new JsonSerializerOptions { IncludeFields = true })!]);
                world.GetType().GetProperty("CurrentTime")!.SetValue(world, Start.AddSeconds(at));
                managerObject.GetType().GetMethod("UpdateReplayScripts", flags)!.Invoke(managerObject, [.01f]);
            }
            void Release()
            {
                var hints = Read(Script(), "Hints")!;
                Check(!(bool)Read(Read(hints, "_facing")!, "_hasRequest")!
                    && (ulong)Read(hints, "target")! == 0 && !(bool)Read(hints, "holdActions")!,
                    key + " replay prevents PR execution");
                stop();
                Check(Read(Snapshot(), "ArenaBoundary") == null && dangers() == 0, key + " owner releases native output");
            }
            void Solve(Vector3 start, Func<Vector3, bool> safe, string label)
            {
                var snapshot = Snapshot();
                const string NS = "MasterPlayer.Spatial.SafeZoneReborn.Solver.";
                dynamic solver = Activator.CreateInstance(assembly.GetType(NS + "SafeZoneSolver")!)!;
                dynamic player = Activator.CreateInstance(assembly.GetType(NS + "PlayerState")!,
                    [start, 0f, 6f, false, false, 0f, true, (int)Read(snapshot, "Version")!])!;
                dynamic capability = Activator.CreateInstance(assembly.GetType(NS + "MovementCapability")!, [6f, 6f, 0f, false, 6f, 6f])!;
                dynamic options = Activator.CreateInstance(assembly.GetType(NS + "SolveOptions")!)!;
                Check((float)Read(options, "HardSafetyMargin")! == .5f, key + " default solver margin");
                object result = solver.Solve((dynamic)snapshot, player, capability, options, runtime.CurrentTime, null);
                var target = (Vector3?)Read(result, "TargetPosition");
                Check((bool)Read(result, "IsSuccess")! && !(bool)Read(result, "IsLeastDangerFallback")!
                    && target.HasValue && safe(target.Value), $"{key} real solver {label}: {Read(result, "Status")}/{target}");
            }
            List<object> Initial(bool combat = true)
            {
                List<object> actors = [Npc(1, combat: combat), Npc(), Player(), Player(101)];
                if (key == "CE101BlackRegiment")
                    actors.AddRange([Npc(30, dataId: 0x46A8), Npc(31, dataId: 0x46A5)]);
                return actors;
            }
            try
            {
                var cases = rules.Where(r => Read(r, "Kind")!.ToString() is "Aoe" or "Spread" or "CircleBait" or "Raidwide" or "TimedCastHint" or "Tankbuster" or "DelayedTankbuster")
                    .SelectMany(r => ((uint[])Read(r, "Actions")!).Select(a => (Rule: r, Action: a))).ToArray();
                var records = new List<string> { Header(territory), World(0, Initial(), true) };
                for (var i = 0; i < cases.Length; ++i)
                {
                    var at = i * 10 + .1;
                    records.Add(World(at, [Npc(action: cases[i].Action, at: at)]));
                    records.Add(World(at + 8, [Npc()]));
                    if (Read(cases[i].Rule, "Kind")!.ToString() == "DelayedTankbuster")
                        records.Add(Effect(at + 8.1, cases[i].Action));
                }
                records.Add(World(cases.Length * 10 + 1, []));
                load(id, records);
                foreach (var (item, i) in cases.Select((item, i) => (item, i)))
                {
                    var at = i * 10 + .2;
                    Seek(at);
                    var kind = Read(item.Rule, "Kind")!.ToString();
                    Check(kind == "DelayedTankbuster" ? Items(Model(), "DelayedHits").Length == 1
                        : Items(Model(), "Casts").Count(c => ReferenceEquals(Read(c, "Rule"), item.Rule)) == 1,
                        $"Crescent CE {key}/{Read(item.Rule, "Component")}/{item.Action} actual native instance");
                    Check(Read(Snapshot(), "ArenaBoundary") != null, key + " exact source arena");
                    if (kind == "Aoe")
                    {
                        Check(Match("/aoe/").Length == 1, key + " actual preview");
                        if (Read(item.Rule, "RiskyWithSecondsLeft") != null)
                        {
                            Check(dangers() == 0, key + " early preview without navigation");
                            Seek(at + 4);
                        }
                        Check(dangers() > 0, key + " actual risky AOE navigation");
                    }
                    if (kind is "Raidwide" or "Tankbuster" or "DelayedTankbuster")
                        Check(Items(Script(), "PredictedDamage").Length > 0, key + " NPC damage");
                    if (kind is "Spread" or "CircleBait")
                        Check(Match("/crescent/priority/").Length == 1, key + " current target priority marker");
                    Seek(i * 10 + 8.4);
                    Check(!Items(Model(), "Casts").Any(c => ReferenceEquals(Read(c, "Rule"), item.Rule)),
                        key + " ordinary watched Finish consumes instance");
                    if (kind == "DelayedTankbuster")
                        Check(Items(Model(), "DelayedHits").Length == 0, key + " real MainTarget Effect consumes delayable hit");
                }
                Release();

                if (key == "CE101BlackRegiment")
                {
                    load(id, [Header(territory), World(0, Initial(), true),
                        Event(.1, "PlayActionTimeline", new { SourceId = 30UL, TimelineId = (ushort)0x11D1 }),
                        World(.2, [Npc(action: 41151, at: .2, rotation: MathF.PI * .5f)]),
                        World(.3, [Npc(rotation: MathF.PI * .5f)]), Effect(.4, 41151),
                        World(.5, [Npc(30, dataId: 0x46A8, dead: true), Npc(31, dataId: 0x46A5, dead: true)]),
                        World(.6, [], removed: [30]), World(1, [])]);
                    Seek(.15);
                    Check(Match("/aoe/").Length == 1, "Black Regiment real Timeline locks Beak");
                    Seek(.35);
                    Check(Items(Model(), "CrescentExaflares").Length == 1 && Match("/aoe/").Length == 4,
                        "Black Regiment Finish retains exaflare plus Beak preview");
                    Seek(.45);
                    var line = Items(Model(), "CrescentExaflares").Single();
                    Check((int)Read(line, "Left")! == 4 && ((Vector3)Read(Read(line, "Cast")!, "Origin")!).X == center.X + 5,
                        "Black Regiment real Effect advances caster-position line");
                    Seek(.55);
                    Check((bool)Read(Model(), "Active")!, "Black Regiment Dead does not satisfy Destroyed");
                    Seek(.65);
                    Check((bool)Read(Model(), "Completed")! && dangers() == 0, "Black Regiment source completion clears outputs");
                }
                if (key == "CE102FromTimesBygone")
                {
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 41135, at: .1)]), World(.2, [Npc()]), Effect(.3, 41136),
                        World(.4, [Npc(action: 41141, at: .4)]), World(.5, [Npc()]), Effect(.6, 41142), World(1, [])]);
                    Seek(.25);
                    Check(Match("/aoe/").Length == 1 && dangers() == 2, "Times Bygone orb preview plus independent central hazard");
                    Seek(.35);
                    Check(Match("/aoe/").Length == 0 && dangers() == 1, "Times Bygone empty visible slice retains central hazard");
                    Solve(center, p => Vector3.Distance(p, center) > 7, "central hazard escape");
                    Seek(.55);
                    Check(Items(Model(), "CrescentRaidwides").Length == 1, "Times Bygone delayed raidwide survives Finish");
                    Seek(.65);
                    Check(Items(Model(), "CrescentRaidwides").Length == 0, "Times Bygone real Effect clears delayed raidwide");
                }
                if (key == "CE103WithExtremePrejudice")
                {
                    var actors = Initial();
                    actors.AddRange([Npc(30, dataId: 0x4739), Npc(31, dataId: 0x46E2, point: center + Vector3.UnitZ * 4)]);
                    load(id, [Header(territory), World(0, actors, true),
                        Event(.1, "Tether", new { SourceId = 30UL, TargetId = 31UL, TetherId = (ushort)303 }),
                        Event(.2, "TetherCancel", new { SourceId = 30UL, TargetId = 31UL, TetherId = (ushort)303 }),
                        World(.3, [Npc(31, 41420, .3, dataId: 0x46E2)]),
                        World(.4, [Npc(31, dataId: 0x46E2)]), World(1, [])]);
                    Seek(.25);
                    Check(Match("/aoe/").Length == 1 && dangers() == 1, "Extreme Prejudice tether lock survives Untether");
                    Check((ulong)Read(Script(), "PlannedTargetId")! == 31, "Extreme Prejudice current vessel priority");
                    Seek(.45);
                    Check(Match("/aoe/").Length == 0, "Extreme Prejudice cross-action caster Finish consumes locked queue");
                }
                if (key == "CE106TrialByClaw")
                {
                    load(id, [Header(territory), World(0, Initial(), true), World(.1, [Npc(action: 42766, at: .1)]), World(7, [])]);
                    Seek(.2);
                    Check(Match("/aoe/").Length == 1 && dangers() == 0, "Trial By Claw early preview");
                    Seek(4);
                    Solve(center, p => Vector3.Distance(p, center) > 22.5f, "risk threshold circle escape");
                }
                if (key == "CE108CalamityBound")
                {
                    var actors = Initial();
                    actors.Add(Npc(30, dataId: 0x1EBCFC));
                    load(id, [Header(territory), World(0, actors, true),
                        World(.1, [Npc(action: 41336, at: .1), Npc(21, 41361, .1)]),
                        World(.2, [Npc(), Npc(21)]), Effect(.3, 41337), Effect(.4, 41362),
                        Event(.5, "EObjAnimation", new { SourceId = 30UL, Param1 = (ushort)4, Param2 = (ushort)8 }), World(1, [])]);
                    Seek(.25);
                    Check(Items(Model(), "CrescentRaidwides").Length == 2 && Items(Model(), "Towers").Length == 1,
                        "Calamity two independent delayed clocks and cold Created tower");
                    Check(dangers() == 1 && Match("/tower/").Length == 1, "Calamity tower complement and outline");
                    Solve(center + Vector3.UnitX * 8, p => Vector3.Distance(p, center) < 3, "empty tower join");
                    Seek(.35);
                    Check(Items(Model(), "CrescentRaidwides").Length == 1, "Calamity one Effect clears only its clock");
                    Seek(.55);
                    Check(Items(Model(), "CrescentRaidwides").Length == 0 && Items(Model(), "Towers").Length == 0
                        && dangers() == 0, "Calamity real animation removes original-position tower");
                }
                if (key == "CE104NoiseComplaint")
                {
                    var actors = Initial();
                    actors.Add(Npc(30, dataId: 0x469F, point: center + new Vector3(17, 0, 9)));
                    load(id, [Header(territory), World(0, actors, true),
                        Event(.1, "TargetIcon", new { SourceId = 30UL, TargetId = 101UL, MarkerId = (ushort)578 }),
                        World(.2, [Npc(status: 2193, param: 0x350)]), Effect(.3, 41178),
                        Event(.4, "TargetIcon", new { SourceId = 30UL, TargetId = 101UL, MarkerId = (ushort)578 }),
                        World(.5, [Npc(30, dataId: 0x469F, point: center + new Vector3(12, 0, 5))]),
                        World(.6, [Npc(action: 41179, at: .6, status: 2193, param: 0x350)]),
                        World(.7, [Npc(status: 2193, param: 0x350)]), Effect(.8, 41178), World(1, [])]);
                    Seek(.15);
                    Check(Match("/aoe/").Length == 0, "Noise actual Icon waits for status");
                    Seek(.25);
                    Check(Match("/aoe/").Length == 6 && dangers() == 6, "Noise actual status builds locked six-AOE charge");
                    Seek(.55);
                    var noise = Read(Model(), "CrescentNoise")!;
                    Check((bool)Read(noise, "ShowBait")! && Match("/aoe/").Length == 1,
                        "Noise actual second charge dynamic bait rectangle");
                    var goal = Read(noise, "WeakGoal")!;
                    Check((float)Read(goal, "Item2")! == 12f && (float)Read(goal, "Item3")! == 5f
                        && Items(Snapshot(), "GoalAreas").Length == 0, "Noise weak weight-five intent creates no strong goal");
                    Seek(.75);
                    Check(Items(Read(Model(), "CrescentNoise")!, "Rushes").Length == 4,
                        "Noise ordinary Rumble Finish removes first prediction");
                    Seek(.85);
                    Check(!(bool)Read(Read(Model(), "CrescentNoise")!, "ShowBait")!, "Noise Rush Effect clears bait mode");
                    Release();
                    var boundary = new Vector3(441.0664367675781f, 0, -366.8937683105469f);
                    var boundaryActors = Initial();
                    boundaryActors.Add(Npc(30, dataId: 0x469F, point: boundary));
                    load(id, [Header(territory), World(0, boundaryActors, true),
                        World(.1, [Npc(status: 2193, param: 0x350)]),
                        Event(.2, "TargetIcon", new { SourceId = 30UL, TargetId = 101UL, MarkerId = (ushort)578 }),
                        World(1, [])]);
                    Seek(.3);
                    var boundaryRushes = Items(Read(Model(), "CrescentNoise")!, "Rushes");
                    Check((Vector3)Read(boundaryRushes[2], "Origin")! == new Vector3(446.9519958496094f, 0, -365.7434997558594f),
                        "Noise real DLL source-confirmed reciprocal quantized destination");
                    Check(Match("/aoe/").Length == 6, "Noise real boundary stream publishes all six source shapes");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 41186, at: .1)]), World(1, [])]);
                    Seek(.2);
                    Solve(center, p => Vector3.Distance(p, center) > 12.5f, "Lightning actual circle escape");
                }
                if (key == "CE105CrawlingDeath")
                {
                    var actors = Initial();
                    actors.Add(Npc(30, dataId: 0x46C6, point: center + Vector3.UnitX * 2));
                    actors.Add(Npc(40, dataId: 0x1EBCF0));
                    load(id, [Header(territory), World(0, actors, true),
                        World(.1, [Npc(action: 41324, at: .1)]), World(.2, [Npc()]),
                        World(.3, [Npc(30, 41315, .3, dataId: 0x46C6)]),
                        World(.4, [Npc(30, dataId: 0x46C6)]), Effect(.5, 41325), Effect(.6, 41325),
                        Event(.7, "EObjAnimation", new { SourceId = 40UL, Param1 = (ushort)0x10, Param2 = (ushort)0x20 }),
                        Event(.8, "EObjAnimation", new { SourceId = 40UL, Param1 = (ushort)0x10, Param2 = (ushort)0x20 }),
                        Event(.9, "EObjAnimation", new { SourceId = 40UL, Param1 = (ushort)0x10, Param2 = (ushort)0x20 }),
                        Event(1, "EObjAnimation", new { SourceId = 40UL, Param1 = (ushort)0x10, Param2 = (ushort)0x20 }),
                        Effect(1.1, 41327), World(2, [])]);
                    Seek(.25);
                    Check(Match("/aoe/").Length == 1 && dangers() == 2,
                        "Crawling hidden Crosshatch retains independent exact center complement");
                    Seek(.45);
                    Check(Match("/aoe/").Length == 4 && dangers() == 3, "Crawling raw claw Finish promotes all four Crosshatches");
                    Seek(.65);
                    var claws = Read(Model(), "CrescentClaws")!;
                    Check(Items(claws, "Crosshatch").All(a => (bool)Read(a, "Risky")! && !(bool)Read(a, "Danger")!),
                        "Crawling final pair risky promotion leaves colors unchanged");
                    Seek(1.05);
                    Check(Items(Read(Model(), "CrescentClaws")!, "Shadows").Length == 4
                        && Match("/aoe/").Length == 5, "Crawling real EAnim retains hidden fourth Shadow");
                    Seek(1.15);
                    Check(Items(Read(Model(), "CrescentClaws")!, "Shadows").Length == 3,
                        "Crawling actual Effect FIFO promotes hidden Shadow");
                }
                if (key == "CE107Unbridled")
                {
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 30788, at: .1)]), World(.2, [Npc()]),
                        World(.3, [Npc(30, dataId: 0x1EBD5C)]),
                        World(.4, [Npc(action: 37323, at: .4)]), World(.5, [Npc()]),
                        World(.6, [Npc(action: 37804, at: .6)]), World(.7, [Npc()]),
                        Effect(.8, 37323), Effect(.9, 37807), World(1, [])]);
                    Seek(.25);
                    Check(Read(Model(), "CrescentArenaWarning") != null && (float)Read(Model(), "SampleRadius")! > 25,
                        "Unbridled actual Finish retains starting bounds and warning");
                    Seek(.35);
                    Check(Read(Model(), "CrescentArenaWarning") == null && (float)Read(Model(), "SampleRadius")! == 25,
                        "Unbridled actual Created deathwall changes bounds");
                    Seek(.55);
                    Check(Match("/aoe/").Length == 2 && dangers() == 2,
                        "Unbridled first hopping promotion and independent close-border complement");
                    Solve(center, p => Vector3.Distance(p, center) > 8.5f && Vector3.Distance(p, center) < 10,
                        "Hopping exact circle-border ring");
                    Seek(.65);
                    Check(Match("/aoe/").Length == 2, "Unbridled raw Outburst hides future hop despite early nonrisky cast");
                    Seek(.85);
                    Check(Items(Read(Model(), "CrescentHops")!, "Pending").Length == 1,
                        "Unbridled actual first Effect leaves donut");
                    Seek(.95);
                    Check(Items(Read(Model(), "CrescentHops")!, "Pending").Length == 0, "Unbridled actual second Effect clears queue");
                }
                if (key == "CE109CompanyOfStone")
                {
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 41826, at: .1, point: center + Vector3.UnitX * 10)]),
                        World(.2, [Npc()]), Effect(.4, 41891),
                        World(.5, [Npc(30, 41819, .5, point: center), Npc(31, 41819, .5, point: center + Vector3.UnitX * 12),
                            Npc(32, 41819, .5, point: center + Vector3.UnitZ * 12)]),
                        Effect(.6, 41819, 30), Effect(.7, 41819, 31),
                        World(.8, [Npc(30), Npc(31), Npc(32)]),
                        World(.9, [Npc(action: 41828, at: .9, rotation: MathF.PI * .5f)]),
                        World(1, [Npc(rotation: MathF.PI * .5f)]),
                        Effect(1.1, 41828, position: center), World(1.2, [])]);
                    Seek(.25);
                    Check(Read(Read(Model(), "CrescentKnights")!, "Knockback") != null && dangers() == 1,
                        "Company actual Finish retains exact projected knockback constraint");
                    Solve(center - Vector3.UnitX * 15, p => Vector3.Distance(
                        p + 15 * Vector3.Normalize(p - (center + Vector3.UnitX * 10)), center) <= 20,
                        "BlastKnuckles circle projection");
                    Seek(.55);
                    Check(Match("/crescent/safespot/KnuckleCrusher").Length == 1
                        && Lines().Count(p => ((string)Read(p, "Id")!).Contains("/crescent/movement/KnuckleCrusher")) == 1,
                        "Company third crusher publishes R2 safe outline and movement hint");
                    Seek(.75);
                    Check(Match("/crescent/safespot/KnuckleCrusher").Length == 0,
                        "Company two actual Effects consume special safespot without clearing raw casts");
                    Seek(1.05);
                    Check(Match("/aoe/").Length == 3, "Company actual exaflare future-first publication");
                    Seek(1.15);
                    var line = Items(Read(Model(), "CrescentKnights")!, "Lines").Single();
                    var (advanceX, advanceZ) = Math.SinCos(MathF.PI * .5f);
                    Check((int)Read(line, "Left")! == 5 && (Vector3)Read(Read(line, "Cast")!, "Origin")!
                        == center + 7f * new Vector3((float)advanceX, 0, (float)advanceZ),
                        "Company first real Effect uses supplied target position");
                }
                if (key == "CE110FlameOfDusk")
                {
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 41379, at: .1)]), World(.2, [Npc()]),
                        World(.3, [Npc(30, dataId: 0x46D2, point: center + Vector3.UnitX * 10)]),
                        Effect(.4, 41371, target: 30),
                        World(.5, [Npc(action: 41397, at: .5)]), World(.6, [Npc()]),
                        World(.7, [Npc(action: 41374, at: .7)]), World(.8, [Npc()]),
                        Effect(.9, 41371, target: 30),
                        World(1, [Npc(action: 42033, at: 1)]), World(1.1, [Npc()]), World(1.2, [])]);
                    Seek(.45);
                    Check(Read(Read(Model(), "CrescentMolt")!, "Knockback") != null && dangers() == 1,
                        "Molt actual ActivateHusk follows live target position into exact projection");
                    Solve(center - Vector3.UnitX * 15, p => Vector3.Distance(
                        p + 20 * Vector3.Normalize(p - (center + Vector3.UnitX * 10)), center) <= 18,
                        "Molt custom R18 projection");
                    Seek(.65);
                    Check(Read(Read(Model(), "CrescentMolt")!, "Knockback") == null, "Molt ordinary Finish consumes knockback");
                    Seek(.95);
                    Check(Match("/aoe/").Length == 1 && Items(Read(Model(), "CrescentMolt")!, "Pending").Length == 0,
                        "Molt actual husk creates locked donut");
                    Seek(1.15);
                    Check(Match("/aoe/").Length == 0, "Molt ordinary Finish consumes first published AOE");
                }
                if (key == "CE111SharkAttack")
                {
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(30, 41687, .1, point: new(-107, 0, -850)),
                            Npc(31, 41687, .1, point: new(-99, 0, -850))]),
                        World(.2, [Npc(30, point: new(-107, 0, -850)), Npc(31, point: new(-99, 0, -850))]),
                        Effect(.3, 43151, 30), Effect(.4, 43151, 31),
                        World(.5, [Npc(action: 41686, at: .5)]), World(.6, [Npc()]),
                        Effect(.7, 41682, position: center + Vector3.UnitX * 3), World(12, [])]);
                    Seek(.25);
                    var shark = Read(Model(), "CrescentShark")!;
                    Check(Items(shark, "Inner").Length == 35 && Items(shark, "Outer").Length == 59
                        && Match("/aoe/").Length == 10, "Shark both independent full precomputed queues and five previews each");
                    Seek(.45);
                    shark = Read(Model(), "CrescentShark")!;
                    Check((int)Read(shark, "InnerCasts")! == 1 && (int)Read(shark, "OuterCasts")! == 1
                        && Items(shark, "Inner").Length == 35 && Items(shark, "Outer").Length == 59,
                        "Shark real effects move independent cursors without deleting raw predictions");
                    Seek(.65);
                    Check(Match("/aoe/").Length == 0, "Shark new visual resets both cursors and queues");
                    Seek(.75);
                    Check(Items(Read(Model(), "CrescentShark")!, "Tidal").Length == 1 && Match("/aoe/").Length == 1,
                        "Shark teleport real target position creates Tidal prediction");
                    Seek(10.1);
                    Solve(center, p => Vector3.Distance(p, center + Vector3.UnitX * 3) > 20,
                        "Tidal shifted circle within actual clipped arena");
                }
                if (key == "CE112EternalWatch")
                {
                    var sphere = center + Vector3.UnitZ * 10;
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(30, dataId: 0x46CD, point: sphere)]),
                        World(.2, [Npc(30, dataId: 0x46CD, point: sphere, status: 2536, param: 0x224)]),
                        World(.3, [Npc(action: 41287, at: .3, rotation: 0)]),
                        World(.4, [Npc()]), World(.5, [Npc(30, action: 41295, at: .5, dataId: 0x46CD, point: sphere)]),
                        World(.6, [Npc(30, dataId: 0x46CD, point: sphere)]), World(1, [])]);
                    Seek(.35);
                    Check(Items(Read(Model(), "CrescentSpheres")!, "Pending").Length == 1
                        && Match("/aoe/").Length == 2, "EternalWatch status-linked sphere and ordinary fast cone coexist");
                    Seek(.45);
                    Check(Match("/aoe/").Length == 1, "EternalWatch fast Finish retains future surge");
                    Solve(sphere, p => Vector3.Distance(p, sphere) > 15, "EternalWatch surge escape");
                    Seek(.65);
                    Check(Items(Read(Model(), "CrescentSpheres")!, "Pending").Length == 0 && Match("/aoe/").Length == 0,
                        "EternalWatch surge Finish consumes matching original sphere identity");
                }
                if (oid == 0x46B5)
                {
                    var actors = Initial();
                    actors.Add(Npc(30, dataId: 0x46B6, point: center + Vector3.UnitZ * 8,
                        status: 2193, param: 0x344));
                    load(id, [Header(territory), World(0, actors, true),
                        World(.1, [Actor(100, 0, center + Vector3.UnitX * 8, subKind: 4, stackedStatus: 4211)]),
                        World(.2, [Npc(action: 41250, at: .2)]), World(.3, [Npc()]), World(1, [])]);
                    Seek(.15);
                    Check(Match("/aoe/").Length == 2 && dangers() == 2,
                        "Scourge viewer status chooses exact fire trap list and clock");
                    Seek(.35);
                    Check(Match("/aoe/").Length == 0 && dangers() == 0, "Scourge any watched trap Finish clears entire round");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 41170, at: .1, rotation: 0)]), World(8, [])]);
                    Seek(6.8);
                    Solve(center + Vector3.UnitZ * 8, p => p.Z < center.Z || MathF.Abs(p.X - center.X) > p.Z - center.Z,
                        "Scourge cone with exported polygon");
                }
                if (key == "CE114OnTheHunt")
                {
                    var actors = Initial();
                    actors.Add(Npc(30, dataId: 0x46DE, point: center + Vector3.UnitX * 10));
                    actors.Add(Npc(31, dataId: 0x46DD, point: center + Vector3.UnitZ * 20));
                    load(id, [Header(territory), World(0, actors, true),
                        World(.1, [Npc(30, dataId: 0x46DE, point: center + Vector3.UnitX * 10, status: 2193)]),
                        Event(.2, "Tether", new { SourceId = 20UL, TargetId = 31UL, TetherId = (ushort)312 }),
                        World(.3, [Npc(action: 41412, at: .3)]), World(.4, [Npc()]),
                        Effect(.5, 41402), Effect(.6, 41403), Effect(.7, 41414), World(1, [])]);
                    Seek(.45);
                    Check(Match("/aoe/").Length == 2 && Items(Model(), "CrescentRaidwides").Length == 1,
                        "Hunt actual status tether and independent delayed clock");
                    Seek(.55);
                    Check(Match("/aoe/").Length == 1, "Hunt ray Effect preserves pulse");
                    Seek(.75);
                    Check(Match("/aoe/").Length == 0 && Items(Model(), "CrescentRaidwides").Length == 0,
                        "Hunt independent real Effects consume each list");
                }
                if (key == "CE201FamiliarTactics")
                {
                    var actors = Initial();
                    actors.Add(Npc(30, dataId: 0x4BDA, point: center));
                    load(id, [Header(territory), World(0, actors, true),
                        World(.1, [Npc(30, dataId: 0x4BDA, point: center + Vector3.UnitX)]),
                        Effect(.2, 47531, source: 30), Effect(.3, 47539), World(2.5, []),
                        World(2.6, [Npc(40, 47543, 2.6, point: center + Vector3.UnitX * 20)]),
                        Effect(9.7, 47543, source: 40), Effect(9.8, 47543, source: 40), World(10, [])]);
                    // Seek ends with another no-input update, which correctly
                    // resets source movement. Inspect a single real input frame.
                    Seek(0);
                    ApplyFrame(.1, [Npc(30, dataId: 0x4BDA, point: center + Vector3.UnitX)]);
                    Check(Match("/aoe/").Length == 1 && dangers() == 2 && Items(Snapshot(), "GoalAreas").Length == 1,
                        $"Familiar current blade display original vector capsule and weight10 preference: previews={Match("/aoe/").Length} dangers={dangers()} goals={Items(Snapshot(), "GoalAreas").Length}");
                    Solve(center, p => Vector3.Distance(p, center + Vector3.UnitX) > 6 && p.X < center.X + .5f,
                        "moving blade escape opposite predicted direction");
                    Seek(.25);
                    Check(Match("/aoe/").Length == 0 && dangers() == 0, "Familiar real blade Effect retires spawned actor immediately");
                    Seek(.35);
                    Check(Match("/aoe/").Length == 1, "Familiar live helper pulse uses activity lifetime");
                    Seek(2.51);
                    Check(Match("/aoe/").Length == 0, "Familiar helper expires without actor destroy");
                    Seek(2.7);
                    Check(Match("/aoe/").Length == 1 && Items(Snapshot(), "GoalAreas").Length == 3,
                        "Familiar impact danger with disjoint source additive goal scores");
                    Seek(9.9);
                    Check(Match("/aoe/").Length == 0, "Familiar actual GlobalSequence event path consumes cast queue");
                }
                if (key is "CE204AlabasterGuardian" or "CE209WhatGoesAround")
                {
                    var actions = rules.Single(r => Read(r, "Component")!.ToString() is "AlabasterAOEs" or "WhatGoesAroundAOEs");
                    var custom = new List<string> { Header(territory), World(0, Initial(), true) };
                    foreach (var (action, index) in ((uint[])Read(actions, "Actions")!).Select((a, i) => (a, i)))
                    {
                        var at = index * 12 + .1d;
                        custom.Add(World(at, [Npc(action: action, at: at, point: center + Vector3.UnitX * 3)]));
                        custom.Add(Effect(at + 7.3d, action));
                    }
                    custom.Add(World(100, []));
                    load(id, custom);
                    foreach (var (action, index) in ((uint[])Read(actions, "Actions")!).Select((a, i) => (a, i)))
                    {
                        Seek(index * 12 + .25d);
                        Check(Match("/aoe/").Length == 1 && dangers() == (action == 0xB848 ? 2 : 1),
                            $"{key} source validated cast publishes matching shape {action}: previews={Match("/aoe/").Length} dangers={dangers()}");
                        Seek(index * 12 + 7.6d);
                        Check(Match("/aoe/").Length == 0, key + " real Effect consumes validated pending " + action);
                    }
                    Release();
                    if (key == "CE204AlabasterGuardian")
                    {
                        var actors = Initial();
                        actors.Add(Npc(30, dataId: 0x4BBF, point: center + Vector3.UnitX * 5));
                        load(id, [Header(territory), World(0, actors, true),
                            World(.1, [Npc(action: 0xB83E, at: .1)]), World(.2, [Npc()]),
                            Effect(7.4, 0xB83E), Effect(9.6, 0xB841), World(10, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 1 && (ulong)Read(Script(), "PlannedTargetId")! == 30,
                            "Alabaster opposite queue survives Finish with adds priority1");
                        Seek(7.5);
                        Check(Match("/aoe/").Length == 1, "Alabaster first Effect promotes opposite half");
                        Seek(9.7);
                        Check(Match("/aoe/").Length == 0, "Alabaster second Effect clears sequence");
                    }
                    else
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: 0xB84C, at: .1, rotation: 0)]), World(8, [])]);
                        Seek(.2);
                        Check(Items(Snapshot(), "GoalAreas").Length == 1, "WhatGoesAround live Current publishes weak rim preference5");
                        Solve(center, p => MathF.Abs(p.X - center.X) > 6.5f && Vector3.Distance(p, center) >= 16,
                            "Current lane and weak outer rim preference");
                        Seek(6.8);
                        Solve(center, p => MathF.Abs(p.X - center.X) > 6.5f,
                            "Current urgent lane escape before distant preference");
                    }
                }
                if (key is "CE205GluttonousCursefiend" or "CE206RebelliousFamiliar" or "CE207IslandKidnapper")
                {
                    var component = key == "CE205GluttonousCursefiend" ? "AlgolAOEs"
                        : key == "CE206RebelliousFamiliar" ? "TopazRay" : "KidnapperAOEs";
                    var actions = (uint[])Read(rules.Single(r => (string)Read(r, "Component")! == component), "Actions")!;
                    var custom = new List<string> { Header(territory), World(0, Initial(), true) };
                    foreach (var (action, index) in actions.Select((a, i) => (a, i)))
                    {
                        var at = index * 12 + .1d;
                        custom.Add(World(at, [Npc(action: action, at: at)]));
                        custom.Add(Effect(at + 7.4d, action));
                        custom.Add(World(at + 8, [Npc()]));
                    }
                    custom.Add(World(actions.Length * 12 + 1, []));
                    load(id, custom);
                    Seek(.01);
                    var baseline = Match("/aoe/").Length;
                    foreach (var (_, index) in actions.Select((a, i) => (a, i)))
                    {
                        Seek(index * 12 + .25d);
                        Check(Match("/aoe/").Length == baseline + 1 && dangers() > 0,
                            key + " production validated cast, original preview and risky navigation");
                        Seek(index * 12 + 7.6d);
                        Check(Match("/aoe/").Length == baseline, key + " real Effect consumes matching pending cast");
                    }
                    Release();
                    if (key == "CE205GluttonousCursefiend")
                    {
                        load(id, [Header(territory), World(0, [Npc(1), Npc(), Player(point: center + new Vector3(-4, 0, 7)), Player(101)], true),
                            World(.1, [Npc(action: 0xBBF1, at: .1)]),
                            Effect(.3, 0xBBF2, rotation: 30000), Effect(.5, 0xBBF2, rotation: 27000),
                            World(2, [])]);
                        Seek(.4);
                        Check(Match("/displacement/AlgolDrawIn/background/").Length == 3
                            && Lines().Any(l => ((string)Read(l, "Id")!).Contains("/displacement/AlgolDrawIn/movement/")),
                            $"Algol actual Effect Rotation produces current, next and safe sectors plus pull preview: backgrounds={Match("/displacement/AlgolDrawIn/background/").Length}, lines={Lines().Length}");
                        Check(Items(Snapshot(), "GoalAreas").Length == 1 && dangers() >= 3,
                            "Algol native sweep three timed constraints and weak trailing goal");
                        Seek(1.4);
                        Check(Match("/displacement/AlgolDrawIn/background/").Length == 0,
                            "Algol stale sweep expiry clears actual previews");
                        Release();
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: 0xBBF1, at: .1)]), Effect(.3, 0xBBF2), World(2, [])]);
                        Seek(.4);
                        Check(Match("/displacement/AlgolDrawIn/background/").Length == 0
                            && Items(Snapshot(), "GoalAreas").Length == 0
                            && ((string?)Read(Script(), "MechanicHintsText"))?.Contains("缺少技能效果方向") == true,
                            "Legacy missing Effect rotation withdraws prediction with visible diagnostic");
                    }
                    else if (key == "CE206RebelliousFamiliar")
                    {
                        var actors = Initial();
                        actors.Add(Npc(30, dataId: 0x4C50, point: center + new Vector3(-5, 0, -2)));
                        actors.Add(Npc(31, dataId: 0x1EC045));
                        load(id, [Header(territory), World(0, actors, true),
                            World(.1, [Npc(action: 0xBC98, at: .1)]),
                            Event(.2, "PlayActionTimeline", new { SourceId = 30UL, TimelineId = (ushort)0x2489, Timestamp = Start.AddSeconds(.2) }),
                            Event(.3, "EObjAnimation", new { SourceId = 31UL, Param1 = (ushort)0, Param2 = (ushort)2, Timestamp = Start.AddSeconds(.3) }),
                            World(.4, [Npc(action: 0xBCA1, at: .4, point: center - Vector3.UnitZ * 15, rotation: 0)]),
                            World(.5, [Npc(40, action: 0xBCA0, at: .5, point: center + Vector3.UnitZ * 15, rotation: 0)]),
                            Effect(.8, 0xC163), Effect(1, 0xC162), World(17, [])]);
                        Seek(.35);
                        Check(Match("/aoe/").Length > 4, "Ruby actual PAT and wall EAnim selects danger cells");
                        Seek(.6);
                        var circleLines = Lines().Where(l => ((string)Read(l, "Id")!).Contains("/displacement/CircularKnockback/movement/")).ToArray();
                        Check(circleLines.Length == 2, "Gemstone production draws connected aside then circle arrows");
                        Seek(.9);
                        Check(Lines().Count(l => ((string)Read(l, "Id")!).Contains("/displacement/CircularKnockback/movement/")) == 1,
                            "Gemstone C163 switches to remaining live circle arrow");
                        Seek(16);
                        Check(Match("/aoe/").Length == 4, "Ruby strict timeout clears cells while lethal boundary remains");
                    }
                    else
                    {
                        var actors = Initial();
                        actors.Add(Npc(30, dataId: 0x4BE3, point: center + Vector3.UnitX * 16));
                        actors.Add(Npc(31, dataId: 0x4BE2, point: center + Vector3.UnitX * 5));
                        load(id, [Header(territory), World(0, actors, true),
                            World(.1, [Npc(action: 0xBC7A, at: .1, rotation: 0)]),
                            World(.2, [Npc(30, action: 0xB953, at: .2, dataId: 0x4BE3, point: center + Vector3.UnitX * 14)]),
                            Effect(1, 0xB950), World(2, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 2 && Items(Snapshot(), "GoalAreas").Length == 1,
                            "Kidnapper moving emitter and hurricane publish live hazards with gust goal");
                        Check(Lines().Any(l => ((string)Read(l, "Id")!).Contains("/displacement/GustKnockback/movement/")),
                            "Kidnapper authoritative cast direction drives displacement preview");
                        Solve(center, p => Vector3.Distance(p + Vector3.UnitZ * 24, center) <= 22,
                            "gust projected landing within original safe radius");
                        Seek(1.2);
                        Check(Items(Snapshot(), "GoalAreas").Length == 0, "Kidnapper real GustHit releases gust constraint and goal");
                    }
                }
                if (key == "CE208AwakenedHydra")
                {
                    var actions = (uint[])Read(rules.Single(r => (string)Read(r, "Component")! == "HydraAOEs"), "Actions")!;
                    foreach (var action in actions)
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: action, at: .1)]), Effect(7.4, action), World(20, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 1 && dangers() == 1, "Hydra production validated preview/navigation " + action);
                        Seek(7.6);
                        Check(Items(Read(Model(), "crescentHydraAoes")!, "Pending").Length == 0,
                            "Hydra Effect clears validated cast independently of poison pool");
                        Release();
                    }
                    var sequence = new List<string> { Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 0xB86C, at: .1, rotation: 0)]),
                        World(.2, [Npc(1, action: 0xB86D, at: .2)]) };
                    for (var i = 1; i < 6; ++i)
                    {
                        sequence.Add(World(i, [Npc()]));
                        sequence.Add(World(i + .1, [Npc(action: 0xB86C, at: i + .1, rotation: i * .8f)]));
                    }
                    sequence.Add(Effect(5.3, 0xB86D, source: 1));
                    sequence.Add(World(5.6, [Npc(action: 0xC5F3, at: 5.6, rotation: 1.8f)]));
                    sequence.Add(Effect(5.8, 0xC5F1));
                    sequence.Add(World(30, []));
                    load(id, sequence);
                    Seek(5.2);
                    Check(Match("/aoe/").Length == 0, "Hydra demonstrations remain hidden");
                    Seek(5.4);
                    Check(Match("/aoe/").Length == 6 && dangers() == 2,
                        "Hydra visual Effect publishes six steps with only current and next risky");
                    Seek(5.9);
                    Check(Match("/aoe/").Length == 5, "Hydra authoritative Effect consumes a learned step");
                    Seek(25);
                    Check(Match("/aoe/").Length == 0 && dangers() == 0, "Hydra strict step expiry clears outputs");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true), Effect(.1, 0xB851),
                        Effect(.3, 0xB859), World(2, [])]);
                    Seek(.2);
                    Check(Match("/aoe/").Length == 1 && dangers() == 1, "Hydra resolved spill creates growing poison pool");
                    Seek(1.6);
                    Check(Match("/aoe/").Length == 0 && dangers() == 0, "Hydra authoritative tick shortens poison lifetime");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 0xB857, at: .1, point: center + Vector3.UnitZ * 8)]), World(8, [Npc()])]);
                    Seek(6);
                    Check(Items(Model(), "Eyes").Length == 1
                        && (DateTime)Read(Items(Model(), "Eyes")[0], "Activation")! == Start.AddSeconds(.1).AddSeconds(7f + .3f - .75d),
                        "Hydra actual DLL gaze retains NPC float lead and locked eye");
                    Check(!(bool)Read(Read(Read(Script(), "Hints")!, "_facing")!, "_hasRequest")!,
                        "Hydra gaze planning does not execute facing in replay");
                    Seek(8);
                    Check(Items(Model(), "Eyes").Length == 0, "Hydra watched gaze Finish releases eye");
                }
                if (key == "CE210AcceptNoImitators")
                {
                    var actions = (uint[])Read(rules.Single(r => (string)Read(r, "Component")! == "MorphingMageAOEs"), "Actions")!;
                    foreach (var action in actions)
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: action, at: .1)]), Effect(7.4, action), World(20, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 1 && dangers() == (action == 0xBCEE ? 3 : 2),
                            "Mage production validated preview/navigation, cross retains both arms " + action);
                        Seek(7.6);
                        Check(Items(Read(Model(), "crescentMageAoes")!, "Pending").Length == 0,
                            "Mage real Effect consumes matching validated cast");
                        Release();
                    }
                    object[] Rings(ushort extra) =>
                    [
                        Npc(20, point: center + Vector3.UnitX * 7.8f, status: 1909, param: extra),
                        Npc(30, point: center - Vector3.UnitX * 7.8f, status: 1909, param: extra),
                        Npc(31, point: center + Vector3.UnitZ * 7.8f, status: 1909, param: extra),
                        Npc(32, point: center - Vector3.UnitZ * 7.8f, status: 1909, param: extra),
                    ];
                    load(id, [Header(territory), World(0, Initial(), true), World(.1, Rings(1)),
                        World(.5, Rings(7)), World(3, [])]);
                    Seek(.2);
                    Check(Match("/aoe/").Length == 4 && dangers() == 5,
                        "Mage current growth circles draw while full final footprints constrain navigation");
                    Solve(center, p => new[] { center + Vector3.UnitX * 7.8f, center - Vector3.UnitX * 7.8f,
                            center + Vector3.UnitZ * 7.8f, center - Vector3.UnitZ * 7.8f }
                        .All(origin => Vector3.Distance(origin, p) >= 17.5f),
                        "Made Magic final footprint pocket before growing pulses");
                    Seek(2.6);
                    Check(Match("/aoe/").Length == 0 && dangers() == 1,
                        "Mage final hold retires whole wave without persistent-status rebuild");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(1, action: 0xBCD7, at: .1, point: center + new Vector3(17, 0, 8))]),
                        Effect(10, 0xBCD8, source: 1), World(20, [])]);
                    Seek(.2);
                    Check(Match("/aoe/").Length == 0 && Items(Snapshot(), "GoalAreas").Length == 1,
                        "Mage early route publishes center preference before lane display lead");
                    var proximity = Read(Items(Snapshot(), "GoalAreas").Single(), "Geometry")!;
                    var priorityAt = proximity.GetType().GetMethod("PriorityAt")!;
                    Check((float)priorityAt.Invoke(proximity, [center + Vector3.UnitX * 10])! == 2.5f,
                        "Mage production geometry retains continuous distance score");
                    Solve(center + Vector3.UnitX * 18, p => Vector3.Distance(p, center) < 2,
                        "Mage continuous center preference drives the real solver");
                    Seek(7.7);
                    Check(Match("/aoe/").Length == 1 && dangers() == 2,
                        "Mage lane opens on its own clock with boundary still active");
                    Seek(16);
                    Check(Match("/aoe/").Length == 0 && Items(Snapshot(), "GoalAreas").Length == 0,
                        "Mage final phase expiry releases route and center goal");
                    Check(Match("/displacement/LethalBoundary/background/").Length == 2,
                        "Mage visible boundary uses dedicated inner band and fence outline");
                }
                if (key == "CE215ManyMouthsToFeed")
                {
                    var actions = (uint[])Read(rules.Single(r => (string)Read(r, "Component")! == "ManyMouthsAOEs"), "Actions")!;
                    foreach (var action in actions)
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: action, at: .1)]), Effect(7.4, action), World(20, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == (action == 0xB870 ? 3 : 2)
                            && dangers() == (action == 0xB870 ? 4 : 2),
                            "Mouths all ordinary actions and independent poison forecasts " + action);
                        Release();
                    }
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 0xB875, at: .1, rotation: .713f)]),
                        World(.2, [Npc(point: center + Vector3.UnitX * 7, rotation: -1.9f)]),
                        Effect(.5, 0xB875), World(20, [])]);
                    Seek(.3);
                    Check(Match("/aoe/").Length == 2 && dangers() == 2, "Mouths Finish keeps locked side lash plus boundary");
                    Seek(.6);
                    Check(Match("/aoe/").Length == 1 && dangers() == 1, "Mouths matching real event clears side lash");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 0xB870, at: .1)]),
                        Effect(8, 0xB871), Effect(8.1, 0xB871), World(20, [])]);
                    Seek(.3);
                    Solve(center, p => Vector3.Distance(p, center) >= 22.5f
                        && Vector3.Distance(p, center) < 24.5f, "Mouths final expanding poison footprint and lethal boundary");
                    Seek(8.2);
                    var venom = Read(Model(), "CrescentVenom")!;
                    var visible = venom.GetType().GetMethod("Visible", BindingFlags.Instance | BindingFlags.NonPublic)!;
                    var warning = ((IEnumerable)visible.Invoke(venom, [Start.AddSeconds(8.2)])!).Cast<object>().Single();
                    Check((float)Read(Read(warning, "Shape")!, "Radius")! == 10f,
                        "Mouths real nonzero GlobalSequence pulse events both advance forecast");
                    Seek(12);
                    Check(Match("/aoe/").Length == 1 && dangers() == 1, "Mouths forecast strict expiry leaves permanent boundary");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(30, dataId: 0x4BCD, point: Vector3.Zero)]),
                        World(.2, [Npc(30, dataId: 0x4BCD, point: center + Vector3.UnitX * 10)]),
                        World(.4, [Npc(30, dataId: 0x4BCD, point: center + Vector3.UnitX * 35)]), World(20, [])]);
                    Seek(.15);
                    Check(dangers() == 1 && Items(Snapshot(), "HardObstacles").Length == 0,
                        "Mouths uninitialized puddle remains excluded");
                    Seek(.3);
                    Check(dangers() == 1 && Items(Snapshot(), "HardObstacles").Length == 1
                        && Match("/aoe/").Length == 2, "Mouths moved live puddle publishes source temporary obstacle");
                    Seek(.5);
                    Check(dangers() == 1 && Items(Snapshot(), "HardObstacles").Length == 0,
                        "Mouths out-of-range puddle removes navigation");
                }
                if (key == "CE211DoubledTrouble")
                {
                    var actions = (uint[])Read(rules.Single(r => (string)Read(r, "Component")! == "CalofisteriAOEs"), "Actions")!;
                    foreach (var action in actions)
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: action, at: .1)]), Effect(7.4, action), World(20, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 1 && dangers() == (action == 0xB7E5 ? 2 : 1),
                            "Hair ordinary validated shapes and draw-only pull " + action);
                        Release();
                    }
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 0xC603, at: .1, rotation: 0),
                            Npc(30, action: 0xC604, at: .1, rotation: MathF.PI, duration: 9)]),
                        Effect(7.4, 0xC603), World(20, [])]);
                    Seek(.3);
                    Check(Match("/aoe/").Length == 2 && dangers() == 1 && Items(Snapshot(), "GoalAreas").Length == 1,
                        "Hair first cut only risky with fractional staging goal");
                    var stage = Read(Items(Snapshot(), "GoalAreas").Single(), "Geometry")!;
                    Check((float)stage.GetType().GetMethod("PriorityAt")!.Invoke(stage, [center - Vector3.UnitZ * 2])! == .75f,
                        "Hair production staging score remains below one");
                    Solve(center + Vector3.UnitZ * 8, p => p.Z - center.Z is >= -3 and <= -1,
                        "Hair first cut stages close to dividing line");
                    Seek(7.5);
                    Check(dangers() == 1 && Items(Snapshot(), "GoalAreas").Length == 0,
                        "Hair real first cut resolution promotes next danger and releases staging");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(30, dataId: 0x4BB9)]),
                        Event(.2, "ActionEffect", new { SourceId = 30UL, ActionId = 0xB7E0u, MainTargetId = 0UL,
                            Targets = new ulong[] { 999 }, GlobalSequence = 200u }),
                        Event(.4, "ActionEffect", new { SourceId = 30UL, ActionId = 0xB7E0u, MainTargetId = 100UL,
                            Targets = Array.Empty<ulong>(), GlobalSequence = 200u }), World(20, [])]);
                    Seek(.3);
                    Check(((IEnumerable)Read(Model(), "CrescentGarrotes")!).Cast<ulong>().Contains(30UL),
                        "Hair zero MainTarget and real nonempty Targets activates urgent add");
                    Seek(.5);
                    Check(!((IEnumerable)Read(Model(), "CrescentGarrotes")!).Cast<ulong>().Any(),
                        "Hair empty Targets overrides nonzero MainTarget and duplicate sequence");
                    Check((int)Read(Read(Model(), "CrescentHairPulls")!, "WeaveNumCasts")! == 2,
                        "Hair duplicate weave events still increment source counter");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 0xBF9C, at: .1, point: center + Vector3.UnitX * 10, castPoint: center - Vector3.UnitX * 10),
                            Npc(30, point: center + Vector3.UnitZ * 10)]),
                        Effect(.2, 0xB7DA, source: 30, position: center - Vector3.UnitZ * 10),
                        World(7.5, [Npc()]),
                        World(13.1, [Npc(40, action: 0xBF9D, at: 13.1, duration: 1,
                            point: center + Vector3.UnitZ * 10, castPoint: center - Vector3.UnitZ * 10)]),
                        Effect(14.4, 0xBF9D, source: 40), World(20, [])]);
                    Seek(.3);
                    Check(Match("/aoe/").Length == 2 && dangers() == 2,
                        "Hair long charge and marker event predict distinct dynamic lanes");
                    Seek(13.2);
                    var pending = Items(Read(Model(), "CrescentDashes")!, "Pending");
                    Check(pending.Length == 1 && (ulong)Read(pending.Single(), "Item2")! == 40,
                        "Hair real short cast replaces anonymous marker forecast");
                    Seek(14.5);
                    Check(dangers() == 0, "Hair real charge event removes promoted lane");
                    Release();
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 0xB7E5, at: .1, rotation: 0), Player(point: center + Vector3.UnitX * 3)]),
                        World(.2, [Npc()]), Effect(.3, 0xB9EF), World(20, [])]);
                    Seek(.4);
                    Check((bool)Read(Read(Model(), "CrescentHairPulls")!, "MissingRotation")!
                        && dangers() == 0 && Lines().Any(l => ((string)Read(l, "Id")!).Contains("/displacement/HairShearsPulls/movement/")),
                        "Hair missing Effect rotation keeps draw-only forecast and explicit diagnostic");
                    Check((int)Read(Read(Model(), "CrescentHairPulls")!, "ShearNumCasts")! == 1,
                        "Hair missing-direction event still retains shear source counter");
                    Seek(10);
                    Check(!(bool)Read(Read(Model(), "CrescentHairPulls")!, "MissingRotation")!,
                        "Hair expired forecast releases missing-direction diagnostic");
                }
                if (key == "CE212CursedResurgence")
                {
                    var actions = (uint[])Read(rules.Single(r => (string)Read(r, "Component")! == "CursedResurgenceAOEs"), "Actions")!;
                    foreach (var action in actions)
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: action, at: .1)]), Effect(7.4, action), World(20, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 5 && dangers() == 5,
                            "Cursed all six ordinary shapes plus independent four-edge boundary " + action);
                        Seek(7.5);
                        Check(dangers() == 4, "Cursed real Effect resolves shape without removing boundary");
                        Release();
                    }
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(30, dataId: 0x4C47, point: center + Vector3.UnitZ * 10)]),
                        Effect(.2, 0xBC8C), World(.4, [Npc(point: center + Vector3.UnitX * 7)]),
                        World(1.2, []), World(20, [])]);
                    Seek(.5);
                    Check(Items(Snapshot(), "HardObstacles").Length == 1 && dangers() == 5,
                        "Cursed persistent gas is an obstacle while live moving helper is a danger");
                    Check(Items(Snapshot(), "DangerAreas").Any(p =>
                        (Vector3)Read(Read(p, "Geometry")!, "Position")! == center + Vector3.UnitX * 7),
                        "Cursed pulse geometry follows live helper instead of event snapshot");
                    Seek(1.3);
                    Check(dangers() == 4 && Items(Snapshot(), "HardObstacles").Length == 1,
                        "Cursed strict pulse expiry preserves actor-lifetime gas obstacle");
                    Release();
                    ulong[][] effects = [new ulong[8], new ulong[8]];
                    effects[1][5] = 3UL | 100UL << 48;
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(30, dataId: 0x4C48, status: 1125, rotation: 0),
                            Player(point: center + Vector3.UnitZ * 8)]),
                        Event(.2, "ActionEffect", new { SourceId = 100UL, ActionType = (byte)1, ActionId = 10u,
                            MainTargetId = 999UL, Targets = new ulong[] { 999, 30 }, RawEffects = effects, GlobalSequence = 1u }),
                        World(.4, [Npc(30, dataId: 0x4C48, rotation: 0)]), World(20, [])]);
                    Seek(.15);
                    Check(dangers() == 4 && Items(Snapshot(), "GoalAreas").Length == 0
                        && Lines().Count(l => ((string)Read(l, "Id")!).Contains("/crescent/barrier/arc/")) == 48,
                        "Cursed unknown immunity displays four arcs without four arena-wide forbidden cones");
                    Seek(.3);
                    Check(dangers() == 7 && Items(Snapshot(), "GoalAreas").Length == 1
                        && Lines().Count(l => ((string)Read(l, "Id")!).Contains("/crescent/barrier/arc/")) == 36
                        && (ulong)Read(Script(), "PlannedTargetId")! == 30UL,
                        "Cursed complete player raw packet learns front, publishes three cones and prioritizes barrier over warded boss");
                    Solve(center + Vector3.UnitZ * 3, p => p.Z >= center.Z + 4 && Vector3.Distance(p, center + Vector3.UnitZ * 8) <= 4,
                        "Cursed safe-face radius4 weight20 goal feeds actual solver");
                    Seek(.5);
                    Check(dangers() == 4 && Items(Snapshot(), "GoalAreas").Length == 0
                        && !Lines().Any(l => ((string)Read(l, "Id")!).Contains("/crescent/barrier/arc/")),
                        "Cursed status loss releases learned cones goal and arcs");
                }

                if (key == "CE213WebOfTerror")
                {
                    foreach (var action in new uint[] { 0xC4C8, 0xC4C9, 0xC4CB, 0xC4CC, 0xC4CD })
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: action, at: .1)]), Effect(7.4, action), World(20, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 1 && dangers() == 2
                            && Match("/displacement/LethalBoundary/background/").Length == 2,
                            "Web ordinary shape and independent persistent deathwall " + action);
                        Seek(7.5);
                        Check(dangers() == 1, "Web real ordinary effect retains only permanent boundary");
                        Release();
                    }
                    var initial = Initial();
                    initial.AddRange([
                        Npc(30, dataId: 0x4DFB, point: center + Vector3.UnitX * 3),
                        Npc(31, dataId: 0x4DFB, point: center - Vector3.UnitX * 3),
                        Npc(32, dataId: 0x4DFB, point: center + Vector3.UnitZ * 3),
                        Npc(33, dataId: 0x4DFB, point: center - Vector3.UnitZ * 3)]);
                    load(id, [Header(territory), World(0, initial, true),
                        Effect(.01, 0xC4C1, source: 1, target: 31),
                        Effect(.02, 0xC4C2, source: 31, target: 33),
                        Effect(.03, 0xC4C2, source: 33, target: 30),
                        Effect(.04, 0xC4C2, source: 30, target: 32),
                        Event(.05, "Tether", new { SourceId = 1UL, TargetId = 30UL, TetherId = 0x1A4u }),
                        World(.1, [Npc(1, action: 0xC4C3, at: .1, duration: 5, tethers: [new { Id = 0x1A4u, TargetId = 30UL }])]),
                        World(.7, [
                            Npc(30, dataId: 0x4DFB, point: center + Vector3.UnitX * 25),
                            Npc(31, dataId: 0x4DFB, point: center - Vector3.UnitX * 25),
                            Npc(32, dataId: 0x4DFB, point: center + Vector3.UnitZ * 25),
                            Npc(33, dataId: 0x4DFB, point: center - Vector3.UnitZ * 25)]),
                        Effect(5.4, 0xC4C3, source: 1),
                        Effect(5.5, 0xC5F8),
                        World(5.6, [], removed: [31]),
                        World(20, [])]);
                    Seek(.2);
                    Check(Match("/aoe/").Length == 0 && dangers() == 1
                        && (ulong)Read(Script(), "PlannedTargetId")! is 30UL or 31UL or 32UL or 33UL,
                        "Web path stays hidden before display delay and daughter priority beats boss");
                    Seek(2.2);
                    Check(Match("/aoe/").Length == 3 && dangers() == 4,
                        "Web displays three sequential lanes and registers all three for navigation");
                    var lanes = Items(Snapshot(), "DangerAreas").Where(p =>
                        Read(Read(p, "Geometry")!, "Position") is Vector3).ToArray();
                    Check(lanes.Length != 0
                        && Lines().Any(l => ((string)Read(l, "Id")!).Contains("/crescent/web/line/")),
                        "Web real tether draws independently of authoritative effect chain");
                    Solve(center + new Vector3(-10, 0, 0), p => Vector3.Distance(p, center) < 19.5f,
                        "Web permanent outer ring and rolling lanes reach safe arena point");
                    Seek(5.55);
                    Check(Match("/aoe/").Length == 3 && dangers() == 4,
                        "Web aftershock rolls the three-segment window");
                    Seek(5.7);
                    Check(Match("/aoe/").Length == 0 && dangers() == 1,
                        "Web destruction cancels path while deathwall remains");
                }


                if (key == "CE214ForbiddenFolios")
                {
                    foreach (var action in new uint[] { 0xB8C5, 0xB8C9, 0xB8CB, 0xB8DD, 0xB8DC, 0xB8CA })
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: action, at: .1, point: center - Vector3.UnitZ * 10,
                                castPoint: center + Vector3.UnitZ * 10)]),
                            Effect(7.4, action), World(20, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 1 && dangers() == (action == 0xB8C9 ? 2 : 1),
                            $"Folios ordinary custom geometry and actual navigation {action}: previews={Match("/aoe/").Length}, dangers={dangers()}, ids={string.Join(",", previews().Select(p => Read(p, "Id")))}");
                        Seek(7.5);
                        Check(dangers() == 0, "Folios real effect consumes ordinary custom instance");
                        Release();
                    }
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(1, action: 0xB8C6, at: .1, duration: 2)]),
                        World(2.4, [Npc(1, point: center + Vector3.UnitX * 3)]), World(20, [])]);
                    Seek(.3);
                    Check(dangers() == 1, "Folios first cover publishes half-arena danger");
                    Seek(2.5);
                    Check(dangers() == 1 && Match("/aoe/").Length == 1,
                        "Folios cast finish predicts opposite cover from current actor position");
                    Seek(7.7);
                    Check(dangers() == 0, "Folios cover prediction strict timeout");
                    Release();

                    object Scholar(byte? level, uint correction)
                    {
                        var actor = JsonSerializer.SerializeToNode(Player())!;
                        actor["ForayLevel"] = level;
                        actor["Statuses"] = JsonSerializer.SerializeToNode(correction == 0 ? Array.Empty<object>()
                            : new object[] { new { Id = correction, Extra = 0, SourceId = 100UL,
                                ExpiresAt = Start.AddSeconds(100), SlotIndex = 59 } });
                        return actor;
                    }
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 0xB8D0, at: .1, duration: 10), Scholar(null, 0)]),
                        World(.4, [Scholar(20, 0x1396)]), World(.7, [Scholar(22, 0x1396)]),
                        World(1, [Scholar(null, 0x1396)]), World(20, [])]);
                    Seek(.3);
                    Check(dangers() == 1, "Folios unknown knowledge keeps every sector dangerous");
                    Seek(.5);
                    Check(dangers() == 1, "Folios real knowledge20 plus correction1 is divisible by3");
                    Seek(.8);
                    Check(dangers() == 0 && Match("/aoe/").Length == 0,
                        "Folios knowledge22 plus correction1 permits level3 sector");
                    Seek(1.1);
                    Check(dangers() == 1, "Folios missing level never falls back to combat level");
                    Release();

                    var books = Enumerable.Range(0, 5).Select(i => Npc((ulong)(30 + i), action: 0xB8DA,
                        at: .1, duration: 8, dataId: 0x4BD8,
                        point: center + new Vector3((i - 2) * 5, 0, 0))).ToArray();
                    load(id, [Header(territory), World(0, Initial(), true), World(.1, books), World(20, [])]);
                    Seek(.3);
                    Check(Items(Model(), "Towers").Length == 1, "Folios five books choose one actual tower");
                    var selected = Items(Model(), "Towers").Single();
                    var destination = (Vector3)Read(selected, "Origin")!;
                    Check(previews().Count(p => ((string)Read(p, "Id")!).Contains("/tower/")) >= 5,
                        "Folios every book has an independent visible safe outline");
                    Solve(center + Vector3.UnitZ * 12, p => Vector3.Distance(p, destination) < 3,
                        "Folios selected book alone supplies required soak destination");
                    Seek(10.5);
                    Check(Items(Model(), "Towers").Length == 0, "Folios book expiry clears selected tower");
                }


                if (key == "CE203AppallingBehavior")
                {
                    foreach (var action in new uint[] { 0xC271, 0xC273, 0xC53B, 0xC53D, 0xC280, 0xC282, 0xC285 })
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: action, at: .1)]),
                            World(.4, [Npc(action: action, at: .1, point: center + Vector3.UnitX * 5, rotation: 1.3f, castPoint: center)]),
                            Effect(7.4, action), World(20, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 2 && dangers() == 2,
                            "Appalling ordinary plus permanent fence " + action);
                        Seek(.5);
                        var ordinary = previews().Single(p => ((string)Read(p, "Id")!).Contains("/aoe/")
                            && Read(p, "Geometry")!.GetType().Name != "DonutGeometry");
                        var expectedOrigin = action is 0xC282 or 0xC285 ? center : center + Vector3.UnitX * 5;
                        Check((Vector3)Read(Read(ordinary, "Geometry")!, "Position")! == expectedOrigin,
                            "Appalling self AOE follows real helper and location AOE keeps cast point");
                        Seek(7.5);
                        Check(dangers() == 1, "Appalling real effect leaves only electric fence");
                        Release();
                    }
                    List<object> ChainInitial()
                    {
                        var actors = Initial();
                        for (var i = 0; i < 4; ++i)
                        {
                            var angle = i * MathF.PI / 2;
                            var point = center + new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * 20;
                            actors.Add(Npc((ulong)(1000 + i * 10), dataId: 0x4D90, point: point));
                            actors.Add(Npc((ulong)(996 + i * 10), dataId: 0x1EC02A, point: point));
                        }
                        return actors;
                    }
                    var chain = new List<string> { Header(territory), World(0, ChainInitial(), true),
                        World(.1, [Npc(1, action: 0xC26E, at: .1, duration: 5)]) };
                    for (var i = 0; i < 4; ++i)
                    {
                        chain.Add(Event(.2 + i * .1, "Tether", new { SourceId = (ulong)(1000 + i * 10),
                            TargetId = 1UL, TetherId = 0xEu }));
                        chain.Add(Event(.25 + i * .1, "EObjAnimation", new { SourceId = (ulong)(996 + i * 10),
                            Param1 = (ushort)0, Param2 = (ushort)(i % 2 == 0 ? 0x20 : 2) }));
                    }
                    chain.Add(Event(.7, "Tether", new { SourceId = 1000UL, TargetId = 1020UL, TetherId = 0xCFu }));
                    chain.Add(World(30, []));
                    load(id, chain);
                    Seek(.15);
                    Check(Match("/crescent/chain/prep").Length == 1 && Items(Snapshot(), "GoalAreas").Length == 1,
                        "Appalling reverse preparation has independent foreground outline and goal");
                    Seek(.6);
                    Check(Match("/aoe/").Length == 1, "Appalling reverse predicted instructions hidden before swap");
                    Seek(.8);
                    Check(Match("/aoe/").Length == 3 && Match("/crescent/chain/prep").Length == 0,
                        "Appalling swap publishes two learned instructions and clears prep");
                    var guide = Match("/crescent/chain/target").Single();
                    var guidePoint = (Vector3)Read(Read(guide, "Geometry")!, "Position")!;
                    Check(Items(Snapshot(), "GoalAreas").Length == 1,
                        "Appalling confirmed chain safe guide publishes one actual goal");
                    Solve(center, p => Vector3.Distance(p, guidePoint) <= 1.5f,
                        "Appalling safe guide goal and current circle danger reach the indicated stop");
                    Release();

                    var grid = Initial();
                    for (var i = 0; i < 4; ++i) grid.Add(Npc((ulong)(38 + i), rotation: i * .2f));
                    var roulette = new List<string> { Header(territory), World(0, grid, true),
                        World(.1, [Npc(1, action: 0xC27B, at: .1, duration: 5)]),
                        World(.5, Enumerable.Range(0, 4).Select(i => Npc((ulong)(38 + i), rotation: i * .2f + .5f))) };
                    for (var i = 0; i < 5; ++i)
                        roulette.Add(Effect(1 + .1 * i, (uint)(0xC27C + Math.Min(i, 2)), source: (ulong)(38 + Math.Min(i, 3))));
                    roulette.Add(World(30, []));
                    load(id, roulette);
                    Seek(.3);
                    Check(Match("/aoe/").Length == 2 && dangers() == 2, "Appalling roulette center exists before helper freshness");
                    Seek(.6);
                    Check(Match("/aoe/").Length == 6 && dangers() == 6, "Appalling roulette full five cells plus fence");
                    Solve(center, p => Vector3.Distance(p, center) > 5.5f && Vector3.Distance(p, center) < 19.5f,
                        "Appalling polar cells and fence feed actual solver");
                    Seek(1.5);
                    Check(dangers() == 1, "Appalling five real cell effects atomically clear grid");
                }

                if (key == "CE202TinyTerror")
                {
                    foreach (var action in new uint[] { 48323, 48324, 48325, 48319, 48318, 48321 })
                    {
                        load(id, [Header(territory), World(0, Initial(), true),
                            World(.1, [Npc(action: action, at: .1)]),
                            Effect(7.4, action), World(20, [])]);
                        Seek(.3);
                        Check(Match("/aoe/").Length == 1 && Match("/tiny/boundary/").Length == 2 && dangers() == 2,
                            "Tiny ordinary AOE and independent band/fence previews " + action);
                        Seek(7.5);
                        Check(dangers() == 1, "Tiny validated effect retains only permanent electric boundary");
                        Release();
                    }

                    // Authoritative resolving helpers work without orb movement history.
                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 48312, at: .1, point: center + Vector3.UnitZ * 14, duration: 6)]),
                        Effect(6.4, 48312), World(20, [])]);
                    Seek(.3);
                    Check(dangers() == 1 && Items(Snapshot(), "GoalAreas").Length == 1,
                        "Tiny distant holy publishes no early suppression and retains only dualcast preference");
                    Seek(2.5);
                    Check(dangers() == 2 && Items(Snapshot(), "GoalAreas").Length == 2,
                        "Tiny holy four-second gate adds projection and exact scored goal");
                    Solve(center, p =>
                    {
                        var delta = p - (center + Vector3.UnitZ * 14);
                        var length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
                        var landing = length > 0 ? p + 15 * delta / length : p;
                        return Vector3.Distance(landing, center) < 19;
                    }, "Tiny authoritative holy projection and continuous goal");
                    Seek(6.5);
                    Check(dangers() == 1, "Tiny holy effect clears reconstruction immediately");
                    Release();

                    load(id, [Header(territory), World(0, Initial(), true),
                        World(.1, [Npc(action: 48311, at: .1, point: center + Vector3.UnitZ * 14, duration: 2)]),
                        Effect(2.4, 48311), World(20, [])]);
                    Seek(2.5);
                    Check(dangers() == 2 && Match("/aoe/").Length == 1, "Tiny flare keeps fading visual danger");
                    Seek(3.4);
                    Check(dangers() == 1 && Match("/aoe/").Length == 0, "Tiny flare visual hold expires");
                    Release();

                    var pairs = Initial();
                    for (var i = 0; i < 4; ++i)
                    {
                        var pairOid = i % 2 == 0 ? 0x4C70u : 0x4C72u;
                        var midpoint = center + new Vector3(i * 2 - 3, 0, i * 3 - 6);
                        pairs.Add(Npc((ulong)(40 + i * 2), dataId: pairOid, point: midpoint - Vector3.UnitX * (4 - i)));
                        pairs.Add(Npc((ulong)(41 + i * 2), dataId: pairOid, point: midpoint + Vector3.UnitX * (4 - i)));
                    }
                    var sequence = new List<string> { Header(territory), World(0, pairs, true) };
                    for (var i = 0; i < 4; ++i)
                        sequence.Add(Event(.1, "Tether", new { SourceId = (ulong)(40 + i * 2), TargetId = (ulong)(41 + i * 2), TetherId = 415u }));
                    sequence.Add(World(.2, []));
                    sequence.Add(World(30, []));
                    load(id, sequence);
                    Seek(.3);
                    var upcoming = ((IEnumerable)Read(Model(), "CrescentTinyPairs")!.GetType().GetMethod("Upcoming", BindingFlags.Instance | BindingFlags.NonPublic)!
                        .Invoke(Read(Model(), "CrescentTinyPairs"), [Start.AddSeconds(.3), 4])!).Cast<object>().ToArray();
                    Check(upcoming.Length == 4 && upcoming.Select(e => (float)Read(e, "Distance")!).SequenceEqual(new float[] { 8, 6, 4, 2 }),
                        "Tiny separate replay packet ticks preserve already published batches");
                    Release();
                    var batchUpdates = new List<object>();
                    for (var i = 0; i < 4; ++i)
                    {
                        var pairOid = i % 2 == 0 ? 0x4C70u : 0x4C72u;
                        var midpoint = center + new Vector3(i * 2 - 3, 0, i * 3 - 6);
                        batchUpdates.Add(Npc((ulong)(40 + i * 2), dataId: pairOid,
                            point: midpoint - Vector3.UnitX * (4 - i),
                            tethers: [new { Id = (ushort)415, TargetId = (ulong)(41 + i * 2) }]));
                    }
                    load(id, [Header(territory), World(0, pairs, true), World(.1, batchUpdates), World(30, [])]);
                    Seek(.3);
                    upcoming = ((IEnumerable)Read(Model(), "CrescentTinyPairs")!.GetType().GetMethod("Upcoming", BindingFlags.Instance | BindingFlags.NonPublic)!
                        .Invoke(Read(Model(), "CrescentTinyPairs"), [Start.AddSeconds(.3), 4])!).Cast<object>().ToArray();
                    Check(upcoming.Length == 4 && upcoming.Select(e => (float)Read(e, "Distance")!).SequenceEqual(new float[] { 2, 4, 6, 8 }),
                        "Tiny same-frame tether snapshot builds mixed timeline in pair-length order");
                    Check(dangers() == 1 && Match("/aoe/").Length == 1,
                        "Tiny first holy leaves next flare visible and non-risky");
                    Seek(6.3);
                    Check(dangers() == 2, "Tiny mixed holy enters projection lead window");
                    Release();

                    load(id, [Header(territory), World(0, Initial().Concat([
                        Npc(30, dataId: 0x4C74, point: center + Vector3.UnitX * 4),
                        Npc(31, dataId: 0x4C74, point: center - Vector3.UnitX * 4),
                        Npc(32, dataId: 0x4C6E)]), true),
                        Event(.1, "Tether", new { SourceId = 32UL, TargetId = 30UL, TetherId = 422u }),
                        World(.3, [Npc(32, dataId: 0x4C6E,
                            tethers: [new { Id = (ushort)422, TargetId = 30UL }])]),
                        Event(.5, "TetherCancel", new { SourceId = 32UL }),
                        World(.6, [Npc(32, dataId: 0x4C6E)]), World(20, [])]);
                    Seek(.4);
                    Check((ulong)Read(Script(), "PlannedTargetId")! == 30
                        && Match("/tiny/comet/").Length == 2,
                        $"Tiny comet forced target and independent safe/blast outlines: target={Read(Script(), "PlannedTargetId")} previews={Match("/tiny/comet/").Length}");
                    Seek(.7);
                    Check(Match("/tiny/comet/").Length == 0 && (ulong)Read(Script(), "PlannedTargetId")! != 30,
                        "Tiny comet untether snapshot clears forced target and foreground");
                }

                // Same driver verifies reconstruction for every complete module;
                // shared owner/execution contracts are reused from the existing batch runner.
                Seek(.15);
                Check((bool)Read(Model(), "Active")!, key + " reverse Seek reconstructs active native model");
                Release();
                Console.WriteLine($"PASS native Crescent CE batch {key}: {cases.Length} ordinary action instances, custom event stream, real navigation and replay isolation");
            }
            catch (Exception ex)
            {
                failures.Add(new InvalidOperationException("Crescent CE batch " + key, ex));
                stop();
            }
        }
        if (failures.Count != 0) throw new AggregateException(failures);
    }
}
