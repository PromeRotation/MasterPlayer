using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsNoiseComplaint => Definition.Key == "CE104NoiseComplaint";
    internal bool IsCrawlingDeath => Definition.Key == "CE105CrawlingDeath";
    internal bool IsUnbridled => Definition.Key == "CE107Unbridled";
    internal CrescentNoiseComplaint CrescentNoise { get; private set; } = new();
    internal CrescentCrawlingDeath CrescentClaws { get; private set; } = new();
    internal CrescentHoppingMad CrescentHops { get; private set; } = new();
    internal SuperiorFlightAoe? CrescentArenaWarning { get; private set; }

    private void ClearCrescentOverrides()
    {
        CrescentNoise = new();
        CrescentClaws = new();
        CrescentHops = new();
        CrescentArenaWarning = null;
    }

    private void CrescentCEActorCreated(BozjaActor actor)
    {
        if (!Active || !actor.NativeNpc) return;
        if (IsEternalWatch) CrescentSpheres.Created(actor);
        if (IsCrawlingDeath) CrescentClaws.Created(actor, Now);
        if (IsUnbridled && actor.Actor.Oid == 0x1EBD5C)
        {
            Center = DungeonEncounter.QuantizedDungeonPosition(Center);
            Arena = new CircleGeometry(Center, 25);
            CrescentArenaWarning = null;
        }
    }

    private void BeginCrescentOverrideRule(BozjaRule rule, BozjaActor actor)
    {
        if (actor.NativeNpc && (rule.Component == "Clawmarks" || rule.Component == "ArenaChange"))
            CrescentCEActorCreated(actor);
        if (rule.Component == "RushingRumbleRampage")
            foreach (var status in actor.Statuses)
                if (status != null) CrescentCEStatus(actor, status, true);
    }

    private void StartCrescentOverride(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var remaining = Total(cast) + .3f - actor.Elapsed;
        if (IsNoiseComplaint && rule.Component == "LightningCrossingMammothBoltEpicenterShock")
            CrescentNoise.Start(cast.ActionId, actor.Actor.Id, cast.Location with { Y = 0 }, cast.Rotation ?? 0, Activation(actor));
        if (IsCrawlingDeath && rule.Component is "Clawmarks" or "Crosshatch")
            CrescentClaws.Start(cast.ActionId, cast.Location, Now, remaining);
        if (IsUnbridled && rule.Component == "HoppingMad")
            CrescentHops.Start(cast.ActionId, cast.Location, Now, remaining);
        if (IsUnbridled && rule.Component == "ArenaChange" && cast.ActionId == 30788 && SampleRadius > 25)
            CrescentArenaWarning = new(new DonutTemplate(25, 30), Center, 0, Activation(actor, 1d));
    }

    private void FinishCrescentOverride(BozjaActor actor, BozjaRule rule, ReplayCast cast)
    {
        if (IsNoiseComplaint && rule.Component is "LightningCrossingMammothBoltEpicenterShock" or "RushingRumbleRampage")
            CrescentNoise.Finish(cast.ActionId, actor.Actor.Id);
        if (IsCrawlingDeath && rule.Component == "Clawmarks")
            CrescentClaws.Finish(cast.ActionId, actor.Actor.Id);
    }

    private void CrescentOverrideEffect(uint action)
    {
        if (IsNoiseComplaint && Primary != null) CrescentNoise.Effect(action, Primary, Center, Now);
        if (IsCrawlingDeath) CrescentClaws.Effect(action);
        if (IsUnbridled) CrescentHops.Effect(action);
    }

    private void CrescentCEStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (Active) CrescentNextStatus(actor, status, gain);
        if (Active && gain) CrescentProjectionStatus(actor, status);
        if (Active && IsNoiseComplaint && Primary != null && status.Id == 2193)
            CrescentNoise.Status(gain ? status.Param == 0x350 : null, Primary, Center, Now);
    }

    private void CrescentCEIcon(BozjaActor actor, uint icon)
    {
        if (Active && IsNoiseComplaint && Primary != null && icon == 578)
            CrescentNoise.Icon(actor, Primary, Center, Now);
    }

    private IEnumerable<SuperiorFlightAoe> CrescentOverrideVisible(BozjaRule rule)
        => rule.Component switch
        {
            "LightningCrossingMammothBoltEpicenterShock" => CrescentNoise.Lightning.Visible,
            "RushingRumbleRampage" => CrescentNoise.Visible(Center),
            "Clawmarks" => CrescentClaws.Clawmarks.Visible,
            "ClawingShadow" => CrescentClaws.Shadows.Take(3),
            "Crosshatch" => CrescentClaws.VisibleCrosshatch,
            "HoppingMad" => CrescentHops.Visible(Casts.Any(c => c.Rule.Component == "HeatedOutburst")),
            "ArenaChange" => CrescentArenaWarning is { } warning ? [warning] : [],
            _ => CrescentProjectionVisible(rule),
        };

    private IEnumerable<BozjaZone> CrescentOverrideNavigation(BozjaRule rule)
    {
        if (IsCrawlingDeath && rule.Component == "Crosshatch" && CrescentClaws.Crosshatch.Count > 2)
        {
            var first = CrescentClaws.Crosshatch[0];
            yield return new("crescent/claws/near", rule.Component, first.Activation, null, default, 0,
                [first.Origin], JoinRadius: 5);
        }
        if (IsUnbridled && rule.Component == "HoppingMad" && CrescentHops.Pending.Count >= 2)
        {
            var first = CrescentHops.Pending[0];
            if (first.Shape is CircleTemplate circle)
                yield return new("crescent/hops/near", rule.Component, first.Activation, null, default, 0,
                    [first.Origin], JoinRadius: circle.Radius + 2);
            if (first.Shape is DonutTemplate donut)
                yield return new("crescent/hops/inner", rule.Component, first.Activation,
                    new CircleTemplate(donut.InnerRadius - 2), first.Origin, 0);
        }
    }

    internal Vector3 CrescentCEMarkerPoint(Vector3 point)
    {
        if (Arena is AllianceArenaGeometry polygon) return polygon.MarkerPoint(point);
        var delta = point - Center;
        if (Arena is CircleGeometry circle)
        {
            var lengthSq = delta.X * delta.X + delta.Z * delta.Z;
            if (lengthSq > circle.Radius * circle.Radius)
                delta = delta * circle.Radius * (1f / MathF.Sqrt(lengthSq));
        }
        else
        {
            delta.X = Math.Clamp(delta.X, -Definition.SampleRadius, Definition.SampleRadius);
            delta.Z = Math.Clamp(delta.Z, -Definition.SampleRadius, Definition.SampleRadius);
        }
        return Center + delta;
    }
}
