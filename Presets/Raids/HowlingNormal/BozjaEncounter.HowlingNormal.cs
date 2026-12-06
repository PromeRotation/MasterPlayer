using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsHowlingNormal => Definition == HowlingNormalCatalog.Definition;
    internal bool HasHowlingDrawing => IsHowlingNormal && !Completed && Primary != null;
    private BozjaCast? howlingCone, howlingBorder;
    private readonly List<BozjaCast> howlingFalls = [];
    private readonly List<int> howlingPillars = [];
    private BozjaActor? howlingTankSource, howlingTankTarget;
    private DateTime howlingTankActivation;
    private int howlingTremors;
    private bool howlingEndBounds;
    private float howlingRadius = 17;
    private BozjaRule HowlingRule(string component) => Definition.Rules.Single(r => r.Component == component);

    private void ClearHowlingNormal()
    {
        howlingCone = howlingBorder = null;
        howlingFalls.Clear();
        howlingPillars.Clear();
        howlingTankSource = howlingTankTarget = null;
        howlingTankActivation = default;
        howlingTremors = 0;
        howlingEndBounds = false;
        howlingRadius = 17;
    }

    private bool StartHowlingNormal(BozjaActor actor, BozjaRule rule)
    {
        if (!IsHowlingNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        switch (rule.Component)
        {
            case "GreatDivide":
                howlingTankSource = actor;
                howlingTankTarget = Actors.GetValueOrDefault(spell.TargetId);
                howlingTankActivation = Activation(actor);
                break;
            case "WolvesReignCone" when spell.ActionId is 43383 or 41841:
                howlingCone = new(++serial, rule, actor, spell.Location with { Y = 0 },
                    MathF.Atan2(Center.X - spell.Location.X, Center.Z - spell.Location.Z), Activation(actor, 5.1d))
                    { ShapeOverride = new FanTemplate(40, 120 * (MathF.PI / 180)) };
                break;
            case "Towerfall" when spell.ActionId == 43317:
                howlingFalls.Add(new(++serial, rule, actor, spell.Location with { Y = 0 },
                    spell.Rotation ?? actor.Actor.Rotation, Activation(actor, 7f))
                    { ShapeOverride = RayRectangleTemplate.Symmetric(6, 30) });
                break;
        }
        return true;
    }

    private bool FinishHowlingNormal(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsHowlingNormal || rule.Kind != BozjaRuleKind.Artillery) return false;
        switch (rule.Component)
        {
            case "GreatDivide" when ReferenceEquals(actor, howlingTankSource):
                howlingTankSource = howlingTankTarget = null;
                break;
            case "WolvesReignCone" when spell.ActionId is 43386 or 42928:
                howlingCone = null;
                break;
            case "Towerfall" when spell.ActionId == 43315 && howlingFalls.Count != 0:
                howlingFalls.RemoveAt(0);
                break;
        }
        return true;
    }

    private void HowlingMap(byte index, uint state)
    {
        if (!IsHowlingNormal || !Active || Primary == null) return;
        if (index == 0)
        {
            if (state == 0x200010)
                howlingBorder = new(++serial, HowlingRule("ArenaChanges"), Primary, Center, 0, Now.AddSeconds(11.2d))
                    { ShapeOverride = new DonutTemplate(12, 17) };
            else if (state == 0x20001)
            {
                howlingBorder = null;
                Arena = HowlingNormalArena.EndAt(Center);
                howlingEndBounds = true;
                howlingRadius = 12;
            }
        }
        else if (index is >= 8 and <= 0x19)
        {
            if (state == 0x20001)
            {
                howlingPillars.Add(index - 8);
                if (howlingPillars.Count == 3)
                {
                    Arena = HowlingNormalArena.WithPillars(howlingPillars);
                    Center = Arena.Position;
                    howlingEndBounds = false;
                    howlingRadius = Math.Max(Arena.GetBounds().Width, Arena.GetBounds().Height) * .5f;
                }
            }
            else if (state == 0x200004 && !howlingEndBounds)
            {
                howlingPillars.Clear();
                Arena = HowlingNormalArena.End;
                Center = HowlingNormalArena.Center;
                howlingEndBounds = true;
                howlingRadius = 12;
            }
        }
    }

    private void HowlingIcon(BozjaActor actor, uint icon)
    {
        if (!IsHowlingNormal || !Active || icon != 316) return;
        Casts.Add(new(++serial, HowlingRule("TrackingTremors"), actor, actor.Actor.Position, 0, Now.AddSeconds(5d))
            { Target = actor });
    }

    private void HowlingEffect(uint action)
    {
        if (!IsHowlingNormal || !Active || action != 42211) return;
        if (++howlingTremors == 5)
        {
            Casts.RemoveAll(c => c.Rule.Component == "TrackingTremors");
            howlingTremors = 0;
        }
    }

    private IEnumerable<BozjaAoe> HowlingVisible(BozjaRule rule)
    {
        if (!IsHowlingNormal) yield break;
        if (howlingBorder is { } border && border.Rule == rule) yield return new(border, false, true);
        if (howlingCone is { } cone && cone.Rule == rule) yield return new(cone, false, true);
        foreach (var fall in howlingFalls.Take(3).Where(c => c.Rule == rule)) yield return new(fall, false, true);
    }

    internal BozjaActor? HowlingTankTarget => IsHowlingNormal && Active ? howlingTankTarget : null;
    internal BozjaCast? HowlingTankArea
    {
        get
        {
            if (!IsHowlingNormal || !Active || howlingTankSource == null || howlingTankTarget == null) return null;
            var from = howlingTankSource.Actor.Position;
            var to = howlingTankTarget.Actor.Position;
            return new(-1, HowlingRule("GreatDivide"), howlingTankSource, from,
                MathF.Atan2(to.X - from.X, to.Z - from.Z), howlingTankActivation)
                { ShapeOverride = RayRectangleTemplate.Symmetric(6, 60) };
        }
    }

    private IEnumerable<BozjaHint> HowlingHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsHowlingNormal || rule.Component != "GreatDivide" || howlingTankTarget == null) yield break;
        bool Inside(BozjaActor actor) => HowlingTankArea?.Contains(actor.Actor.Position) == true;
        if (ReferenceEquals(viewer, howlingTankTarget))
            yield return new("Stack with other tanks or press invuln!", !AlthykMembers().Any(p =>
                !p.Actor.Actor.Dead && !ReferenceEquals(p.Actor, viewer) && AlthykTank(p.Actor) && Inside(p.Actor)));
        else if (AlthykTank(viewer)) yield return new("Stack with tank!", !Inside(viewer));
        else yield return new("GTFO from tank!", Inside(viewer));
    }

    private IEnumerable<BozjaZone> HowlingNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsHowlingNormal) yield break;
        foreach (var aoe in HowlingVisible(rule))
            yield return new($"howling/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation,
                aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
        if (rule.Component != "GreatDivide" || HowlingTankArea is not { } area || ReferenceEquals(viewer, howlingTankTarget)) yield break;
        if (AlthykTank(viewer))
            yield return new("howling/tank/join", rule.Component, area.Activation,
                new MerchantSwordInvertedTemplate(area.Shape, area.Origin, area.Rotation), default, 0);
        else
            yield return new("howling/tank/avoid", rule.Component, area.Activation, area.Shape, area.Origin, area.Rotation);
    }
}
