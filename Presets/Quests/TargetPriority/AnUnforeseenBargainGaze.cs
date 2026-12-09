using System.Numerics;

namespace MasterPlayer.Mechanics.Quests;

internal readonly record struct AnUnforeseenBargainGaze(
    ulong CasterId,
    Vector3 Position,
    float CenterAngle,
    float HalfWidth,
    DateTime FinishAt);
