using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsSugarNormal => Definition == SugarNormalCatalog.Definition;
    internal bool HasSugarDrawing => IsSugarNormal && !Completed && Primary != null;

    private bool sugarRiverActive;
    private bool sugarRiverRisky = true;
    private bool sugarRiverInverted;
    private BozjaCast? sugarRiverAoe;

    private readonly List<BozjaCast> sugarStyleAoes = [];
    private bool sugarThrowUpTarget;

    private readonly List<BozjaCast> sugarWarmBombs = [];
    private readonly List<BozjaCast> sugarCoolBombs = [];

    private int sugarPuddingCasts;
    private bool sugarPuddingFirst = true;

    private BozjaCast? sugarQuicksandAoe;

    private BozjaCast? sugarCloudAoe;
    private Vector3 sugarCloudLastPos;
    private bool sugarCloudActive;
    private DateTime sugarCloudNextActivation;
    private int sugarCloudCasts;

    private float sugarRadius = 20f;

    private BozjaRule SugarRule(string component) => Definition.Rules.Single(r => r.Component == component);

    private void ClearSugarNormal()
    {
        sugarRiverActive = false;
        sugarRiverRisky = true;
        sugarRiverInverted = false;
        sugarRiverAoe = null;
        sugarStyleAoes.Clear();
        sugarThrowUpTarget = false;
        sugarWarmBombs.Clear();
        sugarCoolBombs.Clear();
        sugarPuddingCasts = 0;
        sugarPuddingFirst = true;
        sugarQuicksandAoe = null;
        sugarCloudAoe = null;
        sugarCloudLastPos = default;
        sugarCloudActive = false;
        sugarCloudNextActivation = default;
        sugarCloudCasts = 0;
        sugarRadius = 20f;
    }

    private void SugarCreated(BozjaActor actor)
    {
        if (!IsSugarNormal || !Active || actor.Actor.Oid != 0x479E) return;
        sugarCloudActive = true;
        sugarCloudAoe = new(++serial, SugarRule("Highlightning"), actor,
            DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), 0, Now.AddSeconds(6.5d))
        {
            ShapeOverride = new CircleTemplate(21f),
        };
    }

    private bool StartSugarNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsSugarNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "ArenaChanges" when sugarRiverAoe == null && Primary != null:
                var isFire = spell.ActionId == 42588;
                sugarRiverInverted = isFire;
                sugarRiverRisky = !isFire;
                sugarRiverAoe = new(++serial, rule, Primary, Center, 0, Activation(actor, 4.2d))
                {
                    ShapeOverride = new SugarRiverTemplate(Center, isFire),
                };
                break;
            case "WarmBomb" or "CoolBomb":
                if (Actors.GetValueOrDefault(spell.TargetId) is { } target)
                {
                    var list = rule.Component == "WarmBomb" ? sugarWarmBombs : sugarCoolBombs;
                    list.Add(new(++serial, rule, actor, default, 0, Activation(actor))
                    {
                        Target = target,
                        ShapeOverride = new CircleTemplate(4f),
                    });
                }
                break;
        }
        return true;
    }

    private bool FinishSugarNormal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsSugarNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        switch (rule.Component)
        {
            case "ArenaChanges" when spell.ActionId is 42588 or 42590:
                sugarRiverAoe = null;
                sugarRiverInverted = false;
                sugarRiverRisky = true;
                break;
            case "SingleDoubleStyle" when sugarStyleAoes.Count != 0 && spell.ActionId is 42581 or 42583 or 42585:
                sugarStyleAoes.Clear();
                sugarThrowUpTarget = false;
                break;
            case "WarmBomb" or "CoolBomb":
                var list = rule.Component == "WarmBomb" ? sugarWarmBombs : sugarCoolBombs;
                var idx = list.FindIndex(b => b.Source.Actor.Id == actor.Actor.Id);
                if (idx >= 0) list.RemoveAt(idx);
                break;
            case "Highlightning" when spell.ActionId == 42599:
                sugarCloudAoe = null;
                if (++sugarCloudCasts == 3)
                {
                    sugarCloudActive = false;
                    sugarCloudLastPos = default;
                    sugarCloudCasts = 0;
                    return true;
                }
                sugarCloudNextActivation = Now.AddSeconds(10d);
                sugarCloudLastPos = actor.Actor.Position;
                break;
        }
        return true;
    }

    private void SugarMap(byte index, uint state)
    {
        if (!IsSugarNormal || !Active || Primary == null) return;
        if (index == 0x04)
        {
            switch (state)
            {
                case 0x00020001u:
                    sugarRiverActive = true;
                    break;
                case 0x00800040u:
                    sugarRiverInverted = false;
                    sugarRiverRisky = true;
                    sugarRiverAoe = new(++serial, SugarRule("ArenaChanges"), Primary, Center, 0, Now.AddSeconds(7d))
                    {
                        ShapeOverride = new SugarRiverTemplate(Center, false),
                    };
                    break;
                case 0x00200010u:
                    Arena = SugarNormalArena.River;
                    Center = SugarNormalArena.RiverCenter;
                    sugarRadius = SugarNormalArena.RiverRadius;
                    sugarRiverActive = false;
                    sugarRiverAoe = null;
                    sugarRiverInverted = false;
                    break;
                case 0x08000004u:
                    Arena = SugarNormalArena.Default;
                    Center = SugarNormalArena.DefaultCenter;
                    sugarRadius = 20f;
                    break;
            }
        }
        else if (index is >= 0x1F and <= 0x23)
        {
            if (state == 0x00020001u)
            {
                Vector3 pos = index switch
                {
                    0x1F => Center,
                    0x20 => new(100f, 0, 80f),
                    0x21 => new(100f, 0, 120f),
                    0x22 => new(120f, 0, 100f),
                    0x23 => new(80f, 0, 100f),
                    _ => default,
                };
                if (pos != default)
                    sugarQuicksandAoe = new(++serial, SugarRule("Quicksand"), Primary, pos, 0, Now.AddSeconds(6d))
                    {
                        ShapeOverride = new CircleTemplate(23f),
                    };
            }
            else if (state == 0x00080004u)
                sugarQuicksandAoe = null;
        }
    }

    private void SugarTether(BozjaActor source, uint tetherId)
    {
        if (!IsSugarNormal || !Active) return;
        var rule = SugarRule("SingleDoubleStyle");
        void AddCircle(Vector3 pos, double time) => sugarStyleAoes.Add(new(++serial, rule, source,
            DungeonEncounter.QuantizedDungeonPosition(pos), 0, Now.AddSeconds(time))
        {
            ShapeOverride = new CircleTemplate(15f),
        });
        void AddSweetShot(double time)
        {
            var srcP = source.Actor.Position;
            var dirAngle = sugarThrowUpTarget ? MathF.Atan2(Center.X - srcP.X, Center.Z - srcP.Z) : source.Actor.Rotation;
            var (sin, cos) = Math.SinCos(dirAngle);
            var endQ = DungeonEncounter.QuantizedDungeonPosition(srcP + 60f * new Vector3((float)sin, 0, (float)cos));
            var dirVec = endQ - srcP;
            var len = MathF.Sqrt(dirVec.X * dirVec.X + dirVec.Z * dirVec.Z);
            sugarStyleAoes.Add(new(++serial, rule, source, DungeonEncounter.QuantizedDungeonPosition(srcP),
                MathF.Atan2(dirVec.X, dirVec.Z), Now.AddSeconds(time))
            {
                ShapeOverride = RayRectangleTemplate.Symmetric(7f, len),
            });
        }
        Vector3 HeavenOffset()
        {
            var (sin, cos) = Math.SinCos(source.Actor.Rotation);
            return source.Actor.Position + 16f * new Vector3((float)sin, 0, (float)cos);
        }

        switch (tetherId)
        {
            case 324:
                switch (source.Actor.Oid)
                {
                    case 0x479A: AddCircle(source.Actor.Position, 8.7d); break;
                    case 0x479B: AddCircle(HeavenOffset(), 8.7d); break;
                    case 0x479D: AddSweetShot(sugarThrowUpTarget ? 11.7d : 10.7d); break;
                    case 0x479C: sugarThrowUpTarget = true; break;
                }
                break;
            case 319:
                switch (source.Actor.Oid)
                {
                    case 0x479A: AddCircle(source.Actor.Position, 9.6d); break;
                    case 0x479B: AddCircle(HeavenOffset(), 9.6d); break;
                    case 0x479C:
                        sugarThrowUpTarget = true;
                        for (var i = 0; i < sugarStyleAoes.Count; ++i)
                        {
                            var aoe = sugarStyleAoes[i];
                            var srcP = aoe.Origin;
                            var dirAngle = MathF.Atan2(Center.X - srcP.X, Center.Z - srcP.Z);
                            var (sin, cos) = Math.SinCos(dirAngle);
                            var endQ = DungeonEncounter.QuantizedDungeonPosition(srcP + 60f * new Vector3((float)sin, 0, (float)cos));
                            var dirVec = endQ - srcP;
                            var len = MathF.Sqrt(dirVec.X * dirVec.X + dirVec.Z * dirVec.Z);
                            sugarStyleAoes[i] = aoe with
                            {
                                ShapeOverride = RayRectangleTemplate.Symmetric(7f, len),
                                Rotation = MathF.Atan2(dirVec.X, dirVec.Z),
                            };
                        }
                        break;
                }
                break;
            case 320:
                switch (source.Actor.Oid)
                {
                    case 0x479D: AddSweetShot(sugarThrowUpTarget ? 10.7d : 9.6d); break;
                    case 0x479A: AddCircle(source.Actor.Position, 9.6d); break;
                }
                break;
        }
    }

    private void SugarIcon(BozjaActor actor, uint icon)
    {
        if (!IsSugarNormal || !Active || icon != 305) return;
        Casts.Add(new(++serial, SugarRule("PuddingParty"), actor, actor.Actor.Position, 0, Now.AddSeconds(5.1d))
        {
            Target = actor,
        });
    }

    private void SugarEffect(uint action)
    {
        if (!IsSugarNormal || !Active || action != 42606) return;
        ++sugarPuddingCasts;
        if (sugarPuddingFirst && sugarPuddingCasts == 5 || sugarPuddingCasts == 6)
        {
            Casts.RemoveAll(c => c.Rule.Component == "PuddingParty");
            sugarPuddingCasts = 0;
            sugarPuddingFirst = false;
        }
    }

    private void UpdateSugarNormal()
    {
        if (!IsSugarNormal) return;
        if (!sugarCloudActive || sugarCloudAoe != null) return;
        var tempest = Actors.Values.Where(a => a.Actor.Oid == 0x479E && !a.Destroyed).OrderBy(a => a.BirthOrder).FirstOrDefault();
        if (tempest == null) return;
        var dx = tempest.Actor.Position.X - sugarCloudLastPos.X;
        var dz = tempest.Actor.Position.Z - sugarCloudLastPos.Z;
        var angle = (int)(MathF.Atan2(dx, dz) * (180f / MathF.PI));
        if (angle == 0) return;
        Vector3 next = angle switch
        {
            -149 or -150 or -90 => new(87f, 0, 92f),
            90 or 146 or 147 => new(115f, 0, 92f),
            >= -35 and <= -32 or 28 or 29 => new(100f, 0, 115f),
            _ => default,
        };
        if (next != default)
            sugarCloudAoe = new(++serial, SugarRule("Highlightning"), tempest,
                DungeonEncounter.QuantizedDungeonPosition(next), 0, sugarCloudNextActivation)
            {
                ShapeOverride = new CircleTemplate(21f),
            };
    }

    internal bool SugarWantJump(BozjaActor viewer)
        => IsSugarNormal && Active && sugarRiverActive
            && SugarNormalArena.IntersectJumpEdge(viewer.Actor.Position, viewer.PrevPosition);

    private IEnumerable<BozjaAoe> SugarVisible(BozjaRule rule)
    {
        if (!IsSugarNormal) yield break;
        if (rule.Component == "ArenaChanges" && sugarRiverAoe is { } river)
            yield return new(river, false, true, SafeColor: sugarRiverInverted);
        if (rule.Component == "SingleDoubleStyle")
            foreach (var cast in sugarStyleAoes)
                yield return new(cast, false, true);
        if (rule.Component == "Quicksand" && sugarQuicksandAoe is { } quicksand)
            yield return new(quicksand, false, true);
        if (rule.Component == "Highlightning" && sugarCloudAoe is { } cloud)
            yield return new(cloud, false, true);
    }

    internal IEnumerable<(BozjaCast Cast, bool Outline)> SugarBaitViews(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsSugarNormal || !Active) yield break;
        var list = rule.Component == "WarmBomb" ? sugarWarmBombs : rule.Component == "CoolBomb" ? sugarCoolBombs : null;
        if (list == null) yield break;
        foreach (var bait in list)
        {
            var isTarget = bait.Target!.Actor.Id == viewer.Actor.Id;
            if (isTarget)
                yield return (bait with { Origin = bait.Target.Actor.Position }, true);
            else if (!bait.Source.Actor.Dead && DistanceSquared(viewer.Actor.Position, bait.Target.Actor.Position) <= 16f)
                yield return (bait with { Origin = bait.Target.Actor.Position }, false);
        }
    }

    private IEnumerable<BozjaHint> SugarHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsSugarNormal) yield break;
        if (rule.Component == "ArenaChanges" && sugarRiverActive && sugarRiverAoe != null)
        {
            var inside = ((SugarRiverTemplate)sugarRiverAoe.Shape).ContainsPoint(viewer.Actor.Position.X, viewer.Actor.Position.Z);
            if (!sugarRiverRisky)
                yield return new("Be inside river!", !inside);
            else if (inside)
                yield return new("GTFO from river!");
        }
        if (rule.Component is "WarmBomb" or "CoolBomb")
        {
            var list = rule.Component == "WarmBomb" ? sugarWarmBombs : sugarCoolBombs;
            var members = Members();
            if (list.Any(b => b.Target!.Actor.Id == viewer.Actor.Id
                && members.Any(m => !ReferenceEquals(m, viewer) && DistanceSquared(m.Actor.Position, b.Target.Actor.Position) <= 16f)))
                yield return new("Bait away from raid!");
            if (list.Any(b => b.Target!.Actor.Id != viewer.Actor.Id && DistanceSquared(viewer.Actor.Position, b.Target.Actor.Position) <= 16f))
                yield return new("GTFO from baited aoe!");
        }
    }

    private IEnumerable<string> SugarGlobalHints(BozjaRule rule)
    {
        if (IsSugarNormal && rule.Component == "WarmBomb" && sugarWarmBombs.Count != 0)
            yield return "Tankbuster cleave";
    }

    private IEnumerable<BozjaZone> SugarNavigation(BozjaRule rule)
    {
        if (!IsSugarNormal) yield break;
        if (rule.Component == "ArenaChanges" && sugarRiverAoe is { } river)
            yield return new($"sugar/river/{river.Generation}", rule.Component, river.Activation, river.Shape, river.Origin, 0);
        if (rule.Component == "SingleDoubleStyle")
            foreach (var cast in sugarStyleAoes)
                yield return new($"sugar/style/{cast.Generation}", rule.Component, cast.Activation, cast.Shape, cast.Origin, cast.Rotation);
        if (rule.Component == "Quicksand" && sugarQuicksandAoe is { } quicksand)
            yield return new($"sugar/quicksand/{quicksand.Generation}", rule.Component, quicksand.Activation, quicksand.Shape, quicksand.Origin, 0);
        if (rule.Component == "Highlightning" && sugarCloudAoe is { } cloud)
            yield return new($"sugar/cloud/{cloud.Generation}", rule.Component, cloud.Activation, cloud.Shape, cloud.Origin, 0);
        if (rule.Component is "WarmBomb" or "CoolBomb")
        {
            var list = rule.Component == "WarmBomb" ? sugarWarmBombs : sugarCoolBombs;
            var members = Members();
            foreach (var bait in list)
            {
                if (bait.Target is not { } target) continue;
                var viewer = Actors.GetValueOrDefault(UsesManagerParty0 ? Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0 : SourcePlayerId);
                if (viewer == null) continue;
                if (!ReferenceEquals(target, viewer))
                    yield return new($"sugar/bait/{rule.Component}/other/{bait.Generation}", rule.Component, bait.Activation,
                        bait.Shape, target.Actor.Position, 0);
                else if (!ReferenceEquals(bait.Source, viewer))
                    foreach (var member in members.Where(m => !ReferenceEquals(m, viewer)))
                        yield return new($"sugar/bait/{rule.Component}/own/{bait.Generation}/{member.BirthOrder}", rule.Component, bait.Activation,
                            bait.Shape, member.Actor.Position, 0);
            }
        }
    }

    private IEnumerable<BozjaDamage> SugarDamage(BozjaRule rule)
    {
        if (!IsSugarNormal) yield break;
        if (rule.Component is "WarmBomb" or "CoolBomb")
        {
            var list = rule.Component == "WarmBomb" ? sugarWarmBombs : sugarCoolBombs;
            if (list.Count != 0)
            {
                var mask = PartyMask(a => list.Any(b => b.Target?.Actor.Id == a.Actor.Id));
                if (mask != 0)
                    yield return new(mask, list[0].Activation, rule.Component == "WarmBomb" ? "Tankbuster" : "Raidwide");
            }
        }
    }
}
