using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Replay;

namespace MasterPlayer.Mechanics.Quests;

internal static class AnUnforeseenBargainGazeRules
{
    internal const uint GazeActionId = 33042u;
    internal const float GazeHalfWidth = 45f * MathConstants.DegToRad;
    internal const double FacingLeadSeconds = 0.75d;

    internal static IReadOnlyList<AnUnforeseenBargainGaze> Collect(
        IEnumerable<ReplayActorState> actors,
        Vector3 playerPosition)
    {
        List<AnUnforeseenBargainGaze>? gazes = null;
        foreach (var actor in actors)
        {
            if (!QuestTargetPriority.LegalTarget(actor) || actor.Cast is not { ActionId: GazeActionId } cast)
            {
                continue;
            }

            var centerAngle = MathF.Atan2(actor.Position.X - playerPosition.X, actor.Position.Z - playerPosition.Z);
            gazes ??= [];
            gazes.Add(new AnUnforeseenBargainGaze(actor.Id, actor.Position, centerAngle, GazeHalfWidth, cast.FinishAt));
        }

        return gazes ?? (IReadOnlyList<AnUnforeseenBargainGaze>)[];
    }

    internal static float? SolveFacing(
        IReadOnlyList<AnUnforeseenBargainGaze> gazes,
        float playerRotation,
        DateTime now)
    {
        if (gazes.Count == 0)
        {
            return null;
        }

        var cutoff = now.AddSeconds(FacingLeadSeconds);
        var directions = gazes
            .Where(g => g.FinishAt <= cutoff)
            .Select(g => (g.CenterAngle, g.HalfWidth))
            .ToArray();
        return directions.Length == 0 ? null : DungeonFacingDirections.Solve(directions, playerRotation);
    }

    internal static bool IsLookingAtGaze(
        IReadOnlyList<AnUnforeseenBargainGaze> gazes,
        float playerRotation)
    {
        foreach (var gaze in gazes)
        {
            var delta = MathF.Abs(NormalizeAngle(playerRotation - gaze.CenterAngle));
            if (delta < gaze.HalfWidth)
            {
                return true;
            }
        }

        return false;
    }

    private static float NormalizeAngle(float radians)
        => MathF.Atan2(MathF.Sin(radians), MathF.Cos(radians));
}
