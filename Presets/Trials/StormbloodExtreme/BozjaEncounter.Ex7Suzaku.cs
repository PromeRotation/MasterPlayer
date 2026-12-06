using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private readonly List<(BozjaActor Target, DateTime Activation)> ex7SpreadsP1 = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> ex7SpreadsP2 = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> ex7ScathingStacks = [];
    private BozjaActor? ex7FlurrySource;
    private ulong ex7FlurryPrevTarget;

    private readonly List<BozjaCast> ex7FeatherAoes = [];
    private ulong ex7FeatherPrimaryMask;
    private readonly List<Vector3> ex7PlumeCache = [];

    private readonly List<SbExTower> ex7EchoTowers = [];
    private bool ex7EchoDone;
    private readonly Dictionary<ulong, (Vector3 Position, float Direction, DateTime Time)> ex7MelodyData = [];

    private BozjaCast? ex7ArenaChangeAoe;
    private DateTime ex7MelodicPullAct;
    private Vector3 ex7MelodicPullOrigin;
    private DateTime ex7RefrainKbAct;
    private Vector3 ex7RefrainKbOrigin;

    private readonly List<(BozjaCast Cast, int SongOrder)> ex7HotspotAoes = [];
    private float ex7HotspotStartRot;
    private int ex7HotspotCasts;
    private bool ex7HotspotHasKb;

    private sealed class Ex7MarchState
    {
        public readonly List<(float Dir, float Duration, DateTime Activation)> Pending = [];
        public DateTime ForcedEnd;
        public bool Active(DateTime now) => ForcedEnd > now || Pending.Count > 0;
    }

    private readonly Dictionary<ulong, Ex7MarchState> ex7MarchRegular = [];
    private readonly Dictionary<ulong, Ex7MarchState> ex7MarchHotspot = [];

    private readonly List<SbExTower> ex7InterludeCache = [];
    private readonly List<SbExTower> ex7InterludeTowers = [];
    private ulong ex7InterludeForbidden;

    internal bool Ex7SpreadsP1Active => ex7SpreadsP1.Count > 0;
    internal bool Ex7SpreadsP2Active => ex7SpreadsP2.Count > 0;
    internal bool Ex7ScathingActive => ex7ScathingStacks.Count > 0;
    internal int Ex7FlurryCasts => SbExCount("PhantomFlurryTB");
    internal int Ex7FeatherAoeCount => ex7FeatherAoes.Count;
    internal int Ex7EchoTowerCount => ex7EchoTowers.Count;
    internal bool Ex7ArenaIsPhase2 => Arena == StormbloodExtremeCatalog.SuzakuPhase2Arena;
    internal int Ex7MelodicCasts => SbExCount("MesmerizingMelody");
    internal int Ex7RefrainCasts => SbExCount("RuthlessRefrain");
    internal int Ex7HotspotCount => ex7HotspotAoes.Count;
    internal int Ex7HotspotCasts => ex7HotspotCasts;
    internal bool Ex7MarchRegularAny => ex7MarchRegular.Count > 0;
    internal int Ex7MarchRegularActive => ex7MarchRegular.Values.Count(s => s.ForcedEnd > Now);
    internal bool Ex7MarchHotspotAny => ex7MarchHotspot.Count > 0;
    internal int Ex7MarchHotspotActive => ex7MarchHotspot.Values.Count(s => s.ForcedEnd > Now);
    internal int Ex7InterludeCacheCount => ex7InterludeCache.Count;
    internal int Ex7InterludeTowerCount => ex7InterludeTowers.Count;

    private void ClearEx7()
    {
        ex7SpreadsP1.Clear();
        ex7SpreadsP2.Clear();
        ex7ScathingStacks.Clear();
        ex7FlurrySource = null;
        ex7FlurryPrevTarget = 0;
        ex7FeatherAoes.Clear();
        ex7FeatherPrimaryMask = 0;
        ex7PlumeCache.Clear();
        ex7EchoTowers.Clear();
        ex7EchoDone = false;
        ex7MelodyData.Clear();
        ex7ArenaChangeAoe = null;
        ex7MelodicPullAct = default;
        ex7MelodicPullOrigin = default;
        ex7RefrainKbAct = default;
        ex7RefrainKbOrigin = default;
        ex7HotspotAoes.Clear();
        ex7HotspotStartRot = 0f;
        ex7HotspotCasts = 0;
        ex7HotspotHasKb = false;
        ex7MarchRegular.Clear();
        ex7MarchHotspot.Clear();
        ex7InterludeCache.Clear();
        ex7InterludeTowers.Clear();
        ex7InterludeForbidden = 0;
    }

    private void ClearEx7Rule(string name)
    {
        switch (name)
        {
            case "RekindleP1": ex7SpreadsP1.Clear(); break;
            case "RekindleP2": ex7SpreadsP2.Clear(); break;
            case "ScathingNet": ex7ScathingStacks.Clear(); break;
            case "PhantomFlurryTB": ex7FlurrySource = null; ex7FlurryPrevTarget = 0; break;
            case "ScarletPlumeTailFeather": ex7FeatherAoes.Clear(); ex7FeatherPrimaryMask = 0; ex7PlumeCache.Clear(); break;
            case "RapturousEchoTowers": ex7EchoTowers.Clear(); ex7EchoDone = false; break;
            case "ScarletMelody": ex7MelodyData.Clear(); break;
            case "ArenaChange": ex7ArenaChangeAoe = null; break;
            case "MesmerizingMelody": ex7MelodicPullAct = default; ex7MelodicPullOrigin = default; break;
            case "RuthlessRefrain": ex7RefrainKbAct = default; ex7RefrainKbOrigin = default; break;
            case "Hotspot": ex7HotspotAoes.Clear(); ex7HotspotCasts = 0; ex7HotspotHasKb = false; break;
            case "PayThePiperRegular": ex7MarchRegular.Clear(); break;
            case "PayThePiperHotspotCombo": ex7MarchHotspot.Clear(); break;
            case "IncandescentInterlude": ex7InterludeCache.Clear(); ex7InterludeTowers.Clear(); ex7InterludeForbidden = 0; break;
        }
    }

    private void ReplayEx7Rule(BozjaRule rule)
    {
        if (rule.Component == "ScarletPlumeTailFeather")
            foreach (var actor in Actors.Values.OrderBy(a => a.BirthOrder))
                if (!actor.Destroyed && actor.Actor.Oid == 0x2466)
                    ex7PlumeCache.Add(actor.Actor.Position with { Y = 0f });
        if (rule.Component == "Hotspot")
            ex7HotspotHasKb = SbExHas("PayThePiperRegular") || SbExHas("PayThePiperHotspotCombo");
        if (rule.Component == "IncandescentInterlude")
            foreach (var actor in Actors.Values.OrderBy(a => a.BirthOrder))
                if (!actor.Destroyed && actor.Actor.Oid == 0x1EA9FF)
                    ex7InterludeCache.Add(new(SbExQuantized(actor.Actor.Position), 4f, 1, 1, 0, Now.AddSeconds(9.7d)));
    }

    private void UpdateEx7()
    {
        SbExPruneDeadSpreads(ex7SpreadsP1);
        SbExPruneDeadSpreads(ex7SpreadsP2);
        ex7ScathingStacks.RemoveAll(s => s.Target.Actor.Dead || s.Target.Destroyed);
    }

    private void Ex7ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x2466 && SbExHas("ScarletPlumeTailFeather"))
            ex7PlumeCache.Add(actor.Actor.Position with { Y = 0f });
        else if (actor.Actor.Oid == 0x1EA9FF && SbExHas("IncandescentInterlude"))
            ex7InterludeCache.Add(new(SbExQuantized(actor.Actor.Position), 4f, 1, 1, 0, Now.AddSeconds(9.7d)));
    }

    private void Ex7Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (status.Id == 1689 && (onlyRule == null || onlyRule.Component == "ScarletPlumeTailFeather")
            && SbExHas("ScarletPlumeTailFeather") && SbExSlot(actor) is >= 0 and var fSlot)
        {
            if (gain) ex7FeatherPrimaryMask |= 1UL << fSlot;
            else ex7FeatherPrimaryMask &= ~(1UL << fSlot);
        }
        else if (status.Id == 1681)
        {
            if ((onlyRule == null || onlyRule.Component == "PayThePiperRegular") && SbExHas("PayThePiperRegular"))
            {
                if (gain)
                {
                    var st = ex7MarchRegular.TryGetValue(actor.Actor.Id, out var r) ? r : ex7MarchRegular[actor.Actor.Id] = new();
                    st.Pending.Clear();
                    st.ForcedEnd = status.ExpiresAt;
                }
                else
                {
                    ex7MarchRegular.Remove(actor.Actor.Id);
                }
            }
            if ((onlyRule == null || onlyRule.Component == "PayThePiperHotspotCombo") && SbExHas("PayThePiperHotspotCombo"))
            {
                if (gain)
                {
                    var st = ex7MarchHotspot.TryGetValue(actor.Actor.Id, out var r) ? r : ex7MarchHotspot[actor.Actor.Id] = new();
                    st.Pending.Clear();
                    st.ForcedEnd = status.ExpiresAt;
                }
                else
                {
                    ex7MarchHotspot.Remove(actor.Actor.Id);
                }
            }
        }
    }

    private void Ex7Tether(BozjaActor source, (uint Id, ulong Target) tether, BozjaRule? onlyRule)
    {
        if (tether.Id != 79 || Actors.GetValueOrDefault(tether.Target) is not { } target || ReferenceEquals(target, Primary))
            return;
        float? rot = source.Actor.Oid switch
        {
            0x246Cu => MathF.PI,
            0x246Du => MathF.PI * 0.5f,
            0x246Eu => 0f,
            0x246Fu => -MathF.PI * 0.5f,
            _ => null,
        };
        if (rot is not float dir) return;
        if ((onlyRule == null || onlyRule.Component == "PayThePiperRegular") && SbExHas("PayThePiperRegular"))
        {
            var st = ex7MarchRegular.TryGetValue(target.Actor.Id, out var r) ? r : ex7MarchRegular[target.Actor.Id] = new();
            st.Pending.Add((dir, 4f, Now.AddSeconds(10d)));
            st.Pending.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
        }
        if ((onlyRule == null || onlyRule.Component == "PayThePiperHotspotCombo") && SbExHas("PayThePiperHotspotCombo"))
        {
            var st = ex7MarchHotspot.TryGetValue(target.Actor.Id, out var r) ? r : ex7MarchHotspot[target.Actor.Id] = new();
            st.Pending.Add((dir, 4f, Now.AddSeconds(10d)));
            st.Pending.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
        }
    }

    private void Ex7Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (icon == 161 && SbExHas("ScathingNet"))
        {
            ex7ScathingStacks.Add((actor, Now.AddSeconds(5.1d)));
        }
        else if (icon == 139)
        {
            if (SbExHas("RekindleP1")) ex7SpreadsP1.Add((actor, Now.AddSeconds(5.1d)));
            if (SbExHas("RekindleP2")) ex7SpreadsP2.Add((actor, Now.AddSeconds(5.1d)));
            if (SbExHas("IncandescentInterlude") && ex7InterludeCache.Count != 0 && SbExSlot(actor) is >= 0 and var slot)
            {
                ex7InterludeForbidden |= 1UL << slot;
                if (ex7InterludeTowers.Count == 0)
                    ex7InterludeTowers.AddRange(ex7InterludeCache);
                var partyCount = Party.Count(p => p.Slot is >= 0 and < 64 && Actors.TryGetValue(p.EntityId, out var a) && !a.Destroyed);
                if (partyCount == 8)
                {
                    for (var i = 0; i < ex7InterludeTowers.Count; ++i)
                        ex7InterludeTowers[i] = ex7InterludeTowers[i] with { ForbiddenMask = ex7InterludeForbidden };
                }
            }
        }
    }

    private void Ex7Animation(ulong source, uint state)
    {
        if (Actors.GetValueOrDefault(source) is not { Actor.Oid: 0x1EA1A1 } actor)
            return;
        if (state == 0x00040008u && SbExHas("ArenaChange"))
        {
            Arena = StormbloodExtremeCatalog.SuzakuPhase2Arena;
            sbExActivePoly = StormbloodExtremeCatalog.SuzakuPhase2Poly;
            sbExSampleRadius = 20f;
            ex7ArenaChangeAoe = null;
        }
        if (SbExHas("RapturousEchoTowers") && state != 0x00010002u && !ex7EchoDone)
        {
            var partyCount = Party.Count(p => p.Slot is >= 0 and < 64 && Actors.TryGetValue(p.EntityId, out var a) && !a.Destroyed);
            if (ex7EchoTowers.Count <= partyCount)
                ex7EchoTowers.Add(new(actor.Actor.Position with { Y = 0f }, 1f, 1, 1, 0, Now.AddSeconds(6.7d)));
        }
        if (SbExHas("ScarletMelody"))
        {
            float? dir = state switch
            {
                0x00080004u => 0f,
                0x02000100u => -90f * MathConstants.DegToRad,
                0x00400020u => 180f * MathConstants.DegToRad,
                0x10000800u => 90f * MathConstants.DegToRad,
                _ => null,
            };
            if (dir is float d)
                ex7MelodyData[actor.Actor.Id] = (actor.Actor.Position with { Y = 0f }, d, Now.AddSeconds(1d));
            else
                ex7MelodyData.Remove(actor.Actor.Id);
        }
    }

    private void Ex7Director(uint command, uint param1)
    {
        if (SbExHas("RapturousEchoTowers") && command == 0x80000001u && param1 == 0x00000001u)
        {
            ex7EchoTowers.Clear();
            ex7EchoDone = true;
        }
    }

    private void Ex7PlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (id == 0x1E43u && actor.Actor.Oid == 0x246Bu && SbExHas("Hotspot"))
        {
            ex7HotspotStartRot = actor.Actor.Rotation + MathF.PI;
            Ex7BuildHotspotAoes(ex7HotspotStartRot, 6.7d);
        }
    }

    private void Ex7BuildHotspotAoes(float startRotRad, double delay)
    {
        var rule = SbExRule("Hotspot");
        if (rule == null || Primary == null) return;
        var qOrigin = SbExQuantized(StormbloodExtremeCatalog.SuzakuCenter);
        var shape = new FanTemplate(21f, 90f * MathConstants.DegToRad);
        foreach (var song in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid is 0x2460u or 0x2461u or 0x2462u or 0x2463u).OrderBy(a => a.BirthOrder))
        {
            var relAngle = SbExAngleFromDirection(
                song.Actor.Position.X - StormbloodExtremeCatalog.SuzakuCenter.X,
                song.Actor.Position.Z - StormbloodExtremeCatalog.SuzakuCenter.Z);
            var degDiff = (startRotRad - relAngle) / MathConstants.DegToRad;
            var index = ((int)MathF.Round(degDiff / 12f) + 30) % 30;
            var rot = song.Actor.Oid switch
            {
                0x2463u => -135.005f * MathConstants.DegToRad, // SongOfDurance -> AnglesIntercardinals[3]
                0x2462u => -45.003f * MathConstants.DegToRad,  // SongOfOblivion -> AnglesIntercardinals[0]
                0x2461u => 44.998f * MathConstants.DegToRad,   // SongOfSorrow -> AnglesIntercardinals[1]
                0x2460u => 134.999f * MathConstants.DegToRad,  // SongOfFire -> AnglesIntercardinals[2]
                _ => 0f,
            };
            ex7HotspotAoes.Add((SbExMakeCast(rule, Primary, shape, qOrigin, rot, Now.AddSeconds(delay + index * 1.25d)), index));
        }
        ex7HotspotAoes.Sort(static (x, y) => x.Cast.Activation.CompareTo(y.Cast.Activation));
    }

    private bool StartEx7Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return false;
        switch (rule.Component)
        {
            case "PhantomFlurryTB":
                if (actor.Cast.ActionId == 13020)
                    ex7FlurrySource = actor;
                else if (actor.Cast.ActionId == 13021)
                {
                    sbExCounts.Remove("PhantomFlurryTB");
                    ex7FlurryPrevTarget = actor.Cast.TargetId;
                }
                return true;
            case "ScarletPlumeTailFeather" when actor.Cast.ActionId == 13012:
                ex7FeatherAoes.Add(SbExMakeCast(rule, actor, new CircleTemplate(9f), actor.Cast.Location, 0f, AllianceRaidwideActivation(actor)));
                return true;
            case "ArenaChange" when actor.Cast.ActionId == 13017:
                ex7ArenaChangeAoe = SbExMakeCast(rule, actor, new CircleTemplate(3.5f), Center, 0f, AllianceRaidwideActivation(actor).AddSeconds(7d));
                return true;
            case "MesmerizingMelody" when actor.Cast.ActionId == 13018:
                ex7MelodicPullAct = AllianceRaidwideActivation(actor);
                ex7MelodicPullOrigin = actor.Actor.Position with { Y = 0f };
                return true;
            case "RuthlessRefrain" when actor.Cast.ActionId == 13019:
                ex7RefrainKbAct = AllianceRaidwideActivation(actor);
                ex7RefrainKbOrigin = actor.Actor.Position with { Y = 0f };
                return true;
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private bool FinishEx7Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "ScarletPlumeTailFeather" when spell.ActionId == 13012:
                ex7FeatherAoes.Clear();
                return true;
            case "MesmerizingMelody" when spell.ActionId == 13018:
                IncSbExCount("MesmerizingMelody");
                ex7MelodicPullAct = default;
                if (SbExHas("Hotspot") && ex7HotspotAoes.Count != 16)
                {
                    ex7HotspotAoes.Clear();
                    ex7HotspotCasts = 0;
                    Ex7BuildHotspotAoes(ex7HotspotStartRot, -2.2d);
                }
                return true;
            case "RuthlessRefrain" when spell.ActionId == 13019:
                IncSbExCount("RuthlessRefrain");
                ex7RefrainKbAct = default;
                if (SbExHas("Hotspot") && ex7HotspotAoes.Count != 16)
                {
                    ex7HotspotAoes.Clear();
                    ex7HotspotCasts = 0;
                    Ex7BuildHotspotAoes(ex7HotspotStartRot, -2.2d);
                }
                return true;
            case "Hotspot" when spell.ActionId == 13026:
                ++ex7HotspotCasts;
                return true;
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private void Ex7Effect(BozjaActor caster, uint action)
    {
        switch (action)
        {
            case 12867 when SbExHas("ScathingNet"):
                ex7ScathingStacks.Clear();
                break;
            case 13021 or 12863 when SbExHas("PhantomFlurryTB"):
                IncSbExCount("PhantomFlurryTB");
                break;
            case 13024:
                if (SbExHas("RekindleP1"))
                {
                    ex7SpreadsP1.Clear();
                    IncSbExCount("RekindleP1");
                }
                if (SbExHas("RekindleP2"))
                {
                    ex7SpreadsP2.Clear();
                    IncSbExCount("RekindleP2");
                }
                break;
            case 13029 or 12860 when SbExHas("IncandescentInterlude"):
                ex7InterludeTowers.Clear();
                break;
        }
    }

    private IEnumerable<BozjaAoe> Ex7Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ScathingNet":
                if (ex7ScathingStacks.Count > 0)
                {
                    var s = ex7ScathingStacks[0];
                    yield return new(SbExMakeCast(rule, s.Target, new CircleTemplate(6f), s.Target.Actor.Position, 0f, s.Activation), false, SafeColor: true);
                }
                break;
            case "ScarletPlumeTailFeather":
                foreach (var c in ex7FeatherAoes)
                    yield return new(c, false);
                break;
            case "ArenaChange":
                if (ex7ArenaChangeAoe != null)
                    yield return new(ex7ArenaChangeAoe, false);
                break;
            case "Hotspot":
                var count = ex7HotspotAoes.Count;
                if (count == 0) yield break;
                var max = count > 2 ? 2 : count;
                var maxC = Math.Min(max, count - ex7HotspotCasts);
                var marchActive = ex7HotspotHasKb && (Ex7ActiveMarchMap()?.Count > 0);
                for (var i = ex7HotspotCasts; i < ex7HotspotCasts + maxC; ++i)
                {
                    var cast = ex7HotspotAoes[i].Cast;
                    if (i == ex7HotspotCasts)
                        yield return new(cast, Danger: i != count - 1, Risky: true);
                    else
                        yield return new(cast, false, Risky: marchActive);
                }
                break;
        }
    }

    private Dictionary<ulong, Ex7MarchState>? Ex7ActiveMarchMap()
        => SbExHas("PayThePiperRegular") ? ex7MarchRegular : SbExHas("PayThePiperHotspotCombo") ? ex7MarchHotspot : null;

    private IEnumerable<BozjaHint> Ex7Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ScathingNet":
                if (ex7ScathingStacks.Count > 0)
                {
                    var target = ex7ScathingStacks[0].Target;
                    var count = SbExLivingParty(true).Count(p => SbExInCircle(p.Actor.Actor.Position, target.Actor.Position, 6f));
                    yield return new("Stack!", count < 8 || count > 8);
                }
                break;
            case "PhantomFlurryTB":
                if (ex7FlurrySource != null && ex7FlurrySource.Actor.TargetId == ex7FlurryPrevTarget && AlthykTank(viewer))
                    yield return new(ex7FlurryPrevTarget != viewer.Actor.Id ? "Provoke!" : "Pass aggro!");
                break;
            case "RekindleP1":
                foreach (var h in SbExSpreadHints(viewer, ex7SpreadsP1, 6f)) yield return h;
                if (ex7SpreadsP1.Any(s => ReferenceEquals(s.Target, viewer)))
                {
                    var hasTailFeather = Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x2467);
                    yield return new(hasTailFeather ? "Intersect the hitbox of a bird and pull it out of AOEs!" : "Avoid intersecting bird hitboxes!");
                }
                break;
            case "RekindleP2":
                foreach (var h in SbExSpreadHints(viewer, ex7SpreadsP2, 6f)) yield return h;
                break;
            case "ScarletPlumeTailFeather":
                if (ex7FeatherAoes.Any(c => c.Contains(viewer.Actor.Position)))
                    yield return new("GTFO from aoe!");
                if (Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x2467 && a.Actor.Targetable))
                    yield return new("Kill birds outside of AOEs!");
                break;
            case "RapturousEchoTowers":
                if (ex7EchoTowers.Count > 0)
                    yield return new("Stand in a tower and match the arrow direction!",
                        !ex7EchoTowers.Any(t => SbExInCircle(viewer.Actor.Position, t.Position, t.Radius)));
                break;
            case "PayThePiperRegular":
            case "PayThePiperHotspotCombo":
                var moves = Ex7Movements(viewer, rule).ToArray();
                if (moves.Length > 0 && moves[^1].From != moves[^1].To && !Arena.Contains(moves[^1].To, 0f))
                    yield return new("Aim for safe spot!");
                break;
            case "IncandescentInterlude":
                foreach (var h in SbExTowerHints(viewer, ex7InterludeTowers)) yield return h;
                break;
        }
    }

    private IEnumerable<string> Ex7GlobalHints(BozjaRule rule)
    {
        yield break;
    }

    private IEnumerable<BozjaZone> Ex7Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ScathingNet":
                if (ex7ScathingStacks.Count > 0)
                {
                    var s = ex7ScathingStacks[0];
                    yield return new("ex7/scathing", rule.Component, s.Activation,
                        new SbExInvertedCircleSdfTemplate(s.Target.Actor.Position with { Y = 0f }, 6f),
                        s.Target.Actor.Position with { Y = 0f }, 0f);
                }
                break;
            case "RekindleP1":
                foreach (var z in SbExSpreadNavigation(viewer, rule, ex7SpreadsP1, 6f)) yield return z;
                if (!Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x2467)
                    && ex7SpreadsP1.Any(s => ReferenceEquals(s.Target, viewer)))
                    foreach (var lady in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2465).OrderBy(a => a.BirthOrder))
                        yield return new($"ex7/rekindle/lady/{lady.BirthOrder}", rule.Component, default,
                            new CircleTemplate(7.12f), lady.Actor.Position with { Y = 0f }, 0f);
                break;
            case "RekindleP2":
                foreach (var z in SbExSpreadNavigation(viewer, rule, ex7SpreadsP2, 6f)) yield return z;
                break;
            case "ScarletPlumeTailFeather":
                var vSlot = SbExSlot(viewer);
                if (ex7SpreadsP1.Any(s => ReferenceEquals(s.Target, viewer)))
                {
                    var partyCount = Party.Count(p => p.Slot is >= 0 and < 64 && Actors.TryGetValue(p.EntityId, out var a) && !a.Destroyed);
                    if (partyCount == 8)
                    {
                        foreach (var lady in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2465 && a.Actor.Dead).OrderBy(a => a.BirthOrder))
                        {
                            var gp = lady.Actor.Position with { Y = 0f };
                            yield return new($"ex7/feather/goal/{lady.BirthOrder}", rule.Component, default,
                                new CrescentProximityTemplate(gp, 7.12f, 100f), gp, 0f, Goal: true, GoalPriority: 100);
                        }
                    }
                    else
                    {
                        yield return new("ex7/feather/goal/center", rule.Component, default,
                            new CrescentProximityTemplate(StormbloodExtremeCatalog.SuzakuCenter, 7.12f, 100f), StormbloodExtremeCatalog.SuzakuCenter, 0f, Goal: true, GoalPriority: 100);
                    }
                }
                else if (vSlot >= 0 && (ex7FeatherPrimaryMask & (1UL << vSlot)) != 0)
                {
                    for (var i = 0; i < ex7PlumeCache.Count; ++i)
                    {
                        var d = ex7PlumeCache[i] - StormbloodExtremeCatalog.SuzakuCenter;
                        var len = MathF.Sqrt(d.X * d.X + d.Z * d.Z);
                        var dir = len > 0f ? new Vector3(d.X / len, 0f, d.Z / len) : Vector3.Zero;
                        var goalPos = StormbloodExtremeCatalog.SuzakuCenter - 20f * dir;
                        yield return new($"ex7/feather/plume/{i}", rule.Component, default,
                            new CrescentProximityTemplate(goalPos, 5f, 100f), goalPos, 0f, Goal: true, GoalPriority: 100);
                    }
                }
                else
                {
                    foreach (var aoe in ex7FeatherAoes)
                        yield return new($"ex7/feather/aoe/{aoe.Generation}", rule.Component, aoe.Activation, aoe.Shape, aoe.Origin, aoe.Rotation);
                }
                break;
            case "RapturousEchoTowers":
                foreach (var z in SbExTowerNavigation(viewer, rule, ex7EchoTowers, "ex7/echo")) yield return z;
                break;
            case "ArenaChange":
                if (ex7ArenaChangeAoe != null)
                    yield return new("ex7/arena", rule.Component, ex7ArenaChangeAoe.Activation, ex7ArenaChangeAoe.Shape, ex7ArenaChangeAoe.Origin, 0f);
                break;
            case "MesmerizingMelody":
                if (ex7MelodicPullAct != default && !ImmuneAt(SbExSlot(viewer), ex7MelodicPullAct))
                    yield return new("ex7/melodic", rule.Component, ex7MelodicPullAct,
                        new CircleTemplate(14.5f), ex7MelodicPullOrigin, 0f);
                break;
            case "RuthlessRefrain":
                if (ex7RefrainKbAct != default && !ImmuneAt(SbExSlot(viewer), ex7RefrainKbAct))
                    yield return new("ex7/refrain", rule.Component, ex7RefrainKbAct,
                        new SbExInvertedCircleSdfTemplate(ex7RefrainKbOrigin, 9f), ex7RefrainKbOrigin, 0f);
                break;
            case "Hotspot":
                foreach (var aoe in Ex7Visible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"ex7/hotspot/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                var marchBusy = ex7HotspotHasKb && (Ex7ActiveMarchMap()?.Count > 0);
                var hc = ex7HotspotAoes.Count;
                if (hc != 0 && !(hc == 16 && ex7HotspotCasts >= 15) && !(hc == 8 && ex7HotspotCasts >= 7) && !marchBusy)
                    yield return new("ex7/hotspot/cross", rule.Component, DateTime.MaxValue,
                        new SbExInvertedCrossSdfTemplate(StormbloodExtremeCatalog.SuzakuCenter, 0f, 20f, 1f),
                        StormbloodExtremeCatalog.SuzakuCenter, 0f);
                break;
            case "PayThePiperRegular":
            case "PayThePiperHotspotCombo":
                var map = rule.Component == "PayThePiperRegular" ? ex7MarchRegular : ex7MarchHotspot;
                if (map.TryGetValue(viewer.Actor.Id, out var st) && st.Pending.Count != 0)
                {
                    var offset = rule.Component == "PayThePiperRegular" ? 25f : 30f;
                    var move0 = st.Pending[0];
                    var (s, c) = MathF.SinCos(move0.Dir);
                    var dir = new Vector3(s, 0f, c);
                    var shapes = new ISbExDistanceTemplate[]
                    {
                        new SbExInvertedCircleSdfTemplate(StormbloodExtremeCatalog.SuzakuCenter - offset * dir, 19f),
                        new SbExRectSdfTemplate(StormbloodExtremeCatalog.SuzakuCenter, -dir.X, -dir.Z, 20f, 0f, 4.5f),
                    };
                    yield return new($"ex7/{rule.Component}", rule.Component, move0.Activation,
                        new SbExUnionSdfTemplate(shapes), StormbloodExtremeCatalog.SuzakuCenter, 0f);
                }
                break;
            case "IncandescentInterlude":
                foreach (var z in SbExTowerNavigation(viewer, rule, ex7InterludeTowers, "ex7/interlude")) yield return z;
                if (ex7RefrainKbAct != default)
                {
                    var pCount = Party.Count(p => p.Slot is >= 0 and < 64 && Actors.TryGetValue(p.EntityId, out var a) && !a.Destroyed);
                    var mySlot = SbExSlot(viewer);
                    if (pCount == 8 && mySlot >= 0)
                    {
                        var isSpread = (ex7InterludeForbidden & (1UL << mySlot)) != 0;
                        var baseAngles = isSpread
                            ? new[] { -90.004f * MathConstants.DegToRad, -0.003f * MathConstants.DegToRad, 180f * MathConstants.DegToRad, 89.999f * MathConstants.DegToRad }
                            : new[] { -45.003f * MathConstants.DegToRad, 44.998f * MathConstants.DegToRad, 134.999f * MathConstants.DegToRad, -135.005f * MathConstants.DegToRad };
                        var cones = baseAngles.Select(a => (ISbExDistanceTemplate)new SbExConeSdfTemplate(StormbloodExtremeCatalog.SuzakuCenter, 20f, a, 35f * MathConstants.DegToRad)).ToArray();
                        yield return new("ex7/interlude/kb", rule.Component, ex7RefrainKbAct,
                            new SbExUnionSdfTemplate(cones), StormbloodExtremeCatalog.SuzakuCenter, 0f);
                    }
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> Ex7Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ScathingNet":
                if (ex7ScathingStacks.Count > 0)
                    yield return new(PartyMask(_ => true), ex7ScathingStacks[0].Activation, "Stack");
                break;
            case "RekindleP1":
                foreach (var d in SbExSpreadDamage(ex7SpreadsP1)) yield return d;
                break;
            case "RekindleP2":
                foreach (var d in SbExSpreadDamage(ex7SpreadsP2)) yield return d;
                break;
            case "RapturousEchoTowers":
                foreach (var d in SbExTowerDamage(ex7EchoTowers)) yield return d;
                break;
            case "IncandescentInterlude":
                foreach (var d in SbExTowerDamage(ex7InterludeTowers)) yield return d;
                break;
        }
    }

    private IEnumerable<(float Center, float HalfWidth, DateTime Activation)> Ex7Directions(BozjaActor viewer)
    {
        if (!SbExHas("ScarletMelody") || ex7MelodyData.Count == 0)
            yield break;
        foreach (var entry in ex7MelodyData.Values)
            if (SbExInCircle(viewer.Actor.Position, entry.Position, 1f))
            {
                yield return (entry.Direction, 175f * MathConstants.DegToRad, entry.Time);
                yield break;
            }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool StopAfterWall)> Ex7Movements(BozjaActor viewer, BozjaRule rule)
    {
        const float ForcedMarchSpeed = 6.6f;
        const float MaxIntersectionError = 0.5f - 0.499f;
        var pos = viewer.Actor.Position with { Y = 0f };
        switch (rule.Component)
        {
            case "MesmerizingMelody" when ex7MelodicPullAct != default && !ImmuneAt(SbExSlot(viewer), ex7MelodicPullAct):
                var dx = ex7MelodicPullOrigin.X - pos.X;
                var dz = ex7MelodicPullOrigin.Z - pos.Z;
                var dLen = MathF.Sqrt(dx * dx + dz * dz);
                if (dLen > 0f)
                {
                    var dir = new Vector3(dx / dLen, 0f, dz / dLen);
                    var dist = MathF.Min(11f, SbExRayBounds(sbExActivePoly, Center, pos, dir) + MaxIntersectionError);
                    if (dist > 0f)
                        yield return (pos, pos + dist * dir, true);
                }
                break;
            case "RuthlessRefrain" when ex7RefrainKbAct != default && !ImmuneAt(SbExSlot(viewer), ex7RefrainKbAct):
                var kx = pos.X - ex7RefrainKbOrigin.X;
                var kz = pos.Z - ex7RefrainKbOrigin.Z;
                var kLen = MathF.Sqrt(kx * kx + kz * kz);
                if (kLen > 0f)
                {
                    var dir = new Vector3(kx / kLen, 0f, kz / kLen);
                    var dist = MathF.Min(11f, SbExRayBounds(sbExActivePoly, Center, pos, dir) + MaxIntersectionError);
                    if (dist > 0f)
                        yield return (pos, pos + dist * dir, true);
                }
                break;
            case "PayThePiperRegular" or "PayThePiperHotspotCombo":
                var map = rule.Component == "PayThePiperRegular" ? ex7MarchRegular : ex7MarchHotspot;
                if (!map.TryGetValue(viewer.Actor.Id, out var st)) yield break;
                var curDir = 0f;
                if (st.ForcedEnd > Now)
                {
                    curDir = viewer.Actor.Rotation;
                    var (s, c) = MathF.SinCos(curDir);
                    var wdir = new Vector3(s, 0f, c);
                    var dist = MathF.Min(ForcedMarchSpeed * (float)(st.ForcedEnd - Now).TotalSeconds,
                        SbExRayBounds(sbExActivePoly, Center, pos, wdir) + MaxIntersectionError);
                    var to = pos + dist * wdir;
                    yield return (pos, to, true);
                    pos = to;
                }
                foreach (var move in st.Pending)
                {
                    curDir += move.Dir;
                    var (s, c) = MathF.SinCos(curDir);
                    var wdir = new Vector3(s, 0f, c);
                    var dist = MathF.Min(ForcedMarchSpeed * move.Duration,
                        SbExRayBounds(sbExActivePoly, Center, pos, wdir) + MaxIntersectionError);
                    var to = pos + dist * wdir;
                    yield return (pos, to, true);
                    pos = to;
                }
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject)> Ex7DrawEnemies()
    {
        if (Primary != null) yield return (Primary, false);
        foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2465).OrderBy(a => a.BirthOrder))
            yield return (a, true);
        foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2466).OrderBy(a => a.BirthOrder))
            yield return (a, false);
    }

    private IEnumerable<BozjaActor> Ex7ImportantPlayers(BozjaRule rule)
    {
        if (rule.Component == "ScathingNet")
            foreach (var s in ex7ScathingStacks)
                yield return s.Target;
        else if (rule.Component == "RekindleP1")
            foreach (var s in ex7SpreadsP1)
                yield return s.Target;
        else if (rule.Component == "RekindleP2")
            foreach (var s in ex7SpreadsP2)
                yield return s.Target;
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ex7ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "RekindleP1":
                foreach (var s in ex7SpreadsP1)
                    if (ReferenceEquals(s.Target, viewer))
                        yield return (SbExMakeCast(rule, viewer, new CircleTemplate(6f), viewer.Actor.Position, 0f, default), false);
                if (ex7SpreadsP1.Any(s => ReferenceEquals(s.Target, viewer))
                    && !Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x2467))
                    foreach (var lady in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x2465 && a.Actor.Dead).OrderBy(a => a.BirthOrder))
                        yield return (SbExMakeCast(rule, lady, new CircleTemplate(1.12f), lady.Actor.Position, 0f, default), false);
                break;
            case "RekindleP2":
                foreach (var s in ex7SpreadsP2)
                    if (ReferenceEquals(s.Target, viewer))
                        yield return (SbExMakeCast(rule, viewer, new CircleTemplate(6f), viewer.Actor.Position, 0f, default), false);
                break;
            case "RapturousEchoTowers":
                foreach (var t in ex7EchoTowers)
                    yield return (SbExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation),
                        SbExInCircle(viewer.Actor.Position, t.Position, t.Radius));
                break;
            case "IncandescentInterlude":
                var mySlot = SbExSlot(viewer);
                foreach (var t in ex7InterludeTowers)
                {
                    var forbidden = mySlot >= 0 && (t.ForbiddenMask & (1UL << mySlot)) != 0;
                    var count = SbExLivingParty(true).Count(p => (t.ForbiddenMask & (1UL << p.Slot)) == 0 && SbExInCircle(p.Actor.Actor.Position, t.Position, t.Radius));
                    yield return (SbExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation),
                        !forbidden && count >= t.MinSoakers && count <= t.MaxSoakers);
                }
                break;
        }
    }
}
