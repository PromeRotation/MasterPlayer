using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentMolt
{
    internal List<SuperiorFlightAoe> Aoes { get; } = [];
    internal List<(Vector3 Position, GeometryTemplate? Shape, bool Knockback, DateTime Activation)> Pending { get; } = [];
    internal (Vector3 Origin, DateTime Activation)? Knockback { get; private set; }
    private bool first = true;
    private static readonly GeometryTemplate donut = new DonutTemplate(7, 50);
    private static readonly GeometryTemplate cross = new DungeonCrossTemplate(50, 7.5f);

    internal void Start(uint action, Vector3 casterPosition, Vector3 location, float rotation, DateTime now, float remaining)
    {
        if (action is 41377 or 41374 or 41379)
        {
            float[] delays = first ? [16.1f, 18.4f, 20.8f, 23.2f] : [14.9f, 15.3f, 22.1f, 22.5f];
            var delay = Pending.Count < 4 ? delays[Pending.Count] : 0;
            Pending.Add((casterPosition with { Y = 0 }, action == 41377 ? cross : action == 41374 ? donut : null,
                action == 41379, now.AddSeconds(remaining + (double)delay)));
            if (Pending.Count == 4) first = false;
        }
        else if (action is 42034 or 42032)
            Aoes.Add(new(action == 42034 ? cross : donut, location with { Y = 0 }, rotation, now.AddSeconds(remaining)));
    }

    internal void Activate(Vector3 source, BozjaActor? target, IReadOnlyList<BozjaActor> husks)
    {
        if (Pending.Count == 0 || target == null) return;
        var position = target.Actor.Position with { Y = 0 };
        (Vector3 Position, GeometryTemplate? Shape, bool Knockback, DateTime Activation) mechanic = default;
        for (var i = 0; i < Pending.Count; ++i)
        {
            var item = Pending[i];
            if (!Near(item.Position, source)) continue;
            Pending[i] = item with { Position = position };
            if (mechanic == default) mechanic = Pending[i];
        }
        if (mechanic.Knockback)
            Knockback = (DungeonEncounter.QuantizedDungeonPosition(position), mechanic.Activation);
        else
        {
            var husk = husks.FirstOrDefault(h => Near(h.Actor.Position, position));
            if (husk == null) return;
            // Preserve the source null-shape record for an unmatched mapping.
            // Its public output is diagnosed, rather than inventing a shape.
            Aoes.Add(new(mechanic.Shape!, DungeonEncounter.QuantizedDungeonPosition(position), husk.Actor.Rotation, mechanic.Activation));
            if (Aoes.Count == 2 && Aoes[0].Activation > Aoes[1].Activation)
                (Aoes[0], Aoes[1]) = (Aoes[1], Aoes[0]);
        }
        var index = Pending.FindIndex(p => Near(p.Position, position));
        if (index >= 0) Pending.RemoveAt(index);
    }

    internal void Finish(uint action)
    {
        if (action == 41397) Knockback = null;
        if (Aoes.Count != 0 && action is 42035 or 42033 or 42034 or 42032) Aoes.RemoveAt(0);
    }

    internal string? Order => Knockback is { } kb && Aoes.Count != 0
        ? Aoes[0].Activation > kb.Activation ? "Order: Knockback -> AOE" : "Order: AOE -> Knockback"
        : null;
    internal string? InputError => Aoes.Any(a => a.Shape == null)
        ? "Molt ActivateHusk未匹配原预测；源产生空形状，保留队列并暂停该形状输出"
        : null;

    private static bool Near(Vector3 a, Vector3 b)
        => MathF.Abs(a.X - b.X) <= 1 && MathF.Abs(a.Z - b.Z) <= 1;
}
