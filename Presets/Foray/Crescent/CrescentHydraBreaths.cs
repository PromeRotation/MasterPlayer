using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentHydraBreaths
{
    internal readonly record struct Step(uint Action, float Rotation, DateTime Activation, ulong Actor);
    private readonly List<float> recorded = [];
    private readonly List<Step> steps = [];
    private bool recording;
    private static readonly GeometryTemplate shape = new FanTemplate(30, 2f * (60f * (MathF.PI / 180f)));
    internal int NumCasts { get; private set; }
    internal IReadOnlyList<Step> Steps => steps;

    internal void Start(BozjaActor actor, DateTime activation)
    {
        var cast = actor.Cast!;
        if (cast.ActionId == 0xB86D && !cast.EffectSeen)
        {
            if (!recording) recorded.Clear();
            steps.Clear();
            recording = true;
            return;
        }
        if (cast.ActionId == 0xB86C && !cast.EffectSeen)
        {
            if (!recording)
            {
                recorded.Clear();
                steps.Clear();
                recording = true;
            }
            if (recorded.Count < 6) recorded.Add(cast.Rotation ?? 0);
            return;
        }
        if (cast.ActionId is not (0xC5F1 or 0xC5F2 or 0xC5F3)) return;
        var index = steps.FindIndex(step => step.Action == cast.ActionId);
        if (index < 0 && steps.Count != 0) index = 0;
        if (index < 0) return;
        steps[index] = steps[index] with
        {
            Rotation = cast.Rotation ?? 0, Activation = activation, Actor = actor.Actor.Id,
        };
        steps.Sort((left, right) => left.Activation.CompareTo(right.Activation));
    }

    internal void Effect(uint action, float primaryRotation, DateTime now)
    {
        if (action == 0xB86D)
        {
            recording = false;
            steps.Clear();
            if (recorded.Count == 6)
            {
                var first = now.AddSeconds(1.03d);
                for (var i = 0; i < recorded.Count; ++i)
                {
                    var rotation = recorded[i];
                    var relative = rotation - primaryRotation;
                    while (relative < -MathF.PI) relative += 2 * MathF.PI;
                    while (relative > MathF.PI) relative -= 2 * MathF.PI;
                    uint next;
                    if (MathF.Abs(relative) < 30f * (MathF.PI / 180f)) next = 0xC5F1;
                    else if (relative < 0) next = 0xC5F2;
                    else next = 0xC5F3;
                    steps.Add(new(next, rotation, first.AddSeconds(i * 2.06d), 0));
                }
            }
            return;
        }
        if (action is not (0xC5F1 or 0xC5F2 or 0xC5F3)) return;
        var index = steps.FindIndex(step => step.Action == action && step.Activation <= now.AddSeconds(.75d));
        if (index < 0 && steps.Count != 0) index = 0;
        if (index >= 0) steps.RemoveAt(index);
        ++NumCasts;
    }

    internal void Prune(DateTime now) => steps.RemoveAll(step => now > step.Activation.AddSeconds(1d));

    internal IEnumerable<SuperiorFlightAoe> Visible(System.Numerics.Vector3 center, DateTime now)
    {
        Prune(now);
        if (steps.Count == 0) yield break;
        var deadline = steps[0].Activation.AddSeconds(2.2d);
        foreach (var step in steps)
        {
            var risky = step.Activation <= deadline;
            yield return new(shape, center, step.Rotation, step.Activation, risky) { Danger = risky };
        }
    }
}
