using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsAlexanderA32 => Definition == AlexanderA32Catalog.Definition;
    internal bool HasAlexanderA32Drawing => IsAlexanderA32 && !Completed && Primary != null;

    private static readonly GeometryTemplate AlexanderConeShape = new FanTemplate(45f, 90f * (MathF.PI / 180f));
    private static readonly GeometryTemplate AlexanderCircle10 = new CircleTemplate(10f);
    private static readonly GeometryTemplate AlexanderMidDonut = new DonutTemplate(10f, 23f);
    private static readonly GeometryTemplate AlexanderFarDonut = new DonutTemplate(23f, 36f);
    private static readonly GeometryTemplate AlexanderCircle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate AlexanderTileRect = new RectangleTemplate(10f, 10f);
    private static readonly GeometryTemplate AlexanderElectrifyCircle = new CircleTemplate(18f);
    private static readonly GeometryTemplate AlexanderBoltRect = RayRectangleTemplate.Symmetric(6f, 60f);

    private sealed class AlexanderConeSeq(Vector3 origin, float rotation, float increment, DateTime nextActivation, int remaining)
    {
        public readonly Vector3 Origin = origin;
        public float Rotation = rotation;
        public readonly float Increment = increment;
        public DateTime NextActivation = nextActivation;
        public int Remaining = remaining;
    }

    private readonly List<AlexanderConeSeq> alexanderConeSeqs = [];
    private readonly List<BozjaAoe> alexanderCones = [];
    private int alexanderConeVersion;
    private int alexanderConeLastVersion = -1;
    private int alexanderConeLastCount = -1;

    private readonly List<BozjaCast> alexanderCircles = [];
    private readonly List<BozjaCast> alexanderSacraments = [];
    private readonly List<BozjaCast> alexanderMegaStacks = [];
    private readonly HashSet<ulong> alexanderInvincible = [];
    private readonly List<BozjaCast> alexanderElectrify = [];
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation, long Generation)> alexanderBolts = [];

    private BozjaRule AlexanderRule(string name) => Definition.Rules.Single(r => r.Component == name);

    private static float AlexanderExtraCastTime(uint actionId) => actionId switch
    {
        50142 or 50148 or 50154 => 1f,
        50144 or 50145 => .7f,
        50157 => .5f,
        _ => 0f,
    };

    private void ClearAlexanderA32()
    {
        alexanderConeSeqs.Clear();
        alexanderCones.Clear();
        alexanderConeVersion = 0;
        alexanderConeLastVersion = alexanderConeLastCount = -1;
        alexanderCircles.Clear();
        alexanderSacraments.Clear();
        alexanderMegaStacks.Clear();
        alexanderInvincible.Clear();
        alexanderElectrify.Clear();
        alexanderBolts.Clear();
    }

    private void AlexanderIcon(BozjaActor actor, uint icon)
    {
        if (!IsAlexanderA32 || !Active)
            return;
        if (icon is >= 691 and <= 698)
        {
            var incDeg = icon is 695 or 696 or 697 or 698 ? 20f : -20f;
            var startDeg = icon switch
            {
                691 or 695 => 180f,
                692 or 696 => 0f,
                693 or 697 => 90f,
                _ => -90f,
            };
            alexanderConeSeqs.Add(new(actor.Actor.Position, startDeg * (MathF.PI / 180f), incDeg * (MathF.PI / 180f),
                Now.AddSeconds(13.3f), 18));
            return;
        }
        if (icon == 590)
        {
            alexanderMegaStacks.Add(new(++serial, AlexanderRule("MegaHoly"), actor, actor.Actor.Position, 0f, Now.AddSeconds(7d))
            {
                Target = actor,
                ShapeOverride = AlexanderCircle6,
            });
            return;
        }
        if (icon == 471 && Primary != null)
            alexanderBolts.Add((Primary, actor, Now.AddSeconds(5.1d), ++serial));
    }

    private void AlexanderMap(byte index, uint state)
    {
        if (!IsAlexanderA32 || !Active || index is < 0x14 or > 0x2C || state != 0x00020001u)
            return;
        var ix = index - 0x14;
        var row = ix % 5;
        var col = ix / 5;
        var origin = new Vector3(Center.X - 20f + 10f * col, 0f, Center.Z - 20f + 10f * row);
        alexanderSacraments.Add(new(++serial, AlexanderRule("RadiantSacrament"), Primary!, origin, 0f, Now.AddSeconds(8.1d))
        {
            ShapeOverride = AlexanderTileRect,
        });
    }

    private void AlexanderTether(BozjaActor source, (uint Id, ulong Target) tether)
    {
        if (!IsAlexanderA32 || !Active || tether.Id != 428)
            return;
        alexanderElectrify.Add(new(++serial, AlexanderRule("Electrify"), source, source.Actor.Position, 0f, Now.AddSeconds(9d))
        {
            ShapeOverride = AlexanderElectrifyCircle,
        });
    }

    private void AlexanderStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsAlexanderA32 || !Active || status.Id != 5377)
            return;
        if (gain) alexanderInvincible.Add(actor.Actor.Id);
        else alexanderInvincible.Remove(actor.Actor.Id);
    }

    private bool StartAlexanderA32(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAlexanderA32)
            return false;
        var spell = actor.Cast!;
        var aid = spell.ActionId;
        if (rule.Component == "DivineArrowCircles")
        {
            GeometryTemplate? shape = aid switch
            {
                50134 or 50131 => AlexanderCircle10,
                50135 or 50132 => AlexanderMidDonut,
                50136 or 50133 => AlexanderFarDonut,
                _ => null,
            };
            if (shape == null)
                return false;
            alexanderCircles.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? actor.Actor.Rotation, Activation(actor))
            {
                Action = aid,
                ShapeOverride = shape,
            });
            alexanderCircles.Sort((a, b) => a.Activation.CompareTo(b.Activation));
            return true;
        }
        return false;
    }

    private bool FinishAlexanderA32(BozjaActor actor, BozjaRule rule)
    {
        if (!IsAlexanderA32 || rule.Component != "DivineArrowCircles")
            return false;
        var idx = alexanderCircles.FindIndex(c => c.Source.Actor.Id == actor.Actor.Id);
        if (idx >= 0)
            alexanderCircles.RemoveAt(idx);
        return true;
    }

    private void AlexanderEffect(uint action, ulong target)
    {
        if (!IsAlexanderA32 || !Active)
            return;
        switch (action)
        {
            case 50130 or 50478:
                ++alexanderConeVersion;
                if (alexanderConeSeqs.Count > 0)
                {
                    var s = alexanderConeSeqs[0];
                    if (--s.Remaining <= 0)
                        alexanderConeSeqs.RemoveAt(0);
                    else
                    {
                        s.Rotation += s.Increment;
                        s.NextActivation = Now.AddSeconds(.67f);
                    }
                }
                break;
            case 50141:
                if (alexanderSacraments.Count > 0)
                    alexanderSacraments.RemoveAt(0);
                break;
            case 50158 or 50159:
            {
                var idx = alexanderMegaStacks.FindIndex(s => s.Target!.Actor.Id == target);
                if (idx >= 0)
                    alexanderMegaStacks.RemoveAt(idx);
                else
                    alexanderMegaStacks.Clear();
                break;
            }
            case 50156:
                if (alexanderElectrify.Count > 0)
                    alexanderElectrify.RemoveAt(0);
                break;
            case 50849:
                alexanderBolts.RemoveAll(b => b.Target.Actor.Id == target);
                break;
        }
    }

    private void UpdateAlexanderA32()
    {
        if (!IsAlexanderA32)
            return;
        if (alexanderConeLastCount == alexanderConeSeqs.Count && alexanderConeLastVersion == alexanderConeVersion)
            return;
        alexanderConeLastCount = alexanderConeSeqs.Count;
        alexanderConeLastVersion = alexanderConeVersion;
        alexanderCones.Clear();
        if (alexanderConeSeqs.Count == 0)
            return;
        var rule = AlexanderRule("DivineArrowCone");
        foreach (var s in alexanderConeSeqs)
        {
            var remaining = s.Remaining;
            var num = Math.Min(remaining, 8);
            var rot = s.Rotation;
            var nextAct = s.NextActivation;
            var time = nextAct > Now ? nextAct : Now;
            for (var i = 1; i < num; ++i)
            {
                rot += s.Increment;
                time = time.AddSeconds(.67f);
                alexanderCones.Add(new(new(++serial, rule, Primary!, s.Origin, rot, time)
                {
                    ShapeOverride = AlexanderConeShape,
                }, false));
            }
            if (remaining != 0)
                alexanderCones.Add(new(new(++serial, rule, Primary!, s.Origin, s.Rotation, nextAct)
                {
                    ShapeOverride = AlexanderConeShape,
                }, remaining > 1));
        }
    }

    private IEnumerable<BozjaAoe> AlexanderVisible(BozjaRule rule)
    {
        if (!IsAlexanderA32)
            yield break;
        switch (rule.Component)
        {
            case "DivineArrowCone":
                foreach (var aoe in alexanderCones)
                    yield return aoe;
                break;
            case "DivineArrowCircles":
                if (alexanderCircles.Count > 0)
                    yield return new(alexanderCircles[0], false, true);
                break;
            case "RadiantSacrament":
                for (var i = 0; i < alexanderSacraments.Count && i < 15; ++i)
                    yield return new(alexanderSacraments[i], false, true);
                break;
            case "Electrify":
                for (var i = 0; i < alexanderElectrify.Count && i < 2; ++i)
                    yield return new(alexanderElectrify[i], false, true);
                break;
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Outline)> AlexanderBoltViews(BozjaRule rule)
    {
        if (!IsAlexanderA32 || !Active || rule.Component != "DivineBolt")
            yield break;
        foreach (var (source, target, activation, generation) in alexanderBolts)
        {
            if (source.Actor.Dead)
                continue;
            var pos = source.Actor.Position;
            var dir = target.Actor.Position - pos;
            var rot = MathF.Atan2(dir.X, dir.Z);
            yield return (new(generation, rule, source, pos, rot, activation)
            {
                Target = target,
                ShapeOverride = AlexanderBoltRect,
            }, true);
        }
    }

    private int? AlexanderTargetPriority(ReplayActorState actor)
        => alexanderInvincible.Contains(actor.Id) ? -2 : null;

    private IEnumerable<BozjaHint> AlexanderHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAlexanderA32)
            yield break;
        switch (rule.Component)
        {
            case "MegaHoly":
            {
                var stacks = alexanderMegaStacks.Take(3).ToArray();
                foreach (var h in UniformStackHints(viewer, stacks, 6f))
                    yield return h;
                break;
            }
            case "PerfectDefense":
                if (alexanderInvincible.Contains(viewer.Actor.TargetId))
                    yield return new("Attacking invincible target!");
                break;
            case "DivineBolt":
            {
                var views = AlexanderBoltViews(rule).Select(v => v.Cast).ToArray();
                if (views.Any(b => ReferenceEquals(b.Target, viewer) && Members().Any(m => !ReferenceEquals(m, viewer) && b.Contains(m.Actor.Position))))
                    yield return new("Bait away from raid!");
                if (views.Any(b => !ReferenceEquals(b.Target, viewer) && b.Contains(viewer.Actor.Position)))
                    yield return new("GTFO from baited aoe!");
                break;
            }
        }
    }

    private IEnumerable<BozjaZone> AlexanderNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsAlexanderA32)
            yield break;
        switch (rule.Component)
        {
            case "DivineArrowCone":
                foreach (var aoe in alexanderCones)
                    yield return new($"alexander/cone/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                        aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "DivineArrowCircles":
                if (alexanderCircles.Count > 0)
                    yield return new($"alexander/circle/{alexanderCircles[0].Generation}", rule.Component,
                        alexanderCircles[0].Activation, alexanderCircles[0].Shape, alexanderCircles[0].Origin, alexanderCircles[0].Rotation);
                break;
            case "RadiantSacrament":
                for (var i = 0; i < alexanderSacraments.Count && i < 15; ++i)
                    yield return new($"alexander/sacrament/{alexanderSacraments[i].Generation}", rule.Component,
                        alexanderSacraments[i].Activation, alexanderSacraments[i].Shape, alexanderSacraments[i].Origin, 0f);
                break;
            case "MegaHoly":
            {
                var stacks = alexanderMegaStacks.Take(3).ToArray();
                foreach (var z in UniformStackNavigation(viewer, "alexander/megaholy", rule, stacks, 6f))
                    yield return z;
                break;
            }
            case "Electrify":
                for (var i = 0; i < alexanderElectrify.Count && i < 2; ++i)
                    yield return new($"alexander/electrify/{alexanderElectrify[i].Generation}", rule.Component,
                        alexanderElectrify[i].Activation, alexanderElectrify[i].Shape, alexanderElectrify[i].Origin, 0f);
                break;
            case "DivineBolt":
                foreach (var (cast, _) in AlexanderBoltViews(rule))
                {
                    if (!ReferenceEquals(cast.Target, viewer))
                        yield return new($"alexander/bolt/{cast.Generation}", rule.Component, cast.Activation,
                            cast.Shape, cast.Origin, cast.Rotation);
                    else
                    {
                        foreach (var m in Members())
                        {
                            if (ReferenceEquals(m, viewer) || ReferenceEquals(cast.Source, cast.Target))
                                continue;
                            var dir = m.Actor.Position - cast.Origin;
                            var halfAngle = MathF.Asin(3f / MathF.Sqrt(dir.X * dir.X + dir.Z * dir.Z));
                            yield return new($"alexander/bolt/own/{cast.Generation}/{m.BirthOrder}", rule.Component,
                                cast.Activation, new FanTemplate(100f, 2f * halfAngle), cast.Origin, MathF.Atan2(dir.X, dir.Z));
                        }
                    }
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> AlexanderDamage(BozjaRule rule)
    {
        if (!IsAlexanderA32 || rule.Component != "DivineBolt" || alexanderBolts.Count == 0)
            yield break;
        ulong mask = 0;
        DateTime activation = alexanderBolts[0].Activation;
        foreach (var (cast, _) in AlexanderBoltViews(rule))
            if (Party.FirstOrDefault(p => p.EntityId == cast.Target!.Actor.Id)?.Slot is >= 0 and < 64 and var slot)
                mask |= 1UL << slot;
        if (mask != 0)
            yield return new(mask, activation, "Tankbuster");
    }
}
