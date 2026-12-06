using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsRokkonYozakura => Definition.Key == "V21Yozakura";
    internal bool HasYozakuraDrawing => IsRokkonYozakura && Primary != null && !Completed;
    internal SuperiorFlightVoidzone YozakuraMud { get; } = new(33674, 0x1EB907, 5, .7d);
    private readonly List<BozjaCast> yozakuraKnockbacks = [];
    private readonly List<(BozjaCast Cast, ulong Mask)> yozakuraTankbusters = [];
    private readonly List<BozjaAoe> yozakuraSeals = [], yozakuraSeasons = [], yozakuraLanceViews = [];
    private readonly List<uint> yozakuraElements = [];
    private readonly List<(BozjaCast Cast, float Increment, int Remaining)> yozakuraLances = [];
    private BozjaCast? yozakuraWhirl, yozakuraBorder;
    private int yozakuraWhirlCount, yozakuraLanceCount, yozakuraLanceVersion, yozakuraLanceSize;

    private BozjaRule YozakuraRule(string component) => Definition.Rules.Single(r => r.Component == component);

    private void ClearYozakura()
    {
        YozakuraMud.Clear();
        yozakuraTankbusters.Clear();
        yozakuraKnockbacks.Clear();
        yozakuraSeals.Clear();
        yozakuraSeasons.Clear();
        yozakuraLanceViews.Clear();
        yozakuraElements.Clear();
        yozakuraLances.Clear();
        yozakuraWhirl = yozakuraBorder = null;
        yozakuraWhirlCount = yozakuraLanceCount = yozakuraLanceVersion = yozakuraLanceSize = 0;
    }

    private void ResetYozakuraArena(BozjaActor primary)
    {
        if (!IsRokkonYozakura) return;
        var x = primary.Actor.Position.X;
        Center = x < -700 ? new(-775, 0, 16) : x > 700 ? new(737, 0, 220) : new(47, 0, 93);
        var radius = x > 700 ? 19.5f : 22.5f;
        Arena = new RectangleGeometry(Center, 0, 2 * radius, 2 * radius);
    }

    private bool StartYozakura(BozjaActor actor, BozjaRule rule)
    {
        if (!IsRokkonYozakura) return false;
        var spell = actor.Cast!;
        BozjaCast Cast(double delay = 0) => new(++serial, rule, actor, spell.Location with { Y = 0 },
            spell.Rotation ?? actor.Actor.Rotation, Activation(actor, delay));
        switch (rule.Component)
        {
            case "ArenaChange":
                if (Arena is RectangleGeometry rectangle && rectangle.Width > 40
                    && Center.X is -775 or 47)
                    yozakuraBorder = Cast(3.7d) with { Origin = Center, Rotation = 0, ShapeOverride = new RokkonYozakuraBorderTemplate(Center) };
                return true;
            case "GloryNeverlasting":
                var targetId = spell.TargetId == actor.Actor.Id ? actor.Actor.TargetId : spell.TargetId;
                if (Actors.GetValueOrDefault(targetId) is { } target)
                    yozakuraTankbusters.Add((Cast() with { Target = target }, SlotMask(target)));
                return true;
            case "Mudrain":
                YozakuraMud.Start(spell.ActionId, actor, Activation(actor));
                return true;
            case "DriftingPetals":
                yozakuraKnockbacks.Add(Cast());
                return true;
            case "WindblossomWhirl":
                if (spell.ActionId == 33679)
                    yozakuraWhirl = Cast(6.3d) with { Origin = Center, Rotation = 0, ShapeOverride = new DonutTemplate(5, 60) };
                return true;
            case "LevinblossomLance":
                if (spell.ActionId is 33687 or 33688)
                    yozakuraLances.Add((Cast(.8d) with { ShapeOverride = new RectangleTemplate(7, 60) },
                        (spell.ActionId == 33687 ? -28f : 28f) * (MathF.PI / 180), 5));
                return true;
            case "SeasonsOfTheFleeting":
                if (spell.ActionId is 33667 or 33668)
                    yozakuraSeasons.Add(new(Cast(7.4d) with
                    {
                        ShapeOverride = spell.ActionId == 33667 ? RayRectangleTemplate.Symmetric(5, 46)
                            : new FanTemplate(70, 45f * (MathF.PI / 180)),
                    }, false));
                return true;
            case "SealOfRiotousBloom":
            case "AccursedSeedling":
            case "Witherwind":
                return true;
            default:
                return false;
        }
    }

    private ulong SlotMask(BozjaActor target)
    {
        var slot = ViewerSlot(target);
        return (uint)slot < 64 ? 1UL << slot : 0;
    }

    private bool FinishYozakura(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsRokkonYozakura) return false;
        if (!rule.Actions.Contains(spell.ActionId)) return rule.Kind == BozjaRuleKind.CastCounter;
        static void RemoveFirst(List<BozjaCast> list, ulong id)
        {
            var index = list.FindIndex(c => c.Source.Actor.Id == id);
            if (index >= 0) list.RemoveAt(index);
        }
        switch (rule.Component)
        {
            case "Mudrain": YozakuraMud.Finish(spell.ActionId, actor.Actor.Id); return true;
            case "DriftingPetals": RemoveFirst(yozakuraKnockbacks, actor.Actor.Id); return true;
            case "WindblossomWhirl":
                if (spell.ActionId is 33680 or 34544 && ++yozakuraWhirlCount == 5)
                {
                    yozakuraWhirl = null;
                    yozakuraWhirlCount = 0;
                }
                return true;
            case "SealOfRiotousBloom":
                if (yozakuraSeals.Count > 4) yozakuraSeals.RemoveRange(0, 5);
                return true;
            case "SeasonsOfTheFleeting":
                if (spell.ActionId is >= 33669 and <= 33672 && yozakuraSeasons.Count != 0)
                    yozakuraSeasons.RemoveAt(0);
                return true;
            case "ArenaChange":
            case "GloryNeverlasting":
            case "LevinblossomLance":
            case "AccursedSeedling":
            case "Witherwind":
                return true;
            default:
                return false;
        }
    }

    private void YozakuraEffect(BozjaActor actor, uint action, ulong target, Vector3? position)
    {
        if (!IsRokkonYozakura || !Active) return;
        if (action == 33705)
        {
            var index = yozakuraTankbusters.FindIndex(c => c.Cast.Target?.Actor.Id == target);
            if (index >= 0) yozakuraTankbusters.RemoveAt(index);
        }
        if (action == 33674)
            YozakuraMud.Effect(action, (Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? default) with { Y = 0 }, Now);
        if (action is not (33689 or 33690)) return;
        ++yozakuraLanceCount;
        if (yozakuraLances.Count == 0) return;
        var sequence = yozakuraLances[0];
        if (--sequence.Remaining == 0) yozakuraLances.RemoveAt(0);
        else yozakuraLances[0] = (sequence.Cast with
        {
            Rotation = sequence.Cast.Rotation + sequence.Increment,
            Activation = Now.AddSeconds(1d),
        }, sequence.Increment, sequence.Remaining);
    }

    private void UpdateYozakura()
    {
        if (!IsRokkonYozakura || !Active) return;
        YozakuraMud.Update(Actors.Values);
        if (yozakuraLanceSize == yozakuraLances.Count && yozakuraLanceVersion == yozakuraLanceCount) return;
        yozakuraLanceSize = yozakuraLances.Count;
        yozakuraLanceVersion = yozakuraLanceCount;
        PublishRotations(yozakuraLances, yozakuraLanceViews, 1d);
    }

    private void YozakuraMap(byte index, uint state)
    {
        if (!IsRokkonYozakura || !Active || index is not (0x35 or 0x36) || state != 0x00020001) return;
        Arena = new RectangleGeometry(Center, 0, 40, 40);
        yozakuraBorder = null;
    }

    private void YozakuraAnimation(ulong source, uint state)
    {
        if (!IsRokkonYozakura || !Active || Actors.GetValueOrDefault(source) is not { } actor) return;
        var oid = actor.Actor.Oid;
        if (oid is not (0x1EB88B or 0x1EB88C or 0x1EB88D or 0x1EB88E)) return;
        if (state == 0x00100020) yozakuraElements.Add(oid);
        else if (state == 0x00400080 && yozakuraElements.Contains(oid)) ActivateYozakuraSeal(oid, Now.AddSeconds(8.1d), actor);
    }

    private void ActivateYozakuraSeal(uint element, DateTime activation, BozjaActor actor)
    {
        var rule = YozakuraRule("SealOfRiotousBloom");
        var origin = DungeonEncounter.QuantizedDungeonPosition(Center);
        if (element is 0x1EB88B or 0x1EB88C)
            yozakuraSeals.Add(new(new(++serial, rule, actor, origin, 0, activation)
            {
                ShapeOverride = element == 0x1EB88B ? new CircleTemplate(9) : new DonutTemplate(5, 60),
            }, false));
        else
        {
            float[] angles = element == 0x1EB88E ? [-90.004f, -.003f, 180f, 89.999f] : [-45.003f, 44.998f, 134.999f, -135.005f];
            foreach (var angle in angles)
                yozakuraSeals.Add(new(new(++serial, rule, actor, origin, angle * (MathF.PI / 180), activation)
                    { ShapeOverride = new FanTemplate(70, 45f * (MathF.PI / 180)) }, false));
        }
        yozakuraElements.Remove(element);
        if (yozakuraSeals.Count == 5 && yozakuraElements.Count != 0)
            for (var i = yozakuraElements.Count - 1; i >= 0; --i)
                ActivateYozakuraSeal(yozakuraElements[i], Now.AddSeconds(16.3d), actor);
    }

    private IEnumerable<BozjaAoe> YozakuraVisible(BozjaRule rule)
    {
        if (!IsRokkonYozakura) yield break;
        if (rule.Component == "ArenaChange" && yozakuraBorder is { } border) yield return new(border, false);
        if (rule.Component == "WindblossomWhirl" && yozakuraWhirl is { } whirl) yield return new(whirl, false);
        if (rule.Component == "LevinblossomLance")
            foreach (var aoe in yozakuraLanceViews) yield return aoe;
        if (rule.Component == "SealOfRiotousBloom")
            foreach (var aoe in yozakuraSeals.Take(5)) yield return aoe;
        if (rule.Component == "SeasonsOfTheFleeting")
        {
            if (yozakuraSeasons.Count > 4)
                for (var i = 0; i < 4; ++i) yozakuraSeasons[i] = yozakuraSeasons[i] with { Danger = true };
            foreach (var aoe in yozakuraSeasons) yield return aoe;
        }
        if (rule.Component == "Mudrain")
        {
            var views = YozakuraMud.Visible(Actors);
            if (Primary != null)
                for (var i = 0; i < views.Length; ++i)
                    yield return new(new(i, rule, Primary, views[i].Origin with { Y = 0 }, 0, views[i].Activation)
                        { ShapeOverride = views[i].Shape }, false);
        }
        var oid = rule.Component switch { "AccursedSeedling" => 0x3EE1u, "Witherwind" => 0x3EE3u, _ => 0u };
        if (oid == 0) yield break;
        foreach (var actor in Actors.Values.Where(a => a.Actor.Oid == oid))
            yield return new(new(actor.BirthOrder, rule, actor, actor.Actor.Position with { Y = 0 }, actor.Actor.Rotation, default)
            {
                ShapeOverride = oid == 0x3EE3 ? new BozjaCapsuleTemplate(3, 20) : new CircleTemplate(4),
            }, false);
    }

    internal void PrepareYozakuraOutputs()
    {
        if (IsRokkonYozakura && Active) _ = YozakuraMud.Visible(Actors);
    }

    internal IEnumerable<(Vector3 From, Vector3 To)> YozakuraMovements(BozjaActor viewer)
    {
        if (!IsRokkonYozakura || !Active) yield break;
        var from = viewer.Actor.Position;
        foreach (var cast in yozakuraKnockbacks)
        {
            var offset = from - cast.Origin;
            if (offset.X == 0 && offset.Z == 0) continue;
            var direction = Vector2.Normalize(new(offset.X, offset.Z));
            var to = from + new Vector3(direction.X, 0, direction.Y) * 15;
            yield return (from, to);
            from = to;
        }
    }

    private IEnumerable<BozjaHint> YozakuraHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsRokkonYozakura || rule.Component != "DriftingPetals") yield break;
        if (YozakuraMovements(viewer).Any(m => !Arena.Contains(m.To, 0)
            || YozakuraVisible(YozakuraRule("Mudrain")).Concat(YozakuraVisible(YozakuraRule("Witherwind"))).Any(a => a.Cast.Contains(m.To))))
            yield return new("About to be knocked into danger!");
    }

    private IEnumerable<BozjaZone> YozakuraNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsRokkonYozakura) yield break;
        if (rule.Component == "RootArrangement" && (ArtChaseTargetsMask & SlotMask(viewer)) != 0)
            yield return new("yozakura/root", rule.Component, ArtChaseActivation, new RokkonYozakuraRootTemplate(Center), Center, 0);
        if (rule.Component == "DriftingPetals" && yozakuraKnockbacks.FirstOrDefault() is { } kb)
            yield return new("yozakura/knockback", rule.Component, kb.Activation,
                new RokkonYozakuraKnockbackTemplate(kb.Origin, YozakuraVisible(YozakuraRule("Mudrain")).Select(a => a.Cast.Origin).ToArray()), kb.Origin, 0);
        foreach (var aoe in YozakuraVisible(rule))
        {
            var cast = aoe.Cast;
            if (rule.Component == "Witherwind")
            {
                foreach (var (length, delay) in new[] { (10f, 1.1d), (20f, 3d), (40f, 10d), (60f, double.PositiveInfinity) })
                    yield return new($"yozakura/wind/{cast.Generation}/{length}", rule.Component,
                        double.IsPositiveInfinity(delay) ? DateTime.MaxValue : Now.AddSeconds(delay),
                        new BozjaCapsuleTemplate(3, length), cast.Origin, cast.Rotation);
                yield return new($"yozakura/wind/{cast.Generation}/obstacle", rule.Component, default, new CircleTemplate(3), cast.Origin, 0, Obstacle: true);
            }
            else
                yield return new($"yozakura/{rule.Component}/{cast.Generation}", rule.Component, cast.Activation,
                    cast.Shape, cast.Origin, cast.Rotation, Obstacle: rule.Component == "AccursedSeedling");
        }
    }

    private IEnumerable<BozjaDamage> YozakuraDamage(BozjaRule rule)
    {
        if (IsRokkonYozakura && rule.Component == "GloryNeverlasting")
            foreach (var (cast, mask) in yozakuraTankbusters)
                if (mask != 0) yield return new(mask, cast.Activation, "Tankbuster");
    }

    internal IEnumerable<BozjaActor> YozakuraDrawEnemies()
    {
        if (!HasYozakuraDrawing) yield break;
        if (Primary != null) yield return Primary;
        foreach (var actor in Actors.Values.Where(a => a.Actor.Oid == 0x3EE2)) yield return actor;
    }
}
