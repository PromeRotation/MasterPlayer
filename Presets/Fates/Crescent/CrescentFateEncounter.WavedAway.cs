using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Fates;

internal sealed partial class CrescentFateEncounter
{
    private readonly List<CrescentFateWaveLine> waveLines = [];
    private readonly List<CrescentFateWaveSet> waveSets = [];
    private readonly List<CrescentFateCast> waveDisplay = [];
    private bool waveDirty;
    private DateTime waveGoalNextEval;
    private CrescentFateCast[] waveGoals = [];

    private void StartWaves(CrescentFateActor actor, CrescentFateRule rule)
    {
        if (actor.Cast!.ActionId != 47387) return;
        var (sin, cos) = Math.SinCos(actor.Actor.Rotation);
        var direction = new Vector3(-(float)cos, 0, (float)sin) * 5f;
        var rotation = MathF.Atan2((float)sin, (float)cos);
        var right = Add(direction);
        var left = Add(-direction);
        waveSets.Add(new(right, left, actor.Actor.Id));
        waveDirty = true;

        CrescentFateWaveLine Add(Vector3 step)
        {
            var origin = actor.Actor.Position + step + step * .5f;
            var cast = new CrescentFateCast(++nextId, actor, rule, 47387, origin, rotation,
                Activation(actor), actor.Cast.StartedAt);
            var line = new CrescentFateWaveLine(cast, step);
            waveLines.Add(line);
            return line;
        }
    }

    private void FinishWaves(ulong source, uint action)
    {
        if (action != 47387) return;
        var set = waveSets.Find(w => w.Source == source);
        if (set == null) return;
        set.Started = true;
        waveDirty = true;
    }

    private void EffectWaves(CrescentFateActor actor, uint action)
    {
        if (action is not (47387 or 47388)) return;
        var index = waveLines.FindIndex(line =>
        {
            var origin = actor.Actor.Position + line.Advance * .5f;
            return MathF.Abs(line.Cast.Origin.X - origin.X) <= 1
                && MathF.Abs(line.Cast.Origin.Z - origin.Z) <= 1;
        });
        if (index < 0) return;
        var line = waveLines[index];
        line.Cast = line.Cast with { Origin = actor.Actor.Position + line.Advance * .5f + line.Advance,
            Activation = now.AddSeconds(2d) };
        --line.Left;
        if (line.Left <= 0)
        {
            waveLines.RemoveAt(index);
            waveSets.RemoveAll(w => (ReferenceEquals(w.Right, line) || ReferenceEquals(w.Left, line))
                && !waveLines.Contains(w.Right) && !waveLines.Contains(w.Left));
        }
        waveDirty = true;
    }

    private void UpdateWaves()
    {
        if (!waveDirty) return;
        waveDirty = false;
        waveDisplay.Clear();
        foreach (var line in waveLines)
        {
            if (line.Left < 2) continue;
            waveDisplay.Add(line.Cast with { Id = ++nextId,
                Origin = DungeonEncounter.QuantizedDungeonPosition(line.Cast.Origin + line.Advance),
                Activation = (line.Cast.Activation > now ? line.Cast.Activation : now).AddSeconds(2d),
                Risky = false, AoeColor = true });
        }
        foreach (var line in waveLines)
        {
            var risky = waveSets.Find(w => ReferenceEquals(w.Right, line) || ReferenceEquals(w.Left, line))?.Started ?? true;
            waveDisplay.Add(line.Cast with { Id = ++nextId,
                Origin = DungeonEncounter.QuantizedDungeonPosition(line.Cast.Origin),
                Risky = risky, Danger = risky, AoeColor = !risky });
        }
    }

    internal float WaveGoalScore(Vector3 point)
    {
        var score = 0f;
        foreach (var cast in Casts.Where(c => c.Rule.Kind == CrescentFateRuleKind.StormWaveStart))
        {
            var (sin, cos) = Math.SinCos(cast.Rotation);
            var offset = new Vector3(-(float)cos, 0, (float)sin);
            if (DungeonSourceGeometry.Contains(cast.Shape!, cast.Origin + offset, cast.Rotation, point)
                || DungeonSourceGeometry.Contains(cast.Shape!, cast.Origin - offset, cast.Rotation, point))
                score += 100;
        }
        return score;
    }

    internal CrescentFateCast[] WaveGoals(float y)
    {
        if (Definition.Name != "WavedAway") return [];
        if (now < waveGoalNextEval) return waveGoals;
        waveGoalNextEval = now.AddSeconds(.5d);
        waveGoals = [];
        var source = Casts.FirstOrDefault(c => c.Rule.Kind == CrescentFateRuleKind.StormWaveStart);
        if (source == null) return waveGoals;
        // Match the existing strong-goal consumer's finite score raster, cutoff,
        // fill-ratio rejection and component limit, using MP-owned geometry.
        var radius = Math.Clamp(Radius, 5, 60);
        var half = (int)MathF.Ceiling(radius / .5f);
        var width = 2 * half + 1;
        var scores = new float[width * width];
        var max = 0f;
        for (var z = 0; z < width; ++z)
            for (var x = 0; x < width; ++x)
            {
                var dx = (x - half) * .5f;
                var dz = (z - half) * .5f;
                if (dx * dx + dz * dz > radius * radius) continue;
                var score = WaveGoalScore(new(Center.X + dx, y, Center.Z + dz));
                scores[z * width + x] = score;
                max = MathF.Max(max, score);
            }
        if (max < 100) return waveGoals;
        var filled = scores.Select(s => s > 0 && s >= max * .5f).ToArray();
        var count = filled.Count(v => v);
        if (count == 0 || count > .65f * scores.Count(s => s > 0)) return waveGoals;
        var center = Center with { Y = y };
        waveGoals = MasterPlayer.Spatial.Geometry.GeometryGridSampler.Trace(filled, width, 2, 2,
            (x, z) => new(center.X + (x - half - .5f) * .5f, y, center.Z + (z - half - .5f) * .5f))
            .Select((p, i) => source with { Id = long.MinValue + 10 + i, Origin = p.Position, Rotation = 0,
                ShapeOverride = new WorldPolygonTemplate(p.WorldPoints), Goal = true }).ToArray();
        return waveGoals;
    }

    private void ResetWaves()
    {
        waveLines.Clear();
        waveSets.Clear();
        waveDisplay.Clear();
        waveDirty = false;
        waveGoalNextEval = default;
        waveGoals = [];
    }
}
