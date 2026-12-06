using System.Numerics;

namespace MasterPlayer.Mechanics.Bozja;

// Both source components share reconstruction, but retain separate state and
// different resolution rules. Actor references deliberately survive destruction.
internal sealed class CrescentTinyGrowable(bool holy)
{
    private readonly List<BozjaActor> mages = [];
    private BozjaActor? orb;
    private Vector3? start;
    private Vector3? predicted;
    private Vector3? direct;
    private ulong startId;
    private DateTime activation;
    private DateTime clearAt;
    private float previousAngle;
    private float travel;
    private int direction;
    internal DateTime Activation => activation;

    internal void Initialize(IEnumerable<BozjaActor> actors, Vector3 center)
    {
        foreach (var actor in actors)
            if (actor.Actor.Oid == 0x4C6E && !actor.Destroyed && !actor.Actor.Dead) AddMage(actor, center);
    }

    internal void Created(BozjaActor actor, Vector3 center, DateTime now)
    {
        if (actor.Actor.Oid == 0x4C6E) AddMage(actor, center);
        else if (actor.Actor.Oid == (holy ? 0x4C71u : 0x4C6Fu)) StartOrb(actor, center, now);
    }

    private void AddMage(BozjaActor actor, Vector3 center)
    {
        if (mages.Any(a => a.Actor.Id == actor.Actor.Id)) return;
        if (mages.Count >= 4) mages.Clear();
        mages.Add(actor);
        mages.Sort((a, b) =>
        {
            var compare = Angle(a.Actor.Position, center).CompareTo(Angle(b.Actor.Position, center));
            return compare != 0 ? compare : a.Actor.Id.CompareTo(b.Actor.Id);
        });
    }

    internal void Start(BozjaActor actor, DateTime at)
    {
        var cast = actor.Cast!;
        if (cast.ActionId == 48306)
        {
            mages.Clear();
            Clear();
        }
        else if (cast.ActionId == (holy ? 48312u : 48311u) && !cast.EffectSeen)
        {
            direct = actor.Actor.Position with { Y = 0 };
            activation = at;
            clearAt = default;
        }
    }

    internal void Removed(ulong id, DateTime now)
    {
        mages.RemoveAll(a => a.Actor.Id == id);
        if (id == startId) clearAt = now.AddSeconds(.9d);
    }

    internal void Effect(uint action, DateTime now)
    {
        if (action != (holy ? 48312u : 48311u)) return;
        if (holy) Clear();
        else clearAt = now.AddSeconds(.9d);
    }

    private void Recover(IEnumerable<BozjaActor> actors, Vector3 center, DateTime now)
    {
        foreach (var actor in actors)
            if (actor.Actor.Oid == 0x4C6E && !actor.Destroyed && !actor.Actor.Dead) AddMage(actor, center);
        if (orb == null && actors.FirstOrDefault(a => a.Actor.Oid == (holy ? 0x4C71u : 0x4C6Fu)
            && !a.Destroyed && !a.Actor.Dead) is { } found) StartOrb(found, center, now);
    }

    private void StartOrb(BozjaActor actor, Vector3 center, DateTime now)
    {
        orb = actor;
        start = actor.Actor.Position with { Y = 0 };
        predicted = null;
        startId = actor.Actor.Id;
        activation = now.AddSeconds(15.5d);
        clearAt = default;
        previousAngle = Angle(actor.Actor.Position, center);
        travel = 0;
        direction = 0;
        // Source does not clear a previously authoritative directTarget here.
    }

    internal void Update(IEnumerable<BozjaActor> actors, Vector3 center, DateTime now)
    {
        Recover(actors, center, now);
        if (clearAt != default && now >= clearAt)
        {
            Clear();
            return;
        }
        if (orb != null && direction == 0)
        {
            var angle = Angle(orb.Actor.Position, center);
            var delta = angle - previousAngle;
            if (delta > MathF.PI) delta -= 2 * MathF.PI;
            else if (delta < -MathF.PI) delta += 2 * MathF.PI;
            previousAngle = angle;
            travel += delta;
            direction = travel > .05f ? 1 : travel < -.05f ? -1 : 0;
        }
        Predict();
    }

    internal Vector3? Target(IEnumerable<BozjaActor> actors, Vector3 center, DateTime now)
    {
        Recover(actors, center, now);
        if (direct is { } point) return point;
        Predict();
        return predicted;
    }

    private void Predict()
    {
        if (mages.Count != 4 || start == null || direction == 0) return;
        var index = mages.FindIndex(m => MathF.Abs(m.Actor.Position.X - start.Value.X) <= .5f
            && MathF.Abs(m.Actor.Position.Z - start.Value.Z) <= .5f);
        if (index >= 0) predicted = mages[(index + mages.Count - direction) % mages.Count].Actor.Position with { Y = 0 };
    }

    private static float Angle(Vector3 position, Vector3 center)
    {
        var angle = MathF.Atan2(position.X - center.X, position.Z - center.Z);
        var result = (MathF.PI - angle) % (2 * MathF.PI);
        return result < 0 ? result + 2 * MathF.PI : result;
    }

    private void Clear()
    {
        orb = null;
        start = predicted = direct = null;
        startId = 0;
        activation = clearAt = default;
        previousAngle = travel = 0;
        direction = 0;
    }
}
