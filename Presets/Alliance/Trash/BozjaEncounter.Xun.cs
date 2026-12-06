using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsXun => Definition.Key == "A34XunZiMengZi";
    internal bool HasXunDrawing => IsXun && Primary != null && !Completed;
    internal BozjaActor? XunMengZi { get; private set; }
    private List<BozjaActor>? xunMengCandidates;
    internal List<BozjaActor> XunLasers { get; } = [];
    internal DateTime XunLaserActivation { get; private set; }

    private void ClearXun()
    {
        XunMengZi = null;
        xunMengCandidates = null;
        ClearXunLasers();
    }

    private void ClearXunLasers()
    {
        XunLasers.Clear();
        XunLaserActivation = default;
    }

    private void UpdateXun()
    {
        if (IsXun && Primary != null && !Completed)
            XunMengZi ??= (xunMengCandidates ??= Actors.Values.Where(a => a.Actor.Oid == 0x3196).ToList()).FirstOrDefault();
    }

    private void XunStatus(BozjaActor actor, ReplayStatus status, bool gain)
    {
        if (!IsXun || !Active || !gain || status.Id != 2056) return;
        XunLasers.Add(actor);
        XunLaserActivation = Now.AddSeconds(6.6d);
    }

    private IEnumerable<BozjaAoe> XunVisible(BozjaRule rule)
    {
        if (!IsXun || rule.Component != "HighPoweredLaser" || XunLasers.Count == 0) yield break;
        var risky = Now > XunLaserActivation.AddSeconds(-1d);
        for (var i = 0; i < XunLasers.Count; ++i)
        {
            var actor = XunLasers[i];
            yield return new(new(-i - 1, rule, actor,
                DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position),
                actor.Actor.Rotation, XunLaserActivation), false, risky);
        }
    }

    private void XunEffect(BozjaActor caster, uint action)
    {
        if (!IsXun) return;
        if (action == 23560) HeavyEnergy.Remove(caster);
        if (action == 23561) ClearXunLasers();
    }

    internal IEnumerable<BozjaActor> XunDrawEnemies()
    {
        if (!HasXunDrawing) yield break;
        if (Primary is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } primary) yield return primary;
        if (XunMengZi is { Destroyed: false, Actor.Dead: false, Actor.Targetable: true } mengZi) yield return mengZi;
    }
}
