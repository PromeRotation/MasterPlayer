using ECommons.DalamudServices;

namespace MasterPlayer.Replay;

/// <summary>One live world sample shared by every script that scans during the same Framework tick.</summary>
internal sealed record LiveWorldCapture(ReplayActorState[] Actors, ReplayPartyMember[] Party, ulong SourcePlayerId,
    ReplayActiveFate? ActiveFate, uint AllowedFate, ReplayDutyAction[]? DutyActions);

/// <summary>
/// Frame-scoped cache for live <c>Svc.Objects</c> sampling. Territories such as the Crescent Isle run 20+ scripts;
/// each Framework tick shares one capture instead of repeating the full object scan per script.
/// Main thread only; the Framework update calls <see cref="Invalidate"/> before any script runs.
/// </summary>
internal static class LiveWorldFrameCache
{
    private static LiveWorldCapture? cached;

    internal static void Invalidate() => cached = null;

    /// <param name="useFrameCache">
    /// True only for Framework-tick scans. Event-triggered scans must see the current object state,
    /// so they sample fresh and never populate the cache.
    /// </param>
    internal static LiveWorldCapture Capture(DateTime now, bool useFrameCache)
    {
        if (useFrameCache && cached is { } hit) return hit;
        var enmity = ReplayWorldCapture.CapturePlayerEnmity();
        var actors = Svc.Objects.Where(o => o.Address != 0 && ReplayWorldCapture.Id(o) is not (0 or 0xE0000000))
            .Select(o => ReplayWorldCapture.CaptureActor(o, now, playerEnmity: enmity)).ToArray();
        var party = ReplayWorldCapture.CaptureParty();
        var source = ReplayWorldCapture.CaptureSourcePlayerId() ?? ReplayWorldCapture.Id(Svc.Objects.LocalPlayer);
        var partyPlayer = actors.FirstOrDefault(a => a.Id == party.FirstOrDefault(p => p.Slot == 0)?.EntityId);
        var fate = ReplayWorldCapture.CaptureActiveFate();
        var capture = new LiveWorldCapture(actors, party, source, fate,
            ReplayWorldCapture.CaptureAllowedFate(partyPlayer?.Level, fate), ReplayWorldCapture.CaptureDutyActions(source));
        if (useFrameCache) cached = capture;
        return capture;
    }
}
