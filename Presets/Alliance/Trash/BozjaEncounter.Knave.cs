using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsKnave => Definition.Key == "A31KnaveofHearts";
    internal bool HasKnaveDrawing => IsKnave && Primary != null && !Completed;
    internal KnaveArena KnaveArena { get; } = new();
    internal KnaveLunge? KnaveLunge { get; private set; }

    private void ClearKnave()
    {
        KnaveArena.Clear();
        KnaveLunge = null;
    }

    private void KnaveCreated(BozjaActor actor)
    {
        if (IsKnave && Active && actor.NativeNpc && actor.Actor.Oid == 0x322E)
            HeavyEnergy.Add(actor);
    }

    private bool StartKnave(BozjaActor actor, BozjaRule rule)
    {
        if (!IsKnave) return false;
        if (rule.Kind == BozjaRuleKind.KnaveArena)
        {
            KnaveArena.Squares.Add(actor.Actor.Position with { Y = 0 });
            return true;
        }
        if (rule.Kind == BozjaRuleKind.KnaveLunge)
        {
            KnaveLunge = new(actor.Cast!.Location, actor.Cast.Rotation ?? 0, Activation(actor), KnaveArena.Squares, Center);
            KnaveArena.Squares.Clear();
            return true;
        }
        return rule.Kind == BozjaRuleKind.Artillery;
    }

    private void KnaveAnimation(ulong source, uint state)
    {
        if (!IsKnave || !Active || Actors.GetValueOrDefault(source) is not { } actor) return;
        KnaveArena.Animation(actor.Actor.Oid, state, Now);
        Arena = KnaveArena.Geometry;
    }

    internal IEnumerable<BozjaCast> KnaveImpacts => Casts.Where(c => c.Rule.Component == "ColossalImpact");

    internal IEnumerable<(int Slot, BozjaActor Actor, bool Danger)> KnavePriorityPlayers(BozjaActor viewer)
    {
        if (!IsKnave || !Active) yield break;
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 64).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } actor
                || ReferenceEquals(actor, viewer)) continue;
            var danger = ActiveRules.Where(r => r.Kind == BozjaRuleKind.Spread).Any(r => Spreads(r).Any(c => ReferenceEquals(c.Target, actor)));
            if (danger || ActiveRules.Where(r => r.Kind == BozjaRuleKind.CircleBait).Any(r => CircleBaits(r).Any(c => ReferenceEquals(c.Target, actor))))
                yield return (member.Slot, actor, danger);
        }
    }

    internal Vector3 KnaveMarkerPoint(Vector3 point)
        => Arena is AllianceArenaGeometry polygon ? polygon.MarkerPoint(point)
            : new(Math.Clamp(point.X, Center.X - 30, Center.X + 30), 0,
                Math.Clamp(point.Z, Center.Z - 30, Center.Z + 30));

    private int KnaveVisibleImpacts(BozjaCast[] list)
    {
        if (list.Length == 0) return 0;
        var opposite = list[0].Rotation + 180f * (MathF.PI / 180f);
        for (var i = 0; i < list.Length; ++i)
        {
            var delta = list[i].Rotation - opposite;
            while (delta < -MathF.PI) delta += MathF.Tau;
            while (delta > MathF.PI) delta -= MathF.Tau;
            if (Math.Abs(delta) <= MathF.PI / 180f) return i;
        }
        return list.Length;
    }

    internal IEnumerable<(KnaveLunge Knockback, Vector3 From, Vector3 To)> KnaveMovements(BozjaActor viewer)
    {
        if (!Active || KnaveLunge is not { } kb || WindImmune(viewer, kb.Activation)) yield break;
        var from = viewer.Actor.Position with { Y = 0 };
        var to = kb.Landing(from, viewer.Actor.HitboxRadius, (p, d) =>
            Arena is AllianceArenaGeometry polygon ? polygon.Raycast(p, d)
                : AllianceRectangleRay((RectangleGeometry)Arena, p, d));
        yield return (kb, from, to);
    }

    private bool KnaveDestinationUnsafe(Vector3 point)
        => KnaveImpacts.Any(c => c.Contains(point)) || !Arena.Contains(point, 0);

    internal IEnumerable<Vector3> KnaveSafeBlocks(BozjaActor viewer)
    {
        if (!IsKnave || !Active || KnaveLunge is not { } kb || WindImmune(viewer, kb.Activation)) yield break;
        foreach (var (a, b) in kb.Walls)
        {
            var midpoint = (a + b) * .5f;
            if (!KnaveImpacts.Any(c => c.Contains(midpoint))) yield return midpoint;
        }
    }

    private IEnumerable<BozjaZone> KnaveNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!IsKnave || rule.Kind != BozjaRuleKind.KnaveLunge || KnaveLunge is not { } kb
            || WindImmune(viewer, kb.Activation)) yield break;
        var first = KnaveImpacts.FirstOrDefault();
        yield return new("knave/lunge", rule.Component, kb.Activation,
            new KnaveLungeTemplate(kb, Center, first?.Origin, first?.Rotation ?? 0), Center, 0);
    }
}
