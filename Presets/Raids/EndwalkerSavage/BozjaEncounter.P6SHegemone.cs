using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate P6SSynergyNormalShape = new CircleTemplate(5f);
    private static readonly GeometryTemplate P6SSynergyChelicCone = new FanTemplate(60f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P6SPolyRect = new RectangleTemplate(10f, 10f);
    private static readonly GeometryTemplate P6SExocleaverCone = new FanTemplate(30f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P6SChorosCone = new FanTemplate(40f, 90f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P6STransCone = new FanTemplate(60f, 30f * MathConstants.DegToRad);
    private static readonly GeometryTemplate P6SPteraCone = new FanTemplate(30f, 180f * MathConstants.DegToRad);

    // Synergy
    internal bool p6sSynergyDone;
    private readonly BozjaActor?[] p6sSynergyTargets = new BozjaActor?[2];
    private bool p6sSynergyChelic;

    // Polyominoid
    private readonly byte[] p6sPolyStates = new byte[16]; // 0=None, 1=Plus, 2=Cross
    private readonly List<(BozjaActor From, BozjaActor To)> p6sPolyTethers = [];
    private uint p6sPolyDangerCells;
    private bool p6sPolyDirty;
    private int p6sPolyNumCasts;

    // UnholyDarkness / DarkAshes / DarkSphere / Agonies / PteraIxouSpreadStack
    private readonly List<EwExStackEntry> p6sUnholyStacks = [];
    private int p6sUnholyFinished;
    private readonly List<EwExSpreadEntry> p6sDarkAshesSpreads = [];
    private int p6sDarkAshesFinished;
    private readonly List<EwExSpreadEntry> p6sDarkSphereSpreads = [];
    private int p6sDarkSphereFinished;
    private readonly List<EwExStackEntry> p6sAgoniesStacks = [];
    private readonly List<EwExSpreadEntry> p6sAgoniesSpreads = [];
    internal bool p6sAgoniesActive => p6sAgoniesStacks.Count > 0 || p6sAgoniesSpreads.Count > 0;
    private readonly List<EwExStackEntry> p6sPteraSSStacks = [];
    private readonly List<EwExSpreadEntry> p6sPteraSSSpreads = [];

    // Exocleaver & ChorosIxou
    private readonly List<float> p6sExoDirs = [];
    private bool p6sExoFirstDone;
    private int p6sExoNumCasts;
    private readonly List<float> p6sChorosDirs = [];
    internal bool p6sChorosFirstDone;
    internal bool p6sChorosSecondDone;

    // PathogenicCells
    private readonly int[] p6sPathoOrder = new int[8];
    private int p6sPathoNumCasts;

    // Transmission
    private readonly DateTime[] p6sTransExpire = new DateTime[8];
    private ulong p6sTransSnake;
    private ulong p6sTransWing;
    private ulong p6sTransStuns;
    private readonly ulong[] p6sTransClips = new ulong[8];
    private ulong p6sTransClippedByOthers;
    private int p6sTransNumCasts;
    internal bool p6sTransStunsActive => p6sTransStuns != 0ul;

    // AetheronecrosisPredation & PteraIxou
    private readonly int[] p6sAetherOrders = new int[8];
    private ulong p6sAetherVulnSnake;
    private ulong p6sAetherVulnWing;
    internal int p6sAetherNumCasts;
    internal int p6sPredationNumCasts;
    internal bool p6sAetherActive => (p6sAetherVulnSnake | p6sAetherVulnWing) != 0ul;
    private ulong p6sPteraVulnSnake;
    private ulong p6sPteraVulnWing;
    private int p6sPteraNumCasts;

    private void ClearP6S()
    {
        ClearP6SRule("Synergy");
        ClearP6SRule("Polyominoid");
        ClearP6SRule("UnholyDarkness");
        ClearP6SRule("Exocleaver");
        ClearP6SRule("PathogenicCells");
        ClearP6SRule("Agonies");
        ClearP6SRule("ChorosIxou");
        ClearP6SRule("Transmission");
        ClearP6SRule("DarkAshes");
        ClearP6SRule("AetheronecrosisPredation");
        ClearP6SRule("PteraIxou");
        ClearP6SRule("PteraIxouSpreadStack");
        ClearP6SRule("DarkSphere");
    }

    private void ClearP6SRule(string name)
    {
        switch (name)
        {
            case "Synergy":
                p6sSynergyDone = false;
                p6sSynergyTargets[0] = p6sSynergyTargets[1] = null;
                p6sSynergyChelic = false;
                break;
            case "Polyominoid":
                Array.Clear(p6sPolyStates);
                p6sPolyTethers.Clear();
                p6sPolyDangerCells = 0u;
                p6sPolyDirty = false;
                p6sPolyNumCasts = 0;
                break;
            case "UnholyDarkness":
                p6sUnholyStacks.Clear();
                p6sUnholyFinished = 0;
                break;
            case "Exocleaver":
                p6sExoDirs.Clear();
                p6sExoFirstDone = false;
                p6sExoNumCasts = 0;
                break;
            case "PathogenicCells":
                Array.Clear(p6sPathoOrder);
                p6sPathoNumCasts = 0;
                break;
            case "Agonies":
                p6sAgoniesStacks.Clear();
                p6sAgoniesSpreads.Clear();
                break;
            case "ChorosIxou":
                p6sChorosDirs.Clear();
                p6sChorosFirstDone = false;
                p6sChorosSecondDone = false;
                break;
            case "Transmission":
                Array.Clear(p6sTransExpire);
                p6sTransSnake = 0ul;
                p6sTransWing = 0ul;
                p6sTransStuns = 0ul;
                Array.Clear(p6sTransClips);
                p6sTransClippedByOthers = 0ul;
                p6sTransNumCasts = 0;
                break;
            case "DarkAshes":
                p6sDarkAshesSpreads.Clear();
                p6sDarkAshesFinished = 0;
                break;
            case "AetheronecrosisPredation":
                Array.Clear(p6sAetherOrders);
                p6sAetherVulnSnake = 0ul;
                p6sAetherVulnWing = 0ul;
                p6sAetherNumCasts = 0;
                p6sPredationNumCasts = 0;
                break;
            case "PteraIxou":
                p6sPteraVulnSnake = 0ul;
                p6sPteraVulnWing = 0ul;
                p6sPteraNumCasts = 0;
                break;
            case "PteraIxouSpreadStack":
                p6sPteraSSStacks.Clear();
                p6sPteraSSSpreads.Clear();
                break;
            case "DarkSphere":
                p6sDarkSphereSpreads.Clear();
                p6sDarkSphereFinished = 0;
                break;
        }
    }

    private void ReplayP6SRule(BozjaRule rule)
    {
        if (rule.Component == "Polyominoid")
            p6sPolyDirty = true;
    }

    private static int P6SPolyCoordToIndex(float c) => c switch
    {
        < 90f => 0,
        < 100f => 1,
        < 110f => 2,
        _ => 3,
    };

    private static int P6SPolyPosToIndex(Vector3 pos)
        => P6SPolyCoordToIndex(pos.Z) * 4 + P6SPolyCoordToIndex(pos.X);

    private static Vector3 P6SPolyIndexToPos(int i)
        => new(85f + 10f * (i & 3), 0f, 85f + 10f * (i >> 2));

    private bool P6STransImminent(int slot)
    {
        var expire = p6sTransExpire[slot];
        return expire != default && (expire - Now).TotalSeconds < 2d;
    }

    private IEnumerable<(int Slot, BozjaActor Player, float Dir)> P6STransActiveAoes()
    {
        foreach (var member in Party.Where(p => p.Slot is >= 0 and < 8).OrderBy(p => p.Slot))
        {
            if (Actors.GetValueOrDefault(member.EntityId) is not { Destroyed: false } player)
                continue;
            var bit = 1UL << member.Slot;
            if ((p6sTransSnake & bit) != 0ul)
                yield return (member.Slot, player, player.Actor.Rotation);
            if ((p6sTransWing & bit) != 0ul)
                yield return (member.Slot, player, player.Actor.Rotation + MathF.PI);
        }
    }

    private void UpdateP6S()
    {
        if (EwSavHas("Polyominoid") && p6sPolyDirty)
        {
            p6sPolyDirty = false;
            Span<byte> eff = stackalloc byte[16];
            p6sPolyStates.CopyTo(eff);
            foreach (var (from, to) in p6sPolyTethers)
            {
                var i1 = P6SPolyPosToIndex(from.Actor.Position);
                var i2 = P6SPolyPosToIndex(to.Actor.Position);
                (eff[i2], eff[i1]) = (eff[i1], eff[i2]);
            }
            p6sPolyDangerCells = 0u;
            for (var sq = 0; sq < 16; ++sq)
            {
                if (eff[sq] == 1)
                {
                    var x = sq & 0x3;
                    var z = sq & 0xC;
                    for (var i = 0; i < 4; ++i)
                    {
                        p6sPolyDangerCells |= 1u << (z + i);
                        p6sPolyDangerCells |= 1u << (x + i * 4);
                    }
                }
                else if (eff[sq] == 2)
                {
                    var x = sq & 0x3;
                    var z = sq & 0xC;
                    p6sPolyDangerCells |= 1u << sq;
                    for (var i = 1; i < 4; ++i)
                    {
                        var x1 = x + i;
                        var x2 = x - i;
                        var z1 = z + i * 4;
                        var z2 = z - i * 4;
                        if (x1 < 4 && z1 < 16) p6sPolyDangerCells |= 1u << (x1 + z1);
                        if (x1 < 4 && z2 >= 0) p6sPolyDangerCells |= 1u << (x1 + z2);
                        if (x2 >= 0 && z1 < 16) p6sPolyDangerCells |= 1u << (x2 + z1);
                        if (x2 >= 0 && z2 >= 0) p6sPolyDangerCells |= 1u << (x2 + z2);
                    }
                }
            }
        }

        if (EwSavHas("Transmission"))
        {
            Array.Clear(p6sTransClips);
            p6sTransClippedByOthers = 0ul;
            var living = SbExLivingParty(true).Where(p => p.Slot is >= 0 and < 8).ToArray();
            foreach (var (slot, player, dir) in P6STransActiveAoes())
            {
                ulong hit = 0ul;
                foreach (var (oSlot, other) in living)
                {
                    if (oSlot == slot) continue;
                    if (SbExConeCheck(other.Actor.Position, player.Actor.Position, 60f, dir, 15f * MathConstants.DegToRad))
                        hit |= 1UL << oSlot;
                }
                p6sTransClips[slot] = hit;
                p6sTransClippedByOthers |= hit;
            }
        }
    }

    private void P6SMapEffect(byte index, uint state)
    {
        if (!EwSavHas("Polyominoid")) return;
        var square = index switch
        {
            1 => 0x0,
            2 => 0x1,
            3 => 0x2,
            4 => 0x3,
            5 => 0x5,
            6 => 0x6,
            7 => 0x9,
            8 => 0xA,
            9 => 0xC,
            10 => 0xD,
            11 => 0xE,
            12 => 0xF,
            13 => 0x8,
            14 => 0xB,
            15 => 0x4,
            16 => 0x7,
            _ => -1,
        };
        if (square < 0) return;
        switch (state)
        {
            case 0x00020001u:
                p6sPolyStates[square] = 1;
                break;
            case 0x00400020u:
                p6sPolyStates[square] = 2;
                break;
        }
        p6sPolyDirty = true;
    }

    private void P6SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Match(string name) => EwSavHas(name) && (onlyRule == null || onlyRule.Component == name);
        var slot = PartySlot(actor.Actor.Id);
        if (slot is < 0 or >= 8) return;
        var bit = 1UL << slot;

        if (Match("Transmission"))
        {
            switch (status.Id)
            {
                case 3400u:
                case 3315u:
                    if (gain) p6sTransExpire[slot] = status.ExpiresAt;
                    break;
                case 3316u:
                case 3362u:
                    if (gain) p6sTransStuns |= bit;
                    else p6sTransStuns &= ~bit;
                    break;
            }
        }

        if (Match("AetheronecrosisPredation"))
        {
            switch (status.Id)
            {
                case 3319u:
                    if (gain) p6sAetherVulnSnake |= bit;
                    else p6sAetherVulnSnake &= ~bit;
                    break;
                case 3320u:
                    if (gain) p6sAetherVulnWing |= bit;
                    else p6sAetherVulnWing &= ~bit;
                    break;
                case 3321u:
                    if (gain)
                        p6sAetherOrders[slot] = (status.ExpiresAt - Now).TotalSeconds switch
                        {
                            < 10d => 2,
                            < 14d => 3,
                            < 18d => 4,
                            _ => 1,
                        };
                    break;
            }
        }

        if (Match("PteraIxou"))
        {
            switch (status.Id)
            {
                case 3319u:
                    if (gain) p6sPteraVulnSnake |= bit;
                    else p6sPteraVulnSnake &= ~bit;
                    break;
                case 3320u:
                    if (gain) p6sPteraVulnWing |= bit;
                    else p6sPteraVulnWing &= ~bit;
                    break;
            }
        }
    }

    private void P6SIcon(BozjaActor actor, uint icon)
    {
        if (EwSavHas("PathogenicCells") && icon is >= 79u and <= 86u)
        {
            var slot = PartySlot(actor.Actor.Id);
            if (slot is >= 0 and < 8)
                p6sPathoOrder[slot] = (int)icon - 79 + 1;
        }
    }

    private void P6STether(BozjaActor source, (uint Id, ulong Target) tether, BozjaRule? onlyRule)
    {
        bool Match(string name) => EwSavHas(name) && (onlyRule == null || onlyRule.Component == name);
        if (Match("Polyominoid") && tether.Id == 207u)
        {
            var target = Actors.GetValueOrDefault(tether.Target);
            if (target != null)
            {
                p6sPolyTethers.Add((source, target));
                p6sPolyDirty = true;
            }
        }
        if (Match("Transmission"))
        {
            var slot = PartySlot(source.Actor.Id);
            if (slot is >= 0 and < 8)
            {
                if (tether.Id == 208u) p6sTransSnake |= 1UL << slot;
                else if (tether.Id == 209u) p6sTransWing |= 1UL << slot;
            }
        }
    }

    private bool StartP6S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "Synergy":
                if (spell.ActionId == 30856u)
                    p6sSynergyTargets[0] = Actors.GetValueOrDefault(spell.TargetId);
                else if (spell.ActionId == 30857u)
                    p6sSynergyTargets[1] = Actors.GetValueOrDefault(spell.TargetId);
                else if (spell.ActionId == 30858u)
                {
                    p6sSynergyTargets[0] = Actors.GetValueOrDefault(spell.TargetId);
                    p6sSynergyChelic = true;
                }
                break;
            case "UnholyDarkness":
                if (spell.ActionId == 30866u && Actors.GetValueOrDefault(spell.TargetId) is { } uhTarget)
                    p6sUnholyStacks.Add(new(uhTarget, 6f, Activation(actor), 8, 8, 0ul));
                break;
            case "DarkAshes":
                if (spell.ActionId == 30862u && Actors.GetValueOrDefault(spell.TargetId) is { } daTarget)
                    p6sDarkAshesSpreads.Add(new(daTarget, 6f, Activation(actor)));
                break;
            case "DarkSphere":
                if (spell.ActionId == 30864u && Actors.GetValueOrDefault(spell.TargetId) is { } dsTarget)
                    p6sDarkSphereSpreads.Add(new(dsTarget, 10f, Activation(actor)));
                break;
            case "Agonies":
                if (spell.ActionId is 30832u or 30833u or 30834u && Actors.GetValueOrDefault(spell.TargetId) is { } agSpread)
                    p6sAgoniesSpreads.Add(new(agSpread, 15f, default));
                else if (spell.ActionId is 30829u or 30830u or 31247u && Actors.GetValueOrDefault(spell.TargetId) is { } agStack)
                    p6sAgoniesStacks.Add(new(agStack, 6f, default, 3, int.MaxValue, 0ul));
                break;
            case "PteraIxouSpreadStack":
                if (spell.ActionId == 30847u && Actors.GetValueOrDefault(spell.TargetId) is { } ptStack)
                    p6sPteraSSStacks.Add(new(ptStack, 6f, Activation(actor), 3, int.MaxValue, 0ul));
                else if (spell.ActionId == 30848u && Actors.GetValueOrDefault(spell.TargetId) is { } ptSpread)
                    p6sPteraSSSpreads.Add(new(ptSpread, 10f, Activation(actor)));
                break;
            case "Exocleaver":
                if (spell.ActionId == 30826u)
                    p6sExoDirs.Add(actor.Actor.Rotation);
                break;
            case "ChorosIxou":
                if (spell.ActionId is 30853u or 30854u)
                    p6sChorosDirs.Add(actor.Actor.Rotation);
                break;
        }
        return true;
    }

    private bool FinishP6S(BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "UnholyDarkness":
                if (spell.ActionId == 30866u)
                {
                    p6sUnholyStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                    ++p6sUnholyFinished;
                }
                break;
            case "DarkAshes":
                if (spell.ActionId == 30862u)
                {
                    p6sDarkAshesSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                    ++p6sDarkAshesFinished;
                }
                break;
            case "DarkSphere":
                if (spell.ActionId == 30864u)
                {
                    p6sDarkSphereSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                    ++p6sDarkSphereFinished;
                }
                break;
            case "Agonies":
                if (spell.ActionId is 30832u or 30833u or 30834u)
                    p6sAgoniesSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                else if (spell.ActionId is 30829u or 30830u or 31247u)
                    p6sAgoniesStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                break;
            case "PteraIxouSpreadStack":
                if (spell.ActionId == 30847u)
                    p6sPteraSSStacks.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                else if (spell.ActionId == 30848u)
                    p6sPteraSSSpreads.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                break;
            case "Exocleaver":
                if (spell.ActionId == 30826u)
                    p6sExoFirstDone = true;
                break;
            case "ChorosIxou":
                if (spell.ActionId is 30853u or 30854u)
                    p6sChorosFirstDone = true;
                else if (spell.ActionId is 31211u or 31212u)
                    p6sChorosSecondDone = true;
                break;
        }
        return true;
    }

    private void P6SEffect(uint action)
    {
        if (EwSavHas("Synergy") && action is 30856u or 30857u or 30858u)
            p6sSynergyDone = true;
        if (EwSavHas("Polyominoid") && action == 30823u)
            ++p6sPolyNumCasts;
        if (EwSavHas("Exocleaver") && action == 30827u)
            ++p6sExoNumCasts;
        if (EwSavHas("PathogenicCells") && action == 30821u)
            ++p6sPathoNumCasts;
        if (EwSavHas("Transmission") && action == 31214u)
            ++p6sTransNumCasts;
        if (EwSavHas("AetheronecrosisPredation"))
        {
            if (action == 30839u) ++p6sAetherNumCasts;
            else if (action == 30842u) ++p6sPredationNumCasts;
        }
        if (EwSavHas("PteraIxou") && action == 30845u)
            ++p6sPteraNumCasts;
    }

    private IEnumerable<BozjaAoe> P6SVisible(BozjaActor viewer, BozjaRule rule)
    {
        if (Primary == null) yield break;
        switch (rule.Component)
        {
            case "Polyominoid":
                for (var i = 0; i < 16; ++i)
                    if ((p6sPolyDangerCells & (1u << i)) != 0u)
                        yield return new(SbExMakeCast(rule, Primary, P6SPolyRect, P6SPolyIndexToPos(i), 0f, default), false);
                break;
            case "Exocleaver":
                if (p6sExoNumCasts == 0)
                {
                    var offset = p6sExoFirstDone ? 30f * MathConstants.DegToRad : 0f;
                    for (var i = 0; i < p6sExoDirs.Count; ++i)
                        yield return new(SbExMakeCast(rule, Primary, P6SExocleaverCone, Primary.Actor.Position, p6sExoDirs[i] + offset, default), false);
                }
                break;
            case "ChorosIxou":
                if (!p6sChorosSecondDone)
                {
                    var offset = p6sChorosFirstDone ? 90f * MathConstants.DegToRad : 0f;
                    for (var i = 0; i < p6sChorosDirs.Count; ++i)
                        yield return new(SbExMakeCast(rule, Primary, P6SChorosCone, Primary.Actor.Position, p6sChorosDirs[i] + offset, default), false);
                }
                break;
            case "Transmission":
                var vSlot = PartySlot(viewer.Actor.Id);
                foreach (var (slot, player, dir) in P6STransActiveAoes())
                    if (slot == vSlot || P6STransImminent(slot))
                        yield return new(SbExMakeCast(rule, player, P6STransCone, player.Actor.Position, dir, default), false, false);
                break;
            case "PteraIxou":
                var pSlot = PartySlot(viewer.Actor.Id);
                if (pSlot is >= 0 and < 8)
                {
                    var bit = 1UL << pSlot;
                    if ((p6sPteraVulnSnake & bit) != 0ul)
                        yield return new(SbExMakeCast(rule, Primary, P6SPteraCone, Center, 90f * MathConstants.DegToRad, default), false, false);
                    if ((p6sPteraVulnWing & bit) != 0ul)
                        yield return new(SbExMakeCast(rule, Primary, P6SPteraCone, Center, -90f * MathConstants.DegToRad, default), false, false);
                }
                break;
        }
    }

    private IEnumerable<BozjaHint> P6SHints(BozjaActor viewer, BozjaRule rule)
    {
        var slot = PartySlot(viewer.Actor.Id);
        switch (rule.Component)
        {
            case "Synergy":
                if (!p6sSynergyChelic)
                {
                    if (p6sSynergyTargets.Any(t => t != null && !ReferenceEquals(t, viewer)
                        && SbExInCircle(viewer.Actor.Position, SbExQuantized(t.Actor.Position), 5f)))
                        yield return new("GTFO from tanks!", true);
                    if (p6sSynergyTargets[0] is { } mt && Primary?.Actor.TargetId == mt.Actor.Id)
                    {
                        if (ReferenceEquals(viewer, mt))
                            yield return new("Shirk!", true);
                        else if (EwExTank(viewer))
                            yield return new("Taunt!", true);
                    }
                }
                else if (ReferenceEquals(p6sSynergyTargets[0], viewer))
                {
                    yield return new("Stack with other tanks or press invuln!", false);
                }
                else if (p6sSynergyTargets[0] is { } cMt && Primary != null)
                {
                    var off = cMt.Actor.Position - Primary.Actor.Position;
                    var dir = SbExAngleFromDirection(off.X, off.Z);
                    yield return new("GTFO from tank!", SbExConeCheck(viewer.Actor.Position, Primary.Actor.Position, 60f, dir, 30f * MathConstants.DegToRad));
                }
                break;
            case "UnholyDarkness":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p6sUnholyStacks, [])) yield return h;
                break;
            case "DarkAshes":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p6sDarkAshesSpreads)) yield return h;
                break;
            case "DarkSphere":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], p6sDarkSphereSpreads)) yield return h;
                break;
            case "Agonies":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p6sAgoniesStacks, p6sAgoniesSpreads)) yield return h;
                break;
            case "PteraIxouSpreadStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, p6sPteraSSStacks, p6sPteraSSSpreads)) yield return h;
                break;
            case "PathogenicCells":
                if (slot is >= 0 and < 8 && p6sPathoOrder[slot] != 0)
                    yield return new($"Order: {p6sPathoOrder[slot]}", false);
                break;
            case "Transmission":
                if (slot is >= 0 and < 8)
                {
                    var bit = 1UL << slot;
                    if ((p6sTransSnake & bit) != 0ul)
                        yield return new("Face away from raid", p6sTransClips[slot] != 0ul);
                    if ((p6sTransWing & bit) != 0ul)
                        yield return new("Face raid", p6sTransClips[slot] != 0ul);
                    if ((p6sTransClippedByOthers & bit) != 0ul && P6STransImminent(slot))
                        yield return new("Avoid transmission aoe!", true);
                }
                break;
            case "AetheronecrosisPredation":
                if (slot is >= 0 and < 8 && p6sAetherOrders[slot] > 0)
                {
                    var bit = 1UL << slot;
                    var side = (p6sAetherVulnSnake & bit) != 0ul ? "wing"
                        : (p6sAetherVulnWing & bit) != 0ul ? "snake" : "???";
                    yield return new($"Order: {p6sAetherOrders[slot]}, side: {side}", false);
                }
                break;
            case "PteraIxou":
                if (slot is >= 0 and < 8)
                {
                    var bit = 1UL << slot;
                    var danger = false;
                    if ((p6sPteraVulnSnake & bit) != 0ul)
                        danger |= SbExConeCheck(viewer.Actor.Position, Center, 30f, 90f * MathConstants.DegToRad, 90f * MathConstants.DegToRad);
                    if ((p6sPteraVulnWing & bit) != 0ul)
                        danger |= SbExConeCheck(viewer.Actor.Position, Center, 30f, -90f * MathConstants.DegToRad, 90f * MathConstants.DegToRad);
                    if (danger)
                        yield return new("GTFO from aoe!", true);
                }
                break;
        }
    }

    private IEnumerable<BozjaZone> P6SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Polyominoid":
                for (var i = 0; i < 16; ++i)
                    if ((p6sPolyDangerCells & (1u << i)) != 0u)
                        yield return new($"p6s/poly/{i}", rule.Component, default, P6SPolyRect, P6SPolyIndexToPos(i), 0f);
                break;
            case "Exocleaver":
                if (p6sExoNumCasts == 0 && Primary != null)
                {
                    var offset = p6sExoFirstDone ? 30f * MathConstants.DegToRad : 0f;
                    for (var i = 0; i < p6sExoDirs.Count; ++i)
                        yield return new($"p6s/exo/{i}", rule.Component, default, P6SExocleaverCone, Primary.Actor.Position, p6sExoDirs[i] + offset);
                }
                break;
            case "ChorosIxou":
                if (!p6sChorosSecondDone && Primary != null)
                {
                    var offset = p6sChorosFirstDone ? 90f * MathConstants.DegToRad : 0f;
                    for (var i = 0; i < p6sChorosDirs.Count; ++i)
                        yield return new($"p6s/choros/{i}", rule.Component, default, P6SChorosCone, Primary.Actor.Position, p6sChorosDirs[i] + offset);
                }
                break;
            case "UnholyDarkness":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p6sUnholyStacks, [])) yield return z;
                break;
            case "DarkAshes":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p6sDarkAshesSpreads)) yield return z;
                break;
            case "DarkSphere":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], p6sDarkSphereSpreads)) yield return z;
                break;
            case "Agonies":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p6sAgoniesStacks, p6sAgoniesSpreads)) yield return z;
                break;
            case "PteraIxouSpreadStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, p6sPteraSSStacks, p6sPteraSSSpreads)) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> P6SDamage(BozjaRule rule) => rule.Component switch
    {
        "Agonies" => EwExUniformStackSpreadDamage(p6sAgoniesStacks, p6sAgoniesSpreads),
        _ => [],
    };

    private IEnumerable<(BozjaCast Cast, bool Safe, bool DangerColor)> P6SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Synergy":
                if (!p6sSynergyChelic)
                {
                    foreach (var t in p6sSynergyTargets)
                        if (t != null)
                            yield return (SbExMakeCast(rule, t, P6SSynergyNormalShape, SbExQuantized(t.Actor.Position), 0f, default), false, false);
                }
                else if (p6sSynergyTargets[0] is { } cMt && Primary != null)
                {
                    var off = cMt.Actor.Position - Primary.Actor.Position;
                    var dir = SbExAngleFromDirection(off.X, off.Z);
                    yield return (SbExMakeCast(rule, Primary, P6SSynergyChelicCone, Primary.Actor.Position, dir, default), false, false);
                }
                break;
            case "UnholyDarkness":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p6sUnholyStacks, []))
                    yield return (c, safe, false);
                break;
            case "DarkAshes":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], p6sDarkAshesSpreads))
                    yield return (c, safe, false);
                break;
            case "DarkSphere":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, [], p6sDarkSphereSpreads))
                    yield return (c, safe, false);
                break;
            case "Agonies":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p6sAgoniesStacks, p6sAgoniesSpreads))
                    yield return (c, safe, false);
                break;
            case "PteraIxouSpreadStack":
                foreach (var (c, safe) in EwExUniformStackSpreadOutlines(viewer, rule, p6sPteraSSStacks, p6sPteraSSSpreads))
                    yield return (c, safe, false);
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> P6SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Synergy":
                foreach (var t in p6sSynergyTargets)
                    if (t != null && !ReferenceEquals(t, viewer))
                        yield return (t, true, null);
                break;
            case "UnholyDarkness":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p6sUnholyStacks, [])) yield return p;
                break;
            case "DarkAshes":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], p6sDarkAshesSpreads)) yield return p;
                break;
            case "DarkSphere":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], p6sDarkSphereSpreads)) yield return p;
                break;
            case "Agonies":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p6sAgoniesStacks, p6sAgoniesSpreads)) yield return p;
                break;
            case "PteraIxouSpreadStack":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, p6sPteraSSStacks, p6sPteraSSSpreads)) yield return p;
                break;
            case "Transmission":
                var vSlot = PartySlot(viewer.Actor.Id);
                if (vSlot is >= 0 and < 8)
                {
                    var pcBit = 1UL << vSlot;
                    foreach (var (pSlot, player) in SbExLivingParty(true))
                    {
                        if (pSlot == vSlot || pSlot is < 0 or >= 8) continue;
                        var pBit = 1UL << pSlot;
                        if ((p6sTransClips[pSlot] & pcBit) != 0ul)
                            yield return (player, true, null);
                        else if ((p6sTransClippedByOthers & pBit) != 0ul)
                            yield return (player, false, null);
                    }
                }
                break;
        }
    }
}
