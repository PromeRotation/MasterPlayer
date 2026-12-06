using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private enum SilkieSoapColor { None, Green, Blue, Yellow }

    private BozjaCast? silkieAssBorder;
    private readonly List<(BozjaActor Caster, Vector3 Origin, DateTime Activation, long Gen)> silkieAssDustBlusters = [];

    // PuffTracker (lifetime)
    private readonly List<BozjaActor> silkieBracingPuffs = [];
    private readonly List<BozjaActor> silkieChillingPuffs = [];
    private readonly List<BozjaActor> silkieFizzlingPuffs = [];

    // PuffTethers
    private SilkieSoapColor silkieTetherBossColor;

    // SlipperySoapCharge
    private BozjaActor? silkieChargeTarget;
    private DateTime silkieChargeResolve;
    private SilkieSoapColor silkieChargeColor;
    private float silkieChargeDir;
    private float silkieChargeLen;

    // SlipperySoapAOE & SoapsudStatic
    private SilkieSoapColor silkieAoeColor;
    private readonly List<BozjaActor> silkieStaticSpreads = [];

    // EasternEwers
    private readonly List<BozjaExaflare> silkieAssEwers = [];
    private readonly List<BozjaAoe> silkieAssEwerPublished = [];
    private int silkieAssEwerVer, silkieAssEwerLastVer, silkieAssEwerLastCount;

    internal bool SilkieChargeImminent => silkieChargeTarget != null;
    internal bool SilkieSoapAoeActive => silkieAoeColor != SilkieSoapColor.None;
    internal bool SilkieEwersActive => silkieAssEwers.Count > 0;

    private static SilkieSoapColor SilkieColorFromStatus(uint sid) => sid switch
    {
        3297u => SilkieSoapColor.Green,
        3298u => SilkieSoapColor.Blue,
        3299u => SilkieSoapColor.Yellow,
        _ => SilkieSoapColor.None,
    };

    private void ResetC011SilkieState()
    {
        silkieAssBorder = null;
        silkieAssDustBlusters.Clear();
        silkieBracingPuffs.Clear();
        silkieChillingPuffs.Clear();
        silkieFizzlingPuffs.Clear();
        silkieTetherBossColor = SilkieSoapColor.None;
        silkieChargeTarget = null;
        silkieChargeResolve = default;
        silkieChargeColor = SilkieSoapColor.None;
        silkieChargeDir = 0f;
        silkieChargeLen = 0f;
        silkieAoeColor = SilkieSoapColor.None;
        silkieStaticSpreads.Clear();
        silkieAssEwers.Clear();
        silkieAssEwerPublished.Clear();
        silkieAssEwerVer = silkieAssEwerLastVer = silkieAssEwerLastCount = 0;
    }

    private void OnEnterSilkieRule(string component)
    {
        switch (component)
        {
            case "PuffTracker":
                silkieBracingPuffs.Clear();
                silkieChillingPuffs.Clear();
                silkieFizzlingPuffs.Clear();
                break;
            case "DustBluster":
                silkieAssDustBlusters.Clear();
                break;
            case "SlipperySoapCharge":
                silkieChargeTarget = null;
                silkieChargeResolve = default;
                silkieChargeColor = SilkieSoapColor.None;
                silkieChargeDir = 0f;
                silkieChargeLen = 0f;
                break;
            case "SlipperySoapAOE":
                silkieAoeColor = SilkieSoapColor.None;
                break;
            case "SoapsudStatic":
                silkieStaticSpreads.Clear();
                break;
            case "EasternEwers":
                silkieAssEwers.Clear();
                silkieAssEwerPublished.Clear();
                silkieAssEwerVer = silkieAssEwerLastVer = silkieAssEwerLastCount = 0;
                break;
            case "PuffTethers1":
            case "PuffTethers2":
                silkieTetherBossColor = SilkieSoapColor.None;
                break;
        }
    }

    private void OnExitSilkieRule(string component)
    {
        switch (component)
        {
            case "DustBluster": silkieAssDustBlusters.Clear(); break;
            case "SlipperySoapCharge": silkieChargeTarget = null; break;
            case "SlipperySoapAOE": silkieAoeColor = SilkieSoapColor.None; break;
            case "SoapsudStatic": silkieStaticSpreads.Clear(); break;
            case "EasternEwers":
                silkieAssEwers.Clear();
                silkieAssEwerPublished.Clear();
                break;
            case "PuffTethers1":
            case "PuffTethers2":
                silkieTetherBossColor = SilkieSoapColor.None;
                break;
        }
    }

    private void C011SilkieCreated(BozjaActor actor)
    {
        // Tracked on status gain
    }

    private void C011SilkieStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? singleRule)
    {
        if (singleRule == null || singleRule.Component == "PuffTracker")
        {
            if (C01AssHas("PuffTracker"))
            {
                if (gain)
                {
                    switch (status.Id)
                    {
                        case 3305u:
                            silkieBracingPuffs.Add(actor);
                            silkieChillingPuffs.Remove(actor);
                            silkieFizzlingPuffs.Remove(actor);
                            break;
                        case 3306u:
                            silkieBracingPuffs.Remove(actor);
                            silkieChillingPuffs.Add(actor);
                            silkieFizzlingPuffs.Remove(actor);
                            break;
                        case 3307u:
                            silkieBracingPuffs.Remove(actor);
                            silkieChillingPuffs.Remove(actor);
                            silkieFizzlingPuffs.Add(actor);
                            break;
                    }
                }
                else
                {
                    switch (status.Id)
                    {
                        case 3305u: silkieBracingPuffs.Remove(actor); break;
                        case 3306u: silkieChillingPuffs.Remove(actor); break;
                        case 3307u: silkieFizzlingPuffs.Remove(actor); break;
                    }
                }
            }
        }
        if (ReferenceEquals(actor, Primary) && gain)
        {
            var col = SilkieColorFromStatus(status.Id);
            if (col != SilkieSoapColor.None)
            {
                if ((singleRule == null || singleRule.Component is "PuffTethers1" or "PuffTethers2")
                    && (C01AssHas("PuffTethers1") || C01AssHas("PuffTethers2")))
                    silkieTetherBossColor = col;
                if ((singleRule == null || singleRule.Component == "SlipperySoapCharge") && C01AssHas("SlipperySoapCharge"))
                    silkieChargeColor = col;
                if ((singleRule == null || singleRule.Component == "SlipperySoapAOE") && C01AssHas("SlipperySoapAOE"))
                    silkieAoeColor = col;
                if ((singleRule == null || singleRule.Component == "SoapsudStatic") && C01AssHas("SoapsudStatic")
                    && col == SilkieSoapColor.Yellow)
                {
                    silkieStaticSpreads.Clear();
                    silkieStaticSpreads.AddRange(C01AssLivingParty());
                }
            }
        }
    }

    private bool StartC011Silkie(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        switch (C01AssCanonical(rule.Component))
        {
            case "DustBluster":
                silkieAssDustBlusters.Add((actor, cast.Location with { Y = 0 }, Activation(actor), ++serial));
                return true;
            case "EasternEwers":
                if (cast.ActionId is 30574u or 30609u)
                {
                    silkieAssEwers.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0f, Activation(actor))
                    {
                        ShapeOverride = rule.Shape,
                    }, new(0f, 0f, 5.1f), 11, int.MaxValue, 0.8d));
                    ++silkieAssEwerVer;
                }
                return true;
            default:
                return false;
        }
    }

    private bool FinishC011Silkie(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "ArenaChange":
                if (spell.ActionId is 30553u or 30588u && c01AssSampleRadius > 20f)
                {
                    silkieAssBorder = new(++serial, rule, actor, Center, 0f, Now.AddSeconds(3.8d))
                    {
                        ShapeOverride = new SilkieBorderTemplate(Center),
                    };
                }
                return true;
            case "DustBluster":
                for (var i = 0; i < silkieAssDustBlusters.Count; ++i)
                    if (silkieAssDustBlusters[i].Caster.Actor.Id == actor.Actor.Id)
                    {
                        silkieAssDustBlusters.RemoveAt(i);
                        break;
                    }
                return true;
            case "EasternEwers":
                return true;
            default:
                return false;
        }
    }

    private void C011SilkieEffect(BozjaActor caster, uint action, ulong mainTarget)
    {
        if (C01AssHas("SlipperySoapCharge"))
        {
            if (action == 31227u)
            {
                silkieChargeTarget = Actors.GetValueOrDefault(mainTarget);
                silkieChargeResolve = Now.AddSeconds(5.5d);
                UpdateC011SilkieChargeGeometry();
            }
            else if (action is 30560u or 30561u or 30562u or 30595u or 30596u or 30597u)
            {
                silkieChargeTarget = null;
            }
        }
        if (C01AssHas("SlipperySoapAOE")
            && action is 30563u or 30564u or 30565u or 30598u or 30599u or 30600u)
            silkieAoeColor = SilkieSoapColor.None;

        if (C01AssHas("EasternEwers") && action is 30574u or 30609u or 30575u or 30610u)
        {
            var pos = caster.Actor.Position with { Y = 0 };
            for (var i = 0; i < silkieAssEwers.Count; ++i)
            {
                var line = silkieAssEwers[i];
                var next = line.Cast.Origin;
                if (Math.Abs(next.X - pos.X) < 1f)
                {
                    var rem = line.Left - 1;
                    if (rem <= 0)
                        silkieAssEwers.RemoveAt(i);
                    else
                    {
                        line.Cast = line.Cast with { Origin = pos + line.Advance, Activation = Now.AddSeconds(line.Interval) };
                        line.Left = rem;
                    }
                    ++silkieAssEwerVer;
                    break;
                }
            }
        }
    }

    private void UpdateC011Silkie()
    {
        UpdateC011SilkieChargeGeometry();
    }

    private void UpdateC011SilkieChargeGeometry()
    {
        if (silkieChargeTarget != null && Primary != null)
        {
            var dx = silkieChargeTarget.Actor.Position.X - Primary.Actor.Position.X;
            var dz = silkieChargeTarget.Actor.Position.Z - Primary.Actor.Position.Z;
            silkieChargeLen = MathF.Sqrt(dx * dx + dz * dz) + 0.01f;
            silkieChargeDir = MathF.Atan2(dx, dz);
        }
    }

    private static bool PointInFrontRect(Vector3 point, Vector3 origin, float rotation, float lenFront, float halfWidth)
    {
        var (s, c) = MathF.SinCos(rotation);
        var dx = point.X - origin.X;
        var dz = point.Z - origin.Z;
        var parr = dx * s + dz * c;
        var ortho = MathF.Abs(dx * c - dz * s);
        return parr >= 0f && parr <= lenFront && ortho <= halfWidth;
    }

    internal IEnumerable<(Vector3 From, Vector3 To, float Rotation, bool Safe)> SilkieKnockbackMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AssSilkie || !Active)
            yield break;
        if (C01AssCanonical(rule.Component) == "DustBluster")
        {
            var from = viewer.Actor.Position with { Y = 0 };
            foreach (var (_, origin, act, _) in silkieAssDustBlusters)
            {
                if (WindImmune(viewer, act)) continue;
                var dx = from.X - origin.X;
                var dz = from.Z - origin.Z;
                if (dx == 0f && dz == 0f) continue;
                var inv = 1f / MathF.Sqrt(dx * dx + dz * dz);
                var to = new Vector3(from.X + 16f * dx * inv, 0f, from.Z + 16f * dz * inv);
                yield return (from, to, viewer.Actor.Rotation, Arena.Contains(to, 0f));
                from = to;
            }
        }
        else if (rule.Component == "SlipperySoapCharge" && silkieChargeTarget != null && Primary != null
            && silkieChargeColor == SilkieSoapColor.Green && !WindImmune(viewer, silkieChargeResolve))
        {
            var from = viewer.Actor.Position with { Y = 0 };
            if (PointInFrontRect(from, Primary.Actor.Position, silkieChargeDir, silkieChargeLen, 5f))
            {
                var (s, c) = MathF.SinCos(silkieChargeDir);
                var to = new Vector3(from.X + 15f * s, 0f, from.Z + 15f * c);
                yield return (from, to, viewer.Actor.Rotation, Arena.Contains(to, 0f));
            }
        }
    }

    internal IEnumerable<(Vector3 Origin, float Rotation, float LenFront)> SilkieChargeSafeRects(BozjaRule rule)
    {
        if (IsC01AssSilkie && Active && rule.Component == "SlipperySoapCharge" && silkieChargeTarget != null && Primary != null)
            yield return (Primary.Actor.Position, silkieChargeDir, silkieChargeLen);
    }

    internal IEnumerable<(BozjaActor Actor, string Category)> SilkiePuffTrackerActors(BozjaRule rule)
    {
        if (!IsC01AssSilkie || !Active || rule.Component != "PuffTracker")
            yield break;
        foreach (var a in silkieBracingPuffs) yield return (a, "bracing");
        foreach (var a in silkieChillingPuffs) yield return (a, "chilling");
        foreach (var a in silkieFizzlingPuffs) yield return (a, "fizzling");
    }

    internal IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation)> SilkiePuffTetherBackground(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AssSilkie || !Active || rule.Component is not ("PuffTethers1" or "PuffTethers2"))
            yield break;
        var chillingSource = silkieChillingPuffs.FirstOrDefault(p => p.ObservedTether.Target == viewer.Actor.Id);
        var fizzlingSource = silkieFizzlingPuffs.FirstOrDefault(p => p.ObservedTether.Target == viewer.Actor.Id);
        var originAtBoss = rule.Component == "PuffTethers2";
        foreach (var (source, yellow) in new[] { (chillingSource, false), (fizzlingSource, true) })
        {
            if (source == null) continue;
            var dx = viewer.Actor.Position.X - source.Actor.Position.X;
            var dz = viewer.Actor.Position.Z - source.Actor.Position.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            var dirX = len > 0f ? dx / len : 0f;
            var dirZ = len > 0f ? dz / len : 0f;
            var movePos = new Vector3(source.Actor.Position.X + 10f * dirX, 0f, source.Actor.Position.Z + 10f * dirZ);
            var moveAngle = MathF.Atan2(dirX, dirZ);
            if (yellow)
            {
                yield return (C01AssCatalog.SilkieYellowCone, movePos, moveAngle + 45f * MathConstants.DegToRad);
                yield return (C01AssCatalog.SilkieYellowCone, movePos, moveAngle + 135f * MathConstants.DegToRad);
                yield return (C01AssCatalog.SilkieYellowCone, movePos, moveAngle - 135f * MathConstants.DegToRad);
                yield return (C01AssCatalog.SilkieYellowCone, movePos, moveAngle - 45f * MathConstants.DegToRad);
            }
            else
            {
                yield return (C01AssCatalog.SilkieCross, movePos, moveAngle);
            }
            var bossOrigin = originAtBoss && Primary != null ? Primary.Actor.Position : Center;
            if (silkieTetherBossColor == SilkieSoapColor.Green)
                yield return (C01AssCatalog.SilkieDonut, bossOrigin, 0f);
            else if (silkieTetherBossColor == SilkieSoapColor.Blue)
                yield return (C01AssCatalog.SilkieCross, bossOrigin, 0f);
        }
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> SilkiePuffTetherLines(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AssSilkie || !Active || rule.Component is not ("PuffTethers1" or "PuffTethers2"))
            yield break;
        var chillingSource = silkieChillingPuffs.FirstOrDefault(p => p.ObservedTether.Target == viewer.Actor.Id);
        if (chillingSource != null) yield return (chillingSource.Actor.Position, viewer.Actor.Position);
        var fizzlingSource = silkieFizzlingPuffs.FirstOrDefault(p => p.ObservedTether.Target == viewer.Actor.Id);
        if (fizzlingSource != null) yield return (fizzlingSource.Actor.Position, viewer.Actor.Position);
    }

    internal IEnumerable<(BozjaActor Actor, bool SameAsViewer)> SilkieStaticSpreadRings(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsC01AssSilkie || !Active || rule.Component != "SoapsudStatic")
            yield break;
        foreach (var target in silkieStaticSpreads)
            if (!target.Actor.Dead)
                yield return (target, ReferenceEquals(target, viewer));
    }

    private IEnumerable<BozjaAoe> C011SilkieVisible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArenaChange" when silkieAssBorder != null:
                yield return new(silkieAssBorder, false, true);
                break;
            case "SlipperySoapAOE" when Primary != null && silkieAoeColor != SilkieSoapColor.None:
                switch (silkieAoeColor)
                {
                    case SilkieSoapColor.Green:
                        yield return new(new(-500001, rule, Primary, Primary.Actor.Position, Primary.Actor.Rotation, default)
                        { ShapeOverride = C01AssCatalog.SilkieDonut }, false);
                        break;
                    case SilkieSoapColor.Blue:
                        yield return new(new(-500002, rule, Primary, Primary.Actor.Position, Primary.Actor.Rotation, default)
                        { ShapeOverride = C01AssCatalog.SilkieCross }, false);
                        break;
                    case SilkieSoapColor.Yellow:
                    {
                        for (var i = 0; i < 4; ++i)
                            yield return new(new(-500003 - i, rule, Primary, Primary.Actor.Position,
                                Primary.Actor.Rotation + (45f + i * 90f) * MathConstants.DegToRad, default)
                            { ShapeOverride = C01AssCatalog.SilkieYellowCone }, false);
                        break;
                    }
                }
                break;
            case "EasternEwers":
                if (silkieAssEwerLastVer != silkieAssEwerVer || silkieAssEwerLastCount != silkieAssEwers.Count)
                {
                    silkieAssEwerPublished.Clear();
                    BozjaExaflarePublication.Publish(silkieAssEwers, Now, silkieAssEwerPublished, ref serial);
                    silkieAssEwerLastVer = silkieAssEwerVer;
                    silkieAssEwerLastCount = silkieAssEwers.Count;
                }
                foreach (var a in silkieAssEwerPublished)
                    yield return a;
                break;
        }
    }

    private IEnumerable<BozjaHint> C011SilkieHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (C01AssCanonical(rule.Component))
        {
            case "DustBluster":
                if (SilkieKnockbackMovements(viewer, rule).Any(m => !m.Safe))
                    yield return new("About to be knocked into danger!");
                break;
            case "SlipperySoapCharge" when silkieChargeTarget != null && Primary != null:
                if (SilkieKnockbackMovements(viewer, rule).Any(m => !m.Safe))
                    yield return new("About to be knocked into danger!");
                if (!ReferenceEquals(silkieChargeTarget, viewer)
                    && !PointInFrontRect(viewer.Actor.Position, Primary.Actor.Position, silkieChargeDir, silkieChargeLen, 5f))
                    yield return new("Stack inside charge!");
                if (silkieChargeColor == SilkieSoapColor.Blue)
                    yield return new("Move!", false);
                else if (silkieChargeColor == SilkieSoapColor.Yellow)
                    yield return new("Prepare to spread", false);
                break;
            case "SoapsudStatic":
            {
                var casts = silkieStaticSpreads.Where(a => !a.Actor.Dead)
                    .Select(a => new BozjaCast(-500020 - a.BirthOrder, rule, a, a.Actor.Position, 0f, default) { Target = a })
                    .ToArray();
                foreach (var h in UniformSpreadHints(viewer, casts, 5f)) yield return h;
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> C011SilkieNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArenaChange":
            case "SlipperySoapAOE":
            case "EasternEwers":
                foreach (var aoe in C011SilkieVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"c01ass/silkie/{rule.Component}/{aoe.Cast.Generation}", rule.Component,
                            aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "SoapsudStatic":
            {
                var casts = silkieStaticSpreads.Where(a => !a.Actor.Dead)
                    .Select(a => new BozjaCast(-500020 - a.BirthOrder, rule, a, a.Actor.Position, 0f, default) { Target = a })
                    .ToArray();
                foreach (var z in UniformSpreadNavigation(viewer, "c01ass/silkie/static", rule, casts, 5f))
                    yield return z;
                break;
            }
        }
    }

    private IEnumerable<BozjaDamage> C011SilkieDamage(BozjaRule rule)
    {
        if (rule.Component == "SoapsudStatic")
        {
            var mask = PartyMask(a => silkieStaticSpreads.Contains(a));
            if (mask != 0) yield return new(mask, default, "Raidwide");
        }
    }
}
