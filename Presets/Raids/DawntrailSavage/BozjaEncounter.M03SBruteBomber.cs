using System.Numerics;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;
using MasterPlayer.Mechanics.Shared;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{

    private static readonly GeometryTemplate M03SLariatSpreadCone = new FanTemplate(40f, 45f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M03SLariatPairsCone = new FanTemplate(40f, 20f * MathConstants.DegToRad);
    private static readonly GeometryTemplate M03SBarrageTowerCircle = new CircleTemplate(4f);
    private static readonly GeometryTemplate M03SBarrageLariatRect = new RayRectangleTemplate(-17f, 17f, 70f);
    private static readonly GeometryTemplate M03STagTeamRect = new RayRectangleTemplate(-17f, 17f, 70f);
    private static readonly GeometryTemplate M03SFuseDestructCircle = new CircleTemplate(8f);
    private static readonly GeometryTemplate M03SFuseVoidCircle = new CircleTemplate(5f);
    private static readonly GeometryTemplate M03SSpinCone = new FanTemplate(40f, 60f * MathConstants.DegToRad);
    private static readonly GeometryTemplate[] M03SRainShapes = [new CircleTemplate(8f), new DonutTemplate(8f, 16f), new DonutTemplate(16f, 24f)];

    // Counters / KnuckleSandwich / BlazingLariat / Diveboom
    internal int m03sBrutalImpactCasts;
    internal readonly DtSavSharedTbState m03sKnuckle = new();
    private BozjaActor? m03sBlazingSource;
    private bool m03sBlazingStack;
    internal int m03sBlazingCasts;
    internal int m03sProxOctCasts;
    internal int m03sKbOctCasts;
    internal int m03sProxQuadCasts;
    internal int m03sKbQuadCasts;
    internal readonly List<EwExStackEntry> m03sDiveStacks = [];
    internal readonly List<EwExSpreadEntry> m03sDiveSpreads = [];
    private readonly List<(BozjaActor Source, Vector3 Origin, float Dist, DateTime Activation)> m03sDiveKbs = [];

    // BarbarousBarrage
    internal int m03sBarrageState; // 0 None, 1 NS, 2 EW, 3 Corners, 4 Center, 5 Done
    private readonly List<DtSavTower> m03sBarrageTowers = [];
    private readonly List<BozjaCast> m03sBarrageLariats = [];
    internal int m03sBarrageLariatCasts;

    // TagTeamLariatCombo
    internal readonly List<BozjaCast> m03sTagAoes = [];
    private readonly BozjaActor?[] m03sTagTethers = new BozjaActor?[64];
    private readonly (ClipperPolygon Poly, DateTime Activation)?[] m03sTagSafespot = new (ClipperPolygon, DateTime)?[64];
    private (Vector3 Origin, float Rotation)? m03sTagMistCone;
    internal int m03sTagCasts;

    // FinalFusedown / Fusefield
    private readonly List<BozjaCast> m03sFusedownSelfAoes = [];
    internal int m03sFusedownSelfCasts;
    private readonly List<EwExSpreadEntry> m03sFusedownExp1 = [];
    private readonly List<EwExSpreadEntry> m03sFusedownExp2 = [];
    private List<EwExSpreadEntry> m03sFusedownExpActive = [];
    internal int m03sFusedownExpCasts;
    private BozjaCast? m03sFusefieldVoidAoe;
    internal bool m03sFusefieldActive;
    private readonly List<(BozjaActor Spark, BozjaActor Target, int Order)> m03sFusefieldSparks = [];
    private readonly int[] m03sFusefieldOrders = new int[64];

    // BombarianSpecial / FuseOrFoe
    internal int m03sBombarianMech; // 0 None, 1 Spread, 2 Pairs
    private readonly List<EwExSpreadEntry> m03sBombarianSpreads = [];
    private readonly List<EwExStackEntry> m03sBombarianStacks = [];
    internal int m03sBombarianRwCasts;
    internal int m03sBombarianOutCasts;
    internal int m03sBombarianInCasts;
    internal int m03sSpecialOutCasts;
    internal int m03sSpecialInCasts;
    private readonly List<(BozjaActor Source, Vector3 Origin, DateTime Activation)> m03sBombarianKbs = [];
    internal int m03sBombarianKbCasts;
    private readonly List<(Vector3 Origin, float Rotation, float Increment, DateTime NextAct, int Remaining)> m03sSpinSeqs = [];
    internal int m03sSpinCasts;
    private readonly List<(Vector3 Origin, DateTime NextAct, int Done)> m03sRainSeqs = [];
    internal int m03sRainCasts;

    private void ClearM03S()
    {
        m03sBrutalImpactCasts = 0;
        m03sKnuckle.Clear();
        m03sBlazingSource = null;
        m03sBlazingStack = false;
        m03sBlazingCasts = 0;
        m03sProxOctCasts = m03sKbOctCasts = m03sProxQuadCasts = m03sKbQuadCasts = 0;
        m03sDiveStacks.Clear();
        m03sDiveSpreads.Clear();
        m03sDiveKbs.Clear();
        m03sBarrageState = 0;
        m03sBarrageTowers.Clear();
        m03sBarrageLariats.Clear();
        m03sBarrageLariatCasts = 0;
        m03sTagAoes.Clear();
        Array.Clear(m03sTagTethers);
        Array.Clear(m03sTagSafespot);
        m03sTagMistCone = null;
        m03sTagCasts = 0;
        m03sFusedownSelfAoes.Clear();
        m03sFusedownSelfCasts = 0;
        m03sFusedownExp1.Clear();
        m03sFusedownExp2.Clear();
        m03sFusedownExpActive = [];
        m03sFusedownExpCasts = 0;
        m03sFusefieldVoidAoe = null;
        m03sFusefieldActive = false;
        m03sFusefieldSparks.Clear();
        Array.Clear(m03sFusefieldOrders);
        m03sBombarianMech = 0;
        m03sBombarianSpreads.Clear();
        m03sBombarianStacks.Clear();
        m03sBombarianRwCasts = 0;
        m03sBombarianOutCasts = m03sBombarianInCasts = m03sSpecialOutCasts = m03sSpecialInCasts = 0;
        m03sBombarianKbs.Clear();
        m03sBombarianKbCasts = 0;
        m03sSpinSeqs.Clear();
        m03sSpinCasts = 0;
        m03sRainSeqs.Clear();
        m03sRainCasts = 0;
    }

    private void ClearM03SRule(string name)
    {
        switch (name)
        {
            case "BrutalImpact": m03sBrutalImpactCasts = 0; break;
            case "KnuckleSandwich": m03sKnuckle.Clear(); break;
            case "BlazingLariat":
                m03sBlazingSource = null;
                m03sBlazingStack = false;
                m03sBlazingCasts = 0;
                break;
            case "OctoboomDiveProximity": m03sProxOctCasts = 0; break;
            case "QuadroboomDiveProximity": m03sProxQuadCasts = 0; break;
            case "OctoboomDiveKnockback":
                m03sKbOctCasts = 0;
                m03sDiveKbs.Clear();
                break;
            case "QuadroboomDiveKnockback":
                m03sKbQuadCasts = 0;
                m03sDiveKbs.Clear();
                break;
            case "Diveboom":
                m03sDiveStacks.Clear();
                m03sDiveSpreads.Clear();
                break;
            case "BarbarousBarrageTowers":
                m03sBarrageState = 0;
                m03sBarrageTowers.Clear();
                break;
            case "BarbarousBarrageLariatCombo":
                m03sBarrageLariats.Clear();
                m03sBarrageLariatCasts = 0;
                break;
            case "TagTeamLariatCombo":
                m03sTagAoes.Clear();
                Array.Clear(m03sTagTethers);
                Array.Clear(m03sTagSafespot);
                m03sTagMistCone = null;
                m03sTagCasts = 0;
                break;
            case "FinalFusedownSelfDestruct":
                m03sFusedownSelfAoes.Clear();
                m03sFusedownSelfCasts = 0;
                break;
            case "FinalFusedownExplosion":
                m03sFusedownExp1.Clear();
                m03sFusedownExp2.Clear();
                m03sFusedownExpActive = [];
                m03sFusedownExpCasts = 0;
                break;
            case "FusefieldVoidzone":
                m03sFusefieldVoidAoe = null;
                m03sFusefieldActive = false;
                break;
            case "Fusefield":
                m03sFusefieldSparks.Clear();
                Array.Clear(m03sFusefieldOrders);
                break;
            case "BombarianSpecial":
                m03sBombarianMech = 0;
                m03sBombarianSpreads.Clear();
                m03sBombarianStacks.Clear();
                break;
            case "BombarianSpecialRaidwide": m03sBombarianRwCasts = 0; break;
            case "BombarianSpecialOut": m03sBombarianOutCasts = 0; break;
            case "BombarianSpecialIn": m03sBombarianInCasts = 0; break;
            case "SpecialBombarianSpecialOut": m03sSpecialOutCasts = 0; break;
            case "SpecialBombarianSpecialIn": m03sSpecialInCasts = 0; break;
            case "BombarianSpecialKnockback":
                m03sBombarianKbs.Clear();
                m03sBombarianKbCasts = 0;
                break;
            case "InfernalSpin":
                m03sSpinSeqs.Clear();
                m03sSpinCasts = 0;
                break;
            case "ExplosiveRain":
                m03sRainSeqs.Clear();
                m03sRainCasts = 0;
                break;
        }
    }

    private void ReplayM03SRule(BozjaRule rule)
    {
        if (rule.Component == "TagTeamLariatCombo")
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.ObservedTether.Id == 274u && a.ObservedTether.Target != 0)
                    M03STether(a, a.ObservedTether, rule);
        if (rule.Component == "Fusefield")
            foreach (var a in Actors.Values)
                if (!a.Destroyed && a.ObservedTether.Id == 273u && a.ObservedTether.Target != 0)
                    M03STether(a, a.ObservedTether, rule);
    }

    internal void M03SShowFusedownExplosion() => m03sFusedownExpActive = m03sFusedownExp1;

    internal void M03SPrepareBombarian(float delay)
    {
        m03sBombarianSpreads.Clear();
        m03sBombarianStacks.Clear();
        var act = Now.AddSeconds(delay);
        if (m03sBombarianMech == 1)
        {
            foreach (var (_, p) in SbExLivingParty(true))
                m03sBombarianSpreads.Add(new(p, 5f, act));
        }
        else if (m03sBombarianMech == 2)
        {
            foreach (var (_, p) in SbExLivingParty(true))
                if (EwExSupport(p))
                    m03sBombarianStacks.Add(new(p, 5f, act, 2, 2, 0));
        }
    }

    private void UpdateM03S()
    {
        // Clean up expired Bombarian/Spin checks? StateMachine exits handle deactivations.
    }

    private void M03SStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (gain && (onlyRule == null || onlyRule.Component == "FinalFusedownSelfDestruct")
            && DtSavHas("FinalFusedownSelfDestruct") && status.Id is 4015u or 4016u)
        {
            var delay = status.Id == 4015u ? 12.2d : 17.2d;
            m03sFusedownSelfAoes.Add(SbExMakeCast(DtSavRule("FinalFusedownSelfDestruct")!, actor, M03SFuseDestructCircle,
                SbExQuantized(actor.Actor.Position), 0f, Now.AddSeconds(delay)));
            m03sFusedownSelfAoes.Sort((a, b) => a.Activation.CompareTo(b.Activation));
        }

        if (gain && (onlyRule == null || onlyRule.Component == "FinalFusedownExplosion")
            && DtSavHas("FinalFusedownExplosion") && status.Id is 4024u or 4025u)
        {
            if (status.Id == 4024u) m03sFusedownExp1.Add(new(actor, 6f, Now.AddSeconds(12.2d)));
            else m03sFusedownExp2.Add(new(actor, 6f, Now.AddSeconds(17.2d)));
        }

        if ((onlyRule == null || onlyRule.Component == "Fusefield")
            && DtSavHas("Fusefield") && status.Id == 4020u && ViewerSlot(actor) is >= 0 and < 64 and var slot)
        {
            m03sFusefieldOrders[slot] = gain ? ((status.ExpiresAt - Now).TotalSeconds < 30d ? 1 : 2) : 0;
        }
    }

    private void M03STether(BozjaActor source, (uint Id, ulong Target) tether, BozjaRule? onlyRule)
    {
        if ((onlyRule == null || onlyRule.Component == "TagTeamLariatCombo")
            && DtSavHas("TagTeamLariatCombo") && tether.Id == 274u && Actors.TryGetValue(tether.Target, out var tagTarget) && SbExSlot(tagTarget) is >= 0 and < 64 and var slot)
        {
            m03sTagTethers[slot] = source;
        }

        if ((onlyRule == null || onlyRule.Component == "Fusefield")
            && DtSavHas("Fusefield") && source.Actor.Oid == 0x42CAu && tether.Id == 273u && Actors.GetValueOrDefault(tether.Target) is { } target)
        {
            var order = DistanceSquared(source.Actor.Position, target.Actor.Position) < 55f ? 1 : 2;
            m03sFusefieldSparks.Add((source, target, order));
        }
    }

    private List<Vector3> M03SBarragePositions(int state)
    {
        var list = new List<Vector3>(4);
        switch (state)
        {
            case 1:
                list.Add(Center + new Vector3(0f, 0f, -11f));
                list.Add(Center + new Vector3(0f, 0f, +11f));
                break;
            case 2:
                list.Add(Center + new Vector3(-11f, 0f, 0f));
                list.Add(Center + new Vector3(+11f, 0f, 0f));
                break;
            case 3:
                list.Add(Center + new Vector3(-11f, 0f, -11f));
                list.Add(Center + new Vector3(-11f, 0f, +11f));
                list.Add(Center + new Vector3(+11f, 0f, -11f));
                list.Add(Center + new Vector3(+11f, 0f, +11f));
                break;
            case 4:
                list.Add(Center);
                break;
        }
        return list;
    }

    private void M03SSetBarrageState(int state, int soakers, double activation)
    {
        if (m03sBarrageState == state) return;
        m03sBarrageState = state;
        m03sBarrageTowers.Clear();
        var act = Now.AddSeconds(activation);
        foreach (var p in M03SBarragePositions(state))
            m03sBarrageTowers.Add(new(p, 4f, soakers, soakers, 0, act));
    }

    private void M03SMapEffect(byte index, uint state)
    {
        if (DtSavHas("BarbarousBarrageTowers") && m03sBarrageState == 0 && index is 0x0E or 0x0F)
            M03SSetBarrageState(index == 0x0E ? 1 : 2, 4, 10.1d);

        if (DtSavHas("FusefieldVoidzone") && index == 0x13)
        {
            switch (state)
            {
                case 0x00020001u when Primary != null:
                    m03sFusefieldVoidAoe = SbExMakeCast(DtSavRule("FusefieldVoidzone")!, Primary, M03SFuseVoidCircle, Center, 0f, Now.AddSeconds(9.1d));
                    break;
                case 0x00200010u:
                    Arena = DawntrailSavageCatalog.M03SFuseFieldArena;
                    m03sFusefieldVoidAoe = null;
                    m03sFusefieldActive = true;
                    break;
                case 0x00080004u:
                    Arena = DawntrailSavageCatalog.M03SDefaultArena;
                    m03sFusefieldActive = false;
                    break;
            }
        }
    }

    private bool StartM03S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "KnuckleSandwich" when spell.ActionId == 37923u:
                m03sKnuckle.Source = actor;
                m03sKnuckle.Target = Actors.GetValueOrDefault(spell.TargetId);
                m03sKnuckle.Activation = DtSavCastFinish(actor);
                break;

            case "BlazingLariat" when spell.ActionId is 37848u or 37849u or 37850u or 37851u:
                m03sBlazingSource = actor;
                m03sBlazingStack = spell.ActionId is 37850u or 37851u;
                break;

            case "OctoboomDiveKnockback" when spell.ActionId == 37869u:
            case "QuadroboomDiveKnockback" when spell.ActionId == 37878u:
                m03sDiveKbs.Add((actor, spell.Location with { Y = 0f }, 25f, DtSavCastFinish(actor)));
                break;

            case "Diveboom" when spell.ActionId is 37868u or 37869u or 37877u or 37878u:
                var actDive = DtSavCastFinish(actor);
                if (spell.ActionId is 37868u or 37869u)
                {
                    foreach (var (_, p) in SbExLivingParty(true))
                        m03sDiveSpreads.Add(new(p, 5f, actDive));
                }
                else
                {
                    foreach (var (_, p) in SbExLivingParty(true))
                        if (EwExSupport(p))
                            m03sDiveStacks.Add(new(p, 5f, actDive, 2, 2, 0));
                }
                break;

            case "BarbarousBarrageLariatCombo" when spell.ActionId is >= 39656u and <= 39659u:
                var (off1, off2) = spell.ActionId switch
                {
                    39656u => (-90f, -90f),
                    39657u => (-90f, 90f),
                    39659u => (90f, -90f),
                    _ => (90f, 90f),
                };
                var from = actor.Actor.Position;
                var to = spell.Location;
                var offset = 0.6667f * (to - from);
                var dir1 = DtSavAngleFromDir(offset.X, offset.Z);
                var dir2 = dir1 + MathF.PI;
                var (s1, c1) = ((float, float))Math.SinCos(dir1 + off1 * MathConstants.DegToRad);
                var (s2, c2) = ((float, float))Math.SinCos(dir2 + off2 * MathConstants.DegToRad);
                m03sBarrageLariats.Add(SbExMakeCast(rule, actor, M03SBarrageLariatRect, from - offset + new Vector3(12f * s1, 0f, 12f * c1), dir1, DtSavCastFinish(actor, 1.2f)));
                m03sBarrageLariats.Add(SbExMakeCast(rule, actor, M03SBarrageLariatRect, to + offset + new Vector3(12f * s2, 0f, 12f * c2), dir2, DtSavCastFinish(actor, 5.6f)));
                break;

            case "TagTeamLariatCombo":
                if (spell.ActionId is 39732u or 39733u or 39917u or 39918u)
                    m03sTagAoes.Add(SbExMakeCast(rule, actor, M03STagTeamRect, spell.Location, spell.Rotation ?? actor.Actor.Rotation, DtSavCastFinish(actor)));
                else if (spell.ActionId == 39895u)
                    m03sTagMistCone = (spell.Location, spell.Rotation ?? actor.Actor.Rotation);
                break;

            case "BombarianSpecial":
                if (spell.ActionId == 38738u) m03sBombarianMech = 1;
                else if (spell.ActionId == 37898u) m03sBombarianMech = 2;
                break;

            case "BombarianSpecialKnockback" when spell.ActionId == 37908u:
                m03sBombarianKbs.Add((actor, spell.Location with { Y = 0f }, DtSavCastFinish(actor)));
                break;

            case "InfernalSpin" when spell.ActionId is 37916u or 37917u:
                var inc = (spell.ActionId == 37916u ? -45f : 45f) * MathConstants.DegToRad;
                m03sSpinSeqs.Add((spell.Location, spell.Rotation ?? actor.Actor.Rotation, inc, DtSavCastFinish(actor, 0.5f), 8));
                break;

            case "ExplosiveRain" when spell.ActionId is 37910u or 37913u:
                m03sRainSeqs.Add((spell.Location, DtSavCastFinish(actor), 0));
                break;
        }
        return true;
    }

    private bool FinishM03S(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        switch (rule.Component)
        {
            case "OctoboomDiveKnockback" or "QuadroboomDiveKnockback" when spell.ActionId is 37869u or 37878u:
                m03sDiveKbs.RemoveAll(k => ReferenceEquals(k.Source, actor));
                break;
            case "BarbarousBarrageLariatCombo" when spell.ActionId is 39664u or 39665u or 39666u or 39667u:
                ++m03sBarrageLariatCasts;
                if (m03sBarrageLariats.Count != 0) m03sBarrageLariats.RemoveAt(0);
                break;
            case "TagTeamLariatCombo" when spell.ActionId is 39732u or 39733u or 39734u or 39735u or 39917u or 39918u or 39919u or 39920u:
                ++m03sTagCasts;
                Array.Clear(m03sTagTethers);
                var idx = m03sTagAoes.FindIndex(a => MathF.Abs(a.Origin.X - spell.Location.X) <= 1f && MathF.Abs(a.Origin.Z - spell.Location.Z) <= 1f);
                if (idx >= 0)
                {
                    if (spell.ActionId is 39732u or 39733u or 39917u or 39918u)
                    {
                        var old = m03sTagAoes[idx];
                        m03sTagAoes[idx] = old with
                        {
                            Origin = SbExQuantized(Center - (old.Origin - Center)),
                            Rotation = old.Rotation + MathF.PI,
                            Activation = Now.AddSeconds(4.3d),
                        };
                    }
                    else
                    {
                        m03sTagAoes.RemoveAt(idx);
                    }
                }
                break;
            case "BombarianSpecialKnockback" when spell.ActionId == 37908u:
                m03sBombarianKbs.RemoveAll(k => ReferenceEquals(k.Source, actor));
                break;
            case "InfernalSpin" when spell.ActionId is 39855u or 39856u:
                ++m03sSpinCasts;
                if (m03sSpinSeqs.Count != 0)
                {
                    var s = m03sSpinSeqs[0];
                    if (s.Remaining <= 1) m03sSpinSeqs.RemoveAt(0);
                    else m03sSpinSeqs[0] = (s.Origin, s.Rotation + s.Increment, s.Increment, Now.AddSeconds(1.1f), s.Remaining - 1);
                }
                break;
            case "ExplosiveRain" when spell.ActionId is >= 37910u and <= 37915u:
                ++m03sRainCasts;
                var rOrder = spell.ActionId switch { 37910u or 37913u => 0, 37911u or 37914u => 1, _ => 2 };
                var ri = m03sRainSeqs.FindIndex(s => s.Done == rOrder && MathF.Abs(s.Origin.X - spell.Location.X) <= 1f && MathF.Abs(s.Origin.Z - spell.Location.Z) <= 1f);
                if (ri >= 0)
                {
                    var s = m03sRainSeqs[ri];
                    if (rOrder + 1 >= 3) m03sRainSeqs.RemoveAt(ri);
                    else m03sRainSeqs[ri] = (s.Origin, Now.AddSeconds(4d), rOrder + 1);
                }
                break;
        }
        return true;
    }

    private void M03SEffect(BozjaActor caster, uint action)
    {
        if (DtSavHas("BrutalImpact") && action == 37926u) ++m03sBrutalImpactCasts;
        if (DtSavHas("OctoboomDiveProximity") && action == 37868u) ++m03sProxOctCasts;
        if (DtSavHas("QuadroboomDiveProximity") && action == 37877u) ++m03sProxQuadCasts;
        if (DtSavHas("OctoboomDiveKnockback") && action == 37869u) ++m03sKbOctCasts;
        if (DtSavHas("QuadroboomDiveKnockback") && action == 37878u) ++m03sKbQuadCasts;
        if (DtSavHas("BombarianSpecialOut") && action == 37904u) ++m03sBombarianOutCasts;
        if (DtSavHas("BombarianSpecialIn") && action == 37905u) ++m03sBombarianInCasts;
        if (DtSavHas("SpecialBombarianSpecialOut") && action == 37937u) ++m03sSpecialOutCasts;
        if (DtSavHas("SpecialBombarianSpecialIn") && action == 37938u) ++m03sSpecialInCasts;
        if (DtSavHas("BombarianSpecialKnockback") && action == 37908u) ++m03sBombarianKbCasts;
        if (DtSavHas("KnuckleSandwich") && action is 37923u or 37924u) ++m03sKnuckle.NumCasts;
        if (DtSavHas("BlazingLariat") && action is 37852u or 37853u) { ++m03sBlazingCasts; m03sBlazingSource = null; }
        if (DtSavHas("Diveboom") && action is 37858u or 37859u) { m03sDiveSpreads.Clear(); m03sDiveStacks.Clear(); }
        if (DtSavHas("BarbarousBarrageTowers"))
        {
            if (action == 38542u) M03SSetBarrageState(3, 2, 3d);
            else if (action == 37884u) M03SSetBarrageState(4, 8, 3d);
            else if (action == 38543u) M03SSetBarrageState(5, 1, 0d);
        }
        if (DtSavHas("FinalFusedownSelfDestruct") && action is 37889u or 37890u)
        {
            ++m03sFusedownSelfCasts;
            if (m03sFusedownSelfAoes.Count != 0) m03sFusedownSelfAoes.RemoveAt(0);
        }
        if (DtSavHas("FinalFusedownExplosion"))
        {
            if (action == 37892u) { ++m03sFusedownExpCasts; m03sFusedownExpActive = m03sFusedownExp2; }
            else if (action == 37893u) { ++m03sFusedownExpCasts; m03sFusedownExpActive = []; }
        }
        if (DtSavHas("Fusefield") && action is 37875u or 39527u)
            m03sFusefieldSparks.RemoveAll(s => ReferenceEquals(s.Spark, caster));
        if (DtSavHas("BombarianSpecial") && action is 38739u or 38740u)
        {
            m03sBombarianSpreads.Clear();
            m03sBombarianStacks.Clear();
            m03sBombarianMech = 0;
        }
        if (DtSavHas("BombarianSpecialRaidwide") && action is (>= 37899u and <= 37903u) or 37906u or (>= 37932u and <= 37936u) or 37939u)
            ++m03sBombarianRwCasts;
    }

    private (ClipperPolygon Poly, DateTime Activation)? M03SGetTagSafespot(int slot)
    {
        if (slot < 0 || slot >= 64 || m03sTagAoes.Count == 0 || m03sTagTethers[slot] is not { } src)
            return null;
        if (m03sTagSafespot[slot] is { } cached)
            return cached;

        var safeList = new List<Vector2[]>(1);
        var dangerList = new List<Vector2[]>(1);
        for (var i = 0; i < m03sTagAoes.Count; ++i)
        {
            var aoe = m03sTagAoes[i];
            var (sin, cos) = ((float, float))Math.SinCos(aoe.Rotation);
            var end = aoe.Origin + new Vector3(70f * sin, 0f, 70f * cos);
            var poly = DawntrailSavageCatalog.RectSeVerticesRel(aoe.Origin, end, 17f, Center);
            var isSafe = DistanceSquared(src.Actor.Position, aoe.Origin) < 25f * 25f;
            if (isSafe && safeList.Count == 0) safeList.Add(poly);
            else if (!isSafe && dangerList.Count == 0) dangerList.Add(poly);
        }
        List<Vector2[]>? coneList = null;
        if (m03sTagMistCone is { } cone)
            coneList = [DawntrailSavageCatalog.ConeVerticesRel(cone.Origin, Center, 40f, cone.Rotation, 135f * MathConstants.DegToRad)];

        var combined = DawntrailSavageCatalog.BuildCustomClipper(safeList, dangerList, coneList, coneList != null);
        var res = (combined, m03sTagAoes[0].Activation);
        m03sTagSafespot[slot] = res;
        return res;
    }

    private IEnumerable<BozjaAoe> M03SVisible(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "KnuckleSandwich":
                foreach (var a in DtSavSharedTbVisible(viewer, rule, m03sKnuckle, 6f)) yield return a;
                break;
            case "BarbarousBarrageTowers":
                foreach (var a in DtSavTowerVisible(viewer, rule, m03sBarrageTowers)) yield return a;
                break;
            case "BarbarousBarrageLariatCombo" when m03sBarrageLariats.Count != 0:
                yield return new(m03sBarrageLariats[0], false);
                break;
            case "TagTeamLariatCombo" when m03sTagAoes.Count != 0:
                var slot = ViewerSlot(viewer);
                if (M03SGetTagSafespot(slot) is { } safe && Primary != null)
                {
                    yield return new(SbExMakeCast(rule, Primary, new JeunoClipperPolygonTemplate(safe.Poly, Center), Center, 0f, safe.Activation), false, SafeColor: true);
                }
                else
                {
                    for (var i = 0; i < m03sTagAoes.Count; ++i)
                        yield return new(m03sTagAoes[i], false);
                }
                break;
            case "FinalFusedownSelfDestruct":
                var fdMax = Math.Min(4, m03sFusedownSelfAoes.Count);
                for (var i = 0; i < fdMax; ++i)
                    yield return new(m03sFusedownSelfAoes[i], false);
                break;
            case "FusefieldVoidzone" when m03sFusefieldVoidAoe != null:
                yield return new(m03sFusefieldVoidAoe, false);
                break;
            case "InfernalSpin":
                for (var i = 0; i < m03sSpinSeqs.Count; ++i)
                {
                    var s = m03sSpinSeqs[i];
                    if (Primary != null)
                    {
                        yield return new(SbExMakeCast(rule, Primary, M03SSpinCone, s.Origin, s.Rotation, s.NextAct), s.Remaining > 1);
                        if (s.Remaining > 1)
                            yield return new(SbExMakeCast(rule, Primary, M03SSpinCone, s.Origin, s.Rotation + s.Increment, s.NextAct.AddSeconds(1.1f)), false, Risky: false);
                    }
                }
                break;
            case "ExplosiveRain":
                for (var i = 0; i < m03sRainSeqs.Count; ++i)
                {
                    var s = m03sRainSeqs[i];
                    if (Primary != null)
                        yield return new(SbExMakeCast(rule, Primary, M03SRainShapes[s.Done], s.Origin, 0f, s.NextAct), false);
                }
                break;
        }
    }

    private IEnumerable<(BozjaCast Cast, bool Safe)> M03SForegroundOutlines(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "KnuckleSandwich":
                foreach (var o in DtSavSharedTbOutlines(viewer, rule, m03sKnuckle, 6f)) yield return o;
                break;
            case "BlazingLariat" when m03sBlazingSource != null:
                var shape = m03sBlazingStack ? M03SLariatPairsCone : M03SLariatSpreadCone;
                var rot = DtSavAngleFromDir(viewer.Actor.Position.X - m03sBlazingSource.Actor.Position.X, viewer.Actor.Position.Z - m03sBlazingSource.Actor.Position.Z);
                yield return (SbExMakeCast(rule, m03sBlazingSource, shape, m03sBlazingSource.Actor.Position, rot, default), m03sBlazingStack);
                break;
            case "Diveboom":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m03sDiveStacks, m03sDiveSpreads)) yield return o;
                break;
            case "BarbarousBarrageTowers":
                foreach (var o in DtSavTowerOutlines(viewer, rule, m03sBarrageTowers)) yield return o;
                if (m03sBarrageState != 0)
                {
                    var next = m03sBarrageState == 1 ? 3 : m03sBarrageState + 1;
                    foreach (var pos in M03SBarragePositions(next))
                        yield return (SbExMakeCast(rule, Primary!, M03SBarrageTowerCircle, pos, 0f, default), false);
                }
                break;
            case "FinalFusedownExplosion":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, [], m03sFusedownExpActive)) yield return o;
                break;
            case "BombarianSpecial":
                foreach (var o in EwExUniformStackSpreadOutlines(viewer, rule, m03sBombarianStacks, m03sBombarianSpreads)) yield return o;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To, bool Safe)> M03SForegroundLines(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "Fusefield")
        {
            var slot = ViewerSlot(viewer);
            if (slot is >= 0 and < 64)
            {
                var order = m03sFusefieldOrders[slot];
                for (var i = 0; i < m03sFusefieldSparks.Count; ++i)
                    if (m03sFusefieldSparks[i].Order == order)
                        yield return (m03sFusefieldSparks[i].Spark.Actor.Position, m03sFusefieldSparks[i].Target.Actor.Position, true);
            }
        }
    }

    private IEnumerable<(Vector3 Position, float Rotation, bool Safe, bool IsObject)> M03SForegroundObjects(BozjaActor viewer, BozjaRule rule)
    {
        if (rule.Component == "Fusefield")
        {
            var slot = ViewerSlot(viewer);
            if (slot is >= 0 and < 64)
            {
                var order = m03sFusefieldOrders[slot];
                for (var i = 0; i < m03sFusefieldSparks.Count; ++i)
                    if (m03sFusefieldSparks[i].Order == order)
                        yield return (m03sFusefieldSparks[i].Spark.Actor.Position, m03sFusefieldSparks[i].Spark.Actor.Rotation, false, true);
            }
        }
    }

    private IEnumerable<(BozjaActor Actor, bool Danger, bool? CustomColor)> M03SImportantPlayers(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "KnuckleSandwich":
                foreach (var p in DtSavSharedTbImportantPlayers(m03sKnuckle)) yield return p;
                break;
            case "BlazingLariat" when m03sBlazingSource != null:
                var vSup = EwExSupport(viewer);
                foreach (var (_, a) in SbExLivingParty())
                    if (!ReferenceEquals(a, viewer) && EwExSupport(a) != vSup)
                        yield return (a, false, true);
                break;
            case "Diveboom":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m03sDiveStacks, m03sDiveSpreads)) yield return p;
                break;
            case "FinalFusedownExplosion":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, [], m03sFusedownExpActive)) yield return p;
                break;
            case "BombarianSpecial":
                foreach (var p in DtSavUniformStackSpreadImportantPlayers(viewer, m03sBombarianStacks, m03sBombarianSpreads)) yield return p;
                break;
        }
    }

    private IEnumerable<(Vector3 From, Vector3 To)> M03SMovements(BozjaActor viewer, BozjaRule rule)
    {
        var pos = viewer.Actor.Position with { Y = 0f };
        if (rule.Component is "OctoboomDiveKnockback" or "QuadroboomDiveKnockback" && m03sDiveKbs.Count != 0)
        {
            if (EwExIsKnockbackImmune(viewer, m03sDiveKbs[0].Activation)) yield break;
            for (var i = 0; i < m03sDiveKbs.Count; ++i)
            {
                var origin = m03sDiveKbs[i].Origin;
                var dx = pos.X - origin.X;
                var dz = pos.Z - origin.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                if (len < 1e-4f) continue;
                yield return (pos, pos + new Vector3(m03sDiveKbs[i].Dist * dx / len, 0f, m03sDiveKbs[i].Dist * dz / len));
            }
        }
        else if (rule.Component == "BarbarousBarrageKnockback" && m03sBarrageTowers.Count != 0)
        {
            if (EwExIsKnockbackImmune(viewer, m03sBarrageTowers[0].Activation)) yield break;
            for (var i = 0; i < m03sBarrageTowers.Count; ++i)
            {
                var t = m03sBarrageTowers[i];
                if (!SbExInCircle(pos, t.Position, 4f)) continue;
                var dist = t.MinSoakers switch { 4 => 23f, 2 => 19f, 8 => 15f, _ => 0f };
                var dx = pos.X - t.Position.X;
                var dz = pos.Z - t.Position.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                if (dist > 0f && len >= 1e-4f)
                    yield return (pos, pos + new Vector3(dist * dx / len, 0f, dist * dz / len));
            }
        }
        else if (rule.Component == "BombarianSpecialKnockback" && m03sBombarianKbs.Count != 0)
        {
            if (EwExIsKnockbackImmune(viewer, m03sBombarianKbs[0].Activation)) yield break;
            for (var i = 0; i < m03sBombarianKbs.Count; ++i)
            {
                var origin = m03sBombarianKbs[i].Origin;
                var dx = pos.X - origin.X;
                var dz = pos.Z - origin.Z;
                var len = MathF.Sqrt(dx * dx + dz * dz);
                if (len >= 1e-4f)
                    yield return (pos, pos + new Vector3(10f * dx / len, 0f, 10f * dz / len));
            }
        }
    }

    private IEnumerable<string> M03SGlobalHints(BozjaRule rule)
    {
        if (rule.Component == "BombarianSpecial" && m03sBombarianMech != 0)
            yield return m03sBombarianMech == 1 ? "Spread" : "Pairs";
    }

    private IEnumerable<BozjaHint> M03SHints(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "KnuckleSandwich":
                foreach (var h in DtSavSharedTbHints(viewer, m03sKnuckle, 6f)) yield return h;
                break;
            case "BlazingLariat" when m03sBlazingSource != null:
                var rot = DtSavAngleFromDir(viewer.Actor.Position.X - m03sBlazingSource.Actor.Position.X, viewer.Actor.Position.Z - m03sBlazingSource.Actor.Position.Z);
                var half = (m03sBlazingStack ? 10f : 22.5f) * MathConstants.DegToRad;
                if (m03sBlazingStack)
                {
                    var match = 0;
                    var mismatch = 0;
                    var vSup = EwExSupport(viewer);
                    foreach (var (_, a) in SbExLivingParty())
                        if (!ReferenceEquals(a, viewer) && SbExConeCheck(a.Actor.Position, m03sBlazingSource.Actor.Position, 40f, rot, half))
                        {
                            if (EwExSupport(a) == vSup) ++match;
                            else ++mismatch;
                        }
                    yield return new("Stack in pairs!", match != 0 || mismatch != 1);
                }
                else
                {
                    var any = false;
                    foreach (var (_, a) in SbExLivingParty())
                        if (!ReferenceEquals(a, viewer) && SbExConeCheck(a.Actor.Position, m03sBlazingSource.Actor.Position, 40f, rot, half))
                        { any = true; break; }
                    yield return new("Spread!", any);
                }
                break;
            case "OctoboomDiveKnockback" or "QuadroboomDiveKnockback" or "BarbarousBarrageKnockback" or "BombarianSpecialKnockback":
                foreach (var m in M03SMovements(viewer, rule))
                    if (!Arena.Contains(m.To, 0f))
                    {
                        yield return new("About to be knocked into danger!", true);
                        break;
                    }
                break;
            case "Diveboom":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m03sDiveStacks, m03sDiveSpreads)) yield return h;
                break;
            case "BarbarousBarrageTowers":
                foreach (var h in DtSavTowerHints(viewer, m03sBarrageTowers)) yield return h;
                break;
            case "TagTeamLariatCombo" when m03sTagAoes.Count != 0:
                var slot = ViewerSlot(viewer);
                if (M03SGetTagSafespot(slot) is { } safe)
                    yield return new("Go to correct spot!", DtSavClipperDistance(safe.Poly, Center, viewer.Actor.Position.X, viewer.Actor.Position.Z) > 0f);
                else if (m03sTagAoes.Any(c => c.Contains(viewer.Actor.Position)))
                    yield return new("GTFO from aoe!", true);
                break;
            case "FinalFusedownExplosion":
                foreach (var h in EwExUniformStackSpreadHints(viewer, [], m03sFusedownExpActive)) yield return h;
                break;
            case "Fusefield":
                var fs = ViewerSlot(viewer);
                if (fs is >= 0 and < 64 && m03sFusefieldOrders[fs] > 0)
                    yield return new($"Order: {m03sFusefieldOrders[fs]}", false);
                break;
            case "BombarianSpecial":
                foreach (var h in EwExUniformStackSpreadHints(viewer, m03sBombarianStacks, m03sBombarianSpreads)) yield return h;
                break;
        }
    }

    private IEnumerable<BozjaZone> M03SNavigation(BozjaActor viewer, BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "KnuckleSandwich":
                foreach (var z in DtSavSharedTbNavigation(viewer, rule, m03sKnuckle, 6f, "m03s/knuckle")) yield return z;
                break;
            case "Diveboom":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m03sDiveStacks, m03sDiveSpreads)) yield return z;
                break;
            case "BarbarousBarrageTowers":
                foreach (var z in DtSavTowerNavigation(viewer, rule, m03sBarrageTowers, "m03s/barrage")) yield return z;
                break;
            case "BarbarousBarrageLariatCombo" when m03sBarrageLariats.Count != 0:
                var bl = m03sBarrageLariats[0];
                yield return new("m03s/blariat", rule.Component, bl.Activation, bl.Shape, bl.Origin, bl.Rotation);
                break;
            case "TagTeamLariatCombo" when m03sTagAoes.Count != 0:
                var slot = ViewerSlot(viewer);
                if (M03SGetTagSafespot(slot) is { } safe)
                    yield return new("m03s/tag/safe", rule.Component, safe.Activation, new DtSavClipperSdfTemplate(safe.Poly, Center, true), Center, 0f);
                else
                    for (var i = 0; i < m03sTagAoes.Count; ++i)
                    {
                        var c = m03sTagAoes[i];
                        yield return new($"m03s/tag/{i}", rule.Component, c.Activation, c.Shape, c.Origin, c.Rotation);
                    }
                break;
            case "FinalFusedownSelfDestruct":
                var fdMax = Math.Min(4, m03sFusedownSelfAoes.Count);
                for (var i = 0; i < fdMax; ++i)
                {
                    var c = m03sFusedownSelfAoes[i];
                    yield return new($"m03s/fd/{i}", rule.Component, c.Activation, c.Shape, c.Origin, 0f);
                }
                break;
            case "FinalFusedownExplosion":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, [], m03sFusedownExpActive)) yield return z;
                break;
            case "FusefieldVoidzone" when m03sFusefieldVoidAoe != null:
                yield return new("m03s/fusevoid", rule.Component, m03sFusefieldVoidAoe.Activation, m03sFusefieldVoidAoe.Shape, m03sFusefieldVoidAoe.Origin, 0f);
                break;
            case "BombarianSpecial":
                foreach (var z in EwExUniformStackSpreadNavigation(viewer, rule, m03sBombarianStacks, m03sBombarianSpreads)) yield return z;
                break;
            case "InfernalSpin":
                for (var i = 0; i < m03sSpinSeqs.Count; ++i)
                {
                    var s = m03sSpinSeqs[i];
                    if (s.Remaining > 1)
                        yield return new($"m03s/spin/{i}", rule.Component, s.NextAct, M03SSpinCone, s.Origin, s.Rotation);
                }
                break;
            case "ExplosiveRain":
                for (var i = 0; i < m03sRainSeqs.Count; ++i)
                {
                    var s = m03sRainSeqs[i];
                    yield return new($"m03s/rain/{i}", rule.Component, s.NextAct, M03SRainShapes[s.Done], s.Origin, 0f);
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> M03SDamage(BozjaRule rule)
    {
        switch (rule.Component)
        {
            case "KnuckleSandwich":
                foreach (var d in DtSavSharedTbDamage(m03sKnuckle)) yield return d;
                break;
            case "Diveboom":
                foreach (var d in EwExUniformStackSpreadDamage(m03sDiveStacks, m03sDiveSpreads)) yield return d;
                break;
            case "BarbarousBarrageTowers":
                foreach (var d in DtSavTowerDamage(m03sBarrageTowers)) yield return d;
                break;
            case "FinalFusedownExplosion":
                foreach (var d in EwExUniformStackSpreadDamage([], m03sFusedownExpActive)) yield return d;
                break;
            case "BombarianSpecial":
                foreach (var d in EwExUniformStackSpreadDamage(m03sBombarianStacks, m03sBombarianSpreads)) yield return d;
                break;
        }
    }
}
