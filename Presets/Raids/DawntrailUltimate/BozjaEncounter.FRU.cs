using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    internal bool IsFRU => Definition == DawntrailUltimateCatalog.FRU;

    internal BozjaActor? FruBossP1() => Primary is { Destroyed: false } p ? p : null;
    internal BozjaActor? FruBossP2() => fruBossP2;
    internal BozjaActor? FruIceVeil() => fruIceVeil;
    internal BozjaActor? FruBossP3() => fruBossP3;
    internal BozjaActor? FruBossP4Usurper() => fruBossP4Usurper;
    internal BozjaActor? FruBossP4Oracle() => fruBossP4Oracle;
    internal BozjaActor? FruBossP5() => fruBossP5;

    private BozjaActor? fruBossP2;
    private BozjaActor? fruIceVeil;
    private BozjaActor? fruBossP3;
    private BozjaActor? fruBossP4Usurper;
    private BozjaActor? fruBossP4Oracle;
    private BozjaActor? fruBossP5;

    private static bool FruIsSupport(BozjaActor a) => AlthykTank(a) || EwExHealer(a);
    private static bool FruIsDD(BozjaActor a) => !FruIsSupport(a);
    private static bool FruIsMelee(BozjaActor a) => a.Actor.ClassJob is 2 or 4 or 20 or 22 or 29 or 30 or 34 or 39 or 41;

    private void ClearFruState()
    {
        ClearFruP12State();
        ClearFruP345State();
        fruBossP2 = null;
        fruIceVeil = null;
        fruBossP3 = null;
        fruBossP4Usurper = null;
        fruBossP4Oracle = null;
        fruBossP5 = null;
    }

    private void ClearFruComponent(string name)
    {
        if (ClearFruP12Component(name)) return;
        ClearFruP345Component(name);
    }

    private void ActivateFruRule(BozjaRule rule, string name)
    {
        if (ActivateFruP12Rule(rule, name)) return;
        ActivateFruP345Rule(rule, name);
    }

    private static bool FruActorDeadOr1Hp(BozjaActor? a, bool valueIfNull)
        => a == null ? valueIfNull : (a.Destroyed || a.Actor.Dead || a.Actor.Hp <= 1u);

    private void UpdateFRU()
    {
        if (StormbloodUltimateTimeline == null)
        {
            StormbloodUltimatePhase = 0;
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        void CachePhaseActors()
        {
            switch (StormbloodUltimatePhase)
            {
                case 1:
                    fruBossP2 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x459Fu);
                    fruIceVeil ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x45A5u);
                    break;
                case 2:
                    fruBossP3 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x45A7u);
                    fruBossP4Usurper ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x45A9u);
                    fruBossP4Oracle ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x45ABu);
                    break;
                case 3:
                    fruBossP5 ??= Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x45AFu);
                    break;
            }
        }

        // Mirror FRU.UpdateModule() actor caching per phase
        CachePhaseActors();

        // Re-check phase transitions matching FRUStates.cs Raw.Update predicates
        while (true)
        {
            var p1Dead = Primary?.Actor.Dead ?? false;
            var transition = StormbloodUltimatePhase switch
            {
                0 => Primary == null || Primary.Destroyed || Primary.Actor.Dead,
                1 => !p1Dead
                    || (fruBossP2?.Destroyed ?? false)
                    || (fruIceVeil != null && (fruIceVeil.Destroyed || fruIceVeil.Actor.Dead)),
                2 => !p1Dead
                    || ((fruBossP2?.Destroyed ?? false)
                        && (fruBossP3?.Destroyed ?? true)
                        && FruActorDeadOr1Hp(fruBossP4Oracle, true)
                        && FruActorDeadOr1Hp(fruBossP4Usurper, true)),
                3 => !p1Dead
                    || ((fruBossP4Oracle == null || fruBossP4Oracle.Destroyed || fruBossP4Oracle.Actor.Dead)
                        && (fruBossP5 == null || fruBossP5.Destroyed || fruBossP5.Actor.Dead)),
                _ => false,
            };
            if (!transition) break;
            var oldPhase = StormbloodUltimatePhase;
            StormbloodUltimateTimeline?.Stop();
            foreach (var r in sbUltActiveRules.ToArray())
            {
                // P2Intermission has KeepOnPhaseChange => true until P3Junction exits
                if (oldPhase == 1 && r.Component == "P2Intermission") continue;
                DeactivateStormbloodUltimateRule(r.Component);
            }
            if (oldPhase == 3)
            {
                Active = false;
                Completed = fruBossP5?.Actor.Dead == true;
                return;
            }
            StormbloodUltimatePhase = oldPhase + 1;
            CachePhaseActors();
            StormbloodUltimateTimeline = new(this);
            StormbloodUltimateTimeline.Begin();
        }

        StormbloodUltimateTimeline?.Update();
        if (!Active) return;

        UpdateFruP12();
        UpdateFruP345();
    }

    private void ObserveFruInitialTether(BozjaActor actor, string? onlyRule = null)
        => ObserveFruTether(actor, (actor.ObservedTether.Id, actor.ObservedTether.Target), false, onlyRule);

    private void ObserveFruMapEffect(byte index, uint state)
    {
        if (index == 0x18 && SbUltHas("P2Intermission"))
        {
            if (state == 0x00020001u)
            {
                Arena = DawntrailUltimateCatalog.FRUIntermissionArena;
                sbUltSampleRadius = 20f;
            }
            else if (state == 0x00080004u)
            {
                Arena = DawntrailUltimateCatalog.FRUArenaCircle20;
                sbUltSampleRadius = 20f;
            }
        }
        if (SbUltHas("P2MirrorMirrorReflectedScytheKickBlue") && index is >= 0x01 and <= 0x08 && state == 0x00020001u)
        {
            var deg = (225f - index * 45f) * (MathF.PI / 180f);
            fruMirrorBlueDir = new(MathF.Sin(deg), 0f, MathF.Cos(deg));
        }
        if (SbUltHas("P2MirrorMirrorHouseOfLight") && index is >= 0x01 and <= 0x08 && state == 0x00020001u)
        {
            fruMirrorHouseBlueRad = (225f - index * 45f) * (MathF.PI / 180f);
        }
        if (SbUltHas("P5ParadiseRegainedTowers") && index is >= 51 and <= 53 && state == 0x00020001u)
        {
            var dir = index switch
            {
                51 => -120f * (MathF.PI / 180f),
                52 => 120f * (MathF.PI / 180f),
                _ => 0f,
            };
            var pos = Center + new Vector3(7f * MathF.Sin(dir), 0f, 7f * MathF.Cos(dir));
            ulong forbidden = 0;
            foreach (var (s, p) in SbExLivingParty(true))
                if (s is >= 0 and < 64 && AlthykTank(p))
                    forbidden |= 1UL << s;
            fruParadiseTowers.Add(new(pos, 3f, 2, 2, forbidden, Now.AddSeconds(9.5d)));
        }
    }

    private void ObserveFruPlayActionTimeline(BozjaActor actor, ushort id)
    {
        if (SbUltHas("P2ShiningArmor") && actor.Actor.Oid == 0x459Fu && id == 0x1E43)
        {
            fruShiningArmorSource = actor;
            fruShiningArmorAct = Now.AddSeconds(7.2d);
        }
    }

    internal void ObserveFruModelState(BozjaActor actor, byte model, byte first, byte second)
    {
        if (SbUltHas("P1UtopianSkyBlastingZone") && actor.Actor.Oid == 0x459Cu && model == 4)
        {
            var act = Now.AddSeconds(9.1d);
            fruBlastingZoneAct = act;
            fruBlastingZoneAoes.Add(EwExMakeCast(SbUltRule("P1UtopianSkyBlastingZone")!, actor,
                DawntrailUltimateCatalog.FruRect50x8, actor.Actor.Position, actor.Actor.Rotation, act));
            var deg = MathF.Atan2(actor.Actor.Position.X - Center.X, actor.Actor.Position.Z - Center.Z) * (180f / MathF.PI);
            var spot = ((int)MathF.Round((-deg + 180f) / 45f)) & 7;
            fruBlastingDangerSpots |= 1 << spot;
        }
    }

    private void ObserveFruActorCreated(BozjaActor actor)
    {
        if (SbUltHas("P4CrystallizeTimeDragonHead"))
        {
            if (actor.Actor.Oid == 0x45ACu)
            {
                fruCtHeads.Add((actor, actor.Actor.Position.X > Center.X ? 1 : -1));
            }
            else if (actor.Actor.Oid == 0x1EBD41u)
            {
                var mech = actor.Actor.Position.X < Center.X
                    ? FruAssignCtPuddle(FruCtMechanic.FangEruption, FruCtMechanic.FangBlizzard)
                    : FruAssignCtPuddle(FruCtMechanic.FangDarkness, FruCtMechanic.FangWater);
                fruCtPuddles.Add((actor, mech));
            }
        }
        if (SbUltHas("P4CrystallizeTimeMaelstrom") && actor.Actor.Oid == 0x45ADu)
        {
            fruCtMaelstroms.Add(EwExMakeCast(SbUltRule("P4CrystallizeTimeMaelstrom")!, actor,
                DawntrailUltimateCatalog.FruCircle12, SbExQuantized(actor.Actor.Position), actor.Actor.Rotation, Now.AddSeconds(13.2d)));
            fruCtMaelstroms.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
        }
        if (SbUltHas("P3Apocalypse") && actor.Actor.Oid == 0x1EB0FFu)
        {
            var off = actor.Actor.Position - Center;
            if (DistanceSquared(actor.Actor.Position, Center) < 1f)
            {
                fruApocStarting ??= actor.Actor.Rotation;
            }
            else if (fruApocRot == 0f)
            {
                fruApocRot = SbExNormalizeAngle(actor.Actor.Rotation - MathF.Atan2(off.X, off.Z)) * 0.5f;
            }
        }
        if (SbUltHas("P5FulgentBlade") && actor.Actor.Oid == 0x1EBBF7u)
        {
            var dx = actor.Actor.Position.X - Center.X;
            var dz = actor.Actor.Position.Z - Center.Z;
            var len = MathF.Sqrt(dx * dx + dz * dz);
            var inv = len > 0f ? 1f / len : 0f;
            var dir = len > 0f ? new Vector3(dx * inv, 0f, dz * inv) : default;
            fruFulgentLines.Add((actor, dir));
            fruFulgentInitSafe -= dir;
            if (fruFulgentLines.Count == 6)
            {
                fruFulgentLines.Sort((a, b) =>
                    (a.Dir.X * fruFulgentInitSafe.Z - a.Dir.Z * fruFulgentInitSafe.X)
                    .CompareTo(b.Dir.X * fruFulgentInitSafe.Z - b.Dir.Z * fruFulgentInitSafe.X));
            }
        }
    }

    private void ObserveFruTether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, string? onlyRule = null)
    {
        bool Match(string comp) => (onlyRule == null || onlyRule == comp) && SbUltHas(comp);
        var target = Actors.GetValueOrDefault(tether.Target);
        if (lost)
        {
            if (Match("P2LightRampant") && tether.Id is 110u or 111u)
            {
                var slot = SbExSlot(source);
                if (slot is >= 0 and < 64) fruLrTetherTargets[slot] = null;
            }
            return;
        }

        if (Match("P1BoundOfFaith") && tether.Id == 249u && target != null)
        {
            var act = Now.AddSeconds(10.6d);
            fruBoundOfFaithAct = act;
            fruBoundOfFaithStacks.Add(new(target, 6f, act, 4, 4, 0UL));
            if (fruBoundOfFaithStacks.Count == 2)
                FruComputeBoundOfFaithSafeSide();
        }
        if (Match("P1FallOfFaith") && tether.Id is 249u or 287u)
        {
            if (fruFallTetherTargets.Count < 64)
            {
                if (tether.Id == 249u) fruFallFireMask |= 1UL << fruFallTetherTargets.Count;
                if (target != null)
                {
                    fruFallTetherTargets.Add(target);
                    var slot = SbExSlot(target);
                    if (slot is >= 0 and < 64) fruFallPlayerOrder[slot] = fruFallTetherTargets.Count;
                }
            }
        }
        if (Match("P2LightRampant") && tether.Id is 110u or 111u)
        {
            var slot = SbExSlot(source);
            if (slot is >= 0 and < 64) fruLrTetherTargets[slot] = target;
        }
        if (Match("P3UltimateRelativity") && source.Actor.Oid == 0x45A8u && tether.Id == 134u)
        {
            fruRelNorth += source.Actor.Position - Center;
            if (++fruRelYellowTethers == 3)
                FruRelInitAssignments();
        }
        if (Match("P4DarklitDragonsong") && tether.Id == 110u)
        {
            var slot = SbExSlot(source);
            if (slot is >= 0 and < 64) fruDarklitTowerSoakers |= 1UL << slot;
            if (target != null) fruDarklitTethers.Add((source, target));
        }
        if (Match("P4DarklitDragonsongBrightHunger") && tether.Id == 110u && ++fruDarklitBhTethers == 4)
        {
            var act = Now.AddSeconds(10.4d);
            var allowed = fruDarklitTowerSoakers;
            var off = new Vector3(0f, 0f, 8f);
            fruDarklitTowers.Add(new(Center - off, 4f, 2, 2, 0xFFUL ^ allowed, act));
            fruDarklitTowers.Add(new(Center + off, 4f, 2, 2, 0xFFUL ^ allowed, act));
        }
        if (Match("P4DarklitDragonsongPathOfLight") && tether.Id == 110u)
        {
            var slot = SbExSlot(source);
            if (slot is >= 0 and < 64) fruDarklitPathForbidden |= 1UL << slot;
        }
        if (Match("P4CrystallizeTime") && tether.Id == 133u && source.Actor.Position.Z < Center.Z)
        {
            fruCtNorthSlow = source.Actor.Position - Center;
        }
        if (Match("P4CrystallizeTimeMaelstrom") && tether.Id is 133u or 134u)
        {
            var delay = tether.Id == 133u ? 18.3d : 7.7d;
            var pos = source.Actor.Position;
            for (var i = 0; i < fruCtMaelstroms.Count; ++i)
            {
                var aoe = fruCtMaelstroms[i];
                if (DistanceSquared(aoe.Origin, pos) <= 1f)
                {
                    fruCtMaelstroms[i] = aoe with { Activation = Now.AddSeconds(delay) };
                    fruCtMaelstroms.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
                    break;
                }
            }
        }
    }

    private void ObserveFruStatus(BozjaActor actor, ReplayStatus status, bool gain, string? onlyRule)
    {
        void Match(string comp, Action handler) { if ((onlyRule == null || onlyRule == comp) && SbUltHas(comp)) handler(); }
        var sid = status.Id;
        var slot = SbExSlot(actor);

        if (!gain)
        {
            Match("P2ThinIce", () => { if (sid == 911u && slot is >= 0 and < 64) fruThinIceMask &= ~(1UL << slot); });
            Match("P2Intermission", () => { if (sid == 775u) fruIntermissionIceVeilInvincible = false; });
            Match("P3UltimateRelativity", () => { if (sid == 2452u && false) {} if (sid == 4163u) --FruRelativityReturnStuns; });
            return;
        }

        Match("P1PowderMarkTrail", () =>
        {
            if (sid == 4166u) { fruPowderTarget = actor; fruPowderAct = status.ExpiresAt; }
        });
        Match("P2ThinIce", () => { if (sid == 911u && slot is >= 0 and < 64) fruThinIceMask |= 1UL << slot; });
        Match("P2TwinStillnessSilence", () => { if (sid == 911u && slot is >= 0 and < 64) fruTwinThinIce |= 1UL << slot; });
        Match("P2PowerfulLight", () =>
        {
            if (sid == 4159u) fruPowerfulLightStacks.Add(new(actor, 5f, status.ExpiresAt, 4, 4, 0UL));
        });
        Match("P2BrightHunger2", () =>
        {
            if (sid == 2257u && status.Param >= 3 && slot is >= 0 and < 64) fruBh2Forbidden |= 1UL << slot;
        });
        Match("P3UltimateRelativity", () =>
        {
            switch (sid)
            {
                case 2455u when slot is >= 0 and < 64:
                {
                    var rem = (status.ExpiresAt - Now).TotalSeconds;
                    var fire = rem < 15d ? 1 : rem < 25d ? 2 : 3;
                    fruRelStates[slot].FireOrder = fire;
                    fruRelStates[slot].LaserOrder = fire switch { 3 => 1, 1 => 2, _ => 3 };
                    break;
                }
                case 2462u when slot is >= 0 and < 64:
                    fruRelStates[slot].LaserOrder = FruIsSupport(actor) ? 2 : 1;
                    fruRelStates[slot].HaveDarkBlizzard = true;
                    break;
                case 2460u when slot is >= 0 and < 64:
                    fruRelStates[slot].HaveDarkEruption = true;
                    break;
                case 2464u when slot is >= 0 and < 64:
                    fruRelStates[slot].RewindOrder = (status.ExpiresAt - Now).TotalSeconds < 20d ? 1 : 2;
                    break;
                case 2970u:
                {
                    var rot = status.Param switch { 0x10D => 15f * (MathF.PI / 180f), 0x15C => -15f * (MathF.PI / 180f), _ => 0f };
                    if (rot != 0f) fruRelLaserRotations.Add((actor, rot, status.ExpiresAt));
                    break;
                }
                case 2452u when slot is >= 0 and < 64:
                    fruRelStates[slot].ReturnPos = actor.Actor.Position;
                    break;
                case 4163u:
                    ++FruRelativityReturnStuns;
                    break;
            }
        });
        Match("P3UltimateRelativityDarkFireUnholyDarkness", () =>
        {
            var rem = (status.ExpiresAt - Now).TotalSeconds;
            if (rem < 10d)
            {
                if (sid == 2454u) fruRelDfUdStacks.Add(new(actor, 6f, status.ExpiresAt, 5, 8, 0UL));
                else if (sid == 2455u) fruRelDfUdSpreads.Add(new(actor, 8f, status.ExpiresAt));
            }
        });
        Match("P3UltimateRelativityDarkBlizzard", () =>
        {
            if (sid == 2462u) { fruRelBlizzSources.Add(actor); fruRelBlizzAct = status.ExpiresAt; }
        });
        Match("P3UltimateRelativityShadoweye", () =>
        {
            if (sid == 2456u && slot is >= 0 and < 64 && SbUltHas("P3UltimateRelativity"))
                fruRelEyePositions.Add(fruRelStates[slot].ReturnPos);
            else if (sid == 2452u)
                fruRelEyeAct = status.ExpiresAt;
        });
        Match("P3ApocalypseDarkWater", () =>
        {
            if (sid == 2461u && slot is >= 0 and < 64)
            {
                var rem = (status.ExpiresAt - Now).TotalSeconds;
                fruApocWaterStates[slot].Expiration = status.ExpiresAt;
                fruApocWaterStates[slot].Order = rem < 15d ? 1 : rem < 34d ? 2 : 3;
                ++FruApocDarkWaterStatuses;
            }
        });
        Match("P4DarklitDragonsong", () =>
        {
            if (sid == 2461u && slot is >= 0 and < 64) fruDarklitStacksMask |= 1UL << slot;
        });
        Match("P4DarklitDragonsongDarkWater", () =>
        {
            if (sid == 2461u) fruDarklitWaterStacks.Add(new(actor, 6f, status.ExpiresAt, 4, 8, 0UL));
        });
        Match("P4CrystallizeTime", () =>
        {
            if (slot is < 0 or >= 64) return;
            switch (sid)
            {
                case 2460u: FruCtAssignMechanic(slot, FruCtMechanic.FangEruption); break;
                case 2461u: FruCtAssignMechanic(slot, FruCtMechanic.FangWater); break;
                case 2454u: FruCtAssignMechanic(slot, FruCtMechanic.FangDarkness); break;
                case 2462u: FruCtAssignMechanic(slot, FruCtMechanic.FangBlizzard, higherPrio: FruCtMechanic.ClawBlizzard); break;
                case 2463u: FruCtAssignMechanic(slot, FruCtMechanic.ClawAir); break;
                case 3263u:
                    if ((status.ExpiresAt - Now).TotalSeconds > 25d)
                        FruCtAssignMechanic(slot, FruCtMechanic.ClawAir);
                    else
                        FruCtAssignMechanic(slot, FruCtMechanic.ClawBlizzard, lowerPrio: FruCtMechanic.FangBlizzard);
                    break;
            }
        });
        Match("P4CrystallizeTimeDarkWater", () =>
        {
            if (sid == 2461u)
            {
                ulong forbidden = 0;
                for (var i = 0; i < 64; ++i)
                    if (fruCtMechanics[i] is FruCtMechanic.FangEruption or FruCtMechanic.ClawBlizzard)
                        forbidden |= 1UL << i;
                fruCtWaterStacks.Add(new(actor, 6f, status.ExpiresAt, 4, 4, forbidden));
            }
        });
        Match("P4CrystallizeTimeDarkEruption", () =>
        {
            if (sid == 2460u && Primary != null)
                fruCtEruptionBaits.Add(new(Primary, actor, DawntrailUltimateCatalog.FruCircle6, status.ExpiresAt));
        });
        Match("P4CrystallizeTimeDarkAero", () =>
        {
            if (sid == 2463u) { fruCtAeroSources.Add(actor); fruCtAeroAct = status.ExpiresAt; }
        });
        Match("P4CrystallizeTimeUnholyDarkness", () =>
        {
            if (sid == 2454u)
            {
                ulong forbidden = 0;
                for (var i = 0; i < 64; ++i)
                    if (fruCtMechanics[i] is FruCtMechanic.ClawBlizzard or FruCtMechanic.ClawAir)
                        forbidden |= 1UL << i;
                fruCtUnholyStacks.Add(new(actor, 6f, status.ExpiresAt, 5, 5, forbidden));
            }
        });
        Match("P4CrystallizeTimeRewind", () =>
        {
            if (sid == 2452u) FruCtRewindDone = true;
            else if (sid == 4163u) FruCtReturnDone = true;
        });
        Match("P5PolarizingStrikes", () =>
        {
            if (slot is < 0 or >= 64) return;
            if (sid == 4164u) fruPolarForbiddenLight |= 1UL << slot;
            else if (sid == 3323u) fruPolarForbiddenDark |= 1UL << slot;
        });
    }

    private void ObserveFruIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        var slot = SbExSlot(actor);
        if (SbUltHas("P2FrigidStone") && icon == 345u)
            fruFrigidStoneBaits.Add(new(actor, actor, DawntrailUltimateCatalog.FruCircle5, Now.AddSeconds(8.1d)));
        if (SbUltHas("P2DiamondDustHouseOfLight") && icon == 345u && slot is >= 0 and < 64)
            fruDdHouseForbidden |= 1UL << slot;
        if (SbUltHas("P2HallowedRay") && icon == 525u)
        {
            fruHallowedRaySource = actor;
            fruHallowedRayAct = Now.AddSeconds(5.7d);
            Array.Clear(fruHallowedRayRoles);
            foreach (var (s, p) in SbExLivingParty(true))
                if (s is >= 0 and < 64)
                    fruHallowedRayRoles[s] = p.Actor.Id == targetId ? 2 : 1; // 2=Target, 1=Share
        }
        if (SbUltHas("P2LuminousHammer") && icon == 375u)
            fruLuminousBaits.Add(new(actor, actor, DawntrailUltimateCatalog.FruCircle6, Now.AddSeconds(7.1d)));
        if (SbUltHas("P2BrightHunger1") && icon == 375u && slot is >= 0 and < 64)
        {
            fruBh1Forbidden |= 1UL << slot;
            FruRebuildBh1Towers();
        }
        if (SbUltHas("P3ApocalypseDarkEruption") && icon == 139u)
            fruApocEruptionSpreads.Add(new(actor, 6f, Now.AddSeconds(5.1d)));
    }

    private bool StartFRU(BozjaActor actor, BozjaRule rule)
    {
        if (StartFruP12(actor, rule)) return true;
        return StartFruP345(actor, rule);
    }

    private bool FinishFRU(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (FinishFruP12(actor, rule, spell)) return true;
        return FinishFruP345(actor, rule, spell);
    }

    private void ObserveFruEffect(BozjaActor caster, uint action, ulong target, Vector3 position, ulong[]? targets, ushort? rotationInt = null)
    {
        ObserveFruP12Effect(caster, action, target, position, targets, rotationInt);
        ObserveFruP345Effect(caster, action, target, position, targets, rotationInt);
    }

    private IEnumerable<BozjaAoe> FruVisible(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var a in FruP12Visible(viewer, rule)) yield return a;
        foreach (var a in FruP345Visible(viewer, rule)) yield return a;
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> FruForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var o in FruP12ForegroundOutlines(viewer, rule)) yield return o;
        foreach (var o in FruP345ForegroundOutlines(viewer, rule)) yield return o;
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool NoColor)> FruForegroundLines(BozjaRule rule)
    {
        foreach (var l in FruP12ForegroundLines(rule)) yield return l;
        foreach (var l in FruP345ForegroundLines(rule)) yield return l;
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> FruMovements(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var m in FruP12Movements(viewer, rule)) yield return m;
        foreach (var m in FruP345Movements(viewer, rule)) yield return m;
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool ObjectColor, bool CyanColor)> FruImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var p in FruP12ImportantPlayers(viewer, rule)) yield return p;
        foreach (var p in FruP345ImportantPlayers(viewer, rule)) yield return p;
    }

    private IEnumerable<(BozjaActor Actor, bool IsObject, bool IsDanger)> FruDrawActors()
    {
        if (StormbloodUltimatePhase == 0)
        {
            if (FruBossP1() is { } p1) yield return (p1, false, false);
        }
        else if (StormbloodUltimatePhase == 1)
        {
            if (FruBossP2() is { } p2) yield return (p2, false, false);
        }
        else if (StormbloodUltimatePhase == 2)
        {
            if (FruBossP3() is { } p3) yield return (p3, false, false);
            if (FruBossP4Usurper() is { } u) yield return (u, false, false);
            if (FruBossP4Oracle() is { } o) yield return (o, false, false);
        }
        else if (StormbloodUltimatePhase == 3)
        {
            if (FruBossP5() is { } p5) yield return (p5, false, false);
        }

        if (SbUltHas("P2TwinStillnessSilence") && Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x45A0u) is { } oracle)
            yield return (oracle, true, false);
        if (SbUltHas("P2MirrorMirrorReflectedScytheKickRed"))
            foreach (var c in Casts.Where(c => c.Rule.Component == "P2MirrorMirrorReflectedScytheKickRed"))
                yield return (new BozjaActor(c.Source.Actor with { Position = c.Origin, Rotation = c.Rotation }), true, false);
        if (SbUltHas("P2Intermission"))
        {
            foreach (var c in FruIntermissionCrystalsOfLight()) yield return (c, false, false);
            foreach (var c in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x45A4u)) yield return (c, true, false);
            if (FruIceVeil() is { Destroyed: false } iv) yield return (iv, fruIntermissionIceVeilInvincible, false);
        }
        if (SbUltHas("P4CrystallizeTimeDragonHead"))
            foreach (var h in fruCtHeads)
                yield return (h.Head, true, false);
    }

    private IEnumerable<BozjaHint> FruHints(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var h in FruP12Hints(viewer, rule)) yield return h;
        foreach (var h in FruP345Hints(viewer, rule)) yield return h;
    }

    private IEnumerable<string> FruGlobalHints(BozjaRule rule)
    {
        foreach (var g in FruP12GlobalHints(rule)) yield return g;
        foreach (var g in FruP345GlobalHints(rule)) yield return g;
    }

    private IEnumerable<BozjaZone> FruNavigation(BozjaActor viewer, BozjaRule rule)
    {
        foreach (var z in FruP12Navigation(viewer, rule)) yield return z;
        foreach (var z in FruP345Navigation(viewer, rule)) yield return z;
    }

    private IEnumerable<BozjaDamage> FruDamage(BozjaRule rule)
    {
        foreach (var d in FruP12Damage(rule)) yield return d;
        foreach (var d in FruP345Damage(rule)) yield return d;
    }

    internal IEnumerable<(float Center, float HalfWidth, DateTime Activation)> FruDirections(ReplayActorState viewer)
    {
        if (SbUltHas("P2ShiningArmor") && fruShiningArmorSource != null)
        {
            var dx = fruShiningArmorSource.Actor.Position.X - viewer.Position.X;
            var dz = fruShiningArmorSource.Actor.Position.Z - viewer.Position.Z;
            yield return (MathF.Atan2(dx, dz), 45f * (MathF.PI / 180f), fruShiningArmorAct);
        }
        if (SbUltHas("P3UltimateRelativityShadoweye") && Actors.TryGetValue(viewer.Id, out var vActor))
        {
            var slot = SbExSlot(vActor);
            var pos = slot is >= 0 and < 64 && SbUltHas("P3UltimateRelativity") && fruRelStates[slot].ReturnPos != default
                ? fruRelStates[slot].ReturnPos : viewer.Position;
            foreach (var eye in fruRelEyePositions)
            {
                if (eye != pos)
                    yield return (MathF.Atan2(eye.X - pos.X, eye.Z - pos.Z), 45f * (MathF.PI / 180f), fruRelEyeAct);
            }
        }
    }

    // FRU SDF helpers (exact parity with BMR ShapeDistance primitives)
    internal static Vector3 FruLastFrameMovement(BozjaActor a)
        => a.PrevPosition != default || a.Actor.Position != default ? a.Actor.Position - a.PrevPosition : default;

    internal static Vector3 FruNormalizedMovement(BozjaActor a)
    {
        var d = FruLastFrameMovement(a);
        var lenSq = d.X * d.X + d.Z * d.Z;
        return lenSq > 1e-12f ? d / MathF.Sqrt(lenSq) : default;
    }

    private IEnumerable<BozjaZone> FruKnockbackZones(BozjaActor viewer, BozjaRule rule,
        IEnumerable<(Vector3 Origin, float Distance, DateTime Act, GeometryTemplate? Shape, float Rotation, FruKbKind Kind, bool IgnoreImmunes)> sources,
        bool checkCenterHole = false)
    {
        var slot = SbExSlot(viewer);
        var kbList = new List<(Vector3 Origin, float Distance, DateTime Act, GeometryTemplate? Shape, float Rotation, FruKbKind Kind, bool IgnoreImmunes)>();
        foreach (var kb in sources)
        {
            if (!kb.IgnoreImmunes && slot is >= 0 and < 64 && kbImmuneAt(slot, kb.Act)) continue;
            if (kb.Shape != null && !kb.Shape.Resolve(kb.Origin, kb.Rotation, null).Contains(viewer.Actor.Position, 0f)) continue;
            kbList.Add(kb);
        }
        if (kbList.Count == 0) yield break;
        var act = kbList[0].Act;
        yield return new($"fru/kb/{rule.Component}", rule.Component, act,
            new FruMultiKnockbackUnsafeSdf(Center, Arena, [.. kbList]), default, 0f);
    }

    private bool kbImmuneAt(int slot, DateTime act)
        => slot is >= 0 and < 64 && (immunity[slot, 0] > act || immunity[slot, 1] > act || immunity[slot, 2] > act);

    internal static IEnumerable<(Vector3 From, Vector3 To)> FruCalculateKnockbackMovements(
        Vector3 startPos, float hitboxRadius, DateTime[]? immunities,
        IEnumerable<(Vector3 Origin, float Distance, DateTime Act, GeometryTemplate? Shape, float Rotation, FruKbKind Kind, bool IgnoreImmunes)> sources)
    {
        var from = startPos;
        foreach (var s in sources)
        {
            if (!s.IgnoreImmunes && immunities != null && (immunities[0] > s.Act || immunities[1] > s.Act || immunities[2] > s.Act))
                continue;
            if (s.Shape != null && !s.Shape.Resolve(s.Origin, s.Rotation, null).Contains(from, 0f))
                continue;
            Vector3 dir;
            if (s.Kind == FruKbKind.AwayFromOrigin)
            {
                var dx = from.X - s.Origin.X;
                var dz = from.Z - s.Origin.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                if (len <= 1e-5f) continue;
                dir = new(dx / len, 0f, dz / len);
            }
            else if (s.Kind == FruKbKind.DirForward)
            {
                dir = new(MathF.Sin(s.Rotation), 0f, MathF.Cos(s.Rotation));
            }
            else if (s.Kind == FruKbKind.DirLeft)
            {
                var (sin, cos) = MathF.SinCos(s.Rotation);
                dir = new((float)cos, 0f, -(float)sin);
            }
            else // DirRight
            {
                var (sin, cos) = MathF.SinCos(s.Rotation);
                dir = new(-(float)cos, 0f, (float)sin);
            }
            var to = from + s.Distance * dir;
            yield return (from, to);
            from = to;
        }
    }
}
