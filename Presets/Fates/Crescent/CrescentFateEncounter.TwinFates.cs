using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Fates;

internal sealed partial class CrescentFateEncounter
{
    private void StartTwinFate(CrescentFateActor source, CrescentFateRule rule)
    {
        var cast = source.Cast!;
        var rotation = cast.Rotation ?? source.Actor.Rotation;
        switch (rule.Kind)
        {
            case CrescentFateRuleKind.TwoConcentric:
                if (cast.ActionId == rule.Actions[0])
                    Add(rule.Shape!, cast.Location, 0);
                break;
            case CrescentFateRuleKind.FifoGaze:
                Casts.Add(new(++nextId, source, rule, cast.ActionId, cast.Location, 0,
                    Activation(source), cast.StartedAt, InvertedGaze: cast.ActionId is 41794 or 41795));
                break;
            case CrescentFateRuleKind.TwinTentacle:
                if (cast.ActionId is not (41779 or 41781)) break;
                Add(rule.Shape!, cast.Location, rotation, danger: true);
                Add(rule.Shape!, cast.Location, rotation + MathF.PI, 2.1d, false);
                break;
            case CrescentFateRuleKind.Tideline:
                if (cast.ActionId != 41771) break;
                Add(RayRectangleTemplate.Symmetric(10, 50),
                    DungeonEncounter.QuantizedDungeonPosition(cast.Location), rotation, risky: false);
                for (var i = 0; i < 4; ++i)
                {
                    var delay = 2f + 2 * i;
                    Add(RayRectangleTemplate.Symmetric(5, 50),
                        DungeonEncounter.QuantizedDungeonPosition(new(169.5f + i * 5, 0, 701)),
                        MathF.PI, delay, false);
                    Add(RayRectangleTemplate.Symmetric(5, 50),
                        DungeonEncounter.QuantizedDungeonPosition(new(154.5f - i * 5, 0, 651)),
                        rotation, delay, false);
                }
                break;
        }

        void Add(GeometryTemplate shape, Vector3 origin, float direction, double delay = 0,
            bool risky = true, bool danger = false)
            => Casts.Add(new(++nextId, source, rule, cast.ActionId, origin, direction,
                Activation(source, delay), cast.StartedAt, shape, Risky: risky, Danger: danger));
    }

    private void FinishTwinFate(ReplayCast cast, CrescentFateRule rule)
    {
        if (rule.Kind == CrescentFateRuleKind.TwinTentacle) return;
        if (!rule.Actions.Contains(cast.ActionId)) return;
        if (rule.Kind == CrescentFateRuleKind.TwoConcentric)
        {
            var order = Array.IndexOf(rule.Actions, cast.ActionId);
            var index = Casts.FindIndex(c => ReferenceEquals(c.Rule, rule) && c.Order == order
                && MathF.Abs(c.Origin.X - cast.Location.X) <= 1f
                && MathF.Abs(c.Origin.Z - cast.Location.Z) <= 1f && MathF.Abs(c.Rotation) <= .05f);
            if (index < 0) return;
            if (order == 1) Casts.RemoveAt(index);
            else Casts[index] = Casts[index] with { Order = 1, Activation = now.AddSeconds(2d),
                ShapeOverride = rule.Shape is CircleTemplate ? new DonutTemplate(10, 40) : new CircleTemplate(10) };
            return;
        }
        var first = Casts.FindIndex(c => ReferenceEquals(c.Rule, rule));
        if (first >= 0) Casts.RemoveAt(first);
    }

    internal CrescentFateCast[] VisibleGazes()
        => Casts.Where(c => c.Rule.Kind == CrescentFateRuleKind.Gaze
            || c.Rule.Kind == CrescentFateRuleKind.FifoGaze
                && ReferenceEquals(c, Casts.First(a => ReferenceEquals(a.Rule, c.Rule)))).ToArray();

    internal (float Direction, float HalfAngle) GazeDirection(CrescentFateCast gaze, ReplayActorState player)
    {
        var offset = gaze.InvertedGaze ? player.Position - gaze.Origin : gaze.Origin - player.Position;
        return (MathF.Atan2(offset.X, offset.Z), gaze.InvertedGaze ? 135f * (MathF.PI / 180f) : MathF.PI / 4);
    }

    internal CrescentFateCast[] TentacleGoals()
    {
        var casts = Casts.Where(c => c.Rule.Kind == CrescentFateRuleKind.TwinTentacle).ToArray();
        if (casts.Length != 2 || Primary == null) return [];
        // Existing host converts SDInvertedRect into this centered goal. Preserve
        // the raw inverted predicate in source differential tests, and publish
        // only its existing navigation conversion, without a display AOE.
        return [casts[0] with { Id = long.MinValue, Origin = Primary.Actor.Position,
            ShapeOverride = new RectangleTemplate(80, 4), Goal = true }];
    }
}
