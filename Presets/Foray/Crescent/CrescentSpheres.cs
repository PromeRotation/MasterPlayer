using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentSpheres
{
    internal List<BozjaActor> Neutral { get; } = [];
    internal List<BozjaActor> Stone { get; } = [];
    internal List<BozjaActor> Wind { get; } = [];
    internal List<(ulong Actor, SuperiorFlightAoe Aoe)> Pending { get; } = [];
    private static readonly GeometryTemplate circle = new CircleTemplate(15);

    internal void Created(BozjaActor actor)
    {
        if (actor.Actor.Oid == 0x46CD) Neutral.Add(actor);
    }

    internal void Status(BozjaActor actor, ushort extra, DateTime? holyActivation)
    {
        if (extra is 0x224 or 0x225)
        {
            (extra == 0x224 ? Wind : Stone).Add(actor);
            Neutral.Remove(actor);
        }
        if (Neutral.Count == 4 && holyActivation is { } clock)
        {
            AddNeutral(clock.AddSeconds(2.6d));
        }
    }

    private void AddNeutral(DateTime activation)
    {
        foreach (var actor in Neutral) Add(actor, activation);
        Neutral.Clear();
    }

    private void Add(BozjaActor actor, DateTime activation)
        => Pending.Add((actor.Actor.Id, new(circle,
            DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), 0, activation)));

    internal void Start(uint action, Vector3 position, float rotation, DateTime activation, DateTime holyDelayedActivation)
    {
        if (action == 41284 && Neutral.Count == 4)
            AddNeutral(holyDelayedActivation);
        if (action is not (41287 or 41292 or 41289 or 41293)) return;
        var list = action is 41287 or 41292 ? Wind : Stone;
        for (var i = list.Count - 1; i >= 0; --i)
        {
            var actor = list[i];
            var delta = actor.Actor.Position - position;
            var lengthSquared = delta.X * delta.X + delta.Z * delta.Z;
            var length = MathF.Sqrt(lengthSquared);
            var normalized = length > 0 ? delta * (1f / length) : default;
            var (sin, cos) = Math.SinCos(rotation);
            if (lengthSquared <= 40f * 40f
                && normalized.X * (float)sin + normalized.Z * (float)cos >= (float)Math.Cos(30f * (MathF.PI / 180f)))
            {
                Add(actor, activation.AddSeconds(2.4d));
                list.RemoveAt(i);
            }
            if (i == 0)
            {
                var values = Pending.ToArray();
                BozjaEncounter.SortActivations(values, 0, values.Length - 1, p => p.Aoe.Activation);
                Pending.Clear();
                Pending.AddRange(values);
            }
        }
    }

    internal void Finish(uint action, ulong caster)
    {
        if (action is not (41295 or 41296 or 41294)) return;
        var index = Pending.FindIndex(p => p.Actor == caster);
        if (index >= 0) Pending.RemoveAt(index);
    }

    internal IEnumerable<SuperiorFlightAoe> Visible
    {
        get
        {
            if (Pending.Count == 0) return [];
            var first = Pending[0].Aoe.Activation;
            if (Pending.Count > 3 && (Pending[3].Aoe.Activation - first).TotalSeconds > .5d)
                for (var i = 0; i < 2; ++i) Pending[i].Aoe.Danger = true;
            return Pending.TakeWhile(p => p.Aoe.Activation < first.AddSeconds(2.4d)).Select(p => p.Aoe);
        }
    }
}
