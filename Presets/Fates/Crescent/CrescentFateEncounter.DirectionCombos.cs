using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Fates;

internal sealed partial class CrescentFateEncounter
{
    private readonly Dictionary<CrescentFateRule, HashSet<uint>> directionSequences = [];
    private DateTime swipeFirstActivation;

    private void StartDirectionCombo(CrescentFateActor source, CrescentFateRule rule)
    {
        var spell = source.Cast!;
        var action = spell.ActionId;
        var rotation = spell.Rotation ?? source.Actor.Rotation;
        if (rule.Kind == CrescentFateRuleKind.SortedTremor)
        {
            var shape = action switch
            {
                47607 => (GeometryTemplate)new CircleTemplate(10),
                47608 => new DonutTemplate(10, 20),
                _ => new DonutTemplate(20, 30),
            };
            Add(action, shape, source.Actor.Rotation, Activation(source));
            return;
        }
        if (source.EventHappened) return;
        if (rule.Kind == CrescentFateRuleKind.OctupleSwipe)
        {
            if (action == 47600)
            {
                Casts.RemoveAll(c => ReferenceEquals(c.Rule, rule));
                swipeFirstActivation = Activation(source, .55d);
            }
            else if (action == 47601)
            {
                var queue = Casts.Where(c => ReferenceEquals(c.Rule, rule)).ToArray();
                if (queue.Length >= 8) return;
                var activation = queue.Length == 0
                    ? swipeFirstActivation : queue[0].Activation.AddSeconds(queue.Length * 2.1d);
                if (queue.Length == 0 && activation <= now) activation = Activation(source, 7.6d);
                Casts.Add(new(++nextId, source, rule, action, source.Actor.Position, rotation, activation,
                    spell.StartedAt, Risky: queue.Length == 0, Danger: queue.Length == 0, AoeColor: queue.Length != 0));
            }
            return;
        }
        var isDouble = rule.Component == "Duobreath";
        if (isDouble ? action is not (50111 or 50112) : action != rule.Actions[0]) return;
        var firstActivation = Activation(source);
        if (firstActivation <= now) return;
        Casts.RemoveAll(c => ReferenceEquals(c.Rule, rule) && (!isDouble || c.Source.Actor.Id == source.Actor.Id));
        Add(action, rule.Shape!, rotation, firstActivation);
        if (isDouble)
        {
            Add(action == 50111 ? 50116u : 50115u, rule.Shape!, rotation + MathF.PI,
                firstActivation.AddSeconds(3.175d));
        }
        else
        {
            var step = 120f * (MathF.PI / 180f);
            if (action == 48629) step = -step;
            Add(rule.Actions[1], rule.Shape!, rotation + step,
                firstActivation.AddSeconds(action == 48629 ? 2.709d : 2.72d));
            Add(rule.Actions[2], rule.Shape!, rotation + 2f * step,
                firstActivation.AddSeconds(action == 48629 ? 5.446d : 5.49d));
        }

        void Add(uint pendingAction, GeometryTemplate shape, float direction, DateTime activation)
            => Casts.Add(new(++nextId, source, rule, pendingAction, source.Actor.Position, direction,
                activation, spell.StartedAt, shape));
    }

    private void DirectionEffect(CrescentFateRule rule, uint action, ulong source, uint sequence)
    {
        if (!rule.Actions.Contains(action)) return;
        if (rule.Kind == CrescentFateRuleKind.SortedTremor)
        {
            SortRule(rule);
            RemoveDirectionHead(rule);
            return;
        }
        if (rule.Kind == CrescentFateRuleKind.OctupleSwipe && action is not (47604 or 47605 or 47602)) return;
        if (!directionSequences.TryGetValue(rule, out var seen))
            directionSequences.Add(rule, seen = []);
        if (sequence != 0 && !seen.Add(sequence)) return;
        if (rule.Kind == CrescentFateRuleKind.OctupleSwipe)
        {
            RemoveDirectionHead(rule);
            MarkSwipeHead(rule);
        }
        else
        {
            Casts.RemoveAll(c => ReferenceEquals(c.Rule, rule) && c.Action == action && c.Source.Actor.Id == source);
            PruneDirectionCombo(rule);
        }
    }

    private void RemoveDirectionHead(CrescentFateRule rule)
    {
        var index = Casts.FindIndex(c => ReferenceEquals(c.Rule, rule));
        if (index >= 0) Casts.RemoveAt(index);
    }

    private void MarkSwipeHead(CrescentFateRule rule)
    {
        var index = Casts.FindIndex(c => ReferenceEquals(c.Rule, rule));
        if (index >= 0) Casts[index] = Casts[index] with { Risky = true, Danger = true, AoeColor = false };
    }

    private void PruneDirectionCombo(CrescentFateRule rule)
    {
        if (rule.Kind == CrescentFateRuleKind.OctupleSwipe)
        {
            var removed = false;
            while (Casts.FirstOrDefault(c => ReferenceEquals(c.Rule, rule)) is { } first
                && now > first.Activation.AddSeconds(1d))
            {
                RemoveDirectionHead(rule);
                removed = true;
            }
            if (removed) MarkSwipeHead(rule);
        }
        else if (rule.Kind == CrescentFateRuleKind.OrderedBreath)
            Casts.RemoveAll(c => ReferenceEquals(c.Rule, rule) && now > c.Activation.AddSeconds(.75d));
        else if (rule.Kind == CrescentFateRuleKind.RetainedCircle)
            Casts.RemoveAll(c => ReferenceEquals(c.Rule, rule) && now > c.Activation.AddSeconds(2.25d));
    }

    private void RemoveDirectionActor(ulong source, CrescentFateRule? only = null)
        => Casts.RemoveAll(c => c.Rule.Kind == CrescentFateRuleKind.OrderedBreath && c.Source.Actor.Id == source
            && (only == null || ReferenceEquals(c.Rule, only)));

    private IEnumerable<CrescentFateCast> VisibleDirectionCombo(CrescentFateRule rule)
    {
        if (rule.Kind == CrescentFateRuleKind.IceOrbs)
        {
            foreach (var actor in Actors.Values.Where(a => a.Actor.Oid == 0x4C80 && !a.Actor.Dead))
                yield return new(-((long)actor.Actor.Id + 1), actor, rule, 0, actor.Actor.Position, 0,
                    default, default, Danger: true);
            yield break;
        }
        if (rule.Kind == CrescentFateRuleKind.OrderedBreath) PruneDirectionCombo(rule);
        if (rule.Kind == CrescentFateRuleKind.OctupleSwipe) PruneDirectionCombo(rule);
        IEnumerable<CrescentFateCast> queue = Casts.Where(c => ReferenceEquals(c.Rule, rule));
        if (rule.Kind == CrescentFateRuleKind.SortedTremor) queue = queue.OrderBy(c => c.Activation);
        var limit = rule.Component == "Duobreath" ? int.MaxValue : 2;
        var i = 0;
        foreach (var cast in queue.Take(limit))
        {
            yield return rule.Kind == CrescentFateRuleKind.OctupleSwipe ? cast
                : cast with { Risky = i == 0, Danger = i == 0, AoeColor = i != 0 };
            ++i;
        }
    }
}
