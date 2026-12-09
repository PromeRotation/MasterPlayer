using System.Collections.Concurrent;
using System.Numerics;
using PromeRotation.LogSystem;

namespace MasterPlayer.Replay;

/// <summary>
/// 缓存实机 ActorCast 包的施法位置与朝向。
/// FFXIV 仅对 TargetArea=true 的技能把包内落点写入 BattleChara->CastInfo.TargetLocation；
/// 对非 TargetArea 技能（如 M11S 46112/47036），内存中的 TargetLocation 可能为 0、旧技能残留或施法者中心。
/// </summary>
internal static class LiveCastLocationCache
{
    private static readonly ConcurrentDictionary<ulong, (uint ActionId, Vector3 Location, float? Rotation)> _entries = new();

    internal static void Observe(LogSystemCastStartEvent e)
    {
        if (e.SourceId == 0 || e.ActionId == 0)
            return;
        if (!float.IsFinite(e.EffectPosition.X) || !float.IsFinite(e.EffectPosition.Y) || !float.IsFinite(e.EffectPosition.Z))
            return;

        float? packetFacing = Scripting.CastRotation.TryGetPacket(e, out var facing) ? facing : null;
        _entries[e.SourceId] = (e.ActionId, e.EffectPosition, packetFacing);
    }

    internal static Vector3 ResolveLocation(ulong actorId, uint actionId, Vector3 nativeTargetLocation)
        => actorId != 0 && actionId != 0 && _entries.TryGetValue(actorId, out var entry) && entry.ActionId == actionId
            ? entry.Location
            : nativeTargetLocation;

    internal static float? ResolveRotation(ulong actorId, uint actionId)
        => actorId != 0 && actionId != 0 && _entries.TryGetValue(actorId, out var entry) && entry.ActionId == actionId
            ? entry.Rotation
            : null;

    internal static void Clear() => _entries.Clear();
}
