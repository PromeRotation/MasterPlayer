using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P7SCircle5 = new CircleTemplate(5f);
    private static readonly GeometryTemplate P7SCircle6 = new CircleTemplate(6f);
    private static readonly GeometryTemplate P7SCircle7 = new CircleTemplate(7f);
    private static readonly GeometryTemplate P7SCircle8 = new CircleTemplate(8f);
    private static readonly GeometryTemplate P7SCircle10 = new CircleTemplate(10f);
    private static readonly GeometryTemplate P7SCircle2 = new CircleTemplate(2f);
    private static readonly GeometryTemplate P7SRect60x8 = RayRectangleTemplate.Symmetric(8f, 60f);
    private static readonly GeometryTemplate P7SConeMinotaurUntethered = new FanTemplate(60f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P7SConeMinotaurTethered = new FanTemplate(60f, 45f * MathConstants.DegToRad);

    // Border
    private readonly List<(Vector3 Start, Vector3 End)> p7sActiveBridges = [];
    private readonly List<(Vector3 Start, Vector3 End)> p7sDisappearingBridges = [];
    private (ClipperPolygon Poly, Vector3 Origin, DateTime Activation)? p7sBorderAoe;

    // DispersedCondensedAero
    private bool p7sAeroCondensed;
    internal bool p7sAeroDone;

    // BladesOfAttis
    private readonly List<(Vector3 Next, Vector3 Advance, DateTime NextExp, int Left)> p7sBladesLines = [];
    private readonly List<(Vector3 Origin, DateTime Activation, bool Danger)> p7sBladesPublished = [];
    private int p7sBladesVersion;
    private int p7sBladesLastVersion;
    private int p7sBladesLastCount;

    // BoughOfAttis / HemitheosGlareMine cast counters
    private int p7sBoughBackNumCasts;
    private int p7sBoughFrontNumCasts;
    private int p7sBoughSideNumCasts;
    private int p7sGlareMineNumCasts;

    // HemitheosHoly / HemitheosHolySpread / WindsHoly
    private readonly List<EwExStackEntry> p7sHolyStacks = [];
    internal bool p7sHolyActive => p7sHolyStacks.Count > 0;
    private readonly List<EwExSpreadEntry> p7sHolySpreads = [];
    internal bool p7sHolySpreadActive => p7sHolySpreads.Count > 0;
    private readonly List<EwExStackEntry> p7sWindsStacks = [];
    private readonly List<EwExSpreadEntry> p7sWindsSpreads = [];
    private readonly List<BozjaActor>[] p7sWindsFutureStacks = [[], [], [], []];
    private readonly List<BozjaActor>[] p7sWindsFutureSpreads = [[], [], [], []];
    private int p7sWindsNumCasts;
    internal bool p7sWindsActive => p7sWindsStacks.Count > 0 || p7sWindsSpreads.Count > 0;

    // HemitheosAeroKnockback1 & 2
    private readonly List<(ulong Id, Vector3 Origin, DateTime Activation)> p7sKb1Casters = [];
    private int p7sKb1NumCasts;
    private readonly List<(ulong Id, Vector3 Origin, DateTime Activation)> p7sKb2Casters = [];
    private int p7sKb2NumCasts;

    // ForbiddenFruit 1..10 (only one active at a time)
    private int p7sFfActive;
    private int p7sFfNumCasts;
    internal int p7sFfNumAssignedTethers;
    internal bool p7sFfMinotaursBaited;
    private readonly BozjaActor?[] p7sFfTetherSources = new BozjaActor?[8];
    private readonly uint[] p7sFfSafePlatforms = new uint[8];
    private readonly List<(BozjaActor Actor, GeometryTemplate Shape, DateTime Activation)> p7sFfPredictedAoes = [];
    internal readonly List<(BozjaActor Actor, GeometryTemplate Shape)> p7sFfActiveAoes = [];
    private readonly ulong[] p7sFfTetherClips = new ulong[8];
    private int p7sFf4BullPlatform;
    private uint p7sFf8NoBirdsPlatforms = 7u;
    private uint p7sFf10MinotaurPlatforms = 7u;
    private uint p7sFf10BullPlatforms;

    private static int P7SForbiddenFruitIndex(string component) => component switch
    {
        "ForbiddenFruit1" => 1,
        "ForbiddenFruit2" => 2,
        "ForbiddenFruit3" => 3,
        "ForbiddenFruit4" => 4,
        "ForbiddenFruit5" => 5,
        "ForbiddenFruit6" => 6,
        "ForbiddenFruit7" => 7,
        "ForbiddenFruit8" => 8,
        "ForbiddenFruit9" => 9,
        "ForbiddenFruit10" => 10,
        _ => 0,
    };

    private static int P7SPlatformFromOffset(Vector3 offset) => offset.Z > 0f ? 1 : offset.X > 0f ? 2 : 0;
    private static float P7SPlatformDirRad(int id) => (id - 1) * 120f * MathConstants.DegToRad;

    private void ClearP7S()
    {
        ClearP7SRule("Border");
        ClearP7SRule("DispersedCondensedAero");
        ClearP7SRule("BladesOfAttis");
        ClearP7SRule("HemitheosHoly");
        ClearP7SRule("BoughOfAttisBack");
        ClearP7SRule("BoughOfAttisFront");
        ClearP7SRule("BoughOfAttisSide");
        ClearP7SRule("WindsHoly");
        ClearP7SRule("HemitheosAeroKnockback1");
        ClearP7SRule("HemitheosAeroKnockback2");
        ClearP7SRule("HemitheosHolySpread");
        ClearP7SRule("HemitheosGlareMine");
        ClearP7SForbiddenFruitState();
    }

    private void ClearP7SForbiddenFruitState()
    {
        p7sFfActive = 0;
        p7sFfNumCasts = 0;
        p7sFfNumAssignedTethers = 0;
        p7sFfMinotaursBaited = false;
        Array.Clear(p7sFfTetherSources);
        Array.Clear(p7sFfSafePlatforms);
        p7sFfPredictedAoes.Clear();
        p7sFfActiveAoes.Clear();
        Array.Clear(p7sFfTetherClips);
        p7sFf4BullPlatform = 0;
        p7sFf8NoBirdsPlatforms = 7u;
        p7sFf10MinotaurPlatforms = 7u;
        p7sFf10BullPlatforms = 0u;
    }

    private void ClearP7SRule(string name)
    {
        var ffIdx = P7SForbiddenFruitIndex(name);
        if (ffIdx > 0)
        {
            ClearP7SForbiddenFruitState();
            return;
        }
        switch (name)
        {
            case "Border":
                p7sActiveBridges.Clear();
                p7sDisappearingBridges.Clear();
                p7sBorderAoe = null;
                if (IsP7SAgdistis)
                {
                    Arena = EndwalkerSavageCatalog.P7SDefaultArena;
                    Center = EndwalkerSavageCatalog.P7SDefaultCenter;
                    ewSavSampleRadius = EndwalkerSavageCatalog.P7SDefaultRadius;
                }
                break;
            case "DispersedCondensedAero":
                p7sAeroCondensed = false;
                p7sAeroDone = false;
                break;
            case "BladesOfAttis":
                p7sBladesLines.Clear();
                p7sBladesPublished.Clear();
                p7sBladesVersion = p7sBladesLastVersion = p7sBladesLastCount = 0;
                break;
            case "HemitheosHoly":
                p7sHolyStacks.Clear();
                break;
            case "BoughOfAttisBack":
                p7sBoughBackNumCasts = 0;
                break;
            case "BoughOfAttisFront":
                p7sBoughFrontNumCasts = 0;
                break;
            case "BoughOfAttisSide":
                p7sBoughSideNumCasts = 0;
                break;
            case "WindsHoly":
                p7sWindsStacks.Clear();
                p7sWindsSpreads.Clear();
                foreach (var l in p7sWindsFutureStacks) l.Clear();
                foreach (var l in p7sWindsFutureSpreads) l.Clear();
                p7sWindsNumCasts = 0;
                break;
            case "HemitheosAeroKnockback1":
                p7sKb1Casters.Clear();
                p7sKb1NumCasts = 0;
                break;
            case "HemitheosAeroKnockback2":
                p7sKb2Casters.Clear();
                p7sKb2NumCasts = 0;
                break;
            case "HemitheosHolySpread":
                p7sHolySpreads.Clear();
                break;
            case "HemitheosGlareMine":
                p7sGlareMineNumCasts = 0;
                break;
        }
    }

    private void ReplayP7SRule(BozjaRule rule)
    {
        P7SOnRuleAdded(rule);
    }

    private void P7SOnRuleAdded(BozjaRule rule)
    {
        var ffIdx = P7SForbiddenFruitIndex(rule.Component);
        if (ffIdx > 0)
        {
            p7sFfActive = ffIdx;
            p7sFf8NoBirdsPlatforms = 7u;
            p7sFf10MinotaurPlatforms = 7u;
        }
    }

    private void RebuildP7SBladesCache()
    {
        if (p7sBladesLastCount == p7sBladesLines.Count && p7sBladesVersion == p7sBladesLastVersion)
            return;
        p7sBladesPublished.Clear();
        for (var i = 0; i < p7sBladesLines.Count; ++i)
        {
            var line = p7sBladesLines[i];
            var pos = line.Next;
            var time = line.NextExp > Now ? line.NextExp : Now;
            for (var j = 1; j < line.Left; ++j)
            {
                pos += line.Advance;
                time = time.AddSeconds(2d);
                p7sBladesPublished.Add((SbExQuantized(pos), time, false));
            }
        }
        for (var i = 0; i < p7sBladesLines.Count; ++i)
        {
            var line = p7sBladesLines[i];
            if (line.Left != 0)
                p7sBladesPublished.Add((SbExQuantized(line.Next), line.NextExp, true));
        }
        p7sBladesLastCount = p7sBladesLines.Count;
        p7sBladesLastVersion = p7sBladesVersion;
    }

    private void UpdateP7S()
    {
        if (EwSavHas("BladesOfAttis"))
            RebuildP7SBladesCache();

        if (p7sFfActive != 0)
        {
            Array.Clear(p7sFfTetherClips);
            var party = SbExLivingParty(true).Where(p => p.Slot is >= 0 and < 8).ToArray();
            foreach (var (slot, player) in party)
            {
                var source = p7sFfTetherSources[slot];
                if (source == null) continue;
                var isMinotaur = source.Actor.Oid == 0x3A33u;
                var off = player.Actor.Position - source.Actor.Position;
                var dir = SbExAngleFromDirection(off.X, off.Z);
                var (sin, cos) = EwExDir(dir);
                ulong hit = 0ul;
                foreach (var (oSlot, other) in party)
                {
                    if (oSlot == slot) continue;
                    var clipped = isMinotaur
                        ? SbExConeCheck(other.Actor.Position, source.Actor.Position, 60f, dir, 22.5f * MathConstants.DegToRad)
                        : SbExRectCheck(other.Actor.Position, source.Actor.Position, sin, cos, 60f, 0f, 4f);
                    if (clipped) hit |= 1UL << oSlot;
                }
                p7sFfTetherClips[slot] = hit;
            }
        }
    }

    private void P7SMapEffect(byte index, uint state)
    {
        if (!EwSavHas("Border")) return;

        void AddBridges((Vector3 Start, Vector3 End)[] bridges)
        {
            foreach (var b in bridges) p7sActiveBridges.Add(b);
            var (arena, _, radius) = EndwalkerSavageCatalog.BuildP7SSmallPlatforms(p7sActiveBridges);
            Arena = arena;
            ewSavSampleRadius = radius;
        }

        void AddBridgesWarning((Vector3 Start, Vector3 End)[] bridges)
        {
            foreach (var b in bridges) p7sDisappearingBridges.Add(b);
            var (poly, origin) = EndwalkerSavageCatalog.BuildP7SBridgeWarningAoe(p7sDisappearingBridges, Center);
            p7sBorderAoe = (poly, origin, Now.AddSeconds(5.7d));
        }

        void RemoveBridges((Vector3 Start, Vector3 End)[] bridges)
        {
            foreach (var b in bridges) p7sActiveBridges.Remove(b);
            p7sBorderAoe = null;
            p7sDisappearingBridges.Clear();
            var (arena, _, radius) = EndwalkerSavageCatalog.BuildP7SSmallPlatforms(p7sActiveBridges);
            Arena = arena;
            ewSavSampleRadius = radius;
        }

        switch (index)
        {
            case 0:
                switch (state)
                {
                    case 0x00020001u:
                        p7sBorderAoe = (EndwalkerSavageCatalog.P7SSmallPrepAoe.Poly, EndwalkerSavageCatalog.P7SSmallPrepAoe.Origin, Now.AddSeconds(6.8d));
                        break;
                    case 0x00800040u:
                        p7sBorderAoe = null;
                        var (arena, center, radius) = EndwalkerSavageCatalog.BuildP7SSmallPlatforms([]);
                        Arena = arena;
                        Center = center;
                        ewSavSampleRadius = radius;
                        break;
                    case 0x02000100u:
                        var largePrep = EndwalkerSavageCatalog.BuildP7SLargePrepAoe(Center);
                        p7sBorderAoe = (largePrep.Poly, largePrep.Origin, Now.AddSeconds(6.8d));
                        break;
                    case 0x08000004u:
                        p7sBorderAoe = null;
                        Arena = EndwalkerSavageCatalog.P7SDefaultArena;
                        Center = EndwalkerSavageCatalog.P7SDefaultCenter;
                        ewSavSampleRadius = EndwalkerSavageCatalog.P7SDefaultRadius;
                        break;
                }
                break;
            case 1:
                switch (state)
                {
                    case 0x00020001u: AddBridges(EndwalkerSavageCatalog.P7SBridgeN); break;
                    case 0x00200010u: AddBridgesWarning(EndwalkerSavageCatalog.P7SBridgeN); break;
                    case 0x00800004u: RemoveBridges(EndwalkerSavageCatalog.P7SBridgeN); break;
                }
                break;
            case 2:
                switch (state)
                {
                    case 0x00020001u: AddBridges(EndwalkerSavageCatalog.P7SBridgeEW); break;
                    case 0x00200010u: AddBridgesWarning(EndwalkerSavageCatalog.P7SBridgeEW); break;
                    case 0x00800004u: RemoveBridges(EndwalkerSavageCatalog.P7SBridgeEW); break;
                }
                break;
            case 6:
                switch (state)
                {
                    case 0x00020001u: AddBridges(EndwalkerSavageCatalog.P7SBridgeCenter); break;
                    case 0x00200010u: AddBridgesWarning(EndwalkerSavageCatalog.P7SBridgeCenter); break;
                    case 0x00800004u: RemoveBridges(EndwalkerSavageCatalog.P7SBridgeCenter); break;
                }
                break;
        }
    }

    private void P7SActionTimeline(BozjaActor actor, ushort id)
    {
        if (id != 0x11D1 || p7sFfActive == 0)
            return;

        DateTime? castStart = p7sFfActive switch
        {
            1 => Now.AddSeconds(12.5d),
            2 => Now.AddSeconds(12.5d),
            3 => Now.AddSeconds(10.5d),
            4 => PredictFF4(actor),
            6 => Now.AddSeconds(14.1d),
            7 => Now.AddSeconds(16.5d),
            8 => PredictFF8(actor),
            9 => actor.Actor.Oid == 0x3A2Fu ? Now.AddSeconds(12.5d) : null,
            10 => PredictFF10(actor),
            _ => null,
        };
        if (castStart is { } cs)
        {
            var shape = actor.Actor.Oid switch
            {
                0x3A2Eu => P7SCircle10,
                0x3A2Fu => P7SRect60x8,
                _ => null,
            };
            if (shape != null)
                p7sFfPredictedAoes.Add((actor, shape, cs.AddSeconds(3d)));
        }

        DateTime? PredictFF4(BozjaActor fruit)
        {
            if (fruit.Actor.Oid == 0x3A2Eu)
                p7sFf4BullPlatform = P7SPlatformFromOffset(fruit.Actor.Position - Center);
            return null;
        }

        DateTime? PredictFF8(BozjaActor fruit)
        {
            if (fruit.Actor.Oid != 0x3A2Fu)
                return null;
            p7sFf8NoBirdsPlatforms &= ~(1u << P7SPlatformFromOffset(fruit.Actor.Position - Center));
            Array.Fill(p7sFfSafePlatforms, p7sFf8NoBirdsPlatforms);
            return Now.AddSeconds(12.5f);
        }

        DateTime? PredictFF10(BozjaActor fruit)
        {
            switch (fruit.Actor.Oid)
            {
                case 0x3A30u:
                    p7sFf10MinotaurPlatforms &= ~(1u << P7SPlatformFromOffset(Center - fruit.Actor.Position));
                    break;
                case 0x3A2Eu:
                    p7sFf10BullPlatforms |= 1u << P7SPlatformFromOffset(fruit.Actor.Position - Center);
                    break;
            }
            return null;
        }
    }

    private void P7SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (!gain) return;
        if (!(EwSavHas("WindsHoly") && (onlyRule == null || onlyRule.Component == "WindsHoly")))
            return;
        switch (status.Id)
        {
            case 3308u:
            case 3310u:
                p7sWindsSpreads.Add(new(actor, 7f, default));
                break;
            case 3397u:
            case 3391u:
                p7sWindsFutureSpreads[0].Add(actor);
                break;
            case 3392u:
                p7sWindsFutureSpreads[1].Add(actor);
                break;
            case 3393u:
                p7sWindsFutureSpreads[2].Add(actor);
                break;
            case 3309u:
            case 3311u:
                p7sWindsStacks.Add(new(actor, 6f, default, 4, int.MaxValue, 0ul));
                break;
            case 3398u:
            case 3394u:
                p7sWindsFutureStacks[0].Add(actor);
                break;
            case 3395u:
                p7sWindsFutureStacks[1].Add(actor);
                break;
            case 3396u:
                p7sWindsFutureStacks[2].Add(actor);
                break;
        }
    }

    private void P7STether(BozjaActor source, (uint Id, ulong Target) tether, BozjaRule? onlyRule)
    {
        if (p7sFfActive == 0) return;
        if (onlyRule != null && P7SForbiddenFruitIndex(onlyRule.Component) != p7sFfActive) return;
        if (tether.Id is not (6u or 57u or 1u or 17u)) return;

        var slot = PartySlot(tether.Target);
        if (slot is < 0 or >= 8) return;

        p7sFfTetherSources[slot] = source;
        ++p7sFfNumAssignedTethers;

        switch (p7sFfActive)
        {
            case 4:
                if (tether.Id == 6u)
                    p7sFfSafePlatforms[slot] |= 1u << p7sFf4BullPlatform;
                else if (tether.Id is 1u or 57u)
                {
                    var safe = 7u & ~(1u << p7sFf4BullPlatform);
                    safe &= ~(1u << P7SPlatformFromOffset(source.Actor.Position - Center));
                    p7sFfSafePlatforms[slot] = safe;
                }
                break;
            case 8:
            {
                var safe = 7u & ~p7sFf8NoBirdsPlatforms;
                safe &= ~(1u << P7SPlatformFromOffset(source.Actor.Position - Center));
                p7sFfSafePlatforms[slot] = safe;
                break;
            }
            case 10:
                p7sFfSafePlatforms[slot] = tether.Id switch
                {
                    6u => p7sFf10BullPlatforms,
                    17u => 7u & ~(p7sFf10MinotaurPlatforms | p7sFf10BullPlatforms),
                    _ => p7sFf10MinotaurPlatforms,
                };
                break;
        }
    }

    private bool StartP7S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (P7SForbiddenFruitIndex(rule.Component) != 0)
        {
            switch (spell.ActionId)
            {
                case 30738u:
                    p7sFfPredictedAoes.Clear();
                    p7sFfActiveAoes.Add((actor, P7SCircle10));
                    break;
                case 30741u:
                    p7sFfPredictedAoes.Clear();
                    p7sFfActiveAoes.Add((actor, P7SRect60x8));
                    break;
                case 30745u:
                    p7sFfMinotaursBaited = true;
                    p7sFfActiveAoes.Add((actor, P7SConeMinotaurUntethered));
                    break;
            }
            return true;
        }

        switch (rule.Component)
        {
            case "DispersedCondensedAero":
                if (spell.ActionId == 30774u) p7sAeroCondensed = true;
                break;
            case "BladesOfAttis":
                if (spell.ActionId == 30767u)
                {
                    var (sin, cos) = EwExDir(spell.Rotation ?? 0f);
                    p7sBladesLines.Add((actor.Actor.Position, new Vector3(7f * sin, 0f, 7f * cos), Activation(actor), 8));
                }
                break;
            case "HemitheosHoly":
                if (spell.ActionId == 30779u && Actors.GetValueOrDefault(spell.TargetId) is { } stackTarget)
                    p7sHolyStacks.Add(new(stackTarget, 6f, Activation(actor), 4, 4, 0ul));
                break;
            case "HemitheosHolySpread":
                if (spell.ActionId == 30770u && Actors.GetValueOrDefault(spell.TargetId) is { } spreadTarget)
                    p7sHolySpreads.Add(new(spreadTarget, 6f, Activation(actor)));
                break;
            case "HemitheosAeroKnockback1":
                if (spell.ActionId == 31243u)
                    p7sKb1Casters.Add((actor.Actor.Id, spell.Location with { Y = 0f }, Activation(actor)));
                break;
            case "HemitheosAeroKnockback2":
                if (spell.ActionId == 30772u)
                    p7sKb2Casters.Add((actor.Actor.Id, spell.Location with { Y = 0f }, Activation(actor)));
                break;
        }
        return true;
    }

    private bool FinishP7S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (P7SForbiddenFruitIndex(rule.Component) != 0)
        {
            if (spell.ActionId is 30738u or 30741u or 30745u)
                p7sFfActiveAoes.RemoveAll(i => ReferenceEquals(i.Actor, actor));
            return true;
        }

        switch (rule.Component)
        {
            case "HemitheosHoly":
                if (spell.ActionId == 30779u)
                    p7sHolyStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                break;
            case "HemitheosHolySpread":
                if (spell.ActionId == 30770u)
                    p7sHolySpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                break;
            case "HemitheosAeroKnockback1":
                if (spell.ActionId == 31243u)
                    p7sKb1Casters.RemoveAll(c => c.Id == actor.Actor.Id);
                break;
            case "HemitheosAeroKnockback2":
                if (spell.ActionId == 30772u)
                    p7sKb2Casters.RemoveAll(c => c.Id == actor.Actor.Id);
                break;
        }
        return true;
    }

    private void P7SEffect(BozjaActor caster, uint action)
    {
        if (EwSavHas("DispersedCondensedAero") && action is 30775u or 30776u)
            p7sAeroDone = true;

        if (EwSavHas("BladesOfAttis") && action is 30767u or 30768u)
        {
            var pos = caster.Actor.Position;
            for (var i = 0; i < p7sBladesLines.Count; ++i)
            {
                var line = p7sBladesLines[i];
                if (MathF.Abs(line.Next.X - pos.X) <= 1f && MathF.Abs(line.Next.Z - pos.Z) <= 1f)
                {
                    var left = line.Left - 1;
                    if (left == 0) p7sBladesLines.RemoveAt(i);
                    else p7sBladesLines[i] = (pos + line.Advance, line.Advance, Now.AddSeconds(2d), left);
                    ++p7sBladesVersion;
                    break;
                }
            }
        }

        if (EwSavHas("BoughOfAttisBack") && action == 30759u) ++p7sBoughBackNumCasts;
        if (EwSavHas("BoughOfAttisFront") && action == 30754u) ++p7sBoughFrontNumCasts;
        if (EwSavHas("BoughOfAttisSide") && action == 30757u) ++p7sBoughSideNumCasts;
        if (EwSavHas("HemitheosGlareMine") && action == 30752u) ++p7sGlareMineNumCasts;
        if (EwSavHas("HemitheosAeroKnockback1") && action == 31243u) ++p7sKb1NumCasts;
        if (EwSavHas("HemitheosAeroKnockback2") && action == 30772u) ++p7sKb2NumCasts;

        if (EwSavHas("WindsHoly") && action == 30748u)
        {
            p7sWindsStacks.Clear();
            p7sWindsSpreads.Clear();
            if (p7sWindsNumCasts < 4)
            {
                foreach (var a in p7sWindsFutureStacks[p7sWindsNumCasts])
                    p7sWindsStacks.Add(new(a, 6f, default, 4, int.MaxValue, 0ul));
                foreach (var a in p7sWindsFutureSpreads[p7sWindsNumCasts])
                    p7sWindsSpreads.Add(new(a, 7f, default));
            }
            ++p7sWindsNumCasts;
        }

        if (p7sFfActive != 0)
        {
            var watched = p7sFfActive switch
            {
                1 or 3 or 6 => 30738u,
                2 or 7 or 8 or 9 => 30741u,
                4 => 30745u,
                5 => 30764u,
                10 => 30742u,
                _ => 0u,
            };
            if (action == watched)
                ++p7sFfNumCasts;
        }
    }

    private IEnumerable<(GeometryTemplate Shape, Vector3 Origin, float Rotation, DateTime Activation)> P7SForbiddenFruitAoes()
    {
        for (var i = 0; i < p7sFfPredictedAoes.Count; ++i)
        {
            var (actor, shape, act) = p7sFfPredictedAoes[i];
            yield return (shape, actor.Actor.Position, actor.Actor.Rotation, act);
        }
        for (var i = 0; i < p7sFfActiveAoes.Count; ++i)
        {
            var (actor, shape) = p7sFfActiveAoes[i];
            if (actor.Cast is { } cast)
                yield return (shape, cast.Location, cast.Rotation ?? 0f, Activation(actor));
        }
    }

    private IEnumerable<BozjaAoe> P7SVisible(BozjaRule rule)
    {
        if (Primary == null) yield break;
        if (P7SForbiddenFruitIndex(rule.Component) == p7sFfActive && p7sFfActive != 0)
        {
            foreach (var (shape, origin, rot, act) in P7SForbiddenFruitAoes())
                yield return new(SbExMakeCast(rule, Primary, shape, origin, rot, act), false);

            if (p7sFfActive == 10)
            {
                foreach (var member in Party.Where(p => p.Slot is >= 0 and < 8).OrderBy(p => p.Slot))
                {
                    var source = p7sFfTetherSources[member.Slot];
                    if (source == null || Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false } target)
                        continue;
                    var shape = source.Actor.Oid == 0x3A33u ? P7SConeMinotaurTethered : P7SRect60x8;
                    var off = target.Actor.Position - source.Actor.Position;
                    var dir = SbExAngleFromDirection(off.X, off.Z);
                    yield return new(SbExMakeCast(rule, source, shape, source.Actor.Position, dir, default), false, false);
                }
            }
            yield break;
        }

        switch (rule.Component)
        {
            case "Border":
                if (p7sBorderAoe is { } b)
                    yield return new(SbExMakeCast(rule, Primary, new DtSavClipperSdfTemplate(b.Poly, b.Origin, false), b.Origin, 0f, b.Activation), false);
                break;
            case "BladesOfAttis":
                RebuildP7SBladesCache();
                for (var i = 0; i < p7sBladesPublished.Count; ++i)
                {
                    var (origin, act, danger) = p7sBladesPublished[i];
                    yield return new(SbExMakeCast(rule, Primary, P7SCircle7, origin, 0f, act), danger);
                }
                break;
        }
    }

    private IEnumerable<BozjaHint> P7SHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        if (P7SForbiddenFruitIndex(rule.Component) == p7sFfActive && p7sFfActive != 0)
        {
            if (Primary != null)
            {
                var inAoe = false;
                foreach (var (shape, origin, rot, act) in P7SForbiddenFruitAoes())
                    if (SbExMakeCast(rule, Primary, shape, origin, rot, act).Contains(viewer.Actor.Position))
                    {
                        inAoe = true;
                        break;
                    }
                if (inAoe)
                    yield return new("GTFO from aoe!", true);
            }
            if (slot is >= 0 and < 8)
            {
                if (p7sFfTetherClips[slot] != 0ul)
                    yield return new("Hitting others with tether!", true);
                var pcBit = 1UL << slot;
                var clipped = false;
                for (var i = 0; i < 8; ++i)
                    if ((p7sFfTetherClips[i] & pcBit) != 0ul)
                    {
                        clipped = true;
                        break;
                    }
                if (clipped)
                    yield return new("Clipped by other tethers!", true);
            }
            yield break;
        }

        switch (rule.Component)
        {
            case "DispersedCondensedAero":
                if (p7sAeroCondensed)
                {
                    if (Primary?.Actor.TargetId == viewer.Actor.Id)
                    {
                        var nonTankIn = SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer)
                            && !EwExTank(p.Actor) && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 6f));
                        yield return new("Stack with other tank or press invuln!", nonTankIn);
                    }
                    else if (Primary != null && Actors.GetValueOrDefault(Primary.Actor.TargetId) is { } mt
                        && SbExInCircle(viewer.Actor.Position, mt.Actor.Position, 6f))
                    {
                        yield return new("GTFO from tank!", true);
                    }
                }
                else
                {
                    if (EwExTank(viewer))
                    {
                        var anyIn = SbExLivingParty(true).Any(p => !ReferenceEquals(p.Actor, viewer)
                            && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 8f));
                        yield return new("GTFO from raid!", anyIn);
                    }
                    else if (SbExLivingParty(true).Any(p => EwExTank(p.Actor)
                        && SbExInCircle(p.Actor.Actor.Position, viewer.Actor.Position, 8f)))
                    {
                        yield return new("GTFO from tanks!", true);
                    }
                }
                break;
            case "HemitheosHoly":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p7sHolyStacks, [])) yield return h;
                break;
            case "HemitheosHolySpread":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p7sHolySpreads)) yield return h;
                break;
            case "WindsHoly":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p7sWindsStacks, p7sWindsSpreads)) yield return h;
                break;
            case "HemitheosAeroKnockback1":
            case "HemitheosAeroKnockback2":
                foreach (var (_, to) in P7SMovements(viewer, rule))
                    if (!Arena.Contains(to, 0f))
                    {
                        yield return new("About to be knocked into danger!", true);
                        break;
                    }
                break;
        }
    }

    private IEnumerable<BozjaZone> P7SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (P7SForbiddenFruitIndex(rule.Component) == p7sFfActive && p7sFfActive != 0)
        {
            var idx = 0;
            foreach (var (shape, origin, rot, act) in P7SForbiddenFruitAoes())
                yield return new($"p7s/ff/{idx++}", rule.Component, act, shape, origin, rot);
            yield break;
        }

        switch (rule.Component)
        {
            case "Border":
                if (p7sBorderAoe is { } b)
                    yield return new("p7s/border", rule.Component, b.Activation, new DtSavClipperSdfTemplate(b.Poly, b.Origin, false), b.Origin, 0f);
                break;
            case "BladesOfAttis":
                RebuildP7SBladesCache();
                for (var i = 0; i < p7sBladesPublished.Count; ++i)
                {
                    var (origin, act, danger) = p7sBladesPublished[i];
                    yield return new($"p7s/blades/{(danger ? "i" : "f")}/{i}", rule.Component, act, P7SCircle7, origin, 0f);
                }
                break;
            case "HemitheosHoly":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p7sHolyStacks, [])) yield return z;
                break;
            case "HemitheosHolySpread":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p7sHolySpreads)) yield return z;
                break;
            case "WindsHoly":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p7sWindsStacks, p7sWindsSpreads)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> P7SDamage(BozjaRule rule) => rule.Component switch
    {
        "WindsHoly" => EwExUniformStackSpreadDamage(p7sWindsStacks, p7sWindsSpreads),
        _ => [],
    };

    private IEnumerable<(Vector3 From, Vector3 To)> P7SMovements(BozjaActor viewer, BozjaRule rule)
    {
        List<(ulong Id, Vector3 Origin, DateTime Activation)>? casters = rule.Component switch
        {
            "HemitheosAeroKnockback1" => p7sKb1Casters,
            "HemitheosAeroKnockback2" => p7sKb2Casters,
            _ => null,
        };
        if (casters == null || casters.Count == 0) yield break;
        var from = viewer.Actor.Position;
        for (var i = 0; i < casters.Count; ++i)
        {
            var (_, origin, act) = casters[i];
            if (EwExIsKnockbackImmune(viewer, act)) continue;
            var to = P1SAwayFromSource(from, origin, 16f);
            if (to != from)
            {
                yield return (from, to);
                from = to;
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe, bool DangerColor)> P7SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (P7SForbiddenFruitIndex(rule.Component) == p7sFfActive && p7sFfActive != 0)
        {
            var slot = PartySlot(viewer.Actor.Id);
            if (slot is >= 0 and < 8 && p7sFfTetherSources[slot] is { } source)
                yield return (source.Actor.Position, viewer.Actor.Position, false, source.Actor.Oid == 0x3A32u);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P7SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (P7SForbiddenFruitIndex(rule.Component) == p7sFfActive && p7sFfActive != 0 && Primary != null)
        {
            var slot = PartySlot(viewer.Actor.Id);
            var tetherSource = slot is >= 0 and < 8 ? p7sFfTetherSources[slot] : null;
            if (p7sFfActive == 5)
            {
                foreach (var t in Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == 0x1EB793u))
                    yield return (SbExMakeCast(rule, Primary, P7SCircle5, t.Actor.Position, 0f, default), tetherSource == null, false);
                yield break;
            }

            if (slot is >= 0 and < 8)
            {
                var safeMask = p7sFfSafePlatforms[slot];
                for (var p = 0; p < 3; ++p)
                    if ((safeMask & (1u << p)) != 0u)
                    {
                        var (sin, cos) = EwExDir(P7SPlatformDirRad(p));
                        var pos = Center + new Vector3(sin * 16.5f, 0f, cos * 16.5f);
                        yield return (SbExMakeCast(rule, Primary, P7SCircle10, pos, 0f, default), true, false);
                    }
            }

            if (p7sFfActive == 4 && p7sFfNumAssignedTethers > 0 && !p7sFfMinotaursBaited && tetherSource == null)
            {
                var (sin, cos) = EwExDir(P7SPlatformDirRad(p7sFf4BullPlatform));
                var pos = Center - new Vector3(2f * sin, 0f, 2f * cos);
                yield return (SbExMakeCast(rule, Primary, P7SCircle2, pos, 0f, default), true, false);
            }
            yield break;
        }

        switch (rule.Component)
        {
            case "DispersedCondensedAero":
                if (p7sAeroCondensed)
                {
                    if (Primary != null && Actors.GetValueOrDefault(Primary.Actor.TargetId) is { } mt)
                        yield return (SbExMakeCast(rule, mt, P7SCircle6, mt.Actor.Position, 0f, default), false, true);
                }
                else
                {
                    foreach (var (_, tank) in SbExLivingParty(true))
                        if (EwExTank(tank))
                            yield return (SbExMakeCast(rule, tank, P7SCircle8, tank.Actor.Position, 0f, default), false, true);
                }
                break;
            case "HemitheosHoly":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p7sHolyStacks, []))
                    yield return (c, safe, false);
                break;
            case "HemitheosHolySpread":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], p7sHolySpreads))
                    yield return (c, safe, false);
                break;
            case "WindsHoly":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p7sWindsStacks, p7sWindsSpreads, true))
                    yield return (c, safe, false);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P7SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        if (P7SForbiddenFruitIndex(rule.Component) == p7sFfActive && p7sFfActive != 0)
        {
            var pcSlot = PartySlot(viewer.Actor.Id);
            if (pcSlot is < 0 or >= 8) yield break;
            var pcBit = 1UL << pcSlot;
            foreach (var (playerSlot, player) in SbExLivingParty(true))
            {
                if (playerSlot == pcSlot || playerSlot is < 0 or >= 8) continue;
                var playerBit = 1UL << playerSlot;
                if ((p7sFfTetherClips[playerSlot] & pcBit) != 0ul || (p7sFfTetherClips[pcSlot] & playerBit) != 0ul)
                    yield return (player, true, null);
            }
            yield break;
        }

        switch (rule.Component)
        {
            case "DispersedCondensedAero":
                foreach (var (_, player) in SbExLivingParty(true))
                {
                    if (ReferenceEquals(player, viewer)) continue;
                    var danger = p7sAeroCondensed ? Primary?.Actor.TargetId == player.Actor.Id : EwExTank(player);
                    if (danger)
                        yield return (player, true, null);
                }
                break;
            case "HemitheosHoly":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p7sHolyStacks, [])) yield return p;
                break;
            case "HemitheosHolySpread":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], p7sHolySpreads)) yield return p;
                break;
            case "WindsHoly":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p7sWindsStacks, p7sWindsSpreads)) yield return p;
                break;
        }
    }
}
