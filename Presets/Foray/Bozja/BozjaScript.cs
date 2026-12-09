using System.Numerics;
using ECommons.DalamudServices;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.MechanicHost;
using MasterPlayer.Mechanics.Quests;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;
using MasterPlayer.Settings;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using PromeRotation.LogSystem;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

public abstract partial class BozjaScript : MasterPlayerScript
{
    public override ScriptTimeline? GetTimeline()
        => encounter?.VanguardTimeline?.Capture() ?? encounter?.ArtTimeline?.Capture() ?? encounter?.OwainTimeline?.Capture()
            ?? encounter?.CriterionAloaloTimeline?.Capture()
            ?? encounter?.C01AssTimeline?.Capture()
            ?? encounter?.C02AmrTimeline?.Capture()
            ?? encounter?.C03AaiTimeline?.Capture()
            ?? encounter?.C01AmtTimeline?.Capture()
            ?? encounter?.CriterionRokkonTimeline?.Capture()
            ?? encounter?.RaidenTimeline?.Capture()
            ?? encounter?.VirtueTimeline?.Capture()
            ?? encounter?.LionsTimeline?.Capture()
            ?? encounter?.RhalgrTimeline?.Capture()
            ?? encounter?.ByregotTimeline?.Capture()
            ?? encounter?.AzeymaTimeline?.Capture()
            ?? encounter?.NaldthalTimeline?.Capture()
            ?? encounter?.MenphinaTimeline?.Capture()
            ?? encounter?.HaloneTimeline?.Capture()
            ?? encounter?.ThaliakTimeline?.Capture()
            ?? encounter?.AlthykTimeline?.Capture()
            ?? encounter?.NophicaTimeline?.Capture()
            ?? encounter?.DestroyerTimeline?.Capture()
            ?? encounter?.PhantomTimeline?.Capture() ?? encounter?.DahuTimeline?.Capture()
            ?? encounter?.DuelTimeline?.Capture()
            ?? encounter?.StormbloodExtremeTimeline?.Capture()
            ?? encounter?.EndwalkerExtremeTimeline?.Capture()
            ?? encounter?.ForkedBloodTimeline?.Capture()
            ?? encounter?.DawntrailSavageTimeline?.Capture()
            ?? encounter?.EndwalkerSavageTimeline?.Capture()
            ?? encounter?.StormbloodUltimateTimeline?.Capture()
            ?? encounter?.DawntrailChaoticTimeline?.Capture()
            ?? encounter?.DrsPart1Timeline?.Capture()
            ?? encounter?.DrsPart2Timeline?.Capture()
            ?? encounter?.AllianceFinishTimeline?.Capture();
    private readonly BozjaRegion region;
    private BozjaEncounter? encounter => region.Selected;
    private readonly CaduceusJumpControl sugarJumpControl = new();
    private BozjaZone[] preparedBurnNavigation = [];
    private readonly Dictionary<string, (BozjaZone Zone, SafeZoneAreaHandle[] Handles)> areas = [];
    private readonly HashSet<string> drawing = [];
    private readonly List<LogSystemEvent> pendingEvents = [];
    private readonly Dictionary<ulong, uint> lastAnimation = [];
    private readonly List<(ulong Source, uint State)> frameAnimations = [];
    private string? reportedTimeError;
    private string? reportedLoadError;
    private static readonly LocalPolygonTemplate eyeSymbol = DungeonEncounter.CreateQueenEyeSymbol();
    private uint? allowedFate;
    private IGeometryShape? boundary;
    private IGeometryShape? boundarySource;
    private DateTime nextScan;
    private bool needsFrameworkScan;
    private bool frameworkDrawing;
    private BozjaZone[] preparedArenaNavigation = [];
    private BozjaDamage[] preparedArenaDamage = [];
    private float? preparedArenaFacing;
    private IGeometryShape? preparedArenaBoundary;
    private Vector3 preparedArenaCenter;
    private float preparedArenaRadius;
    private (BozjaEncounter Encounter, long Version, ulong Viewer)? preparedArenaOwner;
    private string? preparedStayModeText;
    private (BozjaEncounter Encounter, long Version, ulong Viewer)? preparedStayModeOwner;
    private ReplayActorState[] sampledActors = [];
    private long observedVersion = -1;
    public bool EncounterActive => encounter?.Active == true;
    public override bool SuppressesTerritoryModules => false;
    internal BozjaDamage[] PredictedDamage { get; private set; } = [];
    internal ulong[] InterruptTargetIds { get; private set; } = [];
    internal float? PlannedFacing { get; private set; }
    internal ulong PlannedTargetId { get; private set; }
    internal ulong PlannedClearTargetId { get; private set; }

    protected BozjaScript(uint territory = BozjaCatalog.TERRITORY) : this(territory, null)
    {
    }

    protected BozjaScript(uint territory, string? encounterKey)
    {
        region = new(territory, encounterKey);
    }

    public override IEnumerable<string> GetMechanisms() => region.Encounters.Select(e => e.Definition.Name).Append("面向控制");

    public override bool HandlesCast(LogSystemCastStartEvent cast)
    {
        Scan();
        return encounter is { Active: true } model && IsMechanismEnabled(model.Definition.Name)
            && sampledActors.Any(a => a.Id == cast.SourceId && a.Kind != 1
                && !(a.Kind == 2 && a.SubKind is 2 or 3 or 9))
            && (model.Definition.Rules.Any(r => r.Actions.Contains(cast.ActionId)) || model.CriterionAloaloClaims(cast.ActionId) || model.CriterionFrontClaims(cast.ActionId));
    }

    protected override void OnStart()
    {
        OnLogEvent(e =>
        {
            Scan();
            if (e is LogSystemDirectorUpdateEvent or LogSystemTetherEvent or LogSystemTetherCancelEvent or LogSystemEObjAnimationEvent or LogSystemEObjSetStateEvent or LogSystemTargetIconEvent or LogSystemMapEffectEvent or LogSystemPlayActionTimelineEvent or NativeActionEffectEvent || e is LogSystemNpcYellEvent && region.Encounters.Any(m => m.IsForkedBlood || m.IsStormbloodUltimate) || e is LogSystemTargetVfxEvent && region.Encounters.Any(m => m.IsMerchantDarya || m.IsAd01Darya || m.IsC01AmtDarya))
                pendingEvents.Add(e);
            Render();
        });
        OnTerritoryChanged(_ => Clear());
        Scan();
        Render();
    }

    protected override void OnUpdate(float deltaTime)
    {
        try
        {
            if (ReplayWorld == null || needsFrameworkScan || pendingEvents.Count > 0 || CurrentTime >= nextScan
                || ReplayWorld != null && ReplayWorld.Version != observedVersion) Scan(true);
            else region.Update(CurrentTime);
        }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException or IndexOutOfRangeException
            && region.Encounters.Any(e => e.SequenceError != null))
        {
            // Match the old bridge's withdrawal after an invalid FIFO Effect.
            // The script host stops a script on an escaping exception, while
            // the old bridge retains this event and retries next frame.
            var error = region.Encounters.First(e => e.SequenceError != null).SequenceError!;
            if (reportedTimeError != error) LogError($"{error}：{ex.Message}");
            reportedTimeError = error;
            needsFrameworkScan = true;
            Render();
            return;
        }
        reportedTimeError = null;
        var loadError = region.Encounters.FirstOrDefault(e => e.SuperiorLoadError != null)?.SuperiorLoadError;
        if (loadError != null && reportedLoadError != loadError) LogError(loadError);
        reportedLoadError = loadError;
        PrepareNavigation();
        frameworkDrawing = true;
        try { Render(); }
        finally { frameworkDrawing = false; }
    }

    private void PrepareNavigation()
    {
        preparedStayModeText = null;
        preparedStayModeOwner = null;
        if (encounter is { Active: true } cll3 && (cll3.IsAlthyk || cll3.IsCll3 || cll3.IsArt || cll3.UsesStayBomb || cll3.IsBozjaDuel || cll3.IsCE115 || cll3.IsEx1Valigarmanda || cll3.IsEx3QueenEternal || cll3.IsEx8Enuo || cll3.IsBa4ProtoOzma || cll3.IsDawntrailSavage || cll3.IsDSW2) && CurrentPlayer is { } perspective
            && IsMechanismEnabled(cll3.Definition.Name)
            && cll3.Party.Any(p => p.EntityId == perspective.Id)
            && cll3.Actors.TryGetValue(perspective.Id, out var cll3Viewer))
        {
            preparedStayModeOwner = (cll3, cll3.LoadVersion, perspective.Id);
            if ((cll3.AlthykSpecialMode(cll3Viewer) ?? cll3.Cll3SpecialMode(cll3Viewer) ?? cll3.ArtSpecialMode(cll3Viewer) ?? cll3.OzmaSpecialMode(cll3Viewer) ?? cll3.ShinryuSpecialMode(cll3Viewer) ?? cll3.DuelSpecialMode(cll3Viewer) ?? cll3.CE115SpecialMode(cll3Viewer) ?? cll3.DrsPart2SpecialMode(cll3Viewer) ?? cll3.EndwalkerExtremeSpecialMode(cll3Viewer) ?? cll3.ForkedBloodSpecialMode(cll3Viewer) ?? cll3.DawntrailSavageSpecialMode(cll3Viewer) ?? cll3.StormbloodUltimateSpecialMode(cll3Viewer)) is { } mode)
                preparedStayModeText = mode.Activation > CurrentTime
                    ? $"{mode.Mode}：{(mode.Activation - CurrentTime).TotalSeconds:F1}s 后生效"
                    : $"{mode.Mode}：生效中";
        }
        if (encounter is { Active: true } model && CurrentPlayer is { Dead: false } player
            && IsMechanismEnabled(model.Definition.Name) && model.Party.Any(p => p.EntityId == player.Id)
            && model.Actors.ContainsKey(model.SourcePlayerId) && model.Actors.TryGetValue(player.Id, out var viewer))
        {
            model.PrepareFireNavigation(viewer);
            if (model.IsBurn) preparedBurnNavigation = model.NavigationForHost(viewer);
            // A single weight-five source goal stays below the existing host's
            // strong-goal threshold. Preserve its query counter, not new motion.
            _ = model.DahuChargeGoal();
        }
    }

    private void FlushEvents()
    {
        // ReplayFeedAdapter appends snapshot animations after queued packets.
        // Keep them in the same retry queue if a later/earlier Effect fails.
        foreach (var (source, state) in frameAnimations)
            pendingEvents.Add(new LogSystemEObjAnimationEvent
            {
                SourceId = source, Param1 = (ushort)(state >> 16), Param2 = (ushort)state,
            });
        frameAnimations.Clear();
        // Match Feed.ApplyFrame -> Flush -> Update. Re-reading the same live
        // tether between queued packets would invent additional Tethered calls.
        foreach (var e in pendingEvents)
        {
            if (e is LogSystemDirectorUpdateEvent director) region.Director(director.Command, director.Param1, director.Param2);
            if (e is LogSystemTetherEvent tether) region.Tether(tether.SourceId, tether.TetherId, tether.TargetId);
            if (e is LogSystemTetherCancelEvent cancel) region.Tether(cancel.SourceId, 0, 0);
            if (e is LogSystemEObjSetStateEvent estate) region.EState(estate.SourceId, estate.State);
            if (e is LogSystemTargetIconEvent icon) region.Icon(icon.SourceId, icon.MarkerId, icon.TargetId);
            if (e is LogSystemMapEffectEvent map) region.MapEffect((byte)map.Position, map.Param1 | ((uint)map.Param2 << 16));
            if (e is LogSystemNpcYellEvent yell) region.NpcYell(yell.SourceId, yell.NpcYellId);
            if (e is LogSystemTargetVfxEvent vfx) region.TargetVfx(vfx.SourceId, vfx.VfxId);
            if (e is LogSystemPlayActionTimelineEvent timeline) region.PlayActionTimeline(timeline.SourceId, (ushort)timeline.TimelineId);
            if (e is LogSystemEObjAnimationEvent animation)
                region.EAnim(animation.SourceId, ((uint)animation.Param1 << 16) | animation.Param2);
            if (e is NativeActionEffectEvent evidence) region.CrescentCursedPlayerEffect(evidence);
            if (e is NativeActionEffectEvent effect && effect.ActionType is null or 1)
                region.Effect(effect.SourceId, effect.ActionId, effect.MainTargetId, effect.TargetPosition, effect.GlobalSequence, effect.RotationInt, effect.Targets.Length, effect.Targets);
        }
        pendingEvents.Clear();
        foreach (var model in region.Encounters) model.CompleteEventBatch();
    }

    private void Scan(bool update = false)
    {
        var now = CurrentTime;
        ReplayActorState[] actors;
        ReplayPartyMember[] party;
        ReplayActiveFate? fate;
        ulong source;
        LiveWorldCapture? live = null;
        if (ReplayWorld is { } world)
        {
            if (!update && world.Version == observedVersion)
            {
                foreach (var model in region.Encounters) model.Advance(now);
                return;
            }
            actors = world.Actors.Values.ToArray();
            foreach (var actor in actors)
            {
                if (actor.EventAnimation is { } animation)
                {
                    if (!lastAnimation.TryGetValue(actor.Id, out var previous) || previous != animation)
                    {
                        lastAnimation[actor.Id] = animation;
                        frameAnimations.Add((actor.Id, animation));
                    }
                }
                else lastAnimation.Remove(actor.Id);
            }
            party = world.Party.ToArray();
            source = world.SourcePlayerId ?? world.LocalPlayerId;
            allowedFate = world.AllowedFateId;
            fate = world.ActiveFate;
            observedVersion = world.Version;
        }
        else
        {
            live = LiveWorldFrameCache.Capture(now, update);
            actors = live.Actors;
            party = live.Party;
            source = live.SourcePlayerId;
            fate = live.ActiveFate;
            allowedFate = live.AllowedFate;
        }
        if (!update) needsFrameworkScan = true;
        sampledActors = actors;
        var cfc = region.Encounters.Any(e => e.IsOzma || e.IsQuestBossWave1 || e.IsQuestBossWave2A || e.IsQuestBossWave2B || e.IsQuestBossWave2C)
            ? LiveWorldSampler.ResolveCfc((ushort)(ReplayWorld?.Territory ?? Svc.ClientState.TerritoryType)) : (ushort)0;
        var dutyActions = live?.DutyActions ?? ReplayWorld?.DutyActions;
        foreach (var e in region.Encounters) e.PrimaryDutyActionId = dutyActions?.FirstOrDefault()?.ActionId ?? 0u;
        region.Synchronize(actors, party, source, now, update, update ? FlushEvents : null, fate, cfc);
        // Event sampling must not move the Framework deadline forward. A busy
        // zone can deliver events more frequently than the sampling interval.
        if (update)
        {
            nextScan = now.AddSeconds(.1);
            needsFrameworkScan = false;
        }
    }

    private void Render()
    {
        var runtime = MasterPlayerPlugin.Instance?.SafeZone;
        if (runtime == null) return;
        var encounter = this.encounter;
        encounter?.PrepareYozakuraOutputs();
        encounter?.PrepareGeryonOutputs();
        encounter?.PrepareSilkieOutputs();
        encounter?.PrepareGladiatorOutputs();
        var timeError = region.Encounters.FirstOrDefault(e => e.SequenceError != null)?.SequenceError ?? encounter?.FateDiagnostic;
        if (encounter != null && IsMechanismEnabled(encounter.Definition.Name)
            && (MasterPlayerSettings.Instance.EnableRadar || MasterPlayerSettings.Instance.EnableRadarOverlay))
            encounter.ObserveFireDrawing();
        if (encounter != null && IsMechanismEnabled(encounter.Definition.Name)
            && (MasterPlayerSettings.Instance.EnableRadar || MasterPlayerSettings.Instance.EnableRadarOverlay))
            encounter.ObserveCrystalDrawing();
        var player = CurrentPlayer;
        var viewer = player == null ? null : encounter?.Actors.GetValueOrDefault(player.Id);
        if (viewer != null) encounter!.PrepareRobotOutputs(viewer);
        if (viewer != null) encounter!.PrepareSuperiorOutputs(viewer);
        var constructionDrawing = (encounter?.HasConstructionDrawing == true || encounter?.Cll1 != null
            || encounter?.HasRidoranaDrawing == true || encounter?.HasAegisDrawing == true || encounter?.HasSuperiorFlightDrawing == true || encounter?.HasHeavyFlightDrawing == true
            || encounter?.HasCompoundDrawing == true || encounter?.HasKnaveDrawing == true || encounter?.HasXunDrawing == true
            || encounter?.HasMustadioDrawing == true || encounter?.HasAgriasDrawing == true
            || encounter?.HasThunderGodDrawing == true || encounter?.HasUltimaDrawing == true || encounter?.HasMateusDrawing == true
            || encounter?.HasFalseIdolDrawing == true || encounter?.HasMenphinaDrawing == true || encounter?.HasHaloneDrawing == true
            || encounter?.HasMerchantsDrawing == true || encounter?.HasAd01MerchantsTaleDrawing == true || encounter?.HasC01AssDrawing == true || encounter?.HasC02AmrDrawing == true || encounter?.HasC03AaiDrawing == true || encounter?.HasC01AmtDrawing == true || encounter?.HasShishuChochinDrawing == true || encounter?.HasForkedNormalSwordDrawing == true || encounter?.HasForkedNormalAevisDrawing == true || encounter?.HasForkedNormalDrawing == true || encounter?.HasForkedMagicExtremeDrawing == true || encounter?.HasSliceDrawing == true || encounter?.HasZelessDrawing == true || encounter?.HasGladiatorDrawing == true || encounter?.HasSilkieDrawing == true || encounter?.HasGeryonDrawing == true || encounter?.HasMokoDrawing == true || encounter?.HasShishioDrawing == true || encounter?.HasGoraiDrawing == true || encounter?.HasYozakuraDrawing == true || encounter?.HasEnenraDrawing == true || encounter?.HasAlZahbiDrawing == true || encounter?.HasAwaernDrawing == true || encounter?.HasThaliakDrawing == true || encounter?.HasAlthykDrawing == true || encounter?.HasNophicaDrawing == true || encounter?.HasFatherDrawing == true || encounter?.HasDawntrailQuestDrawing == true || encounter?.HasQuestControlDrawing == true || encounter?.HasEndwalkerMsqSoloDrawing == true || encounter?.HasQuestBossWave1Drawing == true || encounter?.HasQuestBossWave2ADrawing == true || encounter?.HasQuestBossWave2BDrawing == true || encounter?.HasQuestBossWave2CDrawing == true || encounter?.HasInfernalDrawing == true || encounter?.HasVampDrawing == true || encounter?.HasSugarDrawing == true || encounter?.HasDaringDrawing == true || encounter?.HasBlackCatDrawing == true || encounter?.HasTyrantDrawing == true || encounter?.HasLindwurmDrawing == true || encounter?.HasShantotoDrawing == true || encounter?.HasAlexanderA32Drawing == true || encounter?.HasPromathiaDrawing == true || encounter?.HasShinryuDrawing == true || encounter?.HasUltimaOmegaDrawing == true || encounter?.HasKamlanautDrawing == true || encounter?.HasKirinDrawing == true || encounter?.HasEaldnarcheDrawing == true || encounter?.HasPrisheDrawing == true || encounter?.HasFafnirDrawing == true || encounter?.HasArkAngelsDrawing == true || encounter?.HasShadowLordDrawing == true || encounter?.HasBozjaDuelDrawing == true || encounter?.HasBruteDrawing == true || encounter?.HasLakshmiExtremeDrawing == true || encounter?.HasHowlingDrawing == true || encounter?.HasBomberDrawing == true || encounter?.HasCrescentCEDrawing == true || encounter?.HasSanguineRecluseDrawing == true || encounter?.HasCriterionTrashDrawing == true || encounter?.HasAllianceFinishDrawing == true || encounter?.HasDrsPart1Drawing == true || encounter?.HasDrsPart2Drawing == true || encounter?.HasStormbloodExtremeDrawing == true || encounter?.HasEndwalkerExtremeDrawing == true || encounter?.HasForkedBloodDrawing == true || encounter?.HasDawntrailSavageDrawing == true || encounter?.HasDawntrailChaoticDrawing == true || encounter?.HasStormbloodUltimateDrawing == true || encounter?.HasEndwalkerSavageDrawing == true) && viewer != null
            && encounter.Party.Any(p => p.EntityId == viewer.Actor.Id)
            && MasterPlayerPlugin.Instance?.MechanicHost?.ActiveZoneModuleName == null;
        var enabled = encounter != null && (encounter.Active || constructionDrawing) && IsMechanismEnabled(encounter.Definition.Name)
            && timeError == null && (!encounter.IsRobots
                || viewer != null && encounter.Party.Any(p => p.EntityId == viewer.Actor.Id))
            && (!encounter.IsSaunion || viewer != null
                && encounter.Party.Any(p => p.Slot is >= 0 and < 64 && p.EntityId == viewer.Actor.Id))
            && (!(encounter.IsCll3 || encounter.IsCll4 || encounter.IsBaldesion || encounter.IsOzma) || viewer != null && encounter.Party.Any(p => p.EntityId == viewer.Actor.Id));
        var navigating = enabled && encounter!.Active && player is { Dead: false } && viewer != null
            && encounter!.Party.Any(p => p.EntityId == player.Id)
            && encounter.Actors.ContainsKey(encounter.SourcePlayerId);
        if (navigating && encounter!.FireNavigationError != null) navigating = false;
        if (navigating && encounter!.RobotNavigationError != null) navigating = false;
        if (navigating && encounter!.SuperiorOutputError != null) navigating = false;
        if (encounter?.IsUltimaOmega == true) encounter.UpdateUltimaArenaForViewer(viewer);
        if (encounter?.IsStormbloodExtreme == true) encounter.UpdateSbExArenaForViewer(viewer);
        if (encounter?.IsEx5Necron == true) encounter.UpdateDtEx5ArenaForViewer(viewer);
        if (encounter?.UsesDrawnArena != true || !navigating) ClearPreparedArena();
        if (encounter?.UsesDrawnArena == true && navigating && frameworkDrawing)
        {
            preparedArenaNavigation = encounter.NavigationForHost(viewer!);
            preparedArenaDamage = encounter.DamageForHost(viewer!);
            preparedArenaFacing = encounter.Facing(player!);
            preparedArenaBoundary = encounter.HostArena;
            preparedArenaCenter = encounter.Center;
            preparedArenaRadius = encounter.SampleRadius;
            preparedArenaOwner = (encounter, encounter.LoadVersion, viewer!.Actor.Id);
        }
        if (encounter?.UsesDrawnArena == true && (preparedArenaBoundary == null
            || preparedArenaOwner is not { } preparedOwner || preparedOwner.Encounter != encounter
            || preparedOwner.Version != encounter.LoadVersion || preparedOwner.Viewer != viewer?.Actor.Id)) navigating = false;
        var navigationArena = encounter?.UsesDrawnArena == true ? preparedArenaBoundary : encounter?.HostArena;
        var navigationCenter = encounter?.UsesDrawnArena == true ? preparedArenaCenter : encounter?.Center ?? default;
        var navigationRadius = encounter?.UsesDrawnArena == true ? preparedArenaRadius : encounter?.SampleRadius ?? 0;
        var wanted = new HashSet<string>();
        var order = new List<string>();
        var publish = new List<Action>();
        var frame = new RenderFrame(Draw, player, viewer, wanted, order, publish);
        if (navigating)
        {
            var center = navigationCenter with { Y = player!.Position.Y };
            if (boundary == null || boundary.Position != center || !ReferenceEquals(boundarySource, navigationArena))
            {
                boundarySource = navigationArena!;
                boundary = boundarySource switch
                {
                    CircleGeometry circle => new CircleGeometry(center, circle.Radius),
                    AllianceArenaGeometry alliance => alliance.AtHeight(player.Position.Y),
                    PolygonRegionGeometry region => region.AtHeight(player.Position.Y),
                    _ => new WorldPolygonGeometry(boundarySource.GetContours().Single()
                        .Select(p => p with { Y = player.Position.Y }), center),
                };
            }
            runtime.Manager.SetArenaBoundary(boundary);
            if (!encounter!.UsesDrawnArena) frame.Preview("bozja/arena", boundary, outline: true);
        }
        else
        {
            ReleaseBoundary();
            if (enabled && encounter != null
                && (constructionDrawing || encounter.FireNavigationError != null || encounter.RobotNavigationError != null || encounter.SuperiorOutputError != null) && player != null)
            {
                var center = encounter.Center with { Y = player.Position.Y };
                var displayArena = encounter.HostArena is AllianceArenaGeometry alliance
                    ? (IGeometryShape)alliance.AtHeight(player.Position.Y)
                    : encounter.HostArena is PolygonRegionGeometry regionArena
                    ? regionArena.AtHeight(player.Position.Y)
                    : new WorldPolygonGeometry(encounter.HostArena.GetContours().Single()
                        .Select(p => p with { Y = player.Position.Y }), center);
                frame.Preview("bozja/arena", displayArena, outline: true);
            }
        }
        BozjaZone[] navigation = [];
        if (navigating)
        {
            if (encounter!.UsesDrawnArena) navigation = preparedArenaNavigation;
            else navigation = encounter.IsBurn ? preparedBurnNavigation : encounter.NavigationForHost(viewer!);
        }
        var keys = navigation.Select(z => z.Key).ToHashSet();
        foreach (var old in areas.Keys.Where(k => !keys.Contains(k)).ToArray())
        {
            foreach (var handle in areas[old].Handles) SafeZone.Remove(handle);
            areas.Remove(old);
        }
        foreach (var zone in navigation)
        {
            if (areas.TryGetValue(zone.Key, out var previous))
            {
                var old = previous.Zone;
                if (old.Activation == zone.Activation && old.Shape == zone.Shape && old.Origin == zone.Origin
                    && old.Rotation == zone.Rotation && old.Goal == zone.Goal && old.Obstacle == zone.Obstacle && old.JoinRadius == zone.JoinRadius
                    && old.ExclusiveJoin == zone.ExclusiveJoin && old.GoalPriority == zone.GoalPriority
                    && (old.Join == null ? zone.Join == null
                        : zone.Join != null && old.Join.SequenceEqual(zone.Join))
                    && (old.JoinRadii == null ? zone.JoinRadii == null
                        : zone.JoinRadii != null && old.JoinRadii.SequenceEqual(zone.JoinRadii))
                    && (old.Union == null ? zone.Union == null
                        : zone.Union != null && old.Union.SequenceEqual(zone.Union))) continue;
                foreach (var handle in previous.Handles) SafeZone.Remove(handle);
            }
            using var group = SafeZone.BeginDrawingGroup(zone.Component);
            var handles = new List<SafeZoneAreaHandle>();
            foreach (var shape in encounter!.ConvertNavigation(zone, navigationCenter with { Y = player!.Position.Y }, navigationRadius))
            {
                var template = new DungeonShapeTemplate(shape);
                SafeZoneAreaHandle handle;
                if (zone.Obstacle) handle = SafeZone.AddObstacle(template, new StaticTransform(default, 0));
                else if (zone.Goal) handle = SafeZone.AddPersistentSafeArea(template, new StaticTransform(default, 0), zone.GoalPriority);
                else handle = SafeZone.AddExactDangerSnapshot(template,
                    // BMR's default clock means immediate. A real publication
                    // clock also permits the solver's preparation-time buffer.
                    new StaticTransform(default, 0), [new(zone.Activation == default ? CurrentTime : zone.Activation, null, default)]);
                if (!zone.Obstacle) SafeZone.SetNavigationOnly(handle, true);
                handles.Add(handle);
            }
            areas[zone.Key] = (zone, handles.ToArray());
        }
        runtime.SetTeleporters(this, navigating ? encounter!.NativeTeleporters(viewer!) : []);
        PredictedDamage = [];
        PlannedFacing = null;
        PlannedTargetId = 0;
        PlannedClearTargetId = 0;
        InterruptTargetIds = navigating ? encounter!.InterruptTargets.Select(a => a.Actor.Id).ToArray() : [];
        MechanicHintsText = PredictedDamageText = null;
        if (enabled && encounter != null)
        {
            // Capture AI before DetermineArena's draw side effect. The old
            // DrawHost queries its public text again after the drawing pass.
            if (encounter.UsesDrawnArena && frameworkDrawing && viewer != null
                && encounter.Party.Any(p => p.EntityId == viewer.Actor.Id)
                && (MasterPlayerSettings.Instance.EnableRadar || MasterPlayerSettings.Instance.EnableRadarOverlay))
            {
                if (encounter.IsOzma)
                {
                    _ = encounter.Hints(viewer).ToArray();
                    encounter.ObserveOzmaDrawing(viewer);
                }
                else if (encounter.IsCll1) encounter.ObserveCll1Drawing(viewer);
                else if (encounter.IsOwain) encounter.ObserveOwainDrawing(viewer);
                else if (encounter.IsArachne) encounter.ObserveArachneDrawing(viewer);
                else encounter.ObserveCll4Drawing(viewer);
            }
            if (encounter.UsesDrawnArena && player != null)
            {
                var displayCenter = encounter.Center with { Y = player.Position.Y };
                var displayArena = encounter.HostArena switch
                {
                    AllianceArenaGeometry alliance => (IGeometryShape)alliance.AtHeight(player.Position.Y),
                    PolygonRegionGeometry region => region.AtHeight(player.Position.Y),
                    _ => new WorldPolygonGeometry(encounter.HostArena.GetContours().Single()
                        .Select(p => p with { Y = player.Position.Y }), displayCenter),
                };
                frame.Preview("bozja/arena", displayArena, outline: true);
            }
            var cll3Drawing = !(encounter.IsCll3 || encounter.IsBaldesion || encounter.UsesStayBomb)
                || MasterPlayerSettings.Instance.EnableRadar || MasterPlayerSettings.Instance.EnableRadarOverlay;
            var globalHints = cll3Drawing
                ? encounter.GlobalHints().Concat(viewer == null ? [] : encounter.VirtueDiagnostics(viewer)).ToArray() : [];
            MechanicHintsText = globalHints.Length == 0 ? null : string.Join("；", globalHints);
            var visible = encounter.Visible(viewer).ToArray();
            var towerViews = viewer == null ? [] : encounter.TowerViews(viewer).ToArray();
            var mineViews = viewer == null ? [] : encounter.MineViews(viewer).ToArray();
            // Source draws every component background in activation order,
            // followed by the tower foreground pass.
            frame.Runtime = runtime;
            frame.Encounter = encounter;
            frame.Enabled = enabled;
            frame.Navigating = navigating;
            frame.Cll3Drawing = cll3Drawing;
            frame.GlobalHints = globalHints;
            frame.Visible = visible;
            frame.TowerViews = towerViews;
            frame.MineViews = mineViews;
            DrawComponentBackgrounds(frame);
            if (viewer != null)
            {
                // The old host captures AI diagnostics before AddHints clears a dead slot.
                var bombActivation = encounter.DiabloBombActivation(viewer);
                // Ordinary event renders retain the Framework AI publication,
                // including its countdown, after drawing has cleared dead slots.
                var cll3ModeText = preparedStayModeOwner is { } modeOwner
                    && modeOwner.Encounter == encounter && modeOwner.Version == encounter.LoadVersion
                    && modeOwner.Viewer == viewer.Actor.Id ? preparedStayModeText : null;
                // Capture queries StayMove before DrawHost queries its public
                // hints again. With both views asleep neither query runs.
                if ((encounter.IsCll3 || encounter.IsArt) && cll3Drawing) _ = encounter.Hints(viewer).ToArray();
                if (encounter.IsUltimaCataclysm && frameworkDrawing && cll3Drawing)
                    _ = encounter.Hints(viewer).ToArray();
                // Event redraws must not consume Ozma's dead slot before the
                // next Framework AI capture and its two source draw queries.
                var hints = cll3Drawing ? encounter.Hints(viewer, consumeOzmaState: frameworkDrawing).ToArray() : [];
                var texts = globalHints.Concat(hints.Select(h => h.Risky ? h.Text : $"{h.Text}（已满足）")).ToArray();
                MechanicHintsText = texts.Length == 0 ? null : string.Join("；", texts);
                if (bombActivation != default)
                    MechanicHintsText = string.Join("；", new[] { MechanicHintsText,
                        bombActivation > CurrentTime ? $"Pyretic：{(bombActivation - CurrentTime).TotalSeconds:F1}s 后生效" : "Pyretic：生效中" }.Where(t => t != null));
                if (encounter.CuchMisdirection(viewer))
                    MechanicHintsText = string.Join("；", new[] { MechanicHintsText, "Misdirection：生效中" }.Where(t => t != null));
                if (cll3ModeText != null)
                    MechanicHintsText = string.Join("；", new[] { MechanicHintsText, cll3ModeText }.Where(t => t != null));
                if (encounter.IsArt)
                    foreach (var chaser in encounter.ArtChasers)
                    {
                        var key = $"bozja/art/chase/{chaser.Generation}";
                        wanted.Add(key);
                        order.Add(key);
                        publish.Add(() => Draw.AddLinePreview(key, chaser.Previous with { Y = player!.Position.Y },
                            chaser.Target.Actor.Position with { Y = player.Position.Y }, false));
                    }
                DrawPriorityMarkers(frame);
                foreach (var rule in encounter.ActiveRules)
                {
                    DrawRulesFromRoleDefense(frame, rule);
                    DrawRulesFromShantoto(frame, rule);
                    DrawRulesFromDrsPart1(frame, rule);
                    DrawRulesFromDawntrailChaotic(frame, rule);
                    DrawRulesFromC02Amr(frame, rule);
                    DrawRulesFromC01Amt(frame, rule);
                    DrawRulesFromFalseIdol(frame, rule);
                    DrawRulesFromZeless(frame, rule);
                    DrawRulesFromTturuhhetso(frame, rule);
                }
                DrawEnemyOutputsFromMoko(frame);
                DrawEnemyOutputsFromDrsPart1(frame);
            }
        }
        if (timeError != null) MechanicHintsText = timeError;
        else if (region.Encounters.FirstOrDefault(e => e.SuperiorLoadError != null)?.SuperiorLoadError is { } loadError)
            MechanicHintsText = string.Join("；", new[] { MechanicHintsText, loadError }.Where(t => t != null));
        foreach (var old in drawing.Where(k => !wanted.Contains(k)).ToArray()) Draw.Remove(old);
        foreach (var submit in publish) submit();
        Draw.SetPreviewOrder(order, interleaveLines: region?.Encounters.Any(e => e.IsAlthyk || e.IsEnenra || e.IsDawntrailQuest || e.IsNophica || e.IsThaliak || e.IsHalone || e.IsMenphina || e.IsNaldthal || e.IsRhalgrDestroyer || e.IsAzeyma || e.IsByregot || e.IsFalseIdol || e.IsAllianceNox || e.IsEngels || e.IsRidorana || e.IsAegis || e.IsSuperiorFlight || e.IsHeavyFlight || e.IsCompound || e.IsKnave || e.IsMateus) == true);
        drawing.Clear();
        drawing.UnionWith(wanted);
        Hints.SetFacing(PlannedFacing);
        if (navigating && encounter!.IsMerchantObjects && PlannedTargetId == 0
            && encounter.Primary is { } merchantPrimary && encounter.MerchantObjectTargetPriority(merchantPrimary.Actor) == -2)
            PlannedClearTargetId = player!.TargetId is not (0 or 0xE0000000) ? player.TargetId : merchantPrimary.Actor.Id;
        Hints.SetTarget(PlannedTargetId, PlannedClearTargetId);
        sugarJumpControl.Update(navigating && ((encounter!.IsSugarNormal && encounter.SugarWantJump(viewer!)) || (encounter.IsM06SSugarRiot && encounter.M06SWantJump(viewer!))),
            navigating && !IsReplay && MasterPlayerSettings.Instance.EnableSmartMovement && runtime.Setting.MovementAllowed,
            player, CurrentTime, CaduceusJumpControl.Jump);
        runtime.RequestAutomaticMovement(this, navigating && !IsReplay,
            hardSafetyMargin: MasterPlayerSettings.Instance.DodgeDangerMargin, arenaSafetyMargin: 0);
    }

    private void ClearPreparedArena()
    {
        preparedArenaNavigation = [];
        preparedArenaDamage = [];
        preparedArenaFacing = null;
        preparedArenaBoundary = null;
        preparedArenaCenter = default;
        preparedArenaRadius = 0;
        preparedArenaOwner = null;
    }

    private void ReleaseBoundary()
    {
        var manager = MasterPlayerPlugin.Instance?.SafeZone.Manager;
        if (boundary != null && manager != null
            && ReferenceEquals(manager.BuildSnapshot(CurrentTime).ArenaBoundary, boundary)) manager.ClearArenaBoundary();
        boundary = null;
        boundarySource = null;
    }

    private void Clear()
    {
        foreach (var area in areas.Values)
            foreach (var handle in area.Handles) SafeZone.Remove(handle);
        areas.Clear();
        foreach (var key in drawing) Draw.Remove(key);
        drawing.Clear();
        ReleaseBoundary();
        region.Clear();
        preparedBurnNavigation = [];
        ClearPreparedArena();
        frameworkDrawing = false;
        pendingEvents.Clear();
        lastAnimation.Clear();
        frameAnimations.Clear();
        sampledActors = [];
        preparedStayModeText = null;
        preparedStayModeOwner = null;
        reportedTimeError = null;
        reportedLoadError = null;
        PredictedDamage = [];
        InterruptTargetIds = [];
        PlannedFacing = null;
        PlannedTargetId = 0;
        PlannedClearTargetId = 0;
        Hints.SetFacing(null);
        Hints.SetTarget(0);
        MechanicHintsText = PredictedDamageText = null;
        MasterPlayerPlugin.Instance?.SafeZone.SetTeleporters(this, []);
        MasterPlayerPlugin.Instance?.SafeZone.RequestAutomaticMovement(this, false);
        sugarJumpControl.Clear();
        nextScan = default;
        observedVersion = -1;
        needsFrameworkScan = false;
    }

    protected override void OnStop() => Clear();
    protected override void OnMovementDisabled()
    {
        sugarJumpControl.Clear();
        MasterPlayerPlugin.Instance?.SafeZone.SetTeleporters(this, []);
        MasterPlayerPlugin.Instance?.SafeZone.RequestAutomaticMovement(this, false);
    }

    protected override void OnCurrentPlayerChanged(ulong previous, ulong current)
    {
        nextScan = default;
        Render();
    }
}
