using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class NaldthalTrialCones
{
    internal static readonly BozjaRule Rule = new("HeavensTrialCone", [29645, 28960],
        BozjaRuleKind.SeekerIconBait, new FanTemplate(60, 2 * (15f * (MathF.PI / 180f))));
    internal List<BozjaRush> Baits { get; } = [];
    internal int NumCasts { get; private set; }

    internal void Effect(BozjaActor source, uint action, BozjaActor? target, ref long serial)
    {
        if (action == 29645 && target != null)
            Baits.Add(new(++serial, Rule, source, target, 0, default));
        else if (action == 28960)
        {
            Baits.Clear();
            ++NumCasts;
        }
    }

    internal IEnumerable<(BozjaCast Cast, bool Outline)> Visible(BozjaActor viewer)
    {
        foreach (var bait in Baits)
            if (!bait.Source.Actor.Dead)
                yield return (BozjaEncounter.HornView(bait), bait.Target.Actor.Id == viewer.Actor.Id);
    }

    internal bool Interesting(BozjaActor actor)
        => Baits.Any(b => !b.Source.Actor.Dead && ReferenceEquals(b.Target, actor));

    internal IEnumerable<BozjaHint> Hints(BozjaActor viewer, IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        var active = Baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Any(b => b.Target.Actor.Id == viewer.Actor.Id
            && Alive(members).Any(p => p.Actor.Actor.Id != b.Target.Actor.Id
                && BozjaEncounter.HornView(b).Contains(p.Actor.Actor.Position))))
            yield return new("Bait away from raid!");
        if (active.Any(b => b.Target.Actor.Id != viewer.Actor.Id
            && BozjaEncounter.HornView(b).Contains(viewer.Actor.Position)))
            yield return new("GTFO from baited aoe!");
    }

    internal IEnumerable<BozjaZone> Navigation(BozjaActor viewer, IReadOnlyList<(int Slot, BozjaActor Actor)> members)
    {
        foreach (var bait in Baits.Where(b => !b.Source.Actor.Dead))
        {
            var cast = BozjaEncounter.HornView(bait);
            if (!ReferenceEquals(bait.Target, viewer))
                yield return new($"naldthal/trial/{bait.Generation}", Rule.Component, default, cast.Shape, cast.Origin, cast.Rotation);
            else if (!ReferenceEquals(bait.Source, bait.Target))
                foreach (var (slot, member) in Alive(members))
                {
                    if (ReferenceEquals(member, viewer)) continue;
                    var delta = member.Actor.Position - cast.Origin;
                    yield return new($"naldthal/trial/{bait.Generation}/{slot}", Rule.Component, default,
                        new FanTemplate(100, ((FanTemplate)Rule.Shape!).AngleRadians), cast.Origin, MathF.Atan2(delta.X, delta.Z));
                }
        }
    }

    private static IEnumerable<(int Slot, BozjaActor Actor)> Alive(IReadOnlyList<(int Slot, BozjaActor Actor)> members)
        => members.Where(p => p.Slot is >= 0 and < 64 && !p.Actor.Actor.Dead);

    internal void Clear()
    {
        Baits.Clear();
        NumCasts = 0;
    }
}
