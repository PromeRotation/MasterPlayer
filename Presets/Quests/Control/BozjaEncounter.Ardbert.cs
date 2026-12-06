using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private const double ARDBERT_ROTATION_INTERVAL = (double).6f;
    internal bool IsArdbert => Definition.Key == "Ardbert";
    internal readonly List<(BozjaCast Cast, float Increment, int Remaining)> ArdbertSequences = [];
    internal readonly List<BozjaExaflare> ArdbertExaflares = [];
    internal readonly List<float> ArdbertPendingRotations = [];
    internal DateTime ArdbertRotationActivation { get; private set; }
    internal float ArdbertIncrement { get; private set; }
    internal int ArdbertRotationCasts { get; private set; }
    internal int ArdbertOddsCasts { get; private set; }
    internal int ArdbertOddsMaxCasts { get; private set; } = 1;
    internal string? ArdbertInputError { get; private set; }
    private readonly List<BozjaAoe> ardbertRotations = [];
    private readonly List<BozjaAoe> ardbertExaflareViews = [];
    private int ardbertRotationVersion;
    private int ardbertRotationCount;
    private int ardbertExaflareVersion;
    private int ardbertPublishedExaflareVersion;
    private int ardbertPublishedExaflareCount;

    private void ClearArdbert()
    {
        ArdbertSequences.Clear();
        ArdbertExaflares.Clear();
        ArdbertPendingRotations.Clear();
        ardbertRotations.Clear();
        ardbertExaflareViews.Clear();
        ArdbertRotationActivation = default;
        ArdbertIncrement = 0;
        ArdbertRotationCasts = ArdbertOddsCasts = 0;
        ArdbertOddsMaxCasts = 1;
        ArdbertInputError = null;
        ardbertRotationVersion = ardbertRotationCount = 0;
        ardbertExaflareVersion = ardbertPublishedExaflareVersion = ardbertPublishedExaflareCount = 0;
    }

    private bool StartArdbert(BozjaActor actor, BozjaRule rule)
    {
        if (!IsArdbert || rule.Kind != BozjaRuleKind.Artillery) return false;
        var spell = actor.Cast!;
        if (rule.Component == "SkyHighDrive" && spell.ActionId == 21140)
        {
            ArdbertPendingRotations.Add(spell.Rotation ?? 0);
            ArdbertRotationActivation = Activation(actor);
            InitArdbertRotation(actor);
        }
        if (rule.Component == "GroundbreakerExaflares" && spell.ActionId == 21563)
        {
            var rotation = spell.Rotation ?? 0;
            var advance = new Vector3(MathF.Sin(rotation), 0, MathF.Cos(rotation)) * 6;
            ArdbertExaflares.Add(new(new(++serial, rule, actor, actor.Actor.Position with { Y = 0 }, 0, Activation(actor)),
                advance, 8, 3, 1d));
        }
        return true;
    }

    private void ArdbertIcon(BozjaActor actor, uint icon)
    {
        if (!IsArdbert || !Active) return;
        ArdbertIncrement = icon switch { 167 => -20f * (MathF.PI / 180f), 168 => 20f * (MathF.PI / 180f), _ => 0 };
        InitArdbertRotation(actor);
    }

    private void InitArdbertRotation(BozjaActor actor)
    {
        if (ArdbertPendingRotations.Count != 2 || ArdbertIncrement == 0) return;
        var rule = Definition.Rules.Single(r => r.Component == "SkyHighDrive");
        var origin = DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position);
        foreach (var rotation in ArdbertPendingRotations)
            ArdbertSequences.Add((new(++serial, rule, actor, origin, rotation, ArdbertRotationActivation), ArdbertIncrement, 10));
        ArdbertPendingRotations.Clear();
        ArdbertIncrement = 0;
    }

    private void ArdbertFinishAny()
    {
        if (IsArdbert && Active && ArdbertOddsCasts > 0) ArdbertOddsMaxCasts = 2;
    }

    private void ArdbertEffect(BozjaActor actor, uint action, ushort? rotationInt)
    {
        if (!IsArdbert || !Active) return;
        if (action == 21130) ++ArdbertOddsCasts;
        if (action is 21140 or 21141)
        {
            if (rotationInt is not { } raw)
            {
                ArdbertInputError = "SkyHighDrive effect lacks packet rotation";
                return;
            }
            ArdbertInputError = null;
            var rotation = raw * (float)(1d / 65535 * 2 * Math.PI) - MathF.PI;
            var origin = actor.Actor.Position;
            var index = ArdbertSequences.FindIndex(s => MathF.Abs(s.Cast.Origin.X - origin.X) <= 1
                && MathF.Abs(s.Cast.Origin.Z - origin.Z) <= 1
                && MathF.Abs(ArdbertNormalized(s.Cast.Rotation - rotation)) <= .05f);
            if (index >= 0)
            {
                ++ArdbertRotationCasts;
                var sequence = ArdbertSequences[index];
                if (sequence.Remaining <= 1) ArdbertSequences.RemoveAt(index);
                else ArdbertSequences[index] = (sequence.Cast with
                {
                    Rotation = sequence.Cast.Rotation + sequence.Increment,
                    Activation = Now.AddSeconds(ARDBERT_ROTATION_INTERVAL),
                }, sequence.Increment, sequence.Remaining - 1);
            }
        }
        if (action is not (21563 or 21151)) return;
        var point = actor.Actor.Position with { Y = 0 };
        var first = ArdbertExaflares.FindIndex(l => MathF.Abs(l.Cast.Origin.X - point.X) <= 1
            && MathF.Abs(l.Cast.Origin.Z - point.Z) <= 1);
        if (first < 0) return;
        var line = ArdbertExaflares[first];
        ++ardbertExaflareVersion;
        line.Cast = line.Cast with { Origin = point + line.Advance, Activation = Now.AddSeconds(line.Interval) };
        if (--line.Left == 0) ArdbertExaflares.RemoveAt(first);
    }

    private void UpdateArdbert()
    {
        if (!IsArdbert || !Active) return;
        if (ardbertRotationVersion != ArdbertRotationCasts || ardbertRotationCount != ArdbertSequences.Count)
        {
            ardbertRotationVersion = ArdbertRotationCasts;
            ardbertRotationCount = ArdbertSequences.Count;
            ardbertRotations.Clear();
            foreach (var (cast, increment, remaining) in ArdbertSequences)
            {
                var rotation = cast.Rotation;
                var time = cast.Activation > Now ? cast.Activation : Now;
                for (var i = 1; i < Math.Min(remaining, 4); ++i)
                {
                    rotation += increment;
                    time = time.AddSeconds(ARDBERT_ROTATION_INTERVAL);
                    ardbertRotations.Add(new(cast with { Generation = ++serial, Rotation = rotation, Activation = time }, false, true));
                }
                if (remaining != 0) ardbertRotations.Add(new(cast, remaining > 1, true));
            }
        }
        if (ardbertPublishedExaflareVersion != ardbertExaflareVersion || ardbertPublishedExaflareCount != ArdbertExaflares.Count)
        {
            ardbertPublishedExaflareVersion = ardbertExaflareVersion;
            ardbertPublishedExaflareCount = ArdbertExaflares.Count;
            ardbertExaflareViews.Clear();
            BozjaExaflarePublication.Publish(ArdbertExaflares, Now, ardbertExaflareViews, ref serial);
        }
    }

    private static float ArdbertNormalized(float rotation)
    {
        while (rotation < -MathF.PI) rotation += 2 * MathF.PI;
        while (rotation > MathF.PI) rotation -= 2 * MathF.PI;
        return rotation;
    }

    private IEnumerable<BozjaAoe> ArdbertVisible(BozjaRule rule)
    {
        if (!IsArdbert) return [];
        if (rule.Component == "SkyHighDrive") return ardbertRotations;
        if (rule.Component == "GroundbreakerExaflares") return ardbertExaflareViews;
        return [];
    }
}
