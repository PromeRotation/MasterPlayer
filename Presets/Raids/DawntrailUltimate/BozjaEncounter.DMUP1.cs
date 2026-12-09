using System.Numerics;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    // P1 timeline counters & state
    internal int DmuP1RevoltingCasts { get; private set; }
    internal int DmuP1GravenImageCasts { get; private set; }
    internal int DmuP1BlizzardCasts { get; private set; }
    internal bool DmuP1StackSpreadActive => dmuP1OrbSpread != null && dmuP1OrbIcon != 0;
    internal int DmuP1WaveCannonCasts { get; private set; }
    internal int DmuP1WaveCannonTowerCasts { get; private set; }
    internal int DmuP1DoubleTroubleKbCasts { get; private set; }
    internal int DmuP1LightningCasts { get; private set; }
    internal int DmuP1HyperDriveCasts { get; private set; }
    internal bool DmuP1GravitasActive => dmuP1GravitasStacks.Count > 0 || dmuP1GravitasSpreads.Count > 0;
    internal int DmuP1GravitasCasts { get; private set; }
    internal int DmuP1GravWaveCasts { get; private set; }
    internal int DmuP1TeleCasts { get; private set; }
    internal bool DmuP1GravenImage3Active => dmuP1Gi3Spreads.Count > 0;
    internal int DmuP1GazeCasts { get; private set; }

    // P1 component state
    private BozjaActor? dmuP1RevoltingSource;
    private BozjaActor? dmuP1RevoltingTarget;
    private DateTime dmuP1RevoltingAct;
    private bool dmuP1RevoltingSecond;

    private readonly List<(ulong SourceId, int Slot)> dmuP1GiTethers = [];
    private bool? dmuP1OrbSpread;
    private uint dmuP1OrbIcon;

    private readonly List<BozjaActor> dmuP1WaveCannonTargets = [];
    private readonly List<DtSavTower> dmuP1WaveTowers = [];
    private readonly DateTime[] dmuP1MagicVuln = new DateTime[64];

    private bool dmuP1LightningQuestionMark;
    private readonly List<(uint Aid, BozjaCast Cast)> dmuP1LightningAoes = [];

    private readonly List<EwExStackEntry> dmuP1DoubleTroubleStacks = [];
    private DateTime? dmuP1HyperDriveAct;

    private readonly List<EwExStackEntry> dmuP1GravitasStacks = [];
    private readonly List<EwExSpreadEntry> dmuP1GravitasSpreads = [];
    private readonly List<EwExSpreadEntry> dmuP1GravitasSpreadsIncoming = [];
    private int dmuP1GravitasTotalStacks;

    private readonly List<(BozjaActor Actor, bool Safe)> dmuP1GravitasPuddles = [];
    private BozjaCast? dmuP1GravWaveAoe;

    private (int Dir, DateTime Act)? dmuP1TeleDebuff1;
    private (int Dir, DateTime Act)? dmuP1TeleDebuff2;
    private readonly List<Vector3> dmuP1TeleHints = [];

    private readonly List<EwExSpreadEntry> dmuP1Gi3Spreads = [];
    private (Vector3 Pos, DateTime Act, bool Inverted)? dmuP1GazeEye;

    private void ClearDmuP1State()
    {
        DmuP1RevoltingCasts = 0;
        DmuP1GravenImageCasts = 0;
        DmuP1BlizzardCasts = 0;
        DmuP1WaveCannonCasts = 0;
        DmuP1WaveCannonTowerCasts = 0;
        DmuP1DoubleTroubleKbCasts = 0;
        DmuP1LightningCasts = 0;
        DmuP1HyperDriveCasts = 0;
        DmuP1GravitasCasts = 0;
        DmuP1GravWaveCasts = 0;
        DmuP1TeleCasts = 0;
        DmuP1GazeCasts = 0;
        dmuP1RevoltingSource = null;
        dmuP1RevoltingTarget = null;
        dmuP1RevoltingAct = default;
        dmuP1RevoltingSecond = false;
        dmuP1GiTethers.Clear();
        dmuP1OrbSpread = null;
        dmuP1OrbIcon = 0;
        dmuP1WaveCannonTargets.Clear();
        dmuP1WaveTowers.Clear();
        Array.Clear(dmuP1MagicVuln);
        dmuP1LightningQuestionMark = false;
        dmuP1LightningAoes.Clear();
        dmuP1DoubleTroubleStacks.Clear();
        dmuP1HyperDriveAct = null;
        dmuP1GravitasStacks.Clear();
        dmuP1GravitasSpreads.Clear();
        dmuP1GravitasSpreadsIncoming.Clear();
        dmuP1GravitasTotalStacks = 0;
        dmuP1GravitasPuddles.Clear();
        dmuP1GravWaveAoe = null;
        dmuP1TeleDebuff1 = null;
        dmuP1TeleDebuff2 = null;
        dmuP1TeleHints.Clear();
        dmuP1Gi3Spreads.Clear();
        dmuP1GazeEye = null;
    }

    private bool ClearDmuP1Component(string name)
    {
        switch (name)
        {
            case "RevoltingRuinIII":
                DmuP1RevoltingCasts = 0;
                dmuP1RevoltingSource = null;
                dmuP1RevoltingTarget = null;
                dmuP1RevoltingAct = default;
                dmuP1RevoltingSecond = false;
                return true;
            case "GravenImage":
                DmuP1GravenImageCasts = 0;
                dmuP1GiTethers.Clear();
                return true;
            case "BlizzardSafeSpots":
                DmuP1BlizzardCasts = 0;
                return true;
            case "StackSpreadOrbs":
                dmuP1OrbSpread = null;
                dmuP1OrbIcon = 0;
                return true;
            case "WaveCannon":
                DmuP1WaveCannonCasts = 0;
                dmuP1WaveCannonTargets.Clear();
                return true;
            case "WaveCannonTowers":
                DmuP1WaveCannonTowerCasts = 0;
                dmuP1WaveTowers.Clear();
                return true;
            case "LightningSafeSpots":
                DmuP1LightningCasts = 0;
                dmuP1LightningAoes.Clear();
                return true;
            case "DoubleTroubleTrapStacks":
                dmuP1DoubleTroubleStacks.Clear();
                return true;
            case "DoubleTroubleTrapKnockback":
                DmuP1DoubleTroubleKbCasts = 0;
                return true;
            case "HyperDrive":
                DmuP1HyperDriveCasts = 0;
                dmuP1HyperDriveAct = null;
                return true;
            case "Gravitas":
                DmuP1GravitasCasts = 0;
                dmuP1GravitasStacks.Clear();
                dmuP1GravitasSpreads.Clear();
                dmuP1GravitasSpreadsIncoming.Clear();
                dmuP1GravitasTotalStacks = 0;
                return true;
            case "GravitasPuddles":
                dmuP1GravitasPuddles.Clear();
                return true;
            case "GravitationalWave":
                DmuP1GravWaveCasts = 0;
                dmuP1GravWaveAoe = null;
                return true;
            case "TeleTrouncing":
                DmuP1TeleCasts = 0;
                dmuP1TeleDebuff1 = null;
                dmuP1TeleDebuff2 = null;
                dmuP1TeleHints.Clear();
                return true;
            case "GravenImage3":
                dmuP1Gi3Spreads.Clear();
                return true;
            case "Gaze":
                DmuP1GazeCasts = 0;
                dmuP1GazeEye = null;
                return true;
            case "LightOfJudgment":
                return true;
            default:
                return false;
        }
    }

    private bool ActivateDmuP1Rule(BozjaRule rule, string name)
    {
        switch (name)
        {
            case "WaveCannon":
                dmuP1WaveCannonTargets.Clear();
                foreach (var (_, p) in SbExLivingParty(false))
                    dmuP1WaveCannonTargets.Add(p);
                return true;
            case "GravitasPuddles":
                foreach (var a in Actors.Values)
                    if (!a.Destroyed && a.Actor.Oid == 0x1EC022u && dmuP1GravitasPuddles.All(p => !ReferenceEquals(p.Actor, a)))
                        dmuP1GravitasPuddles.Add((a, false));
                return true;
            default:
                return false;
        }
    }

    private void UpdateDmuP1()
    {
        if (SbUltHas("WaveCannonTowers") && dmuP1WaveTowers.Count > 0)
        {
            for (var i = 0; i < dmuP1WaveTowers.Count; ++i)
            {
                var tw = dmuP1WaveTowers[i];
                ulong forbidden = 0;
                foreach (var (s, _) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && dmuP1MagicVuln[s] > tw.Activation)
                        forbidden |= 1UL << s;
                dmuP1WaveTowers[i] = tw with { ForbiddenMask = forbidden };
            }
        }
    }

    private void ObserveDmuP1ActorCreated(BozjaActor actor)
    {
        if (SbUltHas("GravitasPuddles") && actor.Actor.Oid == 0x1EC022u)
            dmuP1GravitasPuddles.Add((actor, false));
    }

    private void ObserveDmuP1EAnim(ulong source, uint state)
    {
        if (Actors.GetValueOrDefault(source) is not { Destroyed: false } actor) return;

        if (SbUltHas("GravitasPuddles") && actor.Actor.Oid == 0x1EC022u)
        {
            if (state == 1048608u)
            {
                var idx = dmuP1GravitasPuddles.FindIndex(p => ReferenceEquals(p.Actor, actor));
                if (idx >= 0) dmuP1GravitasPuddles[idx] = (actor, true);
            }
            else if (state == 262152u)
            {
                dmuP1GravitasPuddles.RemoveAll(p => ReferenceEquals(p.Actor, actor));
            }
        }
        if (SbUltHas("GravitationalWave") && state == 4194432u && actor.Actor.Oid is 0x1EBFBDu or 0x1EBFBCu)
        {
            var rot = (actor.Actor.Oid == 0x1EBFBDu ? 1f : -1f) * 90f * MathConstants.DegToRad;
            dmuP1GravWaveAoe = EwExMakeCast(SbUltRule("GravitationalWave")!, actor, DmuCatalog.Rect40x40,
                SbExQuantized(Center), rot, default);
        }
        if (SbUltHas("Gaze") && state == 4194432u && actor.Actor.Oid is 0x1EBFBEu or 0x1EBFBFu)
        {
            dmuP1GazeEye = (actor.Actor.Position, Now.AddSeconds(9.9d), actor.Actor.Oid == 0x1EBFBFu);
        }
    }

    private void ObserveDmuP1Tether(BozjaActor source, (uint Id, ulong Target) tether, bool lost, string? onlyRule)
    {
        if (lost || tether.Id != 45u) return;
        bool Match(string comp) => (onlyRule == null || onlyRule == comp) && SbUltHas(comp);

        var target = Actors.GetValueOrDefault(tether.Target);
        if (target == null) return;
        var slot = SbExSlot(target);

        if (Match("GravenImage") && slot >= 0)
        {
            dmuP1GiTethers.Add((source.Actor.Id, slot));
        }
        if (Match("Gravitas") && slot >= 0)
        {
            var srcPos = source.Actor.Position;
            if (DistanceSquared(srcPos, new(102.5f, 0f, 22.5f)) <= 25f)
            {
                dmuP1GravitasStacks.Add(new(target, 5f, Now.AddSeconds(6.5d), 4, 4, 0UL));
                dmuP1GravitasTotalStacks++;
            }
            if (DistanceSquared(srcPos, new(126.0f, 0f, 41.5f)) <= 25f)
            {
                dmuP1GravitasSpreadsIncoming.Add(new(target, 5f, Now.AddSeconds(10.6d)));
            }
        }
        if (Match("GravenImage3"))
        {
            if (DistanceSquared(source.Actor.Position, new(107.0f, 0f, 43.0f)) <= 25f)
                dmuP1Gi3Spreads.Add(new(target, 5f, Now.AddSeconds(6.5d)));
        }
    }

    private void ObserveDmuP1Status(BozjaActor actor, ReplayStatus status, bool gain, string? onlyRule)
    {
        bool Match(string comp) => (onlyRule == null || onlyRule == comp) && SbUltHas(comp);
        var slot = SbExSlot(actor);

        if (gain && status.Id == 2941u && slot is >= 0 and < 64)
            dmuP1MagicVuln[slot] = status.ExpiresAt;

        if (Match("DoubleTroubleTrapStacks") && status.Id == 5078u)
        {
            if (gain) dmuP1DoubleTroubleStacks.Add(new(actor, 6f, status.ExpiresAt, 4, 4, 0UL));
            else if (dmuP1DoubleTroubleStacks.Count > 0) dmuP1DoubleTroubleStacks.RemoveAt(0);
        }

        if (Match("TeleTrouncing") && actor.Actor.Id == (UsesManagerParty0 ? Party.FirstOrDefault(p => p.Slot == 0)?.EntityId ?? 0 : SourcePlayerId))
        {
            var dir = status.Id switch
            {
                4876u or 5079u => 0, // UP
                4877u or 5080u => 1, // DOWN
                4879u or 5082u => 2, // LEFT
                4878u or 5081u => 3, // RIGHT
                _ => -1,
            };
            if (dir >= 0)
            {
                if (gain)
                {
                    if ((status.ExpiresAt - Now).TotalSeconds > 8d)
                        dmuP1TeleDebuff2 = (dir, status.ExpiresAt);
                    else
                        dmuP1TeleDebuff1 = (dir, status.ExpiresAt);
                    DmuP1RebuildTeleHints();
                }
                else if (dmuP1TeleHints.Count > 0)
                {
                    dmuP1TeleHints.RemoveAt(0);
                }
            }
        }
    }

    private void DmuP1RebuildTeleHints()
    {
        dmuP1TeleHints.Clear();
        if (dmuP1TeleDebuff1 == null || dmuP1TeleDebuff2 == null) return;
        var (d1, a1) = dmuP1TeleDebuff1.Value;
        var (d2, a2) = dmuP1TeleDebuff2.Value;

        if (d1 == d2)
        {
            switch (d1)
            {
                case 1: // DOWN -> A
                    dmuP1TeleHints.Add(new(87.750f, 0f, 88.030f));
                    dmuP1TeleHints.Add(new(87.750f, 0f, 93.570f));
                    break;
                case 2: // LEFT -> B
                    dmuP1TeleHints.Add(new(112.135f, 0f, 87.993f));
                    dmuP1TeleHints.Add(new(106.579f, 0f, 87.922f));
                    break;
                case 0: // UP -> C
                    dmuP1TeleHints.Add(new(111.989f, 0f, 112.003f));
                    dmuP1TeleHints.Add(new(112.125f, 0f, 106.306f));
                    break;
                case 3: // RIGHT -> D
                    dmuP1TeleHints.Add(new(88.069f, 0f, 112.037f));
                    dmuP1TeleHints.Add(new(93.798f, 0f, 112.161f));
                    break;
            }
            return;
        }

        var debuff1First = a1 <= a2;
        if ((d1 is 0 or 2) && (d2 is 0 or 2))
        {
            var upFirst = d1 == 0 ? debuff1First : !debuff1First;
            if (upFirst)
            {
                dmuP1TeleHints.Add(new(93.781f, 0f, 93.593f));
                dmuP1TeleHints.Add(new(93.576f, 0f, 88.051f));
            }
            else
            {
                dmuP1TeleHints.Add(new(93.576f, 0f, 88.051f));
                dmuP1TeleHints.Add(new(93.781f, 0f, 93.593f));
            }
        }
        if ((d1 is 0 or 3) && (d2 is 0 or 3))
        {
            var upFirst = d1 == 0 ? debuff1First : !debuff1First;
            if (upFirst)
            {
                dmuP1TeleHints.Add(new(111.955f, 0f, 93.877f));
                dmuP1TeleHints.Add(new(106.422f, 0f, 93.756f));
            }
            else
            {
                dmuP1TeleHints.Add(new(106.422f, 0f, 93.756f));
                dmuP1TeleHints.Add(new(111.955f, 0f, 93.877f));
            }
        }
        if ((d1 is 1 or 3) && (d2 is 1 or 3))
        {
            var downFirst = d1 == 1 ? debuff1First : !debuff1First;
            if (downFirst)
            {
                dmuP1TeleHints.Add(new(106.413f, 0f, 106.444f));
                dmuP1TeleHints.Add(new(106.337f, 0f, 112.135f));
            }
            else
            {
                dmuP1TeleHints.Add(new(106.337f, 0f, 112.135f));
                dmuP1TeleHints.Add(new(106.413f, 0f, 106.444f));
            }
        }
        if ((d1 is 1 or 2) && (d2 is 1 or 2))
        {
            var downFirst = d1 == 1 ? debuff1First : !debuff1First;
            if (downFirst)
            {
                dmuP1TeleHints.Add(new(88.103f, 0f, 106.377f));
                dmuP1TeleHints.Add(new(93.685f, 0f, 106.316f));
            }
            else
            {
                dmuP1TeleHints.Add(new(93.685f, 0f, 106.316f));
                dmuP1TeleHints.Add(new(88.103f, 0f, 106.377f));
            }
        }
    }

    private void ObserveDmuP1Icon(BozjaActor actor, uint icon, ulong target)
    {
        if (SbUltHas("StackSpreadOrbs"))
        {
            if (icon == 127u) dmuP1OrbSpread = true;
            else if (icon == 128u) dmuP1OrbSpread = false;
            else if (icon is 673u or 674u) dmuP1OrbIcon = icon;
        }
        if (SbUltHas("LightningSafeSpots"))
        {
            if (icon == 677u) dmuP1LightningQuestionMark = true;
            else if (icon == 678u) dmuP1LightningQuestionMark = false;
        }
    }

    private bool StartDmuP1(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } spell) return false;
        switch (rule.Component)
        {
            case "RevoltingRuinIII" when spell.ActionId == 50179u:
                dmuP1RevoltingSource = actor;
                dmuP1RevoltingTarget = Actors.GetValueOrDefault(spell.TargetId);
                dmuP1RevoltingAct = SbUltCastFinish(actor);
                return true;
            case "BlizzardSafeSpots" when spell.ActionId is 47774u or 47768u:
                Casts.Add(EwExMakeCast(rule, actor, DmuCatalog.Cone40_90, spell.Location, spell.Rotation ?? actor.Actor.Rotation, SbUltCastFinish(actor)));
                return true;
            case "WaveCannonTowers" when spell.ActionId == 47786u:
            {
                var act = SbUltCastFinish(actor);
                ulong forbidden = 0;
                foreach (var (s, _) in SbExLivingParty(true))
                    if (s is >= 0 and < 64 && dmuP1MagicVuln[s] > act)
                        forbidden |= 1UL << s;
                dmuP1WaveTowers.Add(new(spell.Location, 4f, 1, 1, forbidden, act));
                return true;
            }
            case "LightningSafeSpots" when spell.ActionId is 47775u or 47776u or 47777u:
                dmuP1LightningAoes.Add((spell.ActionId, EwExMakeCast(rule, actor, DmuCatalog.Rect40x10,
                    spell.Location, spell.Rotation ?? actor.Actor.Rotation, default)));
                return true;
            case "HyperDrive" when spell.ActionId == 50722u:
                dmuP1HyperDriveAct = SbUltCastFinish(actor, 3.0d);
                return true;
            default:
                return false;
        }
    }

    private bool FinishDmuP1(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "BlizzardSafeSpots" when spell.ActionId is 47774u or 47768u:
                Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
                return true;
            case "WaveCannonTowers" when spell.ActionId == 47786u:
                dmuP1WaveTowers.RemoveAll(t => DistanceSquared(t.Position, spell.Location) <= 0.1f);
                return true;
            default:
                return false;
        }
    }

    private void ObserveDmuP1Effect(BozjaActor caster, uint action, ulong target, Vector3 position, ulong[]? targets, ushort? rotationInt)
    {
        switch (action)
        {
            case 50179u when SbUltHas("RevoltingRuinIII"):
                ++DmuP1RevoltingCasts;
                dmuP1RevoltingSecond = true;
                dmuP1RevoltingAct = Now.AddSeconds(0.3d);
                break;
            case 50401u when SbUltHas("RevoltingRuinIII"):
                ++DmuP1RevoltingCasts;
                dmuP1RevoltingSource = null;
                break;
            case 47785u when SbUltHas("GravenImage"):
                ++DmuP1GravenImageCasts;
                dmuP1GiTethers.Clear();
                break;
            case 47779u or 47778u when SbUltHas("StackSpreadOrbs"):
                dmuP1OrbSpread = null;
                dmuP1OrbIcon = 0;
                break;
            case 47784u when SbUltHas("WaveCannon"):
                ++DmuP1WaveCannonCasts;
                dmuP1WaveCannonTargets.Clear();
                break;
            case 47774u or 47768u when SbUltHas("BlizzardSafeSpots"):
                ++DmuP1BlizzardCasts;
                Casts.RemoveAll(c => c.Rule.Component == "BlizzardSafeSpots" && ReferenceEquals(c.Source, caster));
                break;
            case 47786u when SbUltHas("WaveCannonTowers"):
                ++DmuP1WaveCannonTowerCasts;
                dmuP1WaveTowers.RemoveAll(t => DistanceSquared(t.Position, position) <= 0.1f);
                break;
            case 47775u or 47776u or 47777u when SbUltHas("LightningSafeSpots"):
                ++DmuP1LightningCasts;
                dmuP1LightningAoes.Clear();
                break;
            case 47783u when SbUltHas("DoubleTroubleTrapKnockback"):
                ++DmuP1DoubleTroubleKbCasts;
                break;
            case 49739u when SbUltHas("HyperDrive"):
                ++DmuP1HyperDriveCasts;
                if (DmuP1HyperDriveCasts >= 3) dmuP1HyperDriveAct = null;
                break;
            case 47788u when SbUltHas("Gravitas") && dmuP1GravitasStacks.Count > 0:
                dmuP1GravitasStacks.RemoveAt(0);
                ++DmuP1GravitasCasts;
                dmuP1GravitasSpreads.AddRange(dmuP1GravitasSpreadsIncoming);
                dmuP1GravitasSpreadsIncoming.Clear();
                break;
            case 47792u when SbUltHas("Gravitas") && dmuP1GravitasSpreads.Count > 0:
                dmuP1GravitasSpreads.RemoveAt(0);
                break;
            case 47793u or 47794u when SbUltHas("GravitationalWave"):
                ++DmuP1GravWaveCasts;
                dmuP1GravWaveAoe = null;
                break;
            case 47802u when SbUltHas("TeleTrouncing"):
                ++DmuP1TeleCasts;
                break;
            case 47798u when SbUltHas("GravenImage3"):
                dmuP1Gi3Spreads.Clear();
                break;
            case 47796u or 47795u when SbUltHas("Gaze"):
                ++DmuP1GazeCasts;
                dmuP1GazeEye = null;
                break;
        }
    }

    private void DmuP1BuildStackSpread(List<EwExStackEntry> stacks, List<EwExSpreadEntry> spreads)
    {
        if (dmuP1OrbSpread is not { } spread || dmuP1OrbIcon == 0) return;
        var wantStack = (dmuP1OrbIcon == 673u && spread) || (dmuP1OrbIcon == 674u && !spread);
        var wantSpread = (dmuP1OrbIcon == 673u && !spread) || (dmuP1OrbIcon == 674u && spread);
        if (wantStack)
        {
            var supp = SbExLivingParty(false).FirstOrDefault(x => FruIsSupport(x.Actor)).Actor;
            var dd = SbExLivingParty(false).FirstOrDefault(x => FruIsDD(x.Actor)).Actor;
            if (supp != null && dd != null)
            {
                stacks.Add(new(supp, 6f, default, 4, 4, 0UL));
                stacks.Add(new(dd, 6f, default, 4, 4, 0UL));
            }
        }
        else if (wantSpread)
        {
            foreach (var (_, p) in SbExLivingParty(false))
                spreads.Add(new(p, 5f, default));
        }
    }

    private List<EwExBait> DmuP1RevoltingBaits()
    {
        var list = new List<EwExBait>(1);
        if (dmuP1RevoltingSource == null) return list;
        BozjaActor? target;
        if (dmuP1RevoltingSecond)
        {
            var byEnmity = DmuRaidByEnmity(dmuP1RevoltingSource);
            target = byEnmity.Count > 1 ? byEnmity[1] : null;
        }
        else
        {
            target = dmuP1RevoltingTarget;
        }
        if (target != null) list.Add(new(dmuP1RevoltingSource, target, DmuCatalog.Cone30_90, dmuP1RevoltingAct));
        return list;
    }

    private List<EwExBait> DmuP1WaveCannonBaits()
    {
        var orb = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x1EBFBBu);
        var list = new List<EwExBait>(dmuP1WaveCannonTargets.Count);
        if (orb == null) return list;
        foreach (var t in dmuP1WaveCannonTargets)
            if (!t.Destroyed && !t.Actor.Dead)
                list.Add(new(orb, t, DmuCatalog.Rect100x6, default));
        return list;
    }

    private List<EwExBait> DmuP1HyperDriveBaits()
    {
        var list = new List<EwExBait>(1);
        if (dmuP1HyperDriveAct is { } act && DmuBossP1() is { } boss && Actors.GetValueOrDefault(boss.Actor.TargetId) is { Destroyed: false } t)
            list.Add(new(boss, t, DmuCatalog.Circle5, act));
        return list;
    }

    private IEnumerable<BozjaAoe> DmuP1Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "BlizzardSafeSpots":
                foreach (var c in Casts.Where(c => c.Rule == rule)) yield return new(c, false);
                break;
            case "LightningSafeSpots":
                foreach (var (aid, c) in dmuP1LightningAoes)
                    if ((dmuP1LightningQuestionMark && aid == 47777u) || (!dmuP1LightningQuestionMark && aid is 47775u or 47776u))
                        yield return new(c, false);
                break;
            case "GravitasPuddles":
                foreach (var (p, safe) in dmuP1GravitasPuddles)
                    yield return new(EwExMakeCast(rule, p, DmuCatalog.Circle5, p.Actor.Position, p.Actor.Rotation, default), safe);
                break;
            case "GravitationalWave" when dmuP1GravWaveAoe != null:
                yield return new(dmuP1GravWaveAoe, false);
                break;
            case "WaveCannonTowers":
                foreach (var aoe in DtSavTowerVisible(viewer, rule, dmuP1WaveTowers)) yield return aoe;
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> DmuP1ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "RevoltingRuinIII":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP1RevoltingBaits(), false)) yield return (o.Cast, o.Safe, false);
                break;
            case "StackSpreadOrbs":
            {
                var stacks = new List<EwExStackEntry>(2);
                var spreads = new List<EwExSpreadEntry>(8);
                DmuP1BuildStackSpread(stacks, spreads);
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, stacks, spreads)) yield return (o.Cast, o.Safe, false);
                break;
            }
            case "WaveCannon":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP1WaveCannonBaits(), false)) yield return (o.Cast, o.Safe, false);
                break;
            case "WaveCannonTowers":
                foreach (var (cast, safe) in DtSavTowerOutlines(viewer, rule, dmuP1WaveTowers)) yield return (cast, safe, true);
                break;
            case "DoubleTroubleTrapStacks":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dmuP1DoubleTroubleStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "HyperDrive":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP1HyperDriveBaits(), true)) yield return (o.Cast, o.Safe, false);
                break;
            case "Gravitas":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dmuP1GravitasStacks, dmuP1GravitasSpreads)) yield return (o.Cast, o.Safe, false);
                if (dmuP1GravitasStacks.Count > 0 && dmuP1GravitasTotalStacks is 4 or 8)
                {
                    var spot = new Vector3(100f, 0f, dmuP1GravitasTotalStacks == 4 ? 87.5f : 112.5f);
                    yield return (EwExMakeCast(rule, viewer, DmuCatalog.Circle1, spot, 0f, default), true, true);
                }
                break;
            case "TeleTrouncing" when DmuP1TeleCasts != 16 && dmuP1TeleDebuff1 != null && dmuP1TeleDebuff2 != null:
                for (var i = 0; i < dmuP1TeleHints.Count; ++i)
                    yield return (EwExMakeCast(rule, viewer, DmuCatalog.Circle1, dmuP1TeleHints[i], 0f, default), i == 0, true);
                break;
            case "GravenImage3":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], dmuP1Gi3Spreads)) yield return (o.Cast, o.Safe, false);
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> DmuP1Movements(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        if (rule.Component == "GravenImage" && slot >= 0)
        {
            foreach (var (srcId, s) in dmuP1GiTethers)
            {
                if (s == slot && Actors.GetValueOrDefault(srcId) is { Destroyed: false } src)
                {
                    foreach (var m in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, null,
                        [(src.Actor.Position, 14f, default, null, 0f, FruKbKind.AwayFromOrigin, false)]))
                        yield return (m.From, m.To, false);
                    yield break;
                }
            }
        }
        else if (rule.Component == "DoubleTroubleTrapKnockback")
        {
            var sources = new List<(Vector3, float, DateTime, GeometryTemplate?, float, FruKbKind, bool)>();
            foreach (var st in dmuP1DoubleTroubleStacks)
                if (DistanceSquared(viewer.Actor.Position, st.Target.Actor.Position) <= st.Radius * st.Radius)
                    sources.Add((st.Target.Actor.Position, 14f, st.Activation, null, 0f, FruKbKind.AwayFromOrigin, false));
            foreach (var m in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, null, sources))
                yield return (m.From, m.To, false);
        }
    }

    private IEnumerable<BozjaHint> DmuP1Hints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "RevoltingRuinIII":
                foreach (var h in EwExBaitHints(viewer, DmuP1RevoltingBaits(), false, 0)) yield return h;
                break;
            case "GravenImage" when slot >= 0:
                foreach (var (srcId, s) in dmuP1GiTethers)
                    if (s == slot && Actors.GetValueOrDefault(srcId) is { Destroyed: false } src)
                        foreach (var _ in FruCalculateKnockbackMovements(viewer.Actor.Position, viewer.Actor.HitboxRadius, null,
                            [(src.Actor.Position, 14f, default, null, 0f, FruKbKind.AwayFromOrigin, false)]))
                        { yield return new("About to be knocked into danger!"); break; }
                break;
            case "StackSpreadOrbs":
            {
                var stacks = new List<EwExStackEntry>(2);
                var spreads = new List<EwExSpreadEntry>(8);
                DmuP1BuildStackSpread(stacks, spreads);
                foreach (var h in EwExUniformStackSpreadHints(viewer, stacks, spreads)) yield return h;
                break;
            }
            case "WaveCannon":
                foreach (var h in EwExBaitHints(viewer, DmuP1WaveCannonBaits(), false, 0)) yield return h;
                break;
            case "WaveCannonTowers":
                foreach (var h in DtSavTowerHints(viewer, dmuP1WaveTowers)) yield return h;
                break;
            case "DoubleTroubleTrapStacks":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dmuP1DoubleTroubleStacks, [])) yield return h;
                break;
            case "HyperDrive":
                foreach (var h in EwExBaitHints(viewer, DmuP1HyperDriveBaits(), true, 0)) yield return h;
                break;
            case "Gravitas":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dmuP1GravitasStacks, dmuP1GravitasSpreads)) yield return h;
                break;
            case "GravenImage3":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dmuP1Gi3Spreads)) yield return h;
                break;
            case "Gaze" when dmuP1GazeEye is { } eye:
                var dx = eye.Pos.X - viewer.Actor.Position.X;
                var dz = eye.Pos.Z - viewer.Actor.Position.Z;
                var ang = SbExNormalizeAngle(MathF.Atan2(dx, dz) - viewer.Actor.Rotation);
                var abs = MathF.Abs(ang);
                if (eye.Inverted && abs < 135f * MathConstants.DegToRad) yield return new("Face the eye!");
                else if (!eye.Inverted && abs < 45f * MathConstants.DegToRad) yield return new("Turn away from gaze!");
                break;
        }
    }

    private IEnumerable<string> DmuP1GlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "LightOfJudgment" when Casts.Any(c => c.Rule == rule):
                yield return "Raidwide";
                break;
            case "RevoltingRuinIII" when DmuP1RevoltingBaits().Count != 0:
            case "HyperDrive" when DmuP1HyperDriveBaits().Count != 0:
                yield return "Tankbuster cleave";
                break;
        }
    }

    private IEnumerable<BozjaZone> DmuP1Navigation(BozjaActor viewer, BozjaRule rule)
    {
        var slot = SbExSlot(viewer);
        switch (rule.Component)
        {
            case "RevoltingRuinIII":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP1RevoltingBaits(), false)) yield return z;
                break;
            case "GravenImage" when slot >= 0:
                foreach (var (srcId, s) in dmuP1GiTethers)
                    if (s == slot && Actors.GetValueOrDefault(srcId) is { Destroyed: false } src)
                    {
                        foreach (var z in FruKnockbackZones(viewer, rule,
                            [(src.Actor.Position, 14f, default, null, 0f, FruKbKind.AwayFromOrigin, false)]))
                            yield return z;
                        break;
                    }
                break;
            case "BlizzardSafeSpots":
            case "LightningSafeSpots":
            case "GravitationalWave":
                foreach (var aoe in DmuP1Visible(viewer, rule))
                    yield return new($"dmu/p1/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "StackSpreadOrbs":
            {
                var stacks = new List<EwExStackEntry>(2);
                var spreads = new List<EwExSpreadEntry>(8);
                DmuP1BuildStackSpread(stacks, spreads);
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, stacks, spreads)) yield return z;
                break;
            }
            case "WaveCannon":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP1WaveCannonBaits(), false)) yield return z;
                break;
            case "WaveCannonTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dmuP1WaveTowers, "dmu/p1/wct")) yield return z;
                break;
            case "DoubleTroubleTrapStacks":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dmuP1DoubleTroubleStacks, [])) yield return z;
                break;
            case "DoubleTroubleTrapKnockback":
            {
                var kbs = new List<(Vector3, float, DateTime, GeometryTemplate?, float, FruKbKind, bool)>();
                foreach (var st in dmuP1DoubleTroubleStacks)
                    if (DistanceSquared(viewer.Actor.Position, st.Target.Actor.Position) <= st.Radius * st.Radius)
                        kbs.Add((st.Target.Actor.Position, 14f, st.Activation, null, 0f, FruKbKind.AwayFromOrigin, false));
                foreach (var z in FruKnockbackZones(viewer, rule, kbs)) yield return z;
                break;
            }
            case "HyperDrive":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP1HyperDriveBaits(), true)) yield return z;
                break;
            case "Gravitas":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dmuP1GravitasStacks, dmuP1GravitasSpreads)) yield return z;
                break;
            case "GravenImage3":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dmuP1Gi3Spreads)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> DmuP1Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "LightOfJudgment" when Casts.FirstOrDefault(c => c.Rule == rule) is { } loj:
                yield return new(PartyMask(_ => true), loj.Activation, "Raidwide");
                break;
            case "RevoltingRuinIII":
                foreach (var d in EwExBaitDamage(DmuP1RevoltingBaits(), false, "Tankbuster")) yield return d;
                break;
            case "StackSpreadOrbs":
            {
                var stacks = new List<EwExStackEntry>(2);
                var spreads = new List<EwExSpreadEntry>(8);
                DmuP1BuildStackSpread(stacks, spreads);
                foreach (var d in EwExUniformStackSpreadDamage(stacks, spreads)) yield return d;
                break;
            }
            case "DoubleTroubleTrapStacks":
                foreach (var d in EwExUniformStackSpreadDamage(dmuP1DoubleTroubleStacks, [])) yield return d;
                break;
            case "HyperDrive":
                foreach (var d in EwExBaitDamage(DmuP1HyperDriveBaits(), true, "Tankbuster")) yield return d;
                break;
            case "Gravitas":
                foreach (var d in EwExUniformStackSpreadDamage(dmuP1GravitasStacks, dmuP1GravitasSpreads)) yield return d;
                break;
            case "GravenImage3":
                foreach (var d in EwExUniformStackSpreadDamage([], dmuP1Gi3Spreads)) yield return d;
                break;
            case "WaveCannonTowers":
                foreach (var d in DtSavTowerDamage(dmuP1WaveTowers)) yield return d;
                break;
        }
    }

    private IEnumerable<(float Center, float HalfWidth, DateTime Activation)> DmuP1Directions(ReplayActorState viewer)
    {
        if (SbUltHas("Gaze") && dmuP1GazeEye is { } eye)
        {
            var delta = eye.Inverted ? viewer.Position - eye.Pos : eye.Pos - viewer.Position;
            yield return (MathF.Atan2(delta.X, delta.Z), (eye.Inverted ? 135f : 45f) * MathConstants.DegToRad, eye.Act);
        }
    }
}
