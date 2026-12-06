using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.Geometry;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate M06SColorRiotCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate M06SStyleCircle = new CircleTemplate(15f);
    private static readonly GeometryTemplate M06SStyleCircleBig = new CircleTemplate(30f);
    private static readonly GeometryTemplate M06SStyleCone = new FanTemplate(50f, 100f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M06SQuicksandCircle = new CircleTemplate(23f);
    private static readonly GeometryTemplate M06SQuicksandCircleInv = new DonutTemplate(23f, 200f);
    private static readonly GeometryTemplate M06SPuddingGrafCircle = new CircleTemplate(6f);
    private static readonly GeometryTemplate M06SWaterVoidzoneCircle = new CircleTemplate(9f);
    private static readonly GeometryTemplate M06SWaterBaitCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate M06SHighlightCircle = new CircleTemplate(21f);
    private static readonly GeometryTemplate M06SLightningStormCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate M06SMoussacreCone = new FanTemplate(60f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M06SMousseDripVoidCircle = new CircleTemplate(5f);

    // Counters
    internal int m06sSprayPain1Casts;
    internal int m06sSprayPain2Casts;
    internal int m06sLightningBoltCasts;
    internal int m06sTasteAoeCasts;

    // ColorRiot
    private bool? m06sWarmClose;
    private DateTime m06sColorRiotAct;
    private ulong m06sWarmPlayers;
    private ulong m06sCoolPlayers;
    internal int m06sColorRiotCasts;

    // Wingmark / ColorClash / SingleDoubleStyle1
    private DateTime m06sWingmarkAct;
    private ulong m06sWingmarkMask;
    internal ulong m06sStunMask;
    private bool? m06sPartnerStack;
    private DateTime m06sColorClashAct;
    internal readonly List<EwExStackEntry> m06sColorClashStacks = [];
    internal readonly List<BozjaCast> m06sStyleAoes = [];
    internal int m06sStyleCasts;

    // StickyMousse / Sweltering / HeatingBurningUp
    internal readonly List<EwExSpreadEntry> m06sStickySpreads = [];
    internal readonly List<EwExStackEntry> m06sStickyStacks = [];
    internal int m06sStickyCasts;
    internal ulong m06sSwelteringMask;
    private readonly (BozjaActor? Actor, DateTime ExpireAt)[] m06sHeatDefamations = new (BozjaActor?, DateTime)[8];
    private (BozjaActor Actor, DateTime ExpireAt)? m06sHeatPendingStack;
    private ulong m06sHeatDefStatus;
    private readonly List<EwExSpreadEntry> m06sHeatSpreads = [];
    private readonly List<EwExStackEntry> m06sHeatStacks = [];
    internal int m06sHeatBurnCasts;

    // Quicksand / PaintBomb / HeavenBomb / PuddingGraf
    internal BozjaCast? m06sQuicksandAoe;
    internal ulong m06sPaintBombTargets;
    private ulong m06sHeavenBombTargets;
    private readonly List<EwExSpreadEntry> m06sPuddingGrafSpreads = [];
    internal int m06sPuddingGrafFinished;

    // Adds / WaterIII / ManxomeWindersnatch / OreRigato
    internal int m06sCountMu;
    internal int m06sCountYan;
    internal int m06sCountFeatherRay;
    internal int m06sCountJabberwock;
    internal int m06sCountGimmeCat;
    private int m06sAddsPhase = 1;
    private DateTime? m06sOreRigatoAct;
    private readonly List<(BozjaActor Source, BozjaActor Target, DateTime Activation)> m06sWaterTethers = [];
    private readonly List<(Vector3 Pos, DateTime SpawnAt)> m06sWaterPredVoidzones = [];
    private BozjaActor? m06sManxomeTarget;
    private BozjaActor? m06sManxomeCaster;
    private DateTime m06sManxomeAct;

    // ArenaChanges / TasteOfThunderFire / Highlightning / LightningStorm
    private bool m06sArenaActive;
    private bool m06sArenaRisky = true;
    private bool m06sArenaSafeColor;
    internal bool m06sDangerousRiver;
    internal bool m06sDangerousLava;
    private BozjaCast? m06sArenaAoe;
    private readonly List<EwExStackEntry> m06sTasteStacks = [];
    private readonly List<EwExSpreadEntry> m06sTasteSpreads = [];
    internal int m06sTasteCasts;
    internal BozjaCast? m06sHighlightAoe;
    private Vector3 m06sHighlightLastPos;
    private bool m06sHighlightActive;
    private DateTime m06sHighlightNextAct;
    internal int m06sHighlightningCasts;
    private readonly List<(BozjaActor Target, DateTime Activation)> m06sStormIconTargets = [];
    internal int m06sLightningStormCasts;
    private ulong m06sStormHintTargets;
    private ClipperPolygon? m06sStormRiskPoly;
    private DateTime m06sStormHintAct;
    internal int m06sLightningHintCasts;

    // PuddingParty / Moussacre / MousseDrip
    internal int m06sPuddingPartyCasts;
    private readonly List<EwExStackEntry> m06sPuddingPartyStacks = [];
    private DateTime m06sMoussacreAct;
    internal int m06sMoussacreCasts;
    internal readonly List<EwExStackEntry> m06sMousseDripStacks = [];
    internal int m06sMousseDripCasts;
    private readonly List<(Vector3 Pos, DateTime SpawnAt)> m06sMoussePredVoidzones = [];
    internal readonly List<DtSavTower> m06sMousseDripTowers = [];

    internal int m06sAddsActiveCount => Actors.Values.Count(a => !a.Destroyed && a.Actor.Targetable
        && a.Actor.Oid is 0x47A7u or 0x47A8u or 0x47AAu or 0x47ABu or 0x47A9u);

    internal IEnumerable<BozjaActor> M06SDrawAdds()
        => Actors.Values.Where(a => !a.Destroyed
            && a.Actor.Oid is 0x47A9u or 0x47AAu or 0x47A7u or 0x47ABu or 0x47A8u);

    internal bool M06SWantJump(BozjaActor viewer)
        => IsM06SSugarRiot && Active && m06sArenaActive
            && SugarNormalArena.IntersectJumpEdge(viewer.Actor.Position, viewer.PrevPosition);

    internal int? M06STargetPriority(ReplayActorState actor)
    {
        if (!DtSavHas("Adds")) return null;
        // Default M06SSugarRiotConfig: EnablePriorityList = true, AddsPriorityOrder = [15, 14, ..., 0]
        Span<int> priorities = stackalloc int[9];
        for (var i = 0; i < 16; ++i)
        {
            var e = 15 - i;
            var prio = 15 - i;
            switch (e)
            {
                case 0: priorities[0] = prio; break;
                case 1 when m06sAddsPhase == 1: priorities[1] = prio; break;
                case 2 when m06sAddsPhase <= 2: priorities[2] = prio; break;
                case 3 when m06sAddsPhase <= 2: priorities[3] = prio; break;
                case 4 when m06sAddsPhase is >= 2 and not 4: priorities[1] = prio; break;
                case 5: priorities[4] = prio; break;
                case 6: priorities[5] = prio; break;
                case 7 when m06sAddsPhase == 3: priorities[2] = prio; break;
                case 8 when m06sAddsPhase == 3: priorities[3] = prio; break;
                case 9 when m06sAddsPhase == 3: priorities[6] = prio; break;
                case 10: priorities[7] = prio; break;
                case 11: priorities[8] = prio; break;
                case 12 when m06sAddsPhase == 4: priorities[1] = prio; break;
                case 13 when m06sAddsPhase == 4: priorities[3] = prio; break;
                case 14 when m06sAddsPhase == 4: priorities[6] = prio; break;
                case 15 when m06sAddsPhase == 4: priorities[2] = prio; break;
            }
        }
        static bool Near(Vector3 pos, float x, float z)
        {
            var dx = pos.X - x;
            var dz = pos.Z - z;
            return dx * dx + dz * dz <= 1f;
        }
        return actor.Oid switch
        {
            0x47A9u => priorities[6],
            0x47ABu => priorities[3],
            0x47AAu when Near(actor.Position, 90f, 95f) => priorities[4],
            0x47AAu when Near(actor.Position, 110f, 95f) => priorities[5],
            0x47AAu when Near(actor.Position, 90f, 105f) => priorities[7],
            0x47AAu when Near(actor.Position, 110f, 105f) => priorities[8],
            0x47A7u => priorities[1],
            0x47A8u => priorities[2],
            0x479Fu => priorities[0],
            _ => 0
        };
    }

    private void ClearM06S()
    {
        m06sSprayPain1Casts = 0;
        m06sSprayPain2Casts = 0;
        m06sLightningBoltCasts = 0;
        m06sTasteAoeCasts = 0;

        ClearM06SRule("ColorRiot");
        ClearM06SRule("Wingmark");
        ClearM06SRule("ColorClash");
        ClearM06SRule("SingleDoubleStyle1");
        ClearM06SRule("StickyMousse");
        ClearM06SRule("Sweltering");
        ClearM06SRule("HeatingBurningUp");
        ClearM06SRule("Quicksand");
        ClearM06SRule("QuicksandDoubleStylePaintBomb");
        ClearM06SRule("QuicksandDoubleStyleHeavenBomb");
        ClearM06SRule("PuddingGraf");
        ClearM06SRule("Adds");
        ClearM06SRule("OreRigato");
        ClearM06SRule("WaterIIIBait");
        ClearM06SRule("WaterIIIVoidzone");
        ClearM06SRule("ManxomeWindersnatch");
        ClearM06SRule("ArenaChanges");
        ClearM06SRule("TasteOfThunderFire");
        ClearM06SRule("Highlightning");
        ClearM06SRule("LightningStorm");
        ClearM06SRule("LightningStormHint");
        ClearM06SRule("PuddingParty");
        ClearM06SRule("Moussacre");
        ClearM06SRule("MousseDripStack");
        ClearM06SRule("MousseDripVoidzone");
        ClearM06SRule("MousseDripTowers");
    }

    private void ClearM06SRule(string name)
    {
        switch (name)
        {
            case "SprayPain1": m06sSprayPain1Casts = 0; break;
            case "SprayPain2": m06sSprayPain2Casts = 0; break;
            case "LightningBolt": m06sLightningBoltCasts = 0; break;
            case "TasteOfThunderAOE": m06sTasteAoeCasts = 0; break;
            case "ColorRiot":
                m06sWarmClose = null;
                m06sColorRiotAct = default;
                m06sWarmPlayers = 0;
                m06sCoolPlayers = 0;
                m06sColorRiotCasts = 0;
                break;
            case "Wingmark":
                m06sWingmarkAct = default;
                m06sWingmarkMask = 0;
                m06sStunMask = 0;
                break;
            case "ColorClash":
                m06sPartnerStack = null;
                m06sColorClashAct = default;
                m06sColorClashStacks.Clear();
                break;
            case "SingleDoubleStyle1":
                m06sStyleAoes.Clear();
                m06sStyleCasts = 0;
                break;
            case "StickyMousse":
                m06sStickySpreads.Clear();
                m06sStickyStacks.Clear();
                m06sStickyCasts = 0;
                break;
            case "Sweltering":
                m06sSwelteringMask = 0;
                break;
            case "HeatingBurningUp":
                Array.Clear(m06sHeatDefamations);
                m06sHeatPendingStack = null;
                m06sHeatDefStatus = 0;
                m06sHeatSpreads.Clear();
                m06sHeatStacks.Clear();
                m06sHeatBurnCasts = 0;
                break;
            case "Quicksand":
                m06sQuicksandAoe = null;
                break;
            case "QuicksandDoubleStylePaintBomb":
                m06sPaintBombTargets = 0;
                break;
            case "QuicksandDoubleStyleHeavenBomb":
                m06sHeavenBombTargets = 0;
                break;
            case "PuddingGraf":
                m06sPuddingGrafSpreads.Clear();
                m06sPuddingGrafFinished = 0;
                break;
            case "Adds":
                m06sCountMu = 0;
                m06sCountYan = 0;
                m06sCountFeatherRay = 0;
                m06sCountJabberwock = 0;
                m06sCountGimmeCat = 0;
                m06sAddsPhase = 1;
                break;
            case "OreRigato":
                m06sOreRigatoAct = null;
                break;
            case "WaterIIIBait":
                m06sWaterTethers.Clear();
                break;
            case "WaterIIIVoidzone":
                m06sWaterPredVoidzones.Clear();
                break;
            case "ManxomeWindersnatch":
                m06sManxomeTarget = null;
                m06sManxomeCaster = null;
                m06sManxomeAct = default;
                break;
            case "ArenaChanges":
                m06sArenaActive = false;
                m06sArenaRisky = true;
                m06sArenaSafeColor = false;
                m06sDangerousRiver = false;
                m06sDangerousLava = false;
                m06sArenaAoe = null;
                break;
            case "TasteOfThunderFire":
                m06sTasteStacks.Clear();
                m06sTasteSpreads.Clear();
                m06sTasteCasts = 0;
                break;
            case "Highlightning":
                m06sHighlightAoe = null;
                m06sHighlightLastPos = default;
                m06sHighlightActive = false;
                m06sHighlightNextAct = default;
                m06sHighlightningCasts = 0;
                break;
            case "LightningStorm":
                m06sStormIconTargets.Clear();
                m06sLightningStormCasts = 0;
                break;
            case "LightningStormHint":
                m06sStormHintTargets = 0;
                m06sStormRiskPoly = null;
                m06sStormHintAct = default;
                m06sLightningHintCasts = 0;
                break;
            case "PuddingParty":
                m06sPuddingPartyCasts = 0;
                m06sPuddingPartyStacks.Clear();
                break;
            case "Moussacre":
                m06sMoussacreAct = default;
                m06sMoussacreCasts = 0;
                break;
            case "MousseDripStack":
                m06sMousseDripStacks.Clear();
                m06sMousseDripCasts = 0;
                break;
            case "MousseDripVoidzone":
                m06sMoussePredVoidzones.Clear();
                break;
            case "MousseDripTowers":
                m06sMousseDripTowers.Clear();
                break;
        }
    }

    private void ReplayM06SRule(BozjaRule rule) { }

    private void UpdateM06S()
    {
        if (DtSavHas("HeatingBurningUp") && (m06sHeatSpreads.Count < 2 || m06sHeatStacks.Count == 0))
        {
            ulong forbidden = 0;
            var act = Now.AddSeconds(8d);
            for (var i = 0; i < 8; ++i)
            {
                var bit = 1UL << i;
                if ((m06sHeatDefStatus & bit) == 0) continue;
                var def = m06sHeatDefamations[i];
                if (def.Actor != null && Math.Max(0d, (def.ExpireAt - Now).TotalSeconds) < 8d)
                {
                    m06sHeatSpreads.Add(new(def.Actor, 15f, act));
                    forbidden |= bit;
                    m06sHeatDefStatus &= ~bit;
                }
            }
            if (m06sHeatPendingStack is { } st && Math.Max(0d, (st.ExpireAt - Now).TotalSeconds) < 8d)
            {
                m06sHeatPendingStack = null;
                m06sHeatStacks.Add(new(st.Actor, 6f, act, 6, 6, forbidden));
            }
        }

        if (DtSavHas("ManxomeWindersnatch") && m06sManxomeTarget != null && m06sManxomeCaster != null
            && (m06sManxomeTarget.Actor.Dead || m06sManxomeCaster.Actor.Dead))
        {
            m06sManxomeTarget = null;
            m06sManxomeCaster = null;
            m06sManxomeAct = default;
        }

        if (DtSavHas("Highlightning") && m06sHighlightActive && m06sHighlightAoe == null)
        {
            var tempest = Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x47A3u);
            if (tempest != null)
            {
                var dx = tempest.Actor.Position.X - m06sHighlightLastPos.X;
                var dz = tempest.Actor.Position.Z - m06sHighlightLastPos.Z;
                var angle = (int)(MathF.Atan2(dx, dz) / MathConstants.DegToRad);
                if (angle != 0)
                {
                    Vector3 next = angle switch
                    {
                        -149 or -150 or -90 => new(87f, 0f, 92f),
                        90 or 146 or 147 => new(115f, 0f, 92f),
                        >= -35 and <= -32 or 28 or 29 => new(100f, 0f, 115f),
                        _ => default
                    };
                    if (next != default)
                    {
                        m06sHighlightAoe = SbExMakeCast(DtSavRule("Highlightning")!, tempest, M06SHighlightCircle,
                            DungeonEncounter.QuantizedDungeonPosition(next), 0f, m06sHighlightNextAct);
                        M06SUpdateStormHint();
                    }
                }
            }
        }

        if (DtSavHas("MousseDripStack") && m06sMousseDripStacks.Count != 0)
        {
            for (var i = m06sMousseDripStacks.Count - 1; i >= 0; --i)
                if (m06sMousseDripStacks[i].Target.Actor.Dead || m06sMousseDripStacks[i].Target.Destroyed)
                    m06sMousseDripStacks.RemoveAt(i);
        }

        if (DtSavHas("WaterIIIVoidzone") && m06sWaterPredVoidzones.Count != 0)
        {
            foreach (var z in M06SLiveVoidzones(0x1EBD91u))
                for (var i = 0; i < m06sWaterPredVoidzones.Count; ++i)
                    if (SbExInCircle(m06sWaterPredVoidzones[i].Pos, z.Actor.Position, 2f))
                    {
                        m06sWaterPredVoidzones.RemoveAt(i);
                        break;
                    }
        }

        if (DtSavHas("MousseDripVoidzone") && m06sMoussePredVoidzones.Count != 0)
        {
            foreach (var z in M06SLiveVoidzones(0x1EBD92u))
                for (var i = 0; i < m06sMoussePredVoidzones.Count; ++i)
                    if (SbExInCircle(m06sMoussePredVoidzones[i].Pos, z.Actor.Position, 2f))
                    {
                        m06sMoussePredVoidzones.RemoveAt(i);
                        break;
                    }
        }
    }

    private void M06SActorCreated(BozjaActor actor)
    {
        if (DtSavHas("Highlightning") && actor.Actor.Oid == 0x47A3u)
        {
            m06sHighlightActive = true;
            m06sHighlightAoe = SbExMakeCast(DtSavRule("Highlightning")!, actor, M06SHighlightCircle,
                DungeonEncounter.QuantizedDungeonPosition(actor.Actor.Position), 0f, Now.AddSeconds(6.7d));
        }
    }

    private bool StartM06S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "ColorRiot" when spell.ActionId is 42641u or 42642u:
                m06sWarmClose = spell.ActionId == 42642u;
                m06sColorRiotAct = Now.AddSeconds(7.1d);
                return true;
            case "ColorClash" when spell.ActionId is 42637u or 42635u:
                m06sPartnerStack = spell.ActionId == 42637u;
                m06sColorClashAct = Now.AddSeconds(21.1d);
                return true;
            case "StickyMousse" when spell.ActionId == 42645u:
                var smAct = DtSavCastFinish(actor, 0.8d);
                foreach (var (_, p) in SbExLivingParty())
                    if (!EwExTank(p))
                        m06sStickySpreads.Add(new(p, 4f, smAct));
                return true;
            case "PuddingGraf" when spell.ActionId == 42678u:
                if (Actors.TryGetValue(spell.TargetId, out var pgTarg) && !pgTarg.Destroyed)
                    m06sPuddingGrafSpreads.Add(new(pgTarg, 6f, DtSavCastFinish(actor)));
                return true;
            case "OreRigato" when spell.ActionId == 42668u:
                m06sOreRigatoAct = DtSavCastFinish(actor);
                return true;
            case "ArenaChanges":
                if (spell.ActionId == 42631u)
                {
                    m06sArenaSafeColor = true;
                    m06sArenaRisky = false;
                    m06sArenaAoe = SbExMakeCast(rule, actor, new SugarRiverTemplate(SugarNormalArena.DefaultCenter, true),
                        SugarNormalArena.DefaultCenter, 0f, DtSavCastFinish(actor, 4.2d));
                }
                else if (spell.ActionId == 42633u)
                {
                    m06sArenaSafeColor = false;
                    m06sArenaAoe = SbExMakeCast(rule, actor, new SugarRiverTemplate(SugarNormalArena.DefaultCenter, false),
                        SugarNormalArena.DefaultCenter, 0f, DtSavCastFinish(actor, 4.2d));
                }
                return true;
            case "TasteOfThunderFire":
                if (spell.ActionId == 42631u)
                {
                    var act = DtSavCastFinish(actor, 4.2d);
                    foreach (var (_, p) in SbExLivingParty())
                        if (EwExHealer(p))
                            m06sTasteStacks.Add(new(p, 6f, act, 4, 4, 0UL));
                }
                else if (spell.ActionId == 42633u)
                {
                    var act = DtSavCastFinish(actor, 4.2d);
                    foreach (var (_, p) in SbExLivingParty())
                        m06sTasteSpreads.Add(new(p, 6f, act));
                }
                return true;
            case "Moussacre" when spell.ActionId == 42682u:
                m06sMoussacreAct = DtSavCastFinish(actor, 0.7f);
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private bool FinishM06S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "SingleDoubleStyle1" when spell.ActionId is 42619u or 42617u or 42628u or 42630u or 42629u:
                m06sStyleAoes.Clear();
                ++m06sStyleCasts;
                return true;
            case "PuddingGraf" when spell.ActionId == 42678u:
                if (Actors.TryGetValue(spell.TargetId, out var pgTarg))
                    m06sPuddingGrafSpreads.RemoveAll(s => ReferenceEquals(s.Target, pgTarg));
                ++m06sPuddingGrafFinished;
                return true;
            case "OreRigato" when spell.ActionId == 42668u:
                m06sOreRigatoAct = null;
                return true;
            case "ArenaChanges" when spell.ActionId is 42632u or 42634u:
                m06sArenaAoe = null;
                return true;
            case "Highlightning" when spell.ActionId == 42651u:
                m06sHighlightAoe = null;
                if (++m06sHighlightningCasts == 5) m06sHighlightActive = false;
                m06sHighlightNextAct = Now.AddSeconds(10.6d);
                m06sHighlightLastPos = actor.Actor.Position;
                return true;
            default:
                return rule.Kind == BozjaRuleKind.Artillery;
        }
    }

    private void M06SEffect(BozjaActor caster, uint action, ulong target, Vector3? point)
    {
        if (action == 42657u && DtSavHas("SprayPain1")) ++m06sSprayPain1Casts;
        if (action == 39468u && DtSavHas("SprayPain2")) ++m06sSprayPain2Casts;
        if (action == 42650u && DtSavHas("LightningBolt")) ++m06sLightningBoltCasts;
        if (action == 42653u && DtSavHas("TasteOfThunderAOE")) ++m06sTasteAoeCasts;

        if (DtSavHas("ColorRiot") && action is 42644u or 42643u)
        {
            m06sWarmClose = null;
            ++m06sColorRiotCasts;
        }

        if (DtSavHas("ColorClash") && action is 42639u or 42640u)
        {
            m06sPartnerStack = null;
            m06sColorClashStacks.Clear();
        }

        if (DtSavHas("StickyMousse"))
        {
            if (action == 42646u)
            {
                m06sStickySpreads.Clear();
                if (Actors.TryGetValue(target, out var stTarget) && !stTarget.Destroyed)
                    m06sStickyStacks.Add(new(stTarget, 4f, Now.AddSeconds(6d), 4, 4, 0UL));
            }
            else if (action == 42647u)
            {
                ++m06sStickyCasts;
            }
        }

        if (DtSavHas("HeatingBurningUp") && action is 42658u or 39469u)
        {
            ++m06sHeatBurnCasts;
            m06sHeatStacks.Clear();
            m06sHeatSpreads.Clear();
        }

        if (DtSavHas("WaterIIIBait") && action == 42671u)
            m06sWaterTethers.RemoveAll(t => ReferenceEquals(t.Source, caster));

        if (DtSavHas("WaterIIIVoidzone") && action == 42671u)
        {
            var pos = Actors.TryGetValue(target, out var wt) ? wt.Actor.Position : (point ?? caster.Actor.Position);
            m06sWaterPredVoidzones.Add((pos, Now.AddSeconds(1.6f)));
        }

        if (DtSavHas("ManxomeWindersnatch") && action == 42669u)
        {
            m06sManxomeTarget = null;
            m06sManxomeCaster = null;
            m06sManxomeAct = default;
        }

        if (DtSavHas("TasteOfThunderFire") && action is 42632u or 42634u)
        {
            ++m06sTasteCasts;
            m06sTasteStacks.Clear();
            m06sTasteSpreads.Clear();
        }

        if (DtSavHas("LightningStorm") && action == 42654u)
        {
            ++m06sLightningStormCasts;
            m06sStormIconTargets.Clear();
        }

        if (DtSavHas("LightningStormHint") && action is 42655u or 42656u)
        {
            m06sStormRiskPoly = null;
            m06sStormHintTargets = 0;
            m06sLightningHintCasts += action == 42656u ? 2 : 1;
        }

        if (DtSavHas("PuddingParty") && action == 42681u)
            ++m06sPuddingPartyCasts;

        if (DtSavHas("Moussacre") && action == 42683u)
        {
            ++m06sMoussacreCasts;
            m06sMoussacreAct = default;
        }

        if (DtSavHas("MousseDripStack") && action == 42680u && ++m06sMousseDripCasts == 8)
            m06sMousseDripStacks.Clear();

        if (DtSavHas("MousseDripVoidzone") && action == 42680u)
        {
            var pos = Actors.TryGetValue(target, out var md) ? md.Actor.Position : (point ?? caster.Actor.Position);
            m06sMoussePredVoidzones.Add((pos, Now.AddSeconds(1.4f)));
        }

        if (DtSavHas("MousseDripTowers") && action == 42659u)
            m06sMousseDripTowers.Clear();
    }

    private void M06SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        bool Want(string name) => DtSavHas(name) && (onlyRule == null || onlyRule.Component == name);
        var slot = SbExSlot(actor);

        if (Want("ColorRiot") && slot is >= 0 and < 64)
        {
            if (status.Id == 4452u)
            {
                if (gain) m06sCoolPlayers |= 1UL << slot;
                else m06sCoolPlayers &= ~(1UL << slot);
            }
            else if (status.Id == 4451u)
            {
                if (gain) m06sWarmPlayers |= 1UL << slot;
                else m06sWarmPlayers &= ~(1UL << slot);
            }
        }

        if (Want("Wingmark") && slot is >= 0 and < 64)
        {
            if (status.Id == 4450u)
            {
                if (gain)
                {
                    m06sWingmarkAct = status.ExpiresAt;
                    m06sWingmarkMask |= 1UL << slot;
                }
                else m06sWingmarkMask &= ~(1UL << slot);
            }
            else if (status.Id == 4163u)
            {
                if (gain) m06sStunMask |= 1UL << slot;
                else m06sStunMask &= ~(1UL << slot);
            }
        }

        if (Want("ColorClash") && gain && status.Id == 4163u && m06sColorClashStacks.Count == 0 && m06sPartnerStack is bool partner)
        {
            foreach (var (_, p) in SbExLivingParty())
                if (partner ? EwExSupport(p) : EwExHealer(p))
                    m06sColorClashStacks.Add(new(p, 6f, m06sColorClashAct, partner ? 2 : 4, partner ? 2 : 4, 0UL));
        }

        if (Want("Sweltering") && status.Id == 4449u && slot is >= 0 and < 64)
        {
            if (gain) m06sSwelteringMask |= 1UL << slot;
            else m06sSwelteringMask &= ~(1UL << slot);
        }

        if (Want("HeatingBurningUp") && gain)
        {
            if (status.Id == 4454u && slot is >= 0 and < 8)
            {
                m06sHeatDefStatus |= 1UL << slot;
                m06sHeatDefamations[slot] = (actor, status.ExpiresAt);
            }
            else if (status.Id == 4448u)
            {
                m06sHeatPendingStack = (actor, status.ExpiresAt);
            }
        }
    }

    private void M06SIcon(BozjaActor actor, uint icon, ulong targetId)
    {
        if (DtSavHas("ManxomeWindersnatch") && icon == 23u)
        {
            var jabb = Actors.Values.FirstOrDefault(a => !a.Destroyed && !a.Actor.Dead && a.Actor.Oid == 0x47A9u);
            if (jabb != null && Actors.TryGetValue(targetId, out var targ) && !targ.Destroyed)
            {
                m06sManxomeTarget = targ;
                m06sManxomeCaster = jabb;
                m06sManxomeAct = Now.AddSeconds(5d);
            }
        }

        if (DtSavHas("LightningStorm") && icon == 602u)
            m06sStormIconTargets.Add((actor, Now.AddSeconds(9.1f)));

        if (DtSavHas("LightningStormHint") && icon == 602u && SbExSlot(actor) is >= 0 and < 64 and var sSlot)
        {
            m06sStormHintTargets |= 1UL << sSlot;
            if (m06sStormRiskPoly == null) M06SUpdateStormHint();
        }

        if (DtSavHas("PuddingParty") && icon == 305u)
            m06sPuddingPartyStacks.Add(new(actor, 6f, Now.AddSeconds(5.1d), 8, 8, 0UL));

        if (DtSavHas("MousseDripStack") && icon == 316u)
            m06sMousseDripStacks.Add(new(actor, 5f, Now.AddSeconds(5.1d), 4, 4, 0UL));
    }

    private void M06STether(BozjaActor source, (uint Id, ulong Target) tether, bool cancel, BozjaRule? onlyRule)
    {
        bool Want(string name) => DtSavHas(name) && (onlyRule == null || onlyRule.Component == name);

        if (!cancel && Want("SingleDoubleStyle1") && tether.Id is 319u or 320u && DtSavRule("SingleDoubleStyle1") is { } styleRule)
        {
            var (sin, cos) = MathF.SinCos(source.Actor.Rotation);
            switch (source.Actor.Oid)
            {
                case 0x47A0u:
                    m06sStyleAoes.Add(SbExMakeCast(styleRule, source, M06SStyleCircle,
                        DungeonEncounter.QuantizedDungeonPosition(source.Actor.Position), 0f, Now.AddSeconds(13.1d)));
                    break;
                case 0x47A1u:
                    m06sStyleAoes.Add(SbExMakeCast(styleRule, source, M06SStyleCircle,
                        DungeonEncounter.QuantizedDungeonPosition(source.Actor.Position + new Vector3(16f * sin, 0f, 16f * cos)), 0f, Now.AddSeconds(13.1d)));
                    break;
                case 0x47A2u:
                    var srcPos = source.Actor.Position;
                    var endPos = DungeonEncounter.QuantizedDungeonPosition(srcPos + new Vector3(60f * sin, 0f, 60f * cos));
                    var dx = endPos.X - srcPos.X;
                    var dz = endPos.Z - srcPos.Z;
                    var len = MathF.Sqrt(dx * dx + dz * dz);
                    var rot = DtSavAngleFromDir(dx, dz);
                    m06sStyleAoes.Add(SbExMakeCast(styleRule, source, RayRectangleTemplate.Symmetric(7f, len),
                        DungeonEncounter.QuantizedDungeonPosition(srcPos), rot, Now.AddSeconds(7.2d)));
                    break;
                case 0x47A4u:
                    m06sStyleAoes.Add(SbExMakeCast(styleRule, source, M06SStyleCone,
                        DungeonEncounter.QuantizedDungeonPosition(source.Actor.Position), source.Actor.Rotation, Now.AddSeconds(13.1d)));
                    break;
                case 0x47A5u:
                    m06sStyleAoes.Add(SbExMakeCast(styleRule, source, M06SStyleCircleBig,
                        DungeonEncounter.QuantizedDungeonPosition(source.Actor.Position), source.Actor.Rotation, Now.AddSeconds(13.1d)));
                    break;
            }
        }

        if (!cancel && Want("QuicksandDoubleStylePaintBomb") && tether.Id == 320u && SbExSlot(source) is >= 0 and < 64 and var pSlot)
            m06sPaintBombTargets |= 1UL << pSlot;

        if (!cancel && Want("QuicksandDoubleStyleHeavenBomb") && tether.Id == 319u && SbExSlot(source) is >= 0 and < 64 and var hSlot)
            m06sHeavenBombTargets |= 1UL << hSlot;

        if (Want("WaterIIIBait") && tether.Id == 17u)
        {
            if (cancel)
                m06sWaterTethers.RemoveAll(t => ReferenceEquals(t.Source, source));
            else if (source.Actor.Oid == 0x47AAu && Actors.TryGetValue(tether.Target, out var wt) && !wt.Destroyed)
                m06sWaterTethers.Add((source, wt, Now.AddSeconds(7.3f)));
        }
    }

    private void M06SActionTimeline(BozjaActor actor, ushort id)
    {
        if (id != 0x11D1) return;

        if (DtSavHas("QuicksandDoubleStylePaintBomb") && actor.Actor.Oid == 0x47A0u)
            m06sPaintBombTargets = 0;

        if (DtSavHas("QuicksandDoubleStyleHeavenBomb") && actor.Actor.Oid == 0x47A1u)
            m06sHeavenBombTargets = 0;

        if (DtSavHas("Adds"))
        {
            switch (actor.Actor.Oid)
            {
                case 0x47A7u: ++m06sCountMu; break;
                case 0x47A8u: ++m06sCountYan; break;
                case 0x47A9u: ++m06sCountJabberwock; break;
                case 0x47AAu: ++m06sCountFeatherRay; break;
                case 0x47ABu: ++m06sCountGimmeCat; break;
                default: return;
            }
            var total = m06sCountMu + m06sCountYan + m06sCountJabberwock + m06sCountFeatherRay + m06sCountGimmeCat;
            m06sAddsPhase = total switch { 8 => 2, 11 => 3, 18 => 4, _ => m06sAddsPhase };
        }
    }

    private void M06SMapEffect(byte index, uint state)
    {
        if (DtSavHas("Quicksand") && index is >= 0x1F and <= 0x23 && Primary != null)
        {
            if (state == 0x00020001u)
            {
                Vector3 pos = index switch
                {
                    0x1F => Center,
                    0x20 => new(100f, 0f, 80f),
                    0x21 => new(100f, 0f, 120f),
                    0x22 => new(120f, 0f, 100f),
                    0x23 => new(80f, 0f, 100f),
                    _ => default
                };
                if (pos != default)
                    m06sQuicksandAoe = SbExMakeCast(DtSavRule("Quicksand")!, Primary, M06SQuicksandCircle, pos, 0f, Now.AddSeconds(6d));
            }
            else if (state == 0x00080004u)
            {
                m06sQuicksandAoe = null;
            }
        }

        if (DtSavHas("ArenaChanges") && Primary != null)
        {
            if (index == 0x04)
            {
                switch (state)
                {
                    case 0x00020001u:
                        m06sArenaActive = true;
                        break;
                    case 0x00800040u:
                        m06sArenaRisky = true;
                        m06sArenaSafeColor = false;
                        m06sArenaAoe = SbExMakeCast(DtSavRule("ArenaChanges")!, Primary,
                            new SugarRiverTemplate(SugarNormalArena.DefaultCenter, false),
                            SugarNormalArena.DefaultCenter, 0f, Now.AddSeconds(7.1d));
                        break;
                    case 0x02000100u:
                        m06sArenaSafeColor = false;
                        m06sArenaAoe = SbExMakeCast(DtSavRule("ArenaChanges")!, Primary,
                            new JeunoClipperPolygonTemplate(DawntrailSavageCatalog.M06SLavaAoePoly, SugarNormalArena.DefaultCenter),
                            SugarNormalArena.DefaultCenter, 0f, Now.AddSeconds(7.1d));
                        break;
                    case 0x00200010u:
                        Arena = SugarNormalArena.River;
                        Center = SugarNormalArena.RiverCenter;
                        dtSavSampleRadius = SugarNormalArena.RiverRadius;
                        m06sArenaAoe = null;
                        m06sArenaActive = false;
                        m06sDangerousRiver = true;
                        break;
                }
            }
            else if (index == 0x05)
            {
                if (state == 0x00020001u)
                {
                    Arena = DawntrailSavageCatalog.M06SLavaArena;
                    Center = DawntrailSavageCatalog.M06SLavaCenter;
                    dtSavSampleRadius = DawntrailSavageCatalog.M06SLavaRadius;
                    m06sArenaAoe = null;
                    m06sDangerousRiver = false;
                    m06sDangerousLava = true;
                }
                else if (state == 0x00080004u)
                {
                    Arena = SugarNormalArena.Default;
                    Center = SugarNormalArena.DefaultCenter;
                    dtSavSampleRadius = 20f;
                    m06sDangerousRiver = false;
                    m06sDangerousLava = false;
                }
            }
        }

        if (DtSavHas("MousseDripTowers") && state == 0x00020001u)
        {
            Vector3? pos = index switch
            {
                0x45 => new(83f, 0f, 91f),
                0x46 => new(93f, 0f, 89f),
                0x47 => new(92f, 0f, 96f),
                0x48 => new(83f, 0f, 102f),
                0x49 => new(94f, 0f, 84f),
                0x4A => new(83f, 0f, 88f),
                0x4B => new(90f, 0f, 89f),
                0x4C => new(83f, 0f, 95f),
                0x4D => new(90f, 0f, 97.5f),
                0x4E => new(83f, 0f, 104f),
                0x4F => new(110f, 0f, 93f),
                0x50 => new(117f, 0f, 92f),
                0x51 => new(109f, 0f, 97f),
                0x52 => new(115f, 0f, 105f),
                0x53 => new(110f, 0f, 83f),
                0x54 => new(117f, 0f, 85f),
                0x55 => new(110f, 0f, 91f),
                0x56 => new(117f, 0f, 96f),
                0x57 => new(111f, 0f, 100f),
                0x58 => new(117f, 0f, 106f),
                0x59 => new(100f, 0f, 108f),
                0x5A => new(85f, 0f, 114f),
                0x5B => new(98f, 0f, 117f),
                0x5C => new(112f, 0f, 116f),
                0x5D => new(92f, 0f, 110f),
                0x5E => new(91f, 0f, 117f),
                0x5F => new(107f, 0f, 111f),
                0x60 => new(105f, 0f, 117f),
                _ => null
            };
            if (pos is Vector3 origin)
                m06sMousseDripTowers.Add(new(DungeonEncounter.QuantizedDungeonPosition(origin), 3f, 1, 1, 0UL, Now.AddSeconds(19.1d)));
        }
    }

    private void M06SUpdateStormHint()
    {
        if (m06sStormHintTargets == 0 || m06sHighlightAoe == null) return;
        var origin = m06sHighlightAoe.Origin;
        var cloudRel = DawntrailSavageCatalog.PolygonVertices(
            origin - SugarNormalArena.DefaultCenter, 21f, 10, 0f);
        m06sStormRiskPoly = DawntrailSavageCatalog.BuildCustomClipper(
            [DawntrailSavageCatalog.M06SBridgeEastRel, DawntrailSavageCatalog.M06SBridgeNorthRel, DawntrailSavageCatalog.M06SBridgeWestRel],
            [cloudRel], null, false);
        m06sStormHintAct = Now.AddSeconds(9.8d);
    }

    private (BozjaActor? Closest, BozjaActor? Furthest) M06SColorRiotTargets()
    {
        if (Primary == null) return (null, null);
        BozjaActor? closest = null;
        BozjaActor? furthest = null;
        var minSq = float.MaxValue;
        var maxSq = float.MinValue;
        foreach (var (_, p) in SbExLivingParty())
        {
            var sq = DistanceSquared(p.Actor.Position, Primary.Actor.Position);
            if (sq < minSq) { minSq = sq; closest = p; }
            if (sq > maxSq) { maxSq = sq; furthest = p; }
        }
        return (closest, furthest);
    }

    private List<EwExBait> M06SBuildColorRiotBaits()
    {
        var list = new List<EwExBait>(2);
        if (m06sWarmClose == null || Primary == null) return list;
        var (c, f) = M06SColorRiotTargets();
        if (c != null) list.Add(new(Primary, c, M06SColorRiotCircle, m06sColorRiotAct));
        if (f != null) list.Add(new(Primary, f, M06SColorRiotCircle, m06sColorRiotAct));
        return list;
    }

    private List<EwExBait> M06SBuildWaterBaits()
    {
        var list = new List<EwExBait>(m06sWaterTethers.Count);
        for (var i = 0; i < m06sWaterTethers.Count; ++i)
            list.Add(new(m06sWaterTethers[i].Source, m06sWaterTethers[i].Target, M06SWaterBaitCircle, m06sWaterTethers[i].Activation));
        return list;
    }

    private List<EwExBait> M06SBuildStormBaits()
    {
        var list = new List<EwExBait>(m06sStormIconTargets.Count);
        if (Primary == null) return list;
        for (var i = 0; i < m06sStormIconTargets.Count; ++i)
            list.Add(new(Primary, m06sStormIconTargets[i].Target, M06SLightningStormCircle, m06sStormIconTargets[i].Activation));
        return list;
    }

    private List<EwExBait> M06SBuildMoussacreBaits()
    {
        var list = new List<EwExBait>(4);
        if (m06sMoussacreAct == default || Primary == null) return list;
        foreach (var (_, p) in SbExLivingParty().OrderBy(x => DistanceSquared(x.Actor.Actor.Position, Primary.Actor.Position)).Take(4))
            list.Add(new(Primary, p, M06SMoussacreCone, m06sMoussacreAct));
        return list;
    }

    private IEnumerable<BozjaActor> M06SLiveVoidzones(uint oid)
        => Actors.Values.Where(a => !a.Destroyed && a.Actor.Oid == oid && a.Actor.EventState != 7).OrderBy(a => a.BirthOrder);

    private Vector3 M06SStopAfterWallEnd(Vector3 start, float rot, float dist)
    {
        var (sin, cos) = MathF.SinCos(rot);
        var step = new Vector3(sin * 0.5f, 0f, cos * 0.5f);
        var steps = (int)MathF.Floor(dist / 0.5f);
        var pos = start;
        for (var i = 0; i < steps; ++i)
        {
            var next = pos + step;
            if (!Arena.Contains(next, 0f)) return next;
            pos = next;
        }
        return start + new Vector3(sin * dist, 0f, cos * dist);
    }

    private IEnumerable<BozjaAoe> M06SVisible(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "ColorRiot":
                foreach (var a in EwExBaitVisible(viewer, rule, M06SBuildColorRiotBaits(), true, alwaysDrawOtherBaits: true))
                    yield return a;
                break;
            case "SingleDoubleStyle1":
                for (var i = 0; i < m06sStyleAoes.Count; ++i)
                    yield return new(m06sStyleAoes[i], false);
                break;
            case "Quicksand" when m06sQuicksandAoe != null:
                var anyBaits = m06sHeavenBombTargets != 0 || m06sPaintBombTargets != 0;
                if (!anyBaits || (vSlot is >= 0 and < 64 && (m06sHeavenBombTargets & (1UL << vSlot)) != 0))
                    yield return new(m06sQuicksandAoe, false);
                else if (vSlot is >= 0 and < 64 && (m06sPaintBombTargets & (1UL << vSlot)) != 0)
                    yield return new(m06sQuicksandAoe with { ShapeOverride = M06SQuicksandCircleInv }, false, Risky: false, SafeColor: true);
                break;
            case "WaterIIIBait":
                foreach (var a in EwExBaitVisible(viewer, rule, M06SBuildWaterBaits(), true, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "WaterIIIVoidzone" when Primary != null:
                foreach (var a in Actors.Values.Where(x => !x.Destroyed && x.Cast?.ActionId == 42671u))
                {
                    var pos = Actors.TryGetValue(a.Actor.TargetId, out var t) ? t.Actor.Position : a.Cast!.Location;
                    yield return new(SbExMakeCast(rule, Primary, M06SWaterVoidzoneCircle, pos, 0f, DtSavCastFinish(a)), false);
                }
                foreach (var p in m06sWaterPredVoidzones)
                    yield return new(SbExMakeCast(rule, Primary, M06SWaterVoidzoneCircle, p.Pos, 0f, p.SpawnAt), false);
                foreach (var z in M06SLiveVoidzones(0x1EBD91u))
                    yield return new(SbExMakeCast(rule, z, M06SWaterVoidzoneCircle, DungeonEncounter.QuantizedDungeonPosition(z.Actor.Position), 0f, default), false);
                break;
            case "ArenaChanges" when m06sArenaAoe != null:
                yield return new(m06sArenaAoe, false, SafeColor: m06sArenaSafeColor);
                break;
            case "Highlightning" when m06sHighlightAoe != null:
                yield return new(m06sHighlightAoe, false);
                break;
            case "LightningStorm":
                foreach (var a in EwExBaitVisible(viewer, rule, M06SBuildStormBaits(), true, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "LightningStormHint" when m06sStormRiskPoly != null && Primary != null:
                var isRiskTarget = vSlot is >= 0 and < 64 && (m06sStormHintTargets & (1UL << vSlot)) != 0;
                var shape = new JeunoClipperPolygonTemplate(m06sStormRiskPoly, SugarNormalArena.DefaultCenter);
                yield return new(SbExMakeCast(rule, Primary, shape, SugarNormalArena.DefaultCenter, 0f, m06sStormHintAct), false, Risky: true, SafeColor: !isRiskTarget);
                break;
            case "Moussacre":
                foreach (var a in EwExBaitVisible(viewer, rule, M06SBuildMoussacreBaits(), false, alwaysDrawOtherBaits: true)) yield return a;
                break;
            case "MousseDripVoidzone" when Primary != null:
                foreach (var p in m06sMoussePredVoidzones)
                    yield return new(SbExMakeCast(rule, Primary, M06SMousseDripVoidCircle, p.Pos, 0f, p.SpawnAt), false);
                foreach (var z in M06SLiveVoidzones(0x1EBD92u))
                    yield return new(SbExMakeCast(rule, z, M06SMousseDripVoidCircle, DungeonEncounter.QuantizedDungeonPosition(z.Actor.Position), 0f, default), false);
                break;
            case "MousseDripTowers":
                foreach (var a in DtSavTowerVisible(viewer, rule, m06sMousseDripTowers)) yield return a;
                break;
        }
    }

    private IEnumerable<BozjaHint> M06SHints(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "ColorRiot" when m06sWarmClose is bool isWarmClose:
                var (c, f) = M06SColorRiotTargets();
                foreach (var h in EwExBaitHints(viewer, M06SBuildColorRiotBaits(), true, 0UL)) yield return h;
                if (!EwExTank(viewer))
                {
                    if (ReferenceEquals(viewer, c)) yield return new("Move further away from boss!", true);
                    else if (ReferenceEquals(viewer, f)) yield return new("Move closer to boss!", true);
                }
                else if (m06sWarmPlayers == 0 && m06sCoolPlayers == 0)
                {
                    yield return new("Bait close or far!", !ReferenceEquals(viewer, c) && !ReferenceEquals(viewer, f));
                }
                else if (c != null && f != null && vSlot is >= 0 and < 64)
                {
                    var isWarm = (m06sWarmPlayers & (1UL << vSlot)) != 0;
                    var isCool = (m06sCoolPlayers & (1UL << vSlot)) != 0;
                    if (isWarm)
                        yield return new(isWarmClose ? "Bait far!" : "Bait close!", isWarmClose ? !ReferenceEquals(viewer, f) : !ReferenceEquals(viewer, c));
                    else if (isCool)
                        yield return new(isWarmClose ? "Bait close!" : "Bait far!", isWarmClose ? !ReferenceEquals(viewer, c) : !ReferenceEquals(viewer, f));
                    else
                        yield return new("Go opposite distance of co-tank!", true);
                }
                break;
            case "Wingmark" when vSlot is >= 0 and < 64 && (m06sWingmarkMask & (1UL << vSlot)) != 0 && (m06sWingmarkAct - Now).TotalSeconds < 8.7d:
                if (!EwExIsKnockbackImmune(viewer, m06sWingmarkAct))
                {
                    var (sin, cos) = MathF.SinCos(viewer.Actor.Rotation);
                    var end = viewer.Actor.Position + new Vector3(sin * 34f, 0f, cos * 34f);
                    var unsafeDest = !Arena.Contains(end, 0f) || (DtSavHas("SingleDoubleStyle1")
                        && m06sStyleAoes.Any(a => a.Shape.Resolve(a.Origin, a.Rotation, null).Contains(end, 0f)));
                    if (unsafeDest) yield return new("About to be knocked into danger!", true);
                }
                break;
            case "ColorClash":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m06sColorClashStacks, [])) yield return h;
                break;
            case "StickyMousse":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m06sStickyStacks, m06sStickySpreads)) yield return h;
                break;
            case "HeatingBurningUp":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m06sHeatStacks, m06sHeatSpreads)) yield return h;
                break;
            case "QuicksandDoubleStylePaintBomb" when vSlot is >= 0 and < 64 && (m06sPaintBombTargets & (1UL << vSlot)) != 0:
                yield return new("Place bomb inside quicksand", true);
                break;
            case "QuicksandDoubleStyleHeavenBomb" when vSlot is >= 0 and < 64 && (m06sHeavenBombTargets & (1UL << vSlot)) != 0:
                var hbEnd = M06SStopAfterWallEnd(viewer.Actor.Position, viewer.Actor.Rotation, 16f);
                var qsUnsafe = !Arena.Contains(hbEnd, 0f) || (m06sQuicksandAoe != null && !SbExInCircle(hbEnd, m06sQuicksandAoe.Origin, 23f));
                yield return new("Aim bomb into quicksand!", qsUnsafe);
                break;
            case "PuddingGraf":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m06sPuddingGrafSpreads)) yield return h;
                break;
            case "WaterIIIBait":
                foreach (var h in EwExBaitHints(viewer, M06SBuildWaterBaits(), true, 0UL)) yield return h;
                break;
            case "ArenaChanges" when m06sArenaActive && m06sArenaAoe?.ShapeOverride is SugarRiverTemplate rt:
                var inRiver = rt.ContainsPoint(viewer.Actor.Position.X, viewer.Actor.Position.Z);
                if (!m06sArenaRisky)
                    yield return new("Be inside river!", !inRiver);
                else if (inRiver)
                    yield return new("GTFO from river!", true);
                break;
            case "TasteOfThunderFire":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m06sTasteStacks, m06sTasteSpreads)) yield return h;
                break;
            case "LightningStorm":
                foreach (var h in EwExBaitHints(viewer, M06SBuildStormBaits(), true, 0UL)) yield return h;
                break;
            case "LightningStormHint" when m06sStormRiskPoly != null:
                var inBridge = DtSavClipperDistance(m06sStormRiskPoly, SugarNormalArena.DefaultCenter, viewer.Actor.Position.X, viewer.Actor.Position.Z) <= 0f;
                if (vSlot is >= 0 and < 64 && (m06sStormHintTargets & (1UL << vSlot)) != 0)
                    yield return new("Stay away from bridges and go to different islands!", inBridge);
                else
                    yield return new("Stay on bridges!", !inBridge);
                break;
            case "PuddingParty":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m06sPuddingPartyStacks, [])) yield return h;
                break;
            case "Moussacre":
                foreach (var h in EwExBaitHints(viewer, M06SBuildMoussacreBaits(), false, 0UL)) yield return h;
                break;
            case "MousseDripStack":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m06sMousseDripStacks, [])) yield return h;
                break;
            case "MousseDripTowers":
                foreach (var h in DtSavTowerHints(viewer, m06sMousseDripTowers)) yield return h;
                break;
        }
    }

    private IEnumerable<string> M06SGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "ColorRiot" && m06sWarmClose != null)
            yield return "Proximity tankbusters";
        else if (rule.Component == "ColorClash" && m06sPartnerStack is bool partner)
            yield return $"Stored: {(partner ? "Partner" : "Light party")} stack";
        else if (rule.Component == "OreRigato" && m06sOreRigatoAct != null)
            yield return "Raidwide";
        else if (rule.Component == "ManxomeWindersnatch" && m06sManxomeTarget != null)
            yield return $"Big hit on {m06sManxomeTarget.Actor.Name}!";
    }

    private IEnumerable<BozjaZone> M06SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        switch (rule.Component)
        {
            case "ColorRiot":
                foreach (var z in EwExBaitNavigation(viewer, rule, M06SBuildColorRiotBaits(), true)) yield return z;
                break;
            case "ColorClash":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m06sColorClashStacks, [])) yield return z;
                break;
            case "SingleDoubleStyle1":
                for (var i = 0; i < m06sStyleAoes.Count; ++i)
                {
                    var a = m06sStyleAoes[i];
                    yield return new($"m06s/style/{i}", rule.Component, a.Activation, a.Shape, a.Origin, a.Rotation);
                }
                break;
            case "StickyMousse":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m06sStickyStacks, m06sStickySpreads)) yield return z;
                break;
            case "HeatingBurningUp":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m06sHeatStacks, m06sHeatSpreads)) yield return z;
                break;
            case "Quicksand" when m06sQuicksandAoe != null:
                var anyBaits = m06sHeavenBombTargets != 0 || m06sPaintBombTargets != 0;
                if (!anyBaits || (vSlot is >= 0 and < 64 && (m06sHeavenBombTargets & (1UL << vSlot)) != 0))
                    yield return new("m06s/qs", rule.Component, m06sQuicksandAoe.Activation, m06sQuicksandAoe.Shape, m06sQuicksandAoe.Origin, 0f);
                else if (vSlot is >= 0 and < 64 && (m06sPaintBombTargets & (1UL << vSlot)) != 0)
                    yield return new("m06s/qs", rule.Component, m06sQuicksandAoe.Activation, new SbExInvertedCircleSdfTemplate(m06sQuicksandAoe.Origin, 23f), m06sQuicksandAoe.Origin, 0f);
                break;
            case "PuddingGraf":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m06sPuddingGrafSpreads)) yield return z;
                break;
            case "WaterIIIBait":
                foreach (var z in EwExBaitNavigation(viewer, rule, M06SBuildWaterBaits(), true)) yield return z;
                break;
            case "WaterIIIVoidzone":
                var wi = 0;
                foreach (var a in Actors.Values.Where(x => !x.Destroyed && x.Cast?.ActionId == 42671u))
                {
                    var pos = Actors.TryGetValue(a.Actor.TargetId, out var t) ? t.Actor.Position : a.Cast!.Location;
                    yield return new($"m06s/wv/{wi++}", rule.Component, DtSavCastFinish(a), M06SWaterVoidzoneCircle, pos, 0f);
                }
                foreach (var p in m06sWaterPredVoidzones)
                    yield return new($"m06s/wv/{wi++}", rule.Component, p.SpawnAt, M06SWaterVoidzoneCircle, p.Pos, 0f);
                foreach (var z in M06SLiveVoidzones(0x1EBD91u))
                    yield return new($"m06s/wv/{wi++}", rule.Component, default, M06SWaterVoidzoneCircle, DungeonEncounter.QuantizedDungeonPosition(z.Actor.Position), 0f);
                break;
            case "ArenaChanges" when m06sArenaAoe != null:
                if (m06sArenaAoe.ShapeOverride is SugarRiverTemplate rt)
                    yield return new("m06s/arena", rule.Component, m06sArenaAoe.Activation, new DtSavClipperSdfTemplate(DawntrailSavageCatalog.M06SRiverAoePoly, SugarNormalArena.DefaultCenter, rt.Inverted), m06sArenaAoe.Origin, 0f);
                else if (m06sArenaAoe.ShapeOverride is JeunoClipperPolygonTemplate)
                    yield return new("m06s/arena", rule.Component, m06sArenaAoe.Activation, new DtSavClipperSdfTemplate(DawntrailSavageCatalog.M06SLavaAoePoly, SugarNormalArena.DefaultCenter, false), m06sArenaAoe.Origin, 0f);
                break;
            case "TasteOfThunderFire":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m06sTasteStacks, m06sTasteSpreads)) yield return z;
                break;
            case "Highlightning" when m06sHighlightAoe != null:
                yield return new("m06s/hl", rule.Component, m06sHighlightAoe.Activation, m06sHighlightAoe.Shape, m06sHighlightAoe.Origin, 0f);
                break;
            case "LightningStorm":
                foreach (var z in EwExBaitNavigation(viewer, rule, M06SBuildStormBaits(), true)) yield return z;
                break;
            case "LightningStormHint" when m06sStormRiskPoly != null:
                var isRisk = vSlot is >= 0 and < 64 && (m06sStormHintTargets & (1UL << vSlot)) != 0;
                yield return new("m06s/lsh", rule.Component, m06sStormHintAct,
                    new DtSavClipperSdfTemplate(m06sStormRiskPoly, SugarNormalArena.DefaultCenter, !isRisk), SugarNormalArena.DefaultCenter, 0f);
                break;
            case "PuddingParty":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m06sPuddingPartyStacks, [])) yield return z;
                break;
            case "Moussacre":
                foreach (var z in EwExBaitNavigation(viewer, rule, M06SBuildMoussacreBaits(), false)) yield return z;
                break;
            case "MousseDripStack":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m06sMousseDripStacks, [])) yield return z;
                break;
            case "MousseDripVoidzone":
                var mi = 0;
                foreach (var p in m06sMoussePredVoidzones)
                    yield return new($"m06s/mv/{mi++}", rule.Component, p.SpawnAt, M06SMousseDripVoidCircle, p.Pos, 0f);
                foreach (var z in M06SLiveVoidzones(0x1EBD92u))
                    yield return new($"m06s/mv/{mi++}", rule.Component, default, M06SMousseDripVoidCircle, DungeonEncounter.QuantizedDungeonPosition(z.Actor.Position), 0f);
                break;
            case "MousseDripTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m06sMousseDripTowers, "m06s/mdt")) yield return z;
                break;
        }
    }

    private IEnumerable<BozjaDamage> M06SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ColorRiot":
                foreach (var d in EwExBaitDamage(M06SBuildColorRiotBaits(), false, "Tankbuster")) yield return d;
                break;
            case "ColorClash":
                foreach (var d in EwExUniformStackSpreadDamage(m06sColorClashStacks, [], raidwideOnResolve: false)) yield return d;
                break;
            case "StickyMousse":
                foreach (var d in EwExUniformStackSpreadDamage(m06sStickyStacks, m06sStickySpreads)) yield return d;
                break;
            case "HeatingBurningUp":
                foreach (var d in EwExUniformStackSpreadDamage(m06sHeatStacks, m06sHeatSpreads)) yield return d;
                break;
            case "PuddingGraf":
                foreach (var d in EwExUniformStackSpreadDamage([], m06sPuddingGrafSpreads)) yield return d;
                break;
            case "OreRigato" when m06sOreRigatoAct is { } act:
                yield return new(PartyMask(_ => true), act, "Raidwide");
                break;
            case "WaterIIIBait":
                foreach (var d in EwExBaitDamage(M06SBuildWaterBaits(), false, "Tankbuster")) yield return d;
                break;
            case "ManxomeWindersnatch" when m06sManxomeTarget != null:
                if (SbExSlot(m06sManxomeTarget) is >= 0 and < 64 and var mSlot)
                    yield return new(1UL << mSlot, m06sManxomeAct, "Tankbuster");
                break;
            case "TasteOfThunderFire":
                foreach (var d in EwExUniformStackSpreadDamage(m06sTasteStacks, m06sTasteSpreads, raidwideOnResolve: false)) yield return d;
                break;
            case "LightningStorm":
                foreach (var d in EwExBaitDamage(M06SBuildStormBaits(), false, "Raidwide")) yield return d;
                break;
            case "PuddingParty":
                foreach (var d in EwExUniformStackSpreadDamage(m06sPuddingPartyStacks, [])) yield return d;
                break;
            case "Moussacre":
                foreach (var d in EwExBaitDamage(M06SBuildMoussacreBaits(), false, "Raidwide")) yield return d;
                break;
            case "MousseDripStack":
                foreach (var d in EwExUniformStackSpreadDamage(m06sMousseDripStacks, [])) yield return d;
                break;
            case "MousseDripTowers":
                foreach (var d in DtSavTowerDamage(m06sMousseDripTowers)) yield return d;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M06SMovements(BozjaActor viewer, BozjaRule rule)
    {
        var vSlot = ViewerSlot(viewer);
        if (rule.Component == "Wingmark" && vSlot is >= 0 and < 64 && (m06sWingmarkMask & (1UL << vSlot)) != 0
            && (m06sWingmarkAct - Now).TotalSeconds < 8.7d && !EwExIsKnockbackImmune(viewer, m06sWingmarkAct))
        {
            var (sin, cos) = MathF.SinCos(viewer.Actor.Rotation);
            yield return (viewer.Actor.Position, viewer.Actor.Position + new Vector3(sin * 34f, 0f, cos * 34f));
        }
        else if (rule.Component == "QuicksandDoubleStyleHeavenBomb" && vSlot is >= 0 and < 64 && (m06sHeavenBombTargets & (1UL << vSlot)) != 0)
        {
            var end = M06SStopAfterWallEnd(viewer.Actor.Position, viewer.Actor.Rotation, 16f);
            if (!AlmostEqual(viewer.Actor.Position, end)) yield return (viewer.Actor.Position, end);
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M06SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ColorRiot":
                foreach (var o in EwExBaitOutlines(viewer, rule, M06SBuildColorRiotBaits(), true)) yield return o;
                break;
            case "ColorClash":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m06sColorClashStacks, [])) yield return o;
                break;
            case "StickyMousse":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m06sStickyStacks, m06sStickySpreads)) yield return o;
                break;
            case "HeatingBurningUp":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m06sHeatStacks, m06sHeatSpreads)) yield return o;
                break;
            case "PuddingGraf":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m06sPuddingGrafSpreads)) yield return o;
                break;
            case "WaterIIIBait":
                foreach (var o in EwExBaitOutlines(viewer, rule, M06SBuildWaterBaits(), true)) yield return o;
                break;
            case "TasteOfThunderFire":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m06sTasteStacks, m06sTasteSpreads)) yield return o;
                break;
            case "LightningStorm":
                foreach (var o in EwExBaitOutlines(viewer, rule, M06SBuildStormBaits(), true)) yield return o;
                break;
            case "PuddingParty":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m06sPuddingPartyStacks, [])) yield return o;
                break;
            case "Moussacre":
                foreach (var o in EwExBaitOutlines(viewer, rule, M06SBuildMoussacreBaits(), false)) yield return o;
                break;
            case "MousseDripStack":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m06sMousseDripStacks, [])) yield return o;
                break;
            case "MousseDripTowers":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m06sMousseDripTowers)) yield return o;
                break;
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M06SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "ColorClash":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m06sColorClashStacks, [])) yield return p;
                break;
            case "StickyMousse":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m06sStickyStacks, m06sStickySpreads)) yield return p;
                break;
            case "HeatingBurningUp":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m06sHeatStacks, m06sHeatSpreads)) yield return p;
                break;
            case "PuddingGraf":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m06sPuddingGrafSpreads)) yield return p;
                break;
            case "TasteOfThunderFire":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m06sTasteStacks, m06sTasteSpreads)) yield return p;
                break;
            case "PuddingParty":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m06sPuddingPartyStacks, [])) yield return p;
                break;
            case "MousseDripStack":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m06sMousseDripStacks, [])) yield return p;
                break;
        }
    }
}
