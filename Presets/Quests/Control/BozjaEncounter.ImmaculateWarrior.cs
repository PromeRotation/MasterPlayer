using System.Numerics;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsImmaculateWarrior => Definition.Key == "ImmaculateWarrior";
    internal int ImmaculateFireCount { get; private set; }
    internal DateTime ImmaculateFireTimeout { get; private set; } = DateTime.MaxValue;
    internal SuperiorFlightVoidzone ImmaculateFire { get; } = new(17188, 0x29E5, 5, .25d);

    private void ClearImmaculateWarrior()
    {
        ImmaculateFireCount = 0;
        ImmaculateFireTimeout = DateTime.MaxValue;
        ImmaculateFire.Clear();
    }

    private void ResetImmaculateBaits()
    {
        Casts.RemoveAll(c => c.Rule.Component == "SanctifiedFireII");
        ImmaculateFireCount = 0;
        ImmaculateFireTimeout = DateTime.MaxValue;
    }

    private void ImmaculateCreated(BozjaActor actor, BozjaRule rule)
    {
        if (IsImmaculateWarrior && rule.Component == "FireVoidzone") ImmaculateFire.Created(actor);
        if (IsImmaculateWarrior && rule.Component == "SanctifiedFireII" && actor.Actor.Oid == 0x29E5
            && ++ImmaculateFireCount >= 3)
            ResetImmaculateBaits();
    }

    private void ImmaculateIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (!Active || !IsImmaculateWarrior || icon != 23 || Primary == null) return;
        var rule = Definition.Rules.Single(r => r.Component == "SanctifiedFireII");
        Casts.Add(new(++serial, rule, Primary, default, 0, Now.AddSeconds(5.1d))
        {
            Target = Actors.GetValueOrDefault(target) ?? actor,
        });
        ImmaculateFireTimeout = Now.AddSeconds(10d);
    }

    private bool StartImmaculate(BozjaActor actor, BozjaRule rule)
    {
        if (!IsImmaculateWarrior || rule.Component != "FireVoidzone") return false;
        ImmaculateFire.Start(actor.Cast!.ActionId, actor, Activation(actor));
        return true;
    }

    private bool FinishImmaculate(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (!IsImmaculateWarrior || rule.Component != "FireVoidzone") return false;
        if (actor.NativeNpc && spell.ActionId == 17188)
        {
            ImmaculateFire.Finish(spell.ActionId, actor.Actor.Id);
        }
        return true;
    }

    private void ImmaculateEffect(BozjaActor caster, uint action, ulong target, Vector3? position)
    {
        if (!IsImmaculateWarrior || action != 17188) return;
        var origin = Actors.GetValueOrDefault(target)?.Actor.Position ?? position ?? default;
        ImmaculateFire.Effect(action, origin with { Y = 0 }, Now);
    }

    private void UpdateImmaculateWarrior()
    {
        if (!IsImmaculateWarrior || !Active) return;
        // SanctifiedFireII overrides Update without invoking BaitAwayIcon:
        // dead targets remain; only the timeout and third Created reset it.
        if (Now > ImmaculateFireTimeout && Casts.Any(c => c.Rule.Component == "SanctifiedFireII"))
            ResetImmaculateBaits();
        ImmaculateFire.Update(Actors.Values);
        if (ControlEnemies(0x29E0).All(a => a.Actor.Dead || a.Destroyed))
        {
            Active = false;
            Completed = true;
            Casts.Clear();
            ClearImmaculateWarrior();
        }
    }

    private IEnumerable<BozjaAoe> ImmaculateVisible(BozjaRule rule)
    {
        if (!IsImmaculateWarrior || rule.Component != "FireVoidzone") yield break;
        var index = 0;
        var aoes = ImmaculateFire.Visible(Actors);
        if (ImmaculateFire.Error is { } error) throw new InvalidOperationException(error);
        foreach (var aoe in aoes)
        {
            yield return new(new(++index, rule, Primary!, aoe.Origin, aoe.Rotation, aoe.Activation), false, true);
        }
    }

    internal int ImmaculateTargetPriority(BozjaActor viewer, ReplayActorState actor)
        => actor.TargetId == viewer.Actor.Id ? 1 : 0;
}
