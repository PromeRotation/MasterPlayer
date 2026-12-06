using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private BozjaActor? ex6Hakutei;
    internal bool Ex6IntermissionActive { get; private set; }
    private DateTime ex6AratamaNextSpread;
    private readonly List<(BozjaActor Target, DateTime Activation)> ex6WhiteHeralds = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> ex6AratamaSpreads = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> ex6HeavenlyBaits = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> ex6GaleForceBaits = [];
    private readonly List<SbExTower> ex6Towers = [];
    private ulong ex6StakesForbidden;
    private ulong ex6OminousMask;
    private int ex6VacuumCasts;
    private bool ex6VacuumActive;
    private readonly List<(BozjaActor Caster, BozjaCast Cast)> ex6IntermissionOrbs = [];

    private sealed class Ex6ExaflareLine
    {
        public Vector3 Next;
        public Vector3 Advance;
        public DateTime NextExplosion;
        public double TimeToMove;
        public int ExplosionsLeft;
        public int MaxShown;
    }

    private readonly List<Ex6ExaflareLine> ex6Exaflares = [];
    private readonly List<BozjaAoe> ex6ExaflareCache = [];

    internal BozjaActor? Ex6Hakutei() => ex6Hakutei;
    internal int Ex6StunCount { get; private set; }
    internal bool Ex6OminousAny => ex6OminousMask != 0;
    internal bool Ex6WhiteHeraldActive => ex6WhiteHeralds.Count > 0;
    internal int Ex6AratamaFinished => SbExCount("AratamaPuddleBait");
    internal int Ex6WhiteHeraldFinished => SbExCount("WhiteHerald");
    internal int Ex6HeavenlyCasts => SbExCount("HeavenlyStrike");
    internal int Ex6GaleForceCasts => SbExCount("GaleForce");
    internal bool Ex6GaleForceActive => ex6GaleForceBaits.Count > 0;
    internal bool Ex6VacuumActive => SbExHas("VacuumClaw") && ex6VacuumActive;
    internal bool Ex6SweepIntermissionCount => SbExCount("IntermissionSweepTheLeg") > 0;

    private void ClearEx6()
    {
        ex6Hakutei = null;
        Ex6IntermissionActive = false;
        Ex6StunCount = 0;
        ex6AratamaNextSpread = default;
        ex6WhiteHeralds.Clear();
        ex6AratamaSpreads.Clear();
        ex6HeavenlyBaits.Clear();
        ex6GaleForceBaits.Clear();
        ex6Towers.Clear();
        ex6StakesForbidden = 0;
        ex6OminousMask = 0;
        ex6VacuumCasts = 0;
        ex6VacuumActive = false;
        ex6IntermissionOrbs.Clear();
        ex6Exaflares.Clear();
        ex6ExaflareCache.Clear();
    }

    private void ClearEx6Rule(string name)
    {
        switch (name)
        {
            case "HeavenlyStrike": ex6HeavenlyBaits.Clear(); break;
            case "WhiteHerald": ex6WhiteHeralds.Clear(); break;
            case "AratamaPuddleBait": ex6AratamaSpreads.Clear(); ex6AratamaNextSpread = default; break;
            case "GaleForce": ex6GaleForceBaits.Clear(); break;
            case "HighestStakes": ex6Towers.Clear(); ex6StakesForbidden = 0; break;
            case "OminousWind": ex6OminousMask = 0; break;
            case "Intermission": Ex6IntermissionActive = false; break;
            case "IntermissionOrbAratama": ex6IntermissionOrbs.Clear(); break;
            case "HundredfoldHavoc": ex6Exaflares.Clear(); ex6ExaflareCache.Clear(); break;
            case "StateOfShock": Ex6StunCount = 0; break;
            case "VacuumClaw": ex6VacuumCasts = 0; ex6VacuumActive = false; break;
        }
    }

    internal void SetEx6NormalArena()
    {
        Arena = StormbloodExtremeCatalog.ByakkoNormalArena;
        sbExActivePoly = StormbloodExtremeCatalog.ByakkoNormalPoly;
        sbExSampleRadius = 19.5f;
    }

    internal void SetEx6IntermissionArena()
    {
        Arena = StormbloodExtremeCatalog.ByakkoIntermissionArena;
        sbExActivePoly = StormbloodExtremeCatalog.ByakkoIntermissionPoly;
        sbExSampleRadius = 15f;
    }

    private void UpdateEx6()
    {
        ex6Hakutei ??= Actors.Values.OrderBy(a => a.BirthOrder).FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x20F4);
        ex6GaleForceBaits.RemoveAll(b => b.Target.Actor.Dead || b.Target.Destroyed);
        SbExPruneDeadSpreads(ex6WhiteHeralds);
        SbExPruneDeadSpreads(ex6AratamaSpreads);
        if (SbExHas("VacuumClaw") && !ex6VacuumActive && ex6VacuumCasts == 0)
            ex6VacuumActive = true;
    }

    private void Ex6ActorCreated(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x20F4 && ex6Hakutei == null)
            ex6Hakutei = actor;
    }

    private void Ex6Status(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (status.Id == 201 && (onlyRule == null || onlyRule.Component == "StateOfShock") && SbExHas("StateOfShock"))
        {
            if (gain) ++Ex6StunCount;
            else --Ex6StunCount;
        }
        else if (status.Id == 1481 && (onlyRule == null || onlyRule.Component == "OminousWind") && SbExHas("OminousWind"))
        {
            var slot = SbExSlot(actor);
            if (slot >= 0)
            {
                if (gain) ex6OminousMask |= 1UL << slot;
                else ex6OminousMask &= ~(1UL << slot);
            }
        }
    }

    private void Ex6Animation(ulong source, uint state)
    {
        if (SbExHas("Intermission")
            && Actors.GetValueOrDefault(source) is { Actor.Oid: 0x1EA1A1 }
            && state is 0x00040008u or 0x00100020u)
        {
            Ex6IntermissionActive = state == 0x00040008u;
        }
    }

    private void Ex6Icon(BozjaActor actor, uint icon, ulong target)
    {
        var resolved = Actors.GetValueOrDefault(target) ?? actor;
        switch (icon)
        {
            case 87 when SbExHas("WhiteHerald"):
                ex6WhiteHeralds.Add((actor, Now.AddSeconds(5.1d)));
                break;
            case 4 when SbExHas("AratamaPuddleBait"):
                ex6AratamaSpreads.Add((actor, Now.AddSeconds(5.1d)));
                break;
            case 101 when SbExHas("GaleForce") && Primary != null:
                ex6GaleForceBaits.Add((Primary, resolved, Now.AddSeconds(8.1d)));
                break;
            case 62 when SbExHas("HighestStakes"):
                ex6Towers.Add(new(SbExQuantized(actor.Actor.Position), 6f, 3, 3, ex6StakesForbidden, Now.AddSeconds(6.1d)));
                break;
        }
    }

    private bool StartEx6Rule(BozjaActor actor, BozjaRule rule)
    {
        if (!rule.Actions.Contains(actor.Cast!.ActionId))
            return false;
        switch (rule.Component)
        {
            case "HeavenlyStrike":
                if (Actors.GetValueOrDefault(actor.Cast.TargetId) is { } target)
                    ex6HeavenlyBaits.Add((actor, target, AllianceRaidwideActivation(actor)));
                return true;
            case "HundredfoldHavoc" when actor.Cast.ActionId == 10213:
                var rot = actor.Cast.Rotation ?? actor.Actor.Rotation;
                var (s, c) = MathF.SinCos(rot);
                ex6Exaflares.Add(new()
                {
                    Next = actor.Actor.Position with { Y = 0f },
                    Advance = new Vector3(5f * s, 0f, 5f * c),
                    NextExplosion = AllianceRaidwideActivation(actor),
                    TimeToMove = 1.1d,
                    ExplosionsLeft = 4,
                    MaxShown = 2,
                });
                RebuildEx6ExaflareCache(rule);
                return true;
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private bool FinishEx6Rule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component == "HeavenlyStrike" && spell.ActionId == 10202)
        {
            ex6HeavenlyBaits.RemoveAll(b => ReferenceEquals(b.Source, actor));
            return true;
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private void Ex6Effect(BozjaActor caster, uint action, Vector3? position, ulong[]? targets)
    {
        switch (action)
        {
            case 10564 when SbExHas("StormPulseRepeat"):
                IncSbExCount("StormPulseRepeat");
                break;
            case 10235 when SbExHas("FellSwoop"):
                IncSbExCount("FellSwoop");
                break;
            case 10070 when SbExHas("StateOfShock"):
                IncSbExCount("StateOfShock");
                break;
            case 10202 when SbExHas("HeavenlyStrike"):
                IncSbExCount("HeavenlyStrike");
                break;
            case 10207 when SbExHas("SteelClaw"):
                IncSbExCount("SteelClaw");
                break;
            case 10234 when SbExHas("WhiteHerald"):
                ex6WhiteHeralds.RemoveAll(s => s.Target.Actor.Id == (targets is { Length: > 0 } ? targets[0] : 0));
                if (ex6WhiteHeralds.Count > 0) ex6WhiteHeralds.Clear();
                IncSbExCount("WhiteHerald");
                break;
            case 9821 when SbExHas("AratamaPuddleBait"):
                if (Now > ex6AratamaNextSpread)
                {
                    IncSbExCount("AratamaPuddleBait");
                    if (SbExCount("AratamaPuddleBait") >= 3)
                        ex6AratamaSpreads.Clear();
                    else
                        ex6AratamaNextSpread = Now.AddSeconds(0.5d);
                }
                break;
            case 10216 when SbExHas("GaleForce"):
                IncSbExCount("GaleForce");
                if (ex6GaleForceBaits.Count > 0)
                    ex6GaleForceBaits.RemoveAt(0);
                break;
            case 10217 when SbExHas("VacuumClaw"):
                var vcCount = Actors.Values.Count(a => !a.Destroyed && a.Actor.Oid == 0x1EA957 && !a.Actor.Dead);
                if (++ex6VacuumCasts == 13 * vcCount)
                    ex6VacuumActive = false;
                break;
            case 10211 when SbExHas("HighestStakes"):
                IncSbExCount("HighestStakes");
                ex6Towers.Clear();
                foreach (var tid in targets ?? [])
                    if (Actors.GetValueOrDefault(tid) is { } hit && SbExSlot(hit) is >= 0 and var slot)
                        ex6StakesForbidden |= 1UL << slot;
                break;
            case 10223 when SbExHas("IntermissionOrbAratama") && position != null && SbExRule("IntermissionOrbAratama") is { } orbRule:
                ex6IntermissionOrbs.Add((caster, SbExMakeCast(orbRule, caster, new CircleTemplate(2f), position.Value, 0f, Now.AddSeconds(5.1d))));
                break;
            case 10224 when SbExHas("IntermissionOrbAratama") && position != null:
                IncSbExCount("IntermissionOrbAratama");
                var pos24 = position.Value;
                var orbIdx = ex6IntermissionOrbs.FindIndex(o => AlmostEqual(o.Cast.Origin, pos24));
                if (orbIdx >= 0)
                    ex6IntermissionOrbs.RemoveAt(orbIdx);
                break;
            case 10213 or 10214 when SbExHas("HundredfoldHavoc"):
                IncSbExCount("HundredfoldHavoc");
                var exaPos = caster.Actor.Position;
                for (var i = 0; i < ex6Exaflares.Count; ++i)
                {
                    var line = ex6Exaflares[i];
                    if (DistanceSquared(line.Next, exaPos) <= 1f)
                    {
                        line.Next = (exaPos with { Y = 0f }) + line.Advance;
                        line.NextExplosion = Now.AddSeconds(line.TimeToMove);
                        --line.ExplosionsLeft;
                        if (line.ExplosionsLeft == 0)
                            ex6Exaflares.RemoveAt(i);
                        RebuildEx6ExaflareCache(SbExRule("HundredfoldHavoc"));
                        break;
                    }
                }
                break;
        }
    }

    internal IEnumerable<BozjaAoe> Ex6Visible(BozjaActor? viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HeavenlyStrike":
                foreach (var b in ex6HeavenlyBaits)
                    if (!b.Source.Actor.Dead && (viewer == null || !ReferenceEquals(b.Target, viewer)))
                        yield return new(SbExMakeCast(rule, b.Source, new CircleTemplate(3f), b.Target.Actor.Position, 0f, b.Activation), false);
                break;
            case "GaleForce":
                foreach (var b in ex6GaleForceBaits)
                    if (!b.Source.Actor.Dead && (viewer == null || !ReferenceEquals(b.Target, viewer)))
                        yield return new(SbExMakeCast(rule, b.Source, new CircleTemplate(6f), b.Target.Actor.Position, 0f, b.Activation), false);
                break;
            case "UnrelentingAnguish":
                foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
                    if (!a.Destroyed && a.Actor.Oid == 0x20F5 && !a.Actor.Dead)
                        yield return new(SbExMakeCast(rule, a, new BozjaCapsuleTemplate(2f, 2f), a.Actor.Position, a.Actor.Rotation, default), false);
                break;
            case "AratamaPuddleVoidzone":
                foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
                    if (!a.Destroyed && a.Actor.Oid == 0x1E8EA9 && a.Actor.EventState != 7)
                        yield return new(SbExMakeCast(rule, a, new CircleTemplate(4f), a.Actor.Position, a.Actor.Rotation, default), false);
                break;
            case "VacuumClaw":
                foreach (var a in Actors.Values.OrderBy(x => x.BirthOrder))
                    if (!a.Destroyed && a.Actor.Oid == 0x1EA957 && !a.Actor.Dead)
                        yield return new(SbExMakeCast(rule, a, new CircleTemplate(12f), a.Actor.Position, a.Actor.Rotation, default), false);
                break;
            case "IntermissionOrbAratama":
                foreach (var orb in ex6IntermissionOrbs)
                    yield return new(orb.Cast, false);
                break;
            case "HundredfoldHavoc":
                foreach (var aoe in ex6ExaflareCache)
                    yield return aoe;
                break;
        }
    }

    private void RebuildEx6ExaflareCache(BozjaRule? rule)
    {
        ex6ExaflareCache.Clear();
        if (rule == null || Primary == null || ex6Exaflares.Count == 0)
            return;
        var circle5 = new CircleTemplate(5f);
        foreach (var l in ex6Exaflares)
        {
            var num = Math.Min(l.ExplosionsLeft, l.MaxShown);
            var pos = l.Next;
            var time = l.NextExplosion > Now ? l.NextExplosion : Now;
            for (var j = 1; j < num; ++j)
            {
                pos += l.Advance;
                time = time.AddSeconds(l.TimeToMove);
                ex6ExaflareCache.Add(new(SbExMakeCast(rule, Primary, circle5, SbExQuantized(pos), 0f, time), false));
            }
        }
        foreach (var l in ex6Exaflares)
            if (l.ExplosionsLeft != 0)
                ex6ExaflareCache.Add(new(SbExMakeCast(rule, Primary, circle5, SbExQuantized(l.Next), 0f, l.NextExplosion), Danger: true));
    }

    private IEnumerable<BozjaHint> Ex6Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HeavenlyStrike":
                foreach (var h in Ex6BaitHints(viewer, ex6HeavenlyBaits, 3f)) yield return h;
                break;
            case "GaleForce":
                foreach (var h in Ex6BaitHints(viewer, ex6GaleForceBaits, 6f)) yield return h;
                break;
            case "SteelClaw":
                foreach (var h in SbExCleaveHints(viewer, 0x20F4, 17.75f, 60f * MathConstants.DegToRad)) yield return h;
                break;
            case "WhiteHerald":
                foreach (var h in SbExSpreadHints(viewer, ex6WhiteHeralds, 15f)) yield return h;
                break;
            case "AratamaPuddleBait":
                foreach (var h in SbExSpreadHints(viewer, ex6AratamaSpreads, 4f)) yield return h;
                break;
            case "OminousWind":
                var vSlot = SbExSlot(viewer);
                if (vSlot >= 0 && (ex6OminousMask & (1UL << vSlot)) != 0)
                {
                    var party = SbExLivingParty().ToArray();
                    for (var i = 0; i < party.Length; ++i)
                    {
                        var p = party[i];
                        if (p.Slot == vSlot) continue;
                        if ((ex6OminousMask & (1UL << p.Slot)) != 0 && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 6f))
                        {
                            yield return new("GTFO from other bubble!");
                            break;
                        }
                    }
                }
                break;
            case "HighestStakes":
                foreach (var h in SbExTowerHints(viewer, ex6Towers)) yield return h;
                break;
        }
    }

    private IEnumerable<BozjaHint> Ex6BaitHints(BozjaActor viewer, List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> baits, float radius)
    {
        foreach (var b in baits)
            if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer)
                && SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, radius)))
            {
                yield return new("Bait away from raid!");
                break;
            }
        foreach (var b in baits)
            if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer)
                && SbExInCircle(viewer.Actor.Position, b.Target.Actor.Position, radius))
            {
                yield return new("GTFO from baited aoe!");
                break;
            }
    }

    private IEnumerable<string> Ex6GlobalHints(BozjaRule rule)
    {
        if (rule.Component == "VoiceOfThunder"
            && Actors.Values.Any(a => !a.Destroyed && a.Actor.Oid == 0x20F6 && !a.Actor.Dead))
            yield return "Soak the orbs!";
    }

    private IEnumerable<BozjaZone> Ex6Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HeavenlyStrike":
                foreach (var z in Ex6BaitNavigation(viewer, rule, ex6HeavenlyBaits, 3f)) yield return z;
                break;
            case "GaleForce":
                foreach (var z in Ex6BaitNavigation(viewer, rule, ex6GaleForceBaits, 6f)) yield return z;
                break;
            case "SteelClaw":
                foreach (var z in SbExCleaveNavigation(viewer, rule, 0x20F4, 17.75f, 60f * MathConstants.DegToRad)) yield return z;
                break;
            case "WhiteHerald":
                foreach (var z in SbExSpreadNavigation(viewer, rule, ex6WhiteHeralds, 15f)) yield return z;
                break;
            case "AratamaPuddleBait":
                foreach (var z in SbExSpreadNavigation(viewer, rule, ex6AratamaSpreads, 4f)) yield return z;
                break;
            case "UnrelentingAnguish":
                var orbs = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x20F5 && !a.Actor.Dead).OrderBy(a => a.BirthOrder).ToArray();
                if (orbs.Length > 0)
                {
                    foreach (var s in orbs)
                    {
                        var pos = s.Actor.Position with { Y = 0f };
                        yield return new($"ex6/ang/{s.BirthOrder}/1", rule.Component, Now.AddSeconds(1.1d), new BozjaCapsuleTemplate(2f, 1f), pos, s.Actor.Rotation);
                        yield return new($"ex6/ang/{s.BirthOrder}/2", rule.Component, Now.AddSeconds(3d), new BozjaCapsuleTemplate(2f, 2f), pos, s.Actor.Rotation);
                        yield return new($"ex6/ang/{s.BirthOrder}/3", rule.Component, Now.AddSeconds(10d), new BozjaCapsuleTemplate(2f, 4f), pos, s.Actor.Rotation);
                        yield return new($"ex6/ang/{s.BirthOrder}/4", rule.Component, DateTime.MaxValue, new BozjaCapsuleTemplate(2f, 6f), pos, s.Actor.Rotation);
                        yield return new($"ex6/ang/{s.BirthOrder}/obs", rule.Component, default, new CircleTemplate(2f), pos, 0f, Obstacle: true);
                    }
                }
                break;
            case "AratamaPuddleVoidzone":
                foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1E8EA9 && a.Actor.EventState != 7).OrderBy(a => a.BirthOrder))
                    yield return new($"ex6/puddle/{a.BirthOrder}", rule.Component, default, new CircleTemplate(4f), a.Actor.Position with { Y = 0f }, 0f, Obstacle: true);
                break;
            case "VacuumClaw":
                foreach (var a in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EA957 && !a.Actor.Dead).OrderBy(a => a.BirthOrder))
                    yield return new($"ex6/vacuum/{a.BirthOrder}", rule.Component, default, new CircleTemplate(12f), a.Actor.Position with { Y = 0f }, 0f, Obstacle: true);
                break;
            case "VoiceOfThunder":
                var vOrbs = Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x20F6 && !a.Actor.Dead).OrderBy(a => a.BirthOrder).ToArray();
                if (vOrbs.Length > 0)
                {
                    var rects = vOrbs.Select(o =>
                    {
                        var (s, c) = MathF.SinCos(o.Actor.Rotation);
                        var origin = (o.Actor.Position with { Y = 0f }) + new Vector3(0.5f * s, 0f, 0.5f * c);
                        return (ISbExDistanceTemplate)new SbExInvertedRectSdfTemplate(origin, 0f, 1f, 0.5f, 0.5f, 0.5f);
                    }).ToArray();
                    yield return new("ex6/voice/soak", rule.Component, DateTime.MaxValue,
                        new SbExIntersectionSdfTemplate(rects), vOrbs[0].Actor.Position with { Y = 0f }, 0f);
                }
                break;
            case "HighestStakes":
                foreach (var z in SbExTowerNavigation(viewer, rule, ex6Towers, "ex6/stakes")) yield return z;
                break;
            case "IntermissionOrbAratama":
                foreach (var o in ex6IntermissionOrbs)
                    yield return new($"ex6/iorb/{o.Cast.Generation}", rule.Component, o.Cast.Activation, o.Cast.Shape, o.Cast.Origin, o.Cast.Rotation);
                break;
            case "HundredfoldHavoc":
                foreach (var aoe in Ex6Visible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"ex6/exa/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
        }
    }

    private IEnumerable<BozjaZone> Ex6BaitNavigation(BozjaActor viewer, BozjaRule rule,
        List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> baits, float radius)
    {
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0) yield break;
        foreach (var b in active)
        {
            if (!ReferenceEquals(b.Target, viewer))
                yield return new($"ex6/{rule.Component}/{b.Target.BirthOrder}", rule.Component, b.Activation,
                    new CircleTemplate(radius), b.Target.Actor.Position with { Y = 0f }, 0f);
            else if (!ReferenceEquals(b.Source, b.Target))
                foreach (var (_, other) in SbExLivingParty(true))
                    if (!ReferenceEquals(other, viewer))
                        yield return new($"ex6/{rule.Component}/own/{other.BirthOrder}", rule.Component, b.Activation,
                            new CircleTemplate(radius), other.Actor.Position with { Y = 0f }, 0f);
        }
    }

    private IEnumerable<BozjaDamage> Ex6Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HeavenlyStrike":
                foreach (var d in Ex6BaitDamage(ex6HeavenlyBaits)) yield return d;
                break;
            case "GaleForce":
                foreach (var d in Ex6BaitDamage(ex6GaleForceBaits)) yield return d;
                break;
            case "WhiteHerald":
                foreach (var d in SbExSpreadDamage(ex6WhiteHeralds)) yield return d;
                break;
            case "AratamaPuddleBait":
                foreach (var d in SbExSpreadDamage(ex6AratamaSpreads)) yield return d;
                break;
            case "HighestStakes":
                foreach (var d in SbExTowerDamage(ex6Towers)) yield return d;
                break;
        }
    }

    private IEnumerable<BozjaDamage> Ex6BaitDamage(List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> baits)
    {
        if (baits.Count == 0) yield break;
        ulong mask = 0;
        foreach (var b in baits)
            if (!b.Source.Actor.Dead && SbExSlot(b.Target) is >= 0 and var slot)
                mask |= 1UL << slot;
        if (mask != 0)
            yield return new(mask, baits[0].Activation, "Raidwide");
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject)> Ex6DrawEnemies()
    {
        if (Primary != null) yield return (Primary, false);
        if (ex6Hakutei != null) yield return (ex6Hakutei, false);
    }

    private IEnumerable<BozjaActor> Ex6ImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "OminousWind" && SbExSlot(viewer) is >= 0 and var vs && (ex6OminousMask & (1UL << vs)) != 0)
        {
            foreach (var (slot, p) in SbExLivingParty())
                if (!ReferenceEquals(p, viewer) && (ex6OminousMask & (1UL << slot)) != 0)
                    yield return p;
        }
        else if (rule.Component is "HeavenlyStrike" or "GaleForce")
        {
            var list = rule.Component == "HeavenlyStrike" ? ex6HeavenlyBaits : ex6GaleForceBaits;
            foreach (var b in list)
                if (!b.Source.Actor.Dead && !ReferenceEquals(b.Target, viewer))
                    yield return b.Target;
        }
        else if (rule.Component is "WhiteHerald" or "AratamaPuddleBait")
        {
            var list = rule.Component == "WhiteHerald" ? ex6WhiteHeralds : ex6AratamaSpreads;
            foreach (var s in list)
                if (!ReferenceEquals(s.Target, viewer))
                    yield return s.Target;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> Ex6ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "HeavenlyStrike":
                foreach (var b in ex6HeavenlyBaits)
                    if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                        yield return (SbExMakeCast(rule, b.Source, new CircleTemplate(3f), b.Target.Actor.Position, 0f, b.Activation), false);
                break;
            case "GaleForce":
                foreach (var b in ex6GaleForceBaits)
                    if (!b.Source.Actor.Dead && ReferenceEquals(b.Target, viewer))
                        yield return (SbExMakeCast(rule, b.Source, new CircleTemplate(6f), b.Target.Actor.Position, 0f, b.Activation), false);
                break;
            case "SteelClaw":
                foreach (var (origin, _, angle) in SbExCleaveOrigins(0x20F4))
                    yield return (SbExMakeCast(rule, origin, new FanTemplate(17.75f, 120f * MathConstants.DegToRad), SbExQuantized(origin.Actor.Position), angle, default), false);
                break;
            case "WhiteHerald":
                if (ex6WhiteHeralds.Any(s => ReferenceEquals(s.Target, viewer)))
                    yield return (SbExMakeCast(rule, viewer, new CircleTemplate(15f), viewer.Actor.Position, 0f, default), false);
                break;
            case "AratamaPuddleBait":
                if (ex6AratamaSpreads.Any(s => ReferenceEquals(s.Target, viewer)))
                    yield return (SbExMakeCast(rule, viewer, new CircleTemplate(4f), viewer.Actor.Position, 0f, default), false);
                break;
            case "OminousWind":
                if (SbExSlot(viewer) is >= 0 and var vSlot && (ex6OminousMask & (1UL << vSlot)) != 0)
                    foreach (var (slot, p) in SbExLivingParty())
                        if (!ReferenceEquals(p, viewer) && (ex6OminousMask & (1UL << slot)) != 0)
                            yield return (SbExMakeCast(rule, p, new CircleTemplate(6f), p.Actor.Position, 0f, default), false);
                break;
            case "VoiceOfThunder":
                foreach (var o in Actors.Values.OrderBy(a => a.BirthOrder))
                    if (!o.Destroyed && o.Actor.Oid == 0x20F6 && !o.Actor.Dead)
                        yield return (SbExMakeCast(rule, o, new CircleTemplate(2f), o.Actor.Position, 0f, default), true);
                break;
            case "HighestStakes":
                var mySlot = SbExSlot(viewer);
                foreach (var t in ex6Towers)
                {
                    var isForbidden = mySlot >= 0 && (t.ForbiddenMask & (1UL << mySlot)) != 0;
                    var count = SbExLivingParty(true).Count(p => (t.ForbiddenMask & (1UL << p.Slot)) == 0 && SbExInCircle(p.Actor.Actor.Position, t.Position, t.Radius));
                    var safe = !isForbidden && count >= t.MinSoakers && count <= t.MaxSoakers;
                    yield return (SbExMakeCast(rule, Primary!, new CircleTemplate(t.Radius), t.Position, 0f, t.Activation), safe);
                }
                break;
        }
    }
}
