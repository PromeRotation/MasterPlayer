using System.Numerics;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed class ForkedSwordDance
{
    private static readonly GeometryTemplate SHAPE = new RectangleTemplate(20, 60);
    private readonly List<(ulong Actor, Vector3 Position, float Rotation)> markers = [];
    private readonly List<SuperiorFlightAoe> preview = [];
    private readonly List<SuperiorFlightAoe> slashes = [];
    private readonly List<SuperiorFlightAoe> displayed = [];
    private readonly List<SuperiorFlightAoe> navigation = [];
    private readonly Dictionary<SuperiorFlightAoe, SuperiorFlightAoe> views = [];
    private SuperiorFlightAoe? first;
    private bool previewReady;
    private int resolved;

    internal bool FirstActive { get; private set; }
    internal IReadOnlyList<SuperiorFlightAoe> Displayed => displayed;
    internal IReadOnlyList<SuperiorFlightAoe> Navigation => navigation;

    internal void Animation(ulong actor, uint oid, Vector3 position, float rotation, uint state, DateTime now, Vector3 center)
    {
        if (oid != 0x1EC033 || state != 0x00010002 || markers.Any(m => m.Actor == actor)) return;
        markers.Add((actor, position, rotation));
        if (markers.Count < 4) return;
        previewReady = true;
        preview.Clear();
        for (var i = 0; i < 4; ++i)
        {
            var marker = markers[i];
            preview.Add(new(SHAPE, i == 0 ? center : marker.Position,
                i == 0 ? MathF.PI : marker.Rotation, now.AddSeconds(6.4 + 2.5 * i)));
        }
        markers.Clear();
        slashes.Clear();
        views.Clear();
        slashes.AddRange(preview.Take(3));
    }

    internal void Start(uint action, Vector3 position, float rotation, DateTime activation)
    {
        if (action == 49609)
        {
            slashes.Clear();
            views.Clear();
            preview.Clear();
            previewReady = false;
            resolved = 0;
            FirstActive = true;
            // The source deliberately keeps incomplete markers across this cast.
        }
        else if (action == 49614 && !previewReady)
            slashes.Add(new(SHAPE, position, rotation + MathF.PI, activation));
    }

    internal void Finish(uint action)
    {
        if (action != 49614) return;
        if (slashes.Count != 0) slashes.RemoveAt(0);
        ++resolved;
        FirstActive = false;
        if (previewReady && resolved == 1 && preview.Count >= 4)
            slashes.Add(preview[3]);
    }

    internal void Update(Vector3 center)
    {
        displayed.Clear();
        navigation.Clear();
        if (FirstActive && !previewReady)
        {
            if (first == null || first.Origin != center)
                first = new(SHAPE, center, MathF.PI, default) { Danger = true };
            displayed.Add(first);
            navigation.Add(first);
        }
        for (var i = 0; i < slashes.Count; ++i)
        {
            var slash = slashes[i];
            navigation.Add(slash);
            if (slashes.Count >= 4 && i == slashes.Count - 1) continue;
            if (!views.TryGetValue(slash, out var view))
                views.Add(slash, view = new(slash.Shape, slash.Origin, slash.Rotation, slash.Activation));
            view.Risky = view.Danger = i == 0;
            displayed.Add(view);
        }
    }
}
