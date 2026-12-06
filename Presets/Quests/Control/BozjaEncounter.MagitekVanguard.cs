using System.Numerics;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsMagitekVanguard => Definition.Key == "MagitekVanguard";
    internal BozjaDelubrumTimeline? VanguardTimeline { get; private set; }
    internal List<BozjaVanguardMine> VanguardMines { get; } = [];
    internal int VanguardSelfDetonates { get; private set; }
    private readonly List<BozjaRule> vanguardRules = [];

    private void ClearVanguard()
    {
        VanguardTimeline?.Stop();
        VanguardTimeline = null;
        vanguardRules.Clear();
        VanguardMines.Clear();
        VanguardSelfDetonates = 0;
    }

    private void BeginVanguard()
    {
        if (!IsMagitekVanguard) return;
        VanguardTimeline = new(this);
        VanguardTimeline.Begin();
    }

    internal void ActivateVanguard(string component)
    {
        var rule = Definition.Rules.Single(r => r.Component == component);
        vanguardRules.Add(rule);
        if (component == "MagitekTurret") VanguardMines.Clear();
        if (component == "MagitekSelfDetonate") VanguardSelfDetonates = 0;
        foreach (var actor in Actors.Values)
        {
            if (actor.Cast != null) Start(actor, rule);
            if (component == "MagitekTurret" && actor.ObservedTether.Id != 0)
                VanguardTether(actor, actor.ObservedTether);
        }
    }

    private bool StartVanguard(BozjaActor actor, BozjaRule rule)
    {
        if (!IsMagitekVanguard || rule.Component != "MagitekSelfDetonate") return false;
        ++VanguardSelfDetonates;
        return true;
    }

    private void VanguardTether(BozjaActor actor, (uint Id, ulong Target) tether)
    {
        if (Active && IsMagitekVanguard && vanguardRules.Any(r => r.Component == "MagitekTurret")
            && tether.Id == 54 && Actors.GetValueOrDefault(tether.Target) is { } target)
            VanguardMines.Add(new(++serial, actor, target, Now));
    }

    private void VanguardRemoveMine(BozjaActor actor)
    {
        var first = VanguardMines.FindIndex(m => ReferenceEquals(m.Source, actor));
        if (first >= 0) VanguardMines.RemoveAt(first);
    }

    private void VanguardEffect(BozjaActor actor, uint action)
    {
        if (!Active || !IsMagitekVanguard) return;
        if (action == 8122) VanguardRemoveMine(actor);
        if (action == 9169 && vanguardRules.Any(r => r.Component == "MagitekSelfDetonate")) ++VanguardSelfDetonates;
    }

    private IEnumerable<BozjaAoe> VanguardVisible(BozjaActor? viewer, BozjaRule rule)
    {
        if (!IsMagitekVanguard || viewer == null || rule.Component != "MagitekTurret") yield break;
        foreach (var mine in VanguardMines)
        {
            if (!ReferenceEquals(mine.Target, viewer)) continue;
            var delta = mine.Target.Actor.Position - mine.Source.Actor.Position;
            delta.Y = 0;
            var distance = Math.Clamp(12 - (float)(Now - mine.Tethered).TotalSeconds, 0, 8) * 3;
            var squared = delta.X * delta.X + delta.Z * delta.Z;
            var projected = squared > distance * distance ? delta * (1f / MathF.Sqrt(squared)) * distance : delta * .9f;
            var point = (mine.Source.Actor.Position with { Y = 0 }) + projected;
            yield return new(new(mine.Generation, rule, mine.Source, point, 0, mine.Tethered.AddSeconds(12d)), false, true);
        }
    }

    internal int VanguardTargetPriority(BozjaActor viewer, ReplayActorState actor)
    {
        if (actor.Oid == 0x1A52) return 1;
        return actor.TargetId == viewer.Actor.Id ? 2 : 0;
    }
}
