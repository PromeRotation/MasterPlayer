using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Fates;

internal sealed partial class CrescentFateEncounter
{
    private void StartTripleFlight(CrescentFateActor source, CrescentFateRule rule)
    {
        var cast = source.Cast!;
        if (cast.ActionId is not (42012 or 42009)) return;
        GeometryTemplate circle = new CircleTemplate(10);
        GeometryTemplate donut = new DonutTemplate(10, 20);
        Add(cast.ActionId == 42012 ? donut : circle, 0);
        Add(cast.ActionId == 42012 ? circle : donut, 2.1f);
        Add(new RectangleTemplate(10, 80), 2.1f);

        void Add(GeometryTemplate shape, float delay)
            => Casts.Add(new(++nextId, source, rule, cast.ActionId, cast.Location,
                cast.Rotation ?? source.Actor.Rotation, Activation(source, delay), cast.StartedAt,
                shape, Risky: false));
    }

    private void TripleFlightEffect(CrescentFateRule rule, uint action)
    {
        if (!rule.Actions.Contains(action)) return;
        var index = Casts.FindIndex(c => ReferenceEquals(c.Rule, rule));
        if (index >= 0) Casts.RemoveAt(index);
    }
}
