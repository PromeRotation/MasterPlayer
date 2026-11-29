using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using MasterPlayer.Replay;

namespace MasterPlayer;

internal static class PlayerPerspective
{
    public static bool IsDutyReplay => DutyReplayState.Active;
    public static bool IsReplay => MasterPlayerPlugin.Instance?.Scripts?.ReplayModeActive == true || IsDutyReplay;

    public static unsafe IPlayerCharacter? LivePlayer
    {
        get
        {
            if (!IsDutyReplay) return Svc.Objects?.LocalPlayer;
            // CN ARR party/list selection follows TargetSystem.IdleCamTarget even
            // while SpectatorSystem stays null and LocalPlayerEntityId stays on
            // the recorder. This is the camera anchor, not Target/TargetObjectId
            // (which can reflect combat targeting). Use the recorder only when
            // no explicit camera anchor exists; never fall back from an invalid one.
            var control = Control.Instance();
            var spectator = control != null ? control->SpectatorSystem : null;
            var cameraTarget = control != null ? control->TargetSystem.IdleCamTarget : null;
            var id = spectator != null ? spectator->FocusObjectId
                : cameraTarget != null ? cameraTarget->EntityId
                : control != null ? control->LocalPlayerEntityId : 0;
            return id is 0 or 0xE0000000 ? null : Svc.Objects.SearchByEntityId(id) as IPlayerCharacter;
        }
    }

    public static ulong GetId(ReplayWorldState? world = null)
        => world != null ? world.LocalPlayer?.Id ?? 0 : LivePlayer?.EntityId ?? 0;

    public static ReplayActorState? Capture(ReplayWorldState? world, DateTime now)
        => world != null ? world.LocalPlayer : LivePlayer is { } player
            ? ReplayWorldCapture.CaptureActor(player, now) : null;
}
