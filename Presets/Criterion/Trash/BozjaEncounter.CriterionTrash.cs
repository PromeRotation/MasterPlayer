using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool HasCriterionTrashDrawing => (IsCriterionTrash || IsCriterionAloalo || IsCriterionAloaloFront) && Primary != null && !Completed;

    internal bool IsCriterionTrash => CriterionTrashCatalog.Definitions.Any(d => d.Key == Definition.Key);

    internal IEnumerable<BozjaActor> CriterionTrashEnemies()
        => IsCriterionAloaloFront ? CriterionFrontEnemies() : IsCriterionAloalo ? Actors.Values.Where(a => ReferenceEquals(a, Primary)
                && !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable)
            : IsCriterionTrash ? CriterionTrashCatalog.Trash(Definition.Key)
            .SelectMany(oid => Actors.Values.Where(a => a.Actor.Oid == oid
                && !a.Destroyed && !a.Actor.Dead && a.Actor.Targetable)) : [];

    internal Vector3 CriterionTrashMarkerPoint(Vector3 point)
        => IsCriterionAloaloFront ? new(Math.Clamp(point.X, Center.X - 20, Center.X + 20), point.Y,
                Math.Clamp(point.Z, Center.Z - 30, Center.Z + 30))
        : IsCriterionAloalo ? new(Math.Clamp(point.X, Center.X - 30, Center.X + 30), point.Y,
                Math.Clamp(point.Z, Center.Z - 30, Center.Z + 30))
            : Arena is AllianceArenaGeometry polygon ? polygon.MarkerPoint(point)
            : new(Math.Clamp(point.X, Center.X - 19.5f, Center.X + 19.5f), point.Y,
                Math.Clamp(point.Z, Center.Z - 39.5f, Center.Z + 39.5f));

    private bool StartCriterionTrash(BozjaActor actor, BozjaRule rule)
    {
        if (!IsCriterionTrash || rule.Component != "BladeOfTheTengu") return false;
        var spell = actor.Cast!;
        var secondAngle = spell.ActionId switch
        {
            34396 or 34414 => 180f * (MathF.PI / 180f),
            34397 or 34415 => 90f * (MathF.PI / 180f),
            34398 or 34416 => -90f * (MathF.PI / 180f),
            _ => 0,
        };
        if (secondAngle == 0) return true;
        Casts.Add(new(++serial, rule, actor, spell.Location, spell.Rotation ?? 0, Activation(actor, .1d)));
        Casts.Add(new(++serial, rule, actor, spell.Location, (spell.Rotation ?? 0) + secondAngle, Activation(actor, 1.9d)));
        return true;
    }

    private void CriterionTrashEffect(uint action)
    {
        if (!IsCriterionTrash || action is not (34399 or 34417)) return;
        var index = Casts.FindIndex(c => c.Rule.Component == "BladeOfTheTengu");
        if (index >= 0) Casts.RemoveAt(index);
    }
}
