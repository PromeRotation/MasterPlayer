using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P5SShapeQuadrant = new RectangleTemplate(15f, 15f);
    private static readonly GeometryTemplate P5SShapeHalf = new RayRectangleTemplate(-45f, 45f, 45f);
    private static readonly GeometryTemplate P5SShapePoison = new CircleTemplate(13f);
    private static readonly GeometryTemplate P5SClawTailCone = new FanTemplate(45f, MathF.PI);
    private static readonly GeometryTemplate P5SStampedeCircle = new CircleTemplate(12f);
    private static readonly GeometryTemplate P5SCircle3 = new CircleTemplate(3f);

    // P5S CastCounters
    private int p5sVenomDropsNumCasts;
    private int p5sDoubleRushReturnNumCasts;
    private int p5sVenomousMassNumCasts;
    private int p5sToxicCrunchNumCasts;
    private int p5sSonicShatterNumCasts;
    private int p5sDevourBaitNumCasts;

    // VenomousMass
    private BozjaActor? p5sVenomousMassTarget;

    // DoubleRush & StarvingStampede
    private readonly List<BozjaCast> p5sDoubleRushCasts = [];
    private readonly List<Vector3> p5sStampedeOrigins = [];

    // VenomSquallSurge: Progress + _reverse
    internal int p5sSquallProgress;
    private bool p5sSquallReverse;

    // VenomTowers
    internal readonly List<Vector3> p5sTowerOffsets = [];

    // ClawTail
    internal int p5sClawTailProgress;
    private bool p5sClawTailTailFirst;

    // RubyGlow shared (RubyGlowCommon)
    private int p5sRubyArenaState; // 0=Normal, 1=Cells, 2=DiagNW, 3=DiagNE
    private readonly List<BozjaActor> p5sRubyMagicStones = [];
    private readonly List<BozjaActor> p5sRubyPoisonStones = [];
    private int p5sRuby2NumCasts;
    private string p5sRuby2Hint = "";
    private int p5sRuby3NumCasts;
    private readonly uint[] p5sRuby3Quadrants = new uint[4];
    private int p5sRubyRecolorState; // 0=BeforeStones, 1=BeforeRecolor, 2=Done
    private int p5sRubyRecolorQuadrant;
    private int p5sRubyRecolorNumCasts;

    internal int P5SMagicStonesCount => p5sRubyMagicStones.Count(z => !z.Destroyed && !z.Actor.Dead);

    private IEnumerable<BozjaActor> P5SAliveMagicStones() => p5sRubyMagicStones.Where(z => !z.Destroyed && !z.Actor.Dead);
    private IEnumerable<BozjaActor> P5SAlivePoisonStones() => p5sRubyPoisonStones.Where(z => !z.Destroyed && !z.Actor.Dead);

    private static int P5SQuadrantForPosition(int state, Vector3 pos)
    {
        var ox = pos.X - 100f;
        var oz = pos.Z - 100f;
        return state switch
        {
            1 => (ox < 0f ? 0 : 1) | (oz < 0f ? 0 : 2),
            2 => ox > oz ? 1 : 2,
            3 => ox > -oz ? 3 : 0,
            _ => 0,
        };
    }

    private static (float X, float Z) P5SQuadrantDir(int q) => ((q & 1) != 0 ? 1f : -1f, (q & 2) != 0 ? 1f : -1f);
    private Vector3 P5SQuadrantCenter(int q)
    {
        var (dx, dz) = P5SQuadrantDir(q);
        return Center + new Vector3(ewSavSampleRadius * 0.5f * dx, 0f, ewSavSampleRadius * 0.5f * dz);
    }

    private void ClearP5S()
    {
        ClearP5SRule("VenomDrops");
        ClearP5SRule("DoubleRush");
        ClearP5SRule("DoubleRushReturn");
        ClearP5SRule("VenomousMass");
        ClearP5SRule("ToxicCrunch");
        ClearP5SRule("SonicShatter");
        ClearP5SRule("DevourBait");
        ClearP5SRule("VenomSquallSurge");
        ClearP5SRule("VenomTowers");
        ClearP5SRule("ClawTail");
        ClearP5SRule("StarvingStampede");
        ClearP5SRubyState();
    }

    private void ClearP5SRubyState()
    {
        p5sRubyArenaState = 0;
        p5sRubyMagicStones.Clear();
        p5sRubyPoisonStones.Clear();
        p5sRuby2NumCasts = 0;
        p5sRuby2Hint = "";
        p5sRuby3NumCasts = 0;
        Array.Clear(p5sRuby3Quadrants);
        p5sRubyRecolorState = 0;
        p5sRubyRecolorQuadrant = 0;
        p5sRubyRecolorNumCasts = 0;
    }

    private void ClearP5SRule(string name)
    {
        switch (name)
        {
            case "VenomDrops":
                p5sVenomDropsNumCasts = 0;
                break;
            case "DoubleRush":
                p5sDoubleRushCasts.Clear();
                break;
            case "DoubleRushReturn":
                p5sDoubleRushReturnNumCasts = 0;
                break;
            case "VenomousMass":
                p5sVenomousMassNumCasts = 0;
                p5sVenomousMassTarget = null;
                break;
            case "ToxicCrunch":
                p5sToxicCrunchNumCasts = 0;
                break;
            case "SonicShatter":
                p5sSonicShatterNumCasts = 0;
                break;
            case "DevourBait":
                p5sDevourBaitNumCasts = 0;
                break;
            case "VenomSquallSurge":
                p5sSquallProgress = 0;
                p5sSquallReverse = false;
                break;
            case "VenomTowers":
                p5sTowerOffsets.Clear();
                break;
            case "ClawTail":
                p5sClawTailProgress = 0;
                p5sClawTailTailFirst = false;
                break;
            case "StarvingStampede":
                p5sStampedeOrigins.Clear();
                break;
            case "RubyGlow1":
            case "RubyGlow2":
            case "RubyGlow3":
            case "RubyGlow4":
            case "RubyGlow5":
            case "RubyGlow6":
                if (!EwSavHas("RubyGlow1") && !EwSavHas("RubyGlow2") && !EwSavHas("RubyGlow3")
                    && !EwSavHas("RubyGlow4") && !EwSavHas("RubyGlow5") && !EwSavHas("RubyGlow6"))
                    ClearP5SRubyState();
                else if (name == "RubyGlow2") { p5sRuby2NumCasts = 0; p5sRuby2Hint = ""; }
                else if (name == "RubyGlow3") { p5sRuby3NumCasts = 0; Array.Clear(p5sRuby3Quadrants); }
                else if (name is "RubyGlow4" or "RubyGlow6") { p5sRubyRecolorState = 0; p5sRubyRecolorQuadrant = 0; p5sRubyRecolorNumCasts = 0; }
                break;
        }
    }

    private void ReplayP5SRule(BozjaRule rule)
    {
        if (rule.Component == "ClawTail" && Primary?.Cast?.ActionId == 30482u)
            p5sClawTailTailFirst = true;
    }

    private void P5SMapEffect(byte index, uint state)
    {
        if (EwSavHas("VenomTowers"))
        {
            const float m = 7f;
            const float r = 11f;
            Vector3? offset = index switch
            {
                3 => new(-r, 0f, -r),
                4 => new(+r, 0f, -r),
                5 => new(0f, 0f, -m),
                6 => new(-m, 0f, 0f),
                7 => new(+m, 0f, 0f),
                8 => new(0f, 0f, +m),
                9 => new(-r, 0f, +r),
                10 => new(+r, 0f, +r),
                _ => null,
            };
            if (offset is { } off)
            {
                if (state == 0x00020001u)
                    p5sTowerOffsets.Add(off);
                else if (state is 0x00080004u or 0x00100004u)
                    p5sTowerOffsets.Remove(off);
            }
        }

        if (EwSavHas("RubyGlow1") || EwSavHas("RubyGlow2") || EwSavHas("RubyGlow3")
            || EwSavHas("RubyGlow4") || EwSavHas("RubyGlow5") || EwSavHas("RubyGlow6"))
        {
            var astate = index switch
            {
                0 => 3,
                1 => 2,
                2 => 1,
                _ => 0,
            };
            if (astate != 0)
            {
                if (state == 0x00020001u) p5sRubyArenaState = astate;
                else if (state == 0x00080004u) p5sRubyArenaState = 0;
            }
        }
    }

    private void P5SEAnim(ulong source, uint state)
    {
        if (!(EwSavHas("RubyGlow1") || EwSavHas("RubyGlow2") || EwSavHas("RubyGlow3")
            || EwSavHas("RubyGlow4") || EwSavHas("RubyGlow5") || EwSavHas("RubyGlow6")))
            return;
        if (!Actors.TryGetValue(source, out var actor) || actor.Destroyed || actor.Actor.Oid != 0x1EB78Cu)
            return;

        switch (state)
        {
            case 0x00010002u:
                p5sRubyMagicStones.Add(actor);
                break;
            case 0x00100080u:
                p5sRubyPoisonStones.Add(actor);
                break;
            case 0x00100020u:
                p5sRubyMagicStones.Remove(actor);
                p5sRubyPoisonStones.Add(actor);
                break;
            case 0x00040400u:
                p5sRubyMagicStones.Remove(actor);
                break;
            case 0x00040200u:
                p5sRubyPoisonStones.Remove(actor);
                break;
        }

        if (EwSavHas("RubyGlow4") || EwSavHas("RubyGlow6"))
        {
            var expected = EwSavHas("RubyGlow4") ? 5 : 9;
            if (p5sRubyRecolorState == 0)
            {
                var magic = P5SAliveMagicStones().ToArray();
                if (magic.Length == expected)
                {
                    Span<int> counts = stackalloc int[4];
                    foreach (var o in magic)
                        ++counts[P5SQuadrantForPosition(p5sRubyArenaState, o.Actor.Position)];
                    p5sRubyRecolorQuadrant = counts.IndexOf(3);
                    p5sRubyRecolorState = 1;
                }
            }
            else if (p5sRubyRecolorState == 1 && P5SAlivePoisonStones().Any())
            {
                p5sRubyRecolorState = 2;
            }
        }
    }

    private bool StartP5S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DoubleRush":
                if (spell.ActionId == 30491u)
                {
                    var dx = spell.Location.X - actor.Actor.Position.X;
                    var dz = spell.Location.Z - actor.Actor.Position.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var rot = SbExAngleFromDirection(dx, dz);
                    p5sDoubleRushCasts.Add(SbExMakeCast(rule, actor, new RayRectangleTemplate(-50f, 50f, len), SbExQuantized(actor.Actor.Position), rot, Activation(actor)));
                }
                return true;
            case "VenomousMass":
                if (spell.ActionId == 30493u)
                    p5sVenomousMassTarget = Actors.GetValueOrDefault(actor.Actor.TargetId);
                return true;
            case "RubyGlow2":
                if (spell.ActionId == 30491u)
                {
                    var magic = P5SAliveMagicStones().FirstOrDefault();
                    if (magic != null)
                    {
                        var (qx, qz) = P5SQuadrantDir(P5SQuadrantForPosition(p5sRubyArenaState, magic.Actor.Position));
                        var dot = qx * (spell.Location.X - actor.Actor.Position.X) + qz * (spell.Location.Z - actor.Actor.Position.Z);
                        p5sRuby2Hint = dot > 0f ? "Stay after charge" : "Swap sides after charge";
                    }
                }
                return true;
            case "RubyGlow3":
                {
                    var order = spell.ActionId switch
                    {
                        30467u => 0,
                        30468u => 1,
                        30469u => 2,
                        30470u => 3,
                        _ => -1,
                    };
                    if (order >= 0)
                        p5sRuby3Quadrants[order] |= 1u << P5SQuadrantForPosition(p5sRubyArenaState, actor.Actor.Position);
                    return true;
                }
            case "VenomSquallSurge":
                if (spell.ActionId == 30487u)
                    p5sSquallReverse = true;
                else if (spell.ActionId == 30489u && p5sSquallProgress == 1)
                    ++p5sSquallProgress;
                return true;
            case "ClawTail":
                if (spell.ActionId == 30482u)
                    p5sClawTailTailFirst = true;
                return true;
            case "StarvingStampede":
                return true;
            default:
                return false;
        }
    }

    private bool FinishP5S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DoubleRush":
                if (spell.ActionId == 30491u)
                    p5sDoubleRushCasts.RemoveAll(c => ReferenceEquals(c.Source, actor));
                return true;
            case "RubyGlow2":
                if (spell.ActionId == 30491u)
                    p5sRuby2Hint = "";
                return true;
            case "StarvingStampede":
                if (p5sStampedeOrigins.Count != 0 && spell.ActionId == 31235u)
                    p5sStampedeOrigins.RemoveAt(0);
                return true;
            default:
                return false;
        }
    }

    private void P5SEffect(BozjaActor caster, uint action, Vector3 position)
    {
        if (action == 30489u && EwSavHas("VenomDrops")) ++p5sVenomDropsNumCasts;
        if (action == 30491u && EwSavHas("RubyGlow2")) ++p5sRuby2NumCasts;
        if (action == 30464u && EwSavHas("RubyGlow3")) ++p5sRuby3NumCasts;
        if (action == 31203u && (EwSavHas("RubyGlow4") || EwSavHas("RubyGlow6"))) ++p5sRubyRecolorNumCasts;
        if (action == 30492u && EwSavHas("DoubleRushReturn")) ++p5sDoubleRushReturnNumCasts;
        if (action == 30494u && EwSavHas("VenomousMass")) ++p5sVenomousMassNumCasts;
        if (action == 30495u && EwSavHas("ToxicCrunch")) ++p5sToxicCrunchNumCasts;
        if (action == 30498u && EwSavHas("SonicShatter")) ++p5sSonicShatterNumCasts;
        if (action == 30793u && EwSavHas("DevourBait")) ++p5sDevourBaitNumCasts;
        if (action == 30488u && EwSavHas("VenomSquallSurge") && (p5sSquallProgress == (p5sSquallReverse ? 2 : 0))) ++p5sSquallProgress;
        if (action == 30490u && EwSavHas("VenomSquallSurge") && (p5sSquallProgress == (p5sSquallReverse ? 0 : 2))) ++p5sSquallProgress;
        if (EwSavHas("ClawTail") && action is 30479u or 30480u or 30481u or 31244u or 30484u or 30485u) ++p5sClawTailProgress;
        if (action == 30473u && EwSavHas("StarvingStampede"))
        {
            if (p5sStampedeOrigins.Count == 0)
                p5sStampedeOrigins.Add(caster.Actor.Position);
            p5sStampedeOrigins.Add(position);
        }
    }

    private bool P5SVenomPoolActive() => p5sRubyRecolorNumCasts == 0 && p5sRubyRecolorState == 1;

    private IEnumerable<BozjaAoe> P5SVisible(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "DoubleRush":
                foreach (var c in p5sDoubleRushCasts)
                    yield return new(c, false);
                yield break;
            case "StarvingStampede":
                if (Primary != null)
                    foreach (var p in p5sStampedeOrigins.Take(3))
                        yield return new(SbExMakeCast(rule, Primary, P5SStampedeCircle, p, 0f, default), false);
                yield break;
            case "ClawTail":
                if (Primary != null)
                {
                    var rot = Primary.Cast?.Rotation ?? Primary.Actor.Rotation;
                    if (p5sClawTailTailFirst ? p5sClawTailProgress == 0 : p5sClawTailProgress >= 7)
                        rot += MathF.PI;
                    var act = Primary.Cast != null ? Activation(Primary) : default;
                    yield return new(SbExMakeCast(rule, Primary, P5SClawTailCone, Primary.Actor.Position, rot, act), false);
                }
                yield break;
            case "RubyGlow1":
            case "RubyGlow5":
                if (Primary != null)
                {
                    foreach (var s in P5SAliveMagicStones())
                        yield return new(SbExMakeCast(rule, Primary, P5SShapeQuadrant, P5SQuadrantCenter(P5SQuadrantForPosition(p5sRubyArenaState, s.Actor.Position)), 0f, default), false);
                    foreach (var s in P5SAlivePoisonStones())
                        yield return new(SbExMakeCast(rule, Primary, P5SShapePoison, s.Actor.Position, 0f, default), false);
                }
                yield break;
            case "RubyGlow2":
                if (Primary != null)
                {
                    var magic = p5sRuby2NumCasts > 0 ? P5SAliveMagicStones().FirstOrDefault() : null;
                    if (magic != null)
                    {
                        var (dx, dz) = P5SQuadrantDir(P5SQuadrantForPosition(p5sRubyArenaState, magic.Actor.Position));
                        yield return new(SbExMakeCast(rule, Primary, P5SShapeHalf, Center, SbExAngleFromDirection(dx, dz), default), false);
                    }
                    foreach (var s in P5SAlivePoisonStones())
                        yield return new(SbExMakeCast(rule, Primary, P5SShapePoison, s.Actor.Position, 0f, default), false);
                }
                yield break;
            case "RubyGlow3":
                if (Primary != null)
                {
                    var qMask = p5sRuby3NumCasts switch
                    {
                        < 2 => p5sRuby3Quadrants[0],
                        < 4 => p5sRuby3Quadrants[1],
                        < 7 => p5sRuby3Quadrants[2],
                        < 10 => p5sRuby3Quadrants[3],
                        _ => 0u,
                    };
                    for (var q = 0; q < 4; ++q)
                        if ((qMask & (1u << q)) != 0u)
                            yield return new(SbExMakeCast(rule, Primary, P5SShapeQuadrant, P5SQuadrantCenter(q), 0f, default), false);
                }
                yield break;
            case "RubyGlow4":
                if (Primary != null)
                {
                    if (p5sRubyRecolorState != 0 && P5SAliveMagicStones().Any())
                    {
                        var (dx, dz) = P5SQuadrantDir(p5sRubyRecolorQuadrant);
                        yield return new(SbExMakeCast(rule, Primary, P5SShapeHalf, SbExQuantized(Center), SbExAngleFromDirection(dx, dz), default), false);
                    }
                    foreach (var s in P5SAlivePoisonStones())
                        yield return new(SbExMakeCast(rule, Primary, P5SShapePoison, s.Actor.Position, 0f, default), false);
                    if (Primary.Cast?.ActionId == 30458u)
                        yield return new(SbExMakeCast(rule, Primary, P5SShapeHalf, Primary.Actor.Position, Primary.Cast.Rotation ?? Primary.Actor.Rotation, Activation(Primary)), false);
                    if (Primary.Cast?.ActionId == 30455u)
                        yield return new(SbExMakeCast(rule, Primary, P5SShapeHalf, SbExQuantized(Center), (Primary.Cast.Rotation ?? Primary.Actor.Rotation) + MathF.PI, Activation(Primary)), false);
                }
                yield break;
            case "RubyGlow6":
                if (Primary != null)
                {
                    if (p5sRubyRecolorState != 0 && P5SAliveMagicStones().Any())
                        yield return new(SbExMakeCast(rule, Primary, P5SShapeQuadrant, P5SQuadrantCenter(p5sRubyRecolorQuadrant), 0f, default), false);
                    foreach (var s in P5SAlivePoisonStones())
                        yield return new(SbExMakeCast(rule, Primary, P5SShapePoison, s.Actor.Position, 0f, default), false);
                }
                yield break;
        }
    }

    private IEnumerable<BozjaHint> P5SHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        if (slot < 0) yield break;

        switch (rule.Component)
        {
            case "VenomousMass":
                if (p5sVenomousMassTarget != null && !ReferenceEquals(p5sVenomousMassTarget, viewer)
                    && SbExInCircle(viewer.Actor.Position, p5sVenomousMassTarget.Actor.Position, 6f))
                    yield return new("GTFO from tankbuster!", true);
                yield break;
            case "VenomSquallSurge":
                {
                    var next = p5sSquallProgress switch
                    {
                        0 => p5sSquallReverse ? 3 : 1,
                        1 => 2,
                        2 => p5sSquallReverse ? 1 : 3,
                        _ => 0,
                    };
                    if (next == 1 && SbExLivingParty().Any(x => x.Slot != slot && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 5f)))
                        yield return new("Spread!", true);
                    else if (next == 3 && SbExLivingParty().Count(x => EwSavRole(x.Actor) == 2 && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 5f)) != 1)
                        yield return new("Stack with healer!", true);
                    yield break;
                }
            case "RubyGlow4":
            case "RubyGlow6":
                if (Visible(viewer).Any(a => a.Cast.Rule == rule && a.Risky && a.Cast.Contains(viewer.Actor.Position)))
                    yield return new("GTFO from aoe!", true);
                if (P5SVenomPoolActive() && SbExLivingParty().Count(x => EwSavRole(x.Actor) == 2 && SbExInCircle(x.Actor.Actor.Position, viewer.Actor.Position, 5f)) != 1)
                    yield return new("Stack with healer!", true);
                yield break;
        }
    }

    private IEnumerable<string> P5SGlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "RubyGlow2":
                if (p5sRuby2Hint.Length > 0)
                    yield return p5sRuby2Hint;
                yield break;
            case "VenomSquallSurge":
                yield return p5sSquallReverse ? "Order: stack -> mid -> spread" : "Order: spread -> mid -> stack";
                yield break;
        }
    }

    private IEnumerable<BozjaZone> P5SNavigation(BozjaRule rule)
    {
        var idx = 0;
        foreach (var aoe in P5SVisible(rule))
            if (aoe.Risky)
                yield return new($"p5s/{rule.Component}/{idx++}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P5SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "VenomousMass":
                if (p5sVenomousMassTarget != null)
                    yield return (SbExMakeCast(rule, p5sVenomousMassTarget, P4S1Circle6, p5sVenomousMassTarget.Actor.Position, 0f, default), false, true);
                yield break;
            case "VenomSquallSurge":
                {
                    var next = p5sSquallProgress switch
                    {
                        0 => p5sSquallReverse ? 3 : 1,
                        1 => 2,
                        2 => p5sSquallReverse ? 1 : 3,
                        _ => 0,
                    };
                    if (next == 1)
                        yield return (SbExMakeCast(rule, viewer, P4S1Circle5, viewer.Actor.Position, 0f, default), false, true);
                    else if (next == 2)
                        foreach (var (_, p) in SbExLivingParty())
                            yield return (SbExMakeCast(rule, p, P4S1Circle5, p.Actor.Position, 0f, default), false, true);
                    else if (next == 3)
                        foreach (var (_, p) in SbExLivingParty())
                            if (EwSavRole(p) == 2)
                                yield return (SbExMakeCast(rule, p, P4S1Circle5, p.Actor.Position, 0f, default), false, true);
                    yield break;
                }
            case "VenomTowers":
                if (Primary != null)
                    foreach (var off in p5sTowerOffsets)
                    {
                        var origin = Center + off;
                        var soaked = SbExLivingParty().Any(x => SbExInCircle(x.Actor.Actor.Position, origin, 3f));
                        yield return (SbExMakeCast(rule, Primary, P5SCircle3, origin, 0f, default), soaked, false);
                    }
                yield break;
            case "RubyGlow4":
            case "RubyGlow6":
                if (P5SVenomPoolActive())
                    foreach (var (_, p) in SbExLivingParty())
                        if (EwSavRole(p) == 2)
                            yield return (SbExMakeCast(rule, p, P4S1Circle5, p.Actor.Position, 0f, default), true, false);
                yield break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P5SForegroundLines(BozjaRule rule)
    {
        if (rule.Component is "RubyGlow1" or "RubyGlow2" or "RubyGlow3" or "RubyGlow4" or "RubyGlow5" or "RubyGlow6")
        {
            var r = ewSavSampleRadius;
            switch (p5sRubyArenaState)
            {
                case 1:
                    yield return (Center - new Vector3(r, 0f, 0f), Center + new Vector3(r, 0f, 0f), false, false);
                    yield return (Center - new Vector3(0f, 0f, r), Center + new Vector3(0f, 0f, r), false, false);
                    break;
                case 2:
                    yield return (Center - new Vector3(r, 0f, r), Center + new Vector3(r, 0f, r), false, false);
                    break;
                case 3:
                    yield return (Center - new Vector3(r, 0f, -r), Center + new Vector3(r, 0f, -r), false, false);
                    break;
            }
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P5SImportantPlayers(BozjaRule rule)
    {
        if ((rule.Component == "VenomSquallSurge" && p5sSquallProgress == (p5sSquallReverse ? 0 : 2))
            || (rule.Component is "RubyGlow4" or "RubyGlow6" && P5SVenomPoolActive()))
            foreach (var (_, p) in SbExLivingParty())
                if (EwSavRole(p) == 2)
                    yield return (p, false, true);
    }
}
