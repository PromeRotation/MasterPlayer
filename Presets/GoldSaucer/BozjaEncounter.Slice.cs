using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsSlice => Definition.Key == "TheSliceIsRight";
    internal bool HasSliceDrawing => IsSlice && Primary != null;
    private static readonly GeometryTemplate sliceCircle = new CircleTemplate(11);
    private static readonly GeometryTemplate sliceRect = RayRectangleTemplate.Symmetric(5, 28);

    private void SliceCreated(BozjaActor actor, BozjaRule? rule = null)
    {
        if (!IsSlice || !Active || !actor.NativeNpc
            || actor.Actor.Oid is not (0x1EAE99 or 0x1EAE9A or 0x1EAE9B)) return;
        rule ??= Definition.Rules[0];
        Casts.Add(new(++serial, rule, actor, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
            0, Now.AddSeconds(2.7d)) { Action = 18327 });
    }

    private void SliceAnimation(ulong source, uint state)
    {
        if (!IsSlice || !Active || state != 0x00010002
            || Actors.GetValueOrDefault(source) is not { NativeNpc: true } actor) return;
        void Add(GeometryTemplate shape, float offset, uint action) => Casts.Add(new(++serial,
            Definition.Rules[0], actor, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
            actor.Actor.Rotation + offset, Now.AddSeconds(7d)) { ShapeOverride = shape, Action = action });
        switch (actor.Actor.Oid)
        {
            case 0x1EAE9B:
                Add(sliceCircle, 0, 18334);
                break;
            case 0x1EAE99:
                Add(sliceRect, MathF.PI / 2, 18333);
                break;
            case 0x1EAE9A:
                Add(sliceRect, MathF.PI / 2, 18333);
                Add(sliceRect, -MathF.PI / 2, 18333);
                break;
        }
    }

    private void SliceEffect(BozjaActor caster, uint action)
    {
        if (!IsSlice || action is not (18327 or 18333 or 18334)) return;
        var point = DungeonEncounter.QuantizedDungeonPosition(caster.Actor.Position);
        var index = Casts.FindIndex(c => c.Rule == Definition.Rules[0] && c.Action == action && c.Origin == point);
        if (index >= 0) Casts.RemoveAt(index);
    }

    private bool StartSlice(BozjaActor actor, BozjaRule rule)
    {
        if (!IsSlice) return false;
        // Bamboo cast starts do not create AOEs; only Created/EAnim do.
        if (rule.Component == "BambooSplits") return true;
        var delta = new Vector2(actor.Cast!.Location.X - actor.Actor.Position.X,
            actor.Cast.Location.Z - actor.Actor.Position.Z);
        Casts.Add(new(++serial, rule, actor, DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
            MathF.Atan2(delta.X, delta.Y), Activation(actor))
        {
            ShapeOverride = RayRectangleTemplate.Symmetric(7, delta.Length() + 5), Action = actor.Cast.ActionId,
        });
        if (Casts.Count(c => c.Rule == rule) == rule.ExpectedNumCasters)
        {
            var sorted = Casts.Where(c => c.Rule == rule).ToArray();
            SortActivations(sorted, 0, sorted.Length - 1, c => c.Activation);
            var index = 0;
            for (var i = 0; i < Casts.Count; ++i)
                if (Casts[i].Rule == rule) Casts[i] = sorted[index++];
        }
        return true;
    }
}
