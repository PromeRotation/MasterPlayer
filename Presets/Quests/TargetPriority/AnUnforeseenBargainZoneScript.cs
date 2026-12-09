using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Quests;

public abstract class AnUnforeseenBargainZoneScript : MasterPlayerScript
{
    private const string GazeHintText = "Turn away from gaze!";
    private static readonly LocalPolygonTemplate eyeSymbol = DungeonEncounter.CreateQueenEyeSymbol();
    private readonly HashSet<string> activeDrawKeys = [];
    private string? lastStatus;

    internal Func<DateTime, IEnumerable<ReplayActorState>> CaptureLiveActors { get; set; } = now =>
    {
        var enmity = ReplayWorldCapture.CapturePlayerEnmity();
        return Svc.Objects.Where(o => o.Address != 0 && o is IBattleChara)
            .Select(o => ReplayWorldCapture.CaptureActor(o, now, playerEnmity: enmity)).ToArray();
    };

    public float? PlannedFacing { get; private set; }
    public override bool SuppressesTerritoryModules => false;

    public override IEnumerable<string> GetMechanisms() => ["面向控制", "机制显示", "文字提示"];

    protected override void OnStart() => UpdateGaze();
    protected override void OnUpdate(float deltaTime) => UpdateGaze();

    protected override void OnStop() => ClearState();

    protected override void OnCurrentPlayerChanged(ulong previous, ulong current)
    {
        ClearState();
        UpdateGaze();
    }

    protected override void OnMovementDisabled()
    {
        PlannedFacing = null;
        Hints.ClearFacing();
    }

    private void ClearState()
    {
        PlannedFacing = null;
        Hints.ClearFacing();
        ClearDraws();
        SetStatusMessage(null);
    }

    private void ClearDraws()
    {
        foreach (var key in activeDrawKeys)
        {
            Draw.Remove(key);
        }

        activeDrawKeys.Clear();
    }

    private void SetStatusMessage(string? message)
    {
        MechanicHintsText = message;
        var scripts = MasterPlayerPlugin.Instance?.Scripts;
        if (scripts == null)
        {
            lastStatus = message;
            return;
        }

        if (message != null)
        {
            scripts.SetStatus(message);
        }
        else if (lastStatus != null && scripts.StatusMessage == lastStatus)
        {
            scripts.SetStatus("");
        }

        lastStatus = message;
    }

    private void UpdateGaze()
    {
        if (CurrentPlayer is not { Dead: false } player)
        {
            ClearState();
            return;
        }

        var now = CurrentTime;
        var actors = ReplayWorld is { } world ? world.Actors.Values : CaptureLiveActors(now);
        var gazes = AnUnforeseenBargainGazeRules.Collect(actors, player.Position);

        PlannedFacing = IsMechanismEnabled("面向控制")
            ? AnUnforeseenBargainGazeRules.SolveFacing(gazes, player.Rotation, now)
            : null;
        Hints.SetFacing(PlannedFacing);

        if (IsMechanismEnabled("机制显示") && gazes.Count > 0)
        {
            var wanted = new HashSet<string>(gazes.Count);
            var danger = AnUnforeseenBargainGazeRules.IsLookingAtGaze(gazes, player.Rotation);
            var color = danger ? new Vector4(1f, 0.15f, 0.15f, 1f) : new Vector4(0.2f, 1f, 0.2f, 1f);
            foreach (var gaze in gazes)
            {
                var key = $"quest/unforeseen-bargain/eye/{gaze.CasterId}";
                wanted.Add(key);
                var shape = eyeSymbol.Resolve(gaze.Position with { Y = player.Position.Y }, 0f, null);
                Draw.AddAoePreview(key, shape, !danger, outlineOnly: false, progress: 0f, color: color);
            }

            foreach (var stale in activeDrawKeys.Where(k => !wanted.Contains(k)).ToArray())
            {
                Draw.Remove(stale);
                activeDrawKeys.Remove(stale);
            }

            activeDrawKeys.UnionWith(wanted);
        }
        else
        {
            ClearDraws();
        }

        var showHint = IsMechanismEnabled("文字提示")
            && gazes.Count > 0
            && AnUnforeseenBargainGazeRules.IsLookingAtGaze(gazes, player.Rotation);
        SetStatusMessage(showHint ? GazeHintText : null);
    }
}
