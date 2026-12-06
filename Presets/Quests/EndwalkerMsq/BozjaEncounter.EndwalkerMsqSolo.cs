using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly string[] EndwalkerP1RuleOrder =
    [
        "Megaflare", "TidalWave", "Puddles", "JudgementBolt", "Hellfire", "AkhMorn",
        "StarBeyondStars", "TheEdgeUnbound", "WyrmsTongue", "NineNightsAvatar",
        "NineNightsHelpers", "VeilAsunder", "Exaflare", "DiamondDust", "DeadGaze",
        "MortalCoil", "TidalWave2"
    ];

    private static readonly string[] EndwalkerP2RuleOrder =
    [
        "AetherialRay", "SilveredEdge", "VeilAsunder", "SwiftAsShadow", "Candlewick",
        "AkhMorn", "Extinguishment", "WyrmsTongue", "UnmovingDvenadkatik", "TheEdgeUnbound2"
    ];

    private static readonly GeometryTemplate[] EwCandlewickShapes =
    [
        new CircleTemplate(10f),
        new DonutTemplate(10f, 30f),
    ];

    private static readonly GeometryTemplate[] WorthyParhelionShapes =
    [
        new CircleTemplate(10f),
        new DonutTemplate(10f, 15f),
        new DonutTemplate(15f, 20f),
    ];

    internal bool IsEndwalkerQuest => Definition.Key == "EndwalkerQuest";
    internal bool IsWorthyOfHisBack => Definition.Key == "WorthyOfHisBack";
    internal bool IsEndwalkerMsqSolo => IsEndwalkerQuest || IsWorthyOfHisBack;
    internal bool HasEndwalkerMsqSoloDrawing => IsEndwalkerMsqSolo && Active && Primary != null && !Completed;
    internal int EndwalkerMsqPhase => ewMsqPhase;
    internal IEnumerable<BozjaRule> EndwalkerMsqSoloRules
        => IsEndwalkerQuest
            ? (ewMsqPhase == 0 ? EndwalkerP1RuleOrder : EndwalkerP2RuleOrder)
                .Select(name => Definition.Rules.Single(r => r.Component == name))
            : Definition.Rules;

    // Shared state
    private int ewMsqPhase;
    private float ewMsqSampleRadius;
    private readonly List<BozjaExaflare> ewMsqExaLines = [];
    private int ewMsqExaVersion, ewMsqExaLastVersion, ewMsqExaLastCount;
    private readonly List<BozjaAoe> ewMsqExaPublished = [];
    private readonly List<(Vector3 Origin, DateTime Activation, int Step, long Gen)> ewMsqConcentric = [];
    private int ewMsqConcentricCasts, ewMsqConcentricLastVersion, ewMsqConcentricLastCount;
    private readonly List<BozjaAoe> ewMsqConcentricPublished = [];

    // Endwalker Quest state
    private BozjaActor? ewHellfireCaster;
    private DateTime ewHellfireInvertAt;
    private DateTime ewAkhMornAct;
    private BozjaActor? ewAkhMornTarget;
    private int ewAkhMornCasts;
    private BozjaActor? ewDiamondDustCaster;
    private DateTime ewDiamondDustAct;
    private DateTime ewRayAct;
    private int ewRayCasts;
    private long ewSilveredGen;
    private bool ewSilveredActive, ewSilveredCasting;
    private DateTime ewSilveredAct;
    private float ewSilveredRot;
    private int ewSilveredCasts;

    // WorthyOfHisBack state
    private BozjaCast? worthyArenaChange;
    private readonly List<BozjaAoe> worthyEpea = [];
    private readonly List<float> worthyConeRotations = [];
    private float worthyConeIncrement;
    private DateTime worthyConeActivation;
    private readonly List<(BozjaCast Cast, float Increment, int Remaining)> worthyConeSequences = [];
    private readonly List<BozjaAoe> worthyConePublished = [];
    private readonly List<DuelChaserState> worthyChasers = [];
    private readonly List<BozjaActor> worthyChaserTargets = [];
    private ulong worthyChaserMask;

    private static bool IsEndwalkerCustomRule(BozjaRule rule) => rule.Component is
        "TidalWave" or "Puddles" or "AkhMorn" or "NineNightsAvatar" or "Exaflare"
        or "DiamondDust" or "TidalWave2" or "AetherialRay" or "SilveredEdge" or "Candlewick";

    private static bool IsWorthyCustomRule(BozjaRule rule) => rule.Component is
        "ArenaChange" or "CircumzenithalArc" or "Enomotos" or "EpeaPteroenta"
        or "ParhelionDonut" or "ParhelionCone" or "AfflatusAzem" or "TrueHoly" or "Adds";

    internal bool EndwalkerMsqSoloRuleActive(BozjaRule rule)
    {
        if (IsEndwalkerQuest)
            return (ewMsqPhase == 0 ? EndwalkerP1RuleOrder : EndwalkerP2RuleOrder).Contains(rule.Component);
        return IsWorthyOfHisBack;
    }

    private void ClearEndwalkerMsqSolo()
    {
        if (!IsEndwalkerMsqSolo) return;
        ewMsqPhase = 0;
        ewMsqSampleRadius = Definition.SampleRadius;
        if (IsWorthyOfHisBack) Arena = EndwalkerMsqSoloCatalog.WorthyStartArena;
        ClearEndwalkerMsqPhaseState();
        worthyArenaChange = null;
        worthyEpea.Clear();
        worthyConeRotations.Clear();
        worthyConeIncrement = 0f;
        worthyConeActivation = default;
        worthyConeSequences.Clear();
        worthyConePublished.Clear();
        worthyChasers.Clear();
        worthyChaserTargets.Clear();
        worthyChaserMask = 0;
    }

    private void ClearEndwalkerMsqPhaseState()
    {
        ewMsqExaLines.Clear();
        ewMsqExaPublished.Clear();
        ewMsqExaVersion = ewMsqExaLastVersion = ewMsqExaLastCount = 0;
        ewMsqConcentric.Clear();
        ewMsqConcentricPublished.Clear();
        ewMsqConcentricCasts = ewMsqConcentricLastVersion = ewMsqConcentricLastCount = 0;
        ewHellfireCaster = null;
        ewHellfireInvertAt = default;
        ewAkhMornAct = default;
        ewAkhMornTarget = null;
        ewAkhMornCasts = 0;
        ewDiamondDustCaster = null;
        ewDiamondDustAct = default;
        ewRayAct = default;
        ewRayCasts = 0;
        ewSilveredActive = ewSilveredCasting = false;
        ewSilveredAct = default;
        ewSilveredRot = 0f;
        ewSilveredCasts = 0;
    }

    private void BeginEndwalkerMsqSolo()
    {
        ClearEndwalkerMsqSolo();
        var ruleNames = IsEndwalkerQuest ? EndwalkerP1RuleOrder : Definition.Rules.Select(r => r.Component).ToArray();
        ReplayEndwalkerMsqRules(ruleNames);
    }

    private void ReplayEndwalkerMsqRules(IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            var rule = Definition.Rules.Single(r => r.Component == name);
            foreach (var actor in Actors.Values)
            {
                if (actor.Cast != null) StartEndwalkerMsqRule(actor, rule);
                if ((IsEndwalkerQuest && name is "TidalWave" or "TidalWave2")
                    || (IsWorthyOfHisBack && name == "TrueHoly"))
                    foreach (var status in actor.Statuses.OfType<ReplayStatus>()) ImmuneStatus(actor, status, true);
            }
        }
    }

    private void EndwalkerMsqSoloStart(BozjaActor actor)
    {
        var ruleNames = IsEndwalkerQuest
            ? (ewMsqPhase == 0 ? EndwalkerP1RuleOrder : EndwalkerP2RuleOrder)
            : Definition.Rules.Select(r => r.Component);
        foreach (var name in ruleNames)
        {
            var rule = Definition.Rules.Single(r => r.Component == name);
            StartEndwalkerMsqRule(actor, rule);
        }
    }

    private bool StartEndwalkerMsqRule(BozjaActor actor, BozjaRule rule)
    {
        if (!actor.NativeNpc || actor.Cast is not { } cast) return false;
        var aid = cast.ActionId;
        if (!rule.Actions.Contains(aid)) return false;

        if (IsEndwalkerQuest)
        {
            switch (rule.Component)
            {
                case "Puddles":
                    ewHellfireCaster = actor;
                    ewHellfireInvertAt = Activation(actor);
                    return true;
                case "AkhMorn" when aid == 26924u:
                    ewAkhMornAct = Activation(actor);
                    ewAkhMornTarget = EwPlayerActor();
                    return true;
                case "AkhMorn":
                    return true;
                case "NineNightsAvatar":
                    Casts.Add(new(++serial, rule, actor, cast.Location with { Y = 0 }, cast.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                    return true;
                case "Exaflare" when aid == 26935u:
                {
                    var rot = cast.Rotation ?? actor.Actor.Rotation;
                    var (sin, cos) = ((float, float))Math.SinCos(rot);
                    ewMsqExaLines.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0f, Activation(actor)),
                        new Vector3(sin, 0f, cos) * 8f, 5, 2, 2.1d));
                    return true;
                }
                case "Exaflare":
                    return true;
                case "DiamondDust":
                    ewDiamondDustCaster = actor;
                    ewDiamondDustAct = Activation(actor);
                    return true;
                case "TidalWave":
                case "TidalWave2":
                    Casts.Add(new(++serial, rule, actor, cast.Location with { Y = 0 }, cast.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                    return true;
                case "AetherialRay" when aid == 26944u:
                    ewRayAct = Activation(actor);
                    return true;
                case "AetherialRay":
                    return true;
                case "SilveredEdge" when aid == 26946u:
                    ewSilveredActive = true;
                    ewSilveredCasting = true;
                    ewSilveredGen = ++serial;
                    ewSilveredAct = Activation(actor, 1.4d);
                    return true;
                case "SilveredEdge":
                    return true;
                case "Candlewick" when aid == 26949u:
                    ewMsqConcentric.Add((cast.Location with { Y = 0 }, Activation(actor, 2d), 0, ++serial));
                    return true;
                case "Candlewick":
                    return true;
            }
        }
        else if (IsWorthyOfHisBack)
        {
            switch (rule.Component)
            {
                case "ArenaChange":
                    worthyArenaChange = new(++serial, rule, actor, Center, 0f, Activation(actor, 1.3d));
                    return true;
                case "CircumzenithalArc":
                case "TrueHoly":
                    Casts.Add(new(++serial, rule, actor, cast.Location with { Y = 0 }, cast.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                    return true;
                case "Enomotos" when aid == 25603u:
                {
                    var rot = cast.Rotation ?? actor.Actor.Rotation;
                    var (sin, cos) = ((float, float))Math.SinCos(rot);
                    ewMsqExaLines.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0f, Activation(actor)),
                        new Vector3(sin, 0f, cos) * 5f, 9, 3, 1d));
                    return true;
                }
                case "Enomotos":
                    return true;
                case "EpeaPteroenta":
                    worthyEpea.Add(new(new(++serial, rule, actor, cast.Location with { Y = 0 }, cast.Rotation ?? actor.Actor.Rotation, Activation(actor)), false, false));
                    return true;
                case "ParhelionDonut" when aid == 25612u:
                    ewMsqConcentric.Add((cast.Location with { Y = 0 }, Activation(actor), 0, ++serial));
                    return true;
                case "ParhelionDonut":
                    return true;
                case "ParhelionCone" when aid == 25610u:
                    worthyConeRotations.Add(cast.Rotation ?? actor.Actor.Rotation);
                    InitWorthyParhelionCone(rule);
                    return true;
                case "ParhelionCone":
                    return true;
                case "AfflatusAzem" when aid == 25617u:
                {
                    var pos = cast.Location with { Y = 0 };
                    BozjaActor? target = null;
                    var minDist = float.MaxValue;
                    foreach (var cand in worthyChaserTargets)
                    {
                        var d = DistanceSquared(cand.Actor.Position, pos);
                        if (d < minDist) { minDist = d; target = cand; }
                    }
                    if (target != null)
                    {
                        worthyChaserTargets.Remove(target);
                        if (ViewerSlot(target) is >= 0 and < 64 and var s) worthyChaserMask &= ~(1UL << s);
                        worthyChasers.Add(new(++serial, rule, actor, target, pos, 0f, 5f, 2.1f, 5, 5, Activation(actor)));
                    }
                    return true;
                }
                case "AfflatusAzem":
                    return true;
            }
        }

        if (rule.Kind == BozjaRuleKind.Gaze)
            Eyes.Add(new(++serial, actor.Actor.Position with { Y = 0 }, Activation(actor), false, actor.Actor.Id, Precise: true, Range: rule.GazeRange, Rule: rule));
        else if (rule.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Charge or BozjaRuleKind.Raidwide)
        {
            var rot = cast.Rotation ?? actor.Actor.Rotation;
            var origin = rule.Kind == BozjaRuleKind.Charge
                ? DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position)
                : cast.Location with { Y = 0 };
            GeometryTemplate? shape = null;
            if (rule.Kind == BozjaRuleKind.Charge && rule.Shape != null)
            {
                var delta = new Vector2(cast.Location.X - actor.Actor.Position.X, cast.Location.Z - actor.Actor.Position.Z);
                var len = delta.Length();
                rot = len > 1e-4f ? MathF.Atan2(delta.X, delta.Y) : rot;
                var width = rule.Shape is RayRectangleTemplate widthRect ? widthRect.MaxLocalX - widthRect.MinLocalX : 6f;
                shape = RayRectangleTemplate.Symmetric(width, len);
            }
            Casts.Add(new(++serial, rule, actor, origin, rot, Activation(actor)) { ShapeOverride = shape });
        }
        return true;
    }

    private void EndwalkerMsqSoloFinish(BozjaActor actor, ReplayCast spell)
    {
        if (!Active || !actor.NativeNpc) return;
        var aid = spell.ActionId;

        if (IsEndwalkerQuest)
        {
            if (aid == 26922u && ewMsqPhase == 0) { ewHellfireCaster = null; ewHellfireInvertAt = default; }
            if (aid == 26924u) ++ewAkhMornCasts;
            if (aid == 26944u && ewMsqPhase == 1) ++ewRayCasts;
            if (aid == 26946u && ewMsqPhase == 1 && ewSilveredActive)
            {
                ewSilveredCasting = false;
                if (EwPlayerActor() is { } player)
                {
                    var dx = player.Actor.Position.X - actor.Actor.Position.X;
                    var dz = player.Actor.Position.Z - actor.Actor.Position.Z;
                    ewSilveredRot = MathF.Atan2(dx, dz);
                }
            }
            if (aid == 26938u && ewMsqPhase == 0) { ewDiamondDustCaster = null; ewDiamondDustAct = default; }
            if (aid is 26949u or 26950u && ewMsqPhase == 1 && ewMsqConcentric.Count != 0)
                AdvanceEndwalkerMsqConcentric(aid == 26949u ? 0 : 1, spell.Location with { Y = 0 }, EwCandlewickShapes.Length, 2d);
        }
        else if (IsWorthyOfHisBack)
        {
            if (aid is 25605u or 25607u && worthyEpea.Count != 0) worthyEpea.RemoveAt(0);
            if (aid is 25610u or 25611u && worthyConeSequences.Count != 0)
            {
                var pos = actor.Actor.Position with { Y = 0 };
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                for (var i = 0; i < worthyConeSequences.Count; ++i)
                {
                    var (seqCast, inc, rem) = worthyConeSequences[i];
                    if (EwNearly(seqCast.Origin, pos, 1f) && EwAngleNearly(seqCast.Rotation, rot, 0.05f))
                    {
                        var nextRem = rem - 1;
                        if (nextRem <= 0) worthyConeSequences.RemoveAt(i);
                        else
                        {
                            var nextAct = Now.AddSeconds(2.6d);
                            worthyConeSequences[i] = (seqCast with { Rotation = seqCast.Rotation + inc, Activation = nextAct }, inc, nextRem);
                        }
                        break;
                    }
                }
            }
            if (aid is 25612u or 25613u or 25614u)
                AdvanceEndwalkerMsqConcentric(aid == 25612u ? 0 : aid == 25613u ? 1 : 2, spell.Location with { Y = 0 }, WorthyParhelionShapes.Length, 3d);
        }

        if (IsEndwalkerQuest && aid == 26968u)
            Eyes.RemoveAll(e => e.SourceId == actor.Actor.Id);

        for (var i = Casts.Count - 1; i >= 0; --i)
        {
            var c = Casts[i];
            if (ReferenceEquals(c.Source, actor) && EndwalkerMsqSoloRuleActive(c.Rule) && c.Rule.Actions.Contains(aid))
                Casts.RemoveAt(i);
        }
    }

    private void EndwalkerMsqSoloEffect(BozjaActor caster, uint action, ulong target, Vector3? pos)
    {
        if (!Active || !IsEndwalkerMsqSolo || !caster.NativeNpc) return;
        if (IsEndwalkerQuest)
        {
            if (action == 26925u)
            {
                var expected = (ewMsqPhase == 1 || Primary?.Actor.Dead == true) ? 8 : 6;
                if (++ewAkhMornCasts == expected)
                {
                    ewAkhMornCasts = 0;
                    ewAkhMornAct = default;
                    ewAkhMornTarget = null;
                }
            }
            if (action is 26935u or 26936u && ewMsqPhase == 0)
                AdvanceEndwalkerMsqExaflare(caster.Actor.Position with { Y = 0 });
            if (ewMsqPhase == 1 && action == 26945u && ++ewRayCasts == 5)
            {
                ewRayCasts = 0;
                ewRayAct = default;
            }
            if (ewMsqPhase == 1 && action == 26947u && ++ewSilveredCasts == 3)
            {
                ewSilveredCasts = 0;
                ewSilveredActive = false;
            }
        }
        else if (IsWorthyOfHisBack)
        {
            if (action is 25603u or 25604u)
                AdvanceEndwalkerMsqExaflare(caster.Actor.Position with { Y = 0 });
            if (action is 25617u or 25618u)
            {
                Vector3 hitPos;
                if (target == caster.Actor.Id)
                    hitPos = DungeonEncounter.QuantizedDungeonPosition(caster.Actor.Position);
                else if (Actors.GetValueOrDefault(target) is { } tgt)
                    hitPos = tgt.Actor.Position with { Y = 0 };
                else
                    hitPos = (pos ?? default) with { Y = 0 };

                AdvanceWorthyChaser(hitPos);
                if (worthyChasers.Count == 0) worthyChaserTargets.Clear();
            }
        }
    }

    private void EndwalkerMsqSoloCreated(BozjaActor actor)
    {
        if (!Active || !IsWorthyOfHisBack || !actor.NativeNpc) return;
        if (actor.Actor.Oid == 0x1EB27Au)
        {
            worthyArenaChange = null;
            Arena = EndwalkerMsqSoloCatalog.WorthyDefaultArena;
            ewMsqSampleRadius = 20f;
        }
    }

    private void EndwalkerMsqSoloIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!Active || !IsWorthyOfHisBack) return;
        worthyConeIncrement = icon == 167u ? -45f * MathConstants.DegToRad : icon == 168u ? 45f * MathConstants.DegToRad : 0f;
        worthyConeActivation = Now.AddSeconds(5d);
        InitWorthyParhelionCone(Definition.Rules.Single(r => r.Component == "ParhelionCone"));
        if (icon == 197u)
        {
            worthyChaserTargets.Add(actor);
            if (Party.FirstOrDefault(p => p.EntityId == target)?.Slot is >= 0 and < 64 and var s)
                worthyChaserMask |= 1UL << s;
        }
    }

    private void InitWorthyParhelionCone(BozjaRule rule)
    {
        if (worthyConeRotations.Count == 3 && worthyConeIncrement != 0f)
        {
            var center = DungeonEncounter.QuantizedDungeonPosition(Center);
            for (var i = 0; i < 3; ++i)
                worthyConeSequences.Add((new(++serial, rule, Primary!, center, worthyConeRotations[i], worthyConeActivation), worthyConeIncrement, 9));
            worthyConeRotations.Clear();
            worthyConeIncrement = 0f;
        }
    }

    private void AdvanceEndwalkerMsqExaflare(Vector3 pos)
    {
        for (var i = 0; i < ewMsqExaLines.Count; ++i)
        {
            var line = ewMsqExaLines[i];
            if (EwNearly(line.Cast.Origin, pos, 1f))
            {
                ++ewMsqExaVersion;
                if (--line.Left <= 0) ewMsqExaLines.RemoveAt(i);
                else line.Cast = line.Cast with { Origin = pos + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                return;
            }
        }
    }

    private void AdvanceEndwalkerMsqConcentric(int order, Vector3 origin, int totalShapes, double delay)
    {
        ++ewMsqConcentricCasts;
        for (var i = 0; i < ewMsqConcentric.Count; ++i)
        {
            var seq = ewMsqConcentric[i];
            if (seq.Step == order && EwNearly(seq.Origin, origin, 1f))
            {
                if (seq.Step + 1 >= totalShapes) ewMsqConcentric.RemoveAt(i);
                else ewMsqConcentric[i] = (seq.Origin, Now.AddSeconds(delay), seq.Step + 1, seq.Gen);
                return;
            }
        }
    }

    private void AdvanceWorthyChaser(Vector3 pos)
    {
        DuelChaserState? selected = null;
        var minDist = float.MaxValue;
        foreach (var chaser in worthyChasers)
        {
            var d = DistanceSquared(chaser.Predicted(), pos);
            if (d < minDist) { minDist = d; selected = chaser; }
        }
        if (selected == null) return;
        if (--selected.Remaining <= 0) worthyChasers.Remove(selected);
        else
        {
            selected.Previous = pos;
            selected.MoveDistance = 5f;
            selected.Activation = Now.AddSeconds(selected.Interval);
        }
    }

    private void UpdateEndwalkerMsqSolo()
    {
        if (!Active || !IsEndwalkerMsqSolo) return;

        if (IsEndwalkerQuest && ewMsqPhase == 0 && Primary != null && PrimaryPhaseComplete(Primary))
        {
            ewMsqPhase = 1;
            Casts.Clear();
            ClearEndwalkerMsqPhaseState();
            Eyes.Clear();
            ReplayEndwalkerMsqRules(EndwalkerP2RuleOrder);
        }

        if (IsEndwalkerQuest && ewMsqPhase == 1)
        {
            var p2 = Actors.Values.FirstOrDefault(a => a.Actor.Oid == 0x3365u && !a.Destroyed);
            if (p2 != null && !p2.Actor.Targetable && p2.Actor.Hp <= 1)
            {
                Active = false;
                Completed = true;
                Casts.Clear();
                ClearEndwalkerMsqSolo();
                return;
            }
        }

        if (IsWorthyOfHisBack)
            worthyChasers.RemoveAll(c => (c.Target.Destroyed || c.Target.Actor.Dead) && c.Remaining < c.MaxCasts);

        if (ewMsqExaLastCount != ewMsqExaLines.Count || ewMsqExaLastVersion != ewMsqExaVersion)
        {
            ewMsqExaLastCount = ewMsqExaLines.Count;
            ewMsqExaLastVersion = ewMsqExaVersion;
            ewMsqExaPublished.Clear();
            BozjaExaflarePublication.Publish(ewMsqExaLines, Now, ewMsqExaPublished, ref serial);
        }

        var concRule = IsEndwalkerQuest && ewMsqPhase == 1
            ? Definition.Rules.Single(r => r.Component == "Candlewick")
            : IsWorthyOfHisBack ? Definition.Rules.Single(r => r.Component == "ParhelionDonut") : null;
        if (concRule != null && (ewMsqConcentricLastCount != ewMsqConcentric.Count || ewMsqConcentricLastVersion != ewMsqConcentricCasts))
        {
            ewMsqConcentricLastCount = ewMsqConcentric.Count;
            ewMsqConcentricLastVersion = ewMsqConcentricCasts;
            ewMsqConcentricPublished.Clear();
            var shapes = IsEndwalkerQuest ? EwCandlewickShapes : WorthyParhelionShapes;
            foreach (var s in ewMsqConcentric)
                ewMsqConcentricPublished.Add(new(new(s.Gen, concRule, Primary!, s.Origin, 0f, s.Activation) { ShapeOverride = shapes[s.Step] }, false));
        }

        if (IsWorthyOfHisBack && Primary != null)
            PublishRotations(worthyConeSequences, worthyConePublished, 2.6d);
    }

    private List<BozjaActor> EwMsqPuddles()
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E950Du && a.Actor.EventState != 7).OrderBy(a => a.BirthOrder).ToList();

    private IEnumerable<BozjaAoe> EndwalkerMsqSoloVisible(BozjaActor? viewer)
    {
        if (!Active) yield break;
        var activeNames = IsEndwalkerQuest
            ? (ewMsqPhase == 0 ? EndwalkerP1RuleOrder : EndwalkerP2RuleOrder)
            : Definition.Rules.Select(r => r.Component).ToArray();

        foreach (var name in activeNames)
        {
            var rule = Definition.Rules.Single(r => r.Component == name);
            if (IsEndwalkerQuest && name == "Puddles")
            {
                var safe = ewHellfireCaster != null;
                foreach (var p in EwMsqPuddles())
                    yield return new(new(-450000L - p.BirthOrder, rule, p, p.Actor.Position with { Y = 0 }, 0f, default)
                    {
                        ShapeOverride = new CircleTemplate(5f),
                    }, false, SafeColor: safe);
                continue;
            }
            if (IsEndwalkerQuest && name == "NineNightsAvatar")
            {
                foreach (var c in Casts.Where(x => x.Rule == rule)) yield return new(c, Danger: true, Risky: true);
                continue;
            }
            if (IsEndwalkerQuest && name == "Exaflare")
            {
                foreach (var aoe in ewMsqExaPublished) yield return aoe;
                continue;
            }
            if (IsEndwalkerQuest && name == "SilveredEdge")
            {
                if (ewSilveredActive && Primary != null)
                {
                    var pos = Primary.Actor.Position with { Y = 0 };
                    var angle = ewSilveredRot;
                    if (ewSilveredCasting && viewer != null)
                        angle = MathF.Atan2(viewer.Actor.Position.X - pos.X, viewer.Actor.Position.Z - pos.Z);
                    for (var i = 0; i < 3; ++i)
                        yield return new(new(ewSilveredGen + i, rule, Primary, pos, angle + i * (120f * MathConstants.DegToRad), ewSilveredAct)
                        {
                            ShapeOverride = RayRectangleTemplate.Symmetric(6f, 40f),
                        }, false);
                }
                continue;
            }
            if (IsEndwalkerQuest && name == "Candlewick")
            {
                foreach (var aoe in ewMsqConcentricPublished) yield return aoe;
                continue;
            }
            if (IsWorthyOfHisBack && name == "ArenaChange")
            {
                if (worthyArenaChange is { } ac) yield return new(ac, false);
                continue;
            }
            if (IsWorthyOfHisBack && name == "CircumzenithalArc")
            {
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false, true);
                continue;
            }
            if (IsWorthyOfHisBack && name == "Enomotos")
            {
                foreach (var aoe in ewMsqExaPublished) yield return aoe;
                continue;
            }
            if (IsWorthyOfHisBack && name == "EpeaPteroenta")
            {
                var count = worthyEpea.Count;
                if (count != 0)
                {
                    var max = count > 2 ? 2 : count;
                    var first = worthyEpea[0] with { Risky = true };
                    if (count > 1) first = first with { Danger = true };
                    worthyEpea[0] = first;
                    for (var i = 0; i < max; ++i) yield return worthyEpea[i];
                }
                continue;
            }
            if (IsWorthyOfHisBack && name == "ParhelionDonut")
            {
                foreach (var aoe in ewMsqConcentricPublished) yield return aoe;
                continue;
            }
            if (IsWorthyOfHisBack && name == "ParhelionCone")
            {
                foreach (var aoe in worthyConePublished) yield return aoe;
                continue;
            }
            if (IsWorthyOfHisBack && name == "AfflatusAzem")
            {
                foreach (var c in worthyChasers)
                {
                    var pred = c.Predicted();
                    var dx = pred.X - c.Previous.X;
                    var dz = pred.Z - c.Previous.Z;
                    var rot = dx * dx + dz * dz > 0f ? MathF.Atan2(dx, dz) : 0f;
                    yield return new(new(c.Generation, rule, c.Source, pred, rot, c.Activation), false);
                }
                continue;
            }
            if (IsEndwalkerQuest && IsEndwalkerCustomRule(rule)) continue;
            if (IsWorthyOfHisBack && IsWorthyCustomRule(rule)) continue;

            if (rule.Kind is BozjaRuleKind.Aoe or BozjaRuleKind.Charge)
            {
                var list = Casts.Where(c => c.Rule == rule && c.Drawable).Take(rule.MaxCasts).ToArray();
                for (var i = 0; i < list.Length; ++i)
                    yield return new(list[i], rule.MaxDangerColor is { } max && list.Length > max && i < max, true);
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> EwMsqMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (IsEndwalkerQuest && rule.Component is "TidalWave" or "TidalWave2")
        {
            var from = viewer.Actor.Position with { Y = 0 };
            foreach (var cast in Casts.Where(c => c.Rule == rule))
            {
                if (WindImmune(viewer, cast.Activation)) continue;
                var (sin, cos) = ((float, float))Math.SinCos(cast.Rotation);
                var dx = sin;
                var dz = cos;
                var hit = IntersectEwSquareRay(from, dx, dz);
                var hr = viewer.Actor.HitboxRadius;
                const float approxHitBoxRadius = 0.499f;
                const float maxIntersectionError = 0.5f - approxHitBoxRadius;
                var maxMove = hit - Math.Clamp(hr - approxHitBoxRadius, maxIntersectionError, hr - approxHitBoxRadius);
                var dist = MathF.Min(25f, maxMove);
                if (dist <= 0f) continue;
                var to = new Vector3(from.X + dist * dx, 0f, from.Z + dist * dz);
                yield return (from, to);
                from = to;
            }
        }
        else if (IsWorthyOfHisBack && rule.Component == "TrueHoly")
        {
            var from = viewer.Actor.Position with { Y = 0 };
            foreach (var cast in Casts.Where(c => c.Rule == rule))
            {
                if (WindImmune(viewer, cast.Activation)) continue;
                var dx = from.X - cast.Origin.X;
                var dz = from.Z - cast.Origin.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                if (len <= 1e-5f) continue;
                var to = new Vector3(from.X + 20f * dx / len, 0f, from.Z + 20f * dz / len);
                yield return (from, to);
                from = to;
            }
        }
    }

    private static float IntersectEwSquareRay(Vector3 from, float dx, float dz)
    {
        const float half = 19.5f;
        var minX = EndwalkerMsqSoloCatalog.EndwalkerCenter.X - half;
        var maxX = EndwalkerMsqSoloCatalog.EndwalkerCenter.X + half;
        var minZ = EndwalkerMsqSoloCatalog.EndwalkerCenter.Z - half;
        var maxZ = EndwalkerMsqSoloCatalog.EndwalkerCenter.Z + half;
        var t = float.MaxValue;
        if (dx > 1e-6f) t = MathF.Min(t, (maxX - from.X) / dx);
        else if (dx < -1e-6f) t = MathF.Min(t, (minX - from.X) / dx);
        if (dz > 1e-6f) t = MathF.Min(t, (maxZ - from.Z) / dz);
        else if (dz < -1e-6f) t = MathF.Min(t, (minZ - from.Z) / dz);
        return t < 0f ? 0f : t;
    }

    private IEnumerable<BozjaHint> EndwalkerMsqSoloHints(BozjaActor viewer)
    {
        if (!Active) yield break;
        var activeNames = IsEndwalkerQuest
            ? (ewMsqPhase == 0 ? EndwalkerP1RuleOrder : EndwalkerP2RuleOrder)
            : Definition.Rules.Select(r => r.Component).ToArray();
        var visible = EndwalkerMsqSoloVisible(viewer).ToArray();

        foreach (var name in activeNames)
        {
            var rule = Definition.Rules.Single(r => r.Component == name);
            if (IsEndwalkerQuest && name == "Puddles")
            {
                var puddles = EwMsqPuddles();
                var inside = puddles.Any(p => DistanceSquared(viewer.Actor.Position, p.Actor.Position) <= 25f);
                if (ewHellfireCaster != null)
                    yield return new(inside ? "Stay in voidzone" : "Go to voidzone!", !inside);
                else if (inside)
                    yield return new("GTFO from voidzone!");
                continue;
            }
            if (IsEndwalkerQuest && name == "TidalWave")
            {
                var mfRule = Definition.Rules.Single(r => r.Component == "Megaflare");
                var mfCasts = Casts.Where(c => c.Rule == mfRule).ToArray();
                if (EwMsqMovements(viewer, rule).Any(m => mfCasts.Any(c => DistanceSquared(m.To, c.Origin) <= 36f)))
                    yield return new("About to be knocked into danger!");
                continue;
            }
            if (IsEndwalkerQuest && name == "TidalWave2")
            {
                // StopAtWall=true => DestinationUnsafe returns false for in-bounds destinations
                continue;
            }
            if (IsWorthyOfHisBack && name == "TrueHoly")
            {
                if (EwMsqMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)))
                    yield return new("About to be knocked into danger!");
                continue;
            }
            if (rule.Kind == BozjaRuleKind.Gaze && Eyes.FirstOrDefault(e =>
                DistanceSquared(e.Position, viewer.Actor.Position) <= e.Range * e.Range && EyeDanger(e, viewer.Actor)) != null)
            {
                yield return new("Turn away from gaze!");
                continue;
            }
            if (name is "AkhMorn" or "AetherialRay" or "Adds") continue;
            if (rule.Kind == BozjaRuleKind.Raidwide || (IsEndwalkerQuest && name == "DiamondDust")) continue;

            if (visible.Any(a => a.Cast.Rule == rule && a.Risky
                && DungeonSourceGeometry.Contains(a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation, viewer.Actor.Position)))
                yield return new(name switch
                {
                    "AfflatusAzem" => "GTFO from chasing aoe!",
                    "Exaflare" or "Enomotos" => "GTFO from exaflare!",
                    _ => "GTFO from aoe!"
                });
        }
    }

    private IEnumerable<string> EndwalkerMsqSoloGlobalHints()
    {
        if (!Active) yield break;
        var activeNames = IsEndwalkerQuest
            ? (ewMsqPhase == 0 ? EndwalkerP1RuleOrder : EndwalkerP2RuleOrder)
            : Definition.Rules.Select(r => r.Component).ToArray();
        foreach (var name in activeNames)
        {
            var rule = Definition.Rules.Single(r => r.Component == name);
            if (IsEndwalkerQuest && name == "AkhMorn" && ewAkhMornAct != default)
                yield return $"Tankbuster x{(Primary?.Actor.Dead == true ? 8 : 6)}";
            else if (IsEndwalkerQuest && name == "DiamondDust" && ewDiamondDustCaster != null)
                yield return "Raidwide. Turns floor to ice.";
            else if (IsEndwalkerQuest && name == "AetherialRay" && ewRayAct != default)
                yield return "Tankbuster 5x";
            else if (rule.GlobalHint && Casts.Any(c => c.Rule == rule))
                yield return rule.Hint ?? "Raidwide";
        }
    }

    private IEnumerable<BozjaZone> EndwalkerMsqSoloNavigation(BozjaActor viewer)
    {
        if (!Active) yield break;
        var activeNames = IsEndwalkerQuest
            ? (ewMsqPhase == 0 ? EndwalkerP1RuleOrder : EndwalkerP2RuleOrder)
            : Definition.Rules.Select(r => r.Component).ToArray();
        var visible = EndwalkerMsqSoloVisible(viewer).ToArray();

        foreach (var name in activeNames)
        {
            var rule = Definition.Rules.Single(r => r.Component == name);
            if (IsEndwalkerQuest && name == "Puddles")
            {
                var puddles = EwMsqPuddles();
                if (puddles.Count != 0)
                {
                    if (ewHellfireCaster != null)
                    {
                        var shapes = puddles.Select(p => (ISbExDistanceTemplate)new SbExInvertedCircleSdfTemplate(DungeonEncounter.QuantizedDungeonPosition(p.Actor.Position), 5f)).ToArray();
                        yield return new("ewmsq/puddles", name, ewHellfireInvertAt, new SbExIntersectionSdfTemplate(shapes), Center, 0f);
                    }
                    else
                    {
                        var shapes = puddles.Select(p => (ISbExDistanceTemplate)new SbExCircleSdfTemplate(DungeonEncounter.QuantizedDungeonPosition(p.Actor.Position), 5f)).ToArray();
                        yield return new("ewmsq/puddles", name, default, new SbExUnionSdfTemplate(shapes), Center, 0f);
                    }
                }
                continue;
            }
            if (IsEndwalkerQuest && name == "SilveredEdge")
            {
                if (!ewSilveredCasting && ewSilveredActive)
                    foreach (var aoe in visible.Where(a => a.Cast.Rule == rule && a.Risky))
                        yield return new($"ewmsq/silvered/{aoe.Cast.Generation}", name, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                continue;
            }
            if (IsWorthyOfHisBack && name == "CircumzenithalArc")
            {
                if (!Casts.Any(c => c.Rule.Component == "CrepuscularRay"))
                    foreach (var aoe in visible.Where(a => a.Cast.Rule == rule && a.Risky))
                        yield return new($"ewmsq/arc/{aoe.Cast.Generation}", name, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                continue;
            }
            if (IsWorthyOfHisBack && name == "AfflatusAzem")
            {
                foreach (var c in worthyChasers)
                {
                    if (!ReferenceEquals(c.Target, viewer)) continue;
                    var pred = c.Predicted();
                    var (s, cs) = ((float, float))Math.SinCos(viewer.Actor.Rotation);
                    var origin = new Vector3(pred.X - 5f * s, 0f, pred.Z - 5f * cs);
                    yield return new($"ewmsq/azem/{c.Generation}/self", name, c.Activation, new CircleTemplate(10f), origin, 0f);
                }
                foreach (var c in worthyChasers)
                {
                    if (ReferenceEquals(c.Target, viewer)) continue;
                    yield return new($"ewmsq/azem/{c.Generation}/other", name, c.Activation, new CircleTemplate(6f), c.Predicted(), 0f);
                }
                continue;
            }
            if (name is "AkhMorn" or "AetherialRay" or "TidalWave" or "TidalWave2" or "TrueHoly" or "Adds") continue;
            if (rule.Kind == BozjaRuleKind.Raidwide || (IsEndwalkerQuest && name == "DiamondDust") || rule.Kind == BozjaRuleKind.Gaze) continue;

            foreach (var aoe in visible.Where(a => a.Cast.Rule == rule && a.Risky))
                yield return new($"ewmsq/{name}/{aoe.Cast.Generation}", name, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        }
    }

    private IEnumerable<BozjaDamage> EndwalkerMsqSoloDamage()
    {
        if (!Active) yield break;
        if (IsEndwalkerQuest)
        {
            if (ewMsqPhase == 0)
            {
                foreach (var c in Casts.Where(c => c.Rule.Component is "JudgementBolt" or "Hellfire"))
                    yield return new(PartyMask(_ => true), Activation(c.Source), "Raidwide");
                if (ewAkhMornAct != default)
                    yield return new(1UL, ewAkhMornAct, "Raidwide");
                if (ewDiamondDustCaster != null)
                    yield return new(PartyMask(_ => true), Activation(ewDiamondDustCaster), "Raidwide");
            }
            else if (ewMsqPhase == 1)
            {
                if (ewRayAct != default)
                    yield return new(1UL, ewRayAct, "Raidwide");
                if (ewAkhMornAct != default)
                    yield return new(1UL, ewAkhMornAct, "Raidwide");
            }
        }
        else if (IsWorthyOfHisBack)
        {
            foreach (var c in Casts.Where(c => c.Rule.Component is "Kleos" or "TrueAeroIV" or "TrueHolyRaidwide"))
                yield return new(PartyMask(_ => true), Activation(c.Source), "Raidwide");
        }
    }

    internal IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> EndwalkerMsqImportantPlayers(BozjaActor viewer)
    {
        if (!Active || !HasEndwalkerMsqSoloDrawing) yield break;
        if (IsWorthyOfHisBack)
        {
            foreach (var c in worthyChasers)
                yield return (c.Target, false, null);
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Safe)> EndwalkerMsqForegroundOutlines(BozjaActor viewer)
    {
        if (!Active || !HasEndwalkerMsqSoloDrawing) yield break;
        if (IsEndwalkerQuest && ewMsqPhase == 0 && ewAkhMornAct != default && ewAkhMornTarget != null && Primary is { Actor.Dead: false })
        {
            var rule = Definition.Rules.Single(r => r.Component == "AkhMorn");
            yield return (new(++serial, rule, Primary, viewer.Actor.Position with { Y = 0 }, 0f, ewAkhMornAct)
            {
                ShapeOverride = new CircleTemplate(4f),
            }, false);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Safe)> EndwalkerMsqForegroundLines()
    {
        if (!Active || !HasEndwalkerMsqSoloDrawing) yield break;
        if (IsWorthyOfHisBack)
        {
            foreach (var c in worthyChasers)
                yield return (c.Previous, c.Target.Actor.Position, false);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To, bool Unsafe)> EndwalkerMsqForegroundMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!Active || !HasEndwalkerMsqSoloDrawing) yield break;
        if (IsEndwalkerQuest && ewMsqPhase == 0 && rule.Component is "TidalWave" or "TidalWave2")
        {
            var checkMegaflare = rule.Component == "TidalWave";
            var mfRule = checkMegaflare ? Definition.Rules.Single(r => r.Component == "Megaflare") : null;
            var mfCasts = mfRule != null ? Casts.Where(c => c.Rule == mfRule).ToArray() : [];
            foreach (var m in EwMsqMovements(viewer, rule))
                yield return (m.From, m.To, checkMegaflare && mfCasts.Any(c => DistanceSquared(m.To, c.Origin) <= 36f));
        }
        else if (IsWorthyOfHisBack && rule.Component == "TrueHoly")
        {
            foreach (var m in EwMsqMovements(viewer, rule))
                yield return (m.From, m.To, !Arena.Contains(m.To, 0));
        }
    }

    internal int? EndwalkerMsqTargetPriority(BozjaActor viewer, ReplayActorState actor)
        => Active && IsWorthyOfHisBack && actor.Oid is 0x342Fu or 0x3864u && !actor.Dead && actor.Targetable ? 1 : null;

    internal IEnumerable<BozjaActor> EndwalkerMsqDrawEnemies()
    {
        if (!HasEndwalkerMsqSoloDrawing) yield break;
        if (Primary != null && !Primary.Destroyed && !Primary.Actor.Dead && Primary.Actor.Targetable)
            yield return Primary;
        if (IsEndwalkerQuest)
        {
            var p2 = Actors.Values.FirstOrDefault(a => a.Actor.Oid == 0x3365u && !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable);
            if (p2 != null) yield return p2;
        }
        else if (IsWorthyOfHisBack)
        {
            foreach (var a in Actors.Values.Where(a => a.Actor.Oid is 0x342Fu or 0x3864u && !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
                yield return a;
        }
    }

    internal IEnumerable<(ulong Id, int Priority)> EndwalkerMsqTargetPriorities()
    {
        if (!Active || !IsWorthyOfHisBack) yield break;
        foreach (var a in Actors.Values.Where(a => a.Actor.Oid is 0x342Fu or 0x3864u && !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable))
            yield return (a.Actor.Id, 1);
    }

    private BozjaActor? EwPlayerActor()
        => Party.FirstOrDefault(p => p.Slot == 0)?.EntityId is { } pid ? Actors.GetValueOrDefault(pid) : null;

    private static bool EwNearly(Vector3 a, Vector3 b, float eps)
        => MathF.Abs(a.X - b.X) <= eps && MathF.Abs(a.Z - b.Z) <= eps;

    private static bool EwAngleNearly(float a, float b, float eps)
    {
        var d = MathF.Abs(a - b) % (2f * MathF.PI);
        return (d > MathF.PI ? 2f * MathF.PI - d : d) <= eps;
    }
}
