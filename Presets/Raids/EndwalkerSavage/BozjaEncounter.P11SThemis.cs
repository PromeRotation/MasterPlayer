using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P11SCircle1 = new CircleTemplate(1f);
    private static readonly GeometryTemplate P11SCircle4 = new CircleTemplate(4f);
    private static readonly GeometryTemplate P11SCircle8 = new CircleTemplate(8f);
    private static readonly GeometryTemplate P11SCircle15 = new CircleTemplate(15f);
    private static readonly GeometryTemplate P11SRect50x8 = RayRectangleTemplate.Symmetric(8f, 50f);
    private static readonly GeometryTemplate P11SRect50x10 = RayRectangleTemplate.Symmetric(10f, 50f);
    private static readonly GeometryTemplate P11SDivisiveNarrow = RayRectangleTemplate.Symmetric(16f, 46f);
    private static readonly GeometryTemplate P11SDivisiveWide = RayRectangleTemplate.Symmetric(26f, 46f);

    // Dike
    private int p11sDikeNumCasts;
    private ulong p11sDikeFirstTarget;

    // Styx
    private int p11sStyxNumCasts;
    private readonly List<EwExStackEntry> p11sStyxStacks = [];

    // JuryOverrulingProtean
    private int p11sProteanNumCasts;

    // InevitableLawSentence
    private readonly List<EwExStackEntry> p11sLawSentenceStacks = [];
    internal bool p11sLawSentenceActive => p11sLawSentenceStacks.Count > 0;

    // UpheldOverruling
    private readonly List<EwExStackEntry> p11sUpheldStacks = [];
    private readonly List<EwExSpreadEntry> p11sUpheldSpreads = [];
    internal bool p11sUpheldActive => p11sUpheldStacks.Count > 0 || p11sUpheldSpreads.Count > 0;

    // DivisiveOverruling
    private int p11sDivisiveNumCasts;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> p11sDivisiveAoes = [];
    internal int p11sDivisiveAoesCount => p11sDivisiveAoes.Count;

    // ArcaneRevelation
    private int p11sArcaneNumCasts;
    private uint p11sArcaneMirrors;
    private uint p11sArcaneSpheres;
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> p11sArcaneAoes = [];

    // DismissalOverruling
    private int p11sDismissalNumCasts;
    private BozjaActor? p11sDismissalSource;

    // Lightstream
    private int p11sLightstreamNumCasts;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> p11sLightstreamAoes = [];

    // DarkAndLight
    private bool p11sDarkLightShowSafespots = true;
    private readonly (int Tether, int PartnerSlot, bool Bad)[] p11sDarkLightStates = new (int, int, bool)[64];

    // DarkCurrent
    private int p11sDarkCurrentNumCasts;
    private readonly List<(Vector3 Origin, DateTime Activation)> p11sDarkCurrentAoes = [];

    // BlindingLight
    private readonly List<EwExSpreadEntry> p11sBlindingSpreads = [];

    // HeartOfJudgment & DarkPerimeterClone
    private int p11sJudgmentNumCasts;
    private readonly List<BozjaCast> p11sJudgmentTowers = [];
    private int p11sDarkPerimeterCloneNumCasts;

    private void ClearP11S()
    {
        ClearP11SRule("Dike");
        ClearP11SRule("Styx");
        ClearP11SRule("JuryOverrulingProtean");
        ClearP11SRule("InevitableLawSentence");
        ClearP11SRule("UpheldOverruling");
        ClearP11SRule("DivisiveOverruling");
        ClearP11SRule("ArcaneRevelation");
        ClearP11SRule("DismissalOverruling");
        ClearP11SRule("Lightstream");
        ClearP11SRule("DarkAndLight");
        ClearP11SRule("DarkCurrent");
        ClearP11SRule("BlindingLight");
        ClearP11SRule("HeartOfJudgment");
        ClearP11SRule("DarkPerimeterClone");
    }

    private void ClearP11SRule(string name)
    {
        switch (name)
        {
            case "Dike":
                p11sDikeNumCasts = 0;
                p11sDikeFirstTarget = 0ul;
                break;
            case "Styx":
                p11sStyxNumCasts = 0;
                p11sStyxStacks.Clear();
                break;
            case "JuryOverrulingProtean":
                p11sProteanNumCasts = 0;
                break;
            case "InevitableLawSentence":
                p11sLawSentenceStacks.Clear();
                break;
            case "UpheldOverruling":
                p11sUpheldStacks.Clear();
                p11sUpheldSpreads.Clear();
                break;
            case "DivisiveOverruling":
                p11sDivisiveNumCasts = 0;
                p11sDivisiveAoes.Clear();
                break;
            case "ArcaneRevelation":
                p11sArcaneNumCasts = 0;
                p11sArcaneMirrors = 0u;
                p11sArcaneSpheres = 0u;
                p11sArcaneAoes.Clear();
                break;
            case "DismissalOverruling":
                p11sDismissalNumCasts = 0;
                p11sDismissalSource = null;
                break;
            case "Lightstream":
                p11sLightstreamNumCasts = 0;
                p11sLightstreamAoes.Clear();
                break;
            case "DarkAndLight":
                p11sDarkLightShowSafespots = true;
                Array.Clear(p11sDarkLightStates);
                break;
            case "DarkCurrent":
                p11sDarkCurrentNumCasts = 0;
                p11sDarkCurrentAoes.Clear();
                break;
            case "BlindingLight":
                p11sBlindingSpreads.Clear();
                break;
            case "HeartOfJudgment":
                p11sJudgmentNumCasts = 0;
                p11sJudgmentTowers.Clear();
                break;
            case "DarkPerimeterClone":
                p11sDarkPerimeterCloneNumCasts = 0;
                break;
        }
    }

    private void P11SOnRuleAdded(BozjaRule rule)
    {
        if (rule.Component == "HeartOfJudgment")
        {
            p11sJudgmentTowers.Clear();
            for (var i = 0; i < 4; ++i)
            {
                var rad = (45f + i * 90f) * MathConstants.DegToRad;
                var dir = EwSavSinCos(rad);
                p11sJudgmentTowers.Add(SbExMakeCast(rule, Primary!, P11SCircle4, Center + 11.5f * dir, 0f, default));
            }
        }
    }

    internal void P11SHideDarkAndLightSafespots() => p11sDarkLightShowSafespots = false;

    private void AddP11SLawPartyStacks()
    {
        p11sLawSentenceStacks.Clear();
        var act = EndwalkerSavageTimeline?.NextTransitionWithFlag(Scripting.ScriptTimelineHint.Raidwide) ?? DateTime.MaxValue;
        foreach (var (_, t) in SbExLivingParty())
            if (EwSavRole(t) == 2)
                p11sLawSentenceStacks.Add(new(t, 6f, act, 4, 4, 0ul));
    }

    private void AddP11SLawPairStacks()
    {
        p11sLawSentenceStacks.Clear();
        var act = EndwalkerSavageTimeline?.NextTransitionWithFlag(Scripting.ScriptTimelineHint.Raidwide) ?? DateTime.MaxValue;
        foreach (var (_, t) in SbExLivingParty())
            if (EwSavRole(t) is 3 or 4)
                p11sLawSentenceStacks.Add(new(t, 3f, act, 2, 2, 0ul));
    }

    private Vector3? P11SDarkAndLightSafespot(int slot, BozjaActor actor)
    {
        if (slot < 0 || slot >= 64) return null;
        var st = p11sDarkLightStates[slot];
        if (!p11sDarkLightShowSafespots || st.Tether == 0) return null;
        var isFar = st.Tether == 1;
        var partner = st.PartnerSlot is >= 0 and < 64
            ? SbExLivingParty().FirstOrDefault(x => x.Slot == st.PartnerSlot).Actor
            : null;
        var dirDeg = EwSavRole(actor) switch
        {
            1 => isFar ? 180f : -90f,
            2 => isFar ? 0f : 90f,
            _ => partner != null && EwSavRole(partner) == 1
                ? (isFar ? -45f : -135f)
                : (isFar ? 135f : 45f),
        };
        return Center + (isFar ? 13f : 7f) * EwSavSinCos(dirDeg * MathConstants.DegToRad);
    }

    private void P11SMapEffect(byte index, uint state)
    {
        if (!EwSavHas("DarkCurrent")) return;
        if (index is 1 or 2 && state is 0x00020001u or 0x00200010u)
        {
            var startRad = index == 2 ? 90f * MathConstants.DegToRad : 0f;
            var rotRad = state == 0x00020001u ? -22.5f * MathConstants.DegToRad : 22.5f * MathConstants.DegToRad;
            for (var i = 0; i < 8; ++i)
            {
                var act = Now.AddSeconds(7.1d + i * 1.1d);
                var offset = 13f * EwSavSinCos(startRad + i * rotRad);
                p11sDarkCurrentAoes.Add((Center, act));
                p11sDarkCurrentAoes.Add((DungeonEncounter.QuantizedDungeonPosition(Center + offset), act));
                p11sDarkCurrentAoes.Add((DungeonEncounter.QuantizedDungeonPosition(Center - offset), act));
            }
        }
    }

    private void P11SActionTimeline(BozjaActor actor, ushort id)
    {
        if (!EwSavHas("ArcaneRevelation") || id != 0x1E46) return;
        if (actor.Actor.Oid == p11sArcaneMirrors)
            p11sArcaneAoes.Add((P11SRect50x10, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(8.7d)));
        else if (actor.Actor.Oid == p11sArcaneSpheres)
            p11sArcaneAoes.Add((P11SCircle15, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(8.7d)));
    }

    private void P11SIcon(BozjaActor actor, uint icon)
    {
        if (EwSavHas("Lightstream"))
        {
            var rotRad = icon switch { 156u => -10f * MathConstants.DegToRad, 157u => 10f * MathConstants.DegToRad, _ => 0f };
            if (rotRad != 0f)
            {
                var qPos = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position);
                for (var i = 0; i < 7; ++i)
                    p11sLightstreamAoes.Add((qPos, actor.Actor.Rotation + i * rotRad, Now.AddSeconds(8d + i * 1.1d)));
                p11sLightstreamAoes.Sort((a, b) => a.Activation.CompareTo(b.Activation));
            }
        }
    }

    private void P11STether(BozjaActor source, (uint Id, ulong Target) tether, BozjaRule? onlyRule)
    {
        if ((onlyRule == null || onlyRule.Component == "DarkAndLight") && EwSavHas("DarkAndLight"))
        {
            var (type, bad) = tether.Id switch
            {
                236u or 238u => (1, false),
                237u or 239u => (1, true),
                240u => (2, false),
                241u => (2, true),
                _ => (0, false),
            };
            if (type != 0)
            {
                var from = PartySlot(source.Actor.Id);
                var to = PartySlot(tether.Target);
                if (from is >= 0 and < 64 && to is >= 0 and < 64)
                {
                    p11sDarkLightStates[from] = (type, to, bad);
                    p11sDarkLightStates[to] = (type, from, bad);
                }
            }
        }
    }

    private bool StartP11S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Dike":
                if (spell.ActionId == 33327u) p11sDikeFirstTarget = spell.TargetId;
                return true;
            case "Styx":
                if (spell.ActionId == 33303u && spell.TargetId != 0ul && Actors.TryGetValue(spell.TargetId, out var styxTarget))
                    p11sStyxStacks.Add(new(styxTarget, 6f, Activation(actor), 8, 8, 0ul));
                return true;
            case "InevitableLawSentence":
                if (spell.ActionId is 33260u or 34696u or 34739u) AddP11SLawPartyStacks();
                else if (spell.ActionId is 33261u or 34697u or 34740u) AddP11SLawPairStacks();
                return true;
            case "UpheldOverruling":
                if (spell.ActionId is 34771u or 34768u && actor.ObservedTether.Target != 0ul
                    && Actors.TryGetValue(actor.ObservedTether.Target, out var upStack))
                    p11sUpheldStacks.Add(new(upStack, 6f, Activation(actor, 0.3d), 7, 7, 0ul));
                else if (spell.ActionId is 34772u or 34769u && actor.ObservedTether.Target != 0ul
                    && Actors.TryGetValue(actor.ObservedTether.Target, out var upSpread))
                    p11sUpheldSpreads.Add(new(upSpread, 13f, Activation(actor, 0.3d)));
                return true;
            case "DivisiveOverruling":
            {
                GeometryTemplate? shape = spell.ActionId switch
                {
                    33262u or 33308u or 34741u or 33264u or 33310u or 34743u or 33265u or 33311u or 34744u => P11SDivisiveNarrow,
                    33263u or 33309u or 34742u => P11SDivisiveWide,
                    _ => null,
                };
                if (shape != null)
                {
                    p11sDivisiveAoes.Add((shape, spell.Location with { Y = 0f }, spell.Rotation ?? actor.Actor.Rotation, Activation(actor)));
                    p11sDivisiveAoes.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                }
                return true;
            }
            case "ArcaneRevelation":
            {
                var (m, s) = spell.ActionId switch
                {
                    33293u => (0x3EF5u, 0u),
                    33294u => (0x3EF6u, 0u),
                    33295u => (0u, 0x3EF7u),
                    33296u => (0u, 0x3EF8u),
                    33297u => (0x3EF5u, 0x3EF7u),
                    33298u => (0x3EF6u, 0x3EF8u),
                    _ => (0u, 0u),
                };
                if (m != 0u || s != 0u)
                {
                    p11sArcaneMirrors = m;
                    p11sArcaneSpheres = s;
                }
                return true;
            }
            case "DismissalOverruling":
                if (spell.ActionId is 34694u or 34695u) p11sDismissalSource = actor;
                return true;
            case "BlindingLight":
                if (spell.ActionId == 33322u && spell.TargetId != 0ul && Actors.TryGetValue(spell.TargetId, out var bt))
                    p11sBlindingSpreads.Add(new(bt, 6f, Activation(actor)));
                return true;
            default:
                return true;
        }
    }

    private bool FinishP11S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "DivisiveOverruling":
                if (spell.ActionId is 33262u or 33308u or 34741u or 33263u or 33309u or 34742u
                    or 33264u or 33310u or 34743u or 33265u or 33311u or 34744u)
                {
                    if (p11sDivisiveAoes.Count > 0) p11sDivisiveAoes.RemoveAt(0);
                    ++p11sDivisiveNumCasts;
                }
                return true;
            case "DismissalOverruling":
                if (spell.ActionId is 34694u or 34695u)
                {
                    p11sDismissalSource = null;
                    ++p11sDismissalNumCasts;
                }
                return true;
            case "BlindingLight":
                if (spell.ActionId == 33322u)
                    p11sBlindingSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                return true;
            default:
                return true;
        }
    }

    private void P11SEffect(uint action)
    {
        if (EwSavHas("Dike") && action == 33326u) ++p11sDikeNumCasts;
        if (EwSavHas("Styx") && action is 33303u or 33304u) ++p11sStyxNumCasts;
        if (EwSavHas("JuryOverrulingProtean") && action is 33256u or 33257u) ++p11sProteanNumCasts;
        if (EwSavHas("InevitableLawSentence"))
        {
            if (action is 33256u or 33266u) AddP11SLawPartyStacks();
            else if (action is 33257u or 33267u) AddP11SLawPairStacks();
            else if (action is 33276u or 33277u) p11sLawSentenceStacks.Clear();
        }
        if (EwSavHas("UpheldOverruling"))
        {
            if (action is 33266u or 33312u) p11sUpheldStacks.Clear();
            else if (action is 33267u or 33313u) p11sUpheldSpreads.Clear();
        }
        if (EwSavHas("ArcaneRevelation") && action is 33299u or 33300u or 33301u or 33302u)
        {
            ++p11sArcaneNumCasts;
            p11sArcaneAoes.Clear();
        }
        if (EwSavHas("Lightstream") && action is 33287u or 33288u)
        {
            if (p11sLightstreamAoes.Count > 0) p11sLightstreamAoes.RemoveAt(0);
            ++p11sLightstreamNumCasts;
        }
        if (EwSavHas("DarkCurrent") && action is 33289u or 33290u)
        {
            ++p11sDarkCurrentNumCasts;
            if (p11sDarkCurrentAoes.Count != 0) p11sDarkCurrentAoes.RemoveAt(0);
        }
        if (EwSavHas("HeartOfJudgment") && action is 33319u or 33320u)
        {
            ++p11sJudgmentNumCasts;
            p11sJudgmentTowers.Clear();
        }
        if (EwSavHas("DarkPerimeterClone") && action == 33317u)
            ++p11sDarkPerimeterCloneNumCasts;
    }

    private IEnumerable<BozjaAoe> P11SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "JuryOverrulingProtean":
                if (Primary is { Actor.Dead: false })
                    foreach (var (_, p) in SbExLivingParty())
                        if (!ReferenceEquals(p, viewer))
                            yield return new(SbExMakeCast(rule, p, P11SRect50x8, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, p.Actor.Position), default), false, true);
                yield break;
            case "DivisiveOverruling":
                if (p11sDivisiveAoes.Count != 0)
                {
                    var deadline = p11sDivisiveAoes[0].Activation.AddSeconds(1d);
                    for (var i = 0; i < p11sDivisiveAoes.Count; ++i)
                    {
                        var a = p11sDivisiveAoes[i];
                        if (a.Activation >= deadline) break;
                        yield return new(SbExMakeCast(rule, Primary ?? viewer, a.Shape, a.Origin, a.Rotation, a.Activation), false, true);
                    }
                }
                yield break;
            case "ArcaneRevelation":
                foreach (var a in p11sArcaneAoes)
                    yield return new(SbExMakeCast(rule, Primary ?? viewer, a.Shape, a.Origin, a.Rotation, a.Activation), false, true);
                yield break;
            case "Lightstream":
                foreach (var a in p11sLightstreamAoes)
                    yield return new(SbExMakeCast(rule, Primary ?? viewer, P11SRect50x10, a.Origin, a.Rotation, a.Activation), false, true);
                yield break;
            case "DarkCurrent":
            {
                var count = p11sDarkCurrentAoes.Count;
                if (count != 0)
                {
                    var max = count > 9 ? 9 : count;
                    for (var i = 0; i < max; ++i)
                    {
                        var a = p11sDarkCurrentAoes[i];
                        yield return new(SbExMakeCast(rule, Primary ?? viewer, P11SCircle8, a.Origin, 0f, a.Activation), i < 3 && count > 3, true);
                    }
                }
                yield break;
            }
        }
    }

    private IEnumerable<BozjaHint> P11SHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "Dike":
                if (Primary != null && Primary.Actor.TargetId == p11sDikeFirstTarget && EwSavRole(viewer) == 1)
                    yield return new(viewer.Actor.Id != p11sDikeFirstTarget ? "Taunt!" : "Pass aggro!");
                yield break;
            case "Styx":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p11sStyxStacks, [])) yield return h;
                yield break;
            case "JuryOverrulingProtean":
                if (Primary is { Actor.Dead: false })
                {
                    var ownShape = P11SRect50x8.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), null);
                    if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer) && ownShape.Contains(x.Actor.Actor.Position)))
                        yield return new("Bait away from raid!");
                    if (SbExLivingParty().Any(x => !ReferenceEquals(x.Actor, viewer)
                        && P11SRect50x8.Resolve(Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, x.Actor.Actor.Position), null).Contains(viewer.Actor.Position)))
                        yield return new("GTFO from baited aoe!");
                }
                yield break;
            case "InevitableLawSentence":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p11sLawSentenceStacks, [])) yield return h;
                yield break;
            case "UpheldOverruling":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p11sUpheldStacks, p11sUpheldSpreads)) yield return h;
                yield break;
            case "DismissalOverruling":
                if (P11SMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0f)))
                    yield return new("About to be knocked into danger!");
                yield break;
            case "DarkAndLight":
                if (slot is >= 0 and < 64)
                {
                    var st = p11sDarkLightStates[slot];
                    if (st.Tether != 0)
                        yield return new($"{(st.Tether == 1 ? "Far" : "Near")} tether", st.Bad);
                }
                yield break;
            case "BlindingLight":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p11sBlindingSpreads)) yield return h;
                yield break;
            case "HeartOfJudgment":
                if (p11sJudgmentTowers.Count != 0)
                {
                    var soaked = p11sJudgmentTowers.FirstOrDefault(t => t.Contains(viewer.Actor.Position));
                    if (soaked != null)
                    {
                        var num = SbExLivingParty().Count(x => soaked.Contains(x.Actor.Actor.Position));
                        if (num < 2) yield return new("Too few soakers in the tower!");
                        else if (num > 2) yield return new("Too many soakers in the tower!");
                    }
                    else if (p11sJudgmentTowers.Any(t => SbExLivingParty().Count(x => t.Contains(x.Actor.Actor.Position)) < 2))
                        yield return new("Soak the tower!");
                }
                yield break;
        }
    }

    private IEnumerable<BozjaZone> P11SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Styx":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p11sStyxStacks, [])) yield return z;
                yield break;
            case "JuryOverrulingProtean":
                if (Primary is { Actor.Dead: false })
                    foreach (var (_, p) in SbExLivingParty())
                    {
                        if (!ReferenceEquals(p, viewer))
                        {
                            yield return new($"p11s/juryp/{p.BirthOrder}", rule.Component, default, P11SRect50x8, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, p.Actor.Position));
                        }
                        else
                        {
                            foreach (var (_, a) in SbExLivingParty())
                                if (!ReferenceEquals(a, viewer))
                                {
                                    var dist = MathF.Sqrt(DistanceSquared(a.Actor.Position, Primary.Actor.Position));
                                    var halfAng = MathF.Asin(4f / dist);
                                    yield return new($"p11s/juryp/avoid/{a.BirthOrder}", rule.Component, default, new FanTemplate(100f, 2f * halfAng), Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, a.Actor.Position));
                                }
                        }
                    }
                yield break;
            case "InevitableLawSentence":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p11sLawSentenceStacks, [])) yield return z;
                yield break;
            case "UpheldOverruling":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p11sUpheldStacks, p11sUpheldSpreads)) yield return z;
                yield break;
            case "DivisiveOverruling":
                if (p11sDivisiveAoes.Count != 0)
                {
                    var deadline = p11sDivisiveAoes[0].Activation.AddSeconds(1d);
                    for (var i = 0; i < p11sDivisiveAoes.Count; ++i)
                    {
                        var a = p11sDivisiveAoes[i];
                        if (a.Activation >= deadline) break;
                        yield return new($"p11s/divisive/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                    }
                }
                yield break;
            case "ArcaneRevelation":
                for (var i = 0; i < p11sArcaneAoes.Count; ++i)
                {
                    var a = p11sArcaneAoes[i];
                    yield return new($"p11s/arcane/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                yield break;
            case "Lightstream":
                for (var i = 0; i < p11sLightstreamAoes.Count; ++i)
                {
                    var a = p11sLightstreamAoes[i];
                    yield return new($"p11s/lightstream/{i}", rule.Component, a.Activation, P11SRect50x10, a.Origin, a.Rotation);
                }
                yield break;
            case "DarkCurrent":
            {
                var count = p11sDarkCurrentAoes.Count;
                var max = count > 9 ? 9 : count;
                for (var i = 0; i < max; ++i)
                {
                    var a = p11sDarkCurrentAoes[i];
                    yield return new($"p11s/darkcur/{i}", rule.Component, a.Activation, P11SCircle8, a.Origin, 0f);
                }
                yield break;
            }
            case "BlindingLight":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p11sBlindingSpreads)) yield return z;
                yield break;
            case "HeartOfJudgment" when p11sJudgmentTowers.Count != 0:
            {
                var inAnyGood = p11sJudgmentTowers.Any(t => t.Contains(viewer.Actor.Position)
                    && SbExLivingParty().Count(x => t.Contains(x.Actor.Actor.Position)) == 2);
                var join = new List<Vector3>();
                var avoid = new List<BozjaCast>();
                foreach (var t in p11sJudgmentTowers)
                {
                    var inside = t.Contains(viewer.Actor.Position);
                    var num = SbExLivingParty().Count(x => t.Contains(x.Actor.Actor.Position));
                    if (num < 2 || inside && num == 2) join.Add(t.Origin);
                    else if (num > 2 || !inside && num == 2) avoid.Add(t);
                }
                if (join.Count > 0)
                    yield return new($"p11s/judge/{p11sJudgmentTowers[0].Generation}/join", rule.Component, p11sJudgmentTowers[0].Activation, null, default, 0f,
                        join.ToArray(), JoinRadius: 4f);
                else if (!inAnyGood)
                    foreach (var t in avoid)
                        yield return new($"p11s/judge/{t.Generation}/avoid", rule.Component, p11sJudgmentTowers[0].Activation, t.Shape, t.Origin, 0f);
                yield break;
            }
        }
    }

    private IEnumerable<BozjaDamage> P11SDamage(BozjaRule rule) => rule.Component switch
    {
        "Styx" => EwExUniformStackSpreadDamage(p11sStyxStacks, []),
        "JuryOverrulingProtean" => P11SProteanDamage(),
        "InevitableLawSentence" => EwExUniformStackSpreadDamage(p11sLawSentenceStacks, []),
        "UpheldOverruling" => EwExUniformStackSpreadDamage(p11sUpheldStacks, p11sUpheldSpreads),
        "BlindingLight" => EwExUniformStackSpreadDamage([], p11sBlindingSpreads),
        "HeartOfJudgment" => EwSavTowerDamage(p11sJudgmentTowers),
        _ => [],
    };

    private IEnumerable<BozjaDamage> P11SProteanDamage()
    {
        if (Primary == null) yield break;
        ulong mask = 0;
        foreach (var (slot, a) in SbExLivingParty())
            if (slot is >= 0 and < 64 && !a.Actor.Dead)
                mask |= 1UL << slot;
        if (mask != 0)
            yield return new(mask, default, "Raidwide");
    }

    private IEnumerable<(Vector3 From, Vector3 To)> P11SMovements(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "DismissalOverruling" && p11sDismissalSource is { } src && !EwExIsKnockbackImmune(viewer, Activation(src)))
        {
            var to = P1SAwayFromSource(viewer.Actor.Position, src.Actor.Position, 11f);
            if (to != viewer.Actor.Position)
                yield return (viewer.Actor.Position, to);
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P11SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "DarkAndLight")
        {
            var slot = PartySlot(viewer.Actor.Id);
            if (slot is >= 0 and < 64)
            {
                var st = p11sDarkLightStates[slot];
                if (st.Tether != 0 && SbExLivingParty().FirstOrDefault(x => x.Slot == st.PartnerSlot).Actor is { } partner)
                    yield return (viewer.Actor.Position, partner.Actor.Position, !st.Bad, false);
                if (P11SDarkAndLightSafespot(slot, viewer) is { } safespot)
                    yield return (viewer.Actor.Position, safespot, true, false);
            }
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P11SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Styx":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p11sStyxStacks, [])) yield return (cast, safe, false);
                yield break;
            case "JuryOverrulingProtean":
                if (Primary is { Actor.Dead: false })
                    yield return (SbExMakeCast(rule, viewer, P11SRect50x8, Primary.Actor.Position, EwSavAngle(Primary.Actor.Position, viewer.Actor.Position), default), false, false);
                yield break;
            case "InevitableLawSentence":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p11sLawSentenceStacks, [])) yield return (cast, safe, false);
                yield break;
            case "UpheldOverruling":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p11sUpheldStacks, p11sUpheldSpreads)) yield return (cast, safe, false);
                yield break;
            case "DarkAndLight":
                if (P11SDarkAndLightSafespot(PartySlot(viewer.Actor.Id), viewer) is { } safespot)
                    yield return (SbExMakeCast(rule, viewer, P11SCircle1, safespot, 0f, default), true, false);
                yield break;
            case "BlindingLight":
                foreach (var (cast, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], p11sBlindingSpreads)) yield return (cast, safe, false);
                yield break;
            case "HeartOfJudgment":
                foreach (var t in p11sJudgmentTowers)
                    yield return (t, false, false);
                yield break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P11SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Styx":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p11sStyxStacks, [])) yield return p;
                yield break;
            case "JuryOverrulingProtean":
                if (Primary is { Actor.Dead: false })
                    foreach (var (_, p) in SbExLivingParty())
                        yield return (p, false, false);
                yield break;
            case "InevitableLawSentence":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p11sLawSentenceStacks, [])) yield return p;
                yield break;
            case "UpheldOverruling":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p11sUpheldStacks, p11sUpheldSpreads)) yield return p;
                yield break;
            case "DarkAndLight":
            {
                var slot = PartySlot(viewer.Actor.Id);
                if (slot is >= 0 and < 64)
                {
                    var st = p11sDarkLightStates[slot];
                    if (st.Tether != 0 && SbExLivingParty().FirstOrDefault(x => x.Slot == st.PartnerSlot).Actor is { } partner)
                        yield return (partner, true, false);
                }
                yield break;
            }
            case "BlindingLight":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], p11sBlindingSpreads)) yield return p;
                yield break;
        }
    }
}
