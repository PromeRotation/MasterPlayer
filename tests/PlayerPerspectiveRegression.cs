using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using MasterPlayer;
using MasterPlayer.Replay;
using MasterPlayer.Scripting;
using MasterPlayer.Spatial.SafeZone;
using PromeRotation.GreenMoveSystem;

internal static class PlayerPerspectiveRegression
{
    public static unsafe void Run(Action<string, Action> run)
    {
        run("ARR perspective preserves the Blunderville Director clock and clears personal carry history", () =>
        {
            var race = new MasterPlayer.Mechanics.Blunderville.BlundervilleRaceState();
            var now = DateTime.UtcNow;
            race.Director(MasterPlayer.Mechanics.Blunderville.BlundervilleRaceState.DirectorInstance, 0x80000001, 0x4E30, 0, 0, 0, now);
            var course = race.Course;
            var started = race.StartedAt;
            Check(race.IsRacing && race.StartedByDirector, "Missing initial Director clock.");
            race.SynchronizeStatuses([new(3704, 35, now.AddSeconds(30))], now);
            race.ResetPerspective();
            Check(race.Course == course && race.IsRacing && race.StartedByDirector && race.StartedAt == started,
                "Switching perspective reset the shared arena clock.");
            Check(race.CarryCrystalParam == 0 && race.LastCrystalParam == 0 && !race.FailedDelivery,
                "Switching perspective retained another actor's crystal history.");
            race.Director(MasterPlayer.Mechanics.Blunderville.BlundervilleRaceState.DirectorInstance, 7, 0, 0, 0, 0, now);
            race.ResetPerspective();
            Check(race.IsRacing && !race.Qualified, "Another actor's qualification ended the viewed actor's race.");
            race.Director(MasterPlayer.Mechanics.Blunderville.BlundervilleRaceState.DirectorInstance, 6, 0, 0, 0, 0, now);
            race.ResetPerspective();
            Check(!race.IsRacing, "Switching perspective restarted an ended round.");
        });
        run("ARR perspective follows camera and spectator selections without following combat targets", () =>
        {
            using var scope = new Scope();
            scope.Target->TargetObjectId = 2;
            scope.Selected = 2;
            scope.Spectator->FocusObjectId = 2;
            Check(PlayerPerspective.GetId() == 1, "A normal hard target changed the local perspective.");
            scope.Playback = true;
            foreach (var inCombat in new[] { false, true })
            {
                scope.InCombat = inCombat;
                // In spectator mode SetHardTarget writes FocusObjectId, leaving
                // TargetSystem's hard target / derived TargetObjectId independent.
                foreach (var viewed in new uint[] { 1, 2, 1 })
                {
                    scope.Spectator->FocusObjectId = viewed;
                    foreach (var target in new uint[] { 1, 2, 99, 0 })
                    {
                        scope.Selected = target;
                        scope.Target->TargetObjectId = target;
                        Check(PlayerPerspective.GetId() == viewed,
                            $"ARR followed target {target} instead of spectator {viewed} (combat={inCombat}).");
                        Check(PlayerPerspective.LivePlayer!.Position.X == (viewed == 2 ? 12 : 0),
                            "The route origin did not switch with the spectator.");
                    }
                }
            }
            scope.Selected = 2;
            scope.Target->TargetObjectId = 2;
            foreach (var id in new uint[] { 0, 0xE0000000, 99 })
            {
                scope.Spectator->FocusObjectId = id;
                Check(PlayerPerspective.GetId() == 0 && PlayerPerspective.LivePlayer == null,
                    "Missing or non-player spectator fell back to a target or the local player.");
            }
            scope.ControlSystem->SpectatorSystem = null;
            Check(PlayerPerspective.GetId() == 1, "ARR's initial attached camera lost the recorded player.");
            scope.Target->IdleCamTarget = scope.CameraTarget;
            foreach (var inCombat in new[] { false, true })
            {
                scope.InCombat = inCombat;
                foreach (var viewed in new uint[] { 2, 1, 2 })
                {
                    scope.CameraTarget->EntityId = viewed;
                    foreach (var target in new uint[] { 1, 2, 99, 0 })
                    {
                        scope.Selected = target;
                        scope.Target->TargetObjectId = target;
                        Check(PlayerPerspective.GetId() == viewed,
                            $"ARR camera {viewed} followed recorder/target {target} (combat={inCombat}).");
                        Check(PlayerPerspective.LivePlayer!.Position.X == (viewed == 2 ? 12 : 0),
                            "The route origin did not switch with the ARR camera.");
                    }
                }
            }
            foreach (var id in new uint[] { 0, 0xE0000000, 99 })
            {
                scope.CameraTarget->EntityId = id;
                Check(PlayerPerspective.GetId() == 0, "Invalid ARR camera anchor fell back to recorder/target.");
            }
            scope.Target->IdleCamTarget = null;
            Check(PlayerPerspective.GetId() == 1, "Returning from selected ARR camera retained the old player.");
            scope.ControlSystem->LocalPlayerEntityId = 2;
            Check(PlayerPerspective.GetId() == 2, "Attached ARR ignored the native control player.");
            foreach (var id in new uint[] { 0, 0xE0000000, 99 })
            {
                scope.ControlSystem->LocalPlayerEntityId = id;
                Check(PlayerPerspective.GetId() == 0, "Invalid ARR control player fell back to a target or local object.");
            }
            scope.ControlSystem->LocalPlayerEntityId = 1;
            scope.ControlSystem->SpectatorSystem = scope.Spectator;
            scope.Spectator->FocusObjectId = 2;
            Check(PlayerPerspective.GetId() == 2, "Switching from attached ARR to a spectator retained the recorder.");
            scope.ControlSystem->SpectatorSystem = null;
            Check(PlayerPerspective.GetId() == 1, "Returning to the recorded player retained the spectator.");
            scope.Playback = false;
            Check(PlayerPerspective.GetId() == 1 && !PlayerPerspective.IsReplay, "Leaving ARR did not restore the local player.");
            Check(Marshal.OffsetOf<Control>(nameof(Control.SpectatorSystem)).ToInt32() == 0x7688
                && Marshal.OffsetOf<Control>(nameof(Control.LocalPlayerEntityId)).ToInt32() == 0x7698
                && Marshal.OffsetOf<Control>(nameof(Control.TargetSystem)).ToInt32() == 0x190
                && Marshal.OffsetOf<TargetSystem>(nameof(TargetSystem.IdleCamTarget)).ToInt32() == 0xA0
                && Marshal.OffsetOf<SpectatorSystem>(nameof(SpectatorSystem.FocusObjectId)).ToInt32() == 0xAC,
                "Review the installed CN spectator layout against the client's selection path.");
        });
        run("ARR perspective keeps offline world isolation even when its player is missing", () =>
        {
            using var scope = new Scope { Playback = true };
            scope.Spectator->FocusObjectId = 2;
            var world = new ReplayWorldState();
            world.Apply(new() { Full = true, LocalPlayerId = 42, Actors = [new() { Id = 42, Position = new(7, 0, 9) }] });
            scope.RejectLiveReads = true;
            Check(PlayerPerspective.GetId(world) == 42 && PlayerPerspective.Capture(world, DateTime.UtcNow)?.Position.X == 7,
                "Offline replay read ARR or the live object table.");
            world.Apply(new() { LocalPlayerId = 42, Removed = [42] });
            Check(PlayerPerspective.GetId(world) == 0 && PlayerPerspective.Capture(world, DateTime.UtcNow) == null,
                "Missing recorded player fell back to a live player.");
        });
        run("ARR perspective still solves routes but never dispatches movement", () =>
        {
            using var scope = new Scope { Playback = true };
            scope.ControlSystem->SpectatorSystem = null; // Real ARR initial playback, before selecting another player.
            var calls = 0;
            var movement = ScriptServiceProxy.Create<IGreenMoveSystem>((name, _) => name switch
            {
                "get_IsRunning" => false,
                "GetStatus" => default(GreenMoveStatus),
                _ => throw new InvalidOperationException($"ARR issued native movement: {name} ({++calls})")
            });
            using var plugin = new MasterPlayerPlugin(movement);
            var runtime = plugin.SafeZone;
            runtime.Setting.EnableSafeZone = runtime.Setting.EnableAutoMovement = true;
            runtime.Registry.SetArenaBoundary(new MasterPlayer.Spatial.Geometry.CircleGeometry(new(10, 0, 0), 30));
            runtime.Registry.AddPersistentSafeArea(new CircleTemplate(1), new StaticTransform(new(15, 0, 0), 0));
            for (var i = 0; i < 100 && runtime.MovementStatus.LatestSolution == null; ++i)
            { runtime.Update(1, true); Thread.Sleep(10); }
            Check(runtime.MovementStatus.LatestSolution?.IsSuccess == true && calls == 0, "ARR did not produce a preview-only solution.");
            var previous = runtime.MovementStatus.LatestSolution;
            scope.Target->IdleCamTarget = scope.CameraTarget;
            scope.CameraTarget->EntityId = 2;
            runtime.Update(1, true);
            Check(!ReferenceEquals(previous, runtime.MovementStatus.LatestSolution), "Switching the ARR camera retained the previous route.");
            scope.CameraTarget->EntityId = 0;
            runtime.Update(1, true);
            Check(runtime.MovementStatus.LatestSolution == null, "Missing perspective retained the previous route.");
            scope.CameraTarget->EntityId = 2;
            runtime.Update(1, true);
            Check(!runtime.MovementStatus.HasControl && calls == 0, "Switching perspective acquired control.");
        });
    }

    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

    private sealed unsafe class Scope : IDisposable
    {
        private readonly IObjectTable _objects = Svc.Objects;
        private readonly ICondition _condition = Svc.Condition;
        private readonly ITargetManager _targets = Svc.Targets;
        private readonly nint _targetAddress = TargetSystem.Addresses.Instance.Value;
        private readonly nint _controlAddress = Control.Addresses.Instance.Value;
        public Control* ControlSystem { get; } = (Control*)NativeMemory.AllocZeroed((nuint)sizeof(Control));
        public SpectatorSystem* Spectator { get; } = (SpectatorSystem*)NativeMemory.AllocZeroed((nuint)sizeof(SpectatorSystem));
        public FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject* CameraTarget { get; }
            = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)NativeMemory.AllocZeroed(
                (nuint)sizeof(FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject));
        public TargetSystem* Target => &ControlSystem->TargetSystem;
        public bool Playback, InCombat, RejectLiveReads;
        public uint Selected;
        public Scope()
        {
            var a = Player(1, 0); var b = Player(2, 12);
            var enemy = ScriptServiceProxy.Create<IGameObject>((_, _) => throw new InvalidOperationException("Enemy target was used as a player."));
            ControlSystem->LocalPlayerEntityId = 1;
            ControlSystem->SpectatorSystem = Spectator;
            Control.Addresses.Instance.Value = (nint)ControlSystem;
            TargetSystem.Addresses.Instance.Value = (nint)Target;
            Set(nameof(Svc.Condition), ScriptServiceProxy.Create<ICondition>((name, args) =>
                name == "get_Item" && (ConditionFlag)args[0]! switch
                { ConditionFlag.DutyRecorderPlayback => Playback, ConditionFlag.InCombat => InCombat, _ => false }));
            Set(nameof(Svc.Targets), ScriptServiceProxy.Create<ITargetManager>((name, _) =>
            {
                if (RejectLiveReads) throw new InvalidOperationException("Offline touched live targets.");
                return name == "get_Target" ? Selected switch { 1 => a, 2 => b, 0 => null, _ => enemy }
                    : throw new NotSupportedException(name);
            }));
            Set(nameof(Svc.Objects), ScriptServiceProxy.Create<IObjectTable>((name, args) =>
            {
                if (RejectLiveReads) throw new InvalidOperationException("Offline touched live objects.");
                return name switch
                {
                    "get_LocalPlayer" => a,
                    "SearchByEntityId" => (uint)args[0]! switch { 1 => a, 2 => b, 99 => enemy, _ => null },
                    _ => throw new NotSupportedException(name)
                };
            }));
        }
        private static IPlayerCharacter Player(uint id, float x) => ScriptServiceProxy.Create<IPlayerCharacter>((name, _) => name switch
        {
            "get_EntityId" => id,
            "get_Position" => new Vector3(x, 0, 0),
            "get_Rotation" or "get_CurrentCastTime" or "get_TotalCastTime" => 0f,
            "get_IsDead" or "get_IsCasting" => false,
            _ => throw new NotSupportedException(name)
        });
        private static void Set(string name, object? value) => typeof(Svc).GetProperty(name)!.SetValue(null, value);
        public void Dispose()
        {
            Set(nameof(Svc.Objects), _objects); Set(nameof(Svc.Condition), _condition);
            Set(nameof(Svc.Targets), _targets);
            TargetSystem.Addresses.Instance.Value = _targetAddress;
            Control.Addresses.Instance.Value = _controlAddress;
            NativeMemory.Free(Spectator);
            NativeMemory.Free(CameraTarget);
            NativeMemory.Free(ControlSystem);
        }
    }
}
