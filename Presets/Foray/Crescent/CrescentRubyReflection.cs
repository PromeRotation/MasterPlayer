using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class CrescentRubyReflection
{
    private sealed class Batch(DateTime created)
    {
        internal readonly DateTime Created = created;
        internal readonly HashSet<string> Tokens = [];
    }
    private readonly List<Batch> batches = [];
    private Batch? current;
    private readonly HashSet<string> edge = [];
    private readonly List<(DateTime Activation, SuperiorFlightAoe[] Aoes)> zones = [];
    private static readonly GeometryTemplate cell = new RectangleTemplate(10, 10);
    internal int NumCasts { get; private set; }
    internal IEnumerable<SuperiorFlightAoe> Visible => zones.SelectMany(zone => zone.Aoes);

    internal void Start(uint action, DateTime now)
    {
        if (action != 0xBC98) return;
        current = new(now);
        batches.Add(current);
        if (batches.Count > 8) batches.RemoveAt(0);
        edge.Clear();
        zones.Clear();
    }

    internal void Timeline(BozjaActor actor, ushort id, Vector3 center)
    {
        if (actor.Actor.Oid != 0x4C50 || id != 0x2489) return;
        var position = actor.Actor.Position;
        var col = (int)MathF.Floor((position.X + 25f - center.X) / 10f + .5f);
        var row = (int)MathF.Floor((position.Z + 25f - center.Z) / 10f + .5f);
        if (col is < 1 or > 4 || row is < 1 or > 4) return;
        var dx = position.X - center.X - (col - 2.5f) * 10f;
        var dz = position.Z - center.Z - (row - 2.5f) * 10f;
        if (MathF.Max(MathF.Abs(dx), MathF.Abs(dz)) < 2.9f) return;
        var token = $"{col}{row}{CrescentRubyTables.VecToDir(dx, dz)}";
        edge.Add(token);
        current?.Tokens.Add(token);
    }

    internal void Animation(BozjaActor actor, uint state, Vector3 center, DateTime now)
    {
        var anim = state & 0xFFF;
        int kind;
        if (actor.Actor.Oid == 0x1EC045 && anim == 2) kind = 0;
        else if (actor.Actor.Oid == 0x1EC046 && anim is 0x20 or 0x200 or 20 or 200)
            kind = anim is 0x20 or 20 ? 1 : 3;
        else return;
        // Preserve the source's two separate backwards scans: the second
        // scan can reach an older nonempty batch without another age check.
        var index = batches.Count - 1;
        while (index >= 0 && (now - batches[index].Created).TotalSeconds > 15d) --index;
        while (index >= 0 && batches[index].Tokens.Count == 0) --index;
        var tokens = (index >= 0 ? batches[index].Tokens : edge).ToArray();
        edge.Clear();
        edge.UnionWith(tokens);
        var cells = CrescentRubyTables.Select(kind, actor.Actor.Rotation, edge);
        if (cells.Length == 0) return;
        zones.Add((now, cells.Select(value => new SuperiorFlightAoe(cell,
            center + new Vector3((value / 10 - 2.5f) * 10f, 0, (value % 10 - 2.5f) * 10f),
            0, now) { Danger = true }).ToArray()));
        ++NumCasts;
    }

    internal void Update(DateTime now)
        => zones.RemoveAll(zone => now > zone.Activation.AddSeconds(15d));
}
