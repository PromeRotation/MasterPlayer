using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentAlgolDrawIn
{
    internal static readonly GeometryTemplate LongCone = new FanTemplate(60, 2f * (15f * (MathF.PI / 180f)));
    internal static readonly GeometryTemplate ShortCone = new FanTemplate(30, 2f * (15f * (MathF.PI / 180f)));
    internal static readonly GeometryTemplate HintCone = new FanTemplate(30, 2f * (22.5f * (MathF.PI / 180f)));
    internal static readonly GeometryTemplate SafeCone = new FanTemplate(12, 2f * (15f * (MathF.PI / 180f)));
    private const float DEFAULT_STEP = -15f * (MathF.PI / 180f);
    internal CrescentDisplacement? Normal { get; private set; }
    internal CrescentDisplacement? Spinning { get; private set; }
    internal float Step { get; private set; }
    private float initial;
    private float last;
    private DateTime expires;
    private bool ending;
    internal int NumCasts { get; private set; }
    internal bool MissingEffectRotation { get; private set; }
    internal float EffectiveStep => Step == 0 ? DEFAULT_STEP : Step;

    internal void Start(BozjaActor actor, DateTime activation)
    {
        var cast = actor.Cast!;
        if (cast.EffectSeen) return;
        if (cast.ActionId == 0xBBE8)
            Normal = new(actor.Actor.Position with { Y = 0 }, 12, activation, LongCone, cast.Rotation ?? 0, actor.Actor.Id, 1);
        if (cast.ActionId != 0xBBF1) return;
        initial = last = cast.Rotation ?? 0;
        Step = 0;
        ending = false;
        MissingEffectRotation = false;
        activation = activation.AddSeconds(.2d);
        expires = activation.AddSeconds(.75d);
        Spinning = new(actor.Actor.Position with { Y = 0 }, 12, activation, ShortCone, initial, actor.Actor.Id, 1);
    }

    internal void Finish(uint action, ulong actor)
    {
        if (action == 0xBBE8 && Normal?.Actor == actor) Normal = null;
    }

    internal void Effect(BozjaActor actor, uint action, ushort? rotationInt, ulong primary, DateTime now)
    {
        if (action == 0xBBE8)
        {
            Normal = null;
            ++NumCasts;
        }
        if (action == 0xBBF3) ending = true;
        if (action != 0xBBF2) return;
        ++NumCasts;
        if (rotationInt is not { } raw)
        {
            // A legacy recording has no authoritative sweep direction.
            // Withdraw the stale prediction rather than substituting Actor rotation.
            Spinning = null;
            MissingEffectRotation = true;
            return;
        }
        MissingEffectRotation = false;
        var rotation = raw * (float)(1d / 65535 * 2 * Math.PI) - MathF.PI;
        if (ending && MathF.Abs(Normalized(rotation - initial)) <= 2f * (MathF.PI / 180f))
        {
            ClearSpin();
            return;
        }
        var step = Normalized(rotation - last);
        var degrees = step * (180f / MathF.PI);
        if (MathF.Abs(degrees) is >= 5f and <= 30f) Step = step;
        last = rotation;
        expires = now.AddSeconds(.75d);
        Spinning = new(actor.Actor.Position with { Y = 0 }, 12, now.AddSeconds(.2d), ShortCone,
            rotation + EffectiveStep, primary, 1);
    }

    private static float Normalized(float value)
    {
        // Angle.Normalized keeps both endpoints of [-pi, pi].
        while (value < -MathF.PI) value += 2 * MathF.PI;
        while (value > MathF.PI) value -= 2 * MathF.PI;
        return value;
    }

    internal void Destroyed(ulong actor, ulong primary)
    {
        if (Normal?.Actor == actor) Normal = null;
        if (actor == primary) ClearSpin();
    }

    internal void Prune(DateTime now)
    {
        if (Normal is { } normal && now > normal.Activation.AddSeconds(.5d)) Normal = null;
        if (Spinning != null && now > expires) ClearSpin();
    }

    private void ClearSpin()
    {
        Spinning = null;
        expires = default;
        ending = false;
        Step = 0;
    }

    internal IEnumerable<CrescentDisplacement> Sources(DateTime now)
    {
        Prune(now);
        return new[] { Normal, Spinning }.OfType<CrescentDisplacement>().OrderBy(s => s.Activation);
    }
}
