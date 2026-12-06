using System.Numerics;
using MasterPlayer.Mechanics.Dungeons;
using MasterPlayer.Replay;
using MasterPlayer.Spatial.SafeZone;

namespace MasterPlayer.Mechanics.Bozja;

internal sealed partial class BozjaEncounter
{
    private static readonly GeometryTemplate OschonSwingingCone = new FanTemplate(60f, 2f * 60f * (MathF.PI / 180f));
    private static readonly GeometryTemplate OschonWanderingCircle = new CircleTemplate(23f);
    private static readonly GeometryTemplate OschonArrowTrailRect = RayRectangleTemplate.Symmetric(10f, 10f);
    private static readonly GeometryTemplate OschonVolleyRect = RayRectangleTemplate.Symmetric(10f, 40f);
    private static readonly GeometryTemplate OschonFoehnCircleP1 = new CircleTemplate(6f);
    private static readonly GeometryTemplate OschonFoehnCircleP2 = new CircleTemplate(8f);

    internal BozjaActor? OschonBossP2Actor => Actors.Values.FirstOrDefault(a => !a.Destroyed && a.Actor.Oid == 0x406Fu);

    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> oschonSwinging = [];
    private (Vector3 Origin, DateTime Activation)? oschonP1Knockback;
    private (Vector3 Origin, DateTime Activation)? oschonWanderingShot;
    private (Vector3 Origin, float Rotation, DateTime Activation)? oschonVolleyAoe;
    private readonly List<(Vector3 Origin, float Rotation, DateTime Activation)> oschonVolleyKnockbacks = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> oschonP1Foehn = [];
    private readonly List<(BozjaActor Target, DateTime Activation)> oschonP2Foehn = [];

    private sealed class OschonExaLine
    {
        public Vector3 Next;
        public Vector3 Advance;
        public DateTime TimeToMove;
        public int ExplosionsLeft;
        public float Rotation;
    }

    private readonly List<OschonExaLine> oschonExas = [];
    private readonly List<BozjaAoe> oschonExaAoes = [];
    private bool oschonExasDirty;
    private bool oschonP2Shrunk;

    internal int OschonSwingingCount => oschonSwinging.Count;

    private void ClearOschon()
    {
        oschonSwinging.Clear();
        oschonP1Knockback = null;
        oschonWanderingShot = null;
        oschonVolleyAoe = null;
        oschonVolleyKnockbacks.Clear();
        oschonP1Foehn.Clear();
        oschonP2Foehn.Clear();
        oschonExas.Clear();
        oschonExaAoes.Clear();
        oschonExasDirty = false;
        oschonP2Shrunk = false;
        allianceFinishArenaShape = null;
        allianceFinishSampleRadius = 0f;
    }

    private void ClearOschonRule(string name)
    {
        switch (name)
        {
            case "P1SwingingDraw": oschonSwinging.Clear(); break;
            case "P1ClimbingShot": oschonP1Knockback = null; break;
            case "P2WanderingShot": oschonWanderingShot = null; break;
            case "P2WanderingVolleyAOE": oschonVolleyAoe = null; break;
            case "P2WanderingVolleyKnockback": oschonVolleyKnockbacks.Clear(); break;
            case "P1FlintedFoehn": oschonP1Foehn.Clear(); break;
            case "P2FlintedFoehn": oschonP2Foehn.Clear(); break;
            case "P2ArrowTrail": oschonExas.Clear(); oschonExaAoes.Clear(); oschonExasDirty = false; break;
        }
    }

    internal void ShrinkOschonP2Arena()
    {
        oschonP2Shrunk = true;
        allianceFinishArenaShape = ThaleiaCatalog.OschonP2Arena;
        allianceFinishSampleRadius = 20f;
        Arena = allianceFinishArenaShape;
    }

    private void UpdateOschon()
    {
        if (oschonExasDirty)
        {
            oschonExasDirty = false;
            RebuildOschonExaAoes();
        }
        if (AllianceFinishPhase == 0)
        {
            var p1Gone = Primary == null || Primary.Destroyed;
            var lofty = Primary?.Cast?.ActionId == 35239u;
            if (p1Gone || lofty)
            {
                AllianceFinishPhase = 1;
                AllianceFinishTimeline?.Stop();
                allianceFinishActiveRules.Clear();
                Casts.Clear();
                ResetAllStacks();
                AllianceFinishTimeline = new(this);
                AllianceFinishTimeline.Begin();
            }
        }
        else if (AllianceFinishPhase == 1)
        {
            var p1Destroyed = Primary == null || Primary.Destroyed;
            var p2 = OschonBossP2Actor;
            if (p1Destroyed && (p2 == null || p2.Destroyed || p2.Actor.Hp <= 1))
            {
                Active = false;
                Completed = true;
                AllianceFinishTimeline?.Stop();
                Casts.Clear();
            }
        }
    }

    private void RebuildOschonExaAoes()
    {
        oschonExaAoes.Clear();
        var rule = Definition.Rules.First(r => r.Component == "P2ArrowTrail");
        var owner = OschonBossP2Actor ?? Primary!;
        // Exaflare default base: Future first (Colors.AOE), then Imminent (Colors.Danger)
        for (var i = 0; i < oschonExas.Count; ++i)
        {
            var l = oschonExas[i];
            var shown = Math.Min(l.ExplosionsLeft, 3);
            var pos = l.Next;
            var time = l.TimeToMove > Now ? l.TimeToMove : Now;
            for (var s = 1; s < shown; ++s)
            {
                pos += l.Advance;
                time = time.AddSeconds(0.5d);
                oschonExaAoes.Add(new(new(-1, rule, owner, DungeonEncounter.QuantizedDungeonPosition(pos), l.Rotation, time)
                    { ShapeOverride = OschonArrowTrailRect }, Danger: false, Risky: true));
            }
        }
        for (var i = 0; i < oschonExas.Count; ++i)
        {
            var l = oschonExas[i];
            if (l.ExplosionsLeft > 0)
                oschonExaAoes.Add(new(new(-1, rule, owner, DungeonEncounter.QuantizedDungeonPosition(l.Next), l.Rotation, l.TimeToMove)
                    { ShapeOverride = OschonArrowTrailRect }, Danger: true, Risky: true));
        }
    }

    private void OschonStatus(BozjaActor actor, ReplayStatus status, bool gain, BozjaRule? onlyRule)
    {
        if (onlyRule == null || onlyRule.Component is "P1ClimbingShot" or "P2WanderingVolleyKnockback")
            ImmuneStatus(actor, status, gain);
    }

    private void OschonIcon(BozjaActor actor, uint icon, ulong target)
    {
        if (icon != 316u)
            return;
        if (AllianceFinishHas("P1FlintedFoehn"))
            oschonP1Foehn.Add((actor, Now.AddSeconds(5.1f)));
        else if (AllianceFinishHas("P2FlintedFoehn"))
            oschonP2Foehn.Add((actor, Now.AddSeconds(5.1d)));
    }

    private bool StartOschonRule(BozjaActor actor, BozjaRule rule)
    {
        var cast = actor.Cast!;
        var aid = cast.ActionId;
        switch (rule.Component)
        {
            case "P1SwingingDraw" when aid is 35210u or 35211u:
            {
                var offset = aid == 35210u ? -45f * (MathF.PI / 180f) : 45f * (MathF.PI / 180f);
                var dx = actor.Actor.Position.X - Center.X;
                var dz = actor.Actor.Position.Z - Center.Z;
                var angle = MathF.Atan2(dx, dz) + offset;
                var (s, c) = MathF.SinCos(angle);
                var origin = DungeonEncounter.QuantizedDungeonPosition(Center + new Vector3(25f * s, 0f, 25f * c));
                oschonSwinging.Add((origin, angle + MathF.PI, Activation(actor, 6.2d)));
                return true;
            }
            case "P1ClimbingShot" when aid is 35216u or 35217u or 35218u or 35219u:
                oschonP1Knockback = (cast.Location, Activation(actor));
                return true;
            case "P2WanderingShot" when aid is 36086u or 36087u or 35244u or 35245u:
            {
                var pos = DungeonEncounter.QuantizedDungeonPosition(new(0f, 0f, aid is 36086u or 35244u ? 740f : 760f));
                oschonWanderingShot = (pos, Activation(actor, 3.6d));
                return true;
            }
            case "P2ArrowTrail" when aid == 35251u:
            {
                var dir = new Vector3(0f, 0f, 5f);
                oschonExas.Add(new()
                {
                    Next = actor.Actor.Position - dir,
                    Advance = dir,
                    TimeToMove = Activation(actor, 0.4d),
                    ExplosionsLeft = 8,
                    Rotation = -0.003f * (MathF.PI / 180f), // Angle.AnglesCardinals[1]
                });
                oschonExasDirty = true;
                return true;
            }
            case "P2WanderingVolleyAOE" when aid is 35244u or 35245u:
                oschonVolleyAoe = (cast.Location, cast.Rotation ?? 0f, Activation(actor));
                return true;
            case "P2WanderingVolleyKnockback" when aid is 35244u or 35245u:
            {
                var rot = cast.Rotation ?? 0f;
                var act = Activation(actor);
                oschonVolleyKnockbacks.Clear();
                oschonVolleyKnockbacks.Add((Center, rot + MathF.PI * 0.5f, act));
                oschonVolleyKnockbacks.Add((Center, rot - MathF.PI * 0.5f, act));
                return true;
            }
            case "P1FlintedFoehn" or "P2FlintedFoehn":
                return true;
        }
        return false;
    }

    private bool FinishOschonRule(BozjaActor actor, BozjaRule rule, ReplayCast spell)
    {
        var aid = spell.ActionId;
        switch (rule.Component)
        {
            case "P1TrekShotN" when aid == 35215u:
                IncAllianceFinishCount("P1TrekShotN");
                break;
            case "P1TrekShotS" when aid == 35908u:
                IncAllianceFinishCount("P1TrekShotS");
                break;
            case "P1SwingingDraw" when aid == 35212u:
                IncAllianceFinishCount("P1SwingingDraw");
                break;
            case "P1SoaringMinuet1" when aid == 36110u:
                IncAllianceFinishCount("P1SoaringMinuet1");
                break;
            case "P1SoaringMinuet2" when aid == 35220u:
                IncAllianceFinishCount("P1SoaringMinuet2");
                break;
            case "P1Arrow" when aid == 35229u:
                IncAllianceFinishCount("P1Arrow");
                break;
            case "P1Downhill" when aid == 35233u:
                IncAllianceFinishCount("P1Downhill");
                break;
            case "P1ClimbingShot" when aid is 35216u or 35217u or 35218u or 35219u:
                IncAllianceFinishCount("P1ClimbingShot");
                oschonP1Knockback = null;
                return true;
            case "P2Shockwave" when aid == 35240u:
                IncAllianceFinishCount("P2Shockwave");
                break;
            case "P2PitonPull" when aid == 35243u:
                IncAllianceFinishCount("P2PitonPull");
                break;
            case "P2Altitude" when aid == 35249u:
                IncAllianceFinishCount("P2Altitude");
                break;
            case "P2WanderingShot" when aid == 35246u:
                IncAllianceFinishCount("P2WanderingShot");
                oschonWanderingShot = null;
                return true;
            case "P2Arrow" when aid == 35230u:
                IncAllianceFinishCount("P2Arrow");
                break;
            case "P2DownhillArrowTrailDownhill" when aid == 35909u:
                IncAllianceFinishCount("P2DownhillArrowTrailDownhill");
                break;
            case "P2WanderingVolleyDownhill" when aid == 35234u:
                IncAllianceFinishCount("P2WanderingVolleyDownhill");
                break;
            case "P2WanderingVolleyAOE" when aid is 35244u or 35245u:
                IncAllianceFinishCount("P2WanderingVolleyAOE");
                oschonVolleyAoe = null;
                return true;
        }
        return false;
    }

    private void OschonEffect(BozjaActor actor, uint action, ulong target)
    {
        if (action == 36026u && AllianceFinishHas("P1SuddenDownpour"))
            IncAllianceFinishCount("P1SuddenDownpour");
        else if (action == 36027u && AllianceFinishHas("P2SuddenDownpour"))
            IncAllianceFinishCount("P2SuddenDownpour");
        else if (action == 36067u && AllianceFinishHas("P2MovingMountains"))
            IncAllianceFinishCount("P2MovingMountains");
        else if (action == 36068u && AllianceFinishHas("P2PeakPeril"))
            IncAllianceFinishCount("P2PeakPeril");
        else if (action == 35237u && AllianceFinishHas("P1FlintedFoehn"))
            IncAllianceFinishCount("P1FlintedFoehn");
        else if (action == 35238u && AllianceFinishHas("P2FlintedFoehn"))
            IncAllianceFinishCount("P2FlintedFoehn");
        else if (action == 35252u && AllianceFinishHas("P2ArrowTrail"))
        {
            IncAllianceFinishCount("P2ArrowTrail");
            var pos = actor.Actor.Position - new Vector3(0f, 0f, 5f);
            for (var i = 0; i < oschonExas.Count; ++i)
            {
                var l = oschonExas[i];
                if (DistanceSquared(l.Next, pos) <= 1f)
                {
                    l.Next = pos + l.Advance;
                    l.TimeToMove = Now.AddSeconds(0.5d);
                    --l.ExplosionsLeft;
                    if (l.ExplosionsLeft == 0)
                        oschonExas.RemoveAt(i);
                    oschonExasDirty = true;
                    break;
                }
            }
        }
    }

    private IEnumerable<BozjaAoe> OschonVisible(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        var owner = AllianceFinishPhase == 0 ? Primary! : OschonBossP2Actor ?? Primary!;
        switch (rule.Component)
        {
            case "P1SwingingDraw":
                for (var i = 0; i < oschonSwinging.Count; ++i)
                {
                    var (origin, rot, act) = oschonSwinging[i];
                    yield return new(new(-(i + 1), rule, owner, origin, rot, act) { ShapeOverride = OschonSwingingCone }, false, true);
                }
                break;
            case "P2WanderingShot":
                if (oschonWanderingShot is { } ws)
                    yield return new(new(-1, rule, owner, ws.Origin, 0f, ws.Activation) { ShapeOverride = OschonWanderingCircle }, false, true);
                break;
            case "P2WanderingVolleyAOE":
                if (oschonVolleyAoe is { } va)
                    yield return new(new(-1, rule, owner, va.Origin, va.Rotation, va.Activation) { ShapeOverride = OschonVolleyRect }, false, true);
                break;
            case "P2ArrowTrail":
                if (oschonExasDirty)
                {
                    oschonExasDirty = false;
                    RebuildOschonExaAoes();
                }
                foreach (var a in oschonExaAoes)
                    yield return a;
                break;
        }
    }

    private IEnumerable<BozjaHint> OschonHints(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "P1FlintedFoehn":
                foreach (var h in UniformStackSpreadHints(viewer, oschonP1Foehn, [], 6f, 0f, minStackSize: 8))
                    yield return h;
                break;
            case "P2FlintedFoehn":
                foreach (var h in UniformStackSpreadHints(viewer, oschonP2Foehn, [], 8f, 0f, minStackSize: 8))
                    yield return h;
                break;
            case "P1ClimbingShot":
                if (OschonMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)
                    || Casts.Any(c => c.Rule.Component == "P1Downhill" && c.Contains(m.To))))
                    yield return new("About to be knocked into danger!");
                break;
            case "P2WanderingVolleyKnockback":
                if (OschonMovements(viewer, rule).Any(m => !Arena.Contains(m.To, 0)
                    || Casts.Any(c => c.Rule.Component == "P2WanderingVolleyDownhill" && c.Contains(m.To))))
                    yield return new("About to be knocked into danger!");
                break;
        }
    }

    private IEnumerable<string> OschonGlobalHints(BozjaRule rule) => [];

    internal IEnumerable<(Vector3 Origin, float Radius, bool Safe)> OschonStackOutlines(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        var list = rule.Component == "P1FlintedFoehn" ? oschonP1Foehn
            : rule.Component == "P2FlintedFoehn" ? oschonP2Foehn : null;
        if (list == null)
            yield break;
        var radius = rule.Component == "P1FlintedFoehn" ? 6f : 8f;
        var rSq = radius * radius;
        var isTarget = list.Any(s => !s.Target.Actor.Dead && ReferenceEquals(s.Target, viewer));
        foreach (var s in list)
        {
            if (s.Target.Actor.Dead)
                continue;
            var pos = DungeonEncounter.QuantizedDungeonPosition(s.Target.Actor.Position);
            var safe = ReferenceEquals(s.Target, viewer) || (!isTarget && DistanceSquared(viewer.Actor.Position, pos) <= rSq);
            yield return (pos, radius, safe);
        }
    }

    private IEnumerable<BozjaZone> OschonNavigation(BozjaActor viewer, BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        switch (rule.Component)
        {
            case "P1SwingingDraw":
            case "P2WanderingShot":
            case "P2WanderingVolleyAOE":
            case "P2ArrowTrail":
            {
                var i = 0;
                foreach (var a in OschonVisible(viewer, rule))
                    if (a.Risky)
                        yield return new($"a33oschon/{rule.Component}/{i++}", rule.Component, a.Cast.Activation,
                            a.Cast.Shape!, a.Cast.Origin, a.Cast.Rotation);
                break;
            }
            case "P1FlintedFoehn":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, oschonP1Foehn, [], 6f, null))
                    yield return z;
                break;
            case "P2FlintedFoehn":
                foreach (var z in UniformStackSpreadNavigation(viewer, rule.Component, oschonP2Foehn, [], 8f, null))
                    yield return z;
                break;
            case "P1ClimbingShot":
                if (oschonP1Knockback is { } p1kb && !WindImmune(viewer, p1kb.Activation))
                {
                    var halfW = oschonP2Shrunk ? 20f : 25f;
                    var aoes = Casts.Where(c => c.Rule.Component == "P1Downhill").Select(c => c.Origin).ToArray();
                    // GenericKnockback base fallback does not add forbidden zones if SimpleKnockbacks doesn't override AddAIHints!
                    _ = halfW; _ = aoes;
                }
                break;
        }
    }

    private IEnumerable<BozjaDamage> OschonDamage(BozjaRule rule)
    {
        if (!AllianceFinishHas(rule.Component))
            yield break;
        if (rule.Component == "P1FlintedFoehn")
            foreach (var d in UniformStackSpreadDamage(oschonP1Foehn, []))
                yield return d;
        else if (rule.Component == "P2FlintedFoehn")
            foreach (var d in UniformStackSpreadDamage(oschonP2Foehn, []))
                yield return d;
    }

    private IEnumerable<(Vector3 From, Vector3 To)> OschonMovements(BozjaActor viewer, BozjaRule rule)
    {
        var pos = viewer.Actor.Position;
        if (rule.Component == "P1ClimbingShot" && oschonP1Knockback is { } p1kb && !WindImmune(viewer, p1kb.Activation))
        {
            if (TryKnockbackAway(pos, p1kb.Origin, 20f, out var to))
                yield return (pos, to);
        }
        else if (rule.Component == "P2WanderingVolleyKnockback" && oschonVolleyKnockbacks.Count > 0
            && !WindImmune(viewer, oschonVolleyKnockbacks[0].Activation))
        {
            foreach (var (origin, rot, _) in oschonVolleyKnockbacks)
            {
                if (DungeonSourceGeometry.Contains(new FanTemplate(30f, MathF.PI), origin, rot, pos))
                {
                    var (s, c) = MathF.SinCos(rot);
                    var to = pos + new Vector3(12f * s, 0f, 12f * c);
                    yield return (pos, to);
                    pos = to;
                }
            }
        }
    }
}
