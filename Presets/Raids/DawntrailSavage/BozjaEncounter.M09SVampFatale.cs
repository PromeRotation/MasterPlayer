using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate M09SHardcoreSmallCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate M09SHardcoreBigCircle = new CircleTemplate(15f);
    private static readonly GeometryTemplate M09SBlastBeatCircle = new CircleTemplate(8.25f);
    private static readonly GeometryTemplate M09SCoffinfillerRect = RayRectangleTemplate.Symmetric(5f, 32f);
    private static readonly GeometryTemplate M09SHalfMoonCone = new FanTemplate(64f, 180f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M09SAetherCone = new FanTemplate(40f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M09SAetherCross = new DungeonCrossTemplate(40f, 5f);
    private static readonly GeometryTemplate M09SGraveBigRect = RayRectangleTemplate.Symmetric(5f, 20f);
    private static readonly GeometryTemplate M09SGraveSmallRect = RayRectangleTemplate.Symmetric(5f, 10f);
    private static readonly GeometryTemplate M09SUltrasonicWideCone = new FanTemplate(40f, 100f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M09SUltrasonicRestCone = new FanTemplate(40f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M09SBreakdownCircle = new CircleTemplate(7f);
    private static readonly GeometryTemplate M09SBreakdownDonut = new DonutTemplate(4f, 15f);
    private static readonly GeometryTemplate M09SBatTetherOutline = new CircleTemplate(10f);
    private static readonly GeometryTemplate M09SBatGoalCircle = new CircleTemplate(7f);
    private static readonly GeometryTemplate M09SArenaWarnRect = new RectangleTemplate(10f, 40f);

    // ArenaChanges
    private bool m09sArenaActive;
    internal bool m09sArenaIsActive => m09sArenaActive;
    private readonly List<BozjaCast> m09sArenaWarnAoes = [];
    internal bool m09sHasHardcoreBaits => m09sHardcoreBaits.Count != 0;
    internal bool m09sHasBombpyreSpreads => m09sBombpyreSpreads.Count != 0;
    internal bool m09sHasBrutalStacks => m09sBrutalStacks.Count != 0;
    internal bool m09sHasAetherCones => m09sAetherCones.Count != 0;
    internal bool m09sHasCoffinmaker => Actors.Values.Any(a => !a.Destroyed && a.Actor.Targetable && !a.Actor.Dead && a.Actor.Oid == 0x4AE0u);

    // Counters / Raidwides / Hardcore
    internal int m09sKillerVoiceCasts;
    private BozjaActor? m09sKillerVoiceCaster;
    private readonly List<EwExBait> m09sHardcoreBaits = [];
    internal int m09sSadisticScreechCasts;
    private BozjaActor? m09sSadisticScreechCaster;
    internal int m09sCrowdKillCasts;
    private DateTime m09sCrowdKillAct;
    internal int m09sFinaleFataleCasts;
    private DateTime m09sFinaleFataleAct;
    internal int m09sInsatiableThirstCasts;
    private DateTime m09sInsatiableThirstAct;

    // Bombpyre / BlastBeat / BrutalRain
    internal int m09sVampStompCasts;
    private DateTime m09sRingStart;
    private float m09sRingRadius;
    private readonly List<(BozjaActor Actor, DateTime Activation, Vector3 EndPos)> m09sBlastVamps = [];
    internal int m09sBlastCasts;
    private readonly List<EwExSpreadEntry> m09sBombpyreSpreads = [];
    private readonly List<EwExStackEntry> m09sBrutalStacks = [];
    private int m09sBrutalCasts;
    private int m09sBrutalSatisfied;

    // Coffinmaker / Coffinfiller / HalfMoon
    private readonly List<BozjaCast> m09sCoffinfillerAoes = [];
    private readonly List<BozjaCast> m09sHalfMoonAoes = [];
    internal int m09sHalfMoonCasts;

    // Aetherletting
    private readonly List<BozjaCast> m09sAetherCones = [];
    internal int m09sAetherConeCasts;
    private readonly List<EwExSpreadEntry> m09sAetherPuddles = [];
    internal int m09sAetherPuddleFinished;
    private readonly List<BozjaCast> m09sAetherCrosses = [];
    internal int m09sAetherCrossCasts;
    internal int m09sPulpingPulseCasts;

    // Arena2: Adds / Flails / ElectrocutionVoidzone / Gravegrazer
    private readonly List<DtSavTower> m09sPlummetTowers = [];
    internal int m09sPlummetCasts;
    private bool m09sElecShow;
    private bool m09sElecActive;
    private Vector3 m09sElecPos;
    private DateTime m09sElecStart;
    private readonly List<BozjaActor> m09sNeckbiters = [];
    private readonly List<BozjaActor> m09sCoffinmakersSmall = [];

    // HellInACell / Ultrasonic / Deathmatch
    private readonly List<DtSavTower> m09sBloodyTowers = [];
    private ulong m09sBloodySoaked;
    internal int m09sBloodyCasts;
    private readonly List<EwExBait> m09sUltraTankBaits = [];
    private readonly List<EwExBait> m09sUltraRestBaits = [];
    private bool m09sUltraRestHealer;
    private bool m09sUltraRestDps;
    private readonly List<EwExBait> m09sUltraAmpBaits = [];
    private readonly List<DtSavTower> m09sDeathmatchTowers = [];
    internal int m09sDeathmatchCasts;

    // SanguineScratch & BreakdownWing
    private readonly List<(GeometryTemplate Shape, Vector3 Origin, DateTime Activation)> m09sScratchAoes = [];
    internal int m09sScratchCasts;
    private readonly List<(BozjaActor Actor, Vector3 StartPos, Vector3 EndPos)> m09sBreakdownVamps = [];
    private readonly List<BozjaCast> m09sBreakdownAoes = [];
    internal int m09sBreakdownCasts;
    private readonly BozjaActor?[] m09sBreakdownTethers = new BozjaActor?[8];

    private IEnumerable<BozjaActor> M09SDrawAdds()
    {
        var coffin = DtSavHas("Coffinmaker");
        var doornail = DtSavHas("DeadlyDoornail");
        var flail = DtSavHas("FatalFlail");
        var cells = DtSavHas("CharnelCells");
        if (!coffin && !doornail && !flail && !cells)
            yield break;
        foreach (var a in Actors.Values)
        {
            if (a.Destroyed) continue;
            if (coffin && a.Actor.Oid == 0x4AE0u
                || doornail && a.Actor.Oid == 0x4AE2u
                || flail && a.Actor.Oid == 0x4AE1u
                || cells && a.Actor.Oid is 0x4AF3u or 0x4AF4u or 0x4AE3u)
                yield return a;
        }
    }

    internal int? M09STargetPriority(ReplayActorState actor)
    {
        if (DtSavHas("DeadlyDoornail") && actor.Oid == 0x4AE2u) return 3;
        if (DtSavHas("FatalFlail") && actor.Oid == 0x4AE1u) return 2;
        return null;
    }

    private void ClearM09S()
    {
        m09sArenaActive = false;
        m09sArenaWarnAoes.Clear();
        m09sKillerVoiceCasts = 0;
        m09sKillerVoiceCaster = null;
        m09sHardcoreBaits.Clear();
        m09sSadisticScreechCasts = 0;
        m09sSadisticScreechCaster = null;
        m09sCrowdKillCasts = 0;
        m09sCrowdKillAct = default;
        m09sFinaleFataleCasts = 0;
        m09sFinaleFataleAct = default;
        m09sInsatiableThirstCasts = 0;
        m09sInsatiableThirstAct = default;
        m09sVampStompCasts = 0;
        m09sRingStart = default;
        m09sRingRadius = 0f;
        m09sBlastVamps.Clear();
        m09sBlastCasts = 0;
        m09sBombpyreSpreads.Clear();
        m09sBrutalStacks.Clear();
        m09sBrutalCasts = 0;
        m09sBrutalSatisfied = 0;
        m09sCoffinfillerAoes.Clear();
        m09sHalfMoonAoes.Clear();
        m09sHalfMoonCasts = 0;
        m09sAetherCones.Clear();
        m09sAetherConeCasts = 0;
        m09sAetherPuddles.Clear();
        m09sAetherPuddleFinished = 0;
        m09sAetherCrosses.Clear();
        m09sAetherCrossCasts = 0;
        m09sPulpingPulseCasts = 0;
        m09sPlummetTowers.Clear();
        m09sPlummetCasts = 0;
        m09sElecShow = false;
        m09sElecActive = false;
        m09sElecPos = default;
        m09sElecStart = default;
        m09sNeckbiters.Clear();
        m09sCoffinmakersSmall.Clear();
        m09sBloodyTowers.Clear();
        m09sBloodySoaked = 0;
        m09sBloodyCasts = 0;
        m09sUltraTankBaits.Clear();
        m09sUltraRestBaits.Clear();
        m09sUltraRestHealer = false;
        m09sUltraRestDps = false;
        m09sUltraAmpBaits.Clear();
        m09sDeathmatchTowers.Clear();
        m09sDeathmatchCasts = 0;
        m09sScratchAoes.Clear();
        m09sScratchCasts = 0;
        m09sBreakdownVamps.Clear();
        m09sBreakdownAoes.Clear();
        m09sBreakdownCasts = 0;
        Array.Clear(m09sBreakdownTethers);
    }

    private void ClearM09SRule(string name)
    {
        switch (name)
        {
            case "ArenaChanges": m09sArenaWarnAoes.Clear(); break;
            case "KillerVoice": m09sKillerVoiceCasts = 0; m09sKillerVoiceCaster = null; break;
            case "Hardcore": m09sHardcoreBaits.Clear(); break;
            case "VampStomp": m09sVampStompCasts = 0; break;
            case "BombpyreRing": m09sRingStart = default; m09sRingRadius = 0f; break;
            case "BlastBeat": m09sBlastVamps.Clear(); m09sBlastCasts = 0; break;
            case "CurseOfTheBombpyre": m09sBombpyreSpreads.Clear(); break;
            case "BrutalRain": m09sBrutalStacks.Clear(); m09sBrutalCasts = 0; m09sBrutalSatisfied = 0; break;
            case "SadisticScreech": m09sSadisticScreechCasts = 0; m09sSadisticScreechCaster = null; break;
            case "Coffinfiller": m09sCoffinfillerAoes.Clear(); break;
            case "HalfMoon": m09sHalfMoonAoes.Clear(); m09sHalfMoonCasts = 0; break;
            case "CrowdKill": m09sCrowdKillCasts = 0; m09sCrowdKillAct = default; break;
            case "FinaleFatale": m09sFinaleFataleCasts = 0; m09sFinaleFataleAct = default; break;
            case "PulpingPulse": m09sPulpingPulseCasts = 0; break;
            case "AetherlettingCone": m09sAetherCones.Clear(); m09sAetherConeCasts = 0; break;
            case "AetherlettingPuddle": m09sAetherPuddles.Clear(); break;
            case "AetherlettingCross": m09sAetherCrosses.Clear(); m09sAetherCrossCasts = 0; m09sAetherPuddleFinished = 0; break;
            case "InsatiableThirst": m09sInsatiableThirstCasts = 0; m09sInsatiableThirstAct = default; break;
            case "GravegrazerBig": m09sCoffinmakersSmall.Clear(); break;
            case "GravegrazerSmall": m09sNeckbiters.Clear(); break;
            case "Plummet": m09sPlummetTowers.Clear(); m09sPlummetCasts = 0; break;
            case "ElectrocutionVoidzone": m09sElecShow = false; m09sElecActive = false; m09sElecStart = default; break;
            case "BloodyBondage": m09sBloodyTowers.Clear(); m09sBloodySoaked = 0; m09sBloodyCasts = 0; break;
            case "UltrasonicSpreadTank": m09sUltraTankBaits.Clear(); break;
            case "UltrasonicSpreadRest": m09sUltraRestBaits.Clear(); m09sUltraRestHealer = false; m09sUltraRestDps = false; break;
            case "UltrasonicAmp": m09sUltraAmpBaits.Clear(); break;
            case "BloodyBondageUndeadDeathmatch": m09sDeathmatchTowers.Clear(); m09sDeathmatchCasts = 0; break;
            case "SanguineScratch": m09sScratchAoes.Clear(); m09sScratchCasts = 0; break;
            case "BreakdownWing":
                m09sBreakdownVamps.Clear();
                m09sBreakdownAoes.Clear();
                m09sBreakdownCasts = 0;
                Array.Clear(m09sBreakdownTethers);
                break;
        }
    }

    private void ReplayM09SRule(BozjaRule rule)
    {
    }

    private void UpdateM09S()
    {
        if (m09sRingStart != default)
        {
            m09sRingRadius = (float)((Now - m09sRingStart).TotalMilliseconds / 500d);
            if (m09sRingRadius > 56.6f) m09sRingStart = default;
        }
    }

    private void M09SActorCreated(BozjaActor actor)
    {
        if (DtSavHas("GravegrazerSmall") && actor.Actor.Oid == 0x4AF5u) m09sNeckbiters.Add(actor);
        if (DtSavHas("GravegrazerBig") && actor.Actor.Oid == 0x4AF6u) m09sCoffinmakersSmall.Add(actor);
    }

    private void M09SActionTimeline(BozjaActor actor, ushort id)
    {
        if (DtSavHas("BlastBeat") && actor.Actor.Oid == 0x4C2Fu && id == 0x11D1)
            m09sBlastVamps.Add((actor, default, default));
    }

    private void M09SEAnim(ulong _, uint state)
    {
        if (DtSavHas("ElectrocutionVoidzone") && state == 0x00100020u)
            m09sElecStart = Now;
    }

    private void M09SMapEffect(byte index, uint state)
    {
        if (DtSavHas("ArenaChanges"))
        {
            if (index == 0x00)
            {
                if (state == 0x00020001u)
                {
                    m09sArenaWarnAoes.Clear();
                    m09sArenaActive = true;
                    M04SSetArena(DawntrailSavageCatalog.M09SNarrowArena, Center, 20f);
                }
                else if (state == 0x00080004u)
                {
                    m09sArenaActive = false;
                    M04SSetArena(DawntrailSavageCatalog.M09SDefaultArena, Center, 20f);
                }
            }
            else if (index == 0x0F && state == 0x00020001u && Primary != null && DtSavRule("ArenaChanges") is { } ar)
            {
                m09sArenaWarnAoes.Clear();
                m09sArenaWarnAoes.Add(SbExMakeCast(ar, Primary, M09SArenaWarnRect, new(85f, 0f, 100f), 0f, default));
                m09sArenaWarnAoes.Add(SbExMakeCast(ar, Primary, M09SArenaWarnRect, new(115f, 0f, 100f), 0f, default));
            }
            else if (index == 0x10)
            {
                if (state == 0x00020001u) M04SSetArena(DawntrailSavageCatalog.M09SCircleArena, Center, 20f);
                else if (state == 0x00080004u) M04SSetArena(DawntrailSavageCatalog.M09SDefaultArena, Center, 20f);
            }
            else if (index == 0x11)
            {
                switch (state)
                {
                    case 0x00020001u: M04SSetArena(DawntrailSavageCatalog.M09SShiftedArena1, DawntrailSavageCatalog.M09SShiftedCenter1, 15f); break;
                    case 0x00200010u: M04SSetArena(DawntrailSavageCatalog.M09SShiftedArena2, DawntrailSavageCatalog.M09SShiftedCenter2, 10f); break;
                    case 0x00800040u: M04SSetArena(DawntrailSavageCatalog.M09SShiftedArena3, DawntrailSavageCatalog.M09SShiftedCenter3, 10f); break;
                }
            }
        }

        if (DtSavHas("ElectrocutionVoidzone") && index is >= 0x12 and <= 0x19)
        {
            if (state == 0x00200010u) m09sElecActive = true;
            else if (state == 0x00080004u)
            {
                m09sElecShow = false;
                m09sElecActive = false;
                m09sElecStart = default;
            }
        }
    }

    private void M09SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Want(string name) => DtSavHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (Want("BlastBeat") && gain && status.Id == 1957u)
        {
            var matched = false;
            var (rsin, rcos) = MathF.SinCos(actor.Actor.Rotation);
            // WDir.OrthoL of ToDirection(sin, cos) = (cos, -sin)
            var dirToCenter = Center - actor.Actor.Position;
            var len = MathF.Sqrt(dirToCenter.X * dirToCenter.X + dirToCenter.Z * dirToCenter.Z);
            var ncx = len > 1e-6f ? dirToCenter.X / len : 0f;
            var ncz = len > 1e-6f ? dirToCenter.Z / len : 0f;
            var orthoDot = rcos * ncx - rsin * ncz;
            var rotAngle = (orthoDot > 0f ? 90f : -90f) * MathConstants.DegToRad;
            var vampDiff = actor.Actor.Position - Center;
            var endPos = Center + DtSavRotateXZ(vampDiff, rotAngle);
            var act = status.Param == 0x25 ? Now.AddSeconds(4.6d) : status.Param == 0x33 ? Now.AddSeconds(8.1d) : Now.AddSeconds(11.6d);
            for (var i = 0; i < m09sBlastVamps.Count; ++i)
                if (ReferenceEquals(m09sBlastVamps[i].Actor, actor))
                {
                    m09sBlastVamps[i] = (actor, act, endPos);
                    matched = true;
                }
            if (matched)
                m09sBlastVamps.Sort((a, b) => a.Activation < b.Activation ? 1 : -1);
        }

        if (Want("CurseOfTheBombpyre") && status.Id == 4729u)
        {
            if (gain) m09sBombpyreSpreads.Add(new(actor, 8f, default));
            else m09sBombpyreSpreads.RemoveAll(s => ReferenceEquals(s.Target, actor));
        }

        if (Want("BloodyBondage") && gain && status.Id == 4730u && SbExSlot(actor) is >= 0 and < 64 and var bSlot)
            m09sBloodySoaked |= 1UL << bSlot;

        if (Want("BreakdownWing") && gain && actor.Actor.Oid == 0x4C2Fu)
        {
            if (status.Id == 2056u && status.Param is 0x426 or 0x427 && DtSavRule("BreakdownWing") is { } bwRule)
            {
                for (var i = 0; i < m09sBreakdownVamps.Count; ++i)
                    if (ReferenceEquals(m09sBreakdownVamps[i].Actor, actor))
                    {
                        var origin = m09sBreakdownCasts == 0 ? m09sBreakdownVamps[i].EndPos : m09sBreakdownVamps[i].StartPos;
                        m09sBreakdownAoes.Add(SbExMakeCast(bwRule, actor, status.Param == 0x426 ? M09SBreakdownCircle : M09SBreakdownDonut, origin, 0f, Now.AddSeconds(5.1d)));
                    }
            }
            else if (status.Id == 1957u)
            {
                var start = actor.Actor.Position;
                var end = Center - (start - Center);
                m09sBreakdownVamps.Add((actor, start, end));
            }
        }
    }

    private void M09SIcon(BozjaActor actor, uint icon)
    {
        if (DtSavHas("BrutalRain") && icon == 305u)
        {
            m09sBrutalStacks.Add(new(actor, 6f, Now.AddSeconds(5.1d), 6, 8, 0UL));
            var sat = Primary?.Statuses.FirstOrDefault(s => s != null && s.Id == 4727u);
            m09sBrutalSatisfied = (sat != null ? sat.Param : 0) / 4;
        }
    }

    private void M09STether(BozjaActor source, (uint Id, ulong Target) tether, BozjaRule? onlyRule)
    {
        bool Want(string name) => DtSavHas(name) && (onlyRule == null || onlyRule.Component == name);
        if (Want("BreakdownWing") && tether.Id == 353u && SbExSlot(source) is >= 0 and < 8 and var slot
            && Actors.TryGetValue(tether.Target, out var targ) && targ.Actor.Oid == 0x4C2Fu)
            m09sBreakdownTethers[slot] = targ;
    }

    private static bool M09SHasRecentHellAwaits(BozjaActor actor, DateTime now)
    {
        foreach (var s in actor.Statuses)
            if (s != null && s.Id == 4730u)
                return s.ExpiresAt.AddSeconds(-1d) >= now;
        return false;
    }

    private static bool M09SDpsOrMelee(BozjaActor actor)
        => actor.Actor.ClassJob is 2 or 4 or 5 or 7 or 20 or 22 or 23 or 25 or 26 or 27 or 29 or 30 or 31 or 34 or 35 or 38 or 39 or 41 or 42;

    private bool StartM09S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "KillerVoice" when spell.ActionId == 45956u:
                m09sKillerVoiceCaster = actor;
                return true;
            case "SadisticScreech" when spell.ActionId == 45875u:
                m09sSadisticScreechCaster = actor;
                return true;
            case "Hardcore" when spell.ActionId is 45951u or 45952u:
                if (Actors.TryGetValue(spell.TargetId, out var hcTarget) && !hcTarget.Destroyed)
                    m09sHardcoreBaits.Add(new(actor, hcTarget, spell.ActionId == 45951u ? M09SHardcoreSmallCircle : M09SHardcoreBigCircle, DtSavCastFinish(actor)));
                return true;
            case "Coffinfiller" when spell.ActionId is 45928u or 45929u or 45930u:
                m09sCoffinfillerAoes.Add(SbExMakeCast(rule, actor, M09SCoffinfillerRect, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                m09sCoffinfillerAoes.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                return true;
            case "HalfMoon" when spell.ActionId is 45943u or 45947u or 45945u or 45949u or 45944u or 45948u or 45946u or 45950u:
                m09sHalfMoonAoes.Add(SbExMakeCast(rule, actor, M09SHalfMoonCone, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                m09sHalfMoonAoes.Sort((a, b) => a.Activation.CompareTo(b.Activation));
                return true;
            case "CrowdKill" when spell.ActionId == 45886u:
                m09sCrowdKillAct = DtSavCastFinish(actor, 5.9f);
                return true;
            case "FinaleFatale" when spell.ActionId is 45888u or 45889u:
                m09sFinaleFataleAct = DtSavCastFinish(actor, 6.2f);
                return true;
            case "AetherlettingCone" when spell.ActionId == 45969u:
                m09sAetherCones.Add(SbExMakeCast(rule, actor, M09SAetherCone, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;
            case "AetherlettingPuddle" when spell.ActionId == 45970u:
                if (Actors.TryGetValue(spell.TargetId, out var apTarg) && !apTarg.Destroyed)
                    m09sAetherPuddles.Add(new(apTarg, 6f, DtSavCastFinish(actor)));
                return true;
            case "AetherlettingCross" when spell.ActionId == 45971u:
                m09sAetherCrosses.Add(SbExMakeCast(rule, actor, M09SAetherCross, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                return true;
            case "InsatiableThirst" when spell.ActionId == 45892u:
                m09sInsatiableThirstAct = DtSavCastFinish(actor, 3.2f);
                return true;
            case "Plummet" when spell.ActionId == 45963u:
            {
                ulong nonTanks = 0;
                foreach (var (slot, p) in SbExLivingParty())
                    if (slot < 64 && !EwExTank(p)) nonTanks |= 1UL << slot;
                m09sPlummetTowers.Add(new(spell.Location, 3f, 1, 1, nonTanks, default, actor.Actor.Id));
                return true;
            }
            case "BloodyBondage" when spell.ActionId == 45974u:
                m09sBloodyTowers.Add(new(spell.Location, 4f, 1, 1, m09sBloodySoaked, DtSavCastFinish(actor), actor.Actor.Id));
                if (m09sBloodyTowers.Count == 4)
                    m09sBloodyTowers.Sort((x, y) =>
                    {
                        var xAngle = DtSavAngleFromDir(x.Position.X - Center.X, x.Position.Z - Center.Z);
                        var yAngle = DtSavAngleFromDir(y.Position.X - Center.X, y.Position.Z - Center.Z);
                        var xDeg = MathF.Abs(MathF.Abs(xAngle) - MathF.PI) <= 0.01f ? 180f : xAngle / MathConstants.DegToRad;
                        var yDeg = MathF.Abs(MathF.Abs(yAngle) - MathF.PI) <= 0.01f ? 180f : yAngle / MathConstants.DegToRad;
                        return xDeg < yDeg ? 1 : -1;
                    });
                return true;
            case "UltrasonicSpreadTank" when spell.ActionId == 45980u:
                foreach (var (_, p) in SbExLivingParty())
                    if (EwExTank(p) && !M09SHasRecentHellAwaits(p, Now))
                    {
                        m09sUltraTankBaits.Add(new(actor, p, M09SUltrasonicWideCone, default));
                        break;
                    }
                return true;
            case "UltrasonicSpreadRest" when spell.ActionId == 45980u:
                foreach (var (_, p) in SbExLivingParty())
                {
                    if (M09SHasRecentHellAwaits(p, Now)) continue;
                    if (EwExHealer(p) && !m09sUltraRestHealer)
                    {
                        m09sUltraRestBaits.Add(new(actor, p, M09SUltrasonicRestCone, default));
                        m09sUltraRestHealer = true;
                        if (m09sUltraRestHealer && m09sUltraRestDps) break;
                    }
                    else if (M09SDpsOrMelee(p) && !m09sUltraRestDps)
                    {
                        m09sUltraRestBaits.Add(new(actor, p, M09SUltrasonicRestCone, default));
                        m09sUltraRestDps = true;
                        if (m09sUltraRestHealer && m09sUltraRestDps) break;
                    }
                }
                return true;
            case "UltrasonicAmp" when spell.ActionId == 45981u:
                foreach (var (_, p) in SbExLivingParty())
                    if (EwExTank(p) && !p.Statuses.Any(s => s != null && s.Id == 4730u))
                    {
                        m09sUltraAmpBaits.Add(new(actor, p, M09SUltrasonicWideCone, default));
                        break;
                    }
                return true;
            case "BloodyBondageUndeadDeathmatch" when spell.ActionId == 45985u:
                m09sDeathmatchTowers.Add(new(spell.Location, 6f, 4, 4, 0UL, DtSavCastFinish(actor), actor.Actor.Id));
                return true;
            case "SanguineScratch" when spell.ActionId == 45989u:
                if (m09sScratchAoes.Count == 0)
                {
                    var baseRot = actor.Actor.Rotation;
                    var pos = actor.Actor.Position;
                    var firstAct = DtSavCastFinish(actor);
                    for (var i = 0; i < 5; ++i)
                    {
                        var rot = baseRot + 22.5f * i * MathConstants.DegToRad;
                        var cones = new Vector2[8][];
                        for (var c = 0; c < 8; ++c)
                            cones[c] = JeunoClipperHelper.CircleSectorContour(Vector3.Zero, 40f, (c * 45f - 15f) * MathConstants.DegToRad + rot, (c * 45f + 15f) * MathConstants.DegToRad + rot);
                        var poly = ClipperPolygon.Difference(cones, [], out _, out _, out _, out _);
                        m09sScratchAoes.Add((new DtSavClipperSdfTemplate(poly, Center, false), pos, firstAct.AddSeconds(2.4d * i)));
                    }
                }
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private bool FinishM09S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "KillerVoice" when spell.ActionId == 45956u:
                m09sKillerVoiceCaster = null;
                return true;
            case "SadisticScreech" when spell.ActionId == 45875u:
                m09sSadisticScreechCaster = null;
                return true;
            case "Hardcore" when spell.ActionId is 45951u or 45952u:
                m09sHardcoreBaits.RemoveAll(b => b.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "Coffinfiller" when spell.ActionId is 45928u or 45929u or 45930u:
                m09sCoffinfillerAoes.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "HalfMoon" when spell.ActionId is 45943u or 45947u or 45945u or 45949u or 45944u or 45948u or 45946u or 45950u:
                m09sHalfMoonAoes.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "AetherlettingCone" when spell.ActionId == 45969u:
                m09sAetherCones.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "AetherlettingPuddle" when spell.ActionId == 45970u:
                m09sAetherPuddles.RemoveAll(s => s.Target.Actor.Id == spell.TargetId);
                ++m09sAetherPuddleFinished;
                return true;
            case "AetherlettingCross" when spell.ActionId == 45971u:
                m09sAetherCrosses.RemoveAll(c => c.Source.Actor.Id == actor.Actor.Id);
                return true;
            case "Plummet" when spell.ActionId == 45963u:
            {
                var idx = m09sPlummetTowers.FindIndex(t => t.ActorId == actor.Actor.Id);
                if (idx >= 0) m09sPlummetTowers.RemoveAt(idx);
                return true;
            }
            case "ElectrocutionVoidzone" when spell.ActionId == 46857u:
                m09sElecPos = actor.Actor.Position;
                m09sElecShow = true;
                return true;
            case "BloodyBondage" when spell.ActionId == 45974u:
            {
                var idx = m09sBloodyTowers.FindIndex(t => t.ActorId == actor.Actor.Id);
                if (idx >= 0) m09sBloodyTowers.RemoveAt(idx);
                return true;
            }
            case "BloodyBondageUndeadDeathmatch" when spell.ActionId == 45985u:
            {
                var idx = m09sDeathmatchTowers.FindIndex(t => t.ActorId == actor.Actor.Id);
                if (idx >= 0) m09sDeathmatchTowers.RemoveAt(idx);
                return true;
            }
            case "BreakdownWing" when spell.ActionId is 45992u or 45993u or 45994u or 45995u:
                ++m09sBreakdownCasts;
                m09sBreakdownAoes.Clear();
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private void M09SEffect(BozjaActor caster, uint action)
    {
        if (DtSavHas("KillerVoice") && action == 45956u) ++m09sKillerVoiceCasts;
        if (DtSavHas("VampStomp") && action == 45940u) ++m09sVampStompCasts;
        if (DtSavHas("BombpyreRing") && action == 45940u) m09sRingStart = Now;
        if (DtSavHas("BlastBeat") && action == 45941u)
            for (var i = 0; i < m09sBlastVamps.Count; ++i)
                if (m09sBlastVamps[i].Actor.Actor.Id == caster.Actor.Id)
                {
                    ++m09sBlastCasts;
                    m09sBlastVamps.RemoveAt(i);
                    break;
                }
        if (DtSavHas("BrutalRain") && action == 45955u)
        {
            if (++m09sBrutalCasts >= 3 + m09sBrutalSatisfied)
            {
                m09sBrutalCasts = 0;
                m09sBrutalStacks.Clear();
            }
        }
        if (DtSavHas("SadisticScreech") && action == 45875u) ++m09sSadisticScreechCasts;
        if (DtSavHas("HalfMoon") && action is 45943u or 45947u or 45945u or 45949u or 45944u or 45948u or 45946u or 45950u) ++m09sHalfMoonCasts;
        if (DtSavHas("PulpingPulse") && action == 45939u) ++m09sPulpingPulseCasts;
        if (DtSavHas("CrowdKill") && action == 45933u) { ++m09sCrowdKillCasts; m09sCrowdKillAct = default; }
        if (DtSavHas("FinaleFatale") && action is 45935u or 45936u) { ++m09sFinaleFataleCasts; m09sFinaleFataleAct = default; }
        if (DtSavHas("AetherlettingCone") && action == 45969u) ++m09sAetherConeCasts;
        if (DtSavHas("AetherlettingCross") && action == 45971u) ++m09sAetherCrossCasts;
        if (DtSavHas("InsatiableThirst") && action == 45938u) { ++m09sInsatiableThirstCasts; m09sInsatiableThirstAct = default; }
        if (DtSavHas("Plummet") && action == 45963u) ++m09sPlummetCasts;
        if (DtSavHas("BloodyBondage") && action == 45974u) ++m09sBloodyCasts;
        if (DtSavHas("BloodyBondageUndeadDeathmatch") && action == 45985u) ++m09sDeathmatchCasts;
        if (DtSavHas("UltrasonicSpreadTank") && action == 47235u) m09sUltraTankBaits.Clear();
        if (DtSavHas("UltrasonicSpreadRest") && action == 45982u) { m09sUltraRestHealer = false; m09sUltraRestDps = false; m09sUltraRestBaits.Clear(); }
        if (DtSavHas("UltrasonicAmp") && action == 45983u) m09sUltraAmpBaits.Clear();
        if (DtSavHas("SanguineScratch") && action is 45989u or 45991u && m09sScratchAoes.Count != 0)
            if (++m09sScratchCasts % 8 == 0)
                m09sScratchAoes.RemoveAt(0);
    }

    private float M09SElecRadius()
    {
        if (!m09sElecActive || m09sElecStart == default) return 3f;
        var r = 3f + (float)((Now - m09sElecStart).TotalMilliseconds / 2000d);
        return r >= 10f ? 10f : r;
    }

    private IEnumerable<BozjaAoe> M09SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArenaChanges":
                for (var i = 0; i < m09sArenaWarnAoes.Count; ++i) yield return new(m09sArenaWarnAoes[i], false);
                break;
            case "Hardcore":
                foreach (var a in EwExBaitVisible(viewer, rule, m09sHardcoreBaits, true, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "BlastBeat":
                for (var i = 0; i < m09sBlastVamps.Count; ++i)
                {
                    var v = m09sBlastVamps[i];
                    if (v.Activation != default && v.Activation.AddSeconds(-3.5d) <= Now)
                        yield return new(SbExMakeCast(rule, v.Actor, M09SBlastBeatCircle, v.EndPos, 0f, v.Activation), false);
                }
                break;
            case "Coffinfiller":
                for (var i = 0; i < Math.Min(2, m09sCoffinfillerAoes.Count); ++i)
                    yield return new(m09sCoffinfillerAoes[i], false);
                break;
            case "HalfMoon" when m09sHalfMoonAoes.Count != 0:
            {
                var risky = !(m09sArenaActive && (EwExTank(viewer) || M09SDpsOrMelee(viewer) && viewer.Actor.ClassJob is 2 or 4 or 20 or 22 or 29 or 30 or 34 or 39 or 41))
                    || m09sHalfMoonAoes[0].Activation.AddSeconds(-2.5d) <= Now;
                yield return new(m09sHalfMoonAoes[0], false, Risky: risky);
                break;
            }
            case "AetherlettingCone":
                for (var i = 0; i < Math.Min(4, m09sAetherCones.Count); ++i)
                    yield return new(m09sAetherCones[i], i < 2 && m09sAetherCones.Count > 2);
                break;
            case "AetherlettingCross" when m09sAetherPuddleFinished >= 8:
                for (var i = 0; i < Math.Min(2, m09sAetherCrosses.Count); ++i)
                    yield return new(m09sAetherCrosses[i], false);
                break;
            case "GravegrazerBig":
                for (var i = 0; i < m09sCoffinmakersSmall.Count; ++i)
                    if (m09sArenaActive)
                        yield return new(SbExMakeCast(rule, m09sCoffinmakersSmall[i], M09SGraveBigRect, m09sCoffinmakersSmall[i].Actor.Position, m09sCoffinmakersSmall[i].Actor.Rotation, default), false);
                break;
            case "GravegrazerSmall":
                for (var i = 0; i < m09sNeckbiters.Count; ++i)
                    if (m09sArenaActive)
                        yield return new(SbExMakeCast(rule, m09sNeckbiters[i], M09SGraveSmallRect, m09sNeckbiters[i].Actor.Position, m09sNeckbiters[i].Actor.Rotation, default), false);
                break;
            case "Plummet":
                foreach (var a in DtSavTowerVisible(viewer, rule, m09sPlummetTowers)) yield return a;
                break;
            case "ElectrocutionVoidzone" when m09sElecShow && Primary != null:
                yield return new(SbExMakeCast(rule, Primary, new CircleTemplate(M09SElecRadius()), m09sElecPos, 0f, default), false);
                break;
            case "BloodyBondage":
                foreach (var a in DtSavTowerVisible(viewer, rule, m09sBloodyTowers)) yield return a;
                break;
            case "UltrasonicSpreadTank":
                foreach (var a in EwExBaitVisible(viewer, rule, m09sUltraTankBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "UltrasonicSpreadRest":
                foreach (var a in EwExBaitVisible(viewer, rule, m09sUltraRestBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "UltrasonicAmp":
                foreach (var a in EwExBaitVisible(viewer, rule, m09sUltraAmpBaits, false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "BloodyBondageUndeadDeathmatch":
                foreach (var a in DtSavTowerVisible(viewer, rule, m09sDeathmatchTowers)) yield return a;
                break;
            case "SanguineScratch" when m09sScratchAoes.Count != 0 && Primary != null:
                yield return new(SbExMakeCast(rule, Primary, m09sScratchAoes[0].Shape, m09sScratchAoes[0].Origin, 0f, m09sScratchAoes[0].Activation), false);
                break;
            case "BreakdownWing":
                for (var i = 0; i < m09sBreakdownAoes.Count; ++i)
                    yield return new(m09sBreakdownAoes[i], false);
                break;
        }
    }

    private IEnumerable<BozjaHint> M09SHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ArenaChanges" when m09sArenaWarnAoes.Any(c => c.Contains(viewer.Actor.Position)):
                yield return new("GTFO from aoe!", true);
                break;
            case "Hardcore":
                foreach (var h in EwExBaitHints(viewer, m09sHardcoreBaits, true, 0UL)) yield return h;
                break;
            case "CurseOfTheBombpyre":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m09sBombpyreSpreads)) yield return h;
                break;
            case "BrutalRain":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m09sBrutalStacks, [])) yield return h;
                break;
            case "AetherlettingPuddle":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m09sAetherPuddles)) yield return h;
                for (var i = 0; i < m09sAetherPuddles.Count; ++i)
                    if (ReferenceEquals(m09sAetherPuddles[i].Target, viewer))
                    { yield return new("Bait puddle to edge", false); break; }
                break;
            case "Plummet":
                foreach (var h in DtSavTowerHints(viewer, m09sPlummetTowers)) yield return h;
                break;
            case "BloodyBondage":
                foreach (var h in DtSavTowerHints(viewer, m09sBloodyTowers)) yield return h;
                break;
            case "UltrasonicSpreadTank":
                foreach (var h in EwExBaitHints(viewer, m09sUltraTankBaits, false, 0UL)) yield return h;
                break;
            case "UltrasonicSpreadRest":
                foreach (var h in EwExBaitHints(viewer, m09sUltraRestBaits, false, 0UL)) yield return h;
                break;
            case "UltrasonicAmp":
                foreach (var h in EwExBaitHints(viewer, m09sUltraAmpBaits, false, 0UL)) yield return h;
                break;
            case "BloodyBondageUndeadDeathmatch":
                foreach (var h in DtSavTowerHints(viewer, m09sDeathmatchTowers)) yield return h;
                break;
            case "BreakdownWing" when m09sBreakdownVamps.Count != 0 && ViewerSlot(viewer) is >= 0 and < 8 and var vSlot
                && m09sBreakdownTethers[vSlot] is { } bat && DistanceSquared(viewer.Actor.Position, bat.Actor.Position) > 100f:
                yield return new("Too far from bat!", true);
                break;
        }
    }

    private IEnumerable<BozjaZone> M09SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Hardcore":
                foreach (var z in EwExBaitNavigation(viewer, rule, m09sHardcoreBaits, true)) yield return z;
                break;
            case "CurseOfTheBombpyre":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m09sBombpyreSpreads)) yield return z;
                break;
            case "BrutalRain":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m09sBrutalStacks, [])) yield return z;
                break;
            case "AetherlettingPuddle":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m09sAetherPuddles)) yield return z;
                break;
            case "Plummet":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m09sPlummetTowers, "m09s/plummet")) yield return z;
                break;
            case "BloodyBondage":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m09sBloodyTowers, "m09s/bondage")) yield return z;
                break;
            case "UltrasonicSpreadTank":
                foreach (var z in EwExBaitNavigation(viewer, rule, m09sUltraTankBaits, false)) yield return z;
                break;
            case "UltrasonicSpreadRest":
                foreach (var z in EwExBaitNavigation(viewer, rule, m09sUltraRestBaits, false)) yield return z;
                break;
            case "UltrasonicAmp":
                foreach (var z in EwExBaitNavigation(viewer, rule, m09sUltraAmpBaits, false)) yield return z;
                break;
            case "BloodyBondageUndeadDeathmatch":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m09sDeathmatchTowers, "m09s/deathmatch")) yield return z;
                break;
            case "BreakdownWing" when m09sBreakdownVamps.Count != 0 && ViewerSlot(viewer) is >= 0 and < 8 and var slot
                && m09sBreakdownTethers[slot] is { } bat:
                yield return new("m09s/breakdown/goal", rule.Component, default, M09SBatGoalCircle, bat.Actor.Position, 0f, Goal: true, GoalPriority: 10);
                if (m09sScratchAoes.Count == 0)
                    for (var i = 0; i < m09sBreakdownAoes.Count; ++i)
                        yield return new($"m09s/breakdown/aoe/{i}", rule.Component, m09sBreakdownAoes[i].Activation, m09sBreakdownAoes[i].Shape, m09sBreakdownAoes[i].Origin, m09sBreakdownAoes[i].Rotation);
                break;
            case "ArenaChanges"
                or "BlastBeat"
                or "Coffinfiller"
                or "HalfMoon"
                or "AetherlettingCone"
                or "AetherlettingCross"
                or "GravegrazerBig"
                or "GravegrazerSmall"
                or "ElectrocutionVoidzone"
                or "SanguineScratch":
            {
                var idx = 0;
                foreach (var aoe in M09SVisible(viewer, rule))
                    if (aoe.Risky)
                        yield return new($"m09s/aoe/{rule.Component}/{idx++}", rule.Component, aoe.Cast.Activation, aoe.Cast.Shape, aoe.Cast.Origin, aoe.Cast.Rotation);
                break;
            }
        }
    }

    private ulong M09SLivingPartyMask()
    {
        ulong mask = 0;
        foreach (var (slot, _) in SbExLivingParty())
            if (slot < 64) mask |= 1UL << slot;
        return mask;
    }

    private IEnumerable<BozjaDamage> M09SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "KillerVoice" when m09sKillerVoiceCaster is { Destroyed: false, Actor.Cast: not null }:
                yield return new(M09SLivingPartyMask(), DtSavCastFinish(m09sKillerVoiceCaster), "Raidwide");
                break;
            case "SadisticScreech" when m09sSadisticScreechCaster is { Destroyed: false, Actor.Cast: not null }:
                yield return new(M09SLivingPartyMask(), DtSavCastFinish(m09sSadisticScreechCaster), "Raidwide");
                break;
            case "CurseOfTheBombpyre":
                foreach (var d in EwExUniformStackSpreadDamage([], m09sBombpyreSpreads)) yield return d;
                break;
            case "BrutalRain":
                foreach (var d in EwExUniformStackSpreadDamage(m09sBrutalStacks, [])) yield return d;
                break;
            case "CrowdKill" when m09sCrowdKillAct != default:
                yield return new(M09SLivingPartyMask(), m09sCrowdKillAct, "Raidwide");
                break;
            case "FinaleFatale" when m09sFinaleFataleAct != default:
                yield return new(M09SLivingPartyMask(), m09sFinaleFataleAct, "Raidwide");
                break;
            case "InsatiableThirst" when m09sInsatiableThirstAct != default:
                yield return new(M09SLivingPartyMask(), m09sInsatiableThirstAct, "Raidwide");
                break;
            case "Plummet":
                foreach (var d in DtSavTowerDamage(m09sPlummetTowers)) yield return d;
                break;
            case "BloodyBondage":
                foreach (var d in DtSavTowerDamage(m09sBloodyTowers)) yield return d;
                break;
            case "UltrasonicSpreadTank":
                foreach (var d in EwExBaitDamage(m09sUltraTankBaits, false, null)) yield return d;
                break;
            case "UltrasonicSpreadRest":
                foreach (var d in EwExBaitDamage(m09sUltraRestBaits, false, null)) yield return d;
                break;
            case "UltrasonicAmp":
                foreach (var d in EwExBaitDamage(m09sUltraAmpBaits, false, null)) yield return d;
                break;
            case "BloodyBondageUndeadDeathmatch":
                foreach (var d in DtSavTowerDamage(m09sDeathmatchTowers)) yield return d;
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M09SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Hardcore":
                foreach (var o in EwExBaitOutlines(viewer, rule, m09sHardcoreBaits, true)) yield return o;
                break;
            case "BombpyreRing" when m09sRingStart != default && Primary != null:
                yield return (SbExMakeCast(rule, Primary, new CircleTemplate(m09sRingRadius), Center, 0f, default), false);
                break;
            case "CurseOfTheBombpyre":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m09sBombpyreSpreads)) yield return o;
                break;
            case "BrutalRain":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m09sBrutalStacks, [])) yield return o;
                break;
            case "AetherlettingPuddle":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m09sAetherPuddles)) yield return o;
                break;
            case "Plummet":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m09sPlummetTowers)) yield return o;
                break;
            case "BloodyBondage":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m09sBloodyTowers)) yield return o;
                break;
            case "UltrasonicSpreadTank":
                foreach (var o in EwExBaitOutlines(viewer, rule, m09sUltraTankBaits, false)) yield return o;
                break;
            case "UltrasonicSpreadRest":
                foreach (var o in EwExBaitOutlines(viewer, rule, m09sUltraRestBaits, false)) yield return o;
                break;
            case "UltrasonicAmp":
                foreach (var o in EwExBaitOutlines(viewer, rule, m09sUltraAmpBaits, false)) yield return o;
                break;
            case "BloodyBondageUndeadDeathmatch":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m09sDeathmatchTowers)) yield return o;
                break;
            case "BreakdownWing" when m09sBreakdownVamps.Count != 0 && ViewerSlot(viewer) is >= 0 and < 8 and var vSlot
                && m09sBreakdownTethers[vSlot] is { } bat:
            {
                var safe = DistanceSquared(viewer.Actor.Position, bat.Actor.Position) <= 100f;
                for (var i = 0; i < m09sBreakdownVamps.Count; ++i)
                    if (m09sBreakdownVamps[i].Actor.Actor.Id == bat.Actor.Id)
                    {
                        yield return (SbExMakeCast(rule, bat, M09SBatTetherOutline, bat.Actor.Position, 0f, default), safe);
                        break;
                    }
                break;
            }
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M09SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "BreakdownWing" && m09sBreakdownVamps.Count != 0 && ViewerSlot(viewer) is >= 0 and < 8 and var vSlot
            && m09sBreakdownTethers[vSlot] is { } bat)
            yield return (viewer.Actor.Position, bat.Actor.Position, DistanceSquared(viewer.Actor.Position, bat.Actor.Position) <= 100f);
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M09SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "CurseOfTheBombpyre":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m09sBombpyreSpreads)) yield return p;
                break;
            case "BrutalRain":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m09sBrutalStacks, [])) yield return p;
                break;
            case "AetherlettingPuddle":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m09sAetherPuddles)) yield return p;
                break;
        }
    }

    private IEnumerable<string> M09SGlobalHints(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "Hardcore" when m09sHardcoreBaits.Any(b => !b.Source.Actor.Dead):
                yield return "Tankbuster cleave";
                break;
            case "KillerVoice" when m09sKillerVoiceCaster != null:
            case "SadisticScreech" when m09sSadisticScreechCaster != null:
            case "CrowdKill" when m09sCrowdKillAct != default:
            case "FinaleFatale" when m09sFinaleFataleAct != default:
            case "InsatiableThirst" when m09sInsatiableThirstAct != default:
                yield return "Raidwide";
                break;
        }
    }
}
