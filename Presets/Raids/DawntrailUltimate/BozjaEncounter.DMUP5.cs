using System.Numerics;
using MasterPlayer.Mechanics.Shared;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private enum DmuP5Element { None, Ice, Fire, Thunder, NoElement }

    private readonly record struct DmuP5BaitStackEntry(
        BozjaActor Source,
        BozjaActor Target,
        GeometryTemplate Shape,
        float Radius,
        DateTime Activation,
        ulong ForbiddenMask);

    // P5 state
    private bool dmuP5FellForcesSetup;
    private readonly List<DmuP5BaitStackEntry> dmuP5FellForcesStacks = [];

    private readonly List<BozjaCast> dmuP5FloodHints = [];
    private readonly List<BozjaCast> dmuP5FloodAoes = [];
    private int dmuP5FloodHintsDisplayed;
    private readonly List<Vector3> dmuP5FloodSafeWaymarks = [];
    private bool? dmuP5FloodClockwise;
    private bool dmuP5FloodFirstResolved;
    private bool dmuP5FloodSecondResolved;
    private Vector3 dmuP5FloodDir;
    private int dmuP5FloodWaveResolved;

    private readonly List<EwExStackEntry> dmuP5FloodStacks = [];

    private bool dmuP5MaddeningActive;
    private readonly DateTime[] dmuP5MagicVuln = new DateTime[64];
    private bool dmuP5MaddeningSecondWave;

    private readonly List<(ulong ActorId, float Radius, DateTime ExpireAt)> dmuP5DiffusionBaits = [];

    private readonly List<(BozjaActor Actor, DmuP5Element Element)> dmuP5CelestriadAll = [];
    private readonly DmuP5Element[] dmuP5CelestriadOrder = [DmuP5Element.None, DmuP5Element.None, DmuP5Element.None];
    private readonly DmuP5Element[] dmuP5CelestriadDebuffs = Enumerable.Repeat(DmuP5Element.None, 8).ToArray();
    private readonly List<(ulong ActorId, DtSavTower Tower)> dmuP5CelestriadTowers = [];

    private readonly List<BozjaCast> dmuP5CatastrophicAoes = [];

    private readonly List<(Vector3 Next, Vector3 Advance, DateTime NextExplosion, float Rotation, int ExplosionsLeft)> dmuP5ExaLines = [];

    private readonly List<EwExSpreadEntry> dmuP5EntropySpreads = [];
    private readonly List<(ulong ActorId, BozjaCast Cast, bool Danger)> dmuP5ForsakenGround = [];
    private readonly List<EwExStackEntry> dmuP5ForsakenStacks = [];

    private void ClearDmuP5State()
    {
        DmuP5FellForcesActive = false;
        DmuP5FellForcesExpected = 9;
        DmuP5FellForcesCasts = 0;
        DmuP5ChaoticFloodStackCasts = 0;
        DmuP5ChaoticFloodCasts = 0;
        DmuP5MaddeningCasts = 0;
        DmuP5ChaoticFlareTbActive = false;
        DmuP5DiffusionCasts = 0;
        DmuP5CelestriadCasts = 0;
        DmuP5CatastrophicCasts = 0;
        DmuP5StrayApocCasts = 0;
        DmuP5StrayEntropyActive = false;

        dmuP5FellForcesSetup = false;
        dmuP5FellForcesStacks.Clear();
        dmuP5FloodHints.Clear();
        dmuP5FloodAoes.Clear();
        dmuP5FloodHintsDisplayed = 0;
        dmuP5FloodSafeWaymarks.Clear();
        dmuP5FloodClockwise = null;
        dmuP5FloodFirstResolved = false;
        dmuP5FloodSecondResolved = false;
        dmuP5FloodDir = default;
        dmuP5FloodWaveResolved = 0;
        dmuP5FloodStacks.Clear();
        dmuP5MaddeningActive = false;
        Array.Clear(dmuP5MagicVuln);
        dmuP5MaddeningSecondWave = false;
        dmuP5DiffusionBaits.Clear();
        dmuP5CelestriadAll.Clear();
        Array.Fill(dmuP5CelestriadOrder, DmuP5Element.None);
        Array.Fill(dmuP5CelestriadDebuffs, DmuP5Element.None);
        dmuP5CelestriadTowers.Clear();
        dmuP5CatastrophicAoes.Clear();
        dmuP5ExaLines.Clear();
        dmuP5EntropySpreads.Clear();
        dmuP5ForsakenGround.Clear();
        dmuP5ForsakenStacks.Clear();
    }

    private bool ClearDmuP5Component(string name)
    {
        switch (name)
        {
            case "UltimaRepeater" or "ChaoticFlareTB" or "P5ForsakenRaidWide" or "P5ForsakenBait":
                if (name == "ChaoticFlareTB") DmuP5ChaoticFlareTbActive = false;
                return true;
            case "FellForces":
                DmuP5FellForcesActive = false;
                dmuP5FellForcesSetup = false;
                DmuP5FellForcesCasts = 0;
                dmuP5FellForcesStacks.Clear();
                return true;
            case "ChaoticFlood":
                dmuP5FloodHints.Clear();
                dmuP5FloodAoes.Clear();
                dmuP5FloodHintsDisplayed = 0;
                dmuP5FloodSafeWaymarks.Clear();
                dmuP5FloodClockwise = null;
                dmuP5FloodFirstResolved = false;
                dmuP5FloodSecondResolved = false;
                dmuP5FloodDir = default;
                dmuP5FloodWaveResolved = 0;
                DmuP5ChaoticFloodCasts = 0;
                return true;
            case "ChaoticFloodStack":
                dmuP5FloodStacks.Clear();
                DmuP5ChaoticFloodStackCasts = 0;
                return true;
            case "MaddeningOrchestra":
                dmuP5MaddeningActive = false;
                dmuP5MaddeningSecondWave = false;
                DmuP5MaddeningCasts = 0;
                return true;
            case "ChaoticHolyFlareDiffusion":
                dmuP5DiffusionBaits.Clear();
                DmuP5DiffusionCasts = 0;
                return true;
            case "Celestriad":
                dmuP5CelestriadAll.Clear();
                Array.Fill(dmuP5CelestriadOrder, DmuP5Element.None);
                Array.Fill(dmuP5CelestriadDebuffs, DmuP5Element.None);
                dmuP5CelestriadTowers.Clear();
                DmuP5CelestriadCasts = 0;
                return true;
            case "CatastrophicChoice":
                dmuP5CatastrophicAoes.Clear();
                DmuP5CatastrophicCasts = 0;
                return true;
            case "StrayApocalypse":
                dmuP5ExaLines.Clear();
                DmuP5StrayApocCasts = 0;
                return true;
            case "StrayEntropy":
                dmuP5EntropySpreads.Clear();
                DmuP5StrayEntropyActive = false;
                return true;
            case "P5ForsakenGround":
                dmuP5ForsakenGround.Clear();
                return true;
            case "P5ForsakenStack":
                dmuP5ForsakenStacks.Clear();
                return true;
            default:
                return false;
        }
    }

    private void UpdateDmuP5()
    {
        if (SbUltHas("FellForces") && DmuP5FellForcesActive && !dmuP5FellForcesSetup && DmuKefkaP5() is { } kefka)
        {
            ulong tanks = 0, healers = 0, dds = 0;
            foreach (var (s, p) in SbExLivingParty(true))
            {
                if (s is < 0 or >= 64) continue;
                if (AlthykTank(p)) tanks |= 1UL << s;
                else if (EwExHealer(p)) healers |= 1UL << s;
                else dds |= 1UL << s;
            }
            bool addT = false, addH = false, addD = false;
            foreach (var (_, p) in SbExLivingParty(false))
            {
                if (AlthykTank(p) && !addT) { dmuP5FellForcesStacks.Add(new(p, kefka, DmuCatalog.Circle3, 3f, default, ~tanks)); addT = true; }
                else if (EwExHealer(p) && !addH) { dmuP5FellForcesStacks.Add(new(p, kefka, DmuCatalog.Circle5, 5f, default, ~healers)); addH = true; }
                else if (FruIsDD(p) && !addD) { dmuP5FellForcesStacks.Add(new(p, kefka, DmuCatalog.Circle5, 5f, default, ~dds)); addD = true; }
            }
            dmuP5FellForcesSetup = true;
        }

        if (SbUltHas("ChaoticFlood"))
        {
            if (!dmuP5FloodFirstResolved && dmuP5FloodAoes.Count >= 2)
            {
                Vector3[] waymarks = [new(100f, 0f, 88f), new(112f, 0f, 100f), new(100f, 0f, 112f), new(88f, 0f, 100f)];
                foreach (var wm in waymarks)
                    if (!dmuP5FloodAoes.Take(2).Any(a => a.Shape.Resolve(a.Origin, a.Rotation, null).Contains(wm)))
                        dmuP5FloodSafeWaymarks.Add(wm);
                dmuP5FloodFirstResolved = true;
            }
            if (dmuP5FloodFirstResolved && !dmuP5FloodSecondResolved && dmuP5FloodAoes.Count >= 4)
            {
                var wave2 = dmuP5FloodAoes.Skip(2).Take(2).ToArray();
                foreach (var wm in dmuP5FloodSafeWaymarks)
                    if (!wave2.Any(a => a.Shape.Resolve(a.Origin, a.Rotation, null).Contains(wm)))
                    {
                        var other = dmuP5FloodSafeWaymarks.FirstOrDefault(p => p != wm) - Center;
                        var cur = wm - Center;
                        dmuP5FloodClockwise = other.X * cur.Z - other.Z * cur.X > 0f;
                        var len = MathF.Sqrt(cur.X * cur.X + cur.Z * cur.Z);
                        dmuP5FloodDir = len > 0.0001f ? cur / len : default;
                        break;
                    }
                dmuP5FloodSecondResolved = true;
            }
        }

        if (SbUltHas("Celestriad") && !dmuP5CelestriadOrder.Contains(DmuP5Element.None) && dmuP5CelestriadTowers.Count > 0)
        {
            var elems = new DmuP5Element[dmuP5CelestriadTowers.Count];
            for (var i = 0; i < dmuP5CelestriadTowers.Count; ++i)
                elems[i] = dmuP5CelestriadAll.FirstOrDefault(x => x.Actor.Actor.Id == dmuP5CelestriadTowers[i].ActorId).Element;
            var dupe = DmuP5Element.None;
            for (var i = 0; i < elems.Length && dupe == DmuP5Element.None; ++i)
                for (var k = i + 1; k < elems.Length; ++k)
                    if (elems[i] == elems[k]) { dupe = elems[i]; break; }
            var dupeIdx = Array.LastIndexOf(elems, dupe);
            var set = DmuP5CelestriadCasts / 4;
            for (var i = 0; i < dmuP5CelestriadTowers.Count; ++i)
            {
                ulong forbidden = 0;
                for (var k = 0; k < 8; ++k)
                {
                    var d = dmuP5CelestriadDebuffs[k];
                    if (i == dupeIdx)
                    {
                        if (d != DmuP5Element.NoElement) forbidden |= 1UL << k;
                    }
                    else if (d == DmuP5Element.NoElement)
                    {
                        forbidden |= 1UL << k;
                    }
                    else
                    {
                        var idx = Array.IndexOf(dmuP5CelestriadOrder, d);
                        var tgtElem = dmuP5CelestriadOrder[(idx + set + 1) % 3];
                        if (tgtElem != elems[i]) forbidden |= 1UL << k;
                    }
                }
                dmuP5CelestriadTowers[i] = (dmuP5CelestriadTowers[i].ActorId, dmuP5CelestriadTowers[i].Tower with { ForbiddenMask = forbidden });
            }
        }
    }

    private float DmuP5NorthCwAngle(Vector3 pos)
    {
        var ang = MathF.Atan2(pos.X - Center.X, pos.Z - Center.Z) * MathConstants.RadToDeg;
        return MathF.Abs(MathF.Abs(ang) - 180f) <= 0.6f ? 180f : ang;
    }

    private void ObserveDmuP5ActorCreated(BozjaActor actor)
    {
        if (!SbUltHas("Celestriad")) return;
        var el = actor.Actor.Oid switch
        {
            0x1EC03Fu => DmuP5Element.Ice,
            0x1EC03Eu => DmuP5Element.Fire,
            0x1EC040u => DmuP5Element.Thunder,
            _ => DmuP5Element.None,
        };
        if (el == DmuP5Element.None) return;
        dmuP5CelestriadAll.Add((actor, el));
        if (dmuP5CelestriadAll.Count == 9)
        {
            dmuP5CelestriadAll.Sort((a, b) => DmuP5NorthCwAngle(b.Actor.Actor.Position).CompareTo(DmuP5NorthCwAngle(a.Actor.Actor.Position)));
            dmuP5CelestriadOrder[0] = dmuP5CelestriadAll[0].Element;
            dmuP5CelestriadOrder[1] = dmuP5CelestriadAll[3].Element;
            dmuP5CelestriadOrder[2] = dmuP5CelestriadAll[6].Element;
        }
    }

    private void ObserveDmuP5EAnim(ulong source, uint state)
    {
        if (!SbUltHas("Celestriad") || Actors.GetValueOrDefault(source) is not { } actor) return;
        if (actor.Actor.Oid is not (0x1EC03Eu or 0x1EC03Fu or 0x1EC040u)) return;
        if (state == 1048608u)
        {
            dmuP5CelestriadTowers.Add((actor.Actor.Id, new(actor.Actor.Position, 3f, 2, 2, 0UL, default)));
            if (dmuP5CelestriadTowers.Count >= 4)
                dmuP5CelestriadTowers.Sort((a, b) => DmuP5NorthCwAngle(b.Tower.Position).CompareTo(DmuP5NorthCwAngle(a.Tower.Position)));
        }
        else if (state == 65600u)
        {
            ++DmuP5CelestriadCasts;
            dmuP5CelestriadTowers.RemoveAll(t => t.ActorId == actor.Actor.Id);
        }
    }

    private void ObserveDmuP5Status(BozjaActor actor, ReplayStatus status, bool gain)
    {
        var slot = SbExSlot(actor);
        if (SbUltHas("MaddeningOrchestra") && gain && status.Id == 2941u && slot is >= 0 and < 64)
            dmuP5MagicVuln[slot] = status.ExpiresAt;

        if (SbUltHas("ChaoticHolyFlareDiffusion") && gain)
        {
            if (status.Id == 5351u) dmuP5DiffusionBaits.Add((actor.Actor.Id, 6f, status.ExpiresAt));
            else if (status.Id == 5350u) dmuP5DiffusionBaits.Add((actor.Actor.Id, 25f, status.ExpiresAt));
        }

        if (SbUltHas("Celestriad") && gain && slot is >= 0 and < 8 && dmuP5CelestriadDebuffs[slot] == DmuP5Element.None)
        {
            if (status.Id == 2903u) dmuP5CelestriadDebuffs[slot] = DmuP5Element.Ice;
            else if (status.Id == 2902u) dmuP5CelestriadDebuffs[slot] = DmuP5Element.Fire;
            else if (status.Id == 2998u) dmuP5CelestriadDebuffs[slot] = DmuP5Element.Thunder;
            if (dmuP5CelestriadDebuffs.Count(d => d != DmuP5Element.None) == 6)
                for (var i = 0; i < 8; ++i)
                    if (dmuP5CelestriadDebuffs[i] == DmuP5Element.None)
                        dmuP5CelestriadDebuffs[i] = DmuP5Element.NoElement;
        }
    }

    private void ObserveDmuP5Icon(ulong target, uint icon)
    {
        if (SbUltHas("P5ForsakenStack") && icon == 161u && Actors.GetValueOrDefault(target) is { } tgt)
            dmuP5ForsakenStacks.Add(new(tgt, 5f, Now.AddSeconds(6.0d), 2, 8, 0UL));
    }

    private bool StartDmuP5(BozjaActor actor, BozjaRule rule)
    {
        if (actor.Cast is not { } spell) return false;
        switch (rule.Component)
        {
            case "UltimaRepeater" when spell.ActionId == 47936u:
            case "P5ForsakenRaidWide" when spell.ActionId == 47925u:
                Casts.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle1, spell.Location, 0f, SbUltCastFinish(actor)));
                return true;
            case "ChaoticFlood" when spell.ActionId == 49539u:
                dmuP5FloodAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Rect20x10Centered, actor.Actor.Position, actor.Actor.Rotation, default));
                dmuP5FloodHints.Add(EwExMakeCast(rule, actor, DmuCatalog.Rect20x10Centered, actor.Actor.Position, actor.Actor.Rotation, default));
                return true;
            case "ChaoticFloodStack" when spell.ActionId == 49471u:
                if (Actors.GetValueOrDefault(actor.Actor.TargetId) is { } st)
                    dmuP5FloodStacks.Add(new(st, 6f, default, 8, 8, 0UL));
                return true;
            case "MaddeningOrchestra" when spell.ActionId == 47952u:
                dmuP5MaddeningActive = true;
                return true;
            case "CatastrophicChoice":
                if (spell.ActionId == 49742u) dmuP5CatastrophicAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Circle10, spell.Location, 0f, default));
                else if (spell.ActionId == 49743u) dmuP5CatastrophicAoes.Add(EwExMakeCast(rule, actor, DmuCatalog.Donut10_40, spell.Location, 0f, default));
                return true;
            case "StrayApocalypse" when spell.ActionId == 47932u:
            {
                var rot = spell.Rotation ?? actor.Actor.Rotation;
                var (sin, cos) = MathF.SinCos(rot);
                dmuP5ExaLines.Add((spell.Location, new Vector3(sin, 0f, cos) * 7.071f, SbUltCastFinish(actor), rot, 7));
                return true;
            }
            case "StrayEntropy" when spell.ActionId == 47934u:
                foreach (var (_, p) in SbExLivingParty(false))
                    dmuP5EntropySpreads.Add(new(p, 5f, default));
                DmuP5StrayEntropyActive = dmuP5EntropySpreads.Count > 0;
                return true;
            case "P5ForsakenGround" when spell.ActionId == 47927u:
                dmuP5ForsakenGround.Add((actor.Actor.Id, EwExMakeCast(rule, actor, DmuCatalog.Circle8, spell.Location, 0f, default), false));
                return true;
            default:
                return false;
        }
    }

    private bool FinishDmuP5(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        if (rule.Component is "UltimaRepeater" or "P5ForsakenRaidWide" && spell.ActionId is 47936u or 47925u)
        {
            Casts.RemoveAll(c => c.Rule == rule && ReferenceEquals(c.Source, actor));
            return true;
        }
        return false;
    }

    private void ObserveDmuP5Effect(BozjaActor caster, uint action, Vector3 position)
    {
        switch (action)
        {
            case 50771u or 50772u or 50773u when SbUltHas("FellForces"):
                if (++DmuP5FellForcesCasts == DmuP5FellForcesExpected) dmuP5FellForcesStacks.Clear();
                break;
            case 49539u when SbUltHas("ChaoticFlood"):
                ++dmuP5FloodHintsDisplayed;
                if (dmuP5FloodHints.Count > 0) dmuP5FloodHints.RemoveAt(0);
                break;
            case 49769u when SbUltHas("ChaoticFlood"):
                if (++dmuP5FloodWaveResolved == 2)
                {
                    dmuP5FloodWaveResolved = 0;
                    if (dmuP5FloodClockwise is { } cw)
                        dmuP5FloodDir = cw ? new(-dmuP5FloodDir.Z, 0f, dmuP5FloodDir.X) : new(dmuP5FloodDir.Z, 0f, -dmuP5FloodDir.X);
                }
                ++DmuP5ChaoticFloodCasts;
                if (dmuP5FloodAoes.Count > 0) dmuP5FloodAoes.RemoveAt(0);
                break;
            case 47951u when SbUltHas("ChaoticFloodStack"):
                if (++DmuP5ChaoticFloodStackCasts == 4) dmuP5FloodStacks.Clear();
                break;
            case 47956u or 47954u when SbUltHas("MaddeningOrchestra"):
                if (++DmuP5MaddeningCasts >= 5) dmuP5MaddeningSecondWave = true;
                break;
            case 47955u when SbUltHas("ChaoticFlareTB"):
                DmuP5ChaoticFlareTbActive = false;
                break;
            case 47957u or 47958u when SbUltHas("ChaoticHolyFlareDiffusion"):
                if (++DmuP5DiffusionCasts == 2) dmuP5DiffusionBaits.Clear();
                break;
            case 47946u or 47947u when SbUltHas("CatastrophicChoice"):
                ++DmuP5CatastrophicCasts;
                if (dmuP5CatastrophicAoes.Count > 0) dmuP5CatastrophicAoes.RemoveAt(0);
                break;
            case 47932u or 47933u when SbUltHas("StrayApocalypse"):
                ++DmuP5StrayApocCasts;
                for (var i = 0; i < dmuP5ExaLines.Count; ++i)
                {
                    var line = dmuP5ExaLines[i];
                    if (DistanceSquared(line.Next, position) <= 1f)
                    {
                        var left = line.ExplosionsLeft - 1;
                        if (left <= 0) dmuP5ExaLines.RemoveAt(i);
                        else dmuP5ExaLines[i] = (position + line.Advance, line.Advance, Now.AddSeconds(0.5d), line.Rotation, left);
                        break;
                    }
                }
                break;
            case 47935u when SbUltHas("StrayEntropy"):
                dmuP5EntropySpreads.Clear();
                DmuP5StrayEntropyActive = false;
                break;
            case 47927u when SbUltHas("P5ForsakenGround"):
            {
                var idx = dmuP5ForsakenGround.FindIndex(g => g.ActorId == caster.Actor.Id && !g.Danger);
                if (idx >= 0) dmuP5ForsakenGround[idx] = dmuP5ForsakenGround[idx] with { Danger = true };
                break;
            }
            case 47929u when SbUltHas("P5ForsakenStack"):
                dmuP5ForsakenStacks.Clear();
                break;
        }
    }

    private (List<EwExBait> Baits, ulong ForbiddenMask) DmuP5MaddeningBaits()
    {
        var list = new List<EwExBait>(8);
        if (!dmuP5MaddeningActive || DmuKefkaP5() is not { } boss) return (list, 0UL);
        var sorted = SbExLivingParty(false).OrderBy(x => DistanceSquared(x.Actor.Actor.Position, boss.Actor.Position)).ToList();
        if (!dmuP5MaddeningSecondWave)
        {
            foreach (var (_, p) in sorted) list.Add(new(boss, p, DmuCatalog.Circle5, default));
            return (list, 0UL);
        }
        ulong forbidden = 0;
        foreach (var (s, p) in SbExLivingParty(true))
            if (s is >= 0 and < 64 && (dmuP5MagicVuln[s] > Now || AlthykTank(p)))
                forbidden |= 1UL << s;
        foreach (var (_, p) in sorted.Take(3)) list.Add(new(boss, p, DmuCatalog.Circle5, default, forbidden));
        return (list, forbidden);
    }

    private List<DmuP5BaitStackEntry> DmuP5ChaoticFlareStacks()
    {
        var list = new List<DmuP5BaitStackEntry>(1);
        if (!DmuP5ChaoticFlareTbActive || DmuKefkaP5() is not { } kefka) return list;
        ulong tanks = 0;
        BozjaActor? firstTank = null;
        foreach (var (s, p) in SbExLivingParty(true))
            if (s is >= 0 and < 64 && AlthykTank(p))
            {
                tanks |= 1UL << s;
                firstTank ??= p;
            }
        if (firstTank != null) list.Add(new(firstTank, kefka, DmuCatalog.Circle5, 5f, default, ~tanks));
        return list;
    }

    private IEnumerable<BozjaAoe> DmuP5BaitStackVisible(BozjaActor viewer, BozjaRule rule, IReadOnlyList<DmuP5BaitStackEntry> baits)
    {
        var slot = SbExSlot(viewer);
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0) yield break;
        var isBaitTarget = active.Any(b => ReferenceEquals(b.Target, viewer));
        foreach (var b in active)
        {
            var forbidden = slot >= 0 && (b.ForbiddenMask & (1UL << slot)) != 0;
            var safe = !forbidden && ((isBaitTarget && ReferenceEquals(b.Target, viewer)) || (!isBaitTarget && !ReferenceEquals(b.Target, viewer)));
            var rot = SbExAngleFromDirection(b.Target.Actor.Position.X - b.Source.Actor.Position.X, b.Target.Actor.Position.Z - b.Source.Actor.Position.Z);
            yield return new(EwExMakeCast(rule, b.Source, b.Shape, b.Source.Actor.Position, rot, b.Activation), false, SafeColor: safe);
        }
    }

    private IEnumerable<BozjaHint> DmuP5BaitStackHints(BozjaActor viewer, IReadOnlyList<DmuP5BaitStackEntry> baits)
    {
        var slot = SbExSlot(viewer);
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0) yield break;
        var isBaitTarget = false;
        var isInBaitShape = false;
        var isInWrongBait = false;
        var allForbidden = true;
        foreach (var b in active)
        {
            var forbidden = slot >= 0 && (b.ForbiddenMask & (1UL << slot)) != 0;
            if (!forbidden) allForbidden = false;
            if (ReferenceEquals(b.Target, viewer)) { isBaitTarget = true; continue; }
            if (SbExInCircle(viewer.Actor.Position, b.Source.Actor.Position, b.Radius))
            {
                isInBaitShape = true;
                if (forbidden) isInWrongBait = true;
            }
        }
        if (isInWrongBait || allForbidden)
        {
            yield return new("GTFO from stack!", isInWrongBait);
            yield break;
        }
        if (!isBaitTarget && !isInBaitShape)
            yield return new("Stack!", true);
        else
            yield return new("Stack!", false);
    }

    private IEnumerable<BozjaZone> DmuP5BaitStackNavigation(BozjaActor viewer, BozjaRule rule, IReadOnlyList<DmuP5BaitStackEntry> baits)
    {
        var slot = SbExSlot(viewer);
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0) yield break;
        var isBaitTarget = active.Any(b => ReferenceEquals(b.Target, viewer));
        var forbiddenInverted = new List<ISbExDistanceTemplate>();
        for (var i = 0; i < active.Length; ++i)
        {
            var b = active[i];
            if (!ReferenceEquals(b.Target, viewer) && !isBaitTarget)
            {
                var forbidden = slot >= 0 && (b.ForbiddenMask & (1UL << slot)) != 0;
                var origin = b.Source.Actor.Position with { Y = 0f };
                if (!forbidden)
                    forbiddenInverted.Add(new SbExInvertedCircleSdfTemplate(origin, b.Radius));
                else
                    yield return new($"dmu/p5/{rule.Component}/avoid/{i}", rule.Component, b.Activation, b.Shape, origin, 0f);
            }
        }
        if (forbiddenInverted.Count == 1)
            yield return new($"dmu/p5/{rule.Component}/join", rule.Component, active[0].Activation, (GeometryTemplate)forbiddenInverted[0], active[0].Source.Actor.Position with { Y = 0f }, 0f);
        else if (forbiddenInverted.Count > 1)
            yield return new($"dmu/p5/{rule.Component}/join", rule.Component, active[0].Activation, new EwExOutsideOfUnionSdfTemplate([.. forbiddenInverted]), active[0].Source.Actor.Position with { Y = 0f }, 0f);
    }

    private IEnumerable<BozjaDamage> DmuP5BaitStackDamage(IReadOnlyList<DmuP5BaitStackEntry> baits)
    {
        var active = baits.Where(b => !b.Source.Actor.Dead).ToArray();
        if (active.Length == 0) yield break;
        ulong mask = 0;
        const ulong full = 0xFFFFFFFFFFFFFFFFUL;
        var firstAct = DateTime.MaxValue;
        foreach (var b in active)
        {
            mask |= full & ~b.ForbiddenMask;
            if (b.Activation < firstAct) firstAct = b.Activation;
        }
        if (mask != 0) yield return new(mask, firstAct, "Shared");
    }

    private List<EwExBait> DmuP5DiffusionBaits()
    {
        var list = new List<EwExBait>(dmuP5DiffusionBaits.Count);
        foreach (var (id, rad, exp) in dmuP5DiffusionBaits)
            if (Actors.GetValueOrDefault(id) is { } p)
                list.Add(new(p, p, rad > 10f ? DmuCatalog.Circle25 : DmuCatalog.Circle6, exp));
        return list;
    }

    private IEnumerable<BozjaAoe> DmuP5Visible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "FellForces":
                foreach (var a in DmuP5BaitStackVisible(viewer, rule, dmuP5FellForcesStacks)) yield return a;
                break;
            case "ChaoticFlareTB":
                foreach (var a in DmuP5BaitStackVisible(viewer, rule, DmuP5ChaoticFlareStacks())) yield return a;
                break;
            case "ChaoticFlood":
                if (dmuP5FloodHintsDisplayed < 8)
                    foreach (var h in dmuP5FloodHints.Take(2)) yield return new(h, true);
                else
                    foreach (var a in dmuP5FloodAoes.Take(4)) yield return new(a, false);
                break;
            case "Celestriad":
                foreach (var aoe in DtSavTowerVisible(viewer, rule, dmuP5CelestriadTowers.Select(t => t.Tower).ToArray()))
                    yield return aoe;
                break;
            case "MaddeningOrchestra":
                foreach (var a in EwExBaitVisible(viewer, rule, DmuP5MaddeningBaits().Baits, true)) yield return a;
                break;
            case "CatastrophicChoice":
                foreach (var a in dmuP5CatastrophicAoes) yield return new(a, false);
                break;
            case "StrayApocalypse":
                foreach (var line in dmuP5ExaLines.Take(4))
                {
                    var pos = line.Next;
                    var time = line.NextExplosion;
                    for (var k = 0; k < line.ExplosionsLeft; ++k)
                    {
                        yield return new(EwExMakeCast(rule, viewer, DmuCatalog.Circle6, pos, line.Rotation, time), k == 0, FutureColor: k > 0);
                        pos += line.Advance;
                        time = time.AddSeconds(0.5d);
                    }
                }
                break;
            case "P5ForsakenGround":
                foreach (var (_, cast, danger) in dmuP5ForsakenGround) yield return new(cast, danger);
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe, bool ObjectColor)> DmuP5ForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ChaoticFlood" when dmuP5FloodSecondResolved && dmuP5FloodClockwise != null && DmuP5ChaoticFloodCasts < 8:
                yield return (EwExMakeCast(rule, viewer, DmuCatalog.Circle1, Center + dmuP5FloodDir * 2f, 0f, default), true, false);
                if (DmuP5ChaoticFloodCasts <= 4)
                {
                    var nextDir = dmuP5FloodClockwise.Value ? new Vector3(-dmuP5FloodDir.Z, 0f, dmuP5FloodDir.X) : new Vector3(dmuP5FloodDir.Z, 0f, -dmuP5FloodDir.X);
                    yield return (EwExMakeCast(rule, viewer, DmuCatalog.Circle1, Center + nextDir * 2f, 0f, default), false, false);
                }
                break;
            case "ChaoticFloodStack":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dmuP5FloodStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
            case "MaddeningOrchestra":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP5MaddeningBaits().Baits, true)) yield return (o.Cast, o.Safe, false);
                break;
            case "ChaoticHolyFlareDiffusion":
                foreach (var o in EwExBaitOutlines(viewer, rule, DmuP5DiffusionBaits(), true, onlyShowOutlines: true)) yield return (o.Cast, o.Safe, false);
                break;
            case "Celestriad":
                foreach (var (cast, safe) in DtSavTowerOutlines(viewer, rule, dmuP5CelestriadTowers.Select(t => t.Tower).ToArray()))
                    yield return (cast, safe, true);
                break;
            case "StrayEntropy":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], dmuP5EntropySpreads)) yield return (o.Cast, o.Safe, false);
                break;
            case "P5ForsakenStack":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, dmuP5ForsakenStacks, [])) yield return (o.Cast, o.Safe, false);
                break;
        }
    }

    private IEnumerable<BozjaHint> DmuP5Hints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "FellForces":
                foreach (var h in DmuP5BaitStackHints(viewer, dmuP5FellForcesStacks)) yield return h;
                break;
            case "ChaoticFloodStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dmuP5FloodStacks, [])) yield return h;
                break;
            case "MaddeningOrchestra":
            {
                var (baits, forbidden) = DmuP5MaddeningBaits();
                foreach (var h in EwExBaitHints(viewer, baits, true, forbidden)) yield return h;
                var slot = SbExSlot(viewer);
                if (dmuP5MaddeningSecondWave && slot is >= 0 and < 64 && (forbidden & (1UL << slot)) == 0)
                    yield return new("Bait!", !baits.Any(b => ReferenceEquals(b.Target, viewer)));
                break;
            }
            case "ChaoticFlareTB":
                foreach (var h in DmuP5BaitStackHints(viewer, DmuP5ChaoticFlareStacks())) yield return h;
                break;
            case "ChaoticHolyFlareDiffusion":
                foreach (var h in EwExBaitHints(viewer, DmuP5DiffusionBaits(), true, 0)) yield return h;
                break;
            case "Celestriad":
                foreach (var h in DtSavTowerHints(viewer, dmuP5CelestriadTowers.Select(t => t.Tower).ToArray())) yield return h;
                break;
            case "StrayEntropy":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], dmuP5EntropySpreads)) yield return h;
                break;
            case "P5ForsakenStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, dmuP5ForsakenStacks, [])) yield return h;
                break;
        }
    }

    private IEnumerable<string> DmuP5GlobalHints(BozjaRule rule)
    {
        if (rule.Component is "UltimaRepeater" or "P5ForsakenRaidWide" && Casts.Any(c => c.Rule == rule))
            yield return "Raidwide";
    }

    private IEnumerable<BozjaZone> DmuP5Navigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "FellForces":
                foreach (var z in DmuP5BaitStackNavigation(viewer, rule, dmuP5FellForcesStacks)) yield return z;
                break;
            case "ChaoticFlood":
            case "CatastrophicChoice":
            case "StrayApocalypse":
            case "P5ForsakenGround":
                foreach (var aoe in DmuP5Visible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"dmu/p5/{rule.Component}/{aoe.Cast.Generation}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            case "ChaoticFloodStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dmuP5FloodStacks, [])) yield return z;
                break;
            case "MaddeningOrchestra":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP5MaddeningBaits().Baits, true)) yield return z;
                break;
            case "ChaoticFlareTB":
                foreach (var z in DmuP5BaitStackNavigation(viewer, rule, DmuP5ChaoticFlareStacks())) yield return z;
                break;
            case "ChaoticHolyFlareDiffusion":
                foreach (var z in EwExBaitNavigation(viewer, rule, DmuP5DiffusionBaits(), true)) yield return z;
                break;
            case "Celestriad":
                foreach (var z in DtSavTowerNavigation(viewer, rule, dmuP5CelestriadTowers.Select(t => t.Tower).ToArray(), "dmu/p5/celestriad"))
                    yield return z;
                break;
            case "StrayEntropy":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], dmuP5EntropySpreads)) yield return z;
                break;
            case "P5ForsakenStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, dmuP5ForsakenStacks, [])) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> DmuP5Damage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "UltimaRepeater" or "P5ForsakenRaidWide" when Casts.FirstOrDefault(c => c.Rule == rule) is { } rw:
                yield return new(PartyMask(_ => true), rw.Activation, "Raidwide");
                break;
            case "FellForces":
                foreach (var d in DmuP5BaitStackDamage(dmuP5FellForcesStacks)) yield return d;
                break;
            case "ChaoticFloodStack":
                foreach (var d in EwExUniformStackSpreadDamage(dmuP5FloodStacks, [])) yield return d;
                break;
            case "ChaoticFlareTB":
                foreach (var d in DmuP5BaitStackDamage(DmuP5ChaoticFlareStacks())) yield return d;
                break;
            case "Celestriad":
                foreach (var d in DtSavTowerDamage(dmuP5CelestriadTowers.Select(t => t.Tower).ToArray())) yield return d;
                break;
            case "StrayEntropy":
                foreach (var d in EwExUniformStackSpreadDamage([], dmuP5EntropySpreads)) yield return d;
                break;
            case "P5ForsakenStack":
                foreach (var d in EwExUniformStackSpreadDamage(dmuP5ForsakenStacks, [])) yield return d;
                break;
        }
    }
}
